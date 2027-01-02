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

namespace cloud.charging.open.protocols.OCPP
{

    /// <summary>
    /// Does something at the beginning of every interval of the <see cref="AlignedClock"/>: once, and
    /// never before its time.
    /// </summary>
    /// <param name="Clock">The timers used.</param>
    /// <param name="Now">What time it is.</param>
    /// <param name="Interval">The length of an interval, as it is now; zero for never.</param>
    /// <param name="Then">What to do, given when the interval began.</param>
    /// <param name="OnException">What to do when this fails.</param>
    public sealed class AlignedTimer(TimeProvider            Clock,
                                     Func<DateTimeOffset>    Now,
                                     Func<TimeSpan>          Interval,
                                     Action<DateTimeOffset>  Then,
                                     Action<Exception>       OnException) : IDisposable
    {

        #region Data

        // No timer waits forever, and somebody may set the clock meanwhile.
        private static readonly TimeSpan         atMost    = TimeSpan.FromHours(1);

        // A timer may be somewhat early.
        private static readonly TimeSpan         atLeast   = TimeSpan.FromMilliseconds(1);

        private readonly        Object           timerLock = new();
        private                 ITimer?          timer;
        private                 DateTimeOffset?  last;
        private                 Boolean          isDisposed;

        #endregion

        #region Restart()

        /// <summary>
        /// Wait for the next interval, as long as one is now.
        /// </summary>
        public void Restart()
        {
            lock (timerLock)
            {

                timer?.Dispose();
                timer = null;

                var interval = isDisposed
                                   ? TimeSpan.Zero
                                   : Interval();

                if (interval > TimeSpan.Zero)
                    WaitUntil(AlignedClock.Next(Now(), interval));

            }
        }

        #endregion

        #region (private) WaitUntil(Next) / IsOver(Next)

        private void WaitUntil(DateTimeOffset Next)
        {

            var wait = Next - Now();

            timer    = Clock.CreateTimer(
                           _ => IsOver(Next),
                           null,
                           wait > atMost ? atMost : wait < atLeast ? atLeast : wait,
                           Timeout.InfiniteTimeSpan
                       );

        }


        private void IsOver(DateTimeOffset Next)
        {

            var hasBegun = false;

            lock (timerLock)
            {

                if (isDisposed)
                    return;

                // Another timer may have been faster, when this one was replaced in the last moment.
                if (Now() >= Next && last != Next)
                {
                    last      = Next;
                    hasBegun  = true;
                }

            }

            if (hasBegun)
            {
                try
                {
                    Then(Next);
                }
                catch (Exception e)
                {
                    OnException(e);
                }
            }

            Restart();

        }

        #endregion

        #region Dispose()

        /// <summary>
        /// Wait no longer.
        /// </summary>
        public void Dispose()
        {
            lock (timerLock)
            {
                isDisposed = true;
                timer?.Dispose();
                timer      = null;
            }
        }

        #endregion

    }

}
