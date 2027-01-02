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

using NUnit.Framework;

using cloud.charging.open.protocols.OCPP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.DataStructures
{

    /// <summary>
    /// Unit tests for the intervals that are aligned to the clock.
    /// </summary>
    [TestFixture]
    public class AlignedClockTests
    {

        #region (class) AClock

        /// <summary>
        /// A clock whose timers are only due when a test says so - which may be too early.
        /// </summary>
        private sealed class AClock : TimeProvider
        {

            private sealed class ATimer(Action Then) : ITimer
            {
                public Action?         Then { get; private set; } = Then;
                public void            Dispose()                                   => Then = null;
                public ValueTask       DisposeAsync()                              { Dispose(); return ValueTask.CompletedTask; }
                public Boolean         Change(TimeSpan DueTime, TimeSpan Period)   => true;
            }

            private ATimer?        timer;

            public  DateTimeOffset Now         { get; set; }
            public  TimeSpan       Wait        { get; private set; }
            public  Boolean        IsWaiting   => timer?.Then is not null;

            public override ITimer CreateTimer(TimerCallback Callback, Object? State, TimeSpan DueTime, TimeSpan Period)
            {
                Wait = DueTime;
                return timer = new ATimer(() => Callback(State));
            }

            public void RingAt(DateTimeOffset Now)
            {
                this.Now = Now;
                timer?.Then?.Invoke();
            }

        }

        #endregion

        #region TheNextInterval_Test(...)

        [TestCase("2026-12-29T10:07:00Z",     900,    "2026-12-29T10:15:00Z")]
        [TestCase("2026-12-29T10:15:00Z",     900,    "2026-12-29T10:30:00Z")]
        [TestCase("2026-12-29T10:14:59.999Z", 900,    "2026-12-29T10:15:00Z")]
        [TestCase("2026-12-29T23:59:00Z",     900,    "2026-12-30T00:00:00Z")]
        [TestCase("2026-12-29T23:30:00Z",     25200,  "2026-12-30T00:00:00Z")]
        [TestCase("2026-12-29T23:30:00Z",     86400,  "2026-12-30T00:00:00Z")]
        [TestCase("1970-01-02T00:00:00Z",     172800, "1970-01-03T00:00:00Z")]
        public void TheNextInterval_Test(String Now, Int32 Seconds, String Next)
        {
            Assert.That(AlignedClock.Next(DateTimeOffset.Parse(Now), TimeSpan.FromSeconds(Seconds)),
                        Is.EqualTo(DateTimeOffset.Parse(Next)));
        }

        #endregion

        #region EveryIntervalBeginsOnce_Test()

        /// <summary>
        /// A timer that is early tells nothing yet, and one that is late does not tell more than one
        /// interval.
        /// </summary>
        [Test]
        public void EveryIntervalBeginsOnce_Test()
        {

            var midnight  = new DateTimeOffset(2026, 12, 29, 0, 0, 0, TimeSpan.Zero);
            var clock     = new AClock { Now = midnight.AddSeconds(5) };
            var interval  = TimeSpan.FromSeconds(10);
            var begun     = new List<Double>();

            using var timer = new AlignedTimer(
                                  clock,
                                  () => clock.Now,
                                  () => interval,
                                  at => begun.Add((at - midnight).TotalSeconds),
                                  e  => Assert.Fail(e.Message)
                              );

            timer.Restart();
            Assert.That(clock.Wait,       Is.EqualTo(TimeSpan.FromSeconds(5)));

            clock.RingAt(midnight.AddSeconds(9.9999));
            Assert.That(begun,            Is.Empty);

            clock.RingAt(midnight.AddSeconds(10));
            clock.RingAt(midnight.AddSeconds(19.9));
            clock.RingAt(midnight.AddSeconds(20.1));
            Assert.That(begun,            Is.EqualTo(new[] { 10d, 20d }));

            clock.RingAt(midnight.AddSeconds(57));
            Assert.That(begun,            Is.EqualTo(new[] { 10d, 20d, 30d }));
            Assert.That(clock.Wait,       Is.EqualTo(TimeSpan.FromSeconds(3)));

            // The clock is set back.
            clock.RingAt(midnight.AddSeconds(12));
            Assert.That(begun,            Has.Count.EqualTo(3));
            Assert.That(clock.Wait,       Is.EqualTo(TimeSpan.FromSeconds(8)));

            interval = TimeSpan.Zero;
            timer.Restart();
            Assert.That(clock.IsWaiting,  Is.False);

        }

        #endregion

        #region LongIntervals_Test()

        [Test]
        public void LongIntervals_Test()
        {

            var clock     = new AClock { Now = new DateTimeOffset(2026, 12, 29, 1, 0, 0, TimeSpan.Zero) };
            var begun     = new List<DateTimeOffset>();

            using var timer = new AlignedTimer(
                                  clock,
                                  () => clock.Now,
                                  () => TimeSpan.FromSeconds(Int32.MaxValue),
                                  begun.Add,
                                  e  => Assert.Fail(e.Message)
                              );

            timer.Restart();
            clock.RingAt(clock.Now.AddHours(1));

            Assert.Multiple(() => {
                Assert.That(clock.Wait,       Is.EqualTo(TimeSpan.FromHours(1)));
                Assert.That(clock.IsWaiting,  Is.True);
                Assert.That(begun,            Is.Empty);
            });

        }

        #endregion

    }

}
