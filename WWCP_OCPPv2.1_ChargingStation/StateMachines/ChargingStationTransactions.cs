/*
 * Copyright (c) 2014-2026 GraphDefined GmbH <achim.friedland@graphdefined.com>
 * This file is part of WWCP OCPP <https://github.com/OpenChargingCloud/WWCP_OCPP>
 *
 * Licensed under the Affero GPL license, Version 3.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *     http://www.gnu.org/licenses/agpl.html
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */


#region Usings

using System.Collections.Concurrent;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The transactions of a <see cref="TestChargingStationNode"/>: what happens at its simulator
    /// and what its CSMS asks for goes into a <see cref="TransactionStateMachine"/> per EVSE, and
    /// what comes out of it is sent as TransactionEvents.
    /// </summary>
    /// <remarks>
    /// A node whose simulator nobody uses, and whose owner starts its transactions itself, has
    /// none of its own.
    ///
    /// A TransactionEvent the CSMS did not answer is not sent again: what happens while the
    /// station is offline is another matter (E04, E12, E13).
    /// </remarks>
    public sealed class ChargingStationTransactions : IDisposable
    {

        #region (class) AtAnEVSE

        private sealed class AtAnEVSE(ChargingStationEVSE       EVSE,
                                      TransactionStateMachine   Machine)
        {

            public ChargingStationEVSE               EVSE             { get; } = EVSE;
            public TransactionStateMachine           Machine          { get; } = Machine;
            public ConcurrentQueue<TransactionStep>  ToBeSent         { get; } = [];
            public SemaphoreSlim                     Sending          { get; } = new (1, 1);
            public ITimer?                           EVConnection     { get; set; }
            public ITimer?                           MeterValues      { get; set; }

            /// <summary>
            /// The connector of the transaction. It stays known when the cable is gone.
            /// </summary>
            public Connector_Id?                     ConnectorId      { get; set; }

            /// <summary>
            /// Whose cable stays locked although nobody is authorized any more, until whoever it
            /// belongs to is there again (E09.FR.03, E10.FR.01).
            /// </summary>
            public (IdToken? IdToken, IdToken? GroupIdToken)?                                      HeldFor      { get; set; }

            /// <summary>
            /// What the CSMS was not told yet about the locks (G05.FR.02).
            /// </summary>
            public ConcurrentQueue<(Connector_Id ConnectorId, Boolean Problem, DateTimeOffset Since)>  LockEvents   { get; } = [];

        }

        #endregion

        #region Data

        private readonly TestChargingStationNode                  station;
        private readonly ConcurrentDictionary<EVSE_Id, AtAnEVSE>  evses        = [];
        private          Int64                                    nextEventId;
        private          Boolean                                  isDisposed;

        #endregion

        #region Properties

        /// <summary>
        /// When transactions start and end: the TxCtrlr of the station.
        /// </summary>
        public TxCtrlr  Settings    { get; }

        /// <summary>
        /// Whether transactions go on after a reset, where the CSMS wants them to.
        /// </summary>
        internal Boolean CanBeResumed
            => Settings.ResumptionTimeout > TimeSpan.Zero;

        #endregion

        #region Constructor(s)

        internal ChargingStationTransactions(TestChargingStationNode ChargingStation)
        {

            this.station   = ChargingStation;

            // Whichever comes first starts a transaction, and whichever ends first ends it.
            this.Settings  = new TxCtrlr(
                                 EVConnectionTimeOut:       TimeSpan.FromSeconds(60),
                                 StopTxOnEVSideDisconnect:  true,
                                 TxStartPoint:              [ TxStartPoint.EVConnected, TxStartPoint.Authorized ],
                                 TxStopPoint:               [ TxStopPoint. EVConnected, TxStopPoint. Authorized ],
                                 TxBeforeAcceptedEnabled:   false,
                                 StopTxOnInvalidId:         true
                             );

        }

        #endregion


        #region IsAuthorized(EVSEId)

        /// <summary>
        /// Whether somebody is authorized to charge at the given EVSE.
        /// </summary>
        public Boolean IsAuthorized(EVSE_Id EVSEId)

            => evses.TryGetValue(EVSEId, out var at) &&
               at.Machine.Authorization == AuthorizationStates.Authorized;

        #endregion

        #region (internal) ChargingStateOf(EVSE)

        /// <summary>
        /// The charging state of an EVSE.
        /// </summary>
        internal ChargingStates ChargingStateOf(ChargingStationEVSE EVSE)

            => evses.TryGetValue(EVSE.Id, out var at)
                   ? at.Machine.ChargingState
                   : ChargingStates.Idle;

        #endregion

        #region MessagesInQueue(TransactionId = null)

        /// <summary>
        /// Whether there is something the CSMS has not been told yet, about the given
        /// transaction or about any (E14.FR.04 - E14.FR.08).
        /// </summary>
        public Boolean MessagesInQueue(Transaction_Id? TransactionId = null)

            => evses.Values.Any(at => at.ToBeSent.Any(step => TransactionId is null || step.TransactionId == TransactionId));

        #endregion


        #region (internal) HardwareChanged(EVSE, Event)

        /// <summary>
        /// Something happened at the hardware of an EVSE.
        /// </summary>
        internal void HardwareChanged(ChargingStationEVSE  EVSE,
                                      HardwareEvents       Event)

            => Do(EVSE, machine => {

                   // The lock moves again, and stays where it is unless there is a reason below.
                   if (Event == HardwareEvents.LockRepaired)
                       foreach (var connector in EVSE.Connectors)
                           if (connector.Lock is { Problem: true, IsJammed: false } itsLock)
                               Move(EVSE, connector.Id, itsLock, itsLock.Active);

                   if (machine.Authorization == AuthorizationStates.Authorized)
                   {

                       if (Event is HardwareEvents.CablePluggedIn or HardwareEvents.LockRepaired)
                           Lock(EVSE);

                       // E09.FR.02, E09.FR.03
                       if (Event == HardwareEvents.CableUnpluggedAtTheEV &&
                           Settings.StopTxOnEVSideDisconnect             &&
                          !UnlockOnEVSideDisconnect)
                       {
                           Hold(EVSE, machine);
                       }

                   }

                   return WhatFollowsFrom(EVSE, Event, machine);

               });


        private IEnumerable<TransactionStep> WhatFollowsFrom(ChargingStationEVSE      EVSE,
                                                             HardwareEvents           Event,
                                                             TransactionStateMachine  machine)

            => Event switch {

                   HardwareEvents.IdTokenPresented  => [],
                   HardwareEvents.FaultCleared      => [],
                   HardwareEvents.EVSEReset         => [],

                   HardwareEvents.MeterChanged      => machine.MeterChanged(EVSE.MeterReading?.Value ?? 0),

                   // Only at the connector that is used.
                   HardwareEvents.FaultOccurred     => machine.TransactionId.HasValue &&
                                                       EVSE.Connectors.Any(connector => connector.IsPluggedIn && connector.Fault.HasValue)
                                                           ? machine.Abort(
                                                                 TriggerReason.AbnormalCondition,
                                                                 StopTransactionReason.Other
                                                             )
                                                           : [],

                   _                                => machine.HardwareChanged(
                                                           FactsOf(EVSE),
                                                           SignsMeterValues
                                                       )

               };


        /// <summary>
        /// The hardware of an EVSE. There is no energy as long as the cable is not locked
        /// although it should be (G05.FR.01).
        /// </summary>
        private static EVSEFacts FactsOf(ChargingStationEVSE EVSE)

            => new (
                   EVSE.IsParkingBayOccupied,
                   EVSE.IsEVConnected,
                   EVSE.IsEVReady,
                   EVSE.IsEVSuspended,
                   EVSE.IsEVSESuspended ||
                   EVSE.Connectors.Any(connector => connector.IsPluggedIn && connector.Lock is { Active: false, Problem: true })
               );

        #endregion

        #region (internal) MayStop(EVSE, IdToken, GroupIdToken = null)

        /// <summary>
        /// Whether this identification token ends what the EVSE is authorized for: the same one
        /// does (E07.FR.01), and one of the same group (C09.FR.03).
        /// </summary>
        internal Boolean MayStop(ChargingStationEVSE  EVSE,
                                 IdToken              IdToken,
                                 IdToken?             GroupIdToken   = null)

            => evses.TryGetValue(EVSE.Id, out var at)                      &&
               at.Machine.Authorization == AuthorizationStates.Authorized &&
              (IsSame(at.Machine.IdToken,      IdToken) ||
               IsSame(at.Machine.GroupIdToken, GroupIdToken));


        private static Boolean IsSame(IdToken? IdToken1, IdToken? IdToken2)

            => IdToken1 is not null &&
               IdToken2 is not null &&
               IdToken1.Type == IdToken2.Type &&
               String.Equals(IdToken1.Value, IdToken2.Value, StringComparison.OrdinalIgnoreCase);

        #endregion

        #region (internal) MayBeAuthorized(EVSE, IdToken, GroupIdToken = null)

        /// <summary>
        /// Whether somebody could be authorized at the given EVSE now: nobody else is, and no
        /// cable of somebody else is still locked.
        /// </summary>
        internal Boolean MayBeAuthorized(ChargingStationEVSE  EVSE,
                                         IdToken              IdToken,
                                         IdToken?             GroupIdToken   = null)
        {

            var at = At(EVSE);

            lock (at)
                return at.Machine.Authorization != AuthorizationStates.Authorized &&
                      (at.HeldFor is null || IsHeldFor(EVSE, IdToken, GroupIdToken));

        }

        #endregion

        #region (internal) Authorize(EVSE, IdToken, GroupIdToken = null, RemoteStart = null)

        /// <summary>
        /// Somebody may charge at the given EVSE. A reservation of it is used with this (H03.FR.09).
        /// </summary>
        /// <returns>False, where somebody is authorized there already, or the cable of somebody else is still locked.</returns>
        internal Boolean Authorize(ChargingStationEVSE                   EVSE,
                                   IdToken                               IdToken,
                                   IdToken?                              GroupIdToken   = null,
                                   CSMS.RequestStartTransactionRequest?  RemoteStart    = null)
        {

            var authorized = false;

            Do(EVSE, machine => {

                if (machine.Authorization == AuthorizationStates.Authorized)
                    return [];

                if (At(EVSE).HeldFor is not null)
                {

                    if (!IsHeldFor(EVSE, IdToken, GroupIdToken))
                        return [];

                    At(EVSE).HeldFor  = null;

                }

                authorized            = true;

                var reservation       = station.ReservationOf(EVSE.Id);

                if (reservation is not null)
                    station.CancelReservation(reservation.Id);

                EVSE.ChargingProfile  = RemoteStart?.ChargingProfile;

                Lock(EVSE);

                return [
                           .. machine.HardwareChanged(FactsOf(EVSE)),
                           .. machine.Authorize(
                                  IdToken,
                                  GroupIdToken,
                                  RemoteStart?.RequestStartTransactionRequestId,
                                  reservation?.Id,
                                  SignsMeterValues
                              )
                       ];

            });

            return authorized;

        }

        #endregion

        #region (internal) Stop(EVSE, TriggerReason, StoppedReason, IdToken = null)

        /// <summary>
        /// Somebody wants the charging at the given EVSE to stop.
        /// </summary>
        internal void Stop(ChargingStationEVSE    EVSE,
                           TriggerReason          TriggerReason,
                           StopTransactionReason  StoppedReason,
                           IdToken?               IdToken   = null)

            => Do(EVSE, machine => machine.StopAuthorized(TriggerReason, StoppedReason, IdToken));

        #endregion

        #region (internal) StopWithTheMasterPass(EVSE, IdToken)

        /// <summary>
        /// Somebody with a master pass ends the transaction at the given EVSE, if there is one, and
        /// releases the cable, whoever it belongs to (C16.FR.02, C16.FR.08).
        /// </summary>
        internal void StopWithTheMasterPass(ChargingStationEVSE  EVSE,
                                            IdToken              IdToken)

            => Do(EVSE, machine => {

                   At(EVSE).HeldFor = null;

                   return machine.TransactionId.HasValue
                              ? machine.StopAuthorized(
                                    TriggerReason.StopAuthorized,
                                    StopTransactionReason.MasterPass,
                                    IdToken
                                )
                              : [];

               });

        #endregion

        #region (internal) End(EVSEs, TriggerReason, StoppedReason)

        /// <summary>
        /// End the transactions at the given EVSEs, and tell the CSMS.
        /// </summary>
        internal async Task End(IReadOnlyCollection<ChargingStationEVSE>  EVSEs,
                                TriggerReason                             TriggerReason,
                                StopTransactionReason                     StoppedReason)
        {

            foreach (var evse in EVSEs)
                Do(evse, machine => machine.TransactionId.HasValue
                                        ? machine.Abort(TriggerReason, StoppedReason)
                                        : []);

            foreach (var evse in EVSEs)
                await Send(evse);

        }

        #endregion

        #region (internal) Interrupt(EVSEs, UnlockCables) / Resume(EVSEs)

        /// <summary>
        /// A reset interrupts the transactions at the given EVSEs, and does not end them: tell the
        /// CSMS so (B13.FR.04).
        /// </summary>
        /// <param name="EVSEs">The EVSEs.</param>
        /// <param name="UnlockCables">Whether the cables are unlocked meanwhile, as they are when the whole station boots (B13.FR.20).</param>
        internal async Task Interrupt(IEnumerable<ChargingStationEVSE>  EVSEs,
                                      Boolean                           UnlockCables)
        {

            foreach (var evse in EVSEs)
            {

                Do(evse, machine => {

                    if (UnlockCables && machine.TransactionId.HasValue)
                        foreach (var connector in evse.Connectors)
                            if (connector.Lock is { Active: true } itsLock)
                                Move(evse, connector.Id, itsLock, false);

                    return machine.Interrupt();

                });

                await Send(evse);

            }

        }

        /// <summary>
        /// The transactions a reset interrupted at the given EVSEs go on: tell the CSMS so (B13.FR.30).
        /// </summary>
        internal async Task Resume(IEnumerable<ChargingStationEVSE> EVSEs)
        {

            foreach (var evse in EVSEs)
            {

                Do(evse, machine => {

                    // B13.FR.22
                    if (machine.TransactionId.HasValue && machine.Authorization == AuthorizationStates.Authorized)
                        Lock(evse);

                    return machine.Resume(
                               Settings.AllowEnergyTransferResumption,
                               FactsOf(evse)
                           );

                });

                await Send(evse);

            }

        }

        #endregion

        #region (internal) ForgetAuthorizations(EVSE = null)

        /// <summary>
        /// Forget who is authorized without a transaction, as a station or an EVSE that boots does.
        /// </summary>
        /// <param name="EVSE">The EVSE, or null for all of them.</param>
        internal void ForgetAuthorizations(ChargingStationEVSE? EVSE = null)
        {
            foreach (var evse in EVSE is null ? station.EVSEs : [ EVSE ])
                Do(evse, machine => machine.TransactionId is null
                                        ? machine.StopAuthorized(TriggerReason.ResetCommand, StopTransactionReason.Reboot)
                                        : []);
        }

        #endregion


        #region (internal) AvailabilityChanged(EVSE)

        /// <summary>
        /// An EVSE went out of service or is in service again. Whoever is authorized there and has
        /// not begun yet, cannot begin any more; and what waits for it, may begin.
        /// </summary>
        /// <returns>What tells the CSMS of it.</returns>
        internal Func<Task> AvailabilityChanged(ChargingStationEVSE EVSE)
        {

            Do(EVSE, machine => machine.TransactionId is null && !station.IsInService(EVSE)
                                    ? machine.StopAuthorized(TriggerReason.StopAuthorized, StopTransactionReason.Other)
                                    : []);

            return () => Send(EVSE);

        }

        #endregion


        #region The lock of a cable

        /// <summary>
        /// Whether the plug at the charging station is unlocked when the cable is unplugged at the EV.
        /// </summary>
        private Boolean UnlockOnEVSideDisconnect
            => station.GetComponentConfigs(nameof(OCPPCommCtrlr)).OfType<OCPPCommCtrlr>().FirstOrDefault()?.UnlockOnEVSideDisconnect ?? true;


        /// <summary>
        /// Lock or unlock a connector, and keep what the CSMS is to be told: when this does not
        /// work, and when it works again.
        /// </summary>
        /// <returns>Whether this worked.</returns>
        private Boolean Move(ChargingStationEVSE         EVSE,
                             Connector_Id                ConnectorId,
                             ConnectorPlugRetentionLock  Lock,
                             Boolean                     Locked)
        {

            var before  = Lock.Problem;
            var works   = Lock.Move(Locked);

            if (Lock.Problem != before)
                At(EVSE).LockEvents.Enqueue((ConnectorId, Lock.Problem, station.Now));

            return works;

        }


        /// <summary>
        /// Lock the cable at the given EVSE, where there is one.
        /// </summary>
        private void Lock(ChargingStationEVSE EVSE)
        {
            foreach (var connector in EVSE.Connectors)
                if (connector.IsPluggedIn && connector.Lock is { Active: false } itsLock)
                    Move(EVSE, connector.Id, itsLock, true);
        }


        /// <summary>
        /// The authorization is about to end, and the cable stays locked without it.
        /// </summary>
        private void Hold(ChargingStationEVSE      EVSE,
                          TransactionStateMachine  Machine)
        {
            if (EVSE.Connectors.Any(connector => connector.Lock?.Active == true))
                At(EVSE).HeldFor = (Machine.IdToken, Machine.GroupIdToken);
        }


        private Boolean IsHeldFor(ChargingStationEVSE  EVSE,
                                  IdToken              IdToken,
                                  IdToken?             GroupIdToken)

            => At(EVSE).HeldFor is var (idToken, groupIdToken) &&
              (IsSame(idToken,      IdToken) ||
               IsSame(groupIdToken, GroupIdToken));


        /// <summary>
        /// Whoever left a locked cable behind is there again, and gets it (E09.FR.03).
        /// </summary>
        /// <returns>False, where no cable is locked for this identification token.</returns>
        internal Boolean Release(ChargingStationEVSE  EVSE,
                                 IdToken              IdToken,
                                 IdToken?             GroupIdToken   = null)
        {

            if (EVSE.IsEVConnected || !IsHeldFor(EVSE, IdToken, GroupIdToken))
                return false;

            Do(EVSE, machine => {
                At(EVSE).HeldFor = null;
                return [];
            });

            return true;

        }


        /// <summary>
        /// The CSMS wants a connector to be unlocked (F05).
        /// </summary>
        /// <returns>What came of it, or null where the connector has no lock.</returns>
        internal UnlockStatus? Unlock(EVSE_Id       EVSEId,
                                      Connector_Id  ConnectorId)
        {

            // F05.FR.03
            if (!station.TryGetEVSE(EVSEId,      out var evse) ||
                !evse.TryGetConnector(ConnectorId, out var connector))
            {
                return UnlockStatus.UnknownConnector;
            }

            // F05.FR.02
            if (connector.IsPluggedIn && IsAuthorized(EVSEId))
                return UnlockStatus.OngoingAuthorizedTransaction;

            if (connector.Lock is not ConnectorPlugRetentionLock itsLock)
                return null;

            var works = false;

            // Whether there is a cable or not (F05.FR.06).
            Do(evse, machine => {

                works = Move(evse, ConnectorId, itsLock, false);

                if (works)
                    At(evse).HeldFor = null;

                return [];

            });

            return works
                       ? UnlockStatus.Unlocked
                       : UnlockStatus.UnlockFailed;

        }

        #endregion

        #region (private) SendLockEvent(EVSE, ConnectorId, Problem, Since)

        /// <summary>
        /// Tell the CSMS that a connector could not be locked or unlocked, or can be again (G05.FR.02).
        /// </summary>
        private async Task SendLockEvent(ChargingStationEVSE  EVSE,
                                         Connector_Id         ConnectorId,
                                         Boolean              Problem,
                                         DateTimeOffset       Since)
        {

            var response = await station.NotifyEvent(
                                     GeneratedAt:     station.Now,
                                     SequenceNumber:  0,
                                     EventData:       [
                                                          new EventData(
                                                              EventId:                Event_Id.Parse((UInt64) Interlocked.Increment(ref nextEventId)),
                                                              Timestamp:              Since,
                                                              Trigger:                EventTriggers.Delta,
                                                              ActualValue:            Problem ? "true" : "false",
                                                              EventNotificationType:  EventNotificationType.HardWiredNotification,
                                                              Component:              new Component(
                                                                                          Name:  nameof(ConnectorPlugRetentionLock),
                                                                                          EVSE:  new EVSE(EVSE.Id, ConnectorId)
                                                                                      ),
                                                              Variable:               new Variable(nameof(ConnectorPlugRetentionLock.Problem))
                                                          )
                                                      ]
                                 );

            if (response.Result.ResultCode != ResultCode.OK)
                DebugX.Log($"Charging station '{station.Id}': The CSMS does not know about the lock of connector {ConnectorId} of EVSE {EVSE.Id}: {response.Result.Description}");

        }

        #endregion


        #region (internal) Send(EVSE) / SendAll()

        /// <summary>
        /// Tell the CSMS what it has not been told yet about the given EVSE, one after the
        /// other, and what follows from its answers.
        /// </summary>
        /// <remarks>
        /// As long as the CSMS has not accepted the station, everything waits (B01.FR.08).
        /// </remarks>
        internal async Task Send(ChargingStationEVSE EVSE)
        {

            var at = At(EVSE);

            while (true)
            {

                await at.Sending.WaitAsync();

                try
                {

                    if (isDisposed || !station.IsAccepted)
                        return;

                    if (at.ToBeSent.TryDequeue(out var step))
                        await Send(at, step);

                    else if (at.LockEvents.TryDequeue(out var lockEvent))
                        await SendLockEvent(EVSE, lockEvent.ConnectorId, lockEvent.Problem, lockEvent.Since);

                    else
                        return;

                }
                catch (Exception e)
                {
                    DebugX.LogException(e, $"{nameof(ChargingStationTransactions)}.{nameof(Send)}");
                }
                finally
                {
                    at.Sending.Release();
                }

            }

        }

        /// <summary>
        /// Tell the CSMS what it has not been told yet about any EVSE. Once it has accepted the
        /// station, this includes the transactions that could not start before.
        /// </summary>
        internal async Task SendAll()
        {
            foreach (var evse in station.EVSEs)
            {
                Do(evse, machine => []);
                await Send(evse);
            }
        }

        #endregion


        #region (private) SignsMeterValues / SampledData

        private SampledDataCtrlr? SampledData
            => station.GetComponentConfigs(nameof(SampledDataCtrlr)).OfType<SampledDataCtrlr>().FirstOrDefault();

        /// <summary>
        /// Whether the energy meters sign their values. They do, unless the station says otherwise.
        /// </summary>
        private Boolean SignsMeterValues
            => SampledData?.SignReadings ?? true;

        #endregion

        #region (private) At(EVSE)

        private AtAnEVSE At(ChargingStationEVSE EVSE)

            => evses.GetOrAdd(
                   EVSE.Id,
                   _ => new AtAnEVSE(
                            EVSE,
                            new TransactionStateMachine(
                                Settings,
                                () => station.Now
                            )
                        )
               );

        #endregion

        #region (private) Do(EVSE, What)

        /// <summary>
        /// Let something happen at an EVSE, note down on the EVSE what became of it, and keep
        /// what the CSMS is to be told: see <see cref="Send(ChargingStationEVSE)"/>.
        /// </summary>
        private void Do(ChargingStationEVSE                                          EVSE,
                        Func<TransactionStateMachine, IEnumerable<TransactionStep>>  What)
        {

            var at = At(EVSE);

            lock (at)
            {

                if (isDisposed)
                    return;

                // Transactions before the CSMS has accepted the station, see B02.FR.03 - B02.FR.05.
                var mayStart = (station.IsAccepted || Settings.TxBeforeAcceptedEnabled == true) &&
                                station.IsInService(EVSE);

                // Where the hardware has just changed, this comes first: a cable that is gone
                // begins nothing.
                if (!mayStart || at.Machine.Facts == FactsOf(EVSE))
                    Take(at, at.Machine.MayStartNow(mayStart));

                Take(at, What(at.Machine));
                Take(at, at.Machine.MayStartNow(mayStart));

                if (at.Machine.Authorization != AuthorizationStates.Authorized && at.HeldFor is null)
                    foreach (var connector in EVSE.Connectors)
                        if (connector.Lock is { Active: true } itsLock)
                            Move(EVSE, connector.Id, itsLock, false);

                EVSE.AuthorizedIdToken = at.Machine.Authorization == AuthorizationStates.Authorized
                                             ? at.Machine.IdToken
                                             : null;

                if (!at.Machine.AwaitsTheEV)
                {
                    at.EVConnection?.Dispose();
                    at.EVConnection = null;
                }

                else
                    at.EVConnection ??= station.Clock.CreateTimer(
                                            _ => InTheBackground(EVSE, machine => {

                                                     // E10.FR.01
                                                     if (machine.AwaitsTheEV)
                                                         Hold(EVSE, machine);

                                                     return machine.EVDidNotConnect();

                                                 }),
                                            null,
                                            Settings.EVConnectionTimeOut,
                                            Timeout.InfiniteTimeSpan
                                        );

            }

        }

        #endregion

        #region (private) Take(At, Steps)

        private void Take(AtAnEVSE                      At,
                          IEnumerable<TransactionStep>  Steps)
        {

            var evse = At.EVSE;

            foreach (var step in Steps)
            {

                At.ConnectorId = evse.Connectors.FirstOrDefault(connector => connector.IsPluggedIn)?.Id ?? At.ConnectorId;

                switch (step.EventType)
                {

                    case TransactionEvents.Started:

                        At.ConnectorId              = evse.Connectors.FirstOrDefault(connector => connector.IsPluggedIn)?.Id;

                        evse.IsCharging             = true;
                        evse.TransactionId          = step.TransactionId;

                        evse.StartTimestamp         = step.Timestamp;
                        evse.MeterStartValue        = evse.MeterReading?.Value ?? 0;
                        evse.SignedStartMeterValue  = evse.MeterStartValue.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);

                        evse.StopTimestamp          = null;
                        evse.MeterStopValue         = null;
                        evse.SignedStopMeterValue   = null;

                        if (SampledData?.TxUpdatedInterval is TimeSpan interval && interval > TimeSpan.Zero)
                            At.MeterValues          = station.Clock.CreateTimer(
                                                          _ => InTheBackground(evse, machine => machine.MeterValuesAreDue()),
                                                          null,
                                                          interval,
                                                          interval
                                                      );

                        break;

                    case TransactionEvents.Ended:

                        At.MeterValues?.Dispose();
                        At.MeterValues              = null;

                        evse.IsCharging             = false;
                        evse.StopTimestamp          = step.Timestamp;
                        evse.MeterStopValue         = evse.MeterReading?.Value ?? 0;
                        evse.SignedStopMeterValue   = evse.MeterStopValue.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);

                        station.ClearDisplayMessagesOf(step.TransactionId);

                        break;

                }

                if (step.IdToken is not null && step.EventType != TransactionEvents.Ended)
                {
                    evse.IdToken        = At.Machine.IdToken;
                    evse.GroupIdToken   = At.Machine.GroupIdToken;
                    evse.RemoteStartId  = At.Machine.RemoteStartId;
                }

                At.ToBeSent.Enqueue(step);

            }

        }

        #endregion

        #region (private) InTheBackground(EVSE, What)

        /// <summary>
        /// It is time for something at an EVSE.
        /// </summary>
        private void InTheBackground(ChargingStationEVSE                                          EVSE,
                                     Func<TransactionStateMachine, IEnumerable<TransactionStep>>  What)
        {

            Do(EVSE, What);

            // It logs what goes wrong itself.
            _ = Task.Run(() => Send(EVSE));

        }

        #endregion

        #region (private) Send(At, Step)

        private async Task Send(AtAnEVSE         At,
                                TransactionStep  Step)
        {

            var evse      = At.EVSE;

            var response  = await station.SendTransactionEvent(

                                      EventType:            Step.EventType,
                                      Timestamp:            Step.Timestamp,
                                      TriggerReason:        Step.TriggerReason,
                                      SequenceNumber:       Step.SequenceNumber,
                                      TransactionInfo:      new Transaction(
                                                                Id:                  Step.TransactionId,
                                                                ChargingState:       Step.ChargingState,
                                                                TimeSpentCharging:   Step.TimeSpentCharging,
                                                                StoppedReason:       Step.StoppedReason,
                                                                RemoteStartId:       Step.RemoteStartId
                                                            ),

                                      Offline:              false,
                                      NumberOfPhasesUsed:   3,
                                      CableMaxCurrent:      Ampere.FromA(32),
                                      ReservationId:        Step.ReservationId,
                                      IdToken:              Step.IdToken,
                                      EVSE:                 new EVSE(
                                                                Id:            evse.Id,
                                                                ConnectorId:   At.ConnectorId
                                                            ),
                                      MeterValues:          MeterValuesOf(evse, Step)

                                  );

            // C10.FR.05
            if (response.Result.ResultCode == ResultCode.OK &&
                Step.IdToken is not null &&
                response.IdTokenInfo is IdTokenInfo said)
            {
                station.Authorization.TheCSMSSaid(Step.IdToken, said);
            }

            if (response.Result.ResultCode != ResultCode.OK)
                DebugX.Log($"Charging station '{station.Id}': The {Step.EventType} event {Step.SequenceNumber} of transaction '{Step.TransactionId}' is lost: {response.Result.Description}");

            // E05.FR.01
            else if (Step.EventType != TransactionEvents.Ended &&
                     Step.IdToken is not null                  &&
                     response.IdTokenInfo is IdTokenInfo idTokenInfo &&
                     idTokenInfo.Status != AuthorizationStatus.Accepted)
            {
                Do(evse, machine => machine.TransactionId == Step.TransactionId && IsSame(machine.IdToken, Step.IdToken)
                                        ? machine.IsNotAccepted(evse.MeterReading?.Value ?? 0)
                                        : []);
            }

            // A ChangeAvailability or a Reset may have waited for it.
            if (Step.EventType == TransactionEvents.Ended)
            {
                await station.Availability.TransactionEnded(evse);
                station.Simulator.TransactionEnded(evse);
            }

        }

        #endregion

        #region (private) MeterValuesOf(EVSE, Step)

        /// <summary>
        /// The meter values of a TransactionEvent: at its start, at its end and in between
        /// whenever they are due (E01.FR.09, E02.FR.10, E06.FR.11).
        /// </summary>
        /// <remarks>
        /// The meter of the simulator knows the imported energy, and nothing else.
        /// </remarks>
        private IEnumerable<MeterValue>? MeterValuesOf(ChargingStationEVSE  EVSE,
                                                       TransactionStep      Step)
        {

            var sampledData = SampledData;

            ReadingContext?          context;
            IEnumerable<Measurand>?  configured;

            switch (Step.EventType)
            {

                case TransactionEvents.Started:
                    context     = ReadingContext.TransactionBegin;
                    configured  = sampledData?.TxStartedMeasurands;
                    break;

                case TransactionEvents.Ended:
                    context     = ReadingContext.TransactionEnd;
                    configured  = sampledData?.TxEndedMeasurands;
                    break;

                case TransactionEvents.Updated when Step.TriggerReason == TriggerReason.MeterValuePeriodic:
                    context     = ReadingContext.SamplePeriodic;
                    configured  = sampledData?.TxUpdatedMeasurands;
                    break;

                default:
                    return null;

            }

            if (configured?.Contains(Measurand.Energy_Active_Import_Register) == false)
                return null;

            var energy = Step.EventType switch {
                             TransactionEvents.Started  => EVSE.MeterStartValue,
                             TransactionEvents.Ended    => EVSE.MeterStopValue,
                             _                          => EVSE.MeterReading?.Value
                         } ?? 0;

            return [
                       new MeterValue(
                           Timestamp:       Step.Timestamp,
                           SampledValues:   [
                                                new SampledValue(
                                                    Value:                 energy,
                                                    Context:               context,
                                                    Measurand:             Measurand.Energy_Active_Import_Register,
                                                    MeasurementLocation:   MeasurementLocation.Outlet,

                                                    // Nothing a verifier would accept: there is no meter that could sign.
                                                    SignedMeterValue:      SignsMeterValues
                                                                               ? new SignedMeterValue(
                                                                                     SignedMeterData:   energy.ToString(System.Globalization.CultureInfo.InvariantCulture),
                                                                                     SigningMethod:     "secp256r1",
                                                                                     EncodingMethod:    "base64",
                                                                                     PublicKey:         EVSE.MeterPublicKey ?? "04cafebabe"
                                                                                 )
                                                                               : null
                                                )
                                            ]
                       )
                   ];

        }

        #endregion


        #region Dispose()

        /// <summary>
        /// Wait for nothing any more, and send nothing.
        /// </summary>
        public void Dispose()
        {

            isDisposed = true;

            foreach (var at in evses.Values)
                lock (at)
                {
                    at.EVConnection?.Dispose();
                    at.MeterValues?. Dispose();
                }

        }

        #endregion

    }

}
