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

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The transactions of an EVSE, one at a time: when they start and end, and what the CSMS is
    /// told in between (part 2, E01 - E10, F01 - F03).
    /// </summary>
    /// <remarks>
    /// Three things run side by side: the authorization, the charging state, and which of the
    /// points of TxStartPoint and TxStopPoint hold. A transaction starts when one of its start
    /// points begins to hold, and ends when one of its stop points no longer does.
    ///
    /// What happens is reported in up to two steps: first what happened, with the power switch
    /// where it was, then what the power switch made of it. An event that ends the transaction
    /// is the last one, and says how everything stands afterwards.
    ///
    /// This class sends nothing, waits for nothing, and is not thread-safe: each method returns
    /// what is to be told, in this order.
    /// </remarks>
    public sealed class TransactionStateMachine
    {

        #region Data

        private readonly TxCtrlr                settings;
        private readonly Func<DateTimeOffset>   now;
        private readonly Func<Transaction_Id>   newTransactionId;

        /// <summary>
        /// The points that hold, and those of them which began to hold and started no transaction yet.
        /// </summary>
        private          HashSet<TxStartPoint>  points               = [];
        private          HashSet<TxStartPoint>  begun                = [];

        private          UInt32                 nextSequenceNumber;
        private          IdToken?               idTokenToReport;
        private          Reservation_Id?        reservationToReport;
        private          Boolean                remoteStartToReport;
        private          StopTransactionReason? authorizationEndedBy;
        private          Decimal?               energyLimit;
        private          Boolean                isEnergyWithheld;

        /// <summary>
        /// Whether the EVSE is being reset, and whether there is no energy after it was.
        /// </summary>
        private          Boolean                isInterrupted;
        private          Boolean                isWithoutEnergy;

        private          TimeSpan               timeSpentCharging;
        private          DateTimeOffset?        chargingSince;

        #endregion

        #region Properties

        /// <summary>
        /// The hardware, as far as it was told.
        /// </summary>
        public EVSEFacts            Facts            { get; private set; }

        /// <summary>
        /// How far the authorization has come.
        /// </summary>
        public AuthorizationStates  Authorization    { get; private set; }

        /// <summary>
        /// The charging state.
        /// </summary>
        public ChargingStates       ChargingState    { get; private set; } = ChargingStates.Idle;

        /// <summary>
        /// For how long energy was transferred so far.
        /// </summary>
        public TimeSpan             TimeSpentCharging
            => timeSpentCharging + (now() - chargingSince ?? TimeSpan.Zero);

        /// <summary>
        /// The transaction under way, if any.
        /// </summary>
        public Transaction_Id?      TransactionId    { get; private set; }

        /// <summary>
        /// Who is authorized, or was before within this transaction.
        /// </summary>
        public IdToken?             IdToken          { get; private set; }

        /// <summary>
        /// The group this identification token belongs to.
        /// </summary>
        public IdToken?             GroupIdToken     { get; private set; }

        /// <summary>
        /// The remote start the authorization goes back to.
        /// </summary>
        public RemoteStart_Id?      RemoteStartId    { get; private set; }

        /// <summary>
        /// Whether a transaction may start. Where it may not, nothing is charged either, and
        /// what would have started one still does later on: see <see cref="MayStartNow"/>.
        /// </summary>
        public Boolean              MayStart         { get; private set; } = true;

        /// <summary>
        /// Whether somebody is authorized, and the EV is awaited: not longer than EVConnectionTimeOut.
        /// </summary>
        public Boolean              AwaitsTheEV
            => Authorization == AuthorizationStates.Authorized && !Facts.IsEVConnected;

        #endregion

        #region Constructor(s)

        /// <summary>
        /// The transactions of an EVSE.
        /// </summary>
        /// <param name="Settings">When transactions start and end. Read anew each time.</param>
        /// <param name="Now">The time.</param>
        /// <param name="NewTransactionId">Where the identifications of transactions come from.</param>
        public TransactionStateMachine(TxCtrlr                Settings,
                                       Func<DateTimeOffset>   Now,
                                       Func<Transaction_Id>?  NewTransactionId   = null)
        {
            this.settings          = Settings;
            this.now               = Now;
            this.newTransactionId  = NewTransactionId ?? (() => Transaction_Id.NewRandom);
        }

        #endregion


        #region HardwareChanged(Facts, SignsMeterValues = false)

        /// <summary>
        /// The parking bay, the cable, the EV or the EVSE changed: one of them at a time.
        /// </summary>
        /// <param name="Facts">The hardware from now on.</param>
        /// <param name="SignsMeterValues">Whether the energy meter signs its values, as DataSigned asks for.</param>
        public IEnumerable<TransactionStep> HardwareChanged(EVSEFacts  Facts,
                                                            Boolean    SignsMeterValues   = false)
        {

            // Whatever happens during a reset is found afterwards.
            if (isInterrupted)
                return [];

            var before  = this.Facts;
            this.Facts  = Facts;

            if (before.IsEVConnected && !Facts.IsEVConnected)
            {

                // E09.FR.01: whoever plugs in again has to be authorized again.
                if (settings.StopTxOnEVSideDisconnect)
                    EndAuthorization(StopTransactionReason.EVDisconnected);

                return Report(
                           TriggerReason.EVCommunicationLost,
                           StopTransactionReason.EVDisconnected,
                           IsAnEnd: Authorization != AuthorizationStates.Authorized
                       );

            }

            if (!before.IsEVConnected && Facts.IsEVConnected)
                return Report(TriggerReason.CablePluggedIn, SignsMeterValues: SignsMeterValues);

            if (!before.IsParkingBayOccupied && Facts.IsParkingBayOccupied)
                return Report(TriggerReason.EVDetected);

            if (before.IsParkingBayOccupied && !Facts.IsParkingBayOccupied)
                return Report(
                           TriggerReason.EVDeparted,
                           StopTransactionReason.EVDisconnected
                       );

            return Report(
                       null,
                       Facts.IsEVSuspended && !Facts.IsEVSESuspended && !Facts.IsEnergyLimitReached
                           ? StopTransactionReason.StoppedByEV
                           : null
                   );

        }

        #endregion

        #region Authorize(IdToken, ...)

        /// <summary>
        /// Somebody was authorized to charge.
        /// </summary>
        /// <param name="IdToken">Who.</param>
        /// <param name="GroupIdToken">The group that belongs to it.</param>
        /// <param name="RemoteStartId">The remote start, unless the authorization was a local one.</param>
        /// <param name="ReservationId">The reservation that is used with it.</param>
        /// <param name="SignsMeterValues">Whether the energy meter signs its values, as DataSigned asks for.</param>
        public IEnumerable<TransactionStep> Authorize(IdToken          IdToken,
                                                      IdToken?         GroupIdToken       = null,
                                                      RemoteStart_Id?  RemoteStartId      = null,
                                                      Reservation_Id?  ReservationId      = null,
                                                      Boolean          SignsMeterValues   = false)
        {

            if (Authorization == AuthorizationStates.Authorized)
                return [];

            Authorization         = AuthorizationStates.Authorized;

            this.IdToken          = IdToken;
            this.GroupIdToken     = GroupIdToken;
            this.RemoteStartId    = RemoteStartId;

            idTokenToReport       = IdToken;
            reservationToReport   = ReservationId;
            remoteStartToReport   = RemoteStartId.HasValue;

            authorizationEndedBy  = null;
            energyLimit           = null;
            isEnergyWithheld      = false;

            // An EV that stayed after its transaction can begin another one.
            if (TransactionId is null)
                begun = [.. points];

            return Report(
                       RemoteStartId.HasValue
                           ? TriggerReason.RemoteStart
                           : TriggerReason.Authorized,
                       SignsMeterValues: SignsMeterValues
                   );

        }

        #endregion

        #region StopAuthorized(TriggerReason, StoppedReason, IdToken = null)

        /// <summary>
        /// Whoever may do so wants the charging to stop: the EV driver (E07), or the CSMS (F03).
        /// </summary>
        /// <param name="TriggerReason">StopAuthorized or RemoteStop.</param>
        /// <param name="StoppedReason">Why the transaction ends, now or later.</param>
        /// <param name="IdToken">The identification token that was presented for it.</param>
        public IEnumerable<TransactionStep> StopAuthorized(TriggerReason          TriggerReason,
                                                           StopTransactionReason  StoppedReason,
                                                           IdToken?               IdToken   = null)
        {

            EndAuthorization(StoppedReason, IsRequested: true);

            if (IdToken is not null && TransactionId.HasValue)
                idTokenToReport = IdToken;

            // A vehicle takes no energy any more before it says so (TC_E_46).
            return Report(
                       TriggerReason,
                       IsAnEnd:  true,
                       AtOnce:   StoppedReason == StopTransactionReason.StoppedByEV
                   );

        }

        #endregion

        #region IsNotAccepted(MeterReading)

        /// <summary>
        /// The CSMS does not accept the identification token of the transaction (E05).
        /// </summary>
        /// <param name="MeterReading">The energy meter in Wh.</param>
        public IEnumerable<TransactionStep> IsNotAccepted(Decimal MeterReading)
        {

            if (Authorization != AuthorizationStates.Authorized || TransactionId is null)
                return [];

            // E05.FR.09, E05.FR.10
            if (settings.StopTxOnInvalidId ?? true)
            {

                EndAuthorization(StopTransactionReason.DeAuthorized, IsRequested: true);

                return Report(
                           TriggerReason.Deauthorized,
                           IsAnEnd:  true,
                           AtOnce:   true
                       );

            }

            // E05.FR.02, E05.FR.03: the transaction stays authorized, and gets no energy but this.
            energyLimit = MeterReading + (settings.MaxEnergyOnInvalidId?.Value ?? 0);

            return MeterChanged(MeterReading);

        }

        #endregion

        #region TariffIsNotAccepted()

        /// <summary>
        /// The EV driver does not accept the tariff: nobody is authorized any more, and a stop
        /// point may end the transaction (I07.FR.30, I07.FR.31, I08.FR.20, I08.FR.21).
        /// </summary>
        public IEnumerable<TransactionStep> TariffIsNotAccepted()
        {

            if (Authorization != AuthorizationStates.Authorized)
                return [];

            var isUnderWay = TransactionId.HasValue;

            EndAuthorization(StopTransactionReason.DeAuthorized, IsRequested: isUnderWay);

            return isUnderWay
                       ? Report(
                             TriggerReason.TariffNotAccepted,
                             IsAnEnd:  true,
                             AtOnce:   true
                         )
                       : [];

        }

        #endregion

        #region MeterChanged(MeterReading)

        /// <summary>
        /// The energy meter shows something else.
        /// </summary>
        /// <param name="MeterReading">The energy meter in Wh.</param>
        public IEnumerable<TransactionStep> MeterChanged(Decimal MeterReading)
        {

            if (energyLimit is null || MeterReading < energyLimit)
                return [];

            energyLimit       = null;
            isEnergyWithheld  = true;

            return Report(null, StopTransactionReason.DeAuthorized);

        }

        #endregion

        #region EVDidNotConnect()

        /// <summary>
        /// The EV was not connected within EVConnectionTimeOut (E03.FR.05, F02.FR.07, F02.FR.08, E10.FR.02).
        /// </summary>
        public IEnumerable<TransactionStep> EVDidNotConnect()
        {

            if (!AwaitsTheEV)
                return [];

            EndAuthorization(StopTransactionReason.Timeout);

            return Report(
                       TriggerReason.EVConnectTimeout,
                       IsAnEnd:     true,
                       IsTheEnd:    !settings.TxStopPoint.Contains(TxStopPoint.ParkingBayOccupancy)
                   );

        }

        #endregion

        #region Abort(TriggerReason, StoppedReason)

        /// <summary>
        /// The transaction ends, whatever its stop points are: at a fault (E06.FR.16), or at a reset (B12.FR.04).
        /// </summary>
        public IEnumerable<TransactionStep> Abort(TriggerReason          TriggerReason,
                                                  StopTransactionReason  StoppedReason)
        {

            authorizationEndedBy = null;
            EndAuthorization(StoppedReason, IsRequested: true);

            return Report(TriggerReason, IsTheEnd: true);

        }

        #endregion

        #region MeterValuesAreDue(TriggerReason = null, OperationMode = null)

        /// <summary>
        /// It is time to tell the CSMS the meter values of the transaction.
        /// </summary>
        /// <param name="TriggerReason">Why it is: MeterValuePeriodic where nothing is said.</param>
        /// <param name="OperationMode">The operation mode, where this is another one now.</param>
        public IEnumerable<TransactionStep> MeterValuesAreDue(TriggerReason?  TriggerReason   = null,
                                                              OperationMode?  OperationMode   = null)

            => TransactionId.HasValue && !isInterrupted
                   ? [ Step(TransactionEvents.Updated, TriggerReason ?? OCPPv2_1.TriggerReason.MeterValuePeriodic) with { OperationMode = OperationMode } ]
                   : [];

        #endregion

        #region Interrupt() / Resume(AllowEnergyTransfer, Facts)

        /// <summary>
        /// A reset interrupts the transaction, and does not end it (B13.FR.04, B13.FR.10, B13.FR.20).
        /// </summary>
        /// <param name="Unexpectedly">Whether there was no time to say so, as with a loss of power (E17).</param>
        public IEnumerable<TransactionStep> Interrupt(Boolean Unexpectedly = false)
        {

            if (TransactionId is null || isInterrupted)
                return [];

            TransactionStep[] steps = Unexpectedly
                                          ? []
                                          : [ Step(TransactionEvents.Updated, TriggerReason.ResetCommand) ];

            isInterrupted  = true;

            if (chargingSince is DateTimeOffset since)
            {
                timeSpentCharging  += now() - since;
                chargingSince       = null;
            }

            return steps;

        }

        /// <summary>
        /// The reset is over, and the transaction goes on where it was interrupted (B13.FR.12, B13.FR.23, B13.FR.30).
        /// </summary>
        /// <param name="AllowEnergyTransfer">Whether there is energy again, where there was some before (B13.FR.13, B13.FR.14, B13.FR.24, B13.FR.25).</param>
        /// <param name="Facts">The hardware as it is now. What changed meanwhile counts as if it had just happened.</param>
        public IEnumerable<TransactionStep> Resume(Boolean    AllowEnergyTransfer,
                                                   EVSEFacts  Facts)
        {

            if (!isInterrupted)
                return [];

            isInterrupted     = false;
            isWithoutEnergy  |= !AllowEnergyTransfer;

            // A cable that is gone ends this, or not, as it does at any other time.
            if (this.Facts.IsEVConnected && !Facts.IsEVConnected)
            {

                SetChargingState(ChargingStates.Idle);

                return [
                           Step(TransactionEvents.Updated, TriggerReason.TxResumed),
                           .. HardwareChanged(Facts)
                       ];

            }

            var chargingState = ChargingStateOfTheFacts();

            if (chargingState == ChargingStates.Charging)
                chargingSince = now();

            SetChargingState(chargingState);

            return [
                       Step(TransactionEvents.Updated, TriggerReason.TxResumed),
                       .. HardwareChanged(Facts)
                   ];

        }

        #endregion

        #region MayStartNow(MayStart)

        /// <summary>
        /// From now on transactions may start, or may not.
        /// </summary>
        public IEnumerable<TransactionStep> MayStartNow(Boolean MayStart)
        {

            if (this.MayStart == MayStart)
                return [];

            this.MayStart = MayStart;

            return MayStart && TransactionId is null
                       ? Report(
                             Authorization == AuthorizationStates.Authorized && !settings.IsOnlyEVConnected
                                 ? RemoteStartId.HasValue
                                       ? TriggerReason.RemoteStart
                                       : TriggerReason.Authorized
                                 : Facts.IsEVConnected
                                       ? TriggerReason.CablePluggedIn
                                       : TriggerReason.EVDetected
                         )
                       : [];

        }

        #endregion


        #region (private) EndAuthorization(Because, IsRequested = false) / ForgetAuthorization()

        /// <summary>
        /// The authorization is over. The first reason stays the one the transaction ends for,
        /// whatever ends it in the end.
        /// </summary>
        /// <param name="IsRequested">Whether somebody wants the charging to stop, rather than something having happened.</param>
        private void EndAuthorization(StopTransactionReason  Because,
                                      Boolean                IsRequested   = false)
        {

            if (TransactionId is null)
            {
                ForgetAuthorization();
                return;
            }

            if (Authorization == AuthorizationStates.Authorized || IsRequested)
                authorizationEndedBy ??= Because;

            // This ends a transaction with such a stop point even where nobody was authorized
            // yet, or no energy was transferred.
            if (IsRequested)
            {
                points.Add(OCPPv2_1.TxStartPoint.Authorized);
                points.Add(OCPPv2_1.TxStartPoint.EnergyTransfer);
            }

            if (Authorization == AuthorizationStates.Authorized)
                Authorization = AuthorizationStates.Ended;

            isInterrupted     = false;

            energyLimit       = null;
            isEnergyWithheld  = false;

        }

        /// <summary>
        /// Nobody is authorized, and nothing of whoever was goes into another transaction.
        /// </summary>
        private void ForgetAuthorization()
        {

            Authorization         = AuthorizationStates.AwaitingAuthorization;

            IdToken               = null;
            GroupIdToken          = null;
            RemoteStartId         = null;

            idTokenToReport       = null;
            reservationToReport   = null;
            remoteStartToReport   = false;

            authorizationEndedBy  = null;
            energyLimit           = null;
            isEnergyWithheld      = false;

        }

        #endregion

        #region (private) Report(TriggerReason, StoppedReason = null, ...)

        /// <summary>
        /// Something happened: set the power switch, and say what is to be told of both.
        /// </summary>
        /// <param name="TriggerReason">What happened, or null where the CSMS is told of the charging state only.</param>
        /// <param name="StoppedReason">Why the transaction ends if this ends it, unless its authorization ended before.</param>
        /// <param name="IsAnEnd">Whether the transaction ends where no stop point holds that could end it later on.</param>
        /// <param name="IsTheEnd">Whether the transaction ends whatever its stop points are.</param>
        /// <param name="AtOnce">Whether the power switch is part of what happened.</param>
        /// <param name="SignsMeterValues">Whether the energy meter signs its values.</param>
        private List<TransactionStep> Report(TriggerReason?          TriggerReason,
                                             StopTransactionReason?  StoppedReason      = null,
                                             Boolean                 IsAnEnd            = false,
                                             Boolean                 IsTheEnd           = false,
                                             Boolean                 AtOnce             = false,
                                             Boolean                 SignsMeterValues   = false)
        {

            var steps = new List<TransactionStep>();

            if (TriggerReason.HasValue)
            {

                SetChargingState(
                    AtOnce
                        ? ChargingStateOfTheFacts()
                        : !Facts.IsEVConnected
                              ? ChargingStates.Idle
                              : ChargingState == ChargingStates.Idle
                                    ? ChargingStates.EVConnected
                                    : ChargingState
                );

                if (Follow(steps, TriggerReason.Value, StoppedReason, IsAnEnd, IsTheEnd))
                    return steps;

                // The first signed meter value comes before the power, and is worth telling
                // only where a transaction starts with it.
                if (SignsMeterValues      &&
                    TransactionId is null &&
                    points.Contains(OCPPv2_1.TxStartPoint.PowerPathClosed))
                {
                    points.Add(OCPPv2_1.TxStartPoint.DataSigned);
                    begun. Add(OCPPv2_1.TxStartPoint.DataSigned);
                    Start(steps, OCPPv2_1.TriggerReason.SignedDataReceived);
                }

            }

            var chargingState = ChargingStateOfTheFacts();

            if (chargingState != ChargingState)
            {
                SetChargingState(chargingState);

                Follow(
                    steps,

                    // S04.FR.06
                    chargingState == ChargingStates.SuspendedEVSE && Facts.IsEnergyLimitReached
                        ? OCPPv2_1.TriggerReason.EnergyLimitReached
                        : OCPPv2_1.TriggerReason.ChargingStateChanged,

                    StoppedReason,
                    IsAnEnd:   false,
                    IsTheEnd:  false
                );

            }

            return steps;

        }

        #endregion

        #region (private) Follow(Steps, TriggerReason, StoppedReason, IsAnEnd, IsTheEnd)

        /// <summary>
        /// Start, go on with or end the transaction, whichever the points say.
        /// </summary>
        /// <returns>Whether the transaction ended.</returns>
        private Boolean Follow(List<TransactionStep>   Steps,
                               TriggerReason           TriggerReason,
                               StopTransactionReason?  StoppedReason,
                               Boolean                 IsAnEnd,
                               Boolean                 IsTheEnd)
        {

            var before  = points;
            points      = PointsThatHold();

            begun.UnionWith    (points.Except(before));
            begun.IntersectWith(points);

            if (TransactionId is null)
            {
                Start(Steps, TriggerReason);
                return false;
            }

            var stopPoints = StopPoints().ToArray();

            if (!IsTheEnd &&
                !stopPoints.Any(point => before.Contains(point) && !points.Contains(point)) &&
               (!IsAnEnd || stopPoints.Any(points.Contains)))
            {
                Steps.Add(Step(TransactionEvents.Updated, TriggerReason));
                return false;
            }

            // Nobody is authorized any more, and there is no power (part 2, 2.7.6.2).
            Authorization = AuthorizationStates.AwaitingAuthorization;

            SetChargingState(Facts.IsEVConnected
                                 ? ChargingStates.EVConnected
                                 : ChargingStates.Idle);

            Steps.Add(Step(TransactionEvents.Ended,
                           TriggerReason,
                           authorizationEndedBy ?? StoppedReason ?? StopTransactionReason.Other));

            TransactionId    = null;
            isWithoutEnergy  = false;
            ForgetAuthorization();

            points         = PointsThatHold();
            begun          = [];

            return true;

        }

        #endregion

        #region (private) Start(Steps, TriggerReason)

        /// <summary>
        /// Start a transaction, where one of the start points has begun to hold.
        /// </summary>
        private void Start(List<TransactionStep>  Steps,
                           TriggerReason          TriggerReason)
        {

            // There is no energy without a transaction, whatever the start points are.
            if (!MayStart ||
               (!settings.TxStartPoint.Any(begun.Contains) && ChargingState != ChargingStates.Charging))
            {
                return;
            }

            TransactionId         = newTransactionId();
            nextSequenceNumber    = 0;
            timeSpentCharging     = TimeSpan.Zero;
            chargingSince         = ChargingState == ChargingStates.Charging
                                        ? now()
                                        : null;
            begun                 = [];

            Steps.Add(Step(TransactionEvents.Started,
                           remoteStartToReport && TriggerReason != OCPPv2_1.TriggerReason.SignedDataReceived
                               ? OCPPv2_1.TriggerReason.RemoteStart
                               : TriggerReason));

        }

        #endregion

        #region (private) Step(EventType, TriggerReason, StoppedReason = null)

        private TransactionStep Step(TransactionEvents       EventType,
                                     TriggerReason           TriggerReason,
                                     StopTransactionReason?  StoppedReason   = null)
        {

            var timestamp  = now();

            var step       = new TransactionStep(
                                 EventType,
                                 TriggerReason,
                                 nextSequenceNumber++,
                                 TransactionId!.Value,
                                 timestamp,
                                 ChargingState,
                                 timeSpentCharging + (timestamp - chargingSince ?? TimeSpan.Zero),
                                 StoppedReason,
                                 RemoteStartId,
                                 idTokenToReport,
                                 reservationToReport
                             );

            idTokenToReport      = null;
            reservationToReport  = null;
            remoteStartToReport  = false;

            return step;

        }

        #endregion

        #region ClockWasSet(By)

        /// <summary>
        /// The clock was wrong, and is right now: this is no time that was spent charging.
        /// </summary>
        /// <param name="By">By how much it was set.</param>
        public void ClockWasSet(TimeSpan By)
            => chargingSince += By;

        #endregion

        #region (private) SetChargingState(ChargingState)

        private void SetChargingState(ChargingStates ChargingState)
        {

            if (this.ChargingState == ChargingState)
                return;

            if (chargingSince is DateTimeOffset since)
            {
                timeSpentCharging  += now() - since;
                chargingSince       = null;
            }

            if (ChargingState == ChargingStates.Charging)
                chargingSince       = now();

            this.ChargingState = ChargingState;

        }

        #endregion

        #region (private) ChargingStateOfTheFacts() / PointsThatHold() / StopPoints()

        /// <summary>
        /// The charging state once the power switch is where it belongs.
        /// </summary>
        /// <remarks>
        /// An EV that has not said yet whether it wants energy is just connected.
        /// </remarks>
        private ChargingStates ChargingStateOfTheFacts()

            => !Facts.IsEVConnected
                   ? ChargingStates.Idle

                   : Authorization != AuthorizationStates.Authorized || (TransactionId is null && !MayStart)
                         ? ChargingStates.EVConnected

                         : Facts.IsEVSESuspended || Facts.IsEnergyLimitReached || isEnergyWithheld
                               ? ChargingStates.SuspendedEVSE

                               : Facts.IsEVSuspended
                                     ? ChargingStates.SuspendedEV

                                     : Facts.IsEVReady
                                           ? isWithoutEnergy
                                                 ? ChargingStates.SuspendedEVSE
                                                 : ChargingStates.Charging
                                           : ChargingStates.EVConnected;


        private HashSet<TxStartPoint> PointsThatHold()
        {

            var held          = new HashSet<TxStartPoint>();
            var isAuthorized  = Authorization == AuthorizationStates.Authorized;

            if (Facts.IsParkingBayOccupied)
                held.Add(OCPPv2_1.TxStartPoint.ParkingBayOccupancy);

            if (Facts.IsEVConnected)
                held.Add(OCPPv2_1.TxStartPoint.EVConnected);

            if (isAuthorized)
                held.Add(OCPPv2_1.TxStartPoint.Authorized);

            if (Facts.IsEVConnected && isAuthorized)
                held.Add(OCPPv2_1.TxStartPoint.PowerPathClosed);

            if (ChargingState == ChargingStates.Charging)
                held.Add(OCPPv2_1.TxStartPoint.EnergyTransfer);

            return held;

        }


        /// <summary>
        /// The points that end the transaction once they no longer hold. PowerPathClosed is
        /// exactly the same as EVConnected and Authorized, and DataSigned has no meaning here
        /// (part 2, 2.7.6.2).
        /// </summary>
        private IEnumerable<TxStartPoint> StopPoints()
        {

            foreach (var point in settings.TxStopPoint)
            {

                if (point == TxStopPoint.PowerPathClosed)
                {
                    yield return OCPPv2_1.TxStartPoint.EVConnected;
                    yield return OCPPv2_1.TxStartPoint.Authorized;
                }

                else if (point != TxStopPoint.DataSigned)
                    yield return OCPPv2_1.TxStartPoint.Parse(point.ToString());

            }

        }

        #endregion


        #region (override) ToString()

        public override String ToString()

            => $"{Authorization}, {ChargingState}{(TransactionId.HasValue ? $", transaction {TransactionId}" : "")}";

        #endregion

    }

}
