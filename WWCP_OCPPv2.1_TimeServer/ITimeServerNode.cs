/*
 * Copyright (c) 2014-2025 GraphDefined GmbH <achim.friedland@graphdefined.com>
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

using org.GraphDefined.Vanaheimr.Norn.NTS;

using cloud.charging.open.protocols.OCPPv2_1.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.TimeServer
{

    /// <summary>
    /// The common interface of all time server nodes.
    /// </summary>
    public interface ITimeServerNode : INetworkingNode
    {

        String   VendorName         { get; }
        String   Model              { get; }
        String?  SoftwareVersion    { get; }
        String?  SerialNumber       { get; }

        /// <summary>
        /// Tells everybody the time who has the keys for it.
        /// </summary>
        NTSServer  NTSServer        { get; }

    }

}
