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
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// What changes the limits besides a SetChargingProfile: updates of dynamic charging profiles
    /// (K28), an external system (K11 - K14, K23, K29), and priority charging (K21, K22).
    /// </summary>
    public sealed partial class ChargingStationSmartCharging
    {

        #region Data

        // What the CSMS was not told yet about the limits of an external system: it was offline.
        private readonly Dictionary<(EVSE_Id EVSEId, Boolean IsLocalGeneration), Func<Task>>  untold = [];

        // The last limits of an external system the CSMS was told of, or will be, in watts. Many small
        // changes are a big one.
        private readonly Dictionary<(EVSE_Id EVSEId, Boolean IsLocalGeneration), Decimal>     told   = [];

        #endregion


        #region (internal) Update(ProfileId, Update)

        /// <summary>
        /// Another limit for a dynamic charging profile (K28.FR.06, K28.FR.12).
        /// </summary>
        /// <returns>Why this is not possible, or null.</returns>
        internal StatusInfo? Update(ChargingProfile_Id      ProfileId,
                                    ChargingScheduleUpdate  Update)
        {

            InstalledChargingProfile? found;

            lock (profilesLock)
            {

                found = installed.FirstOrDefault(one => one.Profile.Id == ProfileId);

                // K28.FR.11
                if (found is null || found.Profile.ChargingProfileKind != ChargingProfileKinds.Dynamic)
                    return new StatusInfo("InvalidProfile",   $"There is no dynamic charging profile {ProfileId}!");

                if (Update.Limit is not ChargingRateValue limit || limit.Value < 0 ||
                    Update.Limit_L2.HasValue         || Update.Limit_L3.HasValue            ||
                    Update.DischargeLimit.HasValue   || Update.DischargeLimit_L2.HasValue   || Update.DischargeLimit_L3.HasValue   ||
                    Update.Setpoint.HasValue         || Update.Setpoint_L2.HasValue         || Update.Setpoint_L3.HasValue         ||
                    Update.SetpointReactive.HasValue || Update.SetpointReactive_L2.HasValue || Update.SetpointReactive_L3.HasValue)
                {
                    return new StatusInfo("InvalidSchedule",  "There is one limit for all phases, and nothing else!");
                }

                SetLimit(found, limit);

            }

            Save(found.Profile);

            return null;

        }


        private void SetLimit(InstalledChargingProfile  Installed,
                              ChargingRateValue?        Limit)
        {

            var now               = station.Now;

            Installed.Profile     = With(
                                        Installed.Profile,
                                        Limit:          unit => Limit?.WithUnit(unit),
                                        DynUpdateTime:  now
                                    );

            Installed.NextUpdate  = Installed.Profile.DynUpdateInterval > TimeSpan.Zero
                                        ? now + Installed.Profile.DynUpdateInterval
                                        : null;

        }

        #endregion

        #region (private) PullAnUpdate(Installed)

        /// <summary>
        /// Ask the CSMS for the limit of a dynamic charging profile (K28.FR.10).
        /// </summary>
        private async Task PullAnUpdate(InstalledChargingProfile Installed)
        {

            if (!station.Connectivity.IsOnline || !station.IsAccepted)
                return;

            var response = await station.PullDynamicScheduleUpdate(Installed.Profile.Id);

            if (response.Status != ChargingProfileStatus.Accepted ||
                response.ChargingScheduleUpdate is not ChargingScheduleUpdate update)
            {
                return;
            }

            if (Update(Installed.Profile.Id, update) is StatusInfo reason)
                DebugX.Log($"Charging station '{station.Id}': The update of the charging profile {Installed.Profile.Id} is of no use: {reason.AdditionalInfo}");

            else
                await ApplyAndTell();

        }

        #endregion


        #region SetExternalLimit(...) / SetExternalSchedule(...) / ReleaseExternalLimit(...)

        /// <summary>
        /// An external system, as an energy management system, limits an EVSE or the whole charging
        /// station (K11, K12, K29).
        /// </summary>
        /// <param name="Limit">The most power, or the most current per phase.</param>
        /// <param name="EVSEId">The EVSE, or null for the whole charging station.</param>
        /// <param name="Source">Who wants this.</param>
        /// <param name="IsGridCritical">Whether the grid needs this.</param>
        /// <param name="Duration">After which time this is over, unless it is said again.</param>
        /// <returns>False, where nobody listens to external systems.</returns>
        public Task<Boolean> SetExternalLimit(ChargingRateValue     Limit,
                                              EVSE_Id?              EVSEId           = null,
                                              ChargingLimitSource?  Source           = null,
                                              Boolean?              IsGridCritical   = null,
                                              TimeSpan?             Duration         = null)

            => SetFromOutside(
                   ChargingProfilePurpose.ChargingStationExternalConstraints,
                   Limit,
                   null,
                   EVSEId,
                   Source,
                   IsGridCritical,
                   Duration
               );


        /// <summary>
        /// An external system limits an EVSE or the whole charging station with a schedule (K11, K12).
        /// </summary>
        /// <param name="Schedule">The schedule. It begins now where it does not say when.</param>
        /// <param name="EVSEId">The EVSE, or null for the whole charging station.</param>
        /// <param name="Source">Who wants this.</param>
        /// <param name="IsGridCritical">Whether the grid needs this.</param>
        /// <returns>False, where nobody listens to external systems, or the schedule is none.</returns>
        public Task<Boolean> SetExternalSchedule(ChargingSchedule      Schedule,
                                                 EVSE_Id?              EVSEId           = null,
                                                 ChargingLimitSource?  Source           = null,
                                                 Boolean?              IsGridCritical   = null)

            => SetFromOutside(
                   ChargingProfilePurpose.ChargingStationExternalConstraints,
                   null,
                   Schedule,
                   EVSEId,
                   Source,
                   IsGridCritical,
                   null
               );


        /// <summary>
        /// The external system limits the EVSE or the whole charging station no longer (K13).
        /// </summary>
        /// <param name="EVSEId">The EVSE, or null for the whole charging station.</param>
        /// <returns>False, where there was no such limit.</returns>
        public Task<Boolean> ReleaseExternalLimit(EVSE_Id? EVSEId = null)
            => ReleaseFromOutside(ChargingProfilePurpose.ChargingStationExternalConstraints, EVSEId);

        #endregion

        #region SetLocalGeneration(...) / ReleaseLocalGeneration(...)

        /// <summary>
        /// There is power from here, as from the sun, on top of what is allowed (K23).
        /// </summary>
        /// <param name="Power">The power, or the current per phase.</param>
        /// <param name="EVSEId">The EVSE, or null for the whole charging station.</param>
        /// <param name="Source">Who says so.</param>
        /// <param name="Duration">After which time this is over, unless it is said again.</param>
        /// <returns>False, where nobody listens to external systems.</returns>
        public Task<Boolean> SetLocalGeneration(ChargingRateValue     Power,
                                                EVSE_Id?              EVSEId     = null,
                                                ChargingLimitSource?  Source     = null,
                                                TimeSpan?             Duration   = null)

            => SetFromOutside(
                   ChargingProfilePurpose.LocalGeneration,
                   Power,
                   null,
                   EVSEId,
                   Source,
                   null,
                   Duration
               );


        /// <summary>
        /// There is no power from here any more.
        /// </summary>
        /// <param name="EVSEId">The EVSE, or null for the whole charging station.</param>
        /// <returns>False, where there was none.</returns>
        public Task<Boolean> ReleaseLocalGeneration(EVSE_Id? EVSEId = null)
            => ReleaseFromOutside(ChargingProfilePurpose.LocalGeneration, EVSEId);

        #endregion

        #region (private) SetFromOutside(...) / ReleaseFromOutside(...)

        private async Task<Boolean> SetFromOutside(ChargingProfilePurpose  Purpose,
                                                   ChargingRateValue?      Limit,
                                                   ChargingSchedule?       Schedule,
                                                   EVSE_Id?                EVSEId,
                                                   ChargingLimitSource?    Source,
                                                   Boolean?                IsGridCritical,
                                                   TimeSpan?               Duration)
        {

            var evseId             = EVSEId ?? TheStation;
            var source             = Source ?? ChargingLimitSource.EMS;
            var isLocalGeneration  = Purpose == ChargingProfilePurpose.LocalGeneration;

            if (!IsEnabled || Settings.ExternalControlSignalsEnabled == false                     ||
                (evseId != TheStation && !station.TryGetEVSE(evseId, out _))                      ||
                (isLocalGeneration    && !Settings.SupportedAdditionalPurposes.Contains(Purpose)) ||
                // K11.FR.05: the CSO has the CSMS for this.
                source == ChargingLimitSource.CSO)
            {
                return false;
            }

            ChargingSchedule  schedule;
            Boolean           isNews;

            lock (profilesLock)
            {

                var now       = station.Now;
                var existing  = installed.FirstOrDefault(one => one.Purpose == Purpose && one.EVSEId == evseId && one.Source != ChargingLimitSource.CSO);

                #region The CSMS may have left the limit to the external system (K29.FR.03)

                var leftToThem = Limit.HasValue && !isLocalGeneration
                                     ? installed.Where(one => IsLeftToThem(one, evseId)).ToArray()
                                     : [];

                if (leftToThem.Length > 0)
                {

                    isNews    = IsAnotherLimit(leftToThem[0], evseId, isLocalGeneration, Limit!.Value);

                    foreach (var one in leftToThem)
                        SetLimit(one, InUnitOf(one, Limit.Value));

                    schedule  = leftToThem[0].Schedule;

                }

                #endregion

                // K11.FR.07, K12.FR.07
                else if (!isLocalGeneration && Settings.ExternalConstraintsProfileDisallowed == true)
                    return false;

                else
                {

                    // K29.FR.04
                    schedule      = Schedule is null
                                        ? new ChargingSchedule(
                                              ChargingSchedule_Id.Parse(1),
                                              Limit!.Value.Unit == ChargingRateUnits.Watts
                                                  ? ChargingRateUnits.Watts
                                                  : ChargingRateUnits.Amperes,
                                              [ new ChargingSchedulePeriod(
                                                    StartPeriod:    TimeSpan.Zero,
                                                    Limit:          Limit.Value,
                                                    OperationMode:  isLocalGeneration
                                                                        ? null
                                                                        : OperationMode.ExternalLimits
                                                ) ],
                                              Duration:  Duration
                                          )
                                        : Schedule.StartSchedule.HasValue
                                              ? Schedule
                                              : new ChargingSchedule(
                                                    Schedule.Id,
                                                    Schedule.ChargingRateUnit,
                                                    Schedule.ChargingSchedulePeriods,
                                                    now,
                                                    Schedule.Duration
                                                );

                    var profile   = new ChargingProfile(
                                        existing?.Profile.Id ?? NextExternalId(),
                                        0,
                                        Purpose,
                                        Schedule is null
                                            ? ChargingProfileKinds.Dynamic
                                            : ChargingProfileKinds.Absolute,
                                        [ schedule ]
                                    );

                    if (WhyNot(evseId, profile) is StatusInfo reason)
                    {
                        DebugX.Log($"Charging station '{station.Id}': The limit of an external system is of no use: {reason.ReasonCode}, {reason.AdditionalInfo}");
                        return false;
                    }

                    isNews        = !Limit.HasValue || IsAnotherLimit(existing, evseId, isLocalGeneration, Limit.Value);

                    Install(evseId, profile, source);

                }

                if (isNews && Limit.HasValue)
                    told[(evseId, isLocalGeneration)] = InWatts(evseId, Limit.Value);

            }

            Apply();

            // K11.FR.02, K12.FR.02: a small change is not worth it.
            if (isNews)
                await TellFromOutside(
                          evseId,
                          isLocalGeneration,
                          () => station.NotifyChargingLimit(
                                    new ChargingLimit(source, IsGridCritical, isLocalGeneration),
                                    // K11.FR.03, K12.FR.03
                                    Settings.NotifyChargingLimitWithSchedules == true
                                        ? [ schedule ]
                                        : [],
                                    evseId == TheStation
                                        ? null
                                        : evseId
                                )
                      );

            await Tell();

            return true;

        }


        private async Task<Boolean> ReleaseFromOutside(ChargingProfilePurpose  Purpose,
                                                       EVSE_Id?                EVSEId)
        {

            var evseId             = EVSEId ?? TheStation;
            var isLocalGeneration  = Purpose == ChargingProfilePurpose.LocalGeneration;
            var source             = ChargingLimitSource.EMS;

            lock (profilesLock)
            {

                var existing = installed.FirstOrDefault(one => one.Purpose == Purpose && one.EVSEId == evseId && one.Source != ChargingLimitSource.CSO);

                if (existing is not null)
                {
                    source = existing.Source;
                    Remove(one => ReferenceEquals(one, existing));
                }

                else
                {

                    var leftToThem = isLocalGeneration
                                         ? []
                                         : installed.Where(one => IsLeftToThem(one, evseId) && LimitOf(one).HasValue).ToArray();

                    if (leftToThem.Length == 0)
                        return false;

                    foreach (var one in leftToThem)
                        SetLimit(one, null);

                }

                told.Remove((evseId, isLocalGeneration));

            }

            Apply();

            // K13.FR.02, K14.FR.02
            await TellFromOutside(
                      evseId,
                      isLocalGeneration,
                      () => station.SendClearedChargingLimit(
                                source,
                                evseId == TheStation
                                    ? null
                                    : evseId
                            )
                  );

            // K13.FR.03
            await Tell();

            return true;

        }


        /// <summary>
        /// Whether the CSMS has set a charging profile for this EVSE that takes its limit from an
        /// external system.
        /// </summary>
        private static Boolean IsLeftToThem(InstalledChargingProfile  Installed,
                                            EVSE_Id                   EVSEId)

            => Installed.Purpose                     is var purpose                &&
               Installed.Profile.ChargingProfileKind == ChargingProfileKinds.Dynamic  &&
              (purpose == ChargingProfilePurpose.TxProfile || purpose == ChargingProfilePurpose.TxDefaultProfile) &&
               Installed.Schedule.ChargingSchedulePeriods.First().OperationMode == OperationMode.ExternalLimits   &&
              (EVSEId == TheStation || Installed.EVSEId == EVSEId || Installed.EVSEId == TheStation);

        private static ChargingRateValue? LimitOf(InstalledChargingProfile Installed)
            => Installed.Schedule.ChargingSchedulePeriods.First().Limit;


        /// <summary>
        /// Whether the CSMS is to be told of this limit: there was none, or it was told quite another
        /// one (SC.03).
        /// </summary>
        private Boolean IsAnotherLimit(InstalledChargingProfile?  Installed,
                                       EVSE_Id                    EVSEId,
                                       Boolean                    IsLocalGeneration,
                                       ChargingRateValue          Limit)

            => Installed is null                                                       ||
               Installed.Profile.ChargingProfileKind != ChargingProfileKinds.Dynamic   ||
              !LimitOf(Installed).HasValue                                             ||
              !told.TryGetValue((EVSEId, IsLocalGeneration), out var before)           ||
               IsSignificant(before, InWatts(EVSEId, Limit));


        /// <summary>
        /// The limit of an external system as a power.
        /// </summary>
        private Decimal InWatts(EVSE_Id            EVSEId,
                                ChargingRateValue  Limit)
        {

            var supply = station.TryGetEVSE(EVSEId, out var evse)
                             ? SupplyOf(evse)
                             : SupplyOfTheStation();

            return supply.Convert(Limit.Value, Limit.Unit == ChargingRateUnits.Watts, true, null, supply.Phases);

        }


        private ChargingRateValue InUnitOf(InstalledChargingProfile  Installed,
                                           ChargingRateValue         Limit)
        {

            var unit     = Installed.Schedule.ChargingRateUnit;

            if (Limit.Unit == unit || Limit.Unit == ChargingRateUnits.Unknown)
                return Limit.WithUnit(unit);

            var supply   = station.TryGetEVSE(Installed.EVSEId, out var evse)
                               ? SupplyOf(evse)
                               : SupplyOfTheStation();

            return unit == ChargingRateUnits.Watts
                       ? ChargingRateValue.ParseWatts  (supply.Convert(Limit.Value, false, true,  null, supply.Phases))
                       : ChargingRateValue.ParseAmperes(supply.Convert(Limit.Value, true,  false, null, supply.Phases));

        }


        /// <summary>
        /// The next identification for a charging profile of an external system (K01.FR.82): from the
        /// other end than the ones of a CSMS, where nobody has said which ones are free.
        /// </summary>
        private ChargingProfile_Id NextExternalId()
        {

            var id = (UInt64) (Settings.MaxExternalConstraintsId ?? Int32.MaxValue);

            while (id > 0 && installed.Any(one => one.Profile.Id.Value == id))
                id--;

            return ChargingProfile_Id.Parse(id);

        }

        #endregion

        #region (private) TellFromOutside(...) / (internal) WentOffline() / WasOffline(For) / BackOnline()

        /// <summary>
        /// Tell the CSMS of a limit of an external system, now or once it can be reached.
        /// </summary>
        private async Task TellFromOutside(EVSE_Id     EVSEId,
                                           Boolean     IsLocalGeneration,
                                           Func<Task>  Send)
        {

            var canBeReached = station.Connectivity.IsOnline && station.IsAccepted;

            // Only the last word counts.
            lock (profilesLock)
            {
                if (canBeReached)
                    untold.Remove((EVSEId, IsLocalGeneration));
                else
                    untold[(EVSEId, IsLocalGeneration)] = Send;
            }

            if (canBeReached)
                await Send();

        }


        /// <summary>
        /// The station is offline, and some charging profiles count only for a while then (K01.FR.101).
        /// </summary>
        internal void WentOffline()
        {
            if (Profiles.Any(one => one.Profile.MaxOfflineDuration.HasValue))
                InTheBackground(ApplyAndTell);
        }


        /// <summary>
        /// The station is online again: some charging profiles never count again (K01.FR.102).
        /// </summary>
        /// <param name="For">For how long it was not.</param>
        internal void WasOffline(TimeSpan For)
        {

            lock (profilesLock)
                foreach (var one in installed)
                    if (one.Profile.InvalidAfterOfflineDuration == true && one.Profile.MaxOfflineDuration < For)
                        one.HasExpired = true;

        }


        /// <summary>
        /// The CSMS can be reached again: tell it what an external system has done meanwhile.
        /// </summary>
        internal async Task BackOnline()
        {

            Func<Task>[] toTell;

            lock (profilesLock)
            {

                if (!station.IsAccepted)
                    return;

                toTell = [.. untold.Values ];
                untold.Clear();

            }

            foreach (var tell in toTell)
                await tell();

        }

        #endregion


        #region UsePriorityCharging(TransactionId, Activate) / UsePriorityCharging(EVSEId, Activate)

        /// <summary>
        /// The CSMS wants a transaction to be charged with priority, or no longer (K21).
        /// </summary>
        internal (PriorityChargingStatus Status, StatusInfo? Info) UsePriorityCharging(Transaction_Id  TransactionId,
                                                                                       Boolean         Activate)
        {

            lock (profilesLock)
            {

                var (evseId, transaction) = transactions.FirstOrDefault(one => one.Value.Id == TransactionId);

                // K21.FR.02
                if (transaction is null)
                    return (PriorityChargingStatus.Rejected,
                            new StatusInfo("TxNotFound", $"There is no transaction '{TransactionId}'!"));

                // K21.FR.01
                if (Activate && !installed.Any(one => one.Purpose == ChargingProfilePurpose.PriorityCharging &&
                                                     (one.EVSEId == evseId || one.EVSEId == TheStation)))
                {
                    return (PriorityChargingStatus.NoProfile,
                            new StatusInfo("NotFound",   "There is no charging profile for priority charging!"));
                }

                transaction.PrioritySince = Activate
                                                ? transaction.PrioritySince ?? station.Now
                                                : null;

            }

            Apply();

            return (PriorityChargingStatus.Accepted, null);

        }


        /// <summary>
        /// The EV driver wants to be charged with priority, or no longer (K22).
        /// </summary>
        /// <param name="EVSEId">The EVSE.</param>
        /// <param name="Activate">Whether with priority.</param>
        /// <returns>False, where this is not possible.</returns>
        public async Task<Boolean> UsePriorityCharging(EVSE_Id  EVSEId,
                                                       Boolean  Activate)
        {

            Transaction_Id? transactionId;

            lock (profilesLock)
                transactionId = transactions.GetValueOrDefault(EVSEId)?.Id;

            if (!transactionId.HasValue ||
                UsePriorityCharging(transactionId.Value, Activate).Status != PriorityChargingStatus.Accepted)
            {
                return false;
            }

            await TellOfPriority(transactionId.Value, Activate);

            return true;

        }


        /// <summary>
        /// Tell the CSMS that a transaction is charged with priority, or no longer (K21.FR.05,
        /// K21.FR.08, K22.FR.03, K22.FR.05).
        /// </summary>
        internal async Task TellOfPriority(Transaction_Id  TransactionId,
                                           Boolean         IsActive)
        {
            await station.NotifyPriorityCharging(TransactionId, IsActive);
            await Tell();
        }

        #endregion

    }

}
