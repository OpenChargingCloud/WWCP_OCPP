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

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPP.NetworkingNode
{

    /// <summary>
    /// Routes that nobody has to configure: a node tells the overlay network which nodes are
    /// connected with it (NotifyNetworkTopology), and the others reach those through it.
    /// </summary>
    /// <remarks>
    /// A node announces its own connections only, never what it has learnt, as a broadcast that
    /// reaches every node. Each puts the ways together from the links of all the others, so
    /// what is no longer true does not go round from one node to the next.
    ///
    /// Both halves are switched off until the owner of a node wants them: whoever is believed
    /// decides where the messages for others go.
    /// </remarks>
    /// <param name="NetworkingNode">The networking node.</param>
    /// <param name="IsAnsweredHere">Whether this node itself answers to an identification.</param>
    /// <param name="Announce">Sends network topology information to all nodes.</param>
    public class DynamicRouting(WWCP.NetworkingNode.INetworkingNode                 NetworkingNode,
                                Func<NetworkingNode_Id, Boolean>                    IsAnsweredHere,
                                Func<NetworkTopologyInformation, Task>              Announce)
    {

        #region (class) Learnt

        private sealed class Learnt
        {

            /// <summary>
            /// When the node said so, by its own clock.
            /// </summary>
            public DateTimeOffset                                                        SaidAt     { get; init; }

            /// <summary>
            /// Its routes, and until when each is good, by a clock that nobody sets.
            /// </summary>
            public Dictionary<NetworkingNode_Id, (Byte Priority, DateTimeOffset Until)>  Routes     { get; } = [];

        }

        #endregion

        #region Data

        /// <summary>
        /// How far the clock of another node may be ahead of the clock of this one.
        /// </summary>
        public  static readonly TimeSpan  ClockTolerance  = TimeSpan.FromMinutes(1);

        private readonly Dictionary<NetworkingNode_Id, Learnt>  learnt             = [];
        private readonly Lock                                   learning           = new();

        private          HashSet<NetworkingNode_Id>             announced          = [];
        private          DateTimeOffset                         announceNext       = DateTimeOffset.MinValue;

        #endregion

        #region Properties

        /// <summary>
        /// Whether this node uses the routes other nodes announce.
        /// </summary>
        public Boolean                                                LearnsRoutes      { get; set; }

        /// <summary>
        /// Whether this node announces who is connected with it: at once when that changes, and
        /// every AnnounceEvery.
        /// </summary>
        public Boolean                                                AnnouncesRoutes   { get; set; }

        /// <summary>
        /// How often this node repeats what it has announced. A route is good for three times as long.
        /// </summary>
        public TimeSpan                                               AnnounceEvery     { get; set; } = TimeSpan.FromMinutes(1);

        /// <summary>
        /// Asked for every route another node announces: may the first node be the way to the
        /// second one? Null for every node that announces something, but never for the CSMS.
        /// </summary>
        public Func<NetworkingNode_Id, NetworkingNode_Id, Boolean>?   MayRoute          { get; set; }

        /// <summary>
        /// Asked for every node connected with this one: is it announced? Null for all of them.
        /// </summary>
        public Func<NetworkingNode_Id, Boolean>?                      IsAnnounced       { get; set; }

        /// <summary>
        /// The routes that were learnt: from the first node, to the second one.
        /// </summary>
        public IEnumerable<(NetworkingNode_Id Through, NetworkingNode_Id Destination)> LearntRoutes
        {
            get
            {
                lock (learning)
                {
                    return [.. learnt.SelectMany(node => node.Value.Routes.Keys.Select(destination => (node.Key, destination)))];
                }
            }
        }

        #endregion


        #region Learn(NetworkTopologyInformation, NetworkPath)

        /// <summary>
        /// Use what another node says about its connections, in place of what it said before.
        /// </summary>
        /// <param name="NetworkTopologyInformation">What it says.</param>
        /// <param name="NetworkPath">The network path the message came along.</param>
        /// <returns>Whether it is used.</returns>
        public Boolean Learn(NetworkTopologyInformation  NetworkTopologyInformation,
                             NetworkPath                 NetworkPath)
        {

            if (!LearnsRoutes)
                return false;

            var hub  = NetworkTopologyInformation.RoutingNode;

            // Nobody speaks for another node.
            if (hub != NetworkPath.Source || IsAnsweredHere(hub) || IsNoNode(hub))
            {
                DebugX.Log($"'{NetworkingNode.Id}': the network topology information of '{hub}' from '{NetworkPath.Source}' is ignored!");
                return false;
            }

            var now  = NetworkingNode.Now;

            if (NetworkTopologyInformation.NotBefore > now + ClockTolerance ||
                NetworkTopologyInformation.NotAfter  < now)
                return false;

            lock (learning)
            {

                learnt.TryGetValue(hub, out var before);

                // Overtaken by a newer one, or sent again by somebody else.
                if (before is not null && NetworkTopologyInformation.NotBefore < before.SaidAt)
                    return false;

                var steadyNow  = NetworkingNode.Clock.SteadyNow();
                var said       = new Learnt { SaidAt = NetworkTopologyInformation.NotBefore };

                foreach (var route in NetworkTopologyInformation.Routes.Values)
                {

                    var destination = route.DestinationId;

                    if (destination == hub || IsNoNode(destination) || IsAnsweredHere(destination))
                        continue;

                    if (!(MayRoute?.Invoke(hub, destination) ?? !IsTheCSMS(destination)))
                        continue;

                    // What was configured, or is connected with this node, is better known here.
                    if (!IsLearnt(destination) && NetworkingNode.Routing.LookupNetworkingNode(destination, out _))
                        continue;

                    var goodFor    = route.Timeout ?? AnnounceEvery * 3;

                    if (NetworkTopologyInformation.NotAfter - now < goodFor)
                        goodFor    = NetworkTopologyInformation.NotAfter!.Value - now;

                    if (goodFor <= TimeSpan.Zero)
                        continue;

                    // Priority 0 is that of a connection of this node: when there is one again, it wins.
                    var priority   = Math.Max((Byte) 1, NetworkTopologyInformation.Priority ?? route.Priority);

                    // There all the time: a message that is sent just now finds its way.
                    NetworkingNode.Routing.AddOrUpdateStaticRouting(destination, hub, priority, route.Weight);

                    if (before?.Routes.Remove(destination, out var old) == true && old.Priority != priority)
                        NetworkingNode.Routing.RemoveStaticRouting(destination, hub, old.Priority);

                    said.Routes[destination] = (priority, steadyNow + goodFor);

                }

                // Who is no longer mentioned is no longer there.
                if (before is not null)
                    Forget(hub, before.Routes);

                if (said.Routes.Count > 0)
                    learnt[hub] = said;
                else
                    learnt.Remove(hub);

                return true;

            }

        }

        #endregion

        #region (private) IsNoNode(Id) / IsTheCSMS(Id) / IsLearnt(Destination) / Forget(Hub, Routes)

        private static Boolean IsNoNode(NetworkingNode_Id Id)
            => Id == NetworkingNode_Id.Zero || Id == NetworkingNode_Id.Broadcast;

        private static Boolean IsTheCSMS(NetworkingNode_Id Id)
            => Id == NetworkingNode_Id.CSMS || Id == NetworkingNode_Id.CentralSystem;

        private Boolean IsLearnt(NetworkingNode_Id Destination)
            => learnt.Values.Any(node => node.Routes.ContainsKey(Destination));

        private void Forget(NetworkingNode_Id                                                                Hub,
                            IEnumerable<KeyValuePair<NetworkingNode_Id, (Byte Priority, DateTimeOffset)>>    Routes)
        {
            foreach (var route in Routes)
                NetworkingNode.Routing.RemoveStaticRouting(route.Key, Hub, route.Value.Priority);
        }

        #endregion

        #region ForgetWhatIsOver()

        /// <summary>
        /// Take away the routes nobody has confirmed in time, and those through a node that
        /// cannot be reached itself: another way, where there is one, is taken at once.
        /// </summary>
        public void ForgetWhatIsOver()
        {
            lock (learning)
            {

                if (learnt.Count == 0)
                    return;

                var steadyNow = NetworkingNode.Clock.SteadyNow();

                foreach (var (hub, node) in learnt.ToArray())
                {

                    var isReachable  = IsReachable(hub);
                    var over         = node.Routes.Where(route => !isReachable || route.Value.Until <= steadyNow).ToArray();

                    Forget(hub, over);

                    foreach (var route in over)
                        node.Routes.Remove(route.Key);

                    if (node.Routes.Count == 0)
                        learnt.Remove(hub);

                }

            }
        }

        #endregion

        #region (private) IsReachable(Id) / IsConnected(Id)

        private Boolean IsReachable(NetworkingNode_Id Id)

            => NetworkingNode.Routing.LookupNetworkingNode(Id, out var reachability) &&
               reachability.Transport is IOCPPMessageTransport transport             &&
               transport.ConnectionTo(reachability.DestinationId).Connection is not null;

        /// <summary>
        /// Whether the given node is at the other end of a connection of this one.
        /// </summary>
        private Boolean IsConnected(NetworkingNode_Id Id)

            => NetworkingNode.Routing.LookupNetworkingNode(Id, out var reachability) &&
               reachability.DestinationId == Id                                      &&
               reachability.Transport is IOCPPMessageTransport transport             &&
               transport.ConnectionTo(Id).Connection is not null;

        #endregion

        #region Maintain()

        /// <summary>
        /// Forget what is over, and announce what is new. Called about once a second.
        /// </summary>
        public async Task Maintain()
        {

            ForgetWhatIsOver();

            if (!AnnouncesRoutes)
                return;

            var steadyNow  = NetworkingNode.Clock.SteadyNow();
            var connected  = NetworkingNode.Routing.GetNetworkRoutingInformation().
                                 Select(route => route.DestinationId).
                                 Where (IsConnected).
                                 ToHashSet();

            // The CSMS is none of those that are announced, but it wants to know when it comes back.
            if (steadyNow < announceNext && connected.SetEquals(announced))
                return;

            announced     = connected;
            announceNext  = steadyNow + AnnounceEvery;

            await Announce(
                      new NetworkTopologyInformation(
                          NetworkingNode.Id,
                          connected.Where (id => !IsTheCSMS(id) && !IsNoNode(id) && IsAnnounced?.Invoke(id) != false).
                                    Select(id => new NetworkRoutingInformation(
                                                     id,
                                                     Timeout: AnnounceEvery * 3
                                                 )),
                          NotBefore: NetworkingNode.Now
                      )
                  );

        }

        #endregion

    }

}
