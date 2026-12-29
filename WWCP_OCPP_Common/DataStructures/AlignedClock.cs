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

namespace cloud.charging.open.protocols.OCPP
{

    /// <summary>
    /// The evenly spaced intervals of a day, of which the first one starts at midnight UTC.
    /// </summary>
    public static class AlignedClock
    {

        /// <summary>
        /// When the next interval starts. The first one of the next day does so at midnight, whether
        /// the last one was a whole one or not; and where one is longer than a day, they are counted
        /// from the beginning of 1970.
        /// </summary>
        /// <param name="Now">What time it is.</param>
        /// <param name="Interval">The length of an interval.</param>
        public static DateTimeOffset Next(DateTimeOffset  Now,
                                          TimeSpan        Interval)
        {

            if (Interval <= TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(Interval), Interval, "An interval has a length!");

            var midnight  = new DateTimeOffset(Now.UtcDateTime.Date, TimeSpan.Zero);
            var isLong    = Interval > TimeSpan.FromDays(1);
            var from      = isLong ? DateTimeOffset.UnixEpoch : midnight;
            var next      = from + TimeSpan.FromTicks(((Now - from).Ticks / Interval.Ticks + 1) * Interval.Ticks);

            return isLong || next < midnight.AddDays(1)
                       ? next
                       : midnight.AddDays(1);

        }

    }

}
