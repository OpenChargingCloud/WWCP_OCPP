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

using cloud.charging.open.protocols.WWCP.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPP.NetworkingNode
{

    /// <summary>
    /// An OCPP node that keeps a queue for each back end it tells things to:
    /// the one of its CSMS, and one of its own for every other - a successor,
    /// an observer (Node-Connections-Concept.md, section 3.6.4).
    /// </summary>
    public interface IPeerQueuesNode
    {

        /// <summary>
        /// Asked before a message is queued for a destination other than the
        /// CSMS, with that destination, what the message is sent as and what it
        /// says: a sentence, why that back end may not have it, keeps it out of
        /// its queue; null lets it in.
        /// </summary>
        Func<NetworkingNode_Id, String, JObject, String?>? QueueGate { get; set; }

        /// <summary>
        /// Take out of the queues of the back ends but the CSMS what the given
        /// test says may go no longer, answering what was taken out of which
        /// queue.
        /// </summary>
        /// <param name="Which">Whether the given message, queued for the given destination, goes.</param>
        IReadOnlyList<(NetworkingNode_Id Destination, QueuedMessage Message)> DropQueued(Func<NetworkingNode_Id, QueuedMessage, Boolean> Which);

    }

}
