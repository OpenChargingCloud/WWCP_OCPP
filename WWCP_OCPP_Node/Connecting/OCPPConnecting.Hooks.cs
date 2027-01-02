/*
 * Copyright (c) 2014-2027 GraphDefined GmbH <achim.friedland@graphdefined.com>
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

using cloud.charging.open.protocols.WWCP.Node;
using System.Security.Cryptography.X509Certificates;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;

using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.Node.Connections;
using cloud.charging.open.protocols.WWCP.Node.KeyPins;
using cloud.charging.open.protocols.OCPP.Node.KeyPins;

using OCPPCommon = cloud.charging.open.protocols.OCPP;
using OCPPv1_6   = cloud.charging.open.protocols.OCPPv1_6;
using OCPPv2_1   = cloud.charging.open.protocols.OCPPv2_1;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// What a node that connects over OCPP does of its own with the device model
    /// of its OCPP 2.1 node: nothing, unless it says otherwise.
    /// </summary>
    public partial class OCPPConnecting
    {

        #region IsEncodingEnabled / (override) SubProtocolsOf(Connection)

        /// <summary>
        /// Optional node-wide encoding filter (e.g. from <see cref="MessageEncodingDeviceModel.IsEncodingEnabled"/>):
        /// returns whether a wire encoding ("JSON", "CBOR") is globally permitted. Null allows every supported encoding.
        /// </summary>
        public Func<String, Boolean>?  IsEncodingEnabled    { get; set; }

        /// <summary>
        /// What this station offers for the given connection, in the WebSocket
        /// handshake and over ssh:// alike.
        /// </summary>
        /// <remarks>
        /// 2.1 offers 2.0.1 as well, which is what the OCPP node does and what
        /// most back ends of that generation actually answer with. A
        /// connection that says "cbor" offers "ocpp2.1cbor" and nothing else;
        /// one that says "auto" offers it first, and the others after it.
        /// OCPP 1.6 the same, with "ocpp1.6cbor". When <see cref="IsEncodingEnabled"/>
        /// disables an encoding, Auto omits it while a connection pinned to a
        /// disabled encoding offers nothing (fail-closed).
        /// </remarks>
        public override String[] SubProtocolsOf(ConnectionEntry Connection)
        {

            var offered = Connection.OCPPVersion == OCPPVersion.OCPP1_6
                              ? OCPPCommon.WebSockets.OCPPSubprotocols.Offer(
                                    [ OCPPv1_6.Version.WebSocketSubProtocolId ],
                                    Connection.Encoding
                                )
                              : OCPPCommon.WebSockets.OCPPSubprotocols.Offer(
                                    [ OCPPv2_1.Version.WebSocketSubProtocolId, "ocpp2.0.1" ],
                                    Connection.Encoding
                                );

            if (IsEncodingEnabled is not Func<String, Boolean> isEnabled)
                return [.. offered];

            return [.. offered.Where(subprotocol => isEnabled(OCPPCommon.WebSockets.OCPPSubprotocols.IsCBOR(subprotocol) ? "CBOR" : "JSON"))];

        }

        #endregion

        #region (override) Probe(Connection)

        /// <summary>
        /// What a connection test asks over the given connection once it is
        /// connected: a Heartbeat, in OCPP 1.6 and 2.x alike - see
        /// <see cref="HeartbeatProbe"/>.
        /// </summary>
        /// <param name="Connection">The connection tested.</param>
        public override ConnectionProbe? Probe(ConnectionEntry Connection)

            => new HeartbeatProbe();

        #endregion

        #region (override) ReadyOnceConnected(Connection) / ReadyToSend(Connection)

        /// <summary>
        /// Not ready once connected: OCPP registers first. Until its back end
        /// accepted a BootNotification, nothing but the BootNotification is sent
        /// to it (section 11.4.1 of EVQI Transport); the registration then says
        /// it is ready - see <see cref="WWCPNode.ReadyToSend(ConnectionEntry)"/>.
        /// </summary>
        /// <param name="Connection">The connection that is up.</param>
        public override Boolean ReadyOnceConnected(ConnectionEntry Connection)

            => false;

        /// <summary>
        /// Send the queue of the node of the connection's version - see
        /// <see cref="FlushOfflineQueueOf(OCPPVersion)"/> - and ask the peer for
        /// ResolveDNS of OCPP 2.1 again, whatever the one before knew.
        /// </summary>
        /// <param name="Connection">The connection whose peer is ready.</param>
        public override Task ReadyToSend(ConnectionEntry Connection)
        {

            ForgetResolveDNSFallback(Connection.Id);

            return FlushOfflineQueueOf(Connection.OCPPVersion);

        }

        #endregion

        #region (override) WaitForRequestsInFlightAsync(Connection, Within, CancellationToken)

        /// <summary>
        /// Wait until the requests of the node of the connection's version sent to the
        /// peer of the connection before now have their answers - OCPP-J has one at a
        /// time on a connection -, or the given while is over. What is sent from now on
        /// is not waited for: it goes over the connection that took its place.
        /// </summary>
        public override async Task WaitForRequestsInFlightAsync(ConnectionEntry    Connection,
                                                                TimeSpan           Within,
                                                                CancellationToken  CancellationToken)
        {

            NetworkingNode_Id[] destinations = [ WWCPNode.NextHopOf(Connection), .. WWCPNode.CSMSNamesOf(Connection) ];

            Func<IReadOnlyList<cloud.charging.open.protocols.WWCP.Request_Id>>? inFlight = null;
            Func<cloud.charging.open.protocols.WWCP.Request_Id, Boolean>?        isInFlight = null;

            if (Connection.OCPPVersion == OCPPVersion.OCPP1_6 && Node16 is OCPPv1_6.NetworkingNode.AOCPPNetworkingNode node16)
            {
                inFlight    = () => node16.OCPP.RequestsInFlightTo(destinations);
                isInFlight  = node16.OCPP.IsInFlight;
            }

            else if (Connection.OCPPVersion != OCPPVersion.OCPP1_6)
            {
                inFlight    = () => Node21.OCPP.RequestsInFlightTo(destinations);
                isInFlight  = Node21.OCPP.IsInFlight;
            }

            if (inFlight is null || isInFlight is null)
                return;

            var waitingFor  = inFlight();
            var until       = DateTimeOffset.UtcNow + Within;

            while (waitingFor.Any(isInFlight) && DateTimeOffset.UtcNow < until)
                await Task.Delay(25, CancellationToken).ConfigureAwait(false);

        }

        #endregion

        #region (override) ReportSecurityEvent(Connection, Type, TechInfo)

        /// <summary>
        /// Tell the CSMS of a security event by the node of the connection's
        /// version, or by every one where it is the node's own - see
        /// <see cref="QueueSecurityEvent(OCPPVersion, String, String)"/>.
        /// </summary>
        /// <param name="Connection">The connection it happened on; null for the node's own.</param>
        /// <param name="Type">What happened, as OCPP names it.</param>
        /// <param name="TechInfo">What else is known of it; at most 255 characters.</param>
        public override void ReportSecurityEvent(ConnectionEntry?  Connection,
                                                 String            Type,
                                                 String            TechInfo)
        {

            if (Connection is null || Connection.OCPPVersion == OCPPVersion.OCPP2_1)
                QueueSecurityEvent(OCPPVersion.OCPP2_1, Type, TechInfo);

            if (Connection is null || Connection.OCPPVersion == OCPPVersion.OCPP1_6)
                QueueSecurityEvent(OCPPVersion.OCPP1_6, Type, TechInfo);

        }

        #endregion

        #region (protected virtual) FlushOfflineQueueOf(Version) / QueueSecurityEvent(Version, Type, TechInfo)

        /// <summary>
        /// Send what the node of the given version kept for its CSMS while it
        /// was out of reach. Nothing, unless the kind of node says otherwise:
        /// the queues are its OCPP nodes', a charging station's or a local
        /// controller's.
        /// </summary>
        /// <param name="Version">The version of OCPP whose node is ready to send.</param>
        protected virtual Task FlushOfflineQueueOf(OCPPVersion Version)

            => Task.CompletedTask;

        /// <summary>
        /// Tell the CSMS of a security event by the node of the given version,
        /// now or once it is in reach. Nothing, unless the kind of node says
        /// otherwise.
        /// </summary>
        /// <param name="Version">The version of OCPP whose node tells it.</param>
        /// <param name="Type">What happened, as OCPP names it.</param>
        /// <param name="TechInfo">What else is known of it; at most 255 characters.</param>
        protected virtual void QueueSecurityEvent(OCPPVersion  Version,
                                                  String       Type,
                                                  String       TechInfo)
        { }

        #endregion

        #region (override) InChargeWithoutARole(Connection) / NamesBesideItsOwn(Connection) / MovesWithThePrimary

        /// <summary>
        /// A node of OCPP has a node per version, and each has a CSMS. The
        /// primary speaks one version; the node of a version the primary does
        /// not speak is in charge of as it was before there were roles: by the
        /// oldest connection of its version that connects by itself, or another
        /// endpoint of the peer it belongs to - the one connected to where that
        /// cannot be reached.
        /// </summary>
        /// <param name="Connection">The connection.</param>
        public override Boolean InChargeWithoutARole(ConnectionEntry Connection)
        {

            var connections = WWCPNode.Connections;

            // The version of OCPP the primary speaks: in charge of by the primary alone.
            if (connections.Primaries.TryGetValue(ConnectionUse.OCPP, out var primary) &&
                primary.OCPPVersion == Connection.OCPPVersion)
                return false;

            var oldest = connections.Connections.
                             Where  (one => one.AutoConnect && one.Use == ConnectionUse.OCPP && one.OCPPVersion == Connection.OCPPVersion).
                             OrderBy(one => one.CreatedAt).
                             FirstOrDefault();

            if (oldest is null)
                return false;

            if (oldest.Id == Connection.Id)
                return true;

            return connections.PeerOf(oldest.Id) is PeerEntry peer &&
                   peer.EndpointIds.Contains(Connection.Id);

        }

        /// <summary>
        /// The CSMS's name - "CSMS", in OCPP 1.6 "CentralSystem" - by which a
        /// node sends what it has to say, a security event, an event of a
        /// monitor, a heartbeat: for the primary, and for no other.
        /// </summary>
        /// <remarks>
        /// None either for a connection that names the node at its other
        /// end: that is no back end of this node, and nothing this node
        /// says by itself is for it.
        /// </remarks>
        /// <param name="Connection">The connection.</param>
        public override NetworkingNode_Id[] NamesBesideItsOwn(ConnectionEntry Connection)

            => (!Connection.Inbound && Connection.RemoteNodeId is not null) || !WWCPNode.IsPrimary(Connection)
                   ? []
                   : [ Connection.OCPPVersion == OCPPVersion.OCPP1_6
                           ? NetworkingNode_Id.CentralSystem
                           : NetworkingNode_Id.CSMS ];

        /// <summary>
        /// The names of the back end in charge and its registration go with the
        /// primary: moved onto a connection that is up, or off it.
        /// </summary>
        public override Boolean MovesWithThePrimary

            => true;

        #endregion

        #region (override) FarEndNameOf(Connection) / LetsInWhomItDoesNotKnowOverSSH

        /// <summary>
        /// The overlay network of OCPP: the routing of the node that makes a
        /// connection is told what its far end answers to - the CSMS, "CSMS",
        /// in OCPP 1.6 "CentralSystem", where the connection names no node at
        /// its other end.
        /// </summary>
        /// <param name="Connection">The connection.</param>
        public override NetworkingNode_Id? FarEndNameOf(ConnectionEntry Connection)

            => Connection.OCPPVersion == OCPPVersion.OCPP1_6
                   ? NetworkingNode_Id.CentralSystem
                   : NetworkingNode_Id.CSMS;

        /// <summary>
        /// Charging stations come to a server of OCPP over SSH under their own
        /// names, which are no connections of the node: left to the networking
        /// node of the version.
        /// </summary>
        public override Boolean LetsInWhomItDoesNotKnowOverSSH

            => true;

        #endregion

        #region (override) CBORFrameOf(Text) / TryCBORAsJSON(Frame, out JSON, out Error) / IsCBORSubprotocol(Subprotocol)

        /// <summary>
        /// The request of a connection test as the frame of a connection that
        /// agreed on CBOR: the same array, with nothing in its payload.
        /// </summary>
        public override Byte[] CBORFrameOf(String Text)

            => OCPPCommon.WebSockets.OCPP_CBORFrame.Join(
                   JArray.Parse(Text),
                   org.GraphDefined.Vanaheimr.MetrologicalCBOR.CBORValue.FromMap(
                       Array.Empty<KeyValuePair<org.GraphDefined.Vanaheimr.MetrologicalCBOR.CBORValue, org.GraphDefined.Vanaheimr.MetrologicalCBOR.CBORValue>>()
                   )
               ).ToByteArray();

        /// <summary>
        /// What the given CBOR frame of OCPP stands for, as the JSON array.
        /// </summary>
        public override Boolean TryCBORAsJSON(Byte[]                                                     Frame,
                                                 [System.Diagnostics.CodeAnalysis.NotNullWhen(true)]  out Newtonsoft.Json.Linq.JArray?  JSON,
                                                 [System.Diagnostics.CodeAnalysis.NotNullWhen(false)] out String?                       Error)

            => OCPPCommon.WebSockets.OCPP_CBORFrame.TryAsJSON(Frame, out JSON, out Error);

        /// <summary>
        /// Whether the given subprotocol is OCPP as CBOR.
        /// </summary>
        public override Boolean IsCBORSubprotocol(String? Subprotocol)

            => OCPPCommon.WebSockets.OCPPSubprotocols.IsCBOR(Subprotocol);

        #endregion

        #region (override) SshSubsystem / ConnectOverSSH(Connection, Node, Login, SshConnection, CancellationToken)

        /// <summary>
        /// OCPP goes over the SSH subsystem of the white paper "OCPP-over-SSH".
        /// </summary>
        public override String? SshSubsystem

            => OCPPCommon.SSH.OCPPSshServer.OCPPSubsystem;

        /// <summary>
        /// Open the given connection over SSH by the OCPP node of its version,
        /// named as over a WebSocket - see ConnectOverWebSocket.
        /// </summary>
        public override async Task<(IWWCPClient? Client, Boolean IsConnected, Exception? Error)>

            ConnectOverSSH(ConnectionEntry                                          Connection,
                           AWWCPNetworkingNode                                      Node,
                           org.GraphDefined.Vanaheimr.Hermod.SSH.Client.SSHClientOptions  Login,
                           Func<CancellationToken, ValueTask<org.GraphDefined.Vanaheimr.Hermod.SSH.Client.SSHClient>>?  SshConnection,
                           CancellationToken                                        CancellationToken)

        {

            var result = await ReconnectingNodeOf(Connection.OCPPVersion).ConnectOCPPClient(
                                   RemoteURL:                 Connection.URL,
                                   NextHopNetworkingNodeId:   WWCPNode.NextHopOf(Connection),
                                   RoutingNetworkingNodeIds:  WWCPNode.CSMSNamesOf(Connection),
                                   Ssh:                       Login,
                                   SshConnection:             SshConnection,
                                   Subprotocols:              SubProtocolsOf(Connection),
                                   DNSClient:                 WWCPNode.NameResolver,
                                   PingEvery:                 WWCPNode.SshPingEvery,
                                   CancellationToken:         CancellationToken
                               );

            return (result.Client, result.IsConnected, result.Error);

        }

        #endregion

        #region (override) ProbationRules(Probation, Action, Payload)

        /// <summary>
        /// While a learned key pin is on probation, nothing but a pin set of
        /// OCPP is executed - see KeyPinGate.
        /// </summary>
        public override String? ProbationRules(Probation                      Probation,
                                                  String                         Action,
                                                  Newtonsoft.Json.Linq.JObject?  Payload)

            => KeyPinGate.Rules(Probation, Action, Payload, $"{WWCPNode.NodeNoun}");

        #endregion

        #region (override) ConnectOverWebSocket(Connection, Basic, Validator, Certificates, TOTP, TOTPLogin, CancellationToken)

        /// <summary>
        /// Open the WebSocket of the given connection, by the OCPP node of
        /// its version: under a name of its own, and the primary under the
        /// name of the CSMS as well - see NextHopOf and CSMSNamesOf.
        /// </summary>
        /// <remarks>
        /// What every node that connects says is said here. A node that has more
        /// to say of its lines - the networking mode, how often it pings, how
        /// long it waits, which versions of TLS it speaks - opens it itself.
        /// </remarks>
        /// <param name="Connection">The connection.</param>
        /// <param name="Basic">The password it signs in with, where it has one.</param>
        /// <param name="Validator">How the server is believed: by its key pins, by its CA, or not asked where there is no TLS.</param>
        /// <param name="Certificates">The client certificate it holds up, with its chain, where it has one.</param>
        /// <param name="TOTP">The one-time password it signs in with, where it has one.</param>
        /// <param name="TOTPLogin">The login the one-time password is sent under.</param>
        /// <param name="CancellationToken">Ends the attempt.</param>
        public override Task<HTTPResponse> ConnectOverWebSocket(ConnectionEntry                                                 Connection,
                                                                  IHTTPAuthentication?                                            Basic,
                                                                  RemoteTLSServerCertificateValidationHandler<IWebSocketClient>?  Validator,
                                                                  X509Certificate2[]?                                             Certificates,
                                                                  TOTPConfig?                                                     TOTP,
                                                                  String?                                                         TOTPLogin,
                                                                  CancellationToken                                               CancellationToken)

            => ReconnectingNodeOf(Connection.OCPPVersion).ConnectOCPPWebSocketClient(
                   RemoteURL:                   Connection.URL,
                   NetworkingMode:              WWCPNode.NetworkingModeOf(Connection),
                   NextHopNetworkingNodeId:     WWCPNode.NextHopOf(Connection),
                   RoutingNetworkingNodeIds:    WWCPNode.CSMSNamesOf(Connection),
                   SecWebSocketProtocols:       SubProtocolsOf(Connection),
                   HTTPAuthentication:          Basic,
                   RemoteCertificateValidator:  Validator,
                   ClientCertificates:          WWCPNode.CertificateShownAlone(Certificates),
                   ClientCertificateChain:      WWCPNode.CertificateWithItsChain(Certificates),
                   TOTPConfig:                  TOTP,
                   TOTPLogin:                   TOTPLogin,
                   WebSocketOver:               Connection.HTTPVersion,
                   DNSClient:                   WWCPNode.NameResolver,
                   CancellationToken:           CancellationToken
               );

        #endregion

        #region (override) ConnectingNodes / ConnectingNodeOrNoneOf(Connection)

        /// <summary>
        /// The OCPP nodes this one connects with.
        /// </summary>
        public override IEnumerable<AWWCPNetworkingNode> ConnectingNodes

            => Nodes;

        /// <summary>
        /// The OCPP node that makes the given connection: the one of its version.
        /// </summary>
        public override AWWCPNetworkingNode? ConnectingNodeOrNoneOf(ConnectionEntry Connection)

            => NodeOrNoneOf(Connection.OCPPVersion);

        #endregion

        #region (private) ReconnectingNodeOf(Version)

        /// <summary>
        /// The OCPP node that speaks the given version, which connects
        /// again after a connection dropped, and until it answers at all -
        /// as what is said of a connection then promises: "it comes back by
        /// itself". A kind that gave its nodes a policy of its own keeps it:
        /// a charging station, where its nodes are made.
        /// </summary>
        private OCPPCommon.NetworkingNode.AOCPPNetworkingNode ReconnectingNodeOf(OCPPVersion Version)
        {

            var node = NodeOf(Version);

            node.ReconnectPolicy ??= new WebSocketClientReconnectPolicy();

            return node;

        }

        #endregion

        #region (protected) NodeOf(Version) / NodeOrNoneOf(Version)

        /// <summary>
        /// The OCPP node that speaks the given version.
        /// </summary>
        public OCPPCommon.NetworkingNode.AOCPPNetworkingNode NodeOf(OCPPVersion Version)

            => NodeOrNoneOf(Version)
                   ?? throw new InvalidOperationException($"This {WWCPNode.NodeNoun} does not speak {ConnectionEntry.AsText(Version)}.");

        /// <summary>
        /// The OCPP node that speaks the given version, or none where this
        /// node does not speak it.
        /// </summary>
        public OCPPCommon.NetworkingNode.AOCPPNetworkingNode? NodeOrNoneOf(OCPPVersion Version)

            => Version == OCPPVersion.OCPP1_6
                   ? Node16
                   : Node21;

        #endregion

        #region (override) SetSignatureFormatsOf(Connection, Client) / SignatureFormatsOf(Connection)

        /// <summary>
        /// Which signatures the messages over the given client get, said to
        /// the OCPP node of the connection's version.
        /// </summary>
        public override void SetSignatureFormatsOf(ConnectionEntry  Connection,
                                                      IWWCPClient      Client)
        {
            if (Connection.OCPPVersion == OCPPVersion.OCPP1_6)
                Node16!.OCPP.SetSignatureFormats(Client, Connection.SignatureFormats);
            else
                Node21.OCPP.SetSignatureFormats(Client, Connection.SignatureFormats);
        }

        /// <summary>
        /// Which signatures the OCPP node of this station writes for the given
        /// connection now - or null, where its signature policy decides.
        /// </summary>
        public override cloud.charging.open.protocols.WWCP.SignatureFormats? SignatureFormatsOf(ConnectionEntry Connection)

            => Connection.OCPPVersion == OCPPVersion.OCPP1_6
                   ? Node16!.OCPP.SignatureFormatsFor(WWCPNode.NextHopOf(Connection))
                   : Node21.OCPP.SignatureFormatsFor(WWCPNode.NextHopOf(Connection));

        #endregion

        #region (protected) ConnectAgain(Old16, Old21, Because)

        /// <summary>
        /// Hang up what the replaced OCPP nodes were connected to and connect to it
        /// again, through the nodes that replaced them.
        /// </summary>
        /// <param name="Old16">The OCPP 1.6 node replaced.</param>
        /// <param name="Old21">The OCPP 2.1 node replaced.</param>
        /// <param name="Because">Why, as a sentence without its full stop.</param>
        public Task ConnectAgain(OCPPv1_6.NetworkingNode.AOCPPNetworkingNode?  Old16,
                                 OCPPv2_1.NetworkingNode.AOCPPNetworkingNode?  Old21,
                                 String                                        Because)

            => WWCPNode.ConnectAgain([ Old16, Old21 ], Because);

        #endregion

        #region (virtual) SSHClientControllersOf(Node) / AddComponentTo(Node, Component) / RemoveComponentFrom(Node, Name, Instance)

        /// <summary>
        /// The SSHClientControllers the device model of the given node has.
        /// </summary>
        public virtual IEnumerable<OCPPv2_1.SSHClientController> SSHClientControllersOf(OCPPv2_1.NetworkingNode.AOCPPNetworkingNode Node)

            => [];

        /// <summary>
        /// Give the device model of the given node a component.
        /// </summary>
        public virtual void AddComponentTo(OCPPv2_1.NetworkingNode.AOCPPNetworkingNode  Node,
                                              OCPPv2_1.ComponentConfig                     Component)
        { }

        /// <summary>
        /// Take a component from the device model of the given node.
        /// </summary>
        public virtual void RemoveComponentFrom(OCPPv2_1.NetworkingNode.AOCPPNetworkingNode  Node,
                                                   String                                       Name,
                                                   String?                                      Instance)
        { }

        #endregion

        #region (virtual) AnswerCustomTriggersOf(Node, Answer)

        /// <summary>
        /// Have the given node answer a TriggerMessage for a custom trigger
        /// with what is given.
        /// </summary>
        public virtual void AnswerCustomTriggersOf(OCPPv2_1.NetworkingNode.AOCPPNetworkingNode                                    Node,
                                                      Func<OCPPv2_1.CSMS.TriggerMessageRequest, Task<OCPPv2_1.CS.TriggerMessageResponse?>>  Answer)
        { }

        #endregion

    }

}
