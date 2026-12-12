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
    /// A node of OCPP 1.6 that answers GetDNSSubscriptions and TestDNSPush with the
    /// DNS Push client it runs in - the white paper "DNS Push in Operation", chapter 5.
    /// </summary>
    /// <remarks>
    /// As for QueryDNS: the subscriptions are those of the WWCP node this node runs
    /// in, which WWCP_OCPP does not know. So it leaves the answers to the processors
    /// it is given - see DeviceModelBridge in WWCP_OCPP_Node - and, without them,
    /// says that it has no DNS Push client.
    /// </remarks>
    public interface IDNSPushTestNode
    {

        /// <summary>
        /// What answers a GetDNSSubscriptions request; null where nothing does.
        /// </summary>
        OnGetDNSSubscriptionsDelegate?  GetDNSSubscriptionsProcessor    { get; set; }

        /// <summary>
        /// What answers a TestDNSPush request, and runs the test; null where nothing does.
        /// </summary>
        OnTestDNSPushDelegate?          TestDNSPushProcessor            { get; set; }

    }

}
