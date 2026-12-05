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

using System.Diagnostics.CodeAnalysis;
using System.Globalization;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod.Messaging;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Connections;

using OCPPv1_6 = cloud.charging.open.protocols.OCPPv1_6;
using OCPPv2_1 = cloud.charging.open.protocols.OCPPv2_1;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// TestConnection, GetConnections and CloseConnection of the white paper
    /// "CSMS Migration with EVQI Transport Extensions", chapter 5, for OCPP 2.1
    /// and OCPP 1.6: a back end has the node test a peer, list its connections,
    /// or close one of them.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Who may ask what is decided by the peer the request came over: the
    /// primary and a successor everything, every other peer what concerns its
    /// own connections. The connection is the one the request came over, not
    /// a name in its network path, which two back ends may share.
    /// </para>
    /// <para>
    /// A test is the node's connection test (<see cref="WWCPNode.TestConnection(JObject, CancellationToken)"/>),
    /// of the endpoint as it is written down, with a client of its own that
    /// leaves nothing behind - the button beside a connection on the page does
    /// the same. One test at a time: another is Busy.
    /// </para>
    /// </remarks>
    public sealed partial class DeviceModelBridge
    {

        #region Data

        /// <summary>
        /// 1 while a connection test a back end asked for runs, 0 otherwise.
        /// </summary>
        private Int32 connectionTestRunning;

        /// <summary>
        /// When each sender made its CloseConnection and TestConnection
        /// requests of the last minute, by the kind of request and the sender.
        /// </summary>
        private readonly Dictionary<(String Kind, String Sender), Queue<DateTimeOffset>> requestsOfTheLastMinute = [];

        #endregion


        #region (private) ServeConnections(Node / ChargePoint)

        private void ServeConnections(OCPPv2_1.IDeviceModelNode Node)
        {

            if (Node is not OCPPv2_1.IConnectionsOnDemandNode onDemand)
                return;

            onDemand.TestConnectionProcessor   = (timestamp, sender, connection, request, cancellationToken) => TestConnection (request, connection);
            onDemand.GetConnectionsProcessor   = (timestamp, sender, connection, request, cancellationToken) => GetConnections (request, connection);
            onDemand.CloseConnectionProcessor  = (timestamp, sender, connection, request, cancellationToken) => CloseConnection(request, connection);

            // A network profile of a configuration slot is a peer.
            if (Node is OCPPv2_1.INetworkProfilesNode networkProfiles)
                networkProfiles.SetNetworkProfileProcessor = (timestamp, sender, connection, request, cancellationToken) => SetNetworkProfile(request, connection, cancellationToken);

        }

        private void ServeConnections(OCPPv1_6.CP.IConfigurationKeysNode ChargePoint)
        {

            if (ChargePoint is not OCPPv1_6.IConnectionsOnDemandNode onDemand)
                return;

            onDemand.TestConnectionProcessor   = (timestamp, sender, connection, request, cancellationToken) => TestConnection (request, connection);
            onDemand.GetConnectionsProcessor   = (timestamp, sender, connection, request, cancellationToken) => GetConnections (request, connection);
            onDemand.CloseConnectionProcessor  = (timestamp, sender, connection, request, cancellationToken) => CloseConnection(request, connection);

        }

        #endregion


        #region TestConnection (Request, Connection)   of OCPP 2.1 / 1.6

        /// <summary>
        /// Answer a TestConnection request of OCPP 2.1: test the endpoint now,
        /// and tell the back end that asked what came of it once it is over.
        /// </summary>
        public Task<OCPPv2_1.CS.TestConnectionResponse> TestConnection(OCPPv2_1.CSMS.TestConnectionRequest  Request,
                                                                       IMessageConnection?                  Connection)

            => Task.FromResult(
                   BeginConnectionTest(Request.Peer,
                                       Request.ConnectionId,
                                       Connection,
                                       Request.NetworkPath,
                                       test => TellTest2_1(Request.ConnectionTestRequestId, Request.NetworkPath, test),
                                       out var reason,
                                       out var why)
                       ? OCPPv2_1.CS.TestConnectionResponse.Accepted(Request)
                       : OCPPv2_1.CS.TestConnectionResponse.Rejected(Request, reason, why)
               );

        /// <summary>
        /// The same for OCPP 1.6.
        /// </summary>
        public Task<OCPPv1_6.CP.TestConnectionResponse> TestConnection(OCPPv1_6.CS.TestConnectionRequest  Request,
                                                                       IMessageConnection?                Connection)

            => Task.FromResult(
                   BeginConnectionTest(Request.Peer,
                                       Request.ConnectionId,
                                       Connection,
                                       Request.NetworkPath,
                                       test => TellTest1_6(Request.ConnectionTestRequestId, Request.NetworkPath, test),
                                       out var reason,
                                       out var why)
                       ? OCPPv1_6.CP.TestConnectionResponse.Accepted(Request)
                       : OCPPv1_6.CP.TestConnectionResponse.Rejected(Request, reason, why)
               );

        #endregion

        #region GetConnections (Request, Connection)   of OCPP 2.1 / 1.6

        /// <summary>
        /// Answer a GetConnections request of OCPP 2.1.
        /// </summary>
        public Task<OCPPv2_1.CS.GetConnectionsResponse> GetConnections(OCPPv2_1.CSMS.GetConnectionsRequest  Request,
                                                                       IMessageConnection?                  Connection)

            => Task.FromResult(new OCPPv2_1.CS.GetConnectionsResponse(Request, ConnectionsFor(Connection, Request.NetworkPath, Request.IncludeInactive ?? false)));

        /// <summary>
        /// Answer a GetConnections request of OCPP 1.6.
        /// </summary>
        public Task<OCPPv1_6.CP.GetConnectionsResponse> GetConnections(OCPPv1_6.CS.GetConnectionsRequest  Request,
                                                                       IMessageConnection?                Connection)

            => Task.FromResult(new OCPPv1_6.CP.GetConnectionsResponse(Request, ConnectionsFor(Connection, Request.NetworkPath, Request.IncludeInactive ?? false)));

        #endregion

        #region CloseConnection(Request, Connection)   of OCPP 2.1 / 1.6

        /// <summary>
        /// Answer a CloseConnection request of OCPP 2.1: the connection is
        /// closed once the response is on its way.
        /// </summary>
        public Task<OCPPv2_1.CS.CloseConnectionResponse> CloseConnection(OCPPv2_1.CSMS.CloseConnectionRequest  Request,
                                                                         IMessageConnection?                   Connection)

            => Task.FromResult(
                   BeginClose(Request.ConnectionId, Request.Reason, Connection, Request.NetworkPath, out var reason, out var why)
                       ? OCPPv2_1.CS.CloseConnectionResponse.Accepted(Request)
                       : OCPPv2_1.CS.CloseConnectionResponse.Rejected(Request, reason, why)
               );

        /// <summary>
        /// The same for OCPP 1.6.
        /// </summary>
        public Task<OCPPv1_6.CP.CloseConnectionResponse> CloseConnection(OCPPv1_6.CS.CloseConnectionRequest  Request,
                                                                         IMessageConnection?                 Connection)

            => Task.FromResult(
                   BeginClose(Request.ConnectionId, Request.Reason, Connection, Request.NetworkPath, out var reason, out var why)
                       ? OCPPv1_6.CP.CloseConnectionResponse.Accepted(Request)
                       : OCPPv1_6.CP.CloseConnectionResponse.Rejected(Request, reason, why)
               );

        #endregion


        #region SetNetworkProfile(Request, Connection, CancellationToken)

        /// <summary>
        /// Answer a SetNetworkProfile request of OCPP 2.1: the profile of the
        /// configuration slot is the peer "slot-&lt;n&gt;" - see
        /// <see cref="OCPPPeerDeviceModel.SetNetworkProfileAsync"/>.
        /// </summary>
        public async Task<OCPPv2_1.CS.SetNetworkProfileResponse> SetNetworkProfile(OCPPv2_1.CSMS.SetNetworkProfileRequest  Request,
                                                                                   IMessageConnection?                     Connection,
                                                                                   CancellationToken                       CancellationToken = default)
        {

            var asker = AskerOf(Connection, Request.NetworkPath, out _);

            var (reason, info) = await Peers.SetNetworkProfileAsync(Request.ConfigurationSlot,
                                                                    Request.NetworkConnectionProfile,
                                                                    asker?.Id ?? (Request.NetworkPath.Length > 0 ? Request.NetworkPath.Source.ToString() : "?"),
                                                                    CancellationToken);

            return new OCPPv2_1.CS.SetNetworkProfileResponse(
                       Request,
                       reason is null
                           ? OCPPv2_1.SetNetworkProfileStatus.Accepted
                           : OCPPv2_1.SetNetworkProfileStatus.Rejected,
                       reason is not null
                           ? new OCPPv2_1.StatusInfo(reason, info)
                           : null
                   );

        }

        #endregion


        #region (private) AskerOf(Connection, Path)

        /// <summary>
        /// The peer a request came from: by the connection it came over, and by
        /// the source of its network path where the connection says nothing.
        /// Null for none - a charging station below this node, or nobody known.
        /// </summary>
        private PeerEntry? AskerOf(IMessageConnection?  Connection,
                                   NetworkPath          Path,
                                   out String?          ConnectionId)
        {

            ConnectionId = Connection is not null
                               ? (node as OCPPServingNode)?.ConnectionIdOf(Connection)
                               : null;

            if (ConnectionId is not null)
                return node.Connections.PeerOf(ConnectionId);

            var writer = Peers.WriterOf(Path.Length > 0 ? Path.Source.ToString() : null);

            ConnectionId = writer is not null
                               ? node.LiveConnections().FirstOrDefault(live => live.Peer.Id == writer.Id)?.ConnectionId
                               : null;

            return writer;

        }

        private static Boolean MayAskOfAll(PeerEntry? Asker)
            => Asker is { Role: PeerRole.Primary or PeerRole.Successor };

        #endregion

        #region (private) WithinLimit(Kind, Sender, PerMinute, out Why)

        /// <summary>
        /// Whether the sender may make one more request of this kind now: no
        /// more than the given number in the last minute ("CSMS Migration with
        /// EVQI Transport Extensions", section 11, decided 2026-12-05). The
        /// request is counted where it may.
        /// </summary>
        private Boolean WithinLimit(String                            Kind,
                                    String                            Sender,
                                    UInt32                            PerMinute,
                                    [NotNullWhen(false)] out String?  Why)
        {

            var now = node.TimeProvider.GetUtcNow();

            lock (requestsOfTheLastMinute)
            {

                // Who asked for nothing in the last minute is forgotten.
                foreach (var key in requestsOfTheLastMinute.Keys.ToArray())
                {

                    var times = requestsOfTheLastMinute[key];

                    while (times.Count > 0 && times.Peek() <= now - TimeSpan.FromMinutes(1))
                        times.Dequeue();

                    if (times.Count == 0)
                        requestsOfTheLastMinute.Remove(key);

                }

                var made = requestsOfTheLastMinute.TryGetValue((Kind, Sender), out var madeBefore)
                               ? madeBefore.Count
                               : 0;

                if (made >= PerMinute)
                {
                    Why = PerMinute == 0
                              ? $"This node takes no {Kind} request."
                              : $"'{Sender}' made {made} {Kind} request{(made == 1 ? "" : "s")} in the last minute, and this node takes {PerMinute} a minute of each sender.";
                    return false;
                }

                if (madeBefore is null)
                    requestsOfTheLastMinute[(Kind, Sender)] = madeBefore = new Queue<DateTimeOffset>();

                madeBefore.Enqueue(now);

                Why = null;
                return true;

            }

        }

        #endregion

        #region (private) BeginConnectionTest(Peer, ConnectionId, Connection, Path, Tell, out Reason, out Why)

        private Boolean BeginConnectionTest(String                        Peer,
                                            String?                       ConnectionId,
                                            IMessageConnection?           Connection,
                                            NetworkPath                   Path,
                                            Func<ConnectionTest, Task>    Tell,
                                            out String                    Reason,
                                            out String?                   Why)
        {

            Reason  = "";
            Why     = null;

            var asker   = AskerOf(Connection, Path, out _);
            var peers   = node.Connections.Peers;
            var peer    = peers.FirstOrDefault(one => String.Equals(one.Id, Peer, StringComparison.OrdinalIgnoreCase));

            if (peer is null)
            {
                Reason  = "UnknownPeer";
                Why     = $"'{Peer}' is no peer of this {node.Kind.Name}; its peers are {String.Join(", ", peers.Select(one => one.Id))}.";
                return false;
            }

            if (!MayAskOfAll(asker) && asker?.Id != peer.Id)
            {
                Reason  = "SecurityError";
                Why     = $"'{asker?.Id ?? Path.Source.ToString()}' tests its own connections only.";
                return false;
            }

            if (!WithinLimit("TestConnection", asker?.Id ?? Path.Source.ToString(), node.Connections.TestConnectionsPerMinute, out var tooMany))
            {
                Reason  = "RateLimited";
                Why     = tooMany;
                return false;
            }

            var endpointId  = ConnectionId ?? peer.EndpointIds.FirstOrDefault();
            var endpoint    = endpointId is not null && peer.EndpointIds.Contains(endpointId)
                                  ? node.Connections.Connections.FirstOrDefault(entry => entry.Id == endpointId)
                                  : null;

            if (endpoint is null)
            {
                Reason  = "UnknownConnection";
                Why     = $"'{ConnectionId}' is no endpoint of peer '{peer.Id}'; its endpoints are {String.Join(", ", peer.EndpointIds)}.";
                return false;
            }

            if (Interlocked.CompareExchange(ref connectionTestRunning, 1, 0) != 0)
            {
                Reason  = "Busy";
                Why     = "A connection test asked for before is still running.";
                return false;
            }

            node.Log.Notice($"'{asker?.Id ?? Path.Source.ToString()}' asked over OCPP for a test of the connection to peer '{peer.Id}' ({endpoint.URL}).", "peers", "ocpp", "connections");

            _ = Task.Run(async () => {

                try
                {

                    var said  = await node.TestConnection(endpoint.ToJSON());
                    var test  = ConnectionTestOf(peer.Id, endpoint, said);

                    node.Log.Notice($"The connection test of peer '{peer.Id}' {(test.OK ? "went through" : "failed")} in {test.Duration.ToString("0.###", CultureInfo.InvariantCulture)} s.", "peers", "ocpp", "connections");

                    await Tell(test);

                }
                catch (Exception e)
                {
                    node.Log.Warning($"The connection test of peer '{peer.Id}' could not be told: {e.Message}", "peers", "ocpp", "connections");
                }
                finally
                {
                    Interlocked.Exchange(ref connectionTestRunning, 0);
                }

            });

            return true;

        }

        #endregion

        #region (private static) ConnectionTestOf(Peer, Endpoint, Said)

        /// <summary>
        /// What the node's connection test said, as ConnectionTestType of the
        /// white paper: its steps with their stage, level and text, whether it
        /// went through, and the stage it ended at where it did not.
        /// </summary>
        private static ConnectionTest ConnectionTestOf(String           Peer,
                                                       ConnectionEntry  Endpoint,
                                                       JObject          Said)
        {

            var steps = (Said["steps"] as JArray ?? []).
                            OfType<JObject>().
                            Select(step => new ConnectionTestStep(
                                               (step.Value<Int64?>("at_ms") ?? 0) / 1000m,
                                               step.Value<String>("stage"),
                                               (step.Value<String>("level") ?? "info") switch {
                                                   "notice"   => "Notice",
                                                   "warning"  => "Warning",
                                                   "error"    => "Error",
                                                   _          => "Info"
                                               },
                                               Shortened(step.Value<String>("text") ?? "")
                                           )).
                            ToArray();

            var subprotocol = (Said["ocpp"] as JObject)?.Value<String>("subprotocol");
            var ok          =  Said.Value<Boolean?>("ok") ?? false;

            return new ConnectionTest(
                       Peer,
                       Endpoint.Id,
                       WithoutCredentials(Endpoint.URL.ToString()),
                       ok,
                       (Said.Value<Int64?>("runtime_ms") ?? 0) / 1000m,
                       steps,
                       FailedAt:      ok ? null : Said.Value<String>("failedAt"),
                       Subprotocol:   subprotocol,
                       ServerKeyPin:  Said.Value<String>("serverKeyPin") is String pin ? "spki:" + pin : null
                   );

        }

        private static String Shortened(String Text)
            => Text.Length > 512 ? Text[..509] + "..." : Text;

        private static String WithoutCredentials(String URL)
        {

            var scheme = URL.IndexOf("://", StringComparison.Ordinal);
            var at     = URL.IndexOf('@');
            var slash  = scheme >= 0 ? URL.IndexOf('/', scheme + 3) : -1;

            return scheme >= 0 && at > scheme && (slash < 0 || at < slash)
                       ? URL[..(scheme + 3)] + URL[(at + 1)..]
                       : URL;

        }

        #endregion

        #region (private) TellTest2_1 / TellTest1_6(ConnectionTestRequestId, Path, Test)

        /// <summary>
        /// Tell the back end that asked for a test what came of it, over OCPP
        /// 2.1 - back to the source of the request, not to the primary.
        /// </summary>
        private async Task TellTest2_1(Int32           ConnectionTestRequestId,
                                       NetworkPath     Path,
                                       ConnectionTest  Test)
        {

            OCPPv2_1.IDeviceModelNode? node2_1;

            lock (componentsLock)
                node2_1 = deviceModelNode;

            if (node2_1 is not OCPPv2_1.NetworkingNode.INetworkingNode ocppNode)
                return;

            var response = await ocppNode.OCPP.OUT.NotifyConnectionTestResult(
                                     new OCPPv2_1.CS.NotifyConnectionTestResultRequest(
                                         Destination:              Path.Length > 0 ? SourceRouting.To(Path.Source) : SourceRouting.CSMS,
                                         ConnectionTestRequestId:  ConnectionTestRequestId,
                                         GeneratedAt:              node.TimeProvider.GetUtcNow(),
                                         Test:                     Test,

                                         RequestId:                ocppNode.OCPP.NextRequestId,
                                         RequestTimestamp:         node.TimeProvider.GetUtcNow(),
                                         RequestTimeout:           ocppNode.OCPP.DefaultRequestTimeout,
                                         EventTrackingId:          EventTracking_Id.New,
                                         NetworkPath:              NetworkPath.Empty
                                     )
                                 );

            if (response.Result.ResultCode != ResultCode.OK)
                node.Log.Warning($"The outcome of connection test {ConnectionTestRequestId} could not be told: {response.Result.Description ?? response.Result.ResultCode.ToString()}", "peers", "ocpp");

        }

        /// <summary>
        /// The same, over OCPP 1.6.
        /// </summary>
        private async Task TellTest1_6(Int32           ConnectionTestRequestId,
                                       NetworkPath     Path,
                                       ConnectionTest  Test)
        {

            OCPPv1_6.CP.IConfigurationKeysNode? node1_6;

            lock (componentsLock)
                node1_6 = configurationKeysNode;

            if (node1_6 is not OCPPv1_6.NetworkingNode.INetworkingNode ocppNode)
                return;

            var response = await ocppNode.OCPP.OUT.NotifyConnectionTestResult(
                                     new OCPPv1_6.CP.NotifyConnectionTestResultRequest(
                                         Destination:              Path.Length > 0 ? SourceRouting.To(Path.Source) : SourceRouting.To(NetworkingNode_Id.CentralSystem),
                                         ConnectionTestRequestId:  ConnectionTestRequestId,
                                         GeneratedAt:              node.TimeProvider.GetUtcNow(),
                                         Test:                     Test,

                                         RequestId:                ocppNode.OCPP.NextRequestId,
                                         RequestTimestamp:         node.TimeProvider.GetUtcNow(),
                                         RequestTimeout:           ocppNode.OCPP.DefaultRequestTimeout,
                                         EventTrackingId:          EventTracking_Id.New,
                                         NetworkPath:              NetworkPath.Empty
                                     )
                                 );

            if (response.Result.ResultCode != ResultCode.OK)
                node.Log.Warning($"The outcome of connection test {ConnectionTestRequestId} could not be told: {response.Result.Description ?? response.Result.ResultCode.ToString()}", "peers", "ocpp");

        }

        #endregion

        #region (private) ConnectionsFor(Connection, IncludeInactive)

        /// <summary>
        /// The connections of the node, as the asker may see them: all of them
        /// for the primary and a successor, its own for every other peer; the
        /// primary's first.
        /// </summary>
        private IReadOnlyList<ConnectionInfo> ConnectionsFor(IMessageConnection?  Connection,
                                                             NetworkPath          Path,
                                                             Boolean              IncludeInactive)
        {

            var asker     = AskerOf(Connection, Path, out var askedOver);
            var lives     = node.LiveConnections();
            var listed    = new List<ConnectionInfo>();
            var seen      = new HashSet<String>();

            foreach (var live in lives.OrderBy(live => live.Peer.Role == PeerRole.Primary ? 0 : 1))
            {

                if (!MayAskOfAll(asker) && asker?.Id != live.Peer.Id)
                    continue;

                seen.Add(live.ConnectionId);
                listed.Add(InfoOf(live.Peer, live.Connection, live.State, askedOver));

            }

            if (IncludeInactive)
                foreach (var peer in node.Connections.Peers.Where(peer => node.Connections.UseOf(peer) == ConnectionUse.OCPP))
                    foreach (var endpointId in peer.EndpointIds.Where(id => !seen.Contains(id)))
                        if ((MayAskOfAll(asker) || asker?.Id == peer.Id) &&
                            node.Connections.Connections.FirstOrDefault(entry => entry.Id == endpointId) is ConnectionEntry endpoint)
                        {
                            listed.Add(InfoOf(peer, endpoint, node.ConnectionStates.GetValueOrDefault(endpointId), askedOver));
                        }

            return listed;

        }

        private ConnectionInfo InfoOf(PeerEntry         Peer,
                                      ConnectionEntry   Endpoint,
                                      ConnectionState?  State,
                                      String?           AskedOver)
        {

            var url = Endpoint.URL.ToString();

            return new ConnectionInfo(
                       ConnectionId:        Endpoint.Id,
                       Direction:           Endpoint.Inbound ? "Inbound" : "Outbound",
                       OCPPVersion:         Endpoint.OCPPVersion == OCPPVersion.OCPP1_6 ? "OCPP16" : "OCPP21",
                       Enabled:             Peer.Enabled,
                       ConnectionMode:      node.Connections.IsPersistent(Peer) ? "Persistent" : "OnDemand",
                       State:               !Peer.Enabled
                                                ? "Disabled"
                                                : State?.Status switch {
                                                      ConnectionStatus.Connected  => "Connected",
                                                      ConnectionStatus.Trying     => "Connecting",
                                                      ConnectionStatus.Waiting    => "Connecting",
                                                      ConnectionStatus.Lost       => "Lost",
                                                      ConnectionStatus.Standby    => "Standby",
                                                      _                           => "NotConnected"
                                                  },
                       Peer:                Peer.Id,
                       Role:                Peer.Role.ToString(),
                       Kind:                Peer.Kind.ToString(),
                       URL:                 Endpoint.Inbound ? null : WithoutCredentials(url),
                       Since:               State?.Since,
                       RegistrationStatus:  (node as OCPPServingNode)?.RegistrationStateOf(Endpoint.Id) switch {
                                                "Asking"  => "NotAsked",
                                                var said  => said
                                            },
                       Transport:           url.StartsWith("ssh://", StringComparison.OrdinalIgnoreCase) ? "SSH" : "WebSocket",
                       Self:                AskedOver is not null && AskedOver == Endpoint.Id ? true : null
                   );

        }

        #endregion

        #region (private) BeginClose(ConnectionId, Reason, Connection, Path, out RefusalCode, out Why)

        private Boolean BeginClose(String               ConnectionId,
                                   String?              Reason,
                                   IMessageConnection?  Connection,
                                   NetworkPath          Path,
                                   out String           RefusalCode,
                                   out String?          Why)
        {

            RefusalCode  = "";
            Why          = null;

            var asker    = AskerOf(Connection, Path, out _);
            var live     = node.LiveConnections().FirstOrDefault(one => one.ConnectionId == ConnectionId);

            if (live is null)
            {
                RefusalCode  = "UnknownConnection";
                Why          = $"No connection '{ConnectionId}' is up.";
                return false;
            }

            if (!MayAskOfAll(asker) && asker?.Id != live.Peer.Id)
            {
                RefusalCode  = "SecurityError";
                Why          = $"'{asker?.Id ?? Path.Source.ToString()}' closes its own connections only.";
                return false;
            }

            var who = asker?.Id ?? Path.Source.ToString();

            if (!WithinLimit("CloseConnection", who, node.Connections.CloseConnectionsPerMinute, out var tooMany))
            {
                RefusalCode  = "RateLimited";
                Why          = tooMany;
                return false;
            }

            node.Log.Notice($"Peer '{who}' asked over OCPP to close the connection '{ConnectionId}' to peer '{live.Peer.Id}'{(Reason is not null ? $": {Reason}" : ".")}", "peers", "ocpp", "connections");

            // Once the response is on its way: it may be the connection it goes over.
            _ = Task.Run(async () => {

                try
                {

                    await Task.Delay(OCPPPeerDeviceModel.AfterTheResponse);

                    if (await node.CloseConnection(ConnectionId, Reason ?? $"Closed on request of '{who}'.") is String notClosed)
                        node.Log.Warning($"The connection '{ConnectionId}' was not closed: {notClosed}", "peers", "ocpp", "connections");

                }
                catch (Exception e)
                {
                    node.Log.Warning($"The connection '{ConnectionId}' was not closed: {e.Message}", "peers", "ocpp", "connections");
                }

            });

            return true;

        }

        #endregion

    }

}
