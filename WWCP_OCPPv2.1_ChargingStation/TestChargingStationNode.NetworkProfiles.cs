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

using cloud.charging.open.protocols.OCPPv2_1.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// SetNetworkProfile answered by the processor this station is given -
    /// see <see cref="INetworkProfilesNode"/>.
    /// </summary>
    public partial class TestChargingStationNode : INetworkProfilesNode
    {

        #region Properties

        /// <summary>
        /// What answers a SetNetworkProfile request: the peers of whatever this
        /// station runs in. Without one the station keeps its network connection
        /// profiles itself - see <see cref="NetworkConfigurations"/>.
        /// </summary>
        public OnSetNetworkProfileDelegate?  SetNetworkProfileProcessor
        {

            get => setNetworkProfileProcessor;

            set
            {

                setNetworkProfileProcessor = value;

                if (value is null)
                    NetworkConfigurations.KeepHere();
                else
                    NetworkConfigurations.GiveWay();

            }

        }

        private OnSetNetworkProfileDelegate? setNetworkProfileProcessor;

        /// <summary>
        /// The network connection profiles of this station, as long as nobody else keeps them.
        /// </summary>
        public NetworkConfigurations         NetworkConfigurations         { get; }

        #endregion

        #region (protected override) WillConnectToItsCSMS(Client) / ConnectsToItsCSMS(Client, IsConnected) / WasConnectedToItsCSMS(Connection)

        /// <inheritdoc/>
        protected override void WillConnectToItsCSMS(WWCP.WebSockets.IWWCPWebSocketClient Client)
            => Connectivity.Expect(Client);

        /// <inheritdoc/>
        protected override void ConnectsToItsCSMS(WWCP.WebSockets.IWWCPWebSocketClient  Client,
                                                  Boolean                               IsConnected)
            => Connectivity.Watch(Client, IsConnected);

        /// <inheritdoc/>
        protected override void WasConnectedToItsCSMS(ConnectionToACSMS Connection)
            => NetworkConfigurations.WasConnected(Connection);

        #endregion

    }

}
