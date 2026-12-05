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

using cloud.charging.open.protocols.OCPPv2_1.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// A node that has SetNetworkProfile answered by whatever it runs in:
    /// there a network profile of a configuration slot becomes a peer ("CSMS
    /// Migration with EVQI Transport Extensions", section 11, decided
    /// 2026-12-05).
    /// </summary>
    public interface INetworkProfilesNode
    {

        /// <summary>
        /// What answers a SetNetworkProfile request; without one, the node
        /// answers it as it did before.
        /// </summary>
        OnSetNetworkProfileDelegate?  SetNetworkProfileProcessor    { get; set; }

    }

}
