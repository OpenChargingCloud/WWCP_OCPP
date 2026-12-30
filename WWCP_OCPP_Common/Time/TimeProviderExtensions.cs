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
    /// Extension methods for clocks.
    /// </summary>
    public static class TimeProviderExtensions
    {

        /// <summary>
        /// A clock that nobody sets: the one below a <see cref="SynchronizedClock"/>, and any other
        /// clock itself.
        /// </summary>
        /// <remarks>
        /// How long something may take, and how old it is, is measured by it. A request that has 30
        /// seconds has 30 seconds, also when the clock of the node is an hour ahead of the one its
        /// messages are stamped by, or is set while the answer is on its way. And what a station has
        /// kept for its CSMS is not years old, only because it had to be told what year it is.
        /// </remarks>
        /// <param name="Clock">A clock.</param>
        public static TimeProvider SteadyClock(this TimeProvider Clock)

            => Clock is SynchronizedClock clock
                   ? clock.Below.SteadyClock()
                   : Clock;

        /// <summary>
        /// What time it is by a clock that nobody sets, see <see cref="SteadyClock"/>.
        /// </summary>
        /// <param name="Clock">A clock.</param>
        public static DateTimeOffset SteadyNow(this TimeProvider Clock)
            => Clock.SteadyClock().GetUtcNow();

    }

}
