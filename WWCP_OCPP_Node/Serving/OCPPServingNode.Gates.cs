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

using System.Collections.Frozen;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod.Messaging;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPP.NetworkingNode;
using cloud.charging.open.protocols.OCPP.WebSockets;
using cloud.charging.open.protocols.OCPP.SSH;
using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.KeyPins;
using cloud.charging.open.protocols.WWCP.Node.Serving;
using cloud.charging.open.protocols.WWCP.Node.Connections;

using OCPPv1_6                    = cloud.charging.open.protocols.OCPPv1_6;
using OCPPv2_1                    = cloud.charging.open.protocols.OCPPv2_1;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// The gates of a node the charging stations connect to: what only the CSMS asks of the node, it
    /// asks over the node's own line up to it - and what a charging station sends on goes up to the
    /// CSMS, under the station's own name, and to no other station.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A request in the frame of the overlay network names its destination and where it comes from as
    /// its sender wrote them: a station on the station port can address this node and call itself the
    /// CSMS. Without the first gate it could install an SSH key for another station's identity and sign
    /// in as that station next (InstallSSHKey), lock another station out (DeleteSSHKey), switch the key
    /// every station of the site pins (SetVariables of EVQICtrlr[TLSServer].ActiveKeyPin), change the
    /// port every station connects to (SetVariables of OCPPServerController), reset the node, or read
    /// its Device Model and its stations' keys. Without the second it could send another station a
    /// Reset, a SetVariables or a RequestStartTransaction as the CSMS, or the CSMS a TransactionEvent in
    /// another station's name.
    /// </para>
    /// <para>
    /// Decided by the connection, which the request does not carry: so at the door, and not in each of
    /// the handlers. Not by the signer's rights either, which signed requests to the node are held to:
    /// this says only that a station is not the CSMS. What a station sends on to the CSMS, and what a
    /// station may ask of the node - a DataTransfer, say - passes as before.
    /// </para>
    /// <para>
    /// A kind of node gives its OCPP 2.1 node both gates with <see cref="AttachRequestGate(OCPPv2_1.NetworkingNode.AOCPPNetworkingNode)"/>
    /// and <see cref="AttachForwardingGate(OCPPv2_1.NetworkingNode.AOCPPNetworkingNode)"/>, once, after it built it - and
    /// its OCPP 1.6 node, where it has one, the same, which holds back what only a central system of
    /// OCPP 1.6 asks (<see cref="CentralSystemOnlyActions"/>).
    /// </para>
    /// </remarks>
    public abstract partial class OCPPServingNode
    {

        #region (static) CSMSOnlyActions

        /// <summary>
        /// The actions only a CSMS asks of a node it manages: every request of OCPP 2.1 that a CSMS sends -
        /// the requests of the namespace OCPPv2_1.CSMS, Reset, SetVariables, InstallSSHKey and all the
        /// others, also those added later - and the networking-node requests that manage a node: its
        /// signature policies, its user roles and its files.
        /// </summary>
        /// <remarks>
        /// Found by the request types rather than listed, so that a request the library adds for the CSMS
        /// is held back here without anyone having to remember it. The few requests of that namespace a
        /// station sends - NotifyDERAlarm, say - are no loss: a station sends them to the CSMS, not to this
        /// node.
        /// </remarks>
        public static IReadOnlySet<String> CSMSOnlyActions { get; }

            = CSMSRequestTypes().
                  Concat([
                      typeof(OCPPv2_1.NetworkingNode.SetSignaturePolicyRequest),
                      typeof(OCPPv2_1.NetworkingNode.GetSignaturePolicyRequest),
                      typeof(OCPPv2_1.NetworkingNode.AddSignerRoleRequest),
                      typeof(OCPPv2_1.NetworkingNode.UpdateSignerRoleRequest),
                      typeof(OCPPv2_1.NetworkingNode.DeleteSignerRoleRequest),
                      typeof(OCPPv2_1.NetworkingNode.GetSignerRolesRequest),
                      typeof(OCPPv2_1.NetworkingNode.GetFileRequest),
                      typeof(OCPPv2_1.NetworkingNode.SendFileRequest),
                      typeof(OCPPv2_1.NetworkingNode.DeleteFileRequest),
                      typeof(OCPPv2_1.NetworkingNode.ListDirectoryRequest)
                  ]).
                  Select(type => type.Name[..^"Request".Length]).
                  ToFrozenSet(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// The request types of OCPP 2.1 a CSMS sends.
        /// </summary>
        private static IEnumerable<Type> CSMSRequestTypes()

            => RequestTypesBeside(typeof(OCPPv2_1.CSMS.ResetRequest), typeof(OCPPv2_1.ARequest<>));

        /// <summary>
        /// The request classes of the namespace of the given one, the given request base class
        /// theirs.
        /// </summary>
        private static IEnumerable<Type> RequestTypesBeside(Type  OneOfThem,
                                                            Type  ARequest)

            => OneOfThem.Assembly.GetTypes().
                   Where(type => type.Namespace == OneOfThem.Namespace  &&
                                 type.IsClass && !type.IsAbstract       &&
                                 type.Name.EndsWith("Request", StringComparison.Ordinal) &&
                                 IsARequest(type, ARequest));

        private static Boolean IsARequest(Type  Type,
                                          Type  ARequest)
        {

            for (var baseType = Type.BaseType; baseType is not null; baseType = baseType.BaseType)
                if (baseType.IsGenericType && baseType.GetGenericTypeDefinition() == ARequest)
                    return true;

            return false;

        }

        #endregion

        #region (static) CentralSystemOnlyActions

        /// <summary>
        /// The actions only a central system of OCPP 1.6 asks of a node it manages: every request of
        /// OCPP 1.6 that a central system sends - the requests of the namespace OCPPv1_6.CS, Reset,
        /// ChangeConfiguration, RemoteStartTransaction and all the others, also those added later.
        /// </summary>
        /// <remarks>
        /// Found by the request types, as <see cref="CSMSOnlyActions"/> are. Their own set: OCPP 1.6
        /// names some of them as OCPP 2.1 does, others not at all.
        /// </remarks>
        public static IReadOnlySet<String> CentralSystemOnlyActions { get; }

            = RequestTypesBeside(typeof(OCPPv1_6.CS.ResetRequest), typeof(OCPPv1_6.ARequest<>)).
                  Select(type => type.Name[..^"Request".Length]).
                  ToFrozenSet(StringComparer.OrdinalIgnoreCase);

        #endregion


        #region (protected) AttachRequestGate(Node)

        /// <summary>
        /// Give the given OCPP 2.1 node its gate: what only the CSMS asks comes over the node's line up to
        /// it - and over a line up on probation, nothing but what may come over it.
        /// </summary>
        /// <remarks>
        /// The node's only gate: nothing else sets one.
        /// </remarks>
        /// <param name="Node">The OCPP 2.1 node of this node.</param>
        protected void AttachRequestGate(OCPPv2_1.NetworkingNode.AOCPPNetworkingNode Node)
        {

            Node.OCPP.IN.RequestGate = (connection, action, payload) => OnlyTheCSMS(connection, action, payload) ??
                                                                        GateOnProbation(connection, action, payload);

            AttachRightsGates(Node);

        }

        /// <summary>
        /// Give the given OCPP 1.6 node its gate: what only a central system asks comes over the node's
        /// line up to it - and over a line up on probation, nothing but what may come over it.
        /// </summary>
        /// <param name="Node">The OCPP 1.6 node of this node.</param>
        protected void AttachRequestGate(OCPPv1_6.NetworkingNode.AOCPPNetworkingNode Node)
        {

            Node.OCPP.IN.RequestGate = (connection, action, payload) => OnlyTheCSMS(connection, action, payload, CentralSystemOnlyActions) ??
                                                                        GateOnProbation(connection, action, payload);

            AttachRightsGates(Node);

        }

        #endregion

        #region (protected) AttachForwardingGate(Node)

        /// <summary>
        /// Give the given OCPP 2.1 node's forwarding its gate: what a charging station sends on goes up to
        /// the CSMS, under the station's own name, and to no other station.
        /// </summary>
        /// <remarks>
        /// <para>
        /// A frame in the overlay network names where it goes and who sent it, as its sender wrote them.
        /// Forwarded as written, a station could send another station a Reset, a SetVariables or a
        /// RequestStartTransaction and call itself the CSMS, and the other station would take it for one of
        /// its CSMS's - or send the CSMS a TransactionEvent in another station's name.
        /// </para>
        /// <para>
        /// So, for what comes over a connection this node accepted: a request, or a message, whose sender
        /// is not the station of that connection is dropped - not refused, as a refusal would go to the
        /// sender it names, which did not send it. One whose destination is reached over this node's own
        /// servers, another station, is refused, and the station is told so. What goes up over the node's
        /// line to the CSMS, and everything that comes down it, passes as before - unless that line is on
        /// probation.
        /// </para>
        /// <para>
        /// A station is the one end of its path: a networking node behind a station, which would send on
        /// in the names of the nodes behind it, is not something a station of this node is.
        /// </para>
        /// </remarks>
        /// <param name="Node">The OCPP 2.1 node of this node.</param>
        protected void AttachForwardingGate(OCPPv2_1.NetworkingNode.AOCPPNetworkingNode Node)
        {

            StartWatchingUpstreams();

            // The gates first, and what passes them where its target says: one
            // filter, as the forwarding takes the first filter's decision.
            Node.OCPP.FORWARD.OnAnyJSONRequestFilter       += async (timestamp, sender, connection, request, cancellationToken) =>
                AsRequestDecision21(await DecidedUp(Node, OCPPVersion.OCPP2_1, connection, request));

            Node.OCPP.FORWARD.OnAnyBinaryRequestFilter     += (timestamp, sender, connection, request, cancellationToken) =>
                Task.FromResult(AsRequestDecision21(AsUp(Decided(Node, OCPPVersion.OCPP2_1, connection, request.Action, null, request.Destination, request.NetworkPath, IsAMessage: false))));

            Node.OCPP.FORWARD.OnAnyJSONSendMessageFilter   += (timestamp, sender, connection, message, cancellationToken) =>
                Task.FromResult(AsMessageDecision21(Decided(Node, OCPPVersion.OCPP2_1, connection, message.Action, message.Payload, message.Destination, message.NetworkPath, IsAMessage: true)));

            Node.OCPP.FORWARD.OnAnyBinarySendMessageFilter += (timestamp, sender, connection, message, cancellationToken) =>
                Task.FromResult(AsMessageDecision21(Decided(Node, OCPPVersion.OCPP2_1, connection, message.Action, null, message.Destination, message.NetworkPath, IsAMessage: true)));

        }

        /// <summary>
        /// Give the given OCPP 1.6 node's forwarding its gate, as the one of OCPP 2.1 has it: what a
        /// charging station of OCPP 1.6 sends on goes up to a central system of OCPP 1.6, under the
        /// station's own name, to no other station, and where its target says.
        /// </summary>
        /// <param name="Node">The OCPP 1.6 node of this node.</param>
        protected void AttachForwardingGate(OCPPv1_6.NetworkingNode.AOCPPNetworkingNode Node)
        {

            StartWatchingUpstreams();

            Node.OCPP.FORWARD.OnAnyJSONRequestFilter       += async (timestamp, sender, connection, request, cancellationToken) =>
                AsRequestDecision16(await DecidedUp(Node, OCPPVersion.OCPP1_6, connection, request));

            Node.OCPP.FORWARD.OnAnyBinaryRequestFilter     += (timestamp, sender, connection, request, cancellationToken) =>
                Task.FromResult(AsRequestDecision16(AsUp(Decided(Node, OCPPVersion.OCPP1_6, connection, request.Action, null, request.Destination, request.NetworkPath, IsAMessage: false))));

            Node.OCPP.FORWARD.OnAnyJSONSendMessageFilter   += (timestamp, sender, connection, message, cancellationToken) =>
                Task.FromResult(AsMessageDecision16(Decided(Node, OCPPVersion.OCPP1_6, connection, message.Action, message.Payload, message.Destination, message.NetworkPath, IsAMessage: true)));

            Node.OCPP.FORWARD.OnAnyBinarySendMessageFilter += (timestamp, sender, connection, message, cancellationToken) =>
                Task.FromResult(AsMessageDecision16(Decided(Node, OCPPVersion.OCPP1_6, connection, message.Action, null, message.Destination, message.NetworkPath, IsAMessage: true)));

        }

        #endregion

        #region (private) AttachLoginGates(Version)

        /// <summary>
        /// Give the node of the given version of the station port the rights of the logins
        /// (Node-Connections-Concept.md, section 3.4): what a login asks of this node is held to its
        /// rights profile over OCPP - after the node's own gate -, and so is what this node sends it.
        /// Every kind of node that has a station port, whatever gate it gives its node otherwise.
        /// </summary>
        /// <param name="Version">The version of the station port: StationPortVersion21 or StationPortVersion16.</param>
        private void AttachLoginGates(String Version)
        {

            if (Version == StationPortVersion16)
            {
                if (Node16 is { } node16)
                    AttachRightsGates(node16);
                return;
            }

            AttachRightsGates(Node21);

        }

        #endregion

        #region (protected) AttachRightsGates(Node)

        /// <summary>
        /// Give the given OCPP 2.1 node the gates of the rights of logins and of
        /// peers (Node-Connections-Concept.md, sections 3.4 and 3.6.4): what a
        /// login or a peer that is not the primary asks of this node is held to
        /// its rights profile, and so is what this node sends it. A node that
        /// only dials - a charging station - has them as one with a station
        /// port has: its back ends are peers.
        /// </summary>
        /// <param name="Node">An OCPP 2.1 node of this node.</param>
        protected void AttachRightsGates(OCPPv2_1.NetworkingNode.AOCPPNetworkingNode Node)
        {
            Node.OCPP.IN. LoginGate = MayNotBeAsked;
            Node.OCPP.OUT.SendGate  = WhyNotSentTo;
            AttachQueueGate(Node);
        }

        /// <summary>
        /// Give the given OCPP 1.6 node the gates of the rights of logins and of
        /// peers, as <see cref="AttachRightsGates(OCPPv2_1.NetworkingNode.AOCPPNetworkingNode)"/>.
        /// </summary>
        /// <param name="Node">An OCPP 1.6 node of this node.</param>
        protected void AttachRightsGates(OCPPv1_6.NetworkingNode.AOCPPNetworkingNode Node)
        {
            Node.OCPP.IN. LoginGate = MayNotBeAsked;
            Node.OCPP.OUT.SendGate  = WhyNotSentTo;
            AttachQueueGate(Node);
        }

        #endregion

        #region (private) AttachQueueGate(Node) / DropWhatThePeerMayNoLongerHave(Peer)

        /// <summary>
        /// Give the given node, where it keeps a queue for each back end, the
        /// gate of its queues: what a peer may not be sent is not queued for it.
        /// </summary>
        private void AttachQueueGate(Object Node)
        {
            if (Node is IPeerQueuesNode queues)
                queues.QueueGate = (destination, kind, payload) => PeerOfNextHop(destination) is PeerEntry peer
                                                                       ? WhyNotSentToPeer(peer, kind, payload)
                                                                       : null;
        }

        /// <summary>
        /// Take out of the queues of the given peer what it may no longer be
        /// sent - its rights changed and were saved -, and say each in the log.
        /// </summary>
        /// <param name="Peer">The peer, as it is now.</param>
        private void DropWhatThePeerMayNoLongerHave(PeerEntry Peer)
        {

            IEnumerable<Object?> nodes = [ Node16, Node21 ];

            foreach (var queues in nodes.OfType<IPeerQueuesNode>())
                foreach (var (destination, message) in queues.DropQueued((destination, message) => PeerOfNextHop(destination)?.Id == Peer.Id &&
                                                                                                   WhyNotSentToPeer(Peer, message.Kind, message.Payload) is not null))
                    Log.Notice($"A queued {message.Kind} of {message.Queued:o} for peer {Peer.Id} '{Peer.Description.FirstText()}' was dropped: its rights changed, and it may no longer be sent it.",
                               "ocpp", "peers", "rights");

        }

        #endregion

        #region (protected) MayNotBeAsked(Connection, Action, Payload) / WhyNotSentTo(NextHop, Action, Payload)

        /// <summary>
        /// Why the login of the given connection may not ask the given action of this node - or null. A
        /// connection without a login - the one this node made to its CSMS - may ask anything.
        /// </summary>
        protected String? MayNotBeAsked(IMessageConnection  Connection,
                                        String              Action,
                                        JObject?            Payload)

            => WhyMayNotHandle(Connection, ConnectionUse.OCPP, Action, Payload, MessageDirection.In) is String why
                   ? $"'{Action}' is not processed: {why}."
                   : null;

        /// <summary>
        /// Why the given action may not be sent to the given node - the next hop of what this node sends -,
        /// by the login of a connection of the station port it goes over: null where it may, where no such
        /// connection has a login, and where it goes to everybody.
        /// </summary>
        /// <remarks>
        /// A broadcast is not held to one login: it would fail for every station where one may not be
        /// sent it. Over this node's own line up there is no login to ask.
        /// </remarks>
        protected String? WhyNotSentTo(NetworkingNode_Id  NextHop,
                                       String             Action,
                                       JObject?           Payload)
        {

            if (NextHop == NetworkingNode_Id.Broadcast || NextHop == NetworkingNode_Id.Zero)
                return null;

            // A back end this node dialled - or one that dialled it, written
            // down as a connection of a peer: held to the rights of its peer.
            if (PeerOfNextHop(NextHop) is PeerEntry peer)
                return WhyNotSentToPeer(peer, Action, Payload);

            IEnumerable<IMessageConnection> connections = [
                .. StationServers.SelectMany(server => server.GetConnectionsFor(NextHop)),
                .. new[] { ocppSshServer, ocppSshServer16 }.OfType<OCPPSshServer>().SelectMany(server => server.GetConnectionsFor(NextHop))
            ];

            foreach (var connection in connections)
                if (WhyMayNotHandle(connection, ConnectionUse.OCPP, Action, Payload, MessageDirection.Out) is String why)
                    return why;

            return null;

        }

        #endregion

        #region (protected) PeerOfNextHop(NextHop) / WhyNotSentToPeer(Peer, Action, Payload)

        /// <summary>
        /// The peer whose connection the given next hop is - what this node
        /// sends a back end goes to the name of its connection
        /// (<see cref="WWCPNode.NextHopOf(ConnectionEntry)"/>) -, or null.
        /// </summary>
        /// <param name="NextHop">The node a message goes to next.</param>
        protected PeerEntry? PeerOfNextHop(NetworkingNode_Id NextHop)
        {

            if (Connections is not ConnectionStore store)
                return null;

            foreach (var connection in store.Connections)
                if (NextHopOf(connection) == NextHop)
                    return store.PeerOf(connection.Id);

            return null;

        }

        /// <summary>
        /// Why the given message may not be sent to the given peer - by its
        /// rights, and by what goes to the primary alone: an Authorize asks the
        /// owner of a session, whatever a secondary's list says
        /// (Node-Connections-Concept.md, section 3.6.5) -, or null.
        /// </summary>
        /// <param name="Peer">The peer.</param>
        /// <param name="Action">The action, as on the wire.</param>
        /// <param name="Payload">What it carries, where it is JSON; null otherwise.</param>
        protected String? WhyNotSentToPeer(PeerEntry  Peer,
                                           String     Action,
                                           JObject?   Payload)
        {

            if (Peer.Role != PeerRole.Primary && Action == "Authorize")
            {
                var why = $"an Authorize goes to the primary alone, and peer {Peer.Id} '{Peer.Description.FirstText()}' is {Peer.Role.WithArticle()}";
                Log.Warning($"{Action} over {ConnectionUse.OCPP} was not sent: {why}.", "ocpp", "peers", "rights");
                return why;
            }

            // A part of a charging session goes to the back end it began at, whatever
            // that one is now: a primary that was taken over from is a service, and is
            // sent what is left of its sessions ("CSMS Migration with EVQI Transport
            // Extensions", section 11, decided 2026-12-05).
            if (Payload is not null &&
                (SessionOf(OCPPVersion.OCPP2_1, Action, Payload) ?? SessionOf(OCPPVersion.OCPP1_6, Action, Payload)) is (String session, _) &&
                HeldBack.IsBound(session, Peer.Id))
            {
                return null;
            }

            return WhyMayNotSend(Peer, ConnectionUse.OCPP, Action, Payload);

        }

        #endregion


        #region (protected) WhyNotForward(Node, Connection, Action, Payload, Destination, NetworkPath)

        /// <summary>
        /// What is wrong with forwarding what came over the given connection - a forged sender, another
        /// station as the destination, a line up on probation, or a login that may not send it on - or
        /// nothing.
        /// </summary>
        /// <param name="Payload">What it carries, where it is JSON; null otherwise.</param>
        protected (Boolean Forged, String Why)? WhyNotForward(AWWCPNetworkingNode  Node,
                                                             IMessageConnection   Connection,
                                                             String               Action,
                                                             JObject?             Payload,
                                                             SourceRouting        Destination,
                                                             NetworkPath          NetworkPath)
        {

            // Over the node's line to the CSMS: the CSMS's to send - unless the
            // line is on probation, or its CSMS is not believed any more.
            if (Connection.Role != ConnectionRole.Server)
                return WhyNotForwardOnProbation(Connection, Action) is String onProbation
                           ? (false, onProbation)
                           : null;

            // A line the CSMS made itself: this node accepted it, and it is
            // the CSMS's all the same - let in by what a connection of this node
            // names, and never on probation, which is for a key this node
            // learned of a server it connected to.
            if (IsInbound(Connection))
                return WhyMayNotSendOn(Connection, Action, Payload);

            var station = Connection.NetworkingNodeIdOf();

            if (station is null || NetworkPath.Source != station.Value)
            {
                var why = $"The charging station '{station}' sent '{Action}' for '{Destination.Next}' as '{NetworkPath.Source}': dropped, a station sends in its own name.";
                Log.Warning(why, "ocpp", "station", "security");
                return (true, why);
            }

            // Reached over this node's own servers, and not the CSMS that
            // connected over one of them: another station.
            if (Node.Routing.LookupNetworkingNode(Destination.Next, out var reachability) &&
                reachability.Client is null &&
                !LeadsToInbound(Destination.Next))
            {
                var why = $"'{Action}' from the charging station '{station}' is not sent on to '{Destination.Next}': a charging station's requests go to the CSMS, not to another station of this {NodeNoun}.";
                Log.Warning(why, "ocpp", "station", "security");
                return (false, why);
            }

            return WhyMayNotSendOn(Connection, Action, Payload);

        }

        /// <summary>
        /// Why the login of the given connection may not ask this node to send the given action on - by
        /// its rights profile over OCPP, as what it asks of this node itself -, or null. Said in the log
        /// by the node; refused, not dropped: the sender is the login's own.
        /// </summary>
        private (Boolean Forged, String Why)? WhyMayNotSendOn(IMessageConnection  Connection,
                                                            String              Action,
                                                            JObject?            Payload)

            => WhyMayNotHandle(Connection, ConnectionUse.OCPP, Action, Payload, MessageDirection.In) is String why
                   ? (false, $"'{Action}' is not sent on: {why}.")
                   : null;

        /// <summary>
        /// What becomes of what came over the given connection: the gates first, and what passes them
        /// where its target says - forwarded, perhaps elsewhere, refused with why, dropped with why, or
        /// left to the forwarding's own decision (NEXT). The same for every version of OCPP; only the
        /// type the forwarding takes it in is its version's.
        /// </summary>
        /// <param name="IsAMessage">A message is not answered, so not refused either: dropped.</param>
        private (ForwardingDecisions Result, String? Why, SourceRouting? To) Decided(AWWCPNetworkingNode  Node,
                                                                                    OCPPVersion          Version,
                                                                                    IMessageConnection   Connection,
                                                                                    String               Action,
                                                                                    JObject?             Payload,
                                                                                    SourceRouting        Destination,
                                                                                    NetworkPath          NetworkPath,
                                                                                    Boolean              IsAMessage)
        {

            var refuse = IsAMessage ? ForwardingDecisions.DROP : ForwardingDecisions.REJECT;

            if (WhyNotForward(Node, Connection, Action, Payload, Destination, NetworkPath) is { } refusal)
                return (refusal.Forged ? ForwardingDecisions.DROP : refuse, refusal.Why, null);

            return RouteByTarget(Node, Version, Connection, Action, Destination, NetworkPath) switch {
                       { Refused: String why } => (refuse,                      why,  null),
                       { To:      { } to     } => (ForwardingDecisions.FORWARD, null, to),
                       _                       => (ForwardingDecisions.NEXT,    null, null)
                   };

        }

        /// <summary>
        /// What happens to a JSON request: as to any, unless it is one a charging
        /// station sends up to its back end in charge, which goes where its back ends
        /// coming and going say - see OCPPServingNode.Failover.cs.
        /// </summary>
        private async Task<UpDecision> DecidedUp(AWWCPNetworkingNode      Node,
                                                 OCPPVersion              Version,
                                                 IMessageConnection       Connection,
                                                 OCPP_JSONRequestMessage  Request)
        {

            if (WhyNotForward(Node, Connection, Request.Action, Request.Payload, Request.Destination, Request.NetworkPath) is { } refusal)
                return AsUp((refusal.Forged ? ForwardingDecisions.DROP : ForwardingDecisions.REJECT, refusal.Why, null));

            if (Forwards                                                                                       &&
                Connection.Role == ConnectionRole.Server && !IsInbound(Connection)                             &&
                (Request.Destination.Next == NetworkingNode_Id.CSMS ||
                 Request.Destination.Next == NetworkingNode_Id.CentralSystem)                                  &&
                await UpstreamDecision(Version, Request.NetworkPath.Source, Request) is UpstreamResult up)
            {
                return new (up.Result, up.Why, up.To, up.Answered, up.OnAnswer);
            }

            return AsUp(Decided(Node, Version, Connection, Request.Action, Request.Payload, Request.Destination, Request.NetworkPath, IsAMessage: false));

        }

        /// <summary>
        /// What happens to a request: forwarded - to a destination of its own -, answered
        /// here, refused, dropped, or left to what comes next; and who is told its answer.
        /// </summary>
        private sealed record UpDecision(ForwardingDecisions     Result,
                                         String?                 Why,
                                         SourceRouting?          To,
                                         JObject?                Answer,
                                         Func<JObject?, Task>?   OnAnswer);

        private static UpDecision AsUp((ForwardingDecisions Result, String? Why, SourceRouting? To) Decision)

            => new (Decision.Result, Decision.Why, Decision.To, null, null);

        private static OCPPv2_1.NetworkingNode.RequestForwardingDecision AsRequestDecision21(UpDecision Decision)

            => Decision.Result == ForwardingDecisions.REJECT
                   ? Decision.Answer is JObject answer
                         ? new (Decision.Result, answer)
                         : new (Decision.Result, RejectMessage:  Decision.Why)
                   : new (Decision.Result, NewDestination: Decision.To, LogMessage: Decision.Why) { OnAnswer = Decision.OnAnswer };

        private static OCPPv2_1.NetworkingNode.MessageForwardingDecision AsMessageDecision21((ForwardingDecisions Result, String? Why, SourceRouting? To) Decision)

            => new (Decision.Result, NewDestination: Decision.To, LogMessage: Decision.Why);

        private static OCPPv1_6.NetworkingNode.RequestForwardingDecision AsRequestDecision16(UpDecision Decision)

            => Decision.Result == ForwardingDecisions.REJECT
                   ? Decision.Answer is JObject answer
                         ? new (Decision.Result, answer)
                         : new (Decision.Result, RejectMessage:  Decision.Why)
                   : new (Decision.Result, NewDestination: Decision.To, LogMessage: Decision.Why) { OnAnswer = Decision.OnAnswer };

        private static OCPPv1_6.NetworkingNode.MessageForwardingDecision AsMessageDecision16((ForwardingDecisions Result, String? Why, SourceRouting? To) Decision)

            => new (Decision.Result, NewDestination: Decision.To, LogMessage: Decision.Why);

        #endregion

        #region (protected) WhyNotForwardOnProbation(Connection, Action)

        /// <summary>
        /// Why a request that came over the given connection is not passed on to a station, where the
        /// connection is on probation; null where it is not.
        /// </summary>
        protected String? WhyNotForwardOnProbation(IMessageConnection  Connection,
                                                   String              Action)

            => probations.Gate(Connection, Action, null, (probation, action, payload) =>
                   $"This {NodeNoun} believes its CSMS by the key pin {(probation.Trust as ServerKeyPinTrust)?.Learned}, which it learned on its first " +
                   $"connection and which is on probation: until a signed pin set confirms it, nothing it sends is passed on to a station ('{action}').");

        #endregion

        #region (protected) OnlyTheCSMS(Connection, Action, Payload)

        /// <summary>
        /// Why a request addressed to this node itself is not processed: where it is one of the
        /// <see cref="CSMSOnlyActions"/> and came over a connection this node accepted rather than over
        /// the one it made - or null. A connection the CSMS made itself, written down as a
        /// connection of this node, is its line up as much as one the node made - and a commissioning
        /// tool's, an account let in to speak to this node as its CSMS would (see
        /// OCPPServingNode.Commissioning.cs).
        /// </summary>
        /// <param name="Actions">The actions only the back end asks: <see cref="CSMSOnlyActions"/>, unless said otherwise.</param>
        protected String? OnlyTheCSMS(IMessageConnection     Connection,
                                      String                 Action,
                                      JObject?               Payload,
                                      IReadOnlySet<String>?  Actions   = null)

            => Connection.Role == ConnectionRole.Server &&
               !IsInbound(Connection) &&
               !IsACommissioningTool(Connection) &&
               (Actions ?? CSMSOnlyActions).Contains(Action)
                   ? $"'{Action}' is for this {NodeNoun}'s CSMS to ask, over the {NodeNoun}'s own connection to it - not for a charging station connected to the {NodeNoun}."
                   : null;

        #endregion

    }

}
