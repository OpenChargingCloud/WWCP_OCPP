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

using cloud.charging.open.protocols.OCPPv1_6.CP;
using cloud.charging.open.protocols.OCPPv1_6.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6
{

    /// <summary>
    /// TestConnection, GetConnections and CloseConnection of the white paper
    /// "CSMS Migration", section 5, answered by the processors this charge
    /// point is given - see <see cref="IConnectionsOnDemandNode"/>.
    /// </summary>
    public partial class TestChargePointNode : IConnectionsOnDemandNode
    {

        #region Properties

        /// <summary>
        /// What answers a TestConnection request: the peers of whatever this
        /// charge point runs in. Without one, a TestConnection is answered
        /// Rejected with "UnknownPeer", since nothing here could be tested.
        /// </summary>
        public OnTestConnectionDelegate?   TestConnectionProcessor     { get; set; }

        /// <summary>
        /// What answers a GetConnections request. Without one, a GetConnections
        /// is answered with no connections.
        /// </summary>
        public OnGetConnectionsDelegate?   GetConnectionsProcessor     { get; set; }

        /// <summary>
        /// What answers a CloseConnection request. Without one, a
        /// CloseConnection is answered Rejected with "UnknownConnection".
        /// </summary>
        public OnCloseConnectionDelegate?  CloseConnectionProcessor    { get; set; }

        #endregion


        #region (private) WireConnectionsOnDemand()

        /// <summary>
        /// Answer TestConnection, GetConnections and CloseConnection with the
        /// processors, once there are any, and with the reason there is nothing
        /// to test, list or close before.
        /// </summary>
        private void WireConnectionsOnDemand()
        {

            #region OnTestConnection

            OCPP.IN.OnTestConnection += async (timestamp,
                                               sender,
                                               connection,
                                               request,
                                               ct) => {

                DebugX.Log($"Charge point '{Id}': Incoming TestConnection!");

                if (TestConnectionProcessor is OnTestConnectionDelegate processor)
                    return await processor(timestamp, sender, connection, request, ct);

                return TestConnectionResponse.Rejected(
                           request,
                           "UnknownPeer",
                           "This charge point has no peers that could be tested."
                       );

            };

            #endregion

            #region OnGetConnections

            OCPP.IN.OnGetConnections += async (timestamp,
                                               sender,
                                               connection,
                                               request,
                                               ct) => {

                DebugX.Log($"Charge point '{Id}': Incoming GetConnections!");

                if (GetConnectionsProcessor is OnGetConnectionsDelegate processor)
                    return await processor(timestamp, sender, connection, request, ct);

                return GetConnectionsResponse.From(
                           request,
                           []
                       );

            };

            #endregion

            #region OnCloseConnection

            OCPP.IN.OnCloseConnection += async (timestamp,
                                                sender,
                                                connection,
                                                request,
                                                ct) => {

                DebugX.Log($"Charge point '{Id}': Incoming CloseConnection!");

                if (CloseConnectionProcessor is OnCloseConnectionDelegate processor)
                    return await processor(timestamp, sender, connection, request, ct);

                return CloseConnectionResponse.Rejected(
                           request,
                           "UnknownConnection",
                           "This charge point has no connections that could be closed."
                       );

            };

            #endregion

        }

        #endregion

    }

}
