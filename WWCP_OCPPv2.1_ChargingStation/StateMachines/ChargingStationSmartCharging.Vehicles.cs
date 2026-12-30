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
    /// What a vehicle that speaks ISO 15118 can choose from.
    /// </summary>
    public sealed partial class ChargingStationSmartCharging
    {

        #region (internal) OffersFor(EVSE, Duration, MaxPeriods = null)

        /// <summary>
        /// The charging schedules for the vehicle at the given EVSE: one for each the CSMS has sent for its
        /// transaction, and what else counts there is in all of them (K15.FR.22, K18.FR.23).
        /// </summary>
        /// <param name="EVSE">The EVSE.</param>
        /// <param name="Duration">For how long.</param>
        /// <param name="MaxPeriods">How many periods the vehicle can take.</param>
        internal IReadOnlyList<VehicleOffer> OffersFor(ChargingStationEVSE  EVSE,
                                                       TimeSpan             Duration,
                                                       UInt16?              MaxPeriods   = null)
        {

            lock (profilesLock)
            {

                var now            = station.Now;
                var supply         = SupplyOf(EVSE);
                var transactionId  = transactions.GetValueOrDefault(EVSE.Id)?.Id;

                var schedules      = IsEnabled && transactionId.HasValue
                                         ? installed.Where (one => one.Purpose == ChargingProfilePurpose.TxProfile &&
                                                                   one.EVSEId  == EVSE.Id                          &&
                                                                   one.Profile.TransactionId == transactionId      &&
                                                                  !one.HasExpired).
                                                     OrderByDescending(one => one.Profile.StackLevel).
                                                     FirstOrDefault()?.
                                                     Profile.ChargingSchedules.ToArray() ?? []
                                         : [];

                var offers         = new List<VehicleOffer>();

                for (var i = 0; i < Math.Max(schedules.Length, 1); i++)
                {

                    var plans      = IsEnabled
                                         ? PlansFor(EVSE, now, WithTheStation: true, Index: i)
                                         : null;

                    var periods    = plans is null
                                         ? [ new ChargingPlanPeriod(TimeSpan.Zero, supply.MaxPower, supply.Phases) ]
                                         : ChargingPlans.Rounded(
                                               ChargingPlans.Composite(
                                                   now,
                                                   Duration,
                                                   time => plans.LimitAt(time, true, supply),
                                                   plans.NextChangeAfter
                                               ),
                                               Duration
                                           );

                    var schedule   = schedules.ElementAtOrDefault(i);
                    var id         = schedule?.Id ?? ChargingSchedule_Id.Parse(1);

                    offers.Add(
                        new VehicleOffer(
                            id,
                            new ChargingSchedule(
                                id,
                                ChargingRateUnits.Watts,
                                PeriodsOf(AtMost(MaxPeriods, periods), InWatts: true),
                                StartSchedule:  now,
                                Duration:       Duration
                            ),
                            schedule
                        )
                    );

                }

                return offers;

            }

        }


        /// <summary>
        /// As many periods as a vehicle can take. Where there are more, two that are much alike become one,
        /// with the lower of their limits.
        /// </summary>
        private static List<ChargingPlanPeriod> AtMost(UInt16?                             MaxPeriods,
                                                       IReadOnlyList<ChargingPlanPeriod>  Periods)
        {

            var periods = Periods.ToList();

            while (periods.Count > Math.Max(MaxPeriods ?? UInt16.MaxValue, (UInt16) 1))
            {

                var i           = Enumerable.Range(0, periods.Count - 1).
                                             MinBy(index => Math.Abs((periods[index].Limit ?? 0) - (periods[index + 1].Limit ?? 0)));

                periods[i]      = periods[i] with {
                                      Limit   = Math.Min(periods[i].Limit  ?? Decimal.MaxValue, periods[i + 1].Limit  ?? Decimal.MaxValue),
                                      Phases  = periods[i].Phases < periods[i + 1].Phases ? periods[i].Phases : periods[i + 1].Phases
                                  };

                periods.RemoveAt(i + 1);

            }

            return periods;

        }

        #endregion

        #region (internal) Choose(EVSE, ScheduleId)

        /// <summary>
        /// The vehicle has chosen one of the charging schedules of its transaction.
        /// </summary>
        internal void Choose(ChargingStationEVSE   EVSE,
                             ChargingSchedule_Id?  ScheduleId)
        {
            lock (profilesLock)
            {

                var transactionId = transactions.GetValueOrDefault(EVSE.Id)?.Id;
                var ofIts         = installed.Where(one => one.Purpose == ChargingProfilePurpose.TxProfile &&
                                                           one.EVSEId  == EVSE.Id                          &&
                                                           one.Profile.TransactionId == transactionId).
                                              ToArray();

                // Those of the other stack levels belong to it by their position (K15.FR.22).
                var index         = ofIts.OrderByDescending(one => one.Profile.StackLevel).
                                          Select(one => one.Profile.ChargingSchedules.Select(schedule => schedule.Id).ToList()).
                                          FirstOrDefault()?.
                                          FindIndex(id => id == ScheduleId) ?? -1;

                foreach (var one in ofIts)
                    one.Chosen = index < 0
                                     ? null
                                     : one.ScheduleAt(index).Id;

            }
        }

        #endregion

        #region (internal) InTheUnitOf(EVSE, Schedule, RateUnit)

        /// <summary>
        /// The charging schedule of a vehicle in the words of the CSMS: ISO 15118 only knows watts.
        /// </summary>
        internal ChargingSchedule InTheUnitOf(ChargingStationEVSE  EVSE,
                                              ChargingSchedule     Schedule,
                                              ChargingRateUnits?   RateUnit)
        {

            if (RateUnit != ChargingRateUnits.Amperes || Schedule.ChargingRateUnit != ChargingRateUnits.Watts)
                return Schedule;

            var supply = SupplyOf(EVSE);

            return new ChargingSchedule(
                       Schedule.Id,
                       ChargingRateUnits.Amperes,
                       Schedule.ChargingSchedulePeriods.Select(period => {

                           ChargingRateValue? InAmperes(ChargingRateValue? Value)
                               => Value.HasValue
                                      ? ChargingRateValue.ParseAmperes(
                                            Math.Floor(supply.Convert(
                                                           Value.Value.Value,
                                                           true,
                                                           false,
                                                           period.NumberOfPhases ?? supply.Phases,
                                                           period.NumberOfPhases ?? supply.Phases
                                                       ) * 10) / 10
                                        )
                                      : null;

                           return new ChargingSchedulePeriod(
                                      StartPeriod:     period.StartPeriod,
                                      NumberOfPhases:  period.NumberOfPhases,
                                      Limit:           InAmperes(period.Limit),
                                      Setpoint:        InAmperes(period.Setpoint),
                                      OperationMode:   period.OperationMode
                                  );

                       }),
                       Schedule.StartSchedule,
                       Schedule.Duration
                   );

        }

        #endregion

    }

}
