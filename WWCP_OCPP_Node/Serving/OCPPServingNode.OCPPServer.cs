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

using System.Net.Sockets;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography.X509Certificates;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;
using org.GraphDefined.Vanaheimr.Hermod.SSH;

using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Certificates;
using cloud.charging.open.protocols.WWCP.Node.Logging;
using cloud.charging.open.protocols.WWCP.Node.SecureShell;
using cloud.charging.open.protocols.OCPP.SSH;

using cloud.charging.open.protocols.WWCP.Node.Connections;
using cloud.charging.open.protocols.OCPP.Node.Serving;
using cloud.charging.open.protocols.WWCP.Node.Logins;
using cloud.charging.open.protocols.WWCP.Node.Serving;
using cloud.charging.open.protocols.WWCP.Node.Configuration;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.WebSockets;
using cloud.charging.open.protocols.WWCP.SSH;

using OCPPWebSockets = cloud.charging.open.protocols.OCPP.WebSockets;
using OCPPVersion    = cloud.charging.open.protocols.WWCP.Node.Connections.OCPPVersion;
using CommonOCPPNode = cloud.charging.open.protocols.OCPP.NetworkingNode.AOCPPNetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// The HTTP WebSocket server the charging stations below this node - a
    /// local controller or a gateway - connect to: its socket, the certificate
    /// it presents, who it lets in and what it says about them.
    /// </summary>
    /// <remarks>
    /// <b>A second server and not a second path on the first one.</b> The web
    /// interface and this one face different networks, present different
    /// certificates and let in different callers - a person with a password and
    /// a machine with one. One socket would have made one set of rules out of
    /// two, and the looser of the two would have won.
    ///
    /// <b>What changes while running and what waits for a restart.</b> The
    /// certificate, the accepted chains, the charging station logins and the
    /// logging switches are read afresh whenever they are needed, so a change
    /// to them is in effect by the time the page has reloaded. The socket - the
    /// interface, the port, the OCPP versions offered, the TLS versions, and
    /// whether a client certificate is asked for - is decided when the server
    /// is built, and changing it waits for the next start. Which of the two a
    /// change was is reported back rather than left to be discovered.
    ///
    /// <b>And the CSMS, where it is the one that connects.</b> A CSMS this node
    /// cannot connect to connects to the node, on this same port: written down as a
    /// connection the other end makes, let in under the name its URL ends with
    /// by the credentials it names - and from then on the line up of this
    /// node, not a charging station of it. See
    /// <see cref="OCPPStationServer"/> and <see cref="StationSignIns"/>.
    ///
    /// <b>And over SSH, where somebody switches it on.</b> The charging
    /// stations may speak OCPP over the SSH server of this node as well,
    /// as the subsystem "ocpp@open.charging.cloud", signing in with an SSH key
    /// of their own - see <see cref="WebSocketServerSSH"/> and
    /// <see cref="LoginSSHSignIns"/>. That is served while the station
    /// server is, and switched on and off without a restart. The subsystem is
    /// the commissioning tools' as well, where an account signs in - see
    /// OCPPServingNode.Commissioning.cs.
    ///
    /// <b>Moved here from the LocalController library</b>, as the connecting
    /// moved into WWCP_Node before it, so that a gateway has the same
    /// server, stores, sections and pages as a local controller - see
    /// OCPPServingNode.cs for what a kind still says of its own.
    /// </remarks>
    public abstract partial class OCPPServingNode
    {

        #region Data

        /// <summary>
        /// What the charging station server is configured as, with every field
        /// filled in.
        /// </summary>
        /// <remarks>
        /// Started at the defaults rather than left to the constructor: these
        /// are filled in by <see cref="BuildOCPPServer"/>, which the
        /// constructor calls, and a controller read before that has happened
        /// should say "switched off" rather than throw.
        /// </remarks>
        protected WebSocketServerConfiguration                    ocppServerSettings  = new WebSocketServerConfiguration().Effective();

        /// <summary>
        /// What it was configured as when it was built, to tell a change that
        /// is in effect from one that is waiting for a restart.
        /// </summary>
        private WebSocketServerConfiguration                    ocppServerAsBuilt   = new WebSocketServerConfiguration().Effective();

        /// <summary>
        /// The station port: a message server of OCPP with a networking node
        /// per version - or null where this node was built without one.
        /// </summary>
        private OCPPStationServer?                              stationServer;

        /// <summary>
        /// The listener of the node's certificate store the station port is:
        /// what it presents is a TLS server identity told "ocpp", or the
        /// carrier of the server key of "ocpp".
        /// </summary>
        public const String StationListener = "ocpp";

        /// <summary>
        /// Where a connection keeps which charging station this controller let
        /// in on it.
        /// </summary>
        /// <remarks>
        /// Kept by this controller rather than read from the connection's
        /// Login. The server leaves the checking to <see cref="StationSignIns"/>,
        /// and Hermod sets a Login only where it authenticated the upgrade
        /// itself - so to Hermod every one of these connections is anonymous,
        /// and the log said "'?' is connected" of a station it had just let in.
        /// </remarks>
        protected const String StationIdKey = "webSocketServer.chargingStation";

        /// <summary>
        /// What the door of the station port calls the port, who comes to it
        /// and the ways a client authenticates there - OCPP's security
        /// profiles - in the log and in a refusal.
        /// </summary>
        public static readonly WebSocketSignInWords StationWords = new () {
                                                                       Port            = "the station port",
                                                                       Who             = "A charging station or a back end",
                                                                       PinnedLogin     = "the charging station",
                                                                       Realm           = "OCPP",
                                                                       Tags            = [ "ocpp", "station" ],
                                                                       InboundTags     = [ "ocpp", "csms" ],
                                                                       Authentication  = authentication => $"security profile {authentication.SecurityProfile()}"
                                                                   };

        /// <summary>
        /// What OCPP-over-SSH is called in what the SSH server says: who, the
        /// SSH page, the log.
        /// </summary>
        public const String OCPPOverSSHLabel = "OCPP";

        #endregion

        #region (protected) What the station port is now

        /// <summary>
        /// The server of the station port that listens, of the node of OCPP 2.1,
        /// which hands a WebSocket of OCPP 1.6 to <see cref="ocppWebSocketServer16"/>
        /// - or null where there is none.
        /// </summary>
        protected OCPPWebSockets.OCPPWebSocketServer?  ocppWebSocketServer
            => stationServer?.ServerOf(StationPortVersion21) as OCPPWebSockets.OCPPWebSocketServer;

        /// <summary>
        /// The server of the node of OCPP 1.6 behind the station port: it has
        /// no port of its own, and is handed the WebSockets that ask for OCPP
        /// 1.6 by the server that listens - or null, where OCPP 1.6 is not
        /// offered or this node does not speak it.
        /// </summary>
        protected OCPPWebSockets.OCPPWebSocketServer?  ocppWebSocketServer16
            => stationServer?.ServerOf(StationPortVersion16) as OCPPWebSockets.OCPPWebSocketServer;

        /// <summary>
        /// Whether the station port speaks TLS, decided once when it started.
        /// </summary>
        /// <remarks>
        /// Once, and not per connection, although the certificate is chosen per
        /// connection: a port either encrypts or it does not, and a certificate
        /// uploaded while the server runs must not turn half the charging
        /// stations on a site into TLS clients and leave the other half plain.
        /// So a first certificate is a restart, and every one after it is not.
        /// </remarks>
        protected Boolean  ocppServerTLS
            => stationServer?.TLS == true;

        /// <summary>
        /// Whether the station port listens.
        /// </summary>
        protected Boolean  ocppServerStarted
            => stationServer?.Running == true;

        /// <summary>
        /// The server of OCPP-over-SSH of the node of OCPP 2.1.
        /// </summary>
        protected OCPPSshServer?  ocppSshServer
            => stationServer?.SshServerOf(StationPortVersion21) as OCPPSshServer;

        /// <summary>
        /// The server of OCPP 1.6 over SSH, beside the one of OCPP 2.1 on the
        /// same subsystem: a station is handed to the one of the version its
        /// HELLO chose - or null, where there is none.
        /// </summary>
        protected OCPPSshServer?  ocppSshServer16
            => stationServer?.SshServerOf(StationPortVersion16) as OCPPSshServer;

        /// <summary>
        /// Whether OCPP-over-SSH is served right now.
        /// </summary>
        protected Boolean  ocppOverSSHServed
            => stationServer?.OverSSHServed == true;

        #endregion

        #region Properties

        /// <summary>
        /// The station port: a message server of OCPP, or null where this node
        /// was built without one.
        /// </summary>
        public OCPPStationServer?       StationPort
            => stationServer;

        /// <summary>
        /// What the station port presents to the charging stations, out of the
        /// node's certificate store: the listener "ocpp" - see
        /// <see cref="StationListener"/> - which keeps serving the last
        /// certificate it showed where nothing is valid, rather than lock every
        /// station out.
        /// </summary>
        public ListenerCertificate      StationCertificate
            => stationServer?.ServerCertificate!;

        /// <summary>
        /// Which chains a charging station's own certificate may lead to.
        /// </summary>
        public ClientTrustStore         ClientTrust
            => stationServer?.ClientTrust!;

        /// <summary>
        /// Which charging stations may sign in, and with what.
        /// </summary>
        public WebSocketLogins          WebSocketLogins
            => stationServer?.Logins!;

        /// <summary>
        /// Who comes in at the station port: the sign-in checks of its door,
        /// for a charging station and a back end that connects alike.
        /// </summary>
        public WebSocketSignIns         StationSignIns
            => stationServer?.SignIns!;

        /// <summary>
        /// The server itself, or null when this controller was built without
        /// one.
        /// </summary>
        public OCPPWebSockets.OCPPWebSocketServer?  StationServer
            => ocppWebSocketServer;

        /// <summary>
        /// The servers behind the station port: the one that listens, and the
        /// one of OCPP 1.6 it hands WebSockets to, where there is one.
        /// </summary>
        public IEnumerable<OCPPWebSockets.OCPPWebSocketServer>  StationServers
        {
            get
            {

                if (ocppWebSocketServer   is { } server)
                    yield return server;

                if (ocppWebSocketServer16 is { } server16)
                    yield return server16;

            }
        }

        /// <summary>
        /// The OCPP security profiles the station port allows: how a client
        /// may authenticate at it, in OCPP's words.
        /// </summary>
        public IReadOnlyList<Byte> OCPPSecurityProfiles

            => ClientAuthenticationProfiles.SecurityProfiles(
                   ocppServerSettings.ClientAuthentication ?? WebSocketServerConfiguration.DefaultClientAuthentication
               );

        /// <summary>
        /// What the charging station server is configured as.
        /// </summary>
        public WebSocketServerConfiguration  OCPPServerSettings
            => ocppServerSettings;

        /// <summary>
        /// Whether this local controller is meant to listen for charging
        /// stations at all.
        /// </summary>
        public Boolean OCPPServerEnabled
            => ocppServerSettings.Enabled == true;

        /// <summary>
        /// Why the station port takes no WebSockets over HTTP/3 although the
        /// file says it shall, where that is known before it is tried.
        /// </summary>
        public const String NoHTTP3WithoutTLS = "HTTP/3 is QUIC, which is TLS always, and the charging station port is unencrypted: " +
                                                "it needs a server certificate, and HTTP authentication over TLS or a TLS client certificate " +
                                                "as a way a client may authenticate (security profile 2 or 3).";

        /// <summary>
        /// Whether it is listening right now.
        /// </summary>
        public Boolean OCPPServerRunning
            => ocppServerStarted;

        /// <summary>
        /// Whether the charging stations are talking to it over TLS.
        /// </summary>
        public Boolean OCPPServerTLS
            => ocppServerTLS;

        /// <summary>
        /// The key pin a charging station pins to reach this controller: the
        /// one of the key presented at the next handshake - or null where the
        /// station port is not encrypted, or nothing is presented.
        /// </summary>
        public KeyPin? OCPPServerKeyPin
            => ocppServerTLS
                   ? StationCertificate.Entry?.KeyPin
                   : null;

        /// <summary>
        /// The key pin of the announced next server key of the station port, to
        /// be handed to the charging stations before the switch - or null where
        /// none was announced.
        /// </summary>
        public KeyPin? OCPPServerNextKeyPin
        {
            get
            {
                Certificates.GetCurrentAndNextKey(StationListener, out var next);
                return next?.KeyPin;
            }
        }

        /// <summary>
        /// Whether the station port has anything to present: an identity of the
        /// store for "ocpp" - or for every listener - or the carrier of a
        /// server key of it.
        /// </summary>
        public Boolean OCPPServerHasCertificate
            => StationCertificate?.Choose() is not null;

        /// <summary>
        /// Where the charging stations are told to connect.
        /// </summary>
        public String OCPPServerURL

            => $"{(ocppServerTLS ? "wss" : "ws")}://" +
               $"{(ocppServerSettings.ReachableAs is { Count: > 0 } names ? names[0] : ocppServerSettings.Address?.ToString() ?? "0.0.0.0")}:" +
               $"{ocppServerSettings.TCPPort ?? WebSocketServerConfiguration.DefaultTCPPort}";

        /// <summary>
        /// The server of OCPP-over-SSH, or null when this controller was built
        /// without a station server.
        /// </summary>
        public OCPPSshServer?  StationSSHServer
            => ocppSshServer;

        /// <summary>
        /// Whether the charging stations may connect over SSH right now: the
        /// station server is running, OCPP-over-SSH is switched on, and the
        /// node's SSH server serves it.
        /// </summary>
        public Boolean OCPPOverSSHServed
            => ocppOverSSHServed;

        /// <summary>
        /// Where the charging stations are told to connect over SSH - the SSH
        /// server's port under the name the stations know this controller by,
        /// or where the SSH server listens where no name is given - or null
        /// where there is no SSH server.
        /// </summary>
        /// <remarks>
        /// Not the station server's address: the SSH server listens where the
        /// web interface does, the loopback unless --any says otherwise, and a
        /// station server on every address would otherwise send the stations
        /// to an "ssh://0.0.0.0" nothing answers them on.
        /// </remarks>
        public String? OCPPServerSSHURL

            => SSHURL is String sshURL && SSHPort is IPPort sshPort
                   ? ocppServerSettings.ReachableAs is { Count: > 0 } names
                         ? $"ssh://{names[0]}:{sshPort}"
                         : sshURL
                   : null;

        #endregion


        #region (protected) BuildOCPPServer(Configuration)

        /// <summary>
        /// The station port - its stores, its door, a server per version of
        /// OCPP - and commissioning over SSH. Nothing listens yet.
        /// </summary>
        /// <remarks>
        /// Everything lives beside the configuration file rather than beside
        /// the process: a controller pointed at another configuration is a
        /// different controller, and it should not inherit the keys and the
        /// charging stations of the one whose directory the process happens to
        /// sit in.
        /// </remarks>
        protected void BuildOCPPServer(WebSocketServerConfiguration?  Configuration,
                                       CommissioningConfiguration?    Commissioning   = null)
        {

            // Every kind builds its server once its OCPP nodes exist, which is
            // what the OCPP log needs of them.
            WatchOCPPMessages();

            ocppServerSettings  = (Configuration ?? new WebSocketServerConfiguration()).Effective();
            ocppServerAsBuilt   = ocppServerSettings;

            // Every switch, from wherever it was asked for - the node's page,
            // its JSON API, the command line, OCPP - told to the kind of node:
            // a local controller tells its CSMS.
            Certificates.OnServerKeySwitched += (listener, before, after) => {
                if (listener == StationListener)
                    ServerKeySwitched(before, after);
            };

            #region The station port: its stores, its door, a server per version

            // Kept by the node, and started by the kind - not with the node.
            stationServer = AddInboundServer(
                                new OCPPStationServer(
                                    this,
                                    StationProtocol(ocppServerSettings),
                                    new MessageServerSetup(
                                        Configuration:          ToMessageServerConfiguration(Configuration ?? new WebSocketServerConfiguration()),
                                        DefaultTCPPort:         WebSocketServerConfiguration.DefaultTCPPort,
                                        Listener:               StationListener,
                                        LoginNoun:              "charging station",
                                        Words:                  StationWords,
                                        LogTags:                [ "ocpp", "station" ],
                                        SectionName:            WebSocketServerConfiguration.SectionName,
                                        SubDirectory:           null,
                                        DefaultSubprotocols:    WebSocketServerConfiguration.DefaultSubprotocols,
                                        DefaultMaxConnections:  WebSocketServerConfiguration.DefaultMaxConnections,
                                        DefaultPingEvery:       WebSocketServerConfiguration.DefaultPingEvery,
                                        ServiceType:            StationPortServiceType,
                                        ServiceTypeOverSSH:     StationPortOverSSHServiceType,
                                        Port:                   StationServerPort
                                    )
                                ),
                                StartsWithTheNode: false
                            );

            // A target names peers: asked of the connections, which are built
            // beside these logins and change while this node runs.
            WebSocketLogins.KnownPeerIds = () => Connections?.Peers.Select(peer => peer.Id) ?? [];

            #endregion

            // The SSH tunnels of the stations, handed on by the server that
            // listens - see OCPPServingNode.SSHTunnels.cs.
            BuildSSHTunnelServer(ocppServerSettings);

            #region Commissioning over SSH, on the same subsystem

            // Built here as well, and served or not while running - see
            // OCPPServingNode.Commissioning.cs. The section is every kind's:
            // read here where the kind did not read it itself, and wrong, it
            // stops the node, as a wrong station port section does.
            if (Commissioning is null &&
                !CommissioningConfiguration.TryParseSectionOf(ConfigurationDocument, out Commissioning, out var commissioningProblem))
            {
                throw new InvalidOperationException($"'{ConfigFile.Path}': {commissioningProblem} Repair or remove '{ConfigFile.Path}' and start again.");
            }

            this.Commissioning = Commissioning ?? new CommissioningConfiguration();

            AttachCommissioning();

            #endregion

            // Whether what is not for this node is passed on at all: every
            // kind's, read here as the commissioning section is.
            ReadForwarding();

        }

        #endregion


        #region (private) StationProtocol(Settings) / AttachStationServer(Version, Settings) / AttachStationSshServer(Version)

        /// <summary>
        /// The version of OCPP the node of OCPP 2.1 serves, as the station port
        /// labels it - and with it OCPP 2.0.1 and OCPP 2.1 as CBOR.
        /// </summary>
        internal const String StationPortVersion21 = "2.1";

        /// <summary>
        /// The version of OCPP the node of OCPP 1.6 serves, as JSON and as CBOR.
        /// </summary>
        internal const String StationPortVersion16 = "1.6";

        /// <summary>
        /// OCPP, as the station port serves it: a networking node per version,
        /// the one of OCPP 2.1 first, which listens and hands a WebSocket of
        /// OCPP 1.6 to the one of OCPP 1.6 - where the port offers OCPP 1.6, over
        /// a WebSocket or over SSH, and this node speaks it.
        /// </summary>
        private MessageServerProtocol StationProtocol(WebSocketServerConfiguration Settings)
        {

            var subprotocols     = Settings.Subprotocols      ?? WebSocketServerConfiguration.DefaultSubprotocols;
            var sshSubprotocols  = Settings.SSH?.Subprotocols ?? subprotocols;
            var offers16         = subprotocols.Any(IsOCPP16) || sshSubprotocols.Any(IsOCPP16);

            if (offers16 && Node16 is null)
                Log.Warning(
                    $"The station port is to offer {String.Join(" and ", subprotocols.Concat(sshSubprotocols).Where(IsOCPP16).Distinct())}, and this {NodeNoun} does not speak OCPP 1.6: " +
                     "a charging station asking for it is turned away.",
                    "ocpp", "station"
                );

            return new MessageServerProtocol(

                       Name:                   OCPPOverSSHLabel,
                       Use:                    ConnectionUse.OCPP,
                       Versions:               offers16 && Node16 is not null
                                                   ? [ StationPortVersion21, StationPortVersion16 ]
                                                   : [ StationPortVersion21 ],

                       // In the order the section names them, which is the order
                       // they are offered in.
                       SubprotocolsOf:         version => (ocppServerAsBuilt.Subprotocols ?? WebSocketServerConfiguration.DefaultSubprotocols).
                                                              Where(subprotocol => IsOCPP16(subprotocol) == (version == StationPortVersion16)),

                       // OCPP connects by its own connecting - see OCPPStationServer.
                       Offer:                  connection => [],
                       SshSubsystem:           OCPPSshServer.OCPPSubsystem,
                       NetworkingNode:         () => Node21,
                       AttachWebSocketServer:  AttachStationServer,
                       AttachSshServer:        AttachStationSshServer,
                       NetworkingNodeOf:       version => version == StationPortVersion16 && Node16 is { } node16
                                                              ? (AWWCPNetworkingNode) node16
                                                              : Node21,

                       // What each action needs of a login, and the rights
                       // profiles OCPP brings (Node-Connections-Concept.md, 3.4).
                       Actions:                OCPPActionPermissions.All,
                       Presets:                OCPPActionPermissions.Presets

                   );

        }

        /// <summary>
        /// The OCPP node of the given version of the station port.
        /// </summary>
        private CommonOCPPNode StationNodeOf(String Version)

            => Version == StationPortVersion16 && Node16 is { } node16
                   ? (CommonOCPPNode) node16
                   : Node21;

        /// <summary>
        /// A server of the station port, attached to the node of its version:
        /// the one of OCPP 2.1 listens, the one of OCPP 1.6 is handed the
        /// WebSockets that ask for it. Nothing listens yet.
        /// </summary>
        /// <remarks>
        /// Who comes in is decided at the door of the port - see StationSignIns -
        /// for a charging station and a back end alike: the built-in check is
        /// off, because a station on security profile 3 authenticates with its
        /// certificate and has no password to send. A client is asked for a
        /// certificate, not made to send one: whether none is acceptable is
        /// decided in the validator, which knows which profiles are allowed.
        /// </remarks>
        private WWCPWebSocketServer AttachStationServer(String                          Version,
                                                        MessageWebSocketServerSettings  Settings)
        {

            var server = StationNodeOf(Version).AttachWebSocketServer(

                             HTTPServiceName:             Settings.HTTPServiceName,
                             IPAddress:                   Settings.Address,
                             TCPPort:                     Settings.TCPPort,
                             Description:                 I18NString.Create(Version == StationPortVersion16
                                                                                ? $"The charging stations of OCPP 1.6 of this {NodeNoun}"
                                                                                : $"The charging stations of this {NodeNoun}"),

                             RequireAuthentication:       false,
                             SecWebSocketProtocols:       Settings.SecWebSocketProtocols,
                             DisableWebSocketPings:       false,
                             WebSocketPingEvery:          Settings.PingEvery,

                             ClientCertificateValidator:  Settings.ClientCertificateValidator,
                             AllowedTLSProtocols:         Settings.MinimumTLSVersion,
                             ClientCertificateRequired:   Settings.ClientCertificateRequired,
                             CheckCertificateRevocation:  Settings.CheckCertificateRevocation,

                             MaxClientConnections:        Settings.MaxConnections,

                             AutoStart:                   false

                         );

            WireOCPPServerLogging(server);
            FollowStationsSeen(server);
            AttachLoginGates(Version);

            return server;

        }

        /// <summary>
        /// A server of OCPP-over-SSH of the station port, attached to the node of
        /// its version; served or not while running. One subsystem for every
        /// version, as one port: a station is handed by the version its HELLO
        /// chose to the node that speaks it.
        /// </summary>
        private WWCPSshServer AttachStationSshServer(String Version)
        {

            var settings         = ocppServerAsBuilt;
            var sshSubprotocols  = settings.SSH?.Subprotocols ?? settings.Subprotocols ?? WebSocketServerConfiguration.DefaultSubprotocols;

            var server = StationNodeOf(Version).AttachOCPPSshSubsystem(
                             Subsystem:       OCPPSshServer.OCPPSubsystem,
                             Subprotocols:    sshSubprotocols.Where(subprotocol => IsOCPP16(subprotocol) == (Version == StationPortVersion16)).ToArray(),
                             MaxMessageSize:  settings.SSH?.MaxMessageSize ?? WebSocketServerSSH.DefaultMaxMessageSize,
                             PingEvery:       settings.SSH?.PingEvery      ?? WebSocketServerSSH.DefaultPingEvery
                         );

            WireOCPPOverSSHLogging(server);
            FollowStationsSeen(server);
            AttachLoginGates(Version);

            return server;

        }

        #endregion

        #region (internal static) ToMessageServerConfiguration(Configuration)

        /// <summary>
        /// The section of the station port as every server others connect to
        /// reads it: the same fields, written the same way.
        /// </summary>
        /// <param name="Configuration">The section, as OCPP reads it.</param>
        internal static MessageServerConfiguration ToMessageServerConfiguration(WebSocketServerConfiguration Configuration)

            => MessageServerConfiguration.TryParse(Configuration.ToJSON(),
                                                   WebSocketServerConfiguration.SectionName,
                                                   out var configuration,
                                                   out var error,
                                                   WebSocketServerConfiguration.KnownSubprotocols)
                   ? configuration
                   : throw new InvalidOperationException($"The section '{WebSocketServerConfiguration.SectionName}' as OCPP read it is not one of a server others connect to: {error}");

        #endregion

        #region (protected) ServeOCPPByTheNewNodes(Old16, Old21)

        /// <summary>
        /// After the kind built its OCPP nodes anew: the servers of the station
        /// port are let go of on the old nodes, and built again on the new
        /// ones - listening again where they listened. Whoever was connected
        /// connects again, and is told again what it is told on connecting.
        /// </summary>
        /// <remarks>
        /// A server is attached to a node when it is built, and a node rebuilt
        /// keeps nothing of it: the new node would otherwise answer none of the
        /// WebSockets the old one's server takes. Built as it was built at the
        /// start, so that what waits for a restart goes on waiting. The servers
        /// of OCPP-over-SSH - the stations' and the commissioning tools' - are
        /// built again on the new nodes as well, and the subsystem put on anew:
        /// whoever was connected over SSH connects again.
        /// </remarks>
        /// <param name="Old16">The node of OCPP 1.6 before, where there was one.</param>
        /// <param name="Old21">The node of OCPP 2.1 before.</param>
        protected async Task ServeOCPPByTheNewNodes(OCPPv1_6.NetworkingNode.AOCPPNetworkingNode?  Old16,
                                                    OCPPv2_1.NetworkingNode.AOCPPNetworkingNode   Old21)
        {

            AttachCommissioning();

            // The servers of the station port, detached from the nodes they
            // were attached to - which unwire them - and attached to the new.
            if (stationServer is not null)
            {

                await stationServer.ReplaceNetworkingNodes($"the OCPP nodes of this {NodeNoun} were built anew");

                // The SSH tunnels, handed on by the new server that listens.
                BuildSSHTunnelServer(ocppServerAsBuilt);

            }

            if (ocppSubsystem is not null && ServeTheOCPPSubsystem(Anew: true) is String problem)
                Log.Critical($"OCPP-over-SSH could not be served by the rebuilt OCPP nodes: {problem}", "ocpp", "ssh");

        }

        #endregion

        #region (protected) StartOCPPServer() / StopOCPPServer()

        /// <summary>
        /// Start listening for charging stations, when this controller is
        /// meant to - see <see cref="InboundServer"/> for what that is: the TLS
        /// of the port decided, the chain it presents tried, HTTP/3 where asked
        /// and encrypted, OCPP-over-SSH, DNS-SD, the back ends that connect,
        /// and the accepted chains looked at, now and every day after.
        /// </summary>
        protected async Task StartOCPPServer()
        {

            if (stationServer is null || ocppServerStarted || !OCPPServerEnabled)
                return;

            await stationServer.StartNow();

        }

        /// <summary>
        /// Stop listening for charging stations: whoever is in is let go of,
        /// over a WebSocket and over SSH.
        /// </summary>
        protected async Task StopOCPPServer()
        {

            if (stationServer is null || !ocppServerStarted)
                return;

            await stationServer.StopNow();

        }

        /// <summary>
        /// Whether the settings ask for TLS: a way in over TLS among those
        /// allowed - security profile 2 or 3.
        /// </summary>
        private static Boolean WantsTLS(WebSocketServerConfiguration Settings)

            => (Settings.ClientAuthentication ?? WebSocketServerConfiguration.DefaultClientAuthentication).Any(authentication => authentication.IsOverTLS());

        /// <summary>
        /// Whether the running station port is encrypted otherwise than the
        /// settings now ask: TLS allowed where there was none, with a server
        /// certificate to present, or only security profile 1 left where the
        /// port speaks TLS.
        /// </summary>
        /// <remarks>
        /// Whether the port speaks TLS is decided when it is opened. A port left
        /// as it was after such a change takes no charging station at all: it
        /// reads a TLS handshake as HTTP, or waits for one from a station that
        /// dials ws://.
        /// </remarks>
        private Boolean EncryptsOtherwiseThan(WebSocketServerConfiguration Settings)

            => ocppServerStarted &&
               ocppServerTLS != (WantsTLS(Settings) && OCPPServerHasCertificate);

        #endregion

        #region What the station port asks of this node - see OCPPStationServer

        /// <summary>
        /// Whether a back end that connects is let in at the station port: where
        /// this node reports to one at all.
        /// </summary>
        internal Boolean LetsBackEndsConnectHere
            => LetsBackEndsConnect;

        /// <summary>
        /// What is said of the connections of this node and the transport they
        /// came over, once a change of the port may have changed it.
        /// </summary>
        internal void FollowTheBackEnds()
            => FollowInboundConnections();

        /// <summary>
        /// The SSH subsystem a WebSocket login of the station port may open.
        /// </summary>
        internal String SSHSubsystemOfStationLogin(User_Id Login)
            => SSHSubsystemOfLogin(Login);

        /// <summary>
        /// What the kind does once the accepted chains were looked at.
        /// </summary>
        internal void StationCertificatesChecked()
            => CertificatesChecked();

        /// <summary>
        /// What the DNS-SD announcement of the station port says beside whether
        /// it is wss:// and its path: the subprotocols, and this node's id.
        /// </summary>
        internal IEnumerable<String> StationPortServiceText(MessageServerConfiguration Settings)
            => [ $"subprotocols={String.Join(",", Settings.Subprotocols ?? WebSocketServerConfiguration.DefaultSubprotocols)}",
                 $"id={Node21.Id}" ];

        /// <summary>
        /// Say in the log what the station port will do once the node starts.
        /// </summary>
        internal void SayWhatTheStationPortWillDo()
        {

            var settings = ocppServerSettings;

            Log.Info(
                settings.Enabled == true
                    ? $"The charging station server will listen on {settings.Address}:{settings.TCPPort}, " +
                      $"speaking {String.Join(" and ", settings.Subprotocols ?? WebSocketServerConfiguration.DefaultSubprotocols)}, " +
                      $"letting clients authenticate by {AuthenticationText(settings)}."
                    : "The charging station server is switched off; no charging station can connect. " +
                      "Switch it on under Configuration to let them in.",
                "ocpp", "station"
            );

        }

        /// <summary>
        /// Say in the log where the charging stations connect, now that the
        /// station port listens.
        /// </summary>
        internal void SayTheStationsConnect()
        {

            var settings = ocppServerSettings;

            Log.Notice(
                $"The charging stations connect to {OCPPServerURL} " +
                $"({(ocppServerTLS ? "TLS" : "unencrypted")}, {AuthenticationText(settings)}, " +
                $"{WebSocketLogins.EnabledCount} station login(s), {ClientTrust.EnabledCount} accepted chain(s))" +
                (OCPPServerKeyPin     is KeyPin keyPin  ? $", key pin {keyPin}"           : "") +
                (OCPPServerNextKeyPin is KeyPin nextPin ? $", next key pin {nextPin}"     : "") +
                (ocppWebSocketServer?.AcceptHTTP3 == true ? $" - over HTTP/3 as well, on UDP port {settings.TCPPort ?? WebSocketServerConfiguration.DefaultTCPPort}" : "") +
                ".",
                "ocpp", "station"
            );

        }

        /// <summary>
        /// Say in the log where the charging stations connect over SSH, now that
        /// OCPP-over-SSH is served - or that they cannot, the SSH server being
        /// off: a door painted on a wall.
        /// </summary>
        internal void SayTheStationsConnectOverSSH()
        {

            var stations = WebSocketLogins.Logins.Count(login => login.Enabled && login.HasSSHKey);
            var withTotp = WebSocketLogins.Logins.Count(login => login.Enabled && login.HasTOTP);

            if (!SSHEnabled)
                Log.Warning(
                    $"OCPP-over-SSH is switched on, but the SSH server of this {NodeNoun} is off - so no charging station can reach it " +
                    "over SSH. Switch SSH on under Configuration.",
                    "ocpp", "station", "ssh"
                );

            else
                Log.Notice(
                    $"The charging stations may connect over SSH as well: {OCPPServerSSHURL}, subsystem {OCPPSshServer.OCPPSubsystem}, " +
                    $"host key {SSHHostKey ?? "not known yet"} ({stations} station(s) with an SSH key, {withTotp} with a TOTP secret).",
                    "ocpp", "station", "ssh"
                );

        }

        /// <summary>
        /// Say in the log that the station port has stopped listening.
        /// </summary>
        internal void SayTheStationPortStopped()
            => Log.Info("The charging station server has stopped listening.", "ocpp", "station");

        /// <summary>
        /// Say that the station port is unencrypted although it has a
        /// certificate to present: security profile 1 alone is allowed.
        /// </summary>
        internal void SayTheStationPortUnencryptedByChoice()
            => Log.Notice("Only HTTP authentication without TLS (security profile 1) is allowed, so the charging station port is unencrypted and the server certificate is not presented.",
                          "ocpp", "station", "tls");

        /// <summary>
        /// Say that OCPP-over-SSH is no longer served.
        /// </summary>
        /// <param name="Why">Why, as the stations are told.</param>
        internal void SayOCPPOverSSHNoLongerServed(String Why)
            => Log.Info($"OCPP-over-SSH is no longer served: {Why}.", "ocpp", "station", "ssh");

        /// <summary>
        /// Say in the log how many of the connections of this node the other end
        /// makes, over the port of the charging stations.
        /// </summary>
        internal void SayTheBackEndsThatConnect()
        {

            var written = Connections.Connections.Count(connection => connection.Inbound);

            if (written > 0)
                Log.Notice($"{written} connection{(written == 1 ? "" : "s")} of this {NodeNoun} {(written == 1 ? "is" : "are")} made by the other end: " +
                           $"a CSMS connects to {OCPPServerURL}/<its name>, the port of the charging stations.",
                           "ocpp", "csms");

        }

        #endregion

        #region TryAddStationSSHKey(Id, Line, Label, GroupId, Description, CreatedBy, out Key, out Error, out NotSaved)

        /// <summary>
        /// Give a charging station an SSH key for OCPP-over-SSH - adding the
        /// station where it is not listed yet.
        /// </summary>
        /// <remarks>
        /// Refused where an account of this controller has the station's name:
        /// both would sign in to the same SSH server under it, and a name that
        /// is both is let in as neither. Asked here rather than in the store,
        /// which knows the stations and not the accounts.
        /// </remarks>
        /// <param name="Id">What the charging station calls itself in OCPP, and signs in to SSH as.</param>
        /// <param name="Line">Its public key, as one line of an authorized_keys file.</param>
        /// <param name="Label">What the key is called, if anything.</param>
        /// <param name="GroupId">The group it should belong to, or null for the one it is in already.</param>
        /// <param name="Description">What this station is, for whoever reads the list later - in as many languages as it is said in.</param>
        /// <param name="CreatedBy">Who added the key, if anybody said.</param>
        /// <param name="Key">The key, as it was added.</param>
        /// <param name="Error">Why it was refused.</param>
        /// <param name="NotSaved">True where the file could not be written.</param>
        public Boolean TryAddStationSSHKey(User_Id                               Login,
                                           String?                               Line,
                                           String?                               Label,
                                           String?                               GroupId,
                                           I18NString?                           Description,
                                           String?                               CreatedBy,
                                           [NotNullWhen(true)]  out UserSSHKey?  Key,
                                           [NotNullWhen(false)] out String?      Error,
                                           out Boolean                           NotSaved)
        {

            Key       = null;
            NotSaved  = false;

            if (ExtAPI.TryGetUser(Login, out var user))
            {
                Error = $"'{Login}' is an account of this {NodeNoun}. A charging station of the same name could not sign in over SSH: " +
                         "both would sign in under one name, and a name that is both is let in as neither.";
                return false;
            }

            return WebSocketLogins.TryAddSSHKey(
                       Login,
                       Line,
                       Label,
                       GroupId,
                       Description,
                       CreatedBy,
                       out Key,
                       out Error,
                       out NotSaved
                   );

        }

        #endregion

        #region DNS-SD of the station port

        /// <summary>
        /// The DNS-SD service type of the station port: OCPP over a WebSocket
        /// (mDNS-Concept.md, Q8), "tls=1" in its TXT strings where it is wss://.
        /// </summary>
        public const String StationPortServiceType         = "_ocpp._tcp";

        /// <summary>
        /// The DNS-SD service type of OCPP-over-SSH (mDNS-Concept.md, Q8).
        /// </summary>
        public const String StationPortOverSSHServiceType  = "_ocpp-ssh._tcp";

        /// <summary>
        /// The name this node's station port is announced under: its id, made
        /// one DNS label.
        /// </summary>
        public String StationPortInstance
            => InstanceLabel(Node21.Id.ToString());

        #endregion

        #region (protected virtual) CertificatesChecked()

        /// <summary>
        /// What a kind of node does once the certificates of the charging
        /// station server were checked, on the same timer - a CSMS asks the
        /// connected charging stations for new certificates of their own.
        /// Nothing by default. Whatever it throws is caught and logged.
        /// </summary>
        protected virtual void CertificatesChecked()
        { }

        #endregion

        #region (private static) IsOCPP16(Subprotocol) / AuthenticationText(Settings)

        /// <summary>
        /// Whether the given subprotocol is OCPP 1.6, as JSON or as CBOR: the
        /// node of OCPP 1.6 speaks it.
        /// </summary>
        private static Boolean IsOCPP16(String Subprotocol)

            => OCPPWebSockets.OCPPSubprotocols.JSONOf(Subprotocol) == OCPPv1_6.Version.WebSocketSubProtocolId;

        /// <summary>
        /// How a client may authenticate at the station port, in words: what
        /// the log says it starts with.
        /// </summary>
        private static String AuthenticationText(WebSocketServerConfiguration Settings)

            => String.Join(", ", (Settings.ClientAuthentication ?? WebSocketServerConfiguration.DefaultClientAuthentication).
                                     Select(authentication => $"{authentication.ToText()} (security profile {authentication.SecurityProfile()})"));

        #endregion

        #region (protected virtual) SSHSubsystemOfLogin(Login)

        /// <summary>
        /// The SSH subsystem a WebSocket login may open: OCPP's - unless the
        /// kind says that the login is a connection of another protocol, which
        /// then gets the subsystem of that one, and not OCPP's.
        /// </summary>
        /// <param name="Login">A WebSocket login that signed in to the SSH server.</param>
        protected virtual String SSHSubsystemOfLogin(User_Id Login)

            => OCPPSshServer.OCPPSubsystem;

        #endregion

        #region (private) LetInAsStation(Connection, Login, How, Detail, ByCertificate)

        /// <summary>
        /// Let in as a charging station what signed in at the station port
        /// under a WebSocket login that is no back end that connects to this
        /// node: said, kept on the connection, and - where it signed in with a
        /// certificate - told to the kind of node.
        /// </summary>
        /// <remarks>
        /// Who signs in is decided by <see cref="StationSignIns"/>, for a
        /// charging station and a back end alike; the name decides
        /// afterwards which of the two it is, and this is the station.
        /// </remarks>
        internal String? LetInAsStation(WebSocketServerConnection  Connection,
                                        String                     Login,
                                        String                     How,
                                        String                     Detail,
                                        X509Certificate2?          ByCertificate)
        {

            // The name of a connection that carries another protocol is that
            // connection's, and no charging station's: an EMSP that connects to a
            // CSMS over OCPI does not sign in as a station over OCPP.
            if (Connections?.Connections.FirstOrDefault(entry => entry.Inbound &&
                                                                 entry.Use != ConnectionUse.OCPP &&
                                                                 entry.InboundName == Login) is ConnectionEntry other)
            {
                return $"'{Login}' is the name '{other.Description.FirstText()}' comes under, which connects over {other.Protocol}, and no charging station";
            }

            if (ocppServerSettings.Logging?.Authentication != false)
                Log.Info($"The charging station '{Login}' signed in from {Connection.RemoteSocket} with {How} ({Detail}).",
                         "ocpp", "station", "auth");

            Connection.TryAddCustomData(StationIdKey, Login);

            // What it signed in with is what runs out - and what a kind of
            // node may ask it to renew before it does.
            if (ByCertificate is not null &&
                ByCertificate.GetNameInfo(System.Security.Cryptography.X509Certificates.X509NameType.SimpleName, false) is String named &&
                !named.IsNullOrEmpty())
            {
                StationSignedInWithCertificate(named, ByCertificate);
            }

            return null;

        }

        #endregion

        #region (protected override) InboundLoginLetsIn(Connection) / WhyInboundCanNotSignIn(Connection, Server)

        /// <summary>
        /// Whether the WebSocket login of the name the connection comes under
        /// is switched on - or there is none: then a certificate issued to
        /// that name, of a chain the station port accepts, is what lets the
        /// other end in, as it lets in a charging station without a login.
        /// </summary>
        protected override Boolean InboundLoginLetsIn(ConnectionEntry Connection)

            => Connection.InboundName is String name &&
               StationSignIns.LoginLetsIn(name);

        /// <summary>
        /// Why the other end of a connection it makes can not sign in, as its
        /// WebSocket login and the station port are now - or null.
        /// </summary>
        protected override String? WhyInboundCanNotSignIn(ConnectionEntry                                                Connection,
                                                          cloud.charging.open.protocols.WWCP.NetworkingNode.IWWCPServer  Server)
        {

            var name = Connection.InboundName ?? "";

            // Over SSH: the SSH server lets in what signs in with the WebSocket
            // login of its name - with its password, its one-time password or
            // its SSH key - and nothing without one.
            if (Connection.IsSSH)
            {

                if (!SSHEnabled)
                    return $"the SSH server of this {NodeNoun} is off. Switch SSH on under Configuration.";

                if (!WebSocketLogins.TryGet(WebSocketLogins.LoginOf(name), out var sshLogin))
                    return $"there is no WebSocket login '{name}' it could sign in to the SSH server with. Add one under WebSocket logins, " +
                            "with its password, its one-time password or its SSH key.";

                if (!sshLogin.Enabled)
                    return $"its WebSocket login '{name}' is switched off.";

                if (WebSocketLogins.GroupOf(sshLogin) is not { } sshGroup)
                    return $"its WebSocket login '{name}' belongs to the login group '{sshLogin.GroupId}', which this {NodeNoun} does not have.";

                if (!sshGroup.Enabled)
                    return $"its WebSocket login '{name}' is in the login group '{sshGroup.Id}', which is switched off.";

                return null;

            }

            return StationSignIns.WhyCanNotSignIn(name, ocppServerStarted, Server);

        }

        #endregion

        #region (private) WireOCPPServerLogging(Server)

        /// <summary>
        /// What of this server ends up in the event log, and what does not.
        /// </summary>
        /// <remarks>
        /// The switches are read inside the handlers rather than used to attach
        /// and detach them, so that changing one takes effect on the next
        /// message instead of the next start - and so that there is one place
        /// to look for what is logged rather than a set of subscriptions to
        /// reason about.
        /// </remarks>
        private void WireOCPPServerLogging(OCPPWebSockets.OCPPWebSocketServer Server)
        {

            #region Charging stations coming and going

            Server.OnNewWebSocketConnection += (timestamp, server, connection, sharedSubprotocols, selectedSubprotocol, eventTrackingId, cancellationToken) => {

                if (ocppServerSettings.Logging?.Connections != false)
                    Log.Notice(
                        $"{WhoIsOn(connection)} is connected from {connection.RemoteSocket}" +
                        $" ({selectedSubprotocol ?? "no subprotocol"}).",
                        "ocpp", "station"
                    );

                return Task.CompletedTask;

            };

            Server.OnCloseMessageReceived += (timestamp, server, connection, frame, eventTrackingId, statusCode, reason, cancellationToken) => {

                if (ocppServerSettings.Logging?.Connections != false)
                    Log.Notice(
                        $"{WhoIsOn(connection)} went away ({statusCode}{(reason.IsNullOrEmpty() ? "" : $": {reason}")}).",
                        "ocpp", "station"
                    );

                return Task.CompletedTask;

            };

            // A connection that never became one. Not behind the logging
            // switches: what arrives here is a charging station being dropped
            // before it could say anything, and that is never noise. The
            // commonest cause is a TLS handshake that could not be started at
            // all, which from the other end is a bare reset with nothing to
            // explain it.
            Server.OnTCPConnectionFailed += (server, timestamp, eventTrackingId, remoteSocket, connectionId, exception) => {

                Log.Warning(
                    $"A charging station at {remoteSocket} was dropped before it could sign in: {exception.Message}",
                    "ocpp", "station", "tls"
                );

                return Task.CompletedTask;

            };

            #endregion

            #region The OCPP messages themselves

            Server.OnJSONMessageReceived += (timestamp, server, connection, messageTimestamp, eventTrackingId, sourceNodeId, message, cancellationToken) => {

                LogOCPPMessage("<-", StationOn(connection), message);
                return Task.CompletedTask;

            };

            Server.OnJSONMessageSent += (timestamp, server, connection, messageTimestamp, eventTrackingId, message, sentStatus, cancellationToken) => {

                LogOCPPMessage("->", StationOn(connection), message);
                return Task.CompletedTask;

            };

            #endregion

            #region The pings that keep a connection open

            Server.OnPingMessageReceived += (timestamp, server, connection, frame, eventTrackingId, pingMessage, cancellationToken) => {

                if (ocppServerSettings.Logging?.Pings == true)
                    Log.Debug($"A ping came from the charging station '{StationOn(connection)}'.", "ocpp", "station", "ping");

                return Task.CompletedTask;

            };

            #endregion

        }

        #endregion

        #region (private) WireOCPPOverSSHLogging(Server)

        /// <summary>
        /// What of OCPP-over-SSH ends up in the event log: the same switches as
        /// the WebSocket port's, read inside the handlers for the same reason.
        /// </summary>
        /// <remarks>
        /// Who signed in, and who was refused at the door, the node's SSH
        /// server says itself; what is said here is the station connecting,
        /// which is a step later - after the HELLO that says which OCPP version
        /// it speaks - and going away.
        /// </remarks>
        private void WireOCPPOverSSHLogging(OCPPSshServer Server)
        {

            Server.OnNetworkingNodeConnectionAccepted += (timestamp, transport, connection, networkingNodeId, networkingMode, eventTrackingId, cancellationToken) => {

                if (ocppServerSettings.Logging?.Connections != false)
                    Log.Notice(
                        $"The charging station '{networkingNodeId?.ToString() ?? connection.RemoteSocket.ToString()}' is connected over SSH from {connection.RemoteSocket}" +
                        $" ({connection.Subprotocol ?? "no subprotocol"}).",
                        "ocpp", "station", "ssh"
                    );

                return Task.CompletedTask;

            };

            Server.OnNetworkingNodeConnectionClosed += (timestamp, transport, connection, networkingNodeId, close, cancellationToken) => {

                if (ocppServerSettings.Logging?.Connections != false)
                    Log.Notice(
                        $"The charging station '{networkingNodeId?.ToString() ?? connection.RemoteSocket.ToString()}' went away over SSH" +
                        $" ({(close.ByPeer ? "it closed" : "closed here")}{(close.Code.HasValue ? $", {close.Code}" : "")}{(close.Reason.IsNullOrEmpty() ? "" : $": {close.Reason}")}).",
                        "ocpp", "station", "ssh"
                    );

                return Task.CompletedTask;

            };

            Server.OnJSONMessageReceived += (timestamp, transport, connection, messageTimestamp, eventTrackingId, sourceNodeId, message, cancellationToken) => {

                LogOCPPMessage("<-", StationOn(connection), message);
                return Task.CompletedTask;

            };

            Server.OnJSONMessageSent += (timestamp, transport, connection, messageTimestamp, eventTrackingId, message, sentStatus, cancellationToken) => {

                LogOCPPMessage("->", StationOn(connection), message);
                return Task.CompletedTask;

            };

        }

        #endregion

        #region (private static) StationOn(Connection)

        /// <summary>
        /// Which charging station a connection is, as this controller let it
        /// in - or, for one it has not let in, where it comes from.
        /// </summary>
        protected static String StationOn(WebSocketServerConnection Connection)

            => Connection.TryGetCustomData(StationIdKey) as String ??
               (IsABackEnd(Connection)
                    ? cloud.charging.open.protocols.WWCP.NetworkingNode.WWCPConnectionExtensions.NetworkingNodeIdOf(Connection)?.ToString()
                    : null) ??
               Connection.RemoteSocket.ToString();

        /// <summary>
        /// Whether a connection of the station port was let in as a back end
        /// that connects to this controller, and not as a charging station.
        /// </summary>
        private static Boolean IsABackEnd(WebSocketServerConnection Connection)

            => Connection.TryGetCustomData(InboundConnectionKey) is String;

        /// <summary>
        /// What a connection of the station port is called in the log: the
        /// charging station, or the back end that connected.
        /// </summary>
        private static String WhoIsOn(WebSocketServerConnection Connection)

            => $"The {(IsABackEnd(Connection) ? "back end" : "charging station")} '{StationOn(Connection)}'";

        /// <summary>
        /// Which charging station a connection over SSH is: the networking
        /// node its HELLO was welcomed as - or where it comes from.
        /// </summary>
        protected static String StationOn(org.GraphDefined.Vanaheimr.Hermod.Messaging.IMessageConnection Connection)

            => Connection is WebSocketServerConnection webSocket
                   ? StationOn(webSocket)
                   : cloud.charging.open.protocols.WWCP.NetworkingNode.WWCPConnectionExtensions.NetworkingNodeIdOf(Connection)?.ToString() ?? Connection.RemoteSocket.ToString();

        #endregion

        #region (private) LogOCPPMessage(Direction, Connection, Message)

        /// <summary>
        /// One OCPP message in the log - by name only, or with what it carries.
        /// </summary>
        /// <remarks>
        /// <b>The contents are a separate switch, and a window rather than a
        /// setting.</b> An OCPP message carries identification tokens, RFID
        /// card numbers and meter readings: who charged, where and how much.
        /// The window running out is what switches it off again, and it is
        /// checked here, on every message, so that it goes off whether or not
        /// anybody is watching.
        ///
        /// An OCPP message is an array: the kind, the identification, the
        /// action, and then what it carries. So the first three can be logged
        /// without the fourth, which is the whole point of having two switches.
        /// </remarks>
        protected void LogOCPPMessage(String  Direction,
                                    String  Station,
                                    JArray  Message)
        {

            var logging = ocppServerSettings.Logging;

            if (logging?.Messages != true)
                return;

            var action  = Message.Count > 2 ? Message[2]?.Value<String>() : null;
            var id      = Message.Count > 1 ? Message[1]?.Value<String>() : null;
            var station = Station;

            if (logging.PayloadsAt(TimeProvider.GetUtcNow()))
                Log.Log(
                    LogLevel.Debug,
                    $"{Direction} {station}: {action ?? "?"} [{id ?? "?"}]",
                    new JObject(new JProperty("message", Message)),
                    "ocpp", "station", "message", "payload"
                );

            else
                Log.Debug(
                    $"{Direction} {station}: {action ?? "?"} [{id ?? "?"}]",
                    "ocpp", "station", "message"
                );

        }

        #endregion


        #region OCPPServerConfigurationJSON()

        /// <summary>
        /// The charging station server, as its Configuration page reads it.
        /// </summary>
        public JObject OCPPServerConfigurationJSON()
        {

            var settings = ocppServerSettings;
            var waiting  = ocppServerAsBuilt.NeedsARestartFor(settings);

            var json     = new JObject(

                new JProperty("enabled",                     settings.Enabled              == true),
                new JProperty("address",                     settings.Address?.ToString()),
                new JProperty("port",                        (settings.TCPPort ?? WebSocketServerConfiguration.DefaultTCPPort).ToUInt16()),
                new JProperty("clientAuthentication",        new JArray((settings.ClientAuthentication ?? []).Select(authentication => authentication.ToText()))),
                new JProperty("subprotocols",                new JArray(settings.Subprotocols ?? [])),
                new JProperty("reachableAs",                 new JArray(settings.ReachableAs  ?? [])),
                new JProperty("minTLSVersion",               WebSocketServerConfiguration.TLSVersionText(settings.MinimumTLSVersion ?? WebSocketServerConfiguration.DefaultMinimumTLSVersion)),
                new JProperty("checkCertificateRevocation",  settings.CheckCertificateRevocation == true),
                new JProperty("maxConnections",              settings.MaxConnections ?? WebSocketServerConfiguration.DefaultMaxConnections),
                new JProperty("pingEverySeconds",            (settings.PingEvery ?? WebSocketServerConfiguration.DefaultPingEvery).TotalSeconds),
                new JProperty("http3",                       settings.TakesHTTP3),

                new JProperty("ssh",                         new JObject(
                    new JProperty("enabled",                 settings.SSH?.Enabled == true),
                    new JProperty("subprotocols",            settings.SSH?.Subprotocols is IReadOnlyList<String> sshSubprotocols
                                                                 ? new JArray(sshSubprotocols)
                                                                 : null),
                    new JProperty("maxMessageSize",          settings.SSH?.MaxMessageSize ?? WebSocketServerSSH.DefaultMaxMessageSize),
                    new JProperty("pingEverySeconds",        (settings.SSH?.PingEvery ?? WebSocketServerSSH.DefaultPingEvery).TotalSeconds),
                    new JProperty("subsystem",               OCPPSshServer.OCPPSubsystem),
                    new JProperty("state",                   new JObject(
                        new JProperty("served",              ocppOverSSHServed),
                        new JProperty("sshServer",           SSHEnabled),
                        new JProperty("url",                 OCPPServerSSHURL),
                        new JProperty("hostKey",             SSHHostKey),
                        new JProperty("connections",         (ocppSshServer?.  ConnectedNetworkingNodeIds.Count() ?? 0) +
                                                             (ocppSshServer16?.ConnectedNetworkingNodeIds.Count() ?? 0)),
                        new JProperty("stationsWithAKey",    WebSocketLogins.Logins.Count(login => login.Enabled && login.HasSSHKey))
                    ))
                )),

                new JProperty("logging",                     new JObject(
                    new JProperty("connections",             settings.Logging?.Connections    != false),
                    new JProperty("authentication",          settings.Logging?.Authentication != false),
                    new JProperty("messages",                settings.Logging?.Messages       == true),
                    new JProperty("payloads",                settings.Logging?.Payloads       == true),
                    new JProperty("payloadsUntil",           settings.Logging?.PayloadsUntil?.ToString("o")),
                    new JProperty("payloadsNow",             settings.Logging?.PayloadsAt(TimeProvider.GetUtcNow()) == true),
                    new JProperty("pings",                   settings.Logging?.Pings          == true)
                )),

                new JProperty("state",                       new JObject(
                    new JProperty("running",                 ocppServerStarted),
                    new JProperty("tls",                     ocppServerTLS),
                    new JProperty("url",                     OCPPServerURL),
                    new JProperty("http3Port",               ocppWebSocketServer?.HTTP3Port?.ToUInt16()),
                    new JProperty("http3Problem",            WhyNoHTTP3(settings)),
                    new JProperty("connections",             StationServers.Sum(server => server.WebSocketConnections.Count())),
                    new JProperty("webSocketLogins",           WebSocketLogins.EnabledCount),
                    new JProperty("trustedChains",           ClientTrust.EnabledCount),
                    new JProperty("hasCertificate",          OCPPServerHasCertificate),

                    // What a charging station pins to reach this port, and what
                    // to hand it before a switch (EVQI Transport, key pins, 7.4).
                    new JProperty("keyPin",                  OCPPServerKeyPin?.    ToHex()),
                    new JProperty("nextKeyPin",              OCPPServerNextKeyPin?.ToHex()),

                    // What a change to the socket is waiting for, said rather
                    // than left to be discovered.
                    new JProperty("waitingForARestart",      new JArray(waiting))
                )),

                new JProperty("limits",                      new JObject(
                    new JProperty("subprotocols",            new JArray(WebSocketServerConfiguration.KnownSubprotocols)),
                    new JProperty("clientAuthentication",    new JArray(WebSocketClientAuthentications.Names)),
                    new JProperty("tlsVersions",             new JArray("1.2", "1.3")),
                    new JProperty("maxConnections",          WebSocketServerConfiguration.MaxMaxConnections),
                    new JProperty("maxReachableAs",          WebSocketServerConfiguration.MaxReachableAs),
                    new JProperty("minMaxMessageSize",       WebSocketServerSSH.MinMaxMessageSize),
                    new JProperty("maxMaxMessageSize",       WebSocketServerSSH.MaxMaxMessageSize),
                    new JProperty("suggestedPayloadWindowSeconds", WebSocketServerLogging.SuggestedPayloadWindow.TotalSeconds)
                )),

                new JProperty("file",                        ConfigFile.Path)

            );

            // What a kind of node says of its server beside this - a CSMS how
            // many of the nodes below it it connects to.
            OCPPServerStateJSON((JObject) json["state"]!);

            return json;

        }

        /// <summary>
        /// Add what a kind of node says of the state of its charging station
        /// server to what <see cref="OCPPServerConfigurationJSON"/> says. Nothing
        /// by default.
        /// </summary>
        /// <param name="State">The "state" object, to add to.</param>
        protected virtual void OCPPServerStateJSON(JObject State)
        { }

        /// <summary>
        /// A charging station that signed in with a client certificate naming
        /// it: what a kind of node remembers of it - a CSMS, what runs out, to
        /// ask for a new one before it does. Nothing by default.
        /// </summary>
        /// <param name="StationId">What the certificate names it.</param>
        /// <param name="Certificate">The certificate it signed in with.</param>
        protected virtual void StationSignedInWithCertificate(String            StationId,
                                                              X509Certificate2  Certificate)
        { }

        /// <summary>
        /// A charging station whose login was removed: what a kind of node
        /// forgets of it beside - a CSMS, the certificates it knows of it.
        /// </summary>
        /// <param name="Login">The login of the charging station.</param>
        /// <returns>What was forgotten beside, said as the end of a sentence (", and ..."), or nothing.</returns>
        protected internal virtual String StationLoginRemoved(User_Id Login)
            => "";

        #endregion

        #region (private) TakeEffectAfter(Answered, SwitchedOnOrOff)

        /// <summary>
        /// Let the station port follow what the settings say by then - switched
        /// on or off, opened anew where its encryption changed, OCPP-over-SSH
        /// and HTTP/3 on or off - once the given task is done: what a change
        /// that came over a connection of this server waits for, so that its
        /// answer is out before the connection may go.
        /// </summary>
        /// <remarks>
        /// By the settings at that time rather than those of the change: a
        /// second change in between is what holds, and each step does nothing
        /// where it is done already.
        /// </remarks>
        /// <param name="Answered">What it waits for.</param>
        /// <param name="SwitchedOnOrOff">Whether the change switched the server on or off.</param>
        private async Task TakeEffectAfter(Task     Answered,
                                           Boolean  SwitchedOnOrOff)
        {

            try
            {

                await Answered.ConfigureAwait(false);

                await reconfigureLock.WaitAsync().ConfigureAwait(false);

                try
                {
                    await ApplyToTheStationPort(SwitchedOnOrOff).ConfigureAwait(false);
                }
                finally
                {
                    reconfigureLock.Release();
                }

            }
            catch (Exception e)
            {
                Log.Warning($"The charging station server could not be switched as it was reconfigured: {e.Message}", "ocpp", "station", "config");
            }

        }

        /// <summary>
        /// Let the station port follow what its section says now - see
        /// InboundServer.ApplySettings -, where it runs or the change switched it
        /// on or off: a port the kind has not started yet is not started by a
        /// change of something else.
        /// </summary>
        private Task ApplyToTheStationPort(Boolean SwitchedOnOrOff)

            => stationServer is not null && (SwitchedOnOrOff || ocppServerStarted)
                   ? stationServer.ApplySettings()
                   : Task.CompletedTask;

        #endregion

        #region (private) WhyNoHTTP3(Settings)

        /// <summary>
        /// Why the station port takes no WebSockets over HTTP/3 although the
        /// settings ask for it, or null: while it takes them, while it was not
        /// asked to, and while it does not run.
        /// </summary>
        private String? WhyNoHTTP3(WebSocketServerConfiguration Settings)

            => ocppServerStarted                       &&
               Settings.TakesHTTP3                     &&
               ocppWebSocketServer is not null         &&
               ocppWebSocketServer.HTTP3Port is null
                   ? ocppServerTLS
                         ? ocppWebSocketServer.WhyNoHTTP3
                         : NoHTTP3WithoutTLS
                   : null;

        #endregion

        #region TryUpdateOCPPServerConfiguration(JSON, out Error)

        /// <summary>
        /// Change the charging station server.
        /// </summary>
        /// <remarks>
        /// Written to the file first and applied afterwards, as everywhere
        /// else here: a change that was applied but not written down is a
        /// change that disappears at the next start without anybody noticing.
        ///
        /// What can be put into effect now is; what cannot is reported through
        /// <c>waitingForARestart</c> rather than quietly doing nothing.
        /// </remarks>
        public Boolean TryUpdateOCPPServerConfiguration(JObject                           JSON,
                                                        [NotNullWhen(false)] out String?  Error)

            => TryUpdateOCPPServerConfiguration(JSON, out Error, out _);

        /// <summary>
        /// Change the charging station server - and say whether a refusal was
        /// the configuration file's rather than the change's.
        /// </summary>
        /// <param name="NotSaved">True where the configuration file could not be read or written: nothing about the change was wrong, and nothing was changed.</param>
        /// <param name="TakesEffectAfter">What switching the server, HTTP/3 or OCPP-over-SSH on or off waits for - the response to the request that asked for it, which a connection dropped before would take with it; at once where null. Everything else is written and in effect when this returns.</param>
        public Boolean TryUpdateOCPPServerConfiguration(JObject                           JSON,
                                                        [NotNullWhen(false)] out String?  Error,
                                                        out Boolean                       NotSaved,
                                                        Task?                             TakesEffectAfter   = null)
        {

            NotSaved = false;

            if (!WebSocketServerConfiguration.TryParse(JSON, out var update, out Error, NodeNoun))
                return false;

            #region What cannot be saved because it would be a port nobody can use

            if (update.ClientAuthentication is { Count: > 0 } authentications &&
                authentications.All(authentication => authentication.IsOverTLS()) &&
                !OCPPServerHasCertificate)
            {
                Error = "HTTP authentication over TLS and a TLS client certificate (security profiles 2 and 3) both need TLS, and there is no server certificate yet. " +
                        $"Make a TLS server identity for the listener '{StationListener}' on the Server identities page, or a server " +
                        "key of it for the charging stations to pin, or allow HTTP authentication without TLS as well.";
                return false;
            }

            if (update.Logging?.Payloads == true &&
                update.Logging.PayloadsUntil <= TimeProvider.GetUtcNow())
            {
                Error = $"The window for logging message contents ends at {update.Logging.PayloadsUntil:yyyy-MM-dd HH:mm}'Z', " +
                        $"which by this {NodeNoun}'s clock has already passed - it is now {TimeProvider.GetUtcNow():yyyy-MM-dd HH:mm}'Z'.";
                return false;
            }

            #endregion

            reconfigureLock.Wait();

            try
            {

                // Everything this refuses is the file's: read, merged, written.
                if (!ConfigFile.TryMergeSection(WebSocketServerConfiguration.SectionName, update.ToJSON(), out Error))
                {
                    NotSaved = true;
                    return false;
                }

                var before    = ocppServerSettings;

                ocppServerSettings = before.Merge(update).Effective();

                // The station port reads the same section: what it mentions
                // and nothing else, what waits for the next start kept as the
                // port was opened.
                stationServer?.UpdateSettings(ToMessageServerConfiguration(update));

                var switchedOnOrOff = before.Enabled != ocppServerSettings.Enabled;

                #region What takes effect once the request that asked for it is answered

                if (TakesEffectAfter is not null)
                {

                    var sshOnOrOff       = before.SSH?.Enabled != ocppServerSettings.SSH?.Enabled;
                    var http3OnOrOff     = before.TakesHTTP3   != ocppServerSettings.TakesHTTP3;

                    if (switchedOnOrOff || sshOnOrOff || http3OnOrOff || EncryptsOtherwiseThan(ocppServerSettings))
                        _ = TakeEffectAfter(TakesEffectAfter, switchedOnOrOff);

                }

                #endregion

                #region What takes effect at once

                // Switched on or off; or, while it runs, opened anew where a way
                // in over TLS was allowed where the port was unencrypted or only
                // security profile 1 is left where it spoke TLS; OCPP-over-SSH
                // and HTTP/3 on and off.
                else
                    ApplyToTheStationPort(switchedOnOrOff).GetAwaiter().GetResult();

                #endregion

                var waiting = ocppServerAsBuilt.NeedsARestartFor(ocppServerSettings);

                Log.Notice(
                    $"The charging station server was reconfigured: {ocppServerSettings}." +
                    (waiting.Count > 0
                         ? $" {String.Join(", ", waiting)} take effect at the next start."
                         : ""),
                    "ocpp", "station", "config"
                );

                return true;

            }
            finally
            {
                reconfigureLock.Release();
            }

        }

        #endregion

    }

}
