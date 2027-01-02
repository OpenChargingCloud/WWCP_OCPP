/*
 * Copyright (c) 2014-2027 GraphDefined GmbH <achim.friedland@graphdefined.com>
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

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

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
    /// A TransactionEvent is kept until the CSMS has taken it. While the station is offline it
    /// waits (E04, E12), and one the CSMS does not process is sent again, a few times (E13).
    /// The events of an EVSE are sent in their order, and those of another one do not wait for them.
    /// </remarks>
    public sealed partial class ChargingStationTransactions : IDisposable
    {

        #region (class) AtAnEVSE

        private sealed class AtAnEVSE(ChargingStationEVSE       EVSE,
                                      TransactionStateMachine   Machine)
        {

            public ChargingStationEVSE               EVSE             { get; } = EVSE;
            public TransactionStateMachine           Machine          { get; } = Machine;
            public SemaphoreSlim                     Sending          { get; } = new (1, 1);
            public ITimer?                           EVConnection     { get; set; }
            public ITimer?                           MeterValues      { get; set; }

            /// <summary>
            /// How often the meter values are taken, or zero.
            /// </summary>
            public TimeSpan                          SampledEvery     { get; set; }

            /// <summary>
            /// The clock-aligned meter values for the end of the transaction, see <see cref="AlignedDataCtrlr"/>.
            /// </summary>
            public List<MeterValue>                  Collected        { get; } = [];

            /// <summary>
            /// The interval the clock-aligned meter values are about.
            /// </summary>
            public DateTimeOffset                    AlignedAt        { get; set; }

            /// <summary>
            /// Set as long as nothing is sent about this EVSE, as the last attempt failed.
            /// </summary>
            public ITimer?                           PutOff           { get; set; }

            /// <summary>
            /// The message that is on its way to the CSMS.
            /// </summary>
            public String?                           InFlight         { get; set; }

            /// <summary>
            /// What to remember about the transaction that is under way, see <see cref="ChargingStationMemory"/>.
            /// </summary>
            public JObject?                          UnderWay         { get; set; }

            /// <summary>
            /// The message the CSMS did not process, and how often.
            /// </summary>
            public (String Id, Int32 Times)          Failed           { get; set; }

            /// <summary>
            /// The end of a transaction that has been acted on, whether the CSMS knows of it or not.
            /// </summary>
            public String?                           Ended            { get; set; }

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

        /// <summary>
        /// How many TransactionEvents are kept at most.
        /// </summary>
        internal const   Int32                                    MaxMessages  = 10_000;

        private readonly TestChargingStationNode                  station;
        private readonly ConcurrentDictionary<EVSE_Id, AtAnEVSE>  evses        = [];

        /// <summary>
        /// What happened while the station was online, and as far as anybody knows still can be
        /// told as such. Everything else in the queue is marked as offline.
        /// </summary>
        private readonly ConcurrentDictionary<String, Boolean>    whileOnline  = [];

        private          Int64                                    nextEventId;
        private          Boolean                                  isDisposed;

        #endregion

        #region Properties

        /// <summary>
        /// When transactions start and end: the TxCtrlr of the station.
        /// </summary>
        public TxCtrlr       Settings    { get; }

        /// <summary>
        /// The TransactionEvents the CSMS has not taken yet: in memory, unless a queue kept in a
        /// file is given.
        /// </summary>
        public MessageQueue  Queue       { get; set; }

        /// <summary>
        /// Whether transactions go on after a reset, where the CSMS wants them to.
        /// </summary>
        internal Boolean CanBeResumed
            => Settings.ResumptionTimeout > TimeSpan.Zero &&

               // S04.FR.11: batteries are charged by new transactions after a reboot.
               station.BatterySwap is null;

        #endregion

        #region Constructor(s)

        internal ChargingStationTransactions(TestChargingStationNode ChargingStation)
        {

            this.station   = ChargingStation;

            this.Queue     = new MessageQueue(
                                 MaxMessages:  MaxMessages,
                                 Clock:        ChargingStation.Clock.SteadyClock()
                             );

            // Whichever comes first starts a transaction, and whichever ends first ends it.
            this.Settings  = new TxCtrlr(
                                 EVConnectionTimeOut:       TimeSpan.FromSeconds(60),
                                 StopTxOnEVSideDisconnect:  true,
                                 TxStartPoint:              [ TxStartPoint.EVConnected, TxStartPoint.Authorized ],
                                 TxStopPoint:               [ TxStopPoint. EVConnected, TxStopPoint. Authorized ],
                                 TxBeforeAcceptedEnabled:   false,
                                 StopTxOnInvalidId:         true
                             );

            this.AlignedSettings   = ClockAlignedByDefault();
            this.intervals         = TimerOf(settings => settings.Interval,         AnIntervalBegins);
            this.txEndedIntervals  = TimerOf(settings => settings.TxEndedInterval,  ATxEndedIntervalBegins);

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
        /// transaction or about any (E14.FR.04 - E14.FR.08). What is on its way to it for the
        /// first time, is not waiting.
        /// </summary>
        public Boolean MessagesInQueue(Transaction_Id? TransactionId = null)
        {

            var onItsWay = evses.Values.
                               Where  (at => at.InFlight is not null && at.Failed.Id != at.InFlight).
                               Select (at => at.InFlight!).
                               ToHashSet();

            return Queue.Pending.Any(message => !onItsWay.Contains(message.Id) &&
                                                 (TransactionId is null ||
                                                  message.Payload["transactionInfo"]?["transactionId"]?.Value<String>() == TransactionId.ToString()));

        }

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
                   HardwareEvents.PowerChanged      => [],

                   // Nobody but a battery swap station stops at a state of charge.
                   HardwareEvents.StateOfChargeChanged
                       when station.BatterySwap is null  => [],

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
        private EVSEFacts FactsOf(ChargingStationEVSE EVSE)

            => new (
                   EVSE.IsParkingBayOccupied,
                   EVSE.IsEVConnected,
                   EVSE.IsEVReady,
                   EVSE.IsEVSuspended,
                   EVSE.IsEVSESuspended                ||
                   station.SmartCharging.IsStopped(EVSE) ||
                   EVSE.Connectors.Any(connector => connector.IsPluggedIn && connector.Lock is { Active: false, Problem: true }),
                   station.BatterySwap?.IsFull(EVSE) == true
               );

        #endregion

        #region (internal) LimitsChanged(EVSE, IsAnotherPower, NewMode)

        /// <summary>
        /// The charging profiles allow something else than before.
        /// </summary>
        /// <param name="EVSE">The EVSE.</param>
        /// <param name="IsAnotherPower">Whether the power changed that much that the CSMS is to be told (SC.03).</param>
        /// <param name="NewMode">The operation mode, where this is another one (K01.FR.110).</param>
        internal void LimitsChanged(ChargingStationEVSE  EVSE,
                                    Boolean              IsAnotherPower,
                                    OperationMode?       NewMode)

            => Do(EVSE, machine => [
                   .. machine.HardwareChanged(FactsOf(EVSE), SignsMeterValues),
                   .. NewMode.HasValue
                          ? machine.MeterValuesAreDue(TriggerReason.OperationModeChanged, NewMode)
                          : [],
                   // Where nothing flows yet, no charging rate has changed (K01.FR.71).
                   .. IsAnotherPower && machine.ChargingState is not (ChargingStates.Idle or ChargingStates.EVConnected)
                          ? machine.MeterValuesAreDue(TriggerReason.ChargingRateChanged)
                          : []
               ]);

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

                station.SmartCharging.BeginsWith(EVSE, RemoteStart?.ChargingProfile);
                station.Tariffs?.     BeginsWith(EVSE, IdToken, reservation);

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

        #region (internal) InterruptedBy(Reason)

        /// <summary>
        /// The station boots, and nobody had asked for it. Its transactions go on where an
        /// interruption may be survived, and have ended otherwise. It is told later, as the CSMS has
        /// not accepted the station yet (E17).
        /// </summary>
        internal void InterruptedBy(BootReason Reason)
        {

            StopTransactionReason because;

            // E17.FR.21, E17.FR.22
            if (Reason == BootReason.PowerUp)
                because = StopTransactionReason.PowerLoss;

            else if (Reason == BootReason.Watchdog || Reason == BootReason.ApplicationReset)
                because = StopTransactionReason.Reboot;

            else
                return;

            foreach (var evse in station.EVSEs)
                Do(evse, machine => machine.TransactionId is null
                                        ? []
                                        : CanBeResumed
                                              ? [ .. machine.Interrupt(Unexpectedly: true),
                                                  .. machine.Resume(Settings.AllowEnergyTransferResumption, FactsOf(evse)) ]
                                              : machine.Abort(TriggerReason.AbnormalCondition, because));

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


        #region (internal) BeginsAnew(EVSE, IdToken)

        /// <summary>
        /// What is connected counts as if it had just been connected, and is charged for somebody
        /// known already (S04.FR.11).
        /// </summary>
        internal void BeginsAnew(ChargingStationEVSE  EVSE,
                                 IdToken              IdToken)

            => Do(EVSE, machine => [
                   .. machine.HardwareChanged(new EVSEFacts()),
                   .. machine.Authorize      (IdToken),
                   .. machine.HardwareChanged(FactsOf(EVSE), SignsMeterValues)
               ]);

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

            // A battery in its slot has no cable.
            if (station.BatterySwap is not null)
                return;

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

        #region (internal) TellAProblem(Component, Problem, Since, Trigger, TechCode = null, TechInfo = null)

        /// <summary>
        /// Tell the CSMS that something does not work, or works again, now or once it can be reached.
        /// </summary>
        internal Task TellAProblem(Component       Component,
                                   Boolean         Problem,
                                   DateTimeOffset  Since,
                                   EventTriggers   Trigger,
                                   String?         TechCode   = null,
                                   String?         TechInfo   = null)

            => station.QueueEventsAsync([
                   new EventData(
                       EventId:                Event_Id.Parse((UInt64) Interlocked.Increment(ref nextEventId)),
                       Timestamp:              Since,
                       Trigger:                Trigger,
                       ActualValue:            Problem ? "true" : "false",
                       EventNotificationType:  EventNotificationType.HardWiredNotification,
                       Component:              Component,
                       Variable:               new Variable("Problem"),
                       TechCode:               TechCode,
                       TechInfo:               TechInfo
                   )
               ]);

        #endregion

        #region (internal) RunningCostsAreDue(EVSEId) / LookAtTheHardware(EVSEId) / ChangeTheTariff(...) / TariffIsNotAccepted(EVSE)

        /// <summary>
        /// It is time to tell the CSMS what the transaction costs so far (I12.FR.03).
        /// </summary>
        internal void RunningCostsAreDue(EVSE_Id EVSEId)
        {
            if (evses.TryGetValue(EVSEId, out var at))
                InTheBackground(at.EVSE, machine => machine.MeterValuesAreDue(TriggerReason.RunningCost));
        }

        /// <summary>
        /// Power, current and energy may be others by now (I12.FR.31).
        /// </summary>
        internal void LookAtTheHardware(EVSE_Id EVSEId)
        {
            if (evses.TryGetValue(EVSEId, out var at))
                Do(at.EVSE, machine => []);
        }

        /// <summary>
        /// A transaction has another tariff from now on (I11.FR.07, I11.FR.08).
        /// </summary>
        internal Task ChangeTheTariff(ChargingStationEVSE  EVSE,
                                      Transaction_Id       TransactionId,
                                      Tariff               Tariff)
        {

            Do(EVSE, machine => {

                // It may have ended meanwhile.
                if (machine.TransactionId != TransactionId)
                    return [];

                station.Tariffs?.Change(EVSE, machine, Tariff);

                return machine.MeterValuesAreDue(TriggerReason.TariffChanged);

            });

            return Send(EVSE);

        }

        /// <summary>
        /// The EV driver does not accept the tariff (I07.FR.30, I08.FR.20).
        /// </summary>
        internal void TariffIsNotAccepted(ChargingStationEVSE EVSE)

            => Do(EVSE, machine => {

                   station.Tariffs?.IsNotAccepted(EVSE.Id);

                   return machine.TariffIsNotAccepted();

               });

        #endregion

        #region (private) SendLockEvent(EVSE, ConnectorId, Problem, Since)

        /// <summary>
        /// Tell the CSMS that a connector could not be locked or unlocked, or can be again (G05.FR.02),
        /// now or once it can be reached.
        /// </summary>
        private Task SendLockEvent(ChargingStationEVSE  EVSE,
                                   Connector_Id         ConnectorId,
                                   Boolean              Problem,
                                   DateTimeOffset       Since)

            => TellAProblem(
                   new Component(
                       Name:  nameof(ConnectorPlugRetentionLock),
                       EVSE:  new EVSE(EVSE.Id, ConnectorId)
                   ),
                   Problem,
                   Since,
                   EventTriggers.Delta
               );

        #endregion


        #region (internal) WentOffline()

        /// <summary>
        /// The station is offline: what the CSMS does not know yet, it will hear of as something
        /// that is sent later (E12.FR.02).
        /// </summary>
        internal void WentOffline()
            => whileOnline.Clear();

        #endregion

        #region (internal) Send(EVSE) / SendAll()

        /// <summary>
        /// Tell the CSMS what it has not been told yet about the given EVSE, one after the
        /// other, and what follows from its answers.
        /// </summary>
        /// <remarks>
        /// As long as the CSMS has not accepted the station, everything waits (B01.FR.08), and so
        /// it does for a while after an attempt that failed.
        /// </remarks>
        internal async Task Send(ChargingStationEVSE EVSE)
        {

            await SendWhatWaits(EVSE);

            await station.TellOfMonitors();

        }

        private async Task SendWhatWaits(ChargingStationEVSE EVSE)
        {

            var at = At(EVSE);

            while (true)
            {

                await at.Sending.WaitAsync();

                try
                {

                    if (isDisposed || at.PutOff is not null || !station.IsAccepted)
                        return;

                    if (Queue.Pending.FirstOrDefault(message => IsAbout(message, EVSE)) is QueuedMessage message)
                    {
                        if (!await Send(at, message))
                            return;
                    }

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
        /// station, this includes the transactions that could not start before. What was put off,
        /// is not any longer.
        /// </summary>
        internal async Task SendAll()
        {
            foreach (var evse in station.EVSEs)
            {
                GoOn(At(evse));
                Do(evse, machine => []);
                await Send(evse);
            }
        }

        #endregion

        #region (private static) IsAbout(Message, EVSE)

        private static Boolean IsAbout(QueuedMessage        Message,
                                       ChargingStationEVSE  EVSE)

            => Message.Payload["evse"]?["id"]?.Value<String>() == EVSE.Id.ToString();

        #endregion

        #region (private) PutOff(At, For) / GoOn(At)

        /// <summary>
        /// Send nothing about this EVSE for a while.
        /// </summary>
        private void PutOff(AtAnEVSE  At,
                            TimeSpan  For)
        {
            lock (At)
            {

                At.PutOff?.Dispose();
                At.PutOff = null;

                if (!isDisposed)
                    At.PutOff = station.Clock.CreateTimer(
                                    _ => {
                                        GoOn(At);
                                        _ = Task.Run(() => Send(At.EVSE));
                                    },
                                    null,
                                    For > TimeSpan.Zero ? For : TimeSpan.Zero,
                                    Timeout.InfiniteTimeSpan
                                );

            }
        }

        private static void GoOn(AtAnEVSE At)
        {
            lock (At)
            {
                At.PutOff?.Dispose();
                At.PutOff = null;
            }
        }

        #endregion


        #region (internal) SampledDataChanged() / (private) TakeSamples(At)

        /// <summary>
        /// The interval of the meter values may be another one, also for the transactions under way:
        /// those of a battery swap station take days.
        /// </summary>
        internal void SampledDataChanged()
        {
            foreach (var at in evses.Values)
                lock (at)
                    if (!isDisposed && at.Machine.TransactionId.HasValue)
                        TakeSamples(at);
        }


        private void TakeSamples(AtAnEVSE At)
        {

            var interval = SampledData?.TxUpdatedInterval is TimeSpan configured && configured > TimeSpan.Zero
                               ? configured
                               : TimeSpan.Zero;

            if (At.MeterValues is not null && At.SampledEvery == interval)
                return;

            At.MeterValues?.Dispose();
            At.SampledEvery  = interval;
            At.MeterValues   = interval > TimeSpan.Zero
                                   ? station.Clock.CreateTimer(
                                         _ => InTheBackground(At.EVSE, machine => machine.MeterValuesAreDue()),
                                         null,
                                         interval,
                                         interval
                                     )
                                   : null;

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

                station.SmartCharging.Follow(EVSE, at.Machine);
                station.ISO15118?.    Follow(EVSE, at.Machine);
                station.Tariffs?.     Follow(EVSE, at.Machine);

                NoteTheCosts(at);

                station.Memory?.Note(EVSE, at.UnderWay);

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
                        At.Collected.Clear();
                        evse.SignedStopMeterValue   = null;

                        TakeSamples(At);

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

                Keep(At, step);

            }

        }

        #endregion

        #region (private) Keep(At, Step) / MakeRoom()

        /// <summary>
        /// Keep a TransactionEvent until the CSMS has taken it, with the meter values of this moment.
        /// </summary>
        private void Keep(AtAnEVSE         At,
                          TransactionStep  Step)
        {

            var isOnline  = station.Connectivity.IsOnline;

            var (tariffId, costDetails) = station.Tariffs?.Tell(At.EVSE, At.Machine, Step) ?? (null, null);

            var request   = new TransactionEventRequest(

                                Destination:          SourceRouting.CSMS,

                                EventType:            Step.EventType,
                                Timestamp:            Step.Timestamp,
                                TriggerReason:        Step.TriggerReason,
                                SequenceNumber:       Step.SequenceNumber,
                                TransactionInfo:      new Transaction(
                                                          Id:                  Step.TransactionId,
                                                          ChargingState:       Step.ChargingState,
                                                          TimeSpentCharging:   Step.TimeSpentCharging,
                                                          StoppedReason:       Step.StoppedReason,
                                                          RemoteStartId:       Step.RemoteStartId,
                                                          OperationMode:       Step.OperationMode,
                                                          TariffId:            tariffId
                                                      ),

                                Offline:              !isOnline,
                                NumberOfPhasesUsed:   3,
                                CableMaxCurrent:      Ampere.FromA(32),
                                ReservationId:        Step.ReservationId,
                                IdToken:              Step.IdToken,
                                EVSE:                 new EVSE(
                                                          Id:            At.EVSE.Id,
                                                          ConnectorId:   At.ConnectorId
                                                      ),
                                MeterValues:          MeterValuesOf(At, Step),
                                CostDetails:          costDetails ?? Step.CostDetails

                            );

            // What comes next has to be known before this is kept: a number that is missing is
            // better than one that is there twice.
            if (Step.EventType != TransactionEvents.Ended)
            {

                At.UnderWay = JSONObject.Create(

                                        new JProperty("id",                  Step.TransactionId.ToString()),
                                        new JProperty("nextSequenceNumber",  Step.SequenceNumber + 1),
                                        new JProperty("timestamp",           Step.Timestamp.ToString("o")),
                                        new JProperty("timeSpentCharging",   Step.TimeSpentCharging.TotalSeconds),

                                  At.ConnectorId.HasValue
                                      ? new JProperty("connector",           At.ConnectorId.Value.Value)
                                      : null

                              );

                station.Memory?.Note(At.EVSE, At.UnderWay);

            }

            else
                At.UnderWay = null;

            MakeRoom();

            var message   = Queue.Enqueue(
                                "TransactionEvent",
                                request.ToJSON(),
                                Step.EventType == TransactionEvents.Updated
                                    ? QueuedMessageClass.Evidence
                                    : QueuedMessageClass.Transaction
                            );

            if (isOnline)
                whileOnline[message.Id] = true;

        }


        /// <summary>
        /// Whoever ends the process does not say so before: what the transaction costs is noted
        /// down with the time for which this is true.
        /// </summary>
        private void NoteTheCosts(AtAnEVSE At)
        {

            if (station.Memory is not null && At.UnderWay is JObject underWay && station.Tariffs?.CostsOf(At.EVSE.Id) is CostDetails costs)
                At.UnderWay = new JObject(underWay) {
                                  ["timestamp"]          = station.Now.ToString("o"),
                                  ["timeSpentCharging"]  = At.Machine.TimeSpentCharging.TotalSeconds,
                                  ["costDetails"]        = costs.ToJSON()
                              };

        }


        /// <summary>
        /// Where the queue is full, every second of the periodic meter values goes: neither the first
        /// nor the last ones alone (E12.FR.04, E12.FR.05).
        /// </summary>
        private void MakeRoom()
        {

            var pending = Queue.Pending;

            if (pending.Count < Queue.MaxMessages)
                return;

            foreach (var message in pending.Where(message => message.Payload["triggerReason"]?.Value<String>() is String reason &&
                                                             (reason == TriggerReason.MeterValuePeriodic.ToString() ||
                                                              reason == TriggerReason.MeterValueClock.   ToString())).
                                            Where((_, number) => number % 2 == 0))
            {
                Queue.Remove(message);
                whileOnline.TryRemove(message.Id, out _);
            }

        }

        #endregion

        #region (internal) WasInterrupted(EVSE, Transaction)

        /// <summary>
        /// The process ended while there was a transaction, which has ended with it: when something
        /// was last heard of it, and with what the energy meter said then (E17).
        /// </summary>
        /// <param name="EVSE">The EVSE.</param>
        /// <param name="Transaction">What was remembered about the transaction.</param>
        internal void WasInterrupted(ChargingStationEVSE  EVSE,
                                     JObject              Transaction)
        {

            var at = At(EVSE);

            lock (at)
            {

                // It had ended already, and only this was not noted down any more.
                if (Queue.Pending.Any(message => message.Payload["eventType"]?.                       Value<String>() == TransactionEvents.Ended.ToString() &&
                                                 message.Payload["transactionInfo"]?["transactionId"]?.Value<String>() == Transaction["id"]?.Value<String>()))
                {
                    return;
                }

                at.ConnectorId = Transaction["connector"] is JToken connectorId
                                     ? Connector_Id.Parse(connectorId.Value<Byte>())
                                     : null;

                EVSE.StopTimestamp         = ChargingStationMemory.TimeOf(Transaction["timestamp"]);
                EVSE.MeterStopValue        = EVSE.MeterReading?.Value ?? 0;
                EVSE.SignedStopMeterValue  = EVSE.MeterStopValue.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);

                Keep(at,
                     new TransactionStep(
                         EventType:          TransactionEvents.Ended,
                         TriggerReason:      TriggerReason.AbnormalCondition,
                         SequenceNumber:     Transaction["nextSequenceNumber"]!.Value<UInt32>(),
                         TransactionId:      Transaction_Id.Parse(Transaction["id"]!.Value<String>()!),
                         Timestamp:          ChargingStationMemory.TimeOf(Transaction["timestamp"]),
                         ChargingState:      at.ConnectorId.HasValue
                                                 ? ChargingStates.EVConnected
                                                 : ChargingStates.Idle,
                         TimeSpentCharging:  TimeSpan.FromSeconds(Transaction["timeSpentCharging"]?.Value<Double>() ?? 0),
                         StoppedReason:      StopTransactionReason.PowerLoss,
                         CostDetails:        Transaction["costDetails"] is JObject costs && CostDetails.TryParse(costs, out var costDetails, out _)
                                                 ? costDetails
                                                 : null
                     ));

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

        #region (private) Send(At, Message)

        /// <summary>
        /// Send a TransactionEvent.
        /// </summary>
        /// <returns>Whether to go on with the next one now.</returns>
        private async Task<Boolean> Send(AtAnEVSE       At,
                                         QueuedMessage  Message)
        {

            var evse         = At.EVSE;
            var connected    = station.Connectivity.WhileConnected;

            if (!TransactionEventRequest.TryParse(
                     Message.Payload,
                     station.NextRequestId,
                     SourceRouting.CSMS,
                     NetworkPath.Empty,
                     out var queued,
                     out var errorResponse
                 ))
            {
                DebugX.Log($"Charging station '{station.Id}': A TransactionEvent of the queue cannot be read: {errorResponse}");
                Done(Message);
                return true;
            }

            CSMS.TransactionEventResponse? response = null;

            At.InFlight      = Message.Id;

            try
            {

                response     = await station.SendTransactionEvent(

                                         EventType:            queued.EventType,
                                         Timestamp:            queued.Timestamp,
                                         TriggerReason:        queued.TriggerReason,
                                         SequenceNumber:       queued.SequenceNumber,
                                         TransactionInfo:      queued.TransactionInfo,

                                         Offline:              !whileOnline.ContainsKey(Message.Id),
                                         NumberOfPhasesUsed:   queued.NumberOfPhasesUsed,
                                         CableMaxCurrent:      queued.CableMaxCurrent,
                                         ReservationId:        queued.ReservationId,
                                         IdToken:              queued.IdToken,
                                         EVSE:                 queued.EVSE,
                                         MeterValues:          queued.MeterValues,
                                         CostDetails:          queued.CostDetails,

                                         CancellationToken:    connected

                                     );

            }
            catch (Exception e)
            {
                DebugX.LogException(e, $"{nameof(ChargingStationTransactions)}.{nameof(Send)}");
            }

            var goOn         = true;
            var isTaken      = response?.Result.ResultCode == ResultCode.OK;

            if (isTaken)
                Done(Message);

            // It was never there, or nobody will ever know: another try once there is a connection.
            else if (response?.Result.ResultCode == ResultCode.UnknownClient || connected.IsCancellationRequested)
            {

                whileOnline.TryRemove(Message.Id, out _);

                // There may be another connection by now.
                goOn         = station.Connectivity.IsOnline &&
                               station.Connectivity.WhileConnected != connected;

                if (!goOn)
                    PutOff(At, station.CommCtrlr.MessageAttemptInterval);

            }

            else
            {

                At.Failed    = (Message.Id, At.Failed.Id == Message.Id ? At.Failed.Times + 1 : 1);

                // E13.FR.04
                if (At.Failed.Times >= station.CommCtrlr.MessageAttempts)
                {
                    DebugX.Log($"Charging station '{station.Id}': The {queued.EventType} event {queued.SequenceNumber} of transaction '{queued.TransactionInfo.Id}' is given up after {At.Failed.Times} attempts: {response?.Result.ResultCode} {response?.Result.Description}");
                    Done(Message);
                }

                // E13.FR.02, E13.FR.03
                else
                {
                    PutOff(At, station.CommCtrlr.MessageAttemptInterval * At.Failed.Times);
                    goOn     = false;
                }

            }

            At.InFlight      = null;

            // I02.FR.03, I03.FR.04, I06.FR.03
            if (isTaken)
                station.Tariffs?.Answered(queued.TransactionInfo.Id, response!);

            if (isTaken && queued.IdToken is not null && response!.IdTokenInfo is IdTokenInfo idTokenInfo)
            {

                // C10.FR.05
                station.Authorization.TheCSMSSaid(queued.IdToken, idTokenInfo);

                // E05.FR.01
                if (queued.EventType   != TransactionEvents.Ended &&
                    idTokenInfo.Status != AuthorizationStatus.Accepted)
                {
                    Do(evse, machine => machine.TransactionId == queued.TransactionInfo.Id && IsSame(machine.IdToken, queued.IdToken)
                                            ? machine.IsNotAccepted(evse.MeterReading?.Value ?? 0)
                                            : []);
                }

            }

            // A ChangeAvailability or a Reset may have waited for it, and does not wait for a CSMS
            // that cannot be told.
            if (queued.EventType == TransactionEvents.Ended && At.Ended != Message.Id)
            {
                At.Ended = Message.Id;
                await station.Availability.TransactionEnded(evse);
                station.Simulator.TransactionEnded(evse);
            }

            return goOn;

        }


        private void Done(QueuedMessage Message)
        {
            Queue.Remove(Message);
            whileOnline.TryRemove(Message.Id, out _);
        }

        #endregion

        #region (private) MeterValuesOf(At, Step) / EnergyOf(...)

        /// <summary>
        /// The meter values of a TransactionEvent: at its start, at its end and in between
        /// whenever they are due (E01.FR.09, E02.FR.10, E06.FR.11, J01.FR.22).
        /// </summary>
        /// <remarks>
        /// The meter of the simulator knows the imported energy, and the EV its state of charge.
        /// </remarks>
        private IEnumerable<MeterValue>? MeterValuesOf(AtAnEVSE         At,
                                                       TransactionStep  Step)
        {

            var evse     = At.EVSE;
            var sampled  = SampledData;

            if (Step.EventType == TransactionEvents.Started)
                return ValuesOf(evse, Step.Timestamp, evse.MeterStartValue, ReadingContext.TransactionBegin, sampled?.TxStartedMeasurands) is MeterValue atTheBeginning
                           ? [ atTheBeginning ]
                           : null;

            if (Step.EventType == TransactionEvents.Ended)
            {

                var atTheEnd = CollectedAt(At, Step);

                if (ValuesOf(evse, Step.Timestamp, evse.MeterStopValue, ReadingContext.TransactionEnd, sampled?.TxEndedMeasurands) is MeterValue last)
                    atTheEnd.Add(last);

                return atTheEnd.Count > 0
                           ? atTheEnd
                           : null;

            }

            if (Step.TriggerReason == TriggerReason.MeterValuePeriodic &&
                ValuesOf(evse, Step.Timestamp, evse.MeterReading?.Value, ReadingContext.SamplePeriodic, sampled?.TxUpdatedMeasurands) is MeterValue sample)
            {
                return [ sample ];
            }

            if (Step.TriggerReason == TriggerReason.MeterValueClock)
                return [ EnergyOf(evse, At.AlignedAt,   evse.MeterReading?.Value, ReadingContext.SampleClock,    SignsAlignedValues) ];

            return null;

        }


        /// <summary>
        /// The sampled measurands, or null where there are none.
        /// </summary>
        private MeterValue? ValuesOf(ChargingStationEVSE      EVSE,
                                     DateTimeOffset           Timestamp,
                                     Decimal?                 Energy,
                                     ReadingContext           Context,
                                     IEnumerable<Measurand>?  Measurands)
        {

            var values = new List<SampledValue>();

            if (Has(Measurands))
                values.AddRange(EnergyOf(EVSE, Timestamp, Energy, Context, SignsMeterValues).SampledValues);

            // S04.FR.04: not every EV says it.
            if (Measurands?.Contains(Measurand.SoC) == true && EVSE.StateOfCharge is PercentageByte stateOfCharge)
                values.Add(new SampledValue(
                               Value:                 stateOfCharge.Value,
                               Context:               Context,
                               Measurand:             Measurand.SoC,
                               MeasurementLocation:   MeasurementLocation.EV,
                               UnitOfMeasure:         UnitsOfMeasure.Percent()
                           ));

            return values.Count > 0
                       ? new MeterValue(Timestamp, values)
                       : null;

        }


        /// <summary>
        /// Whether the energy is among the measurands, as it is where nobody has said anything.
        /// </summary>
        private static Boolean Has(IEnumerable<Measurand>? Measurands)
            => Measurands?.Contains(Measurand.Energy_Active_Import_Register) ?? true;


        private static MeterValue EnergyOf(ChargingStationEVSE  EVSE,
                                           DateTimeOffset       Timestamp,
                                           Decimal?             Energy,
                                           ReadingContext       Context,
                                           Boolean              IsSigned)

            => new (
                   Timestamp:       Timestamp,
                   SampledValues:   [
                                        new SampledValue(
                                            Value:                 Energy ?? 0,
                                            Context:               Context,
                                            Measurand:             Measurand.Energy_Active_Import_Register,
                                            MeasurementLocation:   MeasurementLocation.Outlet,

                                            // Nothing a verifier would accept: there is no meter that could sign.
                                            SignedMeterValue:      IsSigned
                                                                       ? new SignedMeterValue(
                                                                             SignedMeterData:   (Energy ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture),
                                                                             SigningMethod:     "secp256r1",
                                                                             EncodingMethod:    "base64",
                                                                             PublicKey:         EVSE.MeterPublicKey ?? "04cafebabe"
                                                                         )
                                                                       : null
                                        )
                                    ]
               );

        #endregion


        #region Dispose()

        /// <summary>
        /// Wait for nothing any more, and send nothing.
        /// </summary>
        public void Dispose()
        {

            isDisposed = true;

            intervals.       Dispose();
            txEndedIntervals.Dispose();

            foreach (var at in evses.Values)
                lock (at)
                {
                    at.EVConnection?.Dispose();
                    at.MeterValues?. Dispose();
                    at.PutOff?.      Dispose();
                }

        }

        #endregion

    }

}
