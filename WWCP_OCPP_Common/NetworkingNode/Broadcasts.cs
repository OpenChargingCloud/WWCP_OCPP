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

using System.Collections.Concurrent;

using org.GraphDefined.Vanaheimr.Hermod.Messaging;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPP.NetworkingNode
{

    /// <summary>
    /// Broadcasts in the overlay network: every node that gets one takes it, and a node that
    /// forwards passes it on to each of its neighbours - once, and not to those it has already been at.
    /// </summary>
    /// <remarks>
    /// Two nodes may be connected in more than one way, and a network of them may be a ring.
    /// The network path alone does not stop a broadcast there: it names the nodes one copy
    /// went through, not those another copy has reached. So a node remembers what it has seen.
    /// </remarks>
    /// <param name="NetworkingNode">The networking node that sends, takes and forwards the broadcasts.</param>
    public class Broadcasts(WWCP.NetworkingNode.INetworkingNode NetworkingNode)
    {

        #region Data

        /// <summary>
        /// How long a broadcast is remembered: longer than one can be on its way.
        /// </summary>
        public  static readonly TimeSpan  RememberedFor   = TimeSpan.FromMinutes(5);

        /// <summary>
        /// How many broadcasts are remembered at most.
        /// </summary>
        public  const           UInt32    MaxRemembered   = 10000;

        private readonly ConcurrentDictionary<(NetworkingNode_Id Source, Request_Id MessageId), DateTimeOffset>  seen  = [];

        private readonly Lock  forgetting  = new();

        #endregion


        #region IsNew(NetworkPath, MessageId)

        /// <summary>
        /// Whether the given broadcast is here for the first time. It is remembered from now on.
        /// One that this node sent itself is never new.
        /// </summary>
        /// <param name="NetworkPath">The network path the broadcast came along.</param>
        /// <param name="MessageId">The identification its sender gave it.</param>
        public Boolean IsNew(NetworkPath  NetworkPath,
                             Request_Id   MessageId)
        {

            if (NetworkPath.Contains(NetworkingNode.Id))
                return false;

            // By a clock that nobody sets.
            var now = NetworkingNode.Clock.SteadyNow();

            if (seen.Count >= MaxRemembered)
                Forget(now);

            return seen.TryAdd((NetworkPath.Source, MessageId), now);

        }

        #endregion

        #region (private) Forget(Now)

        private void Forget(DateTimeOffset Now)
        {
            lock (forgetting)
            {

                if (seen.Count < MaxRemembered)
                    return;

                foreach (var old in seen.Where(broadcast => broadcast.Value + RememberedFor < Now))
                    seen.TryRemove(old);

                // Somebody sends very many of them: the older half goes, whatever its age.
                if (seen.Count >= MaxRemembered)
                    foreach (var old in seen.ToArray().OrderBy(broadcast => broadcast.Value).Take((Int32) (MaxRemembered / 2)))
                        seen.TryRemove(old);

            }
        }

        #endregion

        #region Neighbours(NetworkPath)

        /// <summary>
        /// The nodes a broadcast is sent to: one for every connection of this node within the
        /// overlay network, but for those the broadcast came along.
        /// </summary>
        /// <remarks>
        /// Not over a connection in standard mode: its frames have no place for a destination,
        /// and the node at its end would take the message as one for itself alone.
        /// </remarks>
        /// <param name="NetworkPath">The network path of the broadcast so far.</param>
        public IEnumerable<(NetworkingNode_Id Id, IOCPPMessageTransport Transport)> Neighbours(NetworkPath NetworkPath)
        {

            var neighbours   = new List<(NetworkingNode_Id, IOCPPMessageTransport)>();
            var connections  = new HashSet<Object>(ReferenceEqualityComparer.Instance);

            // A node may be known by more than one name: what counts is its connection.
            foreach (var networkingNodeId in NetworkPath)
                if (ConnectionTo(networkingNodeId) is var (_, itsConnection))
                    connections.Add(itsConnection);

            foreach (var networkingNodeId in NetworkingNode.Routing.GetNetworkRoutingInformation().
                                                 Select(route => route.DestinationId).
                                                 Distinct().
                                                 ToArray())
            {
                if (ConnectionTo(networkingNodeId) is var (transport, connection) &&
                    connections.Add(connection))
                {
                    neighbours.Add((networkingNodeId, transport));
                }
            }

            return neighbours;

        }

        #endregion

        #region (private) ConnectionTo(NetworkingNodeId)

        /// <summary>
        /// The connection to the given node within the overlay network, or null.
        /// </summary>
        private (IOCPPMessageTransport Transport, IMessageConnection Connection)? ConnectionTo(NetworkingNode_Id NetworkingNodeId)

            => NetworkingNode.Routing.LookupNetworkingNode(NetworkingNodeId, out var reachability) &&
               reachability.Transport is IOCPPMessageTransport transport                           &&
               transport.ConnectionTo(NetworkingNodeId) is (IMessageConnection connection, NetworkingMode.OverlayNetwork)

                   ? (transport, connection)
                   : null;

        #endregion

    }

}
