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
    /// A clock that can be set, on top of one that cannot: that of the computer, say, or that of a
    /// test. As long as nobody sets it, it is the clock below.
    /// </summary>
    /// <remarks>
    /// Only what time it is changes. How long something takes does not: whoever waits for five
    /// seconds waits for five seconds, also when the clock is set meanwhile. What has to happen at a
    /// certain time has to look anew, and <see cref="OnSet"/> tells when.
    ///
    /// For tests time can also pass at once (<see cref="Travel"/>), or faster and slower than it does
    /// (<see cref="RunAt"/>). The latter holds for the timers that are started from then on.
    /// </remarks>
    /// <param name="Below">The clock below.</param>
    public sealed class SynchronizedClock(TimeProvider Below) : TimeProvider
    {

        #region Data

        /// <summary>
        /// How far it was ahead at a certain time of the clock below, and how fast it runs since then.
        /// </summary>
        private sealed record State(TimeSpan        Offset,
                                    DateTimeOffset  Since,
                                    Double          Rate);

        private readonly Lock   stateLock   = new ();
        private volatile State  state       = new (TimeSpan.Zero, DateTimeOffset.MinValue, 1);

        #endregion

        #region Properties

        /// <summary>
        /// The clock below.
        /// </summary>
        public TimeProvider                Below     { get; } = Below;

        /// <summary>
        /// How far this clock is ahead of the one below.
        /// </summary>
        public TimeSpan                    Offset
            => OffsetAt(Below.GetUtcNow());

        /// <summary>
        /// How fast this clock runs: 2 for twice as fast as the one below.
        /// </summary>
        public Double                      Rate
            => state.Rate;

        public override TimeZoneInfo       LocalTimeZone
            => Below.LocalTimeZone;

        public override Int64              TimestampFrequency
            => Below.TimestampFrequency;

        #endregion

        #region Events

        /// <summary>
        /// It is another time now: by how much, and whether the clock was wrong before. If it was not,
        /// this time has passed, as far as anybody here knows. Zero when it only runs faster or slower.
        /// </summary>
        public event Action<TimeSpan, Boolean>?  OnSet;

        #endregion


        #region Set(By) / Travel(By)

        /// <summary>
        /// The clock is wrong: set it forwards, or backwards.
        /// </summary>
        /// <param name="By">By how much.</param>
        public void Set(TimeSpan By)
            => Move(By, IsCorrection: true);


        /// <summary>
        /// Let this time pass at once. This is for tests.
        /// </summary>
        /// <param name="By">How much time.</param>
        public void Travel(TimeSpan By)
            => Move(By, IsCorrection: false);


        private void Move(TimeSpan  By,
                          Boolean   IsCorrection)
        {

            if (By == TimeSpan.Zero)
                return;

            lock (stateLock)
                state = state with { Offset = state.Offset + By };

            OnSet?.Invoke(By, IsCorrection);

        }

        #endregion

        #region RunAt(Rate)

        /// <summary>
        /// Let the clock run faster or slower from now on. This is for tests.
        /// </summary>
        /// <param name="Rate">How fast: 1 as the clock below, 2 for twice as fast.</param>
        public void RunAt(Double Rate)
        {

            if (!Double.IsFinite(Rate) || Rate <= 0)
                throw new ArgumentOutOfRangeException(nameof(Rate), "A clock neither stands still, nor does it run backwards!");

            lock (stateLock)
            {
                var now = Below.GetUtcNow();
                state   = new State(OffsetAt(now), now, Rate);
            }

            OnSet?.Invoke(TimeSpan.Zero, false);

        }

        #endregion

        #region (private) OffsetAt(Now)

        private TimeSpan OffsetAt(DateTimeOffset Now)
        {

            var current = state;

            return current.Rate == 1
                       ? current.Offset
                       : current.Offset + (Now - current.Since) * (current.Rate - 1);

        }

        #endregion


        public override DateTimeOffset GetUtcNow()
        {
            var now = Below.GetUtcNow();
            return now + OffsetAt(now);
        }

        public override Int64 GetTimestamp()
            => Below.GetTimestamp();

        public override ITimer CreateTimer(TimerCallback  Callback,
                                           Object?        State,
                                           TimeSpan       DueTime,
                                           TimeSpan       Period)

            => new Timer(this, Below.CreateTimer(Callback, State, Real(DueTime), Real(Period)));


        /// <summary>
        /// How long this is for the clock below. A timer takes nothing below a millisecond.
        /// </summary>
        private TimeSpan Real(TimeSpan Time)

            => Time <= TimeSpan.Zero || Rate == 1
                   ? Time
                   : TimeSpan.FromMilliseconds(Math.Max(1, Math.Round(Time.TotalMilliseconds / Rate)));


        private sealed class Timer(SynchronizedClock  Clock,
                                   ITimer             Below) : ITimer
        {

            public Boolean Change(TimeSpan DueTime, TimeSpan Period)
                => Below.Change(Clock.Real(DueTime), Clock.Real(Period));

            public void Dispose()
                => Below.Dispose();

            public ValueTask DisposeAsync()
                => Below.DisposeAsync();

        }


        public override String ToString()
            => $"{GetUtcNow():O}, {Offset} ahead of the clock below";

    }

}
