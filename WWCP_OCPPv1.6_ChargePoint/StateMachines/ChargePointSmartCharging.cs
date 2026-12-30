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

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.OCPPv1_6.CS;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.CP
{

    #region (class) InstalledChargingProfile

    /// <summary>
    /// A charging profile that is installed at a connector, or at the whole charge point (connector 0).
    /// </summary>
    /// <param name="ConnectorId">The connector, or 0.</param>
    /// <param name="Profile">The charging profile.</param>
    /// <param name="Since">Since when it is there.</param>
    public sealed class InstalledChargingProfile(Connector_Id     ConnectorId,
                                                 ChargingProfile  Profile,
                                                 DateTimeOffset   Since)
    {

        /// <summary>
        /// The connector, or 0 for the whole charge point.
        /// </summary>
        public Connector_Id     ConnectorId    { get; } = ConnectorId;

        /// <summary>
        /// The charging profile.
        /// </summary>
        public ChargingProfile  Profile        { get; } = Profile;

        /// <summary>
        /// Since when it is there.
        /// </summary>
        public DateTimeOffset   Since          { get; } = Since;

        internal ChargingProfilePurposes  Purpose
            => Profile.ChargingProfilePurpose;

    }

    #endregion


    /// <summary>
    /// The smart charging of a <see cref="TestChargePointNode"/>: which charging profiles there are,
    /// and what they allow together (OCPP 1.6, 3.13, 5.5, 5.7 and 5.16).
    /// </summary>
    /// <remarks>
    /// OCPP 1.6 has no message for another limit. The central system sees that nothing is allowed,
    /// as the connector is SuspendedEVSE, and may ask for the composite schedule.
    ///
    /// What the whole charge point may take is shared among the connectors that charge.
    ///
    /// Where a TxProfile has nothing to say any more, the TxDefaultProfile does: the other way to
    /// read 3.13.3 would be no limit at all.
    ///
    /// A connector is taken for one with three phases, as nobody says otherwise. The minChargingRate
    /// is a hint (3.13.4), and not used.
    /// </remarks>
    public sealed class ChargePointSmartCharging : IDisposable
    {

        #region Data

        /// <summary>
        /// The highest stack level of a charging profile (9.4.1).
        /// </summary>
        public const Int32                                    MaxStackLevel          = 99;

        /// <summary>
        /// The most periods of a charging schedule (9.4.3).
        /// </summary>
        public const Int32                                    MaxPeriods             = 500;

        /// <summary>
        /// The most charging profiles that can be installed (9.4.5).
        /// </summary>
        public const Int32                                    MaxProfiles            = 100;


        /// <summary>
        /// The whole charge point.
        /// </summary>
        public static readonly Connector_Id                   TheChargePoint         = Connector_Id.Parse(0);

        // No timer waits forever, and somebody may set the clock meanwhile.
        private static readonly TimeSpan                      atMost                 = TimeSpan.FromHours(1);
        private static readonly TimeSpan                      atLeast                = TimeSpan.FromMilliseconds(1);

        private readonly TestChargePointNode                  chargePoint;

        // Whoever has this lock waits for no other one.
        private readonly Object                               profilesLock           = new();
        private readonly List<InstalledChargingProfile>       installed              = [];

        // Since when there are transactions. A relative profile begins with them.
        private readonly Dictionary<Connector_Id, (String Reference, DateTimeOffset Since)>  transactions = [];

        private          ITimer?                              timer;
        private          Boolean                              isDisposed;

        #endregion

        #region Properties

        /// <summary>
        /// All charging profiles that are installed.
        /// </summary>
        public IReadOnlyList<InstalledChargingProfile> Profiles
        {
            get
            {
                lock (profilesLock)
                    return [.. installed ];
            }
        }

        #endregion

        #region Constructor(s)

        internal ChargePointSmartCharging(TestChargePointNode ChargePoint)
        {
            this.chargePoint = ChargePoint;
        }

        #endregion


        #region (internal) Set(ConnectorId, Profile) / IsPossible(Profile)

        /// <summary>
        /// Install a charging profile. It replaces the one with the same identification, and the one
        /// with the same purpose and stack level (5.16.3, 5.16.4).
        /// </summary>
        /// <returns>False, where this is not possible.</returns>
        internal Boolean Set(Connector_Id     ConnectorId,
                             ChargingProfile  Profile)
        {

            var isForAll = ConnectorId == TheChargePoint;

            if ((!isForAll && !chargePoint.Connectors.Any(connector => connector.Id == ConnectorId)) ||
                !IsPossible(Profile))
            {
                return false;
            }

            // 3.13.1
            if (Profile.ChargingProfilePurpose == ChargingProfilePurposes.ChargePointMaxProfile && !isForAll)
                return false;

            if (Profile.ChargingProfilePurpose == ChargingProfilePurposes.TxProfile &&
               (isForAll ||
               (Profile.TransactionId is Transaction_Id transactionId &&
                chargePoint.Transactions.ConnectorOf(transactionId)?.Id != ConnectorId)))
            {
                return false;
            }

            lock (profilesLock)
            {

                if (Profile.ChargingProfilePurpose == ChargingProfilePurposes.TxProfile &&
                   !transactions.ContainsKey(ConnectorId))
                {
                    return false;
                }

                if (!Install(ConnectorId, Profile))
                    return false;

            }

            chargePoint.Memory?.Save();

            return true;

        }


        private Boolean Install(Connector_Id     ConnectorId,
                                ChargingProfile  Profile)
        {

            Boolean IsReplaced(InstalledChargingProfile One)
                => One.Profile.ChargingProfileId == Profile.ChargingProfileId ||
                  (One.ConnectorId               == ConnectorId               &&
                   One.Purpose                   == Profile.ChargingProfilePurpose &&
                   One.Profile.StackLevel        == Profile.StackLevel);

            if (installed.Count(one => !IsReplaced(one)) >= MaxProfiles)
            {

                // Nobody misses what is over.
                installed.RemoveAll(one => one.Profile.ValidTo <= chargePoint.Now);

                if (installed.Count(one => !IsReplaced(one)) >= MaxProfiles)
                    return false;

            }

            installed.RemoveAll(IsReplaced);
            installed.Add(new InstalledChargingProfile(ConnectorId, Profile, chargePoint.Now));

            return true;

        }


        /// <summary>
        /// Whether there can be such a charging profile.
        /// </summary>
        private static Boolean IsPossible(ChargingProfile Profile)
        {

            var schedule  = Profile.ChargingSchedule;
            var periods   = schedule.ChargingSchedulePeriods.ToArray();

            return Profile.ChargingProfilePurpose != ChargingProfilePurposes.Unknown                             &&
                   Profile.StackLevel             <= MaxStackLevel                                               &&

                   Profile.ChargingProfileKind switch {
                       ChargingProfileKinds.Absolute   => true,
                       ChargingProfileKinds.Relative   => true,
                       // It has to begin at some time to begin again.
                       ChargingProfileKinds.Recurring  => Profile.RecurrencyKind is RecurrencyKinds.Daily or RecurrencyKinds.Weekly &&
                                                          schedule.StartSchedule.HasValue,
                       _                               => false
                   }                                                                                             &&

                   schedule.ChargingRateUnit      != ChargingRateUnits.Unknown                                   &&
                   periods.Length                 is > 0 and <= MaxPeriods                                       &&

                   // 5.16.4: the first one begins with the schedule.
                   periods[0].StartPeriod         == TimeSpan.Zero                                               &&
                   periods.Zip(periods.Skip(1)).All(pair => pair.First.StartPeriod < pair.Second.StartPeriod)    &&
                   periods.All(period => period.Limit.Value >= 0 && period.NumberPhases is null or (> 0 and <= 3));

        }

        #endregion

        #region (internal) Clear(Request)

        /// <summary>
        /// Remove the charging profile with the given identification, or all that match everything
        /// that is asked for (5.5, 6.13).
        /// </summary>
        /// <returns>False, where there was none.</returns>
        internal Boolean Clear(ClearChargingProfileRequest Request)
        {

            Boolean hasCleared;

            lock (profilesLock)
                hasCleared = installed.RemoveAll(
                                 one => Request.ChargingProfileId is ChargingProfile_Id profileId
                                            ? one.Profile.ChargingProfileId == profileId
                                            : (Request.ConnectorId            is not Connector_Id            connectorId || connectorId == one.ConnectorId) &&
                                              (Request.ChargingProfilePurpose is not ChargingProfilePurposes purpose     || purpose     == one.Purpose)     &&
                                              (Request.StackLevel             is not UInt32                  stackLevel  || stackLevel  == one.Profile.StackLevel)
                             ) > 0;

            if (hasCleared)
                chargePoint.Memory?.Save();

            return hasCleared;

        }

        #endregion


        #region (internal) CanBeginWith(Profile) / BeginsWith(Connector, Profile) / Follow(Connector, Reference)

        /// <summary>
        /// Whether a transaction can be started from afar with the given charging profile (5.11, 5.16.2).
        /// </summary>
        internal static Boolean CanBeginWith(ChargingProfile? Profile)

            => Profile is null ||
              (Profile.ChargingProfilePurpose == ChargingProfilePurposes.TxProfile &&
              !Profile.TransactionId.HasValue                                      &&
               IsPossible(Profile));


        /// <summary>
        /// Somebody is authorized from afar, and brings a charging profile.
        /// </summary>
        internal void BeginsWith(ChargePointConnector  Connector,
                                 ChargingProfile?      Profile)
        {

            if (Profile is null)
                return;

            lock (profilesLock)
                if (Install(Connector.Id, Profile))
                    Connector.ChargingProfile = Profile;

        }


        /// <summary>
        /// Something happened at a connector, and this may be the beginning or the end of a transaction.
        /// </summary>
        /// <param name="Connector">The connector.</param>
        /// <param name="Reference">What the charge point calls the transaction there, or null.</param>
        internal void Follow(ChargePointConnector  Connector,
                             String?               Reference)
        {

            Boolean hasChanged;

            lock (profilesLock)
            {

                var before  = transactions.TryGetValue(Connector.Id, out var transaction)
                                  ? transaction.Reference
                                  : null;

                hasChanged  = before != Reference;

                // A TxProfile is there for its transaction, and goes with it (3.13.1).
                if ((hasChanged && before is not null) ||
                    (Reference is null && !Connector.AuthorizedIdTag.HasValue))
                {
                    hasChanged |= installed.RemoveAll(one => one.ConnectorId == Connector.Id &&
                                                             one.Purpose     == ChargingProfilePurposes.TxProfile) > 0;
                }

                if (Reference is null)
                    transactions.Remove(Connector.Id);

                else if (before != Reference)
                    transactions[Connector.Id] = (Reference, chargePoint.Now);

                hasChanged &= installed.Count > 0 || Connector.AllowedPower.HasValue;

            }

            // Not here and now: another connector may get more or less than before.
            if (hasChanged)
                InTheBackground(ApplyAndTell);

        }

        #endregion


        #region (private) SupplyOf(Connector) / SupplyOfTheChargePoint()

        private static ChargingSupply SupplyOf(ChargePointConnector Connector)
            => new (3, ChargingSupply.ACVoltage, Connector.MaxPower.Value);

        /// <summary>
        /// The connection to the grid. It is good for all connectors together.
        /// </summary>
        private ChargingSupply SupplyOfTheChargePoint()
            => new (3, ChargingSupply.ACVoltage, chargePoint.Connectors.Sum(connector => connector.MaxPower.Value));

        #endregion

        #region (private) PlanOf(Installed, ConnectorId, Now) / PlansFor(Connector, Now, ...) / PlansForTheChargePoint(Now)

        private ChargingPlan PlanOf(InstalledChargingProfile  Installed,
                                    Connector_Id              ConnectorId,
                                    DateTimeOffset            Now)
        {

            var profile     = Installed.Profile;
            var schedule    = profile.ChargingSchedule;

            // Without a startSchedule it is relative to the start of charging (7.13).
            var isRelative  = profile.ChargingProfileKind == ChargingProfileKinds.Relative || !schedule.StartSchedule.HasValue;

            return new ChargingPlan(

                       (Int64) profile.ChargingProfileId.Value,
                       profile.StackLevel,
                       schedule.ChargingRateUnit == ChargingRateUnits.Watts,

                       [.. schedule.ChargingSchedulePeriods.Select(period => new ChargingPlanPeriod(
                                                                                 period.StartPeriod,
                                                                                 period.Limit.Value,
                                                                                 period.NumberPhases
                                                                             )) ]

                   ) {

                       Start       = !isRelative
                                         ? schedule.StartSchedule
                                         : ConnectorId == TheChargePoint
                                               ? Installed.Since
                                               : transactions.TryGetValue(ConnectorId, out var transaction)
                                                     ? transaction.Since
                                                     : Now,

                       Duration    = schedule.Duration,

                       Recurrence  = profile.ChargingProfileKind == ChargingProfileKinds.Recurring
                                         ? profile.RecurrencyKind == RecurrencyKinds.Weekly
                                               ? TimeSpan.FromDays(7)
                                               : TimeSpan.FromDays(1)
                                         : null,

                       ValidFrom   = profile.ValidFrom,
                       ValidTo     = profile.ValidTo

                   };

        }


        private ChargingPlan[] PlansOf(ChargingProfilePurposes                Purpose,
                                       Connector_Id                           ConnectorId,
                                       DateTimeOffset                         Now,
                                       Func<InstalledChargingProfile, Boolean>  At)

            => [.. installed.Where (one => one.Purpose == Purpose && At(one)).
                             Select(one => PlanOf(one, ConnectorId, Now)) ];


        /// <summary>
        /// All that counts at the given connector (3.13.3).
        /// </summary>
        private ChargingPlans PlansFor(ChargePointConnector  Connector,
                                       DateTimeOffset        Now,
                                       Boolean               WithTheChargePoint)
        {

            Boolean IsHere(InstalledChargingProfile One)
                => One.ConnectorId == Connector.Id;

            // What is there for all of them is replaced by what is there for this one (3.13.1).
            Boolean IsForThisOne(InstalledChargingProfile One)
                => IsHere(One) ||
                  (One.ConnectorId == TheChargePoint &&
                  !installed.Any(another => IsHere(another)                 &&
                                            another.Purpose            == One.Purpose &&
                                            another.Profile.StackLevel == One.Profile.StackLevel));

            var purposes = new List<IReadOnlyList<IReadOnlyCollection<ChargingPlan>>> {
                               new IReadOnlyCollection<ChargingPlan>[] {
                                   PlansOf(ChargingProfilePurposes.TxProfile,         Connector.Id, Now, IsHere),
                                   PlansOf(ChargingProfilePurposes.TxDefaultProfile,  Connector.Id, Now, IsForThisOne)
                               }
                           };

            if (WithTheChargePoint)
                purposes.Add([ PlansOf(ChargingProfilePurposes.ChargePointMaxProfile, TheChargePoint, Now, one => true) ]);

            return new ChargingPlans(purposes);

        }


        private ChargingPlans PlansForTheChargePoint(DateTimeOffset Now)
            => new ([[ PlansOf(ChargingProfilePurposes.ChargePointMaxProfile, TheChargePoint, Now, one => true) ]]);

        #endregion

        #region (internal) IsStopped(Connector)

        /// <summary>
        /// Whether nothing is allowed at this connector now.
        /// </summary>
        internal Boolean IsStopped(ChargePointConnector Connector)
        {

            lock (profilesLock)
            {

                if (installed.Count == 0)
                    return false;

                var now = chargePoint.Now;

                return PlansFor(Connector, now, WithTheChargePoint: true).LimitAt(now, true, SupplyOf(Connector)).Limit <= 0;

            }

        }

        #endregion

        #region (internal) ClockWasSet(By)

        /// <summary>
        /// The clock was wrong until now: what counts from the beginning of a transaction goes on where it was.
        /// </summary>
        internal void ClockWasSet(TimeSpan By)
        {
            lock (profilesLock)
                foreach (var (connectorId, transaction) in transactions.ToArray())
                    transactions[connectorId] = transaction with { Since = transaction.Since + By };
        }

        #endregion

        #region (internal) Apply() / ApplyAndTell()

        /// <summary>
        /// Limit every connector to what it may have now, and be back when this changes.
        /// </summary>
        internal void Apply()
        {

            lock (profilesLock)
            {

                if (isDisposed)
                    return;

                var now       = chargePoint.Now;
                var limits    = chargePoint.Connectors.ToDictionary(
                                    connector => connector.Id,
                                    connector => PlansFor(connector, now, WithTheChargePoint: true).LimitAt(now, true, SupplyOf(connector))
                                );

                var charging  = limits.Where       (limit => transactions.ContainsKey(limit.Key)).
                                       ToDictionary(limit => limit.Key, limit => limit.Value.Limit);

                if (charging.Count > 1)
                {

                    var (shares, left) = ChargingPlans.Share(
                                             PlansForTheChargePoint(now).LimitAt(now, true, SupplyOfTheChargePoint()).Limit,
                                             charging
                                         );

                    foreach (var (connectorId, share) in shares)
                        limits[connectorId] = limits[connectorId] with { Limit = Math.Min(limits[connectorId].Limit, share + left) };

                }

                foreach (var connector in chargePoint.Connectors)
                {
                    connector.AllowedPower   = installed.Count > 0 ? Watt.FromW(limits[connector.Id].Limit) : null;
                    connector.AllowedPhases  = installed.Count > 0 ? limits[connector.Id].Phases            : null;

                    // The one for a transaction here that counts now.
                    connector.ChargingProfile = PlansFor(connector, now, WithTheChargePoint: false).Purposes[0].
                                                    Select(plans => ChargingPlans.Leading(plans, now)).
                                                    FirstOrDefault(found => found.HasValue) is (ChargingPlan plan, _)
                                                        ? installed.First(one => (Int64) one.Profile.ChargingProfileId.Value == plan.Id).Profile
                                                        : null;
                }

                #region Wait for the next change

                timer?.Dispose();
                timer = null;

                if (chargePoint.Connectors.Select(connector => PlansFor(connector, now, WithTheChargePoint: true).NextChangeAfter(now)).
                                           Min() is DateTimeOffset next)
                {

                    var wait = next - now;

                    timer    = chargePoint.Clock.CreateTimer(
                                   _ => InTheBackground(ApplyAndTell),
                                   null,
                                   wait > atMost ? atMost : wait < atLeast ? atLeast : wait,
                                   Timeout.InfiniteTimeSpan
                               );

                }

                #endregion

            }

        }


        /// <summary>
        /// Limit every connector, and tell the central system which ones have another status now.
        /// </summary>
        internal async Task ApplyAndTell()
        {

            Apply();

            foreach (var connector in chargePoint.Connectors)
                await chargePoint.Transactions.Change(connector, () => { });

        }


        private static void InTheBackground(Func<Task> What)

            => _ = Task.Run(async () => {
                       try
                       {
                           await What();
                       }
                       catch (Exception e)
                       {
                           DebugX.LogException(e, nameof(ChargePointSmartCharging));
                       }
                   });

        #endregion


        #region CompositeSchedule(ConnectorId, Duration, RateUnit = null)

        /// <summary>
        /// What there will be at a connector, or at the whole charge point, from now on (5.7).
        /// </summary>
        /// <param name="ConnectorId">The connector, or 0 for the whole charge point.</param>
        /// <param name="Duration">For how long.</param>
        /// <param name="RateUnit">Whether to say this as a power or as a current. Null for whatever the charging profiles prefer.</param>
        /// <returns>The schedule and when it begins, or null where there is no such connector.</returns>
        public (DateTimeOffset Start, ChargingSchedule Schedule)? CompositeSchedule(Connector_Id        ConnectorId,
                                                                                    TimeSpan            Duration,
                                                                                    ChargingRateUnits?  RateUnit   = null)
        {

            var connector = chargePoint.Connectors.FirstOrDefault(connector => connector.Id == ConnectorId);

            if (connector is null && ConnectorId != TheChargePoint)
                return null;

            lock (profilesLock)
            {

                var now      = chargePoint.Now;
                var unit     = RateUnit
                                   ?? installed.FirstOrDefault(one => one.ConnectorId == ConnectorId || one.ConnectorId == TheChargePoint)?.Profile.ChargingSchedule.ChargingRateUnit
                                   ?? ChargingRateUnits.Amperes;
                var inWatts  = unit == ChargingRateUnits.Watts;

                IReadOnlyList<ChargingPlanPeriod> periods;

                if (connector is not null)
                {

                    var plans   = PlansFor(connector, now, WithTheChargePoint: true);
                    var supply  = SupplyOf(connector);

                    periods     = ChargingPlans.Composite(
                                      now,
                                      Duration,
                                      time => plans.LimitAt(time, inWatts, supply),
                                      plans.NextChangeAfter
                                  );

                }

                else
                {

                    // What all of them take together, and never more than the charge point may.
                    var ofTheConnectors   = chargePoint.Connectors.
                                                Where (one => one.Availability != Availabilities.Inoperative).
                                                Select(one => (Plans: PlansFor(one, now, WithTheChargePoint: false), Supply: SupplyOf(one))).
                                                ToArray();
                    var ofTheChargePoint  = PlansForTheChargePoint(now);
                    var supply            = SupplyOfTheChargePoint();

                    periods               = ChargingPlans.Composite(
                                                now,
                                                Duration,
                                                time => {
                                                    var together  = ofTheConnectors.Sum(one => one.Plans.LimitAt(time, true, one.Supply).Limit);
                                                    var limit     = ofTheChargePoint.LimitAt(time, inWatts, supply);
                                                    return limit with {
                                                               Limit = Math.Min(limit.Limit, supply.Convert(together, true, inWatts, supply.Phases, supply.Phases))
                                                           };
                                                },
                                                time => ofTheConnectors.Select(one => one.Plans.NextChangeAfter(time)).
                                                                        Append(ofTheChargePoint.NextChangeAfter(time)).
                                                                        Min()
                                            );

                }

                return (now,
                        new ChargingSchedule(
                            unit,
                            [.. ChargingPlans.Rounded(periods, Duration).
                                    Select(period => new ChargingSchedulePeriod(
                                                         period.Start,
                                                         inWatts
                                                             ? ChargingRateValue.ParseWatts  (period.Limit!.Value)
                                                             : ChargingRateValue.ParseAmperes(period.Limit!.Value),
                                                         period.Phases
                                                     )) ],
                            Duration,
                            now
                        ));

            }

        }

        #endregion


        #region (internal) ToJSON() / Restore(JSON)

        /// <summary>
        /// The charging profiles that are still there after a restart: all but those of transactions.
        /// </summary>
        internal JArray ToJSON()

            => new (Profiles.Where (one => one.Purpose != ChargingProfilePurposes.TxProfile).
                             Select(one => new JObject(
                                               new JProperty("connector",  one.ConnectorId.Value),
                                               new JProperty("since",      one.Since.ToString("o")),
                                               new JProperty("profile",    one.Profile.ToJSON())
                                           )));

        internal void Restore(IEnumerable<JObject> JSON)
        {

            lock (profilesLock)
                foreach (var one in JSON)
                {

                    if (!ChargingProfile.TryParse((JObject) one["profile"]!, out var profile, out var errorResponse))
                    {
                        DebugX.Log($"Charge point '{chargePoint.Id}': A charging profile cannot be read any more: {errorResponse}");
                        continue;
                    }

                    installed.Add(
                        new InstalledChargingProfile(
                            Connector_Id.Parse(one["connector"]!.Value<UInt16>()),
                            profile,
                            ChargePointMemory.TimeOf(one["since"])
                        )
                    );

                }

            Apply();

        }

        #endregion

        #region Dispose()

        /// <summary>
        /// Wait for nothing any more.
        /// </summary>
        public void Dispose()
        {
            lock (profilesLock)
            {
                isDisposed = true;
                timer?.Dispose();
                timer = null;
            }
        }

        #endregion

    }

}
