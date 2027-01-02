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

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    #region (record) CostDisplay

    /// <summary>
    /// What an EV driver is to see at an EVSE about prices and costs (I01 - I06, I07.FR.14).
    /// </summary>
    /// <param name="Messages">What there is to read, in all known languages.</param>
    /// <param name="Tariff">The tariff, or null when none is known.</param>
    /// <param name="Cost">What the transaction costs including taxes, or null as long as nobody knows. Zero is for free.</param>
    /// <param name="Currency">The currency of the costs.</param>
    /// <param name="IsFinal">Whether the transaction is over.</param>
    public sealed record CostDisplay(IReadOnlyList<MessageContent>  Messages,
                                     Tariff?                        Tariff,
                                     Decimal?                       Cost,
                                     Currency                       Currency,
                                     Boolean                        IsFinal);

    #endregion


    /// <summary>
    /// The tariffs of a charging station, and what its transactions cost (I01 - I12).
    /// </summary>
    /// <remarks>
    /// Whatever happens at an EVSE comes from <see cref="ChargingStationTransactions"/>, which
    /// holds its lock of the EVSE then. Nothing here waits for anything, and nothing here calls
    /// something else while it holds its own lock.
    /// </remarks>
    public sealed class ChargingStationTariffs : IDisposable
    {

        #region (private class) Installed / Agreement / Shown

        /// <summary>
        /// A default tariff at an EVSE.
        /// </summary>
        private sealed record Installed(EVSE_Id  EVSEId,
                                        Tariff   Tariff);


        /// <summary>
        /// Somebody is authorized at an EVSE, and this is what it costs.
        /// </summary>
        private sealed class Agreement(IdToken          IdToken,
                                       Tariff?          Tariff,
                                       TariffKind       Kind,
                                       DateTimeOffset?  ReservedSince)
        {

            public IdToken            IdToken          { get; }      = IdToken;
            public Tariff?            Tariff           { get; set; } = Tariff;
            public TariffKind         Kind             { get; set; } = Kind;
            public DateTimeOffset?    ReservedSince    { get; }      = ReservedSince;

            public Transaction_Id?    TransactionId    { get; set; }
            public TransactionCosts?  Costs            { get; set; }

            /// <summary>
            /// Whether the CSMS knows which tariff this is (I07.FR.32).
            /// </summary>
            public Boolean            IsTold           { get; set; }

            /// <summary>
            /// Whether the CSMS knows that its costs cannot be calculated.
            /// </summary>
            public Boolean            HasFailed        { get; set; }

            public ITimer?            Reports          { get; set; }
            public ITimer?            Looks            { get; set; }

        }


        /// <summary>
        /// What is on the display of an EVSE.
        /// </summary>
        private sealed class Shown
        {
            public IReadOnlyList<MessageContent>  Messages         { get; set; } = [];
            public Tariff?                        Tariff           { get; set; }
            public Transaction_Id?                TransactionId    { get; set; }
            public Decimal?                       Cost             { get; set; }
            public Currency?                      Currency         { get; set; }
            public Boolean                        IsFinal          { get; set; }
        }

        #endregion

        #region Data

        private readonly TestChargingStationNode                                      station;
        private readonly Lock                                                         tariffsLock  = new();
        private readonly List<Installed>                                              defaults     = [];

        // The tariffs the CSMS has for somebody.
        private readonly Dictionary<String, Tariff>                                   ofDrivers    = [];

        private readonly Dictionary<EVSE_Id, Agreement>                               agreements   = [];
        private readonly Dictionary<EVSE_Id, Shown>                                   shown        = [];

        #endregion

        #region Properties

        /// <summary>
        /// The TariffCostCtrlr of the station.
        /// </summary>
        public TariffCostCtrlr Settings { get; }

        private Boolean CalculatesCosts
            => Settings.TariffEnabled && Settings.CostEnabled;

        #endregion

        #region Events

        /// <summary>
        /// An EV driver is to see something else.
        /// </summary>
        public event Action<EVSE_Id, CostDisplay>? OnDisplay;

        #endregion

        #region Constructor(s)

        internal ChargingStationTariffs(TestChargingStationNode  ChargingStation,
                                        TariffCostCtrlr          Settings)
        {

            this.station      = ChargingStation;
            this.Settings     = Settings;

            Settings.Changed  = () => {

                lock (tariffsLock)
                    foreach (var (evseId, agreement) in agreements)
                        if (agreement.Costs is not null)
                            StartTimers(evseId, agreement);

                foreach (var evse in station.EVSEs)
                    Display(evse.Id);

            };

        }

        #endregion


        #region (private static) KeyOf(IdToken) / InfoOf(IdToken, Type)

        private static String KeyOf(IdToken IdToken)
            => $"{IdToken.Type} {IdToken.Value}";

        private static String? InfoOf(IdToken IdToken, String Type)
            => IdToken.AdditionalInfos.FirstOrDefault(info => String.Equals(info.Type, Type, StringComparison.OrdinalIgnoreCase))?.AdditionalIdToken;

        #endregion

        #region (private) WhyNot(Tariff)

        /// <summary>
        /// Why this station cannot use a tariff, or null when it can.
        /// </summary>
        private StatusInfo? WhyNot(Tariff Tariff)
        {

            var counts      = new[] {
                                  Tariff.Energy?.          Prices.Count(),
                                  Tariff.ChargingTime?.    Prices.Count(),
                                  Tariff.IdleTime?.        Prices.Count(),
                                  Tariff.FixedFee?.        Prices.Count(),
                                  Tariff.ReservationTime?. Prices.Count(),
                                  Tariff.ReservationFixed?.Prices.Count()
                              };

            if (counts.Any(count => count > Settings.MaxElements))
                return new StatusInfo("TooManyElements", $"There may be {Settings.MaxElements} prices for each of them at most!");

            if (!Settings.ConditionsSupported &&
                (Tariff.Energy?.          Prices.Any(price => price.Conditions is not null) == true ||
                 Tariff.ChargingTime?.    Prices.Any(price => price.Conditions is not null) == true ||
                 Tariff.IdleTime?.        Prices.Any(price => price.Conditions is not null) == true ||
                 Tariff.FixedFee?.        Prices.Any(price => price.Conditions is not null) == true ||
                 Tariff.ReservationTime?. Prices.Any(price => price.Conditions is not null) == true ||
                 Tariff.ReservationFixed?.Prices.Any(price => price.Conditions is not null) == true))
            {
                return new StatusInfo("UnsupportedParam", "No price may have conditions!");
            }

            if (counts.All(count => count is null or 0))
                return new StatusInfo("InvalidValue", "There is no price in this tariff!");

            // This is no part of OCPP, and nobody could check the costs.
            if (Tariff.Energy?.          Prices.Any(price => price.StepSize.HasValue) == true ||
                Tariff.ChargingTime?.    Prices.Any(price => price.StepSize.HasValue) == true ||
                Tariff.IdleTime?.        Prices.Any(price => price.StepSize.HasValue) == true ||
                Tariff.ReservationTime?. Prices.Any(price => price.StepSize.HasValue) == true)
            {
                return new StatusInfo("InvalidValue", "A stepSize is not supported!");
            }

            return null;

        }

        #endregion


        #region (internal) SetDefaultTariff(Request)

        /// <summary>
        /// This is the tariff of whoever has none of its own (I07).
        /// </summary>
        internal (TariffSetStatus Status, StatusInfo? StatusInfo) SetDefaultTariff(CSMS.SetDefaultTariffRequest Request)
        {

            // I07.FR.02, I07.FR.03, I07.FR.05
            if (WhyNot(Request.Tariff) is StatusInfo reason)
                return (reason.ReasonCode switch {
                            "TooManyElements"   => TariffSetStatus.TooManyElements,
                            "UnsupportedParam"  => TariffSetStatus.ConditionNotSupported,
                            _                   => TariffSetStatus.Rejected
                        },
                        reason);

            // I07.FR.06
            var evseIds = Request.EVSEId.Value == 0
                              ? station.EVSEs.Select(evse => evse.Id).ToArray()
                              : station.TryGetEVSE(Request.EVSEId, out _)
                                    ? [ Request.EVSEId ]
                                    : [];

            if (evseIds.Length == 0)
                return (TariffSetStatus.Rejected, new StatusInfo("UnknownEvse", $"There is no EVSE {Request.EVSEId}!"));

            lock (tariffsLock)
            {

                // I07.FR.04: also where it is only used by a transaction. Its costs refer to it.
                if (defaults.         Any(one => one.Tariff. Id == Request.Tariff.Id) ||
                    agreements.Values.Any(one => one.Tariff?.Id == Request.Tariff.Id))
                {
                    return (TariffSetStatus.DuplicateTariffId, new StatusInfo("DuplicateTariffId", $"There is a tariff '{Request.Tariff.Id}' already!"));
                }

                // I07.FR.11, I07.FR.12
                foreach (var evseId in evseIds)
                {

                    // From now on: it replaces everything that is valid now (I07.FR.22).
                    if (Request.Tariff.ValidFrom is null)
                        defaults.RemoveAll(one => one.EVSEId == evseId && !(one.Tariff.ValidFrom > station.Now));

                    defaults.Add(new Installed(evseId, Request.Tariff));

                }

                ReplaceTheOldOnes();

            }

            // I07.FR.13
            station.Memory?.Save();

            foreach (var evseId in evseIds)
                Display(evseId);

            return (TariffSetStatus.Accepted, null);

        }

        #endregion

        #region (private) ReplaceTheOldOnes() / DefaultTariffOf(EVSEId)

        /// <summary>
        /// Of all tariffs that are valid at an EVSE by now, the one that became so last remains
        /// (I07.FR.18 - I07.FR.23). Transactions keep the tariff they have (I07.FR.24).
        /// </summary>
        private void ReplaceTheOldOnes()
        {

            var now = station.Now;

            foreach (var valid in defaults.Where  (one => !(one.Tariff.ValidFrom > now)).
                                           GroupBy(one => one.EVSEId).
                                           ToArray())
            {

                var last = valid.OrderBy(one => one.Tariff.ValidFrom ?? DateTimeOffset.MinValue).Last();

                foreach (var one in valid)
                    if (!ReferenceEquals(one, last))
                        defaults.Remove(one);

            }

        }

        private Tariff? DefaultTariffOf(EVSE_Id EVSEId)
        {

            ReplaceTheOldOnes();

            // I07.FR.18
            return defaults.FirstOrDefault(one => one.EVSEId == EVSEId && !(one.Tariff.ValidFrom > station.Now))?.Tariff;

        }

        #endregion

        #region (internal) GetTariffs(EVSEId)

        /// <summary>
        /// All tariffs, or those of an EVSE (I09).
        /// </summary>
        internal IReadOnlyList<TariffAssignment> GetTariffs(EVSE_Id? EVSEId)
        {

            var evseId = EVSEId?.Value > 0
                             ? EVSEId
                             : null;

            lock (tariffsLock)
            {

                ReplaceTheOldOnes();

                // I10.FR.07: a tariff that was cleared is there as long as somebody pays by it.
                var inUse = agreements.Where (one => one.Value.Tariff is not null).
                                       Select(one => (Tariff:   one.Value.Tariff!,
                                                      one.Value.Kind,
                                                      EVSEId:   one.Key,
                                                      // I09.FR.06
                                                      IsThere:  one.Value.TransactionId.HasValue || one.Value.Kind == TariffKind.DefaultTariff,
                                                      IdToken:  one.Value.Kind == TariffKind.DriverTariff
                                                                    ? (IdToken?) one.Value.IdToken
                                                                    : null));

                return [.. defaults.Select (one => (one.Tariff,
                                                    Kind:     TariffKind.DefaultTariff,
                                                    one.EVSEId,
                                                    IsThere:  true,
                                                    IdToken:  (IdToken?) null)).
                                    Concat (inUse).
                                    Where  (one => evseId is null || one.EVSEId == evseId).
                                    GroupBy(one => (one.Tariff.Id, one.Kind)).
                                    Select (one => new TariffAssignment(
                                                       one.Key.Id,
                                                       one.Key.Kind,
                                                       [.. one.Where(it => it.IsThere).Select(it => it.EVSEId).Distinct().Order() ],
                                                       [.. one.Select(it => it.IdToken).OfType<IdToken>().Select(idToken => idToken.Value).Distinct() ],
                                                       one.First().Tariff.ValidFrom
                                                   )) ];

            }

        }

        #endregion

        #region (internal) ClearTariffs(TariffIds, EVSEId)

        /// <summary>
        /// Forget default tariffs: all of them, those with the given ids, or those of an EVSE (I10).
        /// </summary>
        internal IReadOnlyList<ClearTariffsResult> ClearTariffs(IEnumerable<Tariff_Id>  TariffIds,
                                                                EVSE_Id?                EVSEId)
        {

            var       wanted   = TariffIds.ToHashSet();
            Installed[] cleared;

            lock (tariffsLock)
            {

                ReplaceTheOldOnes();

                cleared = [.. defaults.Where(one => (wanted.Count == 0           || wanted.Contains(one.Tariff.Id)) &&
                                                    (EVSEId?.Value is null or 0  || one.EVSEId == EVSEId)) ];

                foreach (var one in cleared)
                    defaults.Remove(one);

            }

            // I10.FR.06
            if (cleared.Length == 0)
                return [ new ClearTariffsResult(TariffClearStatus.NoTariff) ];

            station.Memory?.Save();

            foreach (var one in cleared)
                Display(one.EVSEId);

            var ids = cleared.Select(one => one.Tariff.Id).Distinct().ToArray();

            return [.. ids.               Select(id => new ClearTariffsResult(TariffClearStatus.Accepted, id)),
                    .. wanted.Except(ids).Select(id => new ClearTariffsResult(TariffClearStatus.NoTariff, id)) ];

        }

        #endregion

        #region (internal) MayChange(Request) / Change(EVSEId, Tariff)

        /// <summary>
        /// Whether a transaction may have another tariff (I11).
        /// </summary>
        internal (TariffChangeStatus Status, StatusInfo? StatusInfo, ChargingStationEVSE? EVSE) MayChange(CSMS.ChangeTransactionTariffRequest Request)
        {

            // I11.FR.02, I11.FR.03
            if (WhyNot(Request.Tariff) is StatusInfo reason)
                return (reason.ReasonCode switch {
                            "TooManyElements"   => TariffChangeStatus.TooManyElements,
                            "UnsupportedParam"  => TariffChangeStatus.ConditionNotSupported,
                            _                   => TariffChangeStatus.Rejected
                        },
                        reason,
                        null);

            // I11.FR.04
            var evse = station.EVSEs.FirstOrDefault(evse => evse.IsCharging && evse.TransactionId == Request.TransactionId);

            if (evse is null)
                return (TariffChangeStatus.TxNotFound, new StatusInfo("TxNotFound", $"There is no transaction '{Request.TransactionId}'!"), null);

            // I11.FR.05
            lock (tariffsLock)
                if (agreements.TryGetValue(evse.Id, out var agreement) &&
                    agreement.Tariff is Tariff tariff                  &&
                    tariff.Currency != Request.Tariff.Currency)
                {
                    return (TariffChangeStatus.NoCurrencyChange, new StatusInfo("InvalidValue", $"This transaction is paid in {tariff.Currency.ISOCode}!"), null);
                }

            return (TariffChangeStatus.Accepted, null, evse);

        }


        /// <summary>
        /// A transaction has another tariff from now on (I11.FR.07, I11.FR.08).
        /// </summary>
        internal void Change(ChargingStationEVSE      EVSE,
                             TransactionStateMachine  Machine,
                             Tariff                   Tariff)
        {

            lock (tariffsLock)
            {

                if (!agreements.TryGetValue(EVSE.Id, out var agreement))
                {

                    // Nobody is authorized: there is nobody who would pay.
                    if (Machine.Authorization != AuthorizationStates.Authorized || Machine.IdToken is null)
                        return;

                    agreements[EVSE.Id] = agreement = new Agreement(Machine.IdToken, null, TariffKind.DriverTariff, null) {
                                                          TransactionId = Machine.TransactionId
                                                      };

                }

                if (agreement.Costs is null)
                    Begin(EVSE, agreement, station.Now, Machine.ChargingState);

                GoOn(EVSE, agreement, station.Now, Machine.ChargingState);

                agreement.Costs!.ChangeTariff(Tariff);

                agreement.Tariff  = Tariff;
                agreement.Kind    = TariffKind.DriverTariff;
                agreement.IsTold  = false;

                ShownAt(EVSE.Id).Tariff = Tariff;

            }

            Display(EVSE.Id);

        }

        #endregion


        #region (internal) TheCSMSSaid(IdToken, Tariff)

        /// <summary>
        /// Somebody has a tariff of its own, or has none (I08).
        /// </summary>
        internal void TheCSMSSaid(IdToken  IdToken,
                                  Tariff?  Tariff)
        {

            lock (tariffsLock)
            {
                if (Tariff is null)
                    ofDrivers.Remove(KeyOf(IdToken));
                else
                    ofDrivers[KeyOf(IdToken)] = Tariff;
            }

            station.Memory?.Save();

            // I08.FR.30, I08.FR.35
            if (Tariff is not null)
            {
                var reason = WhyNotOfADriver(Tariff);
                ThereIsAProblem(reason is not null, reason);
            }

        }

        #endregion

        #region (private) WhyNotOfADriver(Tariff)

        /// <summary>
        /// A station that uses no tariffs cannot process this one either (TC_I_107, TC_I_108).
        /// </summary>
        private StatusInfo? WhyNotOfADriver(Tariff Tariff)

            => Settings.TariffEnabled
                   ? WhyNot(Tariff)
                   : new StatusInfo("NotEnabled", "This charging station does not use tariffs!");

        #endregion

        #region (private) TariffOf(IdToken) / (internal) ForgetTheDrivers()

        /// <summary>
        /// The tariff of somebody, as far as this is still known: as long as the authorization
        /// cache knows the identification token (I08.FR.05).
        /// </summary>
        private (Tariff? Tariff, StatusInfo? Reason) TariffOf(IdToken IdToken)
        {

            if (!ofDrivers.TryGetValue(KeyOf(IdToken), out var known))
                return (null, null);

            if (station.Authorization.CacheSettings.Enabled == true &&
                station.Authorization.InTheCache(IdToken) is null)
            {
                ofDrivers.Remove(KeyOf(IdToken));
                return (null, null);
            }

            return (known, WhyNotOfADriver(known));

        }

        /// <summary>
        /// The authorization cache was cleared.
        /// </summary>
        internal void ForgetTheDrivers()
        {
            lock (tariffsLock)
                ofDrivers.Clear();
        }

        #endregion

        #region (internal) MayCharge(IdToken)

        /// <summary>
        /// Whether somebody may charge, as far as this is a matter of the tariff (I08.FR.31).
        /// </summary>
        internal Boolean MayCharge(IdToken IdToken)
        {
            lock (tariffsLock)
            {

                if (TariffOf(IdToken).Reason is null ||
                    Settings.HandleFailedTariff != HandleFailedTariffs.Deauthorize)
                {
                    return true;
                }

                if (station.Authorization.CacheSettings.Enabled != true)
                    ofDrivers.Remove(KeyOf(IdToken));

                return false;

            }
        }

        #endregion

        #region (internal) BeginsWith(EVSE, IdToken, Reservation)

        /// <summary>
        /// Somebody is authorized at an EVSE.
        /// </summary>
        internal void BeginsWith(ChargingStationEVSE  EVSE,
                                 IdToken              IdToken,
                                 Reservation?         Reservation)
        {

            lock (tariffsLock)
            {

                // There is one tariff per transaction, also when somebody else goes on with it.
                if (agreements.TryGetValue(EVSE.Id, out var before))
                {

                    if (before.TransactionId.HasValue)
                        return;

                    End(EVSE.Id, before);

                }

                var (ofTheDriver, reason) = TariffOf(IdToken);

                if (reason is not null)
                    ofTheDriver = null;

                // I08.FR.33: the CSMS has to calculate it.
                var tariff = ofTheDriver ??
                             (Settings.TariffEnabled && (reason is null || Settings.HandleFailedTariff != HandleFailedTariffs.CentralCost)
                                  ? DefaultTariffOf(EVSE.Id)
                                  : null);

                agreements[EVSE.Id] = new Agreement(
                                          IdToken,
                                          tariff,
                                          ofTheDriver is not null
                                              ? TariffKind.DriverTariff
                                              : TariffKind.DefaultTariff,
                                          Reservation?.Created
                                      );

                // Nobody will look it up again.
                if (station.Authorization.CacheSettings.Enabled != true)
                    ofDrivers.Remove(KeyOf(IdToken));

                var shownAt            = ShownAt(EVSE.Id);
                shownAt.Tariff         = tariff;
                shownAt.TransactionId  = null;
                shownAt.Cost           = null;
                shownAt.Currency       = tariff?.Currency;
                shownAt.IsFinal        = false;

            }

        }

        #endregion

        #region (private) Begin(EVSE, Agreement, Timestamp, ChargingState) / StartTimers(...) / End(...)

        private void Begin(ChargingStationEVSE  EVSE,
                           Agreement            Agreement,
                           DateTimeOffset       Timestamp,
                           ChargingStates       ChargingState)
        {

            Agreement.Costs = new TransactionCosts(
                                  Agreement.Tariff,
                                  Timestamp,
                                  EVSE.MeterReading?.Value ?? 0,
                                  station.ClockSettings.TimeZone,
                                  PhasesOf(EVSE) == 0
                                      ? EVSEKinds.DC
                                      : EVSEKinds.AC,
                                  InfoOf(Agreement.IdToken, "PaymentBrand"),
                                  InfoOf(Agreement.IdToken, "PaymentRecognition"),
                                  Timestamp - Agreement.ReservedSince
                              );

            GoOn(EVSE, Agreement, Timestamp, ChargingState);

            StartTimers(EVSE.Id, Agreement);

        }


        private void StartTimers(EVSE_Id    EVSEId,
                                 Agreement  Agreement)
        {

            Agreement.Reports?.Dispose();
            Agreement.Looks?.  Dispose();

            // I12.FR.02, I12.FR.03
            Agreement.Reports  = CalculatesCosts && Settings.RunningCostEnabled
                                     ? station.Clock.CreateTimer(
                                           _ => station.Transactions.RunningCostsAreDue(EVSEId),
                                           null,
                                           Settings.CostInterval,
                                           Settings.CostInterval
                                       )
                                     : null;

            // I12.FR.31
            Agreement.Looks    = CalculatesCosts && Settings.TariffInterval > TimeSpan.Zero
                                     ? station.Clock.CreateTimer(
                                           _ => station.Transactions.LookAtTheHardware(EVSEId),
                                           null,
                                           Settings.TariffInterval,
                                           Settings.TariffInterval
                                       )
                                     : null;

        }


        private void End(EVSE_Id    EVSEId,
                         Agreement  Agreement)
        {
            Agreement.Reports?.Dispose();
            Agreement.Looks?.  Dispose();
            agreements.Remove(EVSEId);
        }

        #endregion

        #region (private) GoOn(EVSE, Agreement, Timestamp, ChargingState)

        private static Byte PhasesOf(ChargingStationEVSE EVSE)
            => ChargingInfrastructure.PhasesOf(EVSE);


        /// <summary>
        /// This is how it is at the EVSE by now.
        /// </summary>
        private static void GoOn(ChargingStationEVSE  EVSE,
                                 Agreement            Agreement,
                                 DateTimeOffset       Timestamp,
                                 ChargingStates       ChargingState)
        {

            var isCharging  = ChargingState == ChargingStates.Charging;
            var power       = isCharging
                                  ? EVSE.Power?.Value
                                  : 0;

            Agreement.Costs?.Continue(
                Timestamp,
                EVSE.MeterReading?.Value ?? 0,
                isCharging,
                power,
                // The sum of all phases (I12), for which there is no meter of its own.
                power / (PhasesOf(EVSE) == 0
                             ? ChargingSupply.DCVoltage
                             : ChargingSupply.ACVoltage)
            );

        }

        #endregion

        #region (internal) Tell(EVSE, Machine, Step)

        /// <summary>
        /// What a TransactionEvent says about tariff and costs.
        /// </summary>
        internal (Tariff_Id? TariffId, CostDetails? CostDetails) Tell(ChargingStationEVSE      EVSE,
                                                                      TransactionStateMachine  Machine,
                                                                      TransactionStep          Step)
        {

            CostDetails?  costDetails  = null;
            Tariff_Id?    tariffId     = null;
            Boolean?      isAProblem   = null;
            String?       failure      = null;

            lock (tariffsLock)
            {

                if (!agreements.TryGetValue(EVSE.Id, out var agreement) ||
                    (agreement.TransactionId.HasValue && agreement.TransactionId != Step.TransactionId))
                {
                    return (null, null);
                }

                agreement.TransactionId = Step.TransactionId;

                if (agreement.Costs is null)
                    Begin(EVSE, agreement, Step.Timestamp, Step.ChargingState);
                else
                    GoOn (EVSE, agreement, Step.Timestamp, Step.ChargingState);

                // I07.FR.32: once, and TC_I_101 wants to see it wherever there is only a cost update.
                if (agreement.Tariff is not null &&
                   (!agreement.IsTold || Step.TriggerReason == TriggerReason.RunningCost))
                {
                    tariffId          = agreement.Tariff.Id;
                    agreement.IsTold  = true;
                }

                var isTheEnd  = Step.EventType == TransactionEvents.Ended;
                var costs     = CalculatesCosts
                                    ? agreement.Costs!.Report(isTheEnd)
                                    : null;

                // I12.FR.01, I12.FR.02
                if (isTheEnd ||
                   (Settings.RunningCostEnabled && (Step.EventType     == TransactionEvents.Started ||
                                                    Step.TriggerReason == TriggerReason.RunningCost)))
                {
                    costDetails = costs;
                }

                // I12.FR.18, I12.FR.43
                if (costs?.FailureToCalculate == true && !agreement.HasFailed)
                {
                    isAProblem = agreement.HasFailed = true;
                    failure    = costs.FailureReason;
                }

                else if (isTheEnd && costs is not null && costs.FailureToCalculate != true)
                    isAProblem = false;

                var shownAt            = ShownAt(EVSE.Id);
                shownAt.TransactionId  = Step.TransactionId;
                shownAt.IsFinal        = isTheEnd;

                if (costs is not null && costs.FailureToCalculate != true)
                    shownAt.Cost       = costs.TotalCost.Total.IncludingTaxes;

            }

            if (isAProblem.HasValue)
                ThereIsAProblem(isAProblem.Value, new StatusInfo("InternalError", failure));

            Display(EVSE.Id);

            return (tariffId, costDetails);

        }

        #endregion

        #region (internal) Follow(EVSE, Machine) / CostsOf(EVSEId)

        /// <summary>
        /// Something happened at an EVSE, and this may be the end of it.
        /// </summary>
        internal void Follow(ChargingStationEVSE      EVSE,
                             TransactionStateMachine  Machine)
        {

            lock (tariffsLock)
            {

                if (!agreements.TryGetValue(EVSE.Id, out var agreement))
                    return;

                // I08.FR.06, I08.FR.07
                if (agreement.TransactionId.HasValue
                        ? agreement.TransactionId != Machine.TransactionId
                        : Machine.Authorization   != AuthorizationStates.Authorized)
                {

                    End(EVSE.Id, agreement);

                    if (!agreement.TransactionId.HasValue)
                        shown.Remove(EVSE.Id);

                }

                else
                {

                    GoOn(EVSE, agreement, station.Now, Machine.ChargingState);

                    if (CalculatesCosts && agreement.Costs?.Report() is CostDetails costs && costs.FailureToCalculate != true)
                        ShownAt(EVSE.Id).Cost = costs.TotalCost.Total.IncludingTaxes;

                }

            }

            Display(EVSE.Id);

        }


        /// <summary>
        /// What a transaction would cost if this was its end, for a station whose process may end.
        /// </summary>
        internal CostDetails? CostsOf(EVSE_Id EVSEId)
        {
            lock (tariffsLock)
                return CalculatesCosts && agreements.TryGetValue(EVSEId, out var agreement)
                           ? agreement.Costs?.Report(IsTheEnd: true)
                           : null;
        }

        #endregion

        #region (internal) IsNotAccepted(EVSEId)

        /// <summary>
        /// The EV driver does not accept the tariff, and pays nothing (I07.FR.30, I08.FR.20).
        /// </summary>
        internal void IsNotAccepted(EVSE_Id EVSEId)
        {
            lock (tariffsLock)
                if (agreements.TryGetValue(EVSEId, out var agreement))
                {
                    End(EVSEId, agreement);
                    shown.Remove(EVSEId);
                }
        }

        #endregion

        #region (internal) ClockWasSet(By)

        /// <summary>
        /// The clock was wrong until now: nobody has to pay for that.
        /// </summary>
        internal void ClockWasSet(TimeSpan By)
        {
            lock (tariffsLock)
                foreach (var agreement in agreements.Values)
                    agreement.Costs?.ClockWasSet(By);
        }

        #endregion


        #region (private) ThereIsAProblem(IsProblem, Reason)

        /// <summary>
        /// A tariff cannot be used, or costs cannot be calculated, or this is over (I08.FR.30,
        /// I08.FR.35 - I08.FR.37, I12.FR.18, I12.FR.19, I12.FR.43, I12.FR.44).
        /// </summary>
        private void ThereIsAProblem(Boolean      IsProblem,
                                     StatusInfo?  Reason)
        {

            lock (tariffsLock)
            {

                // It is over only once. Every new one is news.
                if (!IsProblem && !Settings.Problem)
                    return;

                Settings.Problem = IsProblem;

            }

            station.Memory?.Save();

            // Whoever has a monitor hears of it by that.
            if (!station.VariableMonitors.All.Any(monitor => monitor.Type           == MonitorType.Delta                  &&
                                                             monitor.Origin         != EventNotificationType.HardWiredNotification &&
                                                             monitor.Component.Name == nameof(TariffCostCtrlr)            &&
                                                             monitor.Variable. Name == nameof(TariffCostCtrlr.Problem)))
            {
                _ = station.Transactions.TellAProblem(
                        new Component(nameof(TariffCostCtrlr)),
                        IsProblem,
                        station.Now,
                        EventTriggers.Alerting,
                        IsProblem ? Reason?.ReasonCode     : null,
                        IsProblem ? Reason?.AdditionalInfo : null
                    );
            }

        }

        #endregion


        #region DisplayAt(EVSEId) / (private) ShownAt(EVSEId) / Display(EVSEId)

        private readonly Dictionary<EVSE_Id, CostDisplay> lastDisplays = [];

        private Shown ShownAt(EVSE_Id EVSEId)
        {

            if (!shown.TryGetValue(EVSEId, out var shownAt))
                shown[EVSEId] = shownAt = new Shown();

            return shownAt;

        }


        /// <summary>
        /// What an EV driver is to see at an EVSE about prices and costs.
        /// </summary>
        public CostDisplay DisplayAt(EVSE_Id EVSEId)
        {
            lock (tariffsLock)
            {

                shown.TryGetValue(EVSEId, out var shownAt);

                // As long as nobody is there, it is the tariff of everybody (I07.FR.14).
                var tariff    = shownAt is not null
                                    ? shownAt.Tariff
                                    : Settings.TariffEnabled
                                          ? DefaultTariffOf(EVSEId)
                                          : null;

                var messages  = shownAt?.IsFinal == true

                                    // I05.FR.02
                                    ? shownAt.Cost.HasValue
                                          ? []
                                          : Settings.TotalCostFallbackMessage

                                    // I01.FR.03, I06.FR.03
                                    : shownAt?.Messages.Count > 0
                                          ? shownAt.Messages
                                          : tariff is not null
                                                ? [.. tariff.Description ?? [] ]

                                                // I04.FR.01
                                                : !station.Connectivity.IsOnline && Settings.OfflineTariffFallbackMessage.Count > 0
                                                      ? Settings.OfflineTariffFallbackMessage
                                                      : Settings.TariffFallbackMessage;

                return new CostDisplay(
                           messages,
                           tariff,
                           shownAt?.Cost,
                           shownAt?.Currency ?? tariff?.Currency ?? Settings.Currency,
                           shownAt?.IsFinal == true
                       );

            }
        }


        private void Display(EVSE_Id EVSEId)
        {

            var display = DisplayAt(EVSEId);

            lock (tariffsLock)
            {

                if (lastDisplays.TryGetValue(EVSEId, out var last)                     &&
                    last.Messages.Select(message => message.Content).SequenceEqual(display.Messages.Select(message => message.Content)) &&
                    ReferenceEquals(last.Tariff, display.Tariff)                       &&
                    last.Cost     == display.Cost                                      &&
                    last.Currency == display.Currency                                  &&
                    last.IsFinal  == display.IsFinal)
                {
                    return;
                }

                lastDisplays[EVSEId] = display;

            }

            try
            {
                OnDisplay?.Invoke(EVSEId, display);
            }
            catch (Exception e)
            {
                DebugX.LogException(e, $"{nameof(ChargingStationTariffs)}.{nameof(OnDisplay)}");
            }

        }

        #endregion

        #region (internal) Greets(EVSE, IdTokenInfo) / CentralCost(TransactionId, Cost) / Answered(TransactionId, Response) / Look()

        /// <summary>
        /// The CSMS says something to whoever begins to charge (I01.FR.03).
        /// </summary>
        internal void Greets(ChargingStationEVSE  EVSE,
                             IdTokenInfo          IdTokenInfo)
        {

            lock (tariffsLock)
            {

                if (agreements.TryGetValue(EVSE.Id, out var agreement) && agreement.TransactionId.HasValue)
                    return;

                shown[EVSE.Id] = new Shown() {
                                     Messages = [.. IdTokenInfo.PersonalMessage ?? [] ]
                                 };

            }

        }


        /// <summary>
        /// The CSMS says what a transaction costs, so far or in the end (I02.FR.03, I03.FR.04).
        /// </summary>
        internal void CentralCost(Transaction_Id  TransactionId,
                                  Decimal         Cost)
        {

            var evseIds = new List<EVSE_Id>();

            lock (tariffsLock)
                foreach (var (evseId, shownAt) in shown)
                    if (shownAt.TransactionId == TransactionId &&
                        // Who calculates it alone knows better.
                       (shownAt.Tariff is null || !CalculatesCosts))
                    {
                        shownAt.Cost = Cost;
                        evseIds.Add(evseId);
                    }

            foreach (var evseId in evseIds)
                Display(evseId);

        }


        /// <summary>
        /// The CSMS has answered a TransactionEvent.
        /// </summary>
        internal void Answered(Transaction_Id                 TransactionId,
                               CSMS.TransactionEventResponse  Response)
        {

            if (Response.UpdatedPersonalMessage is MessageContent message)
            {

                var evseIds = new List<EVSE_Id>();

                lock (tariffsLock)
                    foreach (var (evseId, shownAt) in shown)
                        if (shownAt.TransactionId == TransactionId)
                        {
                            shownAt.Messages = [ message, .. Response.UpdatedPersonalMessageExtra ];
                            evseIds.Add(evseId);
                        }

                foreach (var evseId in evseIds)
                    Display(evseId);

            }

            if (Response.TotalCost.HasValue)
                CentralCost(TransactionId, Response.TotalCost.Value);

        }

        #endregion


        #region (internal) ToJSON() / Restore(JSON)

        /// <summary>
        /// What is to be known when the process starts the next time (I07.FR.13).
        /// </summary>
        internal JObject ToJSON()
        {
            lock (tariffsLock)
                return new JObject(
                           new JProperty("problem",   Settings.Problem),
                           new JProperty("defaults",  new JArray(defaults.Select(one => new JObject(
                                                          new JProperty("evse",     one.EVSEId.Value),
                                                          new JProperty("tariff",   one.Tariff.ToJSON())
                                                      )))),
                           new JProperty("drivers",   new JArray(ofDrivers.Select(one => new JObject(
                                                          new JProperty("idToken",  one.Key),
                                                          new JProperty("tariff",   one.Value.ToJSON())
                                                      ))))
                       );
        }


        internal void Restore(JObject JSON)
        {
            lock (tariffsLock)
            {

                Settings.Problem = JSON["problem"]?.Value<Boolean>() == true;

                foreach (var one in JSON["defaults"]?.OfType<JObject>() ?? [])
                    if (station.TryGetEVSE(EVSE_Id.Parse(one["evse"]!.Value<UInt16>()), out var evse))
                        defaults.Add(new Installed(evse.Id, Tariff.Parse((JObject) one["tariff"]!)));

                foreach (var one in JSON["drivers"]?.OfType<JObject>() ?? [])
                    ofDrivers[one["idToken"]!.Value<String>()!] = Tariff.Parse((JObject) one["tariff"]!);

            }
        }

        #endregion

        #region Dispose()

        /// <summary>
        /// Report no more costs.
        /// </summary>
        public void Dispose()
        {
            lock (tariffsLock)
                foreach (var (evseId, agreement) in agreements.ToArray())
                    End(evseId, agreement);
        }

        #endregion

    }

}
