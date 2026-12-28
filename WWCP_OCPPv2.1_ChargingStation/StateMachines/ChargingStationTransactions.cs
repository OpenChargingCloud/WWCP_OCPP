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

        }

        #endregion

        #region Data

        private readonly TestChargingStationNode                  station;
        private readonly ConcurrentDictionary<EVSE_Id, AtAnEVSE>  evses        = [];
        private          Boolean                                  isDisposed;

        #endregion

        #region Properties

        /// <summary>
        /// When transactions start and end: the TxCtrlr of the station.
        /// </summary>
        public TxCtrlr  Settings    { get; }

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

            => Do(EVSE, machine => Event switch {

                   HardwareEvents.IdTokenPresented  => [],
                   HardwareEvents.FaultCleared      => [],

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
                                                           new EVSEFacts(
                                                               EVSE.IsParkingBayOccupied,
                                                               EVSE.IsEVConnected,
                                                               EVSE.IsEVReady,
                                                               EVSE.IsEVSuspended,
                                                               EVSE.IsEVSESuspended
                                                           ),
                                                           SignsMeterValues
                                                       )

               });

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

        #region (internal) Authorize(EVSE, IdToken, GroupIdToken = null, RemoteStart = null)

        /// <summary>
        /// Somebody may charge at the given EVSE. A reservation of it is used with this (H03.FR.09).
        /// </summary>
        /// <returns>False, where somebody is authorized there already.</returns>
        internal Boolean Authorize(ChargingStationEVSE                   EVSE,
                                   IdToken                               IdToken,
                                   IdToken?                              GroupIdToken   = null,
                                   CSMS.RequestStartTransactionRequest?  RemoteStart    = null)
        {

            var authorized = false;

            Do(EVSE, machine => {

                if (machine.Authorization == AuthorizationStates.Authorized)
                    return [];

                authorized            = true;

                var reservation       = station.ReservationOf(EVSE.Id);

                if (reservation is not null)
                    station.CancelReservation(reservation.Id);

                EVSE.ChargingProfile  = RemoteStart?.ChargingProfile;

                return machine.Authorize(
                           IdToken,
                           GroupIdToken,
                           RemoteStart?.RequestStartTransactionRequestId,
                           reservation?.Id,
                           SignsMeterValues
                       );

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

        #region (internal) EndAll(TriggerReason, StoppedReason)

        /// <summary>
        /// End every transaction, and tell the CSMS.
        /// </summary>
        internal async Task EndAll(TriggerReason          TriggerReason,
                                   StopTransactionReason  StoppedReason)
        {

            foreach (var evse in station.EVSEs)
                Do(evse, machine => machine.TransactionId.HasValue
                                        ? machine.Abort(TriggerReason, StoppedReason)
                                        : []);

            await SendAll();

        }

        #endregion

        #region (internal) ForgetAuthorizations()

        /// <summary>
        /// Forget who is authorized without a transaction, as a station that boots does.
        /// </summary>
        internal void ForgetAuthorizations()
        {
            foreach (var evse in station.EVSEs)
                Do(evse, machine => machine.TransactionId is null
                                        ? machine.StopAuthorized(TriggerReason.ResetCommand, StopTransactionReason.Reboot)
                                        : []);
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

                    if (isDisposed || !station.IsAccepted || !at.ToBeSent.TryDequeue(out var step))
                        return;

                    await Send(at, step);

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
                Take(at, at.Machine.MayStartNow(station.IsAccepted || Settings.TxBeforeAcceptedEnabled == true));
                Take(at, What(at.Machine));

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
                                            _ => InTheBackground(EVSE, machine => machine.EVDidNotConnect()),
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

            // A Reset may have waited for it.
            if (Step.EventType == TransactionEvents.Ended)
                await station.Simulator.TransactionEnded();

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
