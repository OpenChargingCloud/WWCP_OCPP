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

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// When a vehicle charges: it says what it needs, is offered some charging schedules, and chooses one
    /// (K15 - K20).
    /// </summary>
    public sealed partial class ChargingStationISO15118
    {

        #region AskFor(EVSEId, Needs, MaxScheduleTuples = null, CancellationToken = default)

        /// <summary>
        /// A vehicle says what it needs, and waits for an offer.
        /// </summary>
        /// <param name="EVSEId">The EVSE.</param>
        /// <param name="Needs">What it needs. Those of ISO 15118-20 have a control mode.</param>
        /// <param name="MaxScheduleTuples">How many periods of a charging schedule it can take.</param>
        /// <param name="CancellationToken">An optional token to cancel this.</param>
        /// <returns>One charging schedule, or up to three of them; and none when the vehicle is refused, and its transaction has ended.</returns>
        public async Task<IReadOnlyList<VehicleOffer>> AskFor(EVSE_Id            EVSEId,
                                                              ChargingNeeds      Needs,
                                                              UInt16?            MaxScheduleTuples   = null,
                                                              CancellationToken  CancellationToken   = default)
        {

            if (!station.TryGetEVSE(EVSEId, out var evse))
                return [];

            var vehicle               = vehicles.GetOrAdd(EVSEId, id => new ConnectedVehicle(id));
            var profile               = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            // K16.FR.09: it was asked to negotiate, so the CSMS knows what it needs.
            var wasAsked              = vehicle.ShallRenegotiate;

            vehicle.IsNegotiating     = true;
            vehicle.ShallRenegotiate  = false;
            vehicle.Needs             = Needs;
            vehicle.MaxScheduleTuples = MaxScheduleTuples;
            vehicle.WaitsForAProfile  = wasAsked
                                            ? null
                                            : profile;

            if (wasAsked)
                return Offer(evse, vehicle);

            var isEdition20           = Needs.ControlMode.HasValue;
            var receivedAt            = station.Now;

            // K15.FR.15, K15.FR.20, K17.FR.15, K17.FR.17
            if (!IsOnline)
            {
                vehicle.UntoldNeeds = (Needs, receivedAt);
                return Offer(evse, vehicle);
            }

            // What it needs is worth something for the CSMS when it knows who this is.
            await station.Transactions.Send(evse);

            using var waiting         = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken, station.Connectivity.WhileConnected);

            var response              = await station.NotifyEVChargingNeeds(
                                                  EVSEId,
                                                  Needs,
                                                  MaxScheduleTuples:  MaxScheduleTuples,
                                                  CancellationToken:  waiting.Token
                                              );

            if (response.Result.ResultCode != ResultCode.OK)
            {

                if (!IsOnline)
                    vehicle.UntoldNeeds = (Needs, receivedAt);

                return Offer(evse, vehicle);

            }

            vehicle.UntoldNeeds       = null;

            // K18.FR.22, K19.FR.16, Q01.FR.06: with ISO 15118-2 this only means that there will be no
            // charging profile (K15.FR.04).
            if (response.Status == NotifyEVChargingNeedsStatus.Rejected && isEdition20)
            {

                vehicle.IsNegotiating  = false;
                vehicle.Offers         = [];

                await station.Transactions.End(
                          [ evse ],
                          TriggerReason.        AbnormalCondition,
                          StopTransactionReason.ReqEnergyTransferRejected
                      );

                return [];

            }

            // K18.FR.05, K19.FR.05: "The Charging Station does not have to wait": the profile comes later, and
            // the vehicle negotiates once more. ISO 15118-2 has to wait for it.
            if (response.Status == NotifyEVChargingNeedsStatus.Accepted ||
               (response.Status == NotifyEVChargingNeedsStatus.Processing && !isEdition20))
            {
                try
                {
                    await profile.Task.WaitAsync(WaitForAProfile, station.Clock, waiting.Token);
                }
                catch (TimeoutException)
                { }
                catch (OperationCanceledException) when (!CancellationToken.IsCancellationRequested)
                { }
            }

            return Offer(evse, vehicle);

        }

        #endregion

        #region (private) Offer(EVSE, Vehicle)

        private IReadOnlyList<VehicleOffer> Offer(ChargingStationEVSE  EVSE,
                                                  ConnectedVehicle     Vehicle)
        {

            Vehicle.WaitsForAProfile  = null;
            Vehicle.Offers            = OffersFor(EVSE, Vehicle);

            return Vehicle.Offers;

        }


        private IReadOnlyList<VehicleOffer> OffersFor(ChargingStationEVSE  EVSE,
                                                      ConnectedVehicle     Vehicle)
        {

            var duration = Vehicle.Needs?.DepartureTime - station.Now;

            return station.SmartCharging.OffersFor(
                       EVSE,
                       duration > TimeSpan.Zero
                           ? TimeSpan.FromSeconds(Math.Ceiling(duration.Value.TotalSeconds))
                           : defaultDuration,
                       Vehicle.MaxScheduleTuples
                   );

        }

        #endregion

        #region Choose(EVSEId, ScheduleId = null, EVSchedule = null, TimeBase = null, PowerToleranceAcceptance = null)

        /// <summary>
        /// A vehicle has chosen one of the charging schedules, and says how it wants to charge.
        /// </summary>
        /// <param name="EVSEId">The EVSE.</param>
        /// <param name="ScheduleId">The charging schedule, or null for the first one.</param>
        /// <param name="EVSchedule">How it wants to charge, or null when it does not say so.</param>
        /// <param name="TimeBase">When its own charging schedule begins, now by default.</param>
        /// <param name="PowerToleranceAcceptance">Whether it accepts the power tolerance. Only in ISO 15118-20.</param>
        /// <returns>Null, or why this is not possible: then nothing has changed.</returns>
        public async Task<String?> Choose(EVSE_Id               EVSEId,
                                          ChargingSchedule_Id?  ScheduleId                 = null,
                                          ChargingSchedule?     EVSchedule                 = null,
                                          DateTimeOffset?       TimeBase                   = null,
                                          Boolean?              PowerToleranceAcceptance   = null)
        {

            if (!station.TryGetEVSE(EVSEId, out var evse) ||
                VehicleAt(EVSEId) is not ConnectedVehicle vehicle ||
                vehicle.Offers.Count == 0)
            {
                return "Nothing was offered!";
            }

            var choice    = ScheduleId.HasValue
                                ? vehicle.Offers.FirstOrDefault(offer => offer.Id == ScheduleId.Value)
                                : vehicle.Offers[0];

            if (choice is null)
                return $"There is no charging schedule {ScheduleId}!";

            var timeBase  = TimeBase ?? station.Now;

            // K15.FR.09, K17.FR.09. What a vehicle says that is controlled does not matter (K19.FR.10).
            if (EVSchedule is not null && !vehicle.IsControlled &&
               !EVChargingSchedules.IsWithin(
                    EVSchedule,
                    choice.Limits,
                    timeBase,
                    Math.Max(ChargingInfrastructure.PhasesOf(evse), (Byte) 1),
                    out var whyNot))
            {
                return whyNot;
            }

            vehicle.Choice         = choice;
            vehicle.IsNegotiating  = false;

            station.SmartCharging.Choose(evse, choice.FromTheCSMS?.Id);

            await station.SmartCharging.ApplyAndTell();

            // K19.FR.10: exactly what the CSMS has sent. K15.FR.19: a vehicle that says nothing does what it
            // was offered; and where the CSMS has offered nothing, there is nothing to tell.
            var schedule  = vehicle.IsControlled
                                ? choice.FromTheCSMS
                                : EVSchedule ?? (choice.FromTheCSMS is null ? null : choice.Limits);

            if (schedule is not null && IsOnline)
                await station.NotifyEVChargingSchedule(
                          timeBase,
                          EVSEId,
                          vehicle.IsControlled
                              ? schedule
                              : station.SmartCharging.InTheUnitOf(evse, schedule, choice.FromTheCSMS?.ChargingRateUnit),
                          choice.FromTheCSMS is not null
                              ? (UInt32) choice.FromTheCSMS.Id.Value   // K15.FR.21, K17.FR.18
                              : null,
                          PowerToleranceAcceptance,
                          CancellationToken:  station.Connectivity.WhileConnected
                      );

            return null;

        }

        #endregion


        #region (internal) HasAProfile(EVSEId) / LimitsChanged()

        /// <summary>
        /// The CSMS has sent the charging profile of a transaction.
        /// </summary>
        internal void HasAProfile(EVSE_Id EVSEId)
            => VehicleAt(EVSEId)?.WaitsForAProfile?.TrySetResult();


        /// <summary>
        /// There may be something else for the vehicles than before (K16.FR.02).
        /// </summary>
        internal void LimitsChanged()
        {

            foreach (var vehicle in vehicles.Values)
            {

                // Who is controlled does what it is told, and who negotiates gets the latest anyway.
                if (vehicle.Choice is null       ||
                    vehicle.IsNegotiating        ||
                    vehicle.ShallRenegotiate     ||
                    vehicle.IsControlled         ||
                   !station.TryGetEVSE(vehicle.EVSEId, out var evse) ||
                   !evse.IsCharging)
                {
                    continue;
                }

                if (AreTheSame(vehicle.Offers, OffersFor(evse, vehicle), station.Now))
                    continue;

                vehicle.ShallRenegotiate = true;

                InTheBackground(() => Raise(OnRenegotiationWanted, vehicle));

            }

        }


        /// <summary>
        /// Whether two offers are the same from now on, for as long as both of them say something.
        /// </summary>
        private static Boolean AreTheSame(IReadOnlyList<VehicleOffer>  Old,
                                          IReadOnlyList<VehicleOffer>  New,
                                          DateTimeOffset               Now)

            => Old.Count == New.Count &&
               Old.Zip(New).All(both => both.First.Id == both.Second.Id &&
                                        both.First.FromTheCSMS is null == both.Second.FromTheCSMS is null &&
                                        LimitsFrom(both.First. Limits, both.Second.Limits, Now).All(limits => Math.Abs(limits.One - limits.TheOther) < 1));


        private static IEnumerable<(Decimal One, Decimal TheOther)> LimitsFrom(ChargingSchedule  One,
                                                                               ChargingSchedule  TheOther,
                                                                               DateTimeOffset    Now)
        {

            var until = new[] { EndOf(One), EndOf(TheOther) }.Min();

            // Both have rounded when they begin: a second is no difference.
            foreach (var time in new[] { One, TheOther }.
                                     SelectMany(schedule => schedule.ChargingSchedulePeriods.Select(period => schedule.StartSchedule!.Value + period.StartPeriod)).
                                     Append    (Now).
                                     Select    (time     => time + TimeSpan.FromSeconds(1.5)).
                                     Where     (time     => time > Now && time < until))
            {
                yield return (LimitAt(One, time), LimitAt(TheOther, time));
            }

            static DateTimeOffset EndOf(ChargingSchedule Schedule)
                => Schedule.StartSchedule!.Value + (Schedule.Duration ?? defaultDuration);

            static Decimal LimitAt(ChargingSchedule Schedule, DateTimeOffset Time)
            {
                var period = Schedule.ChargingSchedulePeriods.Last(period => period.StartPeriod == TimeSpan.Zero ||
                                                                             Schedule.StartSchedule!.Value + period.StartPeriod <= Time);
                return (period.Limit ?? period.Setpoint)?.Value ?? Decimal.MaxValue;
            }

        }

        #endregion

        #region (internal) BackOnline()

        /// <summary>
        /// The station is online again: the CSMS hears what the vehicles need (K15.FR.20, K17.FR.17). When it
        /// has a charging profile for one of them, this one negotiates anew.
        /// </summary>
        internal async Task BackOnline()
        {

            foreach (var vehicle in vehicles.Values)
            {

                if (vehicle.UntoldNeeds is not (ChargingNeeds needs, DateTimeOffset since) ||
                   !station.TryGetEVSE(vehicle.EVSEId, out var evse))
                {
                    continue;
                }

                await station.Transactions.Send(evse);

                var response = await station.NotifyEVChargingNeeds(
                                         vehicle.EVSEId,
                                         needs,
                                         since,
                                         vehicle.MaxScheduleTuples,
                                         CancellationToken:  station.Connectivity.WhileConnected
                                     );

                if (response.Result.ResultCode == ResultCode.OK)
                    vehicle.UntoldNeeds = null;

            }

            await RefreshStatuses();

        }

        #endregion

    }

}
