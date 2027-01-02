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

using cloud.charging.open.protocols.OCPP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The time of this node.
    /// </summary>
    public partial class TestChargingStationNode
    {

        #region Properties

        /// <summary>
        /// Keeps the clock of this node right, or null when nobody does.
        /// </summary>
        public TimeKeeping?  Time              { get; private set; }

        /// <summary>
        /// Whether the CSMS may let time pass at once, or faster than it does: TimeTravel and
        /// AdjustTimeScale. This is for test benches, as nothing this station says about the time is
        /// true afterwards. It takes a <see cref="SynchronizedClock"/>.
        /// </summary>
        public Boolean       MayTravelInTime   { get; set; }

        #endregion


        #region KeepsItsTime(params Groups)

        /// <summary>
        /// This charging station keeps its clock right from now on. To be called before the station
        /// boots, and with a <see cref="SynchronizedClock"/> as its clock.
        /// </summary>
        /// <remarks>
        /// Its time servers are asked at once, and again and again. Until they have answered, and
        /// where there are none, the time of the CSMS counts, as it tells it with every
        /// BootNotification and Heartbeat.
        /// </remarks>
        /// <param name="Groups">Its time servers, or nothing for the time of the CSMS only.</param>
        public TimeKeeper KeepsItsTime(params IEnumerable<TimeServerGroup> Groups)
        {

            if (Time is not null)
                throw new InvalidOperationException("This charging station keeps its time already!");

            Time = new TimeKeeping(
                       this,
                       Groups,
                       ComesFromItsCSMS,
                       (type, techInfo) => QueueSecurityEventAsync(type, techInfo)
                   );

            KeptBy(Time.Source);

            // Whoever has time servers of its own goes on to answer for them.
            SyncNetworkTimeProcessor ??= (timestamp, sender, connection, request, ct) => Time.SyncNetworkTime(request);
            TestTimeServerProcessor  ??= (timestamp, sender, connection, request, ct) => Time.TestTimeServer (request);

            Time.Keeper.Start();

            return Time.Keeper;

        }

        #endregion

        #region (private) FollowTheClock()

        /// <summary>
        /// Whatever happens at a certain time has to look anew when the clock was set.
        /// </summary>
        private void FollowTheClock()
        {

            if (Clock is SynchronizedClock clock)
                clock.OnSet += (by, isCorrection) => {

                    if (isCorrection)
                    {
                        Simulator.    ClockWasSet(by);
                        Connectivity. ClockWasSet(by);
                        Transactions. ClockWasSet(by);
                        SmartCharging.ClockWasSet(by);
                        DERControls.  ClockWasSet(by);
                        Tariffs?.     ClockWasSet(by);
                    }

                    MonitorsHaveAnotherTime(by, isCorrection);

                    EventStreams.ClockWasSet(by, isCorrection);
                    Transactions.WaitForTheClock();

                    _ = Task.Run(async () => {
                            try
                            {
                                await SmartCharging.ApplyAndTell();
                                await DERControls.  Update();
                            }
                            catch (Exception e)
                            {
                                DebugX.LogException(e, $"Charging station '{Id}': it is another time now");
                            }
                        });

                };

        }

        #endregion

        #region (private) TravelTo(Timestamp) / RunAt(Scale)

        /// <summary>
        /// Let the time pass until then, once the response is out. Nobody brings this station back
        /// into the present: from now on its own clock is its only time source.
        /// </summary>
        /// <returns>Whether it does.</returns>
        private Boolean TravelTo(Object Request, DateTimeOffset Timestamp)
        {

            if (!MayTravelInTime || Clock is not SynchronizedClock clock)
                return false;

            AfterTheResponse(
                Request,
                () => {
                    Time?.Keeper.Sources = [ TimeKeeper.RealTimeClock ];
                    clock.Travel(Timestamp - Now);
                    return Task.CompletedTask;
                }
            );

            return true;

        }

        /// <summary>
        /// Let the time pass faster, or slower, once the response is out.
        /// </summary>
        /// <returns>Whether it does.</returns>
        private Boolean RunAt(Object Request, Double Scale)
        {

            if (!MayTravelInTime || Clock is not SynchronizedClock clock || !Double.IsFinite(Scale) || Scale <= 0)
                return false;

            AfterTheResponse(
                Request,
                () => {
                    Time?.Keeper.Sources = [ TimeKeeper.RealTimeClock ];
                    clock.RunAt(Scale);
                    return Task.CompletedTask;
                }
            );

            return true;

        }

        #endregion

    }

}
