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

using Newtonsoft.Json.Linq;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.Node.Logins;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// What OCPP says of the rights of the peers of a node
    /// (Node-Connections-Concept.md, section 3.6): the catalogue they are read
    /// with, the presets of their roles, and what only the primary asks.
    /// </summary>
    public partial class OCPPConnecting
    {

        #region Actions / PeerPresets / PrimaryOnlyActions / WhyPrimaryOnly(Action, Payload)

        /// <summary>
        /// Every action of OCPP 2.1 and OCPP 1.6 and what it needs - the
        /// catalogue the logins of the station port are read with, and so the
        /// rights of the peers too.
        /// </summary>
        public override IReadOnlyList<ActionPermission>? Actions
            => OCPPActionPermissions.All;

        /// <summary>
        /// The presets of the roles of a peer ("peer.primary" ... "peer.service"),
        /// and "readOnly" and "support", as the station port has them.
        /// </summary>
        public override IReadOnlyList<RightsProfile> PeerPresets
            => OCPPActionPermissions.ForPeers;

        /// <summary>
        /// What only the primary asks of a station, whatever it carries.
        /// </summary>
        public override IReadOnlyCollection<String> PrimaryOnlyActions
            => OCPPActionPermissions.PrimaryOnlyActions;

        /// <summary>
        /// Why the given request is the primary's alone, or null - see
        /// <see cref="OCPPActionPermissions.WhyPrimaryOnly"/>.
        /// </summary>
        public override String? WhyPrimaryOnly(String    Action,
                                               JObject?  Payload)

            => OCPPActionPermissions.WhyPrimaryOnly(Action, Payload);

        #endregion

    }

}
