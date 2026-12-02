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

using cloud.charging.open.protocols.OCPPv1_6.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6
{

    /// <summary>
    /// A node of OCPP 1.6 that answers TestConnection, GetConnections and
    /// CloseConnection of the white paper "CSMS Migration", section 5, with
    /// whoever keeps its connections.
    /// </summary>
    /// <remarks>
    /// The node itself does not know the peers it is configured with: they
    /// are the WWCP node's it runs in, which WWCP_OCPP does not know. So it
    /// leaves the answer to the processors it is given - see DeviceModelBridge
    /// in WWCP_OCPP_Node - and, without them, says that it has nothing that
    /// could be tested, listed or closed.
    ///
    /// A TestConnection processor answers at once, Accepted or Rejected, and
    /// sends the outcome in a NotifyConnectionTestResult request once the
    /// test is over.
    ///
    /// Processors and not more handlers of OnTestConnection, OnGetConnections
    /// and OnCloseConnection: the adapter asks the first handler of an event
    /// and no other, and the node's own comes first.
    /// </remarks>
    public interface IConnectionsOnDemandNode
    {

        /// <summary>
        /// What answers a TestConnection request; null where nothing does.
        /// </summary>
        OnTestConnectionDelegate?   TestConnectionProcessor     { get; set; }

        /// <summary>
        /// What answers a GetConnections request; null where nothing does.
        /// </summary>
        OnGetConnectionsDelegate?   GetConnectionsProcessor     { get; set; }

        /// <summary>
        /// What answers a CloseConnection request; null where nothing does.
        /// </summary>
        OnCloseConnectionDelegate?  CloseConnectionProcessor    { get; set; }

    }

}
