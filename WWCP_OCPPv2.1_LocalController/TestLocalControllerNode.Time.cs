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

using cloud.charging.open.protocols.OCPP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.LocalController
{

    /// <summary>
    /// The time of this local controller, and of the charging stations behind it.
    /// </summary>
    public partial class TestLocalControllerNode
    {

        #region Properties

        /// <summary>
        /// Keeps the clock of this node right, or null when nobody does.
        /// </summary>
        public TimeKeeping?  Time                          { get; private set; }

        /// <summary>
        /// Whether the keys for its time server are also handed out over connections without TLS, as
        /// something else protects them.
        /// </summary>
        public Boolean       HandsOutTimeKeysWithoutTLS    { get; set; }

        #endregion


        #region KeepsItsTime(params Groups)

        /// <summary>
        /// This local controller keeps its clock right from now on: by its time servers, and as long as
        /// they have not answered by what the CSMS says. To be called before it boots, and with a
        /// <see cref="SynchronizedClock"/> as its clock.
        /// </summary>
        /// <remarks>
        /// When it has a time server itself, this one passes the time on to the charging stations. It
        /// says that it has none, until the time servers of this controller have answered.
        /// </remarks>
        /// <param name="Groups">Its time servers, or nothing for the time of the CSMS only.</param>
        public TimeKeeper KeepsItsTime(params IEnumerable<TimeServerGroup> Groups)
        {

            if (Time is not null)
                throw new InvalidOperationException("This local controller keeps its time already!");

            Time = new TimeKeeping(
                       this,
                       Groups,
                       ComesFromItsCSMS,
                       (type, techInfo) => QueueSecurityEventAsync(type, techInfo)
                   );

            AddComponent(new ClockController(Time.Source));

            foreach (var component in Time.Source.Components())
                AddComponent(component);

            // For the controller itself; what is for a station is forwarded.
            OCPP.IN.OnSyncNetworkTime += (timestamp, sender, connection, request, ct) => Time.SyncNetworkTime(request);
            OCPP.IN.OnTestTimeServer  += (timestamp, sender, connection, request, ct) => Time.TestTimeServer (request);

            if (NTSServer is not null)
                Time.Keeper.Serves(NTSServer);

            Time.Keeper.Start();

            return Time.Keeper;

        }

        #endregion

        #region (private) WireTimeKeys()

        /// <summary>
        /// Hand out keys for the time server of this local controller.
        /// </summary>
        private void WireTimeKeys()

            => OCPP.IN.OnNTSKE += (timestamp, sender, connection, request, ct) =>
                   Task.FromResult(
                       TimeKeysOverOCPP.HandOut(
                           NTSServer,
                           request,
                           connection,
                           Id,
                           HandsOutTimeKeysWithoutTLS
                       )
                   );

        #endregion

    }

}
