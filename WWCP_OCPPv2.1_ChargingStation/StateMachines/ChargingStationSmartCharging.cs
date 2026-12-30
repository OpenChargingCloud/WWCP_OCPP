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

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    #region (class) InstalledChargingProfile

    /// <summary>
    /// A charging profile that is installed at an EVSE, or at the whole charging station (EVSE 0).
    /// </summary>
    /// <param name="EVSEId">The EVSE, or 0.</param>
    /// <param name="Profile">The charging profile.</param>
    /// <param name="Source">Who has set it.</param>
    /// <param name="Since">Since when it is there.</param>
    public sealed class InstalledChargingProfile(EVSE_Id              EVSEId,
                                                 ChargingProfile      Profile,
                                                 ChargingLimitSource  Source,
                                                 DateTimeOffset       Since)
    {

        /// <summary>
        /// The EVSE, or 0 for the whole charging station.
        /// </summary>
        public EVSE_Id              EVSEId        { get; } = EVSEId;

        /// <summary>
        /// The charging profile.
        /// </summary>
        public ChargingProfile      Profile       { get; internal set; } = Profile;

        /// <summary>
        /// Who has set it.
        /// </summary>
        public ChargingLimitSource  Source        { get; } = Source;

        /// <summary>
        /// Since when it is there.
        /// </summary>
        public DateTimeOffset       Since         { get; } = Since;

        /// <summary>
        /// The station was offline for too long, and this profile does not come back (K01.FR.102).
        /// </summary>
        public Boolean              HasExpired    { get; internal set; }

        /// <summary>
        /// When the CSMS is to be asked for an update (K28.FR.10).
        /// </summary>
        internal DateTimeOffset?    NextUpdate    { get; set; }

        internal ChargingProfilePurpose  Purpose
            => Profile.ChargingProfilePurpose;

        /// <summary>
        /// Which of its schedules an electric vehicle has chosen (K15.FR.21, K16.FR.04).
        /// </summary>
        internal ChargingSchedule_Id?    Chosen        { get; set; }

        /// <summary>
        /// The schedule that counts: the chosen one, and the first one until there is a choice.
        /// </summary>
        internal ChargingSchedule        Schedule
            => Profile.ChargingSchedules.FirstOrDefault(schedule => schedule.Id == Chosen) ?? Profile.ChargingSchedules.First();

        /// <summary>
        /// The n-th schedule, or the last one where there are not as many (K15.FR.22, K18.FR.23).
        /// </summary>
        internal ChargingSchedule        ScheduleAt(Int32 Index)
            => Profile.ChargingSchedules.ElementAtOrDefault(Index) ?? Profile.ChargingSchedules.Last();

    }

    #endregion


    /// <summary>
    /// The smart charging of a <see cref="TestChargingStationNode"/>: which charging profiles there
    /// are, what they allow together, and that nobody gets more than this (part 2, K).
    /// </summary>
    /// <remarks>
    /// An EVSE never provides more than the <see cref="ChargingStationEVSE.AllowedPower"/>, whatever
    /// its simulator was told, and is suspended where nothing is allowed. What the whole station may
    /// take is shared among the EVSEs that charge: whoever wants less than an equal share gets it,
    /// and the others share what is left.
    ///
    /// Without a transaction the limits are those there would be if one began now.
    ///
    /// The transactions of an owner are not known here, and not limited: where there is one, the
    /// station does not say that it has smart charging.
    ///
    /// The operation modes are ChargingOnly and ExternalLimits, and CentralSetpoint for a vehicle that
    /// lets itself be controlled (ISO 15118-20, dynamic control mode). There is no discharging, and
    /// there are no different limits for the phases of an EVSE.
    /// </remarks>
    public sealed partial class ChargingStationSmartCharging : IDisposable
    {

        #region (class) ATransaction

        /// <summary>
        /// Somebody is authorized at an EVSE, or there is a transaction.
        /// </summary>
        private sealed class ATransaction
        {

            public Transaction_Id?                                    Id               { get; set; }

            /// <summary>
            /// Since when there is an EV and somebody who may charge it: this is when a relative
            /// profile begins (K01.FR.42).
            /// </summary>
            public DateTimeOffset?                                    ReadySince       { get; set; }

            /// <summary>
            /// Since when it is charged with priority (K21, K22).
            /// </summary>
            public DateTimeOffset?                                    PrioritySince    { get; set; }

            /// <summary>
            /// The random delays of this transaction. They stay the same as long as it goes on (K01.FR.94).
            /// </summary>
            public Dictionary<ChargingSchedule, TimeSpan[]>           Delays           { get; } = new (ReferenceEqualityComparer.Instance);

            /// <summary>
            /// The power the CSMS knows of.
            /// </summary>
            public Decimal?                                           ToldPower        { get; set; }

            /// <summary>
            /// The operation mode the CSMS knows of (K01.FR.110).
            /// </summary>
            public OperationMode                                      ToldMode         { get; set; } = OperationMode.ChargingOnly;

        }

        #endregion

        #region Data

        /// <summary>
        /// The whole charging station.
        /// </summary>
        public static readonly EVSE_Id                         TheStation     = EVSE_Id.Parse(0);

        // What the CSMS has set and is still there after a restart (K01.FR.27).
        private static readonly ChargingProfilePurpose[]       persistent     = [
                                                                                    ChargingProfilePurpose.ChargingStationMaxProfile,
                                                                                    ChargingProfilePurpose.TxDefaultProfile,
                                                                                    ChargingProfilePurpose.PriorityCharging
                                                                                ];

        // No timer waits forever, and somebody may set the clock meanwhile.
        private static readonly TimeSpan                       atMost         = TimeSpan.FromHours(1);
        private static readonly TimeSpan                       atLeast        = TimeSpan.FromMilliseconds(1);

        private readonly TestChargingStationNode               station;

        // Whoever has this lock waits for no other one.
        private readonly Object                                profilesLock   = new();
        private readonly List<InstalledChargingProfile>        installed      = [];
        private readonly Dictionary<EVSE_Id, ATransaction>     transactions   = [];

        private          ITimer?                               timer;
        private          Boolean                               isDisposed;

        #endregion

        #region Properties

        /// <summary>
        /// What the station can do, and what the CSMS wants of it.
        /// </summary>
        public SmartChargingCtrlr                       Settings    { get; }

        /// <summary>
        /// All charging profiles that are installed.
        /// </summary>
        public IReadOnlyList<InstalledChargingProfile>  Profiles
        {
            get
            {
                lock (profilesLock)
                    return [.. installed ];
            }
        }

        /// <summary>
        /// Whether there is any smart charging.
        /// </summary>
        public Boolean                                  IsEnabled
            => Settings.Available != false &&
               Settings.Enabled   != false &&
               station.OnRequestStartTransactionByOwner is null;

        #endregion

        #region Constructor(s)

        internal ChargingStationSmartCharging(TestChargingStationNode ChargingStation)
        {

            this.station   = ChargingStation;

            this.Settings  = new SmartChargingCtrlr(
                                 RateUnit:                              [ ChargingRateUnits.Amperes, ChargingRateUnits.Watts ],
                                 PeriodsPerSchedule:                    1024,
                                 ProfileStackLevel:                     255,
                                 Entries:                               256,
                                 LimitChangeSignificance:               Percentage.Parse(1m),
                                 Enabled:                               true,
                                 Available:                             true,
                                 ExternalControlSignalsEnabled:         true,
                                 ExternalConstraintsProfileDisallowed:  false,
                                 NotifyChargingLimitWithSchedules:      false,
                                 Phases3to1:                            true,
                                 SupportedAdditionalPurposes:           [ ChargingProfilePurpose.PriorityCharging, ChargingProfilePurpose.LocalGeneration ],
                                 SupportsFeature:                       new SmartChargingCtrlr.Features {
                                                                            DynamicProfiles     = true,
                                                                            MaxOfflineDuration  = true,
                                                                            UseLocalTime        = true,
                                                                            RandomizedDelay     = true,
                                                                            LimitAtSoC          = true
                                                                        },
                                 Installed:                             () => Profiles.Count
                             );

            ChargingStation.ClockSettings.TimeZoneChanged = () => InTheBackground(ApplyAndTell);

        }

        #endregion


        #region (internal) Set(EVSEId, Profile)

        /// <summary>
        /// Install a charging profile, and replace the one with the same identification (K01.FR.05).
        /// </summary>
        /// <param name="EVSEId">The EVSE, or 0 for the whole charging station.</param>
        /// <param name="Profile">The charging profile.</param>
        /// <returns>Why this is not possible, or null.</returns>
        internal StatusInfo? Set(EVSE_Id          EVSEId,
                                 ChargingProfile  Profile)
        {

            lock (profilesLock)
            {

                if (WhyNot(EVSEId, Profile) is StatusInfo reason)
                    return reason;

                Install(EVSEId, Profile, SourceOf(Profile.ChargingProfilePurpose));

            }

            Save(Profile);

            if (Profile.ChargingProfilePurpose == ChargingProfilePurpose.TxProfile)
                station.ISO15118?.HasAProfile(EVSEId);

            return null;

        }

        /// <summary>
        /// Only the CSMS sets charging profiles, unless it is for somebody else.
        /// </summary>
        private static ChargingLimitSource SourceOf(ChargingProfilePurpose Purpose)
            => Purpose == ChargingProfilePurpose.ChargingStationExternalConstraints
                   ? ChargingLimitSource.EMS
                   : ChargingLimitSource.CSO;


        private void Install(EVSE_Id              EVSEId,
                             ChargingProfile      Profile,
                             ChargingLimitSource  Source)
        {

            var now      = station.Now;
            var profile  = Profile.ChargingProfileKind == ChargingProfileKinds.Dynamic && !Profile.DynUpdateTime.HasValue
                               ? With(Profile, DynUpdateTime: now)   // K28.FR.05
                               : Profile;

            Remove(one => one.Profile.Id == profile.Id);

            installed.Add(
                new InstalledChargingProfile(EVSEId, profile, Source, now) {
                    NextUpdate = profile.DynUpdateInterval > TimeSpan.Zero
                                     ? (profile.DynUpdateTime ?? now) + profile.DynUpdateInterval
                                     : null
                }
            );

        }


        private Int32 Remove(Predicate<InstalledChargingProfile> Which)
        {

            foreach (var one in installed)
                if (Which(one))
                    foreach (var transaction in transactions.Values)
                        foreach (var schedule in one.Profile.ChargingSchedules)
                            transaction.Delays.Remove(schedule);

            return installed.RemoveAll(Which);

        }


        private void Save(ChargingProfile Profile)
        {
            if (persistent.Contains(Profile.ChargingProfilePurpose))
                station.Memory?.Save();
        }

        #endregion

        #region (internal) WhyNot(EVSEId, Profile, IsForARemoteStart = false)

        /// <summary>
        /// Why this charging profile cannot be installed at this EVSE, or null where it can be.
        /// </summary>
        internal StatusInfo? WhyNot(EVSE_Id          EVSEId,
                                    ChargingProfile  Profile,
                                    Boolean          IsForARemoteStart   = false)
        {

            static StatusInfo Because(String ReasonCode, String Info)
                => new (ReasonCode, Info);

            var purpose     = Profile.ChargingProfilePurpose;
            var isExternal  = purpose == ChargingProfilePurpose.ChargingStationExternalConstraints;
            var isOfATx     = purpose == ChargingProfilePurpose.TxProfile;
            var isDynamic   = Profile.ChargingProfileKind == ChargingProfileKinds.Dynamic;

            #region Where, and which one

            ChargingStationEVSE? evse = null;

            if (EVSEId != TheStation && !station.TryGetEVSE(EVSEId, out evse))
                return Because("UnknownEvse",         $"There is no EVSE {EVSEId}!");                                                                // K01.FR.28

            if (IsForARemoteStart && (!isOfATx || Profile.TransactionId.HasValue))
                return Because("InvalidProfile",      "The charging profile of a transaction that is to be started is a TxProfile without a transactionId!");

            if (purpose != ChargingProfilePurpose.ChargingStationMaxProfile &&
                purpose != ChargingProfilePurpose.TxDefaultProfile          &&
               !isOfATx                                                     &&
               !isExternal                                                  &&
               !Settings.SupportedAdditionalPurposes.Contains(purpose))
            {
                return Because("UnsupportedPurpose",  $"There are no charging profiles for '{purpose}'!");                                           // K01.FR.120
            }

            if (isOfATx && EVSEId == TheStation)
                return Because("InvalidProfile",      "A transaction is at one EVSE!");                                                             // K01.FR.16

            if (isOfATx && !IsForARemoteStart)
            {

                // K01.FR.03
                if (!Profile.TransactionId.HasValue)
                    return Because("InvalidProfile",  "The transactionId is missing!");

                // K01.FR.09, K01.FR.33
                if (evse?.IsCharging != true || evse.TransactionId != Profile.TransactionId)
                    return Because("TxNotFound",      $"There is no transaction '{Profile.TransactionId}' at EVSE {EVSEId}!");

            }

            if (purpose == ChargingProfilePurpose.ChargingStationMaxProfile && EVSEId != TheStation)
                return Because("InvalidProfile",      "A ChargingStationMaxProfile is for the whole charging station!");

            if (!isExternal)
            {

                if (Profile.Id.Value <= Settings.MaxExternalConstraintsId)
                    return Because("InvalidProfileId",  $"All charging profile ids up to {Settings.MaxExternalConstraintsId} are for external constraints!");  // K01.FR.81

                // K01.FR.05
                if (installed.Any(one => one.Profile.Id == Profile.Id && one.Purpose == ChargingProfilePurpose.ChargingStationExternalConstraints))
                    return Because("InvalidProfileId",  $"The charging profile {Profile.Id} is an external constraint, and nobody else's to replace!");

            }

            #endregion

            #region The profile

            if (Profile.ChargingProfileKind == ChargingProfileKinds.Unknown ||
               (isDynamic && !Settings.SupportsFeature.DynamicProfiles))
            {
                return Because("UnsupportedKind",     "There are no charging profiles of this kind!");
            }

            // K01.FR.122, K28.FR.04
            if (!isDynamic && (Profile.DynUpdateInterval.HasValue || Profile.DynUpdateTime.HasValue))
                return Because("InvalidProfile",      "Only a dynamic charging profile is updated!");

            // K01.FR.58
            if (Profile.ChargingProfileKind == ChargingProfileKinds.Recurring && Profile.RecurrencyKind is null or RecurrencyKinds.Unknown)
                return Because("InvalidProfile",      "A recurring charging profile needs a recurrencyKind!");

            if (Profile.MaxOfflineDuration.HasValue && !Settings.SupportsFeature.MaxOfflineDuration)
                return Because("InvalidProfile",      "A maxOfflineDuration is not supported!");

            if (Profile.StackLevel > Settings.ProfileStackLevel)
                return Because("InvalidStackLevel",   $"The highest stackLevel is {Settings.ProfileStackLevel}!");

            #endregion

            #region The schedules

            // More than one is a choice for a vehicle that speaks ISO 15118 (K01.FR.35, K15.FR.07, K18.FR.07).
            var speaksISO15118  = isOfATx && evse is not null && station.ISO15118?.VehicleAt(evse.Id)?.SpeaksISO15118 == true;

            if (Profile.ChargingSchedules.Count() is var schedules && (schedules < 1 || schedules > (speaksISO15118 ? 3 : 1)))
                return Because("InvalidSchedule",     speaksISO15118
                                                          ? "There must be one, two or three charging schedules!"
                                                          : "There must be exactly one charging schedule!");

            if (Profile.ChargingSchedules.Select(schedule => schedule.Id).Distinct().Count() != schedules)
                return Because("InvalidSchedule",     "The charging schedules must have different ids!");

            foreach (var schedule in Profile.ChargingSchedules)
                if (WhyNot(Profile, schedule, evse) is StatusInfo reason)
                    return reason;

            #endregion

            #region What there is already

            if (!isExternal)
                foreach (var one in installed)
                    if (one.Purpose            == purpose            &&
                        one.Profile.StackLevel == Profile.StackLevel &&
                        one.Profile.Id         != Profile.Id)
                    {

                        var isDuplicate = one.EVSEId == EVSEId

                                              // K01.FR.06, K01.FR.39
                                              ? (!isOfATx || one.Profile.TransactionId == Profile.TransactionId) &&
                                                (one.    Profile.ValidFrom ?? DateTimeOffset.MinValue) < (Profile.    ValidTo ?? DateTimeOffset.MaxValue) &&
                                                (Profile.ValidFrom         ?? DateTimeOffset.MinValue) < (one.Profile.ValidTo ?? DateTimeOffset.MaxValue)

                                              // K01.FR.52, K01.FR.53
                                              : purpose == ChargingProfilePurpose.TxDefaultProfile &&
                                                (one.EVSEId == TheStation || EVSEId == TheStation);

                        if (isDuplicate)
                            return Because("DuplicateProfile", $"The charging profile {one.Profile.Id} has this stackLevel already!");

                    }

            if (installed.Count >= Settings.Entries && !installed.Any(one => one.Profile.Id == Profile.Id))
            {

                // Nobody misses what is over.
                Remove(one => one.Profile.ValidTo <= station.Now);

                if (installed.Count >= Settings.Entries)
                    return Because("TooManyElements", $"There can be {Settings.Entries} charging profiles at most!");

            }

            #endregion

            return null;

        }

        #endregion

        #region (private) WhyNot(Profile, Schedule, EVSE)

        /// <summary>
        /// Why one of the schedules of this charging profile cannot be installed, or null where it can be.
        /// </summary>
        private StatusInfo? WhyNot(ChargingProfile       Profile,
                                   ChargingSchedule      Schedule,
                                   ChargingStationEVSE?  EVSE)
        {

            static StatusInfo Because(String ReasonCode, String Info)
                => new (ReasonCode, Info);

            var purpose     = Profile.ChargingProfilePurpose;
            var isExternal  = purpose == ChargingProfilePurpose.ChargingStationExternalConstraints;
            var isOfATx     = purpose == ChargingProfilePurpose.TxProfile;
            var isDynamic   = Profile.ChargingProfileKind == ChargingProfileKinds.Dynamic;

            #region The schedule

            var periods     = Schedule.ChargingSchedulePeriods.ToArray();

            if (!Settings.RateUnit.Contains(Schedule.ChargingRateUnit))
                return Because("UnsupportedRateUnit", $"The chargingRateUnit '{Schedule.ChargingRateUnit.AsText()}' is not supported!");             // K01.FR.26

            if (periods.Length > Settings.PeriodsPerSchedule)
                return Because("TooManyElements",     $"There can be {Settings.PeriodsPerSchedule} periods at most!");

            // K01.FR.31, K01.FR.36
            if (periods.Length == 0 || periods[0].StartPeriod != TimeSpan.Zero)
                return Because("InvalidSchedule",     "The first period must begin with the schedule!");

            for (var i = 1; i < periods.Length; i++)
                if (periods[i].StartPeriod <= periods[i-1].StartPeriod)
                    return Because("InvalidSchedule", "The periods must be in the order in which they begin!");

            // K01.FR.40, K01.FR.41
            if (Profile.ChargingProfileKind is ChargingProfileKinds.Absolute or ChargingProfileKinds.Recurring && !Schedule.StartSchedule.HasValue)
                return Because("InvalidSchedule",     "The startSchedule is missing!");

            if (Profile.ChargingProfileKind == ChargingProfileKinds.Relative && Schedule.StartSchedule.HasValue)
                return Because("InvalidSchedule",     "A relative charging profile has no startSchedule!");

            // K28.FR.03
            if (isDynamic && periods.Length != 1)
                return Because("InvalidSchedule",     "A dynamic charging profile has exactly one period!");

            // K01.FR.70
            if (purpose == ChargingProfilePurpose.PriorityCharging && Schedule.Duration.HasValue)
                return Because("InvalidSchedule",     "Priority charging has no duration!");

            // K01.FR.123
            if (Schedule.UseLocalTime == true && !Settings.SupportsFeature.UseLocalTime)
                return Because("InvalidSchedule",     "The local time is not supported!");

            // K01.FR.95, K01.FR.124
            if (Schedule.RandomizedDelay > TimeSpan.Zero &&
               (!Settings.SupportsFeature.RandomizedDelay || !(isOfATx || isExternal || purpose == ChargingProfilePurpose.TxDefaultProfile)))
            {
                return Because("InvalidSchedule",     "There cannot be a randomizedDelay!");
            }

            // K01.FR.125
            if (Schedule.LimitAtSoC is not null && !Settings.SupportsFeature.LimitAtSoC)
                return Because("InvalidSchedule",     "A limitAtSoC is not supported!");

            #endregion

            #region Its periods

            var supply      = EVSE is not null
                                  ? SupplyOf(EVSE)
                                  : SupplyOfTheStation();

            var isForDC     = EVSE is not null
                                  ? supply.Phases == 0
                                  : purpose == ChargingProfilePurpose.TxDefaultProfile &&
                                    station.EVSEs.All(one => SupplyOf(one).Phases == 0);

            foreach (var period in periods)
            {

                var mode = period.OperationMode ?? OperationMode.ChargingOnly;

                // K19: the CSMS says what a vehicle does that lets itself be controlled.
                var isControlled = mode == OperationMode.CentralSetpoint &&
                                   isOfATx                               &&
                                   EVSE is not null                      &&
                                   station.ISO15118?.VehicleAt(EVSE.Id)?.IsControlled == true;

                // K01.FR.71, K01.FR.111 - K01.FR.116
                if (!isControlled && mode != OperationMode.ChargingOnly &&
                   (mode != OperationMode.ExternalLimits ||
                    purpose == ChargingProfilePurpose.PriorityCharging ||
                    purpose == ChargingProfilePurpose.ChargingStationMaxProfile))
                {
                    return purpose == ChargingProfilePurpose.PriorityCharging
                               ? Because("InvalidSchedule",       "Priority charging is nothing but charging!")
                               : Because("InvalidOperationMode",  $"The operationMode '{mode}' is not supported!");
                }

                // K01.FR.126
                if (period.EVSESleep == true)
                    return Because("InvalidSchedule", "An EVSE does not sleep while it charges!");

                if (period.Limit.HasValue
                        ? period.Limit.Value.Value < 0
                        : mode == OperationMode.ChargingOnly)
                {
                    return Because("InvalidSchedule", "There must be a limit, and it is not negative!");
                }

                if (isControlled && !(period.Setpoint?.Value >= 0))
                    return Because("InvalidSchedule", "There must be a setpoint, and it is not negative: nobody discharges here!");

                if (period.Limit_L2.HasValue         || period.Limit_L3.HasValue          ||
                    period.DischargeLimit.HasValue   || period.DischargeLimit_L2.HasValue || period.DischargeLimit_L3.HasValue ||
                   (period.Setpoint.HasValue && !isControlled) || period.Setpoint_L2.HasValue       || period.Setpoint_L3.HasValue       ||
                    period.SetpointReactive.HasValue || period.SetpointReactive_L2.HasValue || period.SetpointReactive_L3.HasValue)
                {
                    return Because("InvalidSchedule", "There is one limit for all phases, and nothing else!");
                }

                // K01.FR.44
                if (isForDC && (period.NumberOfPhases.HasValue || period.PhaseToUse.HasValue))
                    return Because("NoPhaseForDC",    "There are no phases with direct current!");

                // K01.FR.43
                if (period.NumberOfPhases is 0 or > 3 ||
                   (period.NumberOfPhases < supply.Phases && Settings.Phases3to1 != true))
                {
                    return Because("InvalidSchedule", "This number of phases is not possible!");
                }

                // K01.FR.48: three phases use all of them, and a single one is the first.
                if (period.PhaseToUse.HasValue && period.PhaseToUse != PhasesToUse.One && period.NumberOfPhases == 1 && Settings.ACPhaseSwitchingSupported != true)
                    return Because("InvalidSchedule", "Nobody can choose the phase!");

            }

            #endregion

            return null;

        }

        #endregion

        #region (internal) Clear(ProfileId) / Clear(Criteria)

        /// <summary>
        /// Remove a charging profile, unless it is an external constraint (K10.FR.03, K10.FR.09).
        /// </summary>
        /// <returns>Whether there was one.</returns>
        internal Boolean Clear(ChargingProfile_Id ProfileId)
            => Clear(one => one.Profile.Id == ProfileId);

        /// <summary>
        /// Remove all charging profiles that match everything that is asked for, unless they are
        /// external constraints or about local generation (K10.FR.04, K10.FR.08).
        /// </summary>
        /// <returns>Whether there was one.</returns>
        internal Boolean Clear(ClearChargingProfile Criteria)

            => Clear(one => one.Purpose != ChargingProfilePurpose.LocalGeneration                                            &&
                            (!Criteria.EVSEId.                HasValue || Criteria.EVSEId.                Value == one.EVSEId)  &&
                            (!Criteria.ChargingProfilePurpose.HasValue || Criteria.ChargingProfilePurpose.Value == one.Purpose) &&
                            (!Criteria.StackLevel.            HasValue || Criteria.StackLevel.            Value == one.Profile.StackLevel));


        private Boolean Clear(Predicate<InstalledChargingProfile> Which)
        {

            Boolean hasCleared;

            lock (profilesLock)
                hasCleared = Remove(one => one.Purpose != ChargingProfilePurpose.ChargingStationExternalConstraints && Which(one)) > 0;

            if (hasCleared)
                station.Memory?.Save();

            return hasCleared;

        }

        #endregion

        #region (internal) Find(EVSEId, Criterion)

        /// <summary>
        /// The charging profiles the CSMS asks for, one part for every EVSE and everybody who has
        /// set some (K09).
        /// </summary>
        /// <param name="EVSEId">The EVSE, 0 for what the station has itself, or null for all.</param>
        /// <param name="Criterion">What they have in common.</param>
        internal IReadOnlyList<(EVSE_Id EVSEId, ChargingLimitSource Source, IReadOnlyList<ChargingProfile> Profiles)> Find(EVSE_Id?                  EVSEId,
                                                                                                                         ChargingProfileCriterion  Criterion)

            => [.. Profiles.
                       Where  (one => (!EVSEId.HasValue || EVSEId.Value == one.EVSEId) &&
                                      (Criterion.ChargingProfileIds.Any()
                                           ? Criterion.ChargingProfileIds.Contains(one.Profile.Id)
                                           : (!Criterion.ChargingProfilePurpose.HasValue || Criterion.ChargingProfilePurpose.Value == one.Purpose)            &&
                                             (!Criterion.StackLevel.            HasValue || Criterion.StackLevel.            Value == one.Profile.StackLevel)) &&
                                      (!Criterion.ChargingLimitSources.Any() || Criterion.ChargingLimitSources.Contains(one.Source))).
                       GroupBy(one => (one.EVSEId, one.Source)).
                       OrderBy(part => part.Key.EVSEId.Value).
                       ThenBy (part => part.Key.Source.ToString(), StringComparer.Ordinal).
                       Select (part => (part.Key.EVSEId, part.Key.Source, (IReadOnlyList<ChargingProfile>) [.. part.Select(one => one.Profile) ])) ];

        #endregion


        #region (internal) BeginsWith(EVSE, Profile) / Follow(EVSE, Machine)

        /// <summary>
        /// Somebody is authorized from afar, and brings a charging profile (F01.FR.08, K05).
        /// </summary>
        internal void BeginsWith(ChargingStationEVSE  EVSE,
                                 ChargingProfile?     Profile)
        {

            // Without smart charging it is ignored.
            if (Profile is null || !IsEnabled)
                return;

            lock (profilesLock)
            {

                Install(
                    EVSE.Id,
                    transactions.TryGetValue(EVSE.Id, out var transaction) && transaction.Id.HasValue
                        ? With(Profile, TransactionId: transaction.Id)
                        : Profile,
                    ChargingLimitSource.CSO
                );

                EVSE.ChargingProfile = LeadingAt(EVSE, station.Now) ?? Profile;

            }

        }


        /// <summary>
        /// Something happened at an EVSE, and this may be the beginning or the end of a transaction.
        /// </summary>
        internal void Follow(ChargingStationEVSE      EVSE,
                             TransactionStateMachine  Machine)
        {

            var hasChanged    = false;
            var isAuthorized  = Machine.Authorization == AuthorizationStates.Authorized;

            if (!Machine.Facts.IsEVConnected)
                EVSE.StateOfCharge = null;

            lock (profilesLock)
            {

                transactions.TryGetValue(EVSE.Id, out var transaction);

                #region It is over

                if (transaction is not null &&
                   (transaction.Id.HasValue
                        ? transaction.Id != Machine.TransactionId
                        : Machine.TransactionId is null && !isAuthorized))
                {

                    // K01.FR.01: a TxProfile is there for its transaction, and goes with it.
                    Remove(one => one.EVSEId  == EVSE.Id                          &&
                                  one.Purpose == ChargingProfilePurpose.TxProfile &&
                                  one.Profile.TransactionId == transaction.Id);

                    transactions.Remove(EVSE.Id);

                    transaction  = null;
                    hasChanged   = true;

                }

                #endregion

                if (transaction is null && (Machine.TransactionId.HasValue || isAuthorized))
                {
                    transaction            = new ATransaction();
                    transactions[EVSE.Id]  = transaction;
                    hasChanged             = true;
                }

                if (transaction is not null)
                {

                    if (transaction.Id is null && Machine.TransactionId.HasValue)
                    {

                        transaction.Id  = Machine.TransactionId;
                        hasChanged      = true;

                        foreach (var one in installed)
                            if (one.EVSEId == EVSE.Id && one.Purpose == ChargingProfilePurpose.TxProfile && one.Profile.TransactionId is null)
                                one.Profile = With(one.Profile, TransactionId: transaction.Id);

                    }

                    if (transaction.ReadySince is null && isAuthorized && Machine.Facts.IsEVConnected)
                    {
                        transaction.ReadySince  = station.Now;
                        hasChanged              = true;
                    }

                    // From here on the CSMS is told what changes.
                    if (hasChanged && transaction.Id.HasValue)
                        transaction.ToldPower  ??= PowerAt(EVSE, station.Now);

                }

                hasChanged &= installed.Count > 0;

            }

            // Not here and now: another EVSE may get more or less than before.
            if (hasChanged)
                InTheBackground(ApplyAndTell);

        }

        #endregion


        #region (private) SupplyOf(EVSE) / SupplyOfTheStation()

        private static ChargingSupply SupplyOf(ChargingStationEVSE EVSE)
        {

            var phases = ChargingInfrastructure.PhasesOf(EVSE);

            return new (
                       phases,
                       phases == 0
                           ? ChargingSupply.DCVoltage
                           : ChargingSupply.ACVoltage,
                       ChargingInfrastructure.MaxPowerOf(EVSE)
                   );

        }

        /// <summary>
        /// The connection to the grid. It is good for all EVSEs together.
        /// </summary>
        private ChargingSupply SupplyOfTheStation()

            => new (
                   ChargingInfrastructure.PhasesOf(station),
                   ChargingSupply.ACVoltage,
                   station.EVSEs.Sum(ChargingInfrastructure.MaxPowerOf)
               );

        #endregion

        #region (private) PlanOf(Installed, EVSE, Now) / PlansOf(Purpose, ...) / PlansFor(EVSE, Now, ...) / PlansForTheStation(Now)

        /// <summary>
        /// The charging profile as it counts at the given EVSE.
        /// </summary>
        /// <param name="Installed">The charging profile.</param>
        /// <param name="EVSE">The EVSE, or null for the whole charging station.</param>
        /// <param name="Now">The time it is.</param>
        /// <param name="Index">Which of its schedules, where this is not the one that counts.</param>
        private ChargingPlan PlanOf(InstalledChargingProfile  Installed,
                                    ChargingStationEVSE?      EVSE,
                                    DateTimeOffset            Now,
                                    Int32?                    Index   = null)
        {

            var profile      = Installed.Profile;
            var schedule     = Index.HasValue
                                   ? Installed.ScheduleAt(Index.Value)
                                   : Installed.Schedule;
            var periods      = schedule.ChargingSchedulePeriods.ToArray();
            var isDynamic    = profile.ChargingProfileKind == ChargingProfileKinds.Dynamic;
            var isExternal   = Installed.Purpose == ChargingProfilePurpose.ChargingStationExternalConstraints ||
                               Installed.Purpose == ChargingProfilePurpose.LocalGeneration                    ||
                               Installed.Purpose == ChargingProfilePurpose.ChargingStationMaxProfile;

            var transaction  = EVSE is not null
                                   ? transactions.GetValueOrDefault(EVSE.Id)
                                   : null;

            #region When it begins, and until when it counts

            DateTimeOffset? start    = profile.ChargingProfileKind switch {
                                           ChargingProfileKinds.Dynamic   => null,
                                           ChargingProfileKinds.Relative  => isExternal
                                                                                 ? Installed.Since
                                                                                 : Installed.Purpose == ChargingProfilePurpose.PriorityCharging
                                                                                       ? transaction?.PrioritySince ?? Now
                                                                                       : transaction?.ReadySince    ?? Now,
                                           _                              => schedule.StartSchedule
                                       };

            var             validTo  = profile.ValidTo;

            // K28.FR.13
            if (isDynamic && schedule.Duration.HasValue)
                validTo = Earlier(validTo, (profile.DynUpdateTime ?? Installed.Since) + schedule.Duration.Value);

            // K01.FR.101, K01.FR.102
            if (Installed.HasExpired)
                validTo = DateTimeOffset.MinValue;

            else if (profile.MaxOfflineDuration.HasValue && station.Connectivity.OfflineSince is DateTimeOffset offlineSince)
                validTo = Earlier(validTo, offlineSince + profile.MaxOfflineDuration.Value);

            #endregion

            #region The random delays

            TimeSpan[]? delays = null;

            // Without a transaction there are none (K08.FR.04).
            if (transaction?.Id is not null                &&
                schedule.RandomizedDelay > TimeSpan.Zero   &&
               !transaction.Delays.TryGetValue(schedule, out delays))
            {

                // K01.FR.93: the first period begins when it should.
                delays = [.. periods.Select((period, i) => i == 0
                                                               ? TimeSpan.Zero
                                                               : TimeSpan.FromSeconds(Random.Shared.NextInt64((Int64) schedule.RandomizedDelay.Value.TotalSeconds + 1))) ];

                transaction.Delays.Add(schedule, delays);

            }

            #endregion

            return new ChargingPlan(

                       (Int64) profile.Id.Value,
                       profile.StackLevel,
                       schedule.ChargingRateUnit == ChargingRateUnits.Watts,

                       [.. periods.Select((period, i) => new ChargingPlanPeriod(
                                                             period.StartPeriod + (delays?[i] ?? TimeSpan.Zero),
                                                             Lower(period.Limit?.Value, period.Setpoint?.Value),
                                                             period.NumberOfPhases,
                                                             period.OperationMode?.ToString()
                                                         )) ]

                   ) {

                       Start       = start,

                       Duration    = isDynamic
                                         ? null
                                         : schedule.Duration,

                       Recurrence  = profile.ChargingProfileKind == ChargingProfileKinds.Recurring
                                         ? profile.RecurrencyKind == RecurrencyKinds.Weekly
                                               ? TimeSpan.FromDays(7)
                                               : TimeSpan.FromDays(1)
                                         : null,

                       ValidFrom   = profile.ValidFrom,
                       ValidTo     = validTo,

                       // K01.FR.100
                       Cap         = schedule.LimitAtSoC is LimitAtSoC limitAtSoC && EVSE?.StateOfCharge?.Value >= limitAtSoC.SoC.Value
                                         ? limitAtSoC.Limit.Value
                                         : null,

                       LocalClock  = schedule.UseLocalTime == true
                                         ? station.ClockSettings.TimeZone.GetUtcOffset
                                         : null

                   };

        }


        private static Decimal? Lower(Decimal? One, Decimal? TheOther)
            => One is null || TheOther < One
                   ? TheOther
                   : One;


        private static DateTimeOffset? Earlier(DateTimeOffset? One, DateTimeOffset TheOther)
            => One < TheOther
                   ? One
                   : TheOther;


        private IReadOnlyCollection<ChargingPlan> PlansOf(ChargingProfilePurpose  Purpose,
                                                          EVSE_Id                 EVSEId,
                                                          ChargingStationEVSE?    EVSE,
                                                          DateTimeOffset          Now)

            => [.. installed.Where (one => one.Purpose == Purpose && one.EVSEId == EVSEId).
                             Select(one => PlanOf(one, EVSE, Now)) ];


        /// <summary>
        /// All that counts at the given EVSE (SC.01).
        /// </summary>
        /// <param name="EVSE">The EVSE.</param>
        /// <param name="Now">The time it is.</param>
        /// <param name="WithTheStation">Whether what is allowed for the whole charging station counts, too.</param>
        /// <param name="Index">Which of the schedules of a TxProfile, where this is not the one that counts.</param>
        private ChargingPlans PlansFor(ChargingStationEVSE  EVSE,
                                       DateTimeOffset       Now,
                                       Boolean              WithTheStation,
                                       Int32?               Index   = null)
        {

            var transaction    = transactions.GetValueOrDefault(EVSE.Id);
            var transactionId  = transaction?.Id ?? (EVSE.IsCharging
                                                         ? EVSE.TransactionId
                                                         : null);

            // Where a profile has nothing to say, the one below it does.
            var alternatives   = new List<IReadOnlyCollection<ChargingPlan>>();

            // K21.FR.04, K22.FR.02
            if (transaction?.PrioritySince is not null)
                alternatives.Add([
                    .. PlansOf(ChargingProfilePurpose.PriorityCharging, EVSE.Id,    EVSE, Now),
                    .. PlansOf(ChargingProfilePurpose.PriorityCharging, TheStation, EVSE, Now)
                ]);

            if (transaction is not null || transactionId.HasValue)
                alternatives.Add([.. installed.Where (one => one.Purpose == ChargingProfilePurpose.TxProfile &&
                                                             one.EVSEId  == EVSE.Id                          &&
                                                             one.Profile.TransactionId == transactionId).
                                               Select(one => PlanOf(one, EVSE, Now, Index)) ]);

            alternatives.Add([
                .. PlansOf(ChargingProfilePurpose.TxDefaultProfile, EVSE.Id,    EVSE, Now),
                .. PlansOf(ChargingProfilePurpose.TxDefaultProfile, TheStation, EVSE, Now)
            ]);

            var purposes       = new List<IReadOnlyList<IReadOnlyCollection<ChargingPlan>>> {
                                     alternatives,
                                     new[] { PlansOf(ChargingProfilePurpose.ChargingStationExternalConstraints, EVSE.Id, EVSE, Now) }
                                 };

            var additional     = new List<IReadOnlyCollection<ChargingPlan>> {
                                     PlansOf(ChargingProfilePurpose.LocalGeneration, EVSE.Id, EVSE, Now)
                                 };

            if (WithTheStation)
            {
                purposes.  Add([ PlansOf(ChargingProfilePurpose.ChargingStationMaxProfile,          TheStation, null, Now) ]);
                purposes.  Add([ PlansOf(ChargingProfilePurpose.ChargingStationExternalConstraints, TheStation, null, Now) ]);
                additional.Add(  PlansOf(ChargingProfilePurpose.LocalGeneration,                    TheStation, null, Now));
            }

            return new ChargingPlans(purposes, additional);

        }


        /// <summary>
        /// What counts for the whole charging station.
        /// </summary>
        private ChargingPlans PlansForTheStation(DateTimeOffset Now)

            => new (
                   [
                       [ PlansOf(ChargingProfilePurpose.ChargingStationMaxProfile,          TheStation, null, Now) ],
                       [ PlansOf(ChargingProfilePurpose.ChargingStationExternalConstraints, TheStation, null, Now) ]
                   ],
                   [     PlansOf(ChargingProfilePurpose.LocalGeneration,                    TheStation, null, Now) ]
               );

        #endregion

        #region (private) LimitsAt(Now) / PowerAt(EVSE, Now) / (internal) IsStopped(EVSE)

        /// <summary>
        /// What every EVSE may have now. What the whole station may take is shared among those that
        /// charge.
        /// </summary>
        private Dictionary<EVSE_Id, PlannedLimit> LimitsAt(DateTimeOffset Now)
        {

            var limits    = station.EVSEs.ToDictionary(evse => evse.Id,
                                                       evse => IsEnabled
                                                                   ? PlansFor(evse, Now, WithTheStation: true).LimitAt(Now, true, SupplyOf(evse))
                                                                   : new PlannedLimit(SupplyOf(evse).MaxPower, SupplyOf(evse).Phases));

            var charging  = station.EVSEs.Where(evse => transactions.TryGetValue(evse.Id, out var transaction) && transaction.Id.HasValue).ToArray();

            if (!IsEnabled || charging.Length < 2)
                return limits;

            var (shares, left) = ChargingPlans.Share(
                                     PlansForTheStation(Now).LimitAt(Now, true, SupplyOfTheStation()).Limit,
                                     charging.ToDictionary(evse => evse.Id,
                                                           evse => Math.Min(evse.RequestedPower?.Value ?? Decimal.MaxValue, limits[evse.Id].Limit))
                                 );

            // What nobody takes may be had by anybody.
            foreach (var (evseId, share) in shares)
                limits[evseId]  = limits[evseId] with { Limit = Math.Min(limits[evseId].Limit, share + left) };

            return limits;

        }


        /// <summary>
        /// The power the EVSE provides now, or would where the EV takes all it gets.
        /// </summary>
        private Decimal PowerAt(ChargingStationEVSE  EVSE,
                                DateTimeOffset       Now)

            => Math.Min(EVSE.RequestedPower?.Value ?? Decimal.MaxValue, LimitsAt(Now)[EVSE.Id].Limit);


        /// <summary>
        /// Whether nothing is allowed at this EVSE now.
        /// </summary>
        internal Boolean IsStopped(ChargingStationEVSE EVSE)
        {

            lock (profilesLock)
            {

                if (installed.Count == 0 || !IsEnabled)
                    return false;

                var now = station.Now;

                return PlansFor(EVSE, now, WithTheStation: true).LimitAt(now, true, SupplyOf(EVSE)).Limit <= 0;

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
            {

                foreach (var transaction in transactions.Values)
                {
                    transaction.ReadySince     += By;
                    transaction.PrioritySince  += By;
                }

                foreach (var one in installed)
                    one.NextUpdate             += By;

            }
        }

        #endregion

        #region (internal) Apply() / Tell() / ApplyAndTell()

        /// <summary>
        /// Limit every EVSE to what it may have now, note down what the CSMS is to be told of it,
        /// and be back when this changes.
        /// </summary>
        internal void Apply()
        {

            var changes = new List<(ChargingStationEVSE EVSE, Boolean IsAnotherPower, OperationMode? NewMode)>();

            lock (profilesLock)
            {

                if (isDisposed)
                    return;

                var now     = station.Now;
                var limits  = LimitsAt(now);

                foreach (var evse in station.EVSEs)
                {

                    var limit            = limits[evse.Id];
                    var isLimited        = IsEnabled && installed.Count > 0;

                    evse.AllowedPower    = isLimited ? Watt.FromW(limit.Limit) : null;
                    evse.AllowedPhases   = isLimited ? limit.Phases            : null;
                    evse.Power           = Allowed(evse, evse.RequestedPower);
                    evse.ChargingProfile = LeadingAt(evse, now);

                    if (!transactions.TryGetValue(evse.Id, out var transaction) || transaction.Id is null)
                    {
                        changes.Add((evse, false, null));
                        continue;
                    }

                    var power            = Math.Min(evse.RequestedPower?.Value ?? Decimal.MaxValue, limit.Limit);
                    var mode             = limit.OperationMode is String text
                                               ? OperationMode.Parse(text)
                                               : OperationMode.ChargingOnly;

                    var isAnotherPower   = IsSignificant(transaction.ToldPower, power);
                    var isAnotherMode    = mode != transaction.ToldMode;

                    if (isAnotherPower)
                        transaction.ToldPower  = power;

                    if (isAnotherMode)
                        transaction.ToldMode   = mode;

                    changes.Add((evse, isAnotherPower, isAnotherMode ? mode : null));

                }

                WaitForTheNextChange(now);

            }

            foreach (var (evse, isAnotherPower, newMode) in changes)
                station.Transactions.LimitsChanged(evse, isAnotherPower, newMode);

            // K16.FR.02
            station.ISO15118?.LimitsChanged();

        }


        /// <summary>
        /// The EV wants another power. This is not what the CSMS is told of a charging rate: that was
        /// somebody else (3.82, ChargingRateChanged).
        /// </summary>
        internal async Task EVWantsAnotherPower(ChargingStationEVSE EVSE)
        {

            lock (profilesLock)
            {

                if (transactions.TryGetValue(EVSE.Id, out var transaction) && transaction.Id.HasValue)
                    transaction.ToldPower = PowerAt(EVSE, station.Now);

                if (installed.Count == 0)
                    return;

            }

            // Where this one takes less, another one may have more.
            await ApplyAndTell();

        }


        /// <summary>
        /// The power the EVSE provides when the EV wants the given one.
        /// </summary>
        internal static Watt? Allowed(ChargingStationEVSE  EVSE,
                                      Watt?                Wanted)

            => EVSE.AllowedPower < Wanted
                   ? EVSE.AllowedPower
                   : Wanted;


        /// <summary>
        /// Whether the CSMS is to be told of a change (SC.03).
        /// </summary>
        private Boolean IsSignificant(Decimal? Before, Decimal Now)

            => Before != Now &&
              (Before is null or 0 ||
               Math.Abs(Now - Before.Value) * 100 / Before.Value > Settings.LimitChangeSignificance.Value);


        /// <summary>
        /// The charging profile of a transaction at the given EVSE that counts now.
        /// </summary>
        private ChargingProfile? LeadingAt(ChargingStationEVSE  EVSE,
                                           DateTimeOffset       Now)
        {

            if (!IsEnabled)
                return null;

            var leading = PlansFor(EVSE, Now, WithTheStation: false).
                              Purposes[0].
                              Select(plans => ChargingPlans.Leading(plans, Now)).
                              FirstOrDefault(found => found.HasValue);

            return leading.HasValue
                       ? installed.First(one => (Int64) one.Profile.Id.Value == leading.Value.Plan.Id).Profile
                       : null;

        }


        /// <summary>
        /// Tell the CSMS what <see cref="Apply"/> has changed at its transactions.
        /// </summary>
        internal async Task Tell()
        {
            foreach (var evse in station.EVSEs)
                await station.Transactions.Send(evse);
        }


        internal async Task ApplyAndTell()
        {
            Apply();
            await Tell();
        }

        #endregion

        #region (private) WaitForTheNextChange(Now) / InTheBackground(What)

        private void WaitForTheNextChange(DateTimeOffset Now)
        {

            timer?.Dispose();
            timer = null;

            // K28.FR.10: whoever is asked for an update answers later.
            foreach (var one in installed)
                if (one.NextUpdate <= Now)
                {
                    one.NextUpdate = Now + one.Profile.DynUpdateInterval;
                    InTheBackground(() => PullAnUpdate(one));
                }

            var next = station.EVSEs.Select(evse => PlansFor(evse, Now, WithTheStation: true).NextChangeAfter(Now)).
                                     Append(PlansForTheStation(Now).NextChangeAfter(Now)).
                                     Concat(installed.Select(one => one.NextUpdate)).
                                     Min();

            if (next is null)
                return;

            var wait = next.Value - Now;

            timer    = station.Clock.CreateTimer(
                           _ => InTheBackground(ApplyAndTell),
                           null,
                           wait > atMost ? atMost : wait < atLeast ? atLeast : wait,
                           Timeout.InfiniteTimeSpan
                       );

        }


        private static void InTheBackground(Func<Task> What)

            => _ = Task.Run(async () => {
                       try
                       {
                           await What();
                       }
                       catch (Exception e)
                       {
                           DebugX.LogException(e, nameof(ChargingStationSmartCharging));
                       }
                   });

        #endregion


        #region CompositeSchedule(EVSEId, Duration, RateUnit = null)

        /// <summary>
        /// What there will be at an EVSE, or at the whole charging station, from now on (K08).
        /// </summary>
        /// <param name="EVSEId">The EVSE, or 0 for the whole charging station.</param>
        /// <param name="Duration">For how long.</param>
        /// <param name="RateUnit">Whether to say this as a power or as a current. Null for whatever the charging profiles prefer.</param>
        /// <returns>The schedule, or null where there is no such EVSE.</returns>
        public CompositeSchedule? CompositeSchedule(EVSE_Id             EVSEId,
                                                    TimeSpan            Duration,
                                                    ChargingRateUnits?  RateUnit   = null)
        {

            ChargingStationEVSE? evse = null;

            if (EVSEId != TheStation && !station.TryGetEVSE(EVSEId, out evse))
                return null;

            lock (profilesLock)
            {

                var now      = station.Now;
                var unit     = RateUnit
                                   ?? installed.FirstOrDefault(one => one.EVSEId == EVSEId || one.EVSEId == TheStation)?.Schedule.ChargingRateUnit
                                   ?? (evse is not null && SupplyOf(evse).Phases == 0
                                           ? ChargingRateUnits.Watts
                                           : ChargingRateUnits.Amperes);
                var inWatts  = unit == ChargingRateUnits.Watts;

                IReadOnlyList<ChargingPlanPeriod> periods;

                if (evse is not null)
                {

                    var plans   = PlansFor(evse, now, WithTheStation: true);
                    var supply  = SupplyOf(evse);

                    periods     = ChargingPlans.Composite(
                                      now,
                                      Duration,
                                      time => plans.LimitAt(time, inWatts, supply),
                                      plans.NextChangeAfter
                                  );

                }

                else
                {

                    // What all of them take together, and never more than the station may (K08.FR.03).
                    var ofTheEVSEs    = station.EVSEs.
                                            Where  (one => station.IsInService(one)).
                                            Select (one => (Plans: PlansFor(one, now, WithTheStation: false), Supply: SupplyOf(one))).
                                            ToArray();
                    var ofTheStation  = PlansForTheStation(now);
                    var supply        = SupplyOfTheStation();

                    periods           = ChargingPlans.Composite(
                                            now,
                                            Duration,
                                            time => {
                                                var together  = ofTheEVSEs.Sum(one => one.Plans.LimitAt(time, true, one.Supply).Limit);
                                                var limit     = ofTheStation.LimitAt(time, inWatts, supply);
                                                return limit with {
                                                           Limit = Math.Min(limit.Limit, supply.Convert(together, true, inWatts, supply.Phases, supply.Phases))
                                                       };
                                            },
                                            time => ofTheEVSEs.Select(one => one.Plans.NextChangeAfter(time)).
                                                               Append(ofTheStation.    NextChangeAfter(time)).
                                                               Min()
                                        );

                }

                return new CompositeSchedule(
                           EVSEId,
                           Duration,
                           now,
                           unit,
                           PeriodsOf(ChargingPlans.Rounded(periods, Duration), inWatts)
                       );

            }

        }

        #endregion


        #region (private static) PeriodsOf(Periods, InWatts)

        private static ChargingSchedulePeriod[] PeriodsOf(IEnumerable<ChargingPlanPeriod>  Periods,
                                                          Boolean                          InWatts)

            => [.. Periods.Select(period => {

                       var mode   = period.OperationMode is String text
                                        ? OperationMode.Parse(text)
                                        : (OperationMode?) null;

                       var limit  = InWatts
                                        ? ChargingRateValue.ParseWatts  (period.Limit!.Value)
                                        : ChargingRateValue.ParseAmperes(period.Limit!.Value);

                       return new ChargingSchedulePeriod(
                                  StartPeriod:      period.Start,
                                  NumberOfPhases:   period.Phases > 0
                                                        ? period.Phases
                                                        : null,
                                  Limit:            mode == OperationMode.CentralSetpoint ? null  : limit,
                                  Setpoint:         mode == OperationMode.CentralSetpoint ? limit : null,
                                  OperationMode:    mode
                              );

                   }) ];

        #endregion

        #region (private static) With(Profile, TransactionId = null, Limit = null, DynUpdateTime = null)

        /// <summary>
        /// The same charging profile with something else.
        /// </summary>
        private static ChargingProfile With(ChargingProfile                         Profile,
                                            Transaction_Id?                         TransactionId   = null,
                                            Func<ChargingRateUnits, ChargingRateValue?>?  Limit     = null,
                                            DateTimeOffset?                         DynUpdateTime   = null)

            => new (
                   Profile.Id,
                   Profile.StackLevel,
                   Profile.ChargingProfilePurpose,
                   Profile.ChargingProfileKind,

                   Limit is null
                       ? Profile.ChargingSchedules
                       : Profile.ChargingSchedules.Select(schedule => new ChargingSchedule(
                                                                          schedule.Id,
                                                                          schedule.ChargingRateUnit,
                                                                          schedule.ChargingSchedulePeriods.Select(period => new ChargingSchedulePeriod(
                                                                                                                                StartPeriod:      period.StartPeriod,
                                                                                                                                NumberOfPhases:   period.NumberOfPhases,
                                                                                                                                PhaseToUse:       period.PhaseToUse,
                                                                                                                                Limit:            Limit(schedule.ChargingRateUnit),
                                                                                                                                OperationMode:    period.OperationMode,
                                                                                                                                CustomData:       period.CustomData
                                                                                                                            )),
                                                                          schedule.StartSchedule,
                                                                          schedule.Duration,
                                                                          schedule.MinChargingRate,
                                                                          schedule.UseLocalTime,
                                                                          schedule.RandomizedDelay,
                                                                          schedule.LimitAtSoC,
                                                                          CustomData:  schedule.CustomData
                                                                      )),

                   TransactionId ?? Profile.TransactionId,
                   Profile.RecurrencyKind,
                   Profile.ValidFrom,
                   Profile.ValidTo,
                   Profile.MaxOfflineDuration,
                   Profile.InvalidAfterOfflineDuration,
                   Profile.DynUpdateInterval,
                   DynUpdateTime ?? Profile.DynUpdateTime,
                   Profile.PriceScheduleSignature,
                   Profile.CustomData
               );

        #endregion

        #region (internal) ToJSON() / Restore(JSON)

        /// <summary>
        /// The charging profiles that are still there after a restart (K01.FR.27).
        /// </summary>
        internal JArray ToJSON()

            => new (Profiles.Where (one => persistent.Contains(one.Purpose)).
                             Select(one => new JObject(
                                               new JProperty("evse",        one.EVSEId.Value),
                                               new JProperty("since",       one.Since.ToString("o")),
                                               new JProperty("hasExpired",  one.HasExpired),
                                               new JProperty("profile",     one.Profile.ToJSON())
                                           )));

        internal void Restore(IEnumerable<JObject> JSON)
        {

            lock (profilesLock)
                foreach (var one in JSON)
                {

                    if (!ChargingProfile.TryParse((JObject) one["profile"]!, out var profile, out var errorResponse))
                    {
                        DebugX.Log($"Charging station '{station.Id}': A charging profile cannot be read any more: {errorResponse}");
                        continue;
                    }

                    installed.Add(
                        new InstalledChargingProfile(
                            EVSE_Id.Parse(one["evse"]!.Value<UInt16>()),
                            profile,
                            SourceOf(profile.ChargingProfilePurpose),
                            ChargingStationMemory.TimeOf(one["since"])
                        ) {
                            HasExpired  = one["hasExpired"]?.Value<Boolean>() == true,
                            NextUpdate  = profile.DynUpdateInterval > TimeSpan.Zero
                                              ? station.Now + profile.DynUpdateInterval
                                              : null
                        }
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
