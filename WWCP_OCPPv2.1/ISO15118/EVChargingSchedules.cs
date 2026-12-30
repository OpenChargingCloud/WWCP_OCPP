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
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// The charging schedule an electric vehicle has made for itself, and whether it keeps to what it was
    /// offered (K15.FR.09, K15.FR.11, K17.FR.09, K17.FR.11).
    /// </summary>
    public static class EVChargingSchedules
    {

        /// <summary>
        /// The voltage between a phase and neutral, where a limit in amperes is compared with one in watts.
        /// </summary>
        public const Decimal Voltage = 230;


        #region IsWithin(EVSchedule, Offered, TimeBase, Phases, out WhyNot)

        /// <summary>
        /// Whether the vehicle never wants more than it was offered.
        /// </summary>
        /// <param name="EVSchedule">The charging schedule of the vehicle.</param>
        /// <param name="Offered">The charging schedule it was offered.</param>
        /// <param name="TimeBase">When a schedule without a time of its own begins.</param>
        /// <param name="Phases">The number of phases of a limit that does not name them; 1 for direct current.</param>
        /// <param name="WhyNot">Where it wants more.</param>
        public static Boolean IsWithin(ChargingSchedule  EVSchedule,
                                       ChargingSchedule  Offered,
                                       DateTimeOffset    TimeBase,
                                       Byte              Phases,
                                       out String?       WhyNot)
        {

            var evStart       = EVSchedule.StartSchedule ?? TimeBase;
            var offeredStart  = Offered.   StartSchedule ?? TimeBase;

            // A limit can only change where a period of one of the two begins. Around this moment the higher
            // one counts, so the new one shows itself a little later.
            foreach (var time in EVSchedule.ChargingSchedulePeriods.Select(period => evStart      + period.StartPeriod).
                                 Concat(Offered.  ChargingSchedulePeriods.Select(period => offeredStart + period.StartPeriod)).
                                 SelectMany(time => new[] { time, time + TimeSpan.FromSeconds(2) }).
                                 Distinct().
                                 Order())
            {

                if (PowerAt(EVSchedule, evStart,      time, Phases) is Decimal wanted  &&
                    MostAround(Offered, offeredStart, time, Phases) is Decimal allowed &&
                    wanted > allowed + Tolerance(allowed, EVSchedule.PowerTolerance ?? Offered.PowerTolerance))
                {
                    WhyNot = $"{wanted:0.#} W are more than the {allowed:0.#} W there are at {time.ToISO8601()}!";
                    return false;
                }

            }

            WhyNot = null;
            return true;

        }


        /// <summary>
        /// Amperes have one decimal place, and a vehicle rounds.
        /// </summary>
        private static Decimal Tolerance(Decimal  Allowed,
                                         Watt?    PowerTolerance)

            => Math.Max(Allowed * 0.005m, PowerTolerance?.Value ?? 0);

        #endregion

        #region (private) MostAround(Schedule, Start, Time, Phases)

        /// <summary>
        /// ISO 15118 knows whole seconds only: a vehicle that follows a limit to the letter may be up to one
        /// second early or late.
        /// </summary>
        private static Decimal? MostAround(ChargingSchedule  Schedule,
                                           DateTimeOffset    Start,
                                           DateTimeOffset    Time,
                                           Byte              Phases)

            => new[] {
                   PowerAt(Schedule, Start, Time - TimeSpan.FromSeconds(1), Phases),
                   PowerAt(Schedule, Start, Time,                           Phases),
                   PowerAt(Schedule, Start, Time + TimeSpan.FromSeconds(1), Phases)
               }.Max();

        #endregion

        #region (private) PowerAt(Schedule, Start, Time, Phases)

        /// <summary>
        /// What a schedule allows at some time in watts, or null when it says nothing about it.
        /// </summary>
        private static Decimal? PowerAt(ChargingSchedule  Schedule,
                                        DateTimeOffset    Start,
                                        DateTimeOffset    Time,
                                        Byte              Phases)
        {

            if (Time < Start || Time >= Start + Schedule.Duration)
                return null;

            var period = Schedule.ChargingSchedulePeriods.LastOrDefault(period => Start + period.StartPeriod <= Time);

            return (period?.Limit ?? period?.Setpoint)?.Value is Decimal value
                       ? Schedule.ChargingRateUnit == ChargingRateUnits.Amperes
                             ? value * Voltage * (period!.NumberOfPhases ?? Phases)
                             : value
                       : null;

        }

        #endregion

    }

}
