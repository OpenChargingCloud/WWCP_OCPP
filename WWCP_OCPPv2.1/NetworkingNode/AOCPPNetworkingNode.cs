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

using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod.Messaging;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.DNS;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.Logging;
using org.GraphDefined.Vanaheimr.Hermod.Sockets;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;
using org.GraphDefined.Vanaheimr.Hermod.TCP;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using Microsoft.Extensions.Logging;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.NetworkingNode
{

    public abstract class AOCPPNetworkingNode : OCPP.NetworkingNode.AOCPPNetworkingNode,
                                                INetworkingNode
    {

        #region Data

        /// <summary>
        /// The default HTTP server name.
        /// </summary>
        public    const   String                                              DefaultHTTPServiceName  = $"GraphDefined OCPP {Version.String} WebSocket Server";

        //private          readonly  HashSet<SignaturePolicy>                                    signaturePolicies            = [];

        //private                    Int64                                                       internalRequestId            = 900000;

        //private          readonly  List<EnqueuedRequest>                                       EnqueuedRequests             = [];

        private DateTimeOffset lastRoutesBroadcast;

        #endregion

        #region Properties

        public OCPPAdapter  OCPP    { get; }

        #endregion

        #region Controllers

        #region Generics

        public IEnumerable<T> GetComponentConfigs<T>(String Name)
            where T : ComponentConfig

            => OCPP.TryGetComponentConfig(Name, out var controllerList)
                   ? controllerList.Cast<T>().ToList()
                   : [];

        public IEnumerable<T> GetComponentConfigs<T>(String  Name,
                                                     String  Instance)
            where T : ComponentConfig

            => OCPP.GetComponentConfigs<T>(
                   Name,
                   Instance
               );

        #endregion


        #region ClockController(s)

        /// <summary>
        /// All Clock Controllers
        /// </summary>
        public IEnumerable<ClockController>  ClockControllers()
            => GetComponentConfigs<ClockController>(OCPPv2_1.ClockController.ComponentName);

        /// <summary>
        /// The Clock Controller for the given instance.
        /// </summary>
        /// <param name="Instance">The name of the instance.</param>
        public ClockController?              ClockController(String Instance)
            => GetComponentConfigs<ClockController>(OCPPv2_1.ClockController.ComponentName, Instance).FirstOrDefault();

        #endregion

        #region NTPController

        /// <summary>
        /// The NTP Controller: which groups of time servers there are, and
        /// whether the time is legal time.
        /// </summary>
        public NTPController?  NTPController
            => GetComponentConfigs<NTPController>(nameof(OCPPv2_1.NTPController)).FirstOrDefault();

        #endregion

        #region TimeClientController(s)

        /// <summary>
        /// All Time Controllers
        /// </summary>
        public IEnumerable<NTPClientGroupController>  TimeClientControllers()
            => GetComponentConfigs<NTPClientGroupController>(nameof(OCPPv2_1.NTPClientGroupController));

        /// <summary>
        /// The Time Controller for the given instance.
        /// </summary>
        /// <param name="Instance">The name of the instance.</param>
        public NTPClientGroupController?              TimeClientController(String Instance)
            => GetComponentConfigs<NTPClientGroupController>(nameof(OCPPv2_1.NTPClientGroupController), Instance).FirstOrDefault();

        /// <summary>
        /// The legal Time Controller.
        /// </summary>
        public NTPClientGroupController?              LegalTimeClientController
            => TimeClientController("legal");

        /// <summary>
        /// The "csms" Time Controller.
        /// </summary>
        public NTPClientGroupController?              CSMSTimeClientController
            => TimeClientController("csms");

        #endregion

        #region NetworkTimeClientController(s)

        /// <summary>
        /// All Network Time Controllers
        /// </summary>
        public IEnumerable<NTPClientController>  NetworkTimeClientControllers()
            => GetComponentConfigs<NTPClientController>(nameof(OCPPv2_1.NTPClientController));

        /// <summary>
        /// The Network Time Controller for the given instance.
        /// </summary>
        /// <param name="Instance">The name of the instance.</param>
        public NTPClientController?              NetworkTimeClientController(String Instance)
            => GetComponentConfigs<NTPClientController>(nameof(OCPPv2_1.NTPClientController), Instance).FirstOrDefault();

        #endregion

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new OCPP v2.1 Networking Node.
        /// </summary>
        /// <param name="Id">The unique identification of this networking node.</param>
        public AOCPPNetworkingNode(NetworkingNode_Id  Id,
                                   I18NString?        Description                 = null,
                                   CustomData?        CustomData                  = null,

                                   SignaturePolicy?   SignaturePolicy             = null,
                                   SignaturePolicy?   ForwardingSignaturePolicy   = null,

                                   HTTPExtAPI?        HTTPExtAPI                  = null,
                                   WebSocketServer?   ControlWebSocketServer      = null,

                                   Boolean            DisableSendHeartbeats       = false,
                                   TimeSpan?          SendHeartbeatsEvery         = null,
                                   TimeSpan?          DefaultRequestTimeout       = null,

                                   Boolean            DisableMaintenanceTasks     = false,
                                   TimeSpan?          MaintenanceEvery            = null,
                                   IDNSClient?        DNSClient                   = null,

                                   TimeProvider?      Clock                       = null)

            : base(Id,
                   Description,
                   CustomData,

                   SignaturePolicy,
                   ForwardingSignaturePolicy,

                   HTTPExtAPI,
                   ControlWebSocketServer,

                   DisableSendHeartbeats,
                   SendHeartbeatsEvery,
                   DefaultRequestTimeout,

                   DisableMaintenanceTasks,
                   MaintenanceEvery,
                   DNSClient,
                   Clock)

        {

            // Not a field initialiser: those run before the constructor and so
            // cannot reach this node's clock.
            lastRoutesBroadcast = Now;

            this.OCPP = new OCPPAdapter(
                            this,
                            DisableSendHeartbeats,
                            SendHeartbeatsEvery,
                            DefaultRequestTimeout,
                            SignaturePolicy,
                            ForwardingSignaturePolicy
                        );

            // Who a key belongs to: the roles of this node. The policy table asks for them
            // (white paper "Signed OCPP Messages and Signer Roles", section 5.1).
            // They are the roles its signer role table has given the key (chapter 6), and
            // the user roles a program has written down for it.
            this.OCPP.SignaturePolicy.SignerRolesOf ??= signature => [.. UserRoles.
                                                                             Where (userRole => userRole.KeyPairs.Any(keyPair => signature.KeyId.SequenceEqual(keyPair.PublicKeyBytes))).
                                                                             Select(userRole => userRole.Id.ToString()).
                                                                             Union (SignerRoles.RolesOf(signature.KeyId, Used: true))];

        }

        #endregion


        #region ConnectWebSocketClient(...)

        public override async Task<HTTPResponse>

            ConnectOCPPWebSocketClient(URL                                                             RemoteURL,
                                       I18NString?                                                     Description                      = null,

                                       NetworkingMode?                                                 NetworkingMode                   = null,

                                       HTTPHostname?                                                   VirtualHostname                  = null,
                                       String?                                                         HTTPUserAgent                    = null,
                                       IHTTPAuthentication?                                            HTTPAuthentication               = null,
                                       IEnumerable<String>?                                            SecWebSocketProtocols            = null,
                                       TimeSpan?                                                       RequestTimeout                   = null,

                                       NetworkingNode_Id?                                              NextHopNetworkingNodeId          = null,
                                       IEnumerable<NetworkingNode_Id>?                                 RoutingNetworkingNodeIds         = null,

                                       Boolean                                                         DisableWebSocketPings            = false,
                                       TimeSpan?                                                       WebSocketPingEvery               = null,
                                       TimeSpan?                                                       SlowNetworkSimulationDelay       = null,

                                       Boolean                                                         DisableMaintenanceTasks          = false,
                                       TimeSpan?                                                       MaintenanceEvery                 = null,

                                       String?                                                         TLSHostname                      = null,
                                       RemoteTLSServerCertificateValidationHandler<IWebSocketClient>?  RemoteCertificateValidator       = null,
                                       LocalCertificateSelectionHandler?                               LocalCertificateSelector         = null,
                                       IEnumerable<X509Certificate2>?                                  ClientCertificates               = null,
                                       SslStreamCertificateContext?                                    ClientCertificateContext         = null,
                                       IEnumerable<X509Certificate2>?                                  ClientCertificateChain           = null,
                                       SslProtocols?                                                   TLSProtocols                     = null,
                                       CipherSuitesPolicy?                                             CipherSuitesPolicy               = null,
                                       X509ChainPolicy?                                                CertificateChainPolicy           = null,
                                       X509RevocationMode?                                             CertificateRevocationCheckMode   = null,
                                       Boolean?                                                        EnforceTLS                       = null,
                                       IEnumerable<SslApplicationProtocol>?                            ApplicationProtocols             = null,
                                       WebSocketHTTPVersion?                                           WebSocketOver                    = null,
                                       Boolean?                                                        AllowRenegotiation               = null,
                                       Boolean?                                                        AllowTLSResume                   = null,
                                       TOTPConfig?                                                     TOTPConfig                       = null,
                                       String?                                                         TOTPLogin                        = null,

                                       IPVersionPreference?                                            IPVersionPreference              = null,
                                       TimeSpan?                                                       ConnectTimeout                   = null,
                                       TimeSpan?                                                       ReceiveTimeout                   = null,
                                       TimeSpan?                                                       SendTimeout                      = null,
                                       TransmissionRetryDelayDelegate?                                 TransmissionRetryDelay           = null,
                                       UInt16?                                                         MaxNumberOfRetries               = null,
                                       UInt32?                                                         InternalBufferSize               = null,

                                       Boolean?                                                        DisableLogging                   = null,
                                       String?                                                         LoggingPath                      = null,
                                       String                                                          LoggingContext                   = "logcontext", //CPClientLogger.DefaultContext,
                                       LogfileCreatorDelegate?                                         LogfileCreator                   = null,
                                       HTTPClientLogger?                                               HTTPLogger                       = null,

                                       IDNSClient?                                                     DNSClient                        = null,
                                       ILogger<ATLSClient>?                                            Logger                           = null,
                                       ILoggerFactory?                                                 LoggerFactory                    = null,

                                       EventTracking_Id?                                               EventTrackingId                  = null,
                                       CancellationToken                                               CancellationToken                = default,
                                       TimeSpan?                                                       HandshakeTimeout                 = null)

        {

            #region Create new OCPP WebSocket client

            var ocppWebSocketClient = new OCPP.WebSockets.OCPPWebSocketClient(

                                          this,

                                          RemoteURL,
                                          Description,

                                          NetworkingMode,

                                          VirtualHostname,
                                          HTTPUserAgent,
                                          HTTPAuthentication,
                                          SecWebSocketProtocols ?? [
                                                                       Version.WebSocketSubProtocolId,
                                                                      "ocpp2.0.1"
                                                                   ],
                                          RequestTimeout,

                                          DisableWebSocketPings,
                                          WebSocketPingEvery,
                                          SlowNetworkSimulationDelay,

                                          DisableMaintenanceTasks,
                                          MaintenanceEvery,

                                          TLSHostname,
                                          RemoteCertificateValidator,
                                          LocalCertificateSelector,
                                          ClientCertificates,
                                          ClientCertificateContext,
                                          ClientCertificateChain,
                                          TLSProtocols,
                                          CipherSuitesPolicy,
                                          CertificateChainPolicy,
                                          CertificateRevocationCheckMode,
                                          EnforceTLS,
                                          ApplicationProtocols,
                                          AllowRenegotiation,
                                          AllowTLSResume,
                                          TOTPConfig,
                                          TOTPLogin,

                                          IPVersionPreference,
                                          ConnectTimeout,
                                          ReceiveTimeout,
                                          SendTimeout,
                                          TransmissionRetryDelay,
                                          MaxNumberOfRetries,
                                          InternalBufferSize,

                                          DisableLogging,
                                          LoggingPath,
                                          LoggingContext,
                                          LogfileCreator,
                                          HTTPLogger,

                                          DNSClient,
                                          Logger,
                                          LoggerFactory

                                      );

            // Over HTTP/1.1 and its Upgrade unless said otherwise: over HTTP/2 and its
            // extended CONNECT (RFC 8441), or over whichever of the two the server chooses.
            if (WebSocketOver.HasValue)
                ocppWebSocketClient.WebSocketOver = WebSocketOver.Value;

            #endregion

            #region Wire On(JSON/Binary)MessageReceived

            ocppWebSocketClient.OnJSONMessageReceived += (requestTimestamp,
                                                          wwcpWebSocketClient,
                                                          webSocketClientConnection,
                                                          eventTrackingId,
                                                          messageTimestamp,
                                                          sourceNodeId,
                                                          jsonMessage,
                                                          cancellationToken) =>

                OCPP.IN.ProcessJSONMessage(
                    messageTimestamp,
                    webSocketClientConnection,
                    sourceNodeId,
                    jsonMessage,
                    eventTrackingId,
                    cancellationToken
                );


            // A binary frame that is not CBOR - of the binary format of the BinaryDataStreams
            // extension - as the WebSocket client has it: CBOR is told of as CBOR, below.
            ocppWebSocketClient.OnBinaryMessageReceived += (timestamp,
                                                            webSocketClient,
                                                            webSocketClientConnection,
                                                            frame,
                                                            eventTrackingId,
                                                            binaryMessage,
                                                            cancellationToken) =>

                cloud.charging.open.protocols.OCPP.WebSockets.OCPPSubprotocols.SpeaksCBOR(webSocketClientConnection) || binaryMessage.Length == 0

                    ? Task.CompletedTask

                    : OCPP.IN.ProcessBinaryMessage(
                          timestamp,
                          webSocketClientConnection,
                          webSocketClientConnection.TryGetCustomDataAs<NetworkingNode_Id>(WWCP.WebSockets.WebSocketKeys.NetworkingNodeId) ?? NetworkingNode_Id.Zero,
                          binaryMessage,
                          eventTrackingId,
                          cancellationToken
                      );


            ocppWebSocketClient.OnCBORMessageReceived += (requestTimestamp,
                                                          wwcpWebSocketClient,
                                                          webSocketClientConnection,
                                                          eventTrackingId,
                                                          messageTimestamp,
                                                          sourceNodeId,
                                                          cborMessage,
                                                          cancellationToken) =>

                OCPP.IN.ProcessCBORMessage(
                    messageTimestamp,
                    webSocketClientConnection,
                    sourceNodeId,
                    cborMessage,
                    eventTrackingId,
                    cancellationToken
                );

            #endregion

            return await ConnectWebSocketClient(

                             ocppWebSocketClient,

                             NextHopNetworkingNodeId,
                             RoutingNetworkingNodeIds,
                             EventTrackingId,
                             CancellationToken,
                             HandshakeTimeout: HandshakeTimeout

                         );

            //wwcpWebSocketClients.Add(ocppWebSocketClient);

            //var connectResponse = await ocppWebSocketClient.Connect(
            //                                EventTrackingId:      EventTrackingId ?? EventTracking_Id.New,
            //                                RequestTimeout:       RequestTimeout,
            //                                MaxNumberOfRetries:   MaxNumberOfRetries,
            //                                HTTPRequestBuilder:   (httpRequestBuilder) => {
            //                                                          if (NetworkingMode == NetworkingNode.NetworkingMode.OverlayNetwork)
            //                                                              httpRequestBuilder.SetHeaderField(OCPPAdapter.X_OCPP_NetworkingMode, NetworkingMode.ToString());
            //                                                      },
            //                                CancellationToken:    CancellationToken
            //                            );

            //if (connectResponse.Item2.HTTPStatusCode == HTTPStatusCode.SwitchingProtocols &&
            //    connectResponse.Item1 is not null)
            //{

            //    if (NextHopNetworkingNodeId is not null)
            //    {

            //        connectResponse.Item1.TryAddCustomData(
            //            OCPPAdapter.NetworkingNodeId_WebSocketKey,
            //            NextHopNetworkingNodeId
            //        );

            //        OCPP.Routing.AddOrUpdateStaticRouting(
            //            NextHopNetworkingNodeId.Value,
            //            ocppWebSocketClient,
            //            0,
            //            1,
            //            Timestamp.Now
            //        );

            //    }

            //    if (RoutingNetworkingNodeIds is not null && RoutingNetworkingNodeIds.Any())
            //        OCPP.Routing.AddOrUpdateStaticRouting(
            //            RoutingNetworkingNodeIds,
            //            ocppWebSocketClient,
            //            0,
            //            1,
            //            Timestamp.Now
            //        );

            //}

            //return connectResponse.Item2;

        }

        #endregion

        #region AttachWebSocketServer(...)

        /// <summary>
        /// Create a new central system for testing using HTTP/WebSocket.
        /// </summary>
        /// <param name="HTTPServiceName">An optional identification string for the HTTP server.</param>
        /// <param name="IPAddress">An IP address to listen on.</param>
        /// <param name="TCPPort">An optional TCP port for the HTTP server.</param>
        /// <param name="Description">An optional description of this HTTP WebSocket service.</param>
        /// 
        /// <param name="AutoStart">Start the server immediately.</param>
        public override OCPP.WebSockets.OCPPWebSocketServer

            AttachWebSocketServer(String?                                                         HTTPServiceName              = DefaultHTTPServiceName,
                                  IPAddress?                                                     IPAddress                    = null,
                                  IPPort?                                                         TCPPort                      = null,
                                  I18NString?                                                     Description                  = null,

                                  Boolean                                                         RequireAuthentication        = true,
                                  IEnumerable<String>?                                            SecWebSocketProtocols        = null,
                                  SubprotocolSelectorDelegate?                                    SubprotocolSelector          = null,
                                  Boolean                                                         DisableWebSocketPings        = false,
                                  TimeSpan?                                                       WebSocketPingEvery           = null,
                                  TimeSpan?                                                       SlowNetworkSimulationDelay   = null,

                                  ServerCertificateSelectorDelegate?                              ServerCertificateSelector    = null,
                                  RemoteTLSClientCertificateValidationHandler<ITCPServer>?        ClientCertificateValidator   = null,
                                  LocalCertificateSelectionHandler?                               LocalCertificateSelector     = null,
                                  SslProtocols?                                                   AllowedTLSProtocols          = null,
                                  Boolean?                                                        ClientCertificateRequired    = null,
                                  Boolean?                                                        CheckCertificateRevocation   = null,

                                  Boolean?                                                        ServerThreadIsBackground     = null,
                                  //ConnectionIdBuilder?                                            ConnectionIdBuilder          = null,
                                  TimeSpan?                                                       ConnectionTimeout            = null,
                                  UInt32?                                                         MaxClientConnections         = null,

                                  Boolean                                                         AutoStart                    = true)

        {

            #region Create new OCPP WebSocket server

            var ocppWebSocketServer = new OCPP.WebSockets.OCPPWebSocketServer(

                                          this,

                                          HTTPServiceName ?? DefaultHTTPServiceName,
                                          IPAddress,
                                          TCPPort,
                                          Description,

                                          RequireAuthentication,
                                          SecWebSocketProtocols ?? [
                                                                      "ocpp2.0.1",
                                                                       Version.WebSocketSubProtocolId,
                                                                       Version.WebSocketSubProtocolIdCBOR
                                                                   ],
                                          SubprotocolSelector,
                                          DisableWebSocketPings,
                                          WebSocketPingEvery,
                                          SlowNetworkSimulationDelay,

                                          ServerCertificateSelector,
                                          ClientCertificateValidator,
                                          LocalCertificateSelector,
                                          AllowedTLSProtocols,
                                          ClientCertificateRequired,
                                          CheckCertificateRevocation,

                                          ServerThreadIsBackground,
                                          //ConnectionIdBuilder,
                                          ConnectionTimeout,
                                          MaxClientConnections,

                                          DNSClient,
                                          AutoStart: false

                                      );

            #endregion

            #region Wire On(JSON/Binary)MessageReceived with OCPP Adapter

            ocppWebSocketServer.OnJSONMessageReceived2 += (requestTimestamp,
                                                           wwcpWebSocketServer,
                                                           webSocketServerConnection,
                                                           messageTimestamp,
                                                           eventTrackingId,
                                                           sourceNodeId,
                                                           jsonMessage,
                                                           cancellationToken) =>

                OCPP.IN.ProcessJSONMessage(
                    messageTimestamp,
                    webSocketServerConnection,
                    sourceNodeId,
                    jsonMessage,
                    eventTrackingId,
                    cancellationToken
                );


            // A binary frame that is not CBOR - of the binary format of the BinaryDataStreams
            // extension - as the WebSocket server has it: CBOR is told of as CBOR, below.
            ocppWebSocketServer.OnBinaryMessageReceived += (timestamp,
                                                            webSocketServer,
                                                            webSocketServerConnection,
                                                            frame,
                                                            eventTrackingId,
                                                            binaryMessage,
                                                            cancellationToken) =>

                cloud.charging.open.protocols.OCPP.WebSockets.OCPPSubprotocols.SpeaksCBOR(webSocketServerConnection) || binaryMessage.Length == 0

                    ? Task.CompletedTask

                    : OCPP.IN.ProcessBinaryMessage(
                          timestamp,
                          webSocketServerConnection,
                          webSocketServerConnection.TryGetCustomDataAs<NetworkingNode_Id>(WWCP.WebSockets.WebSocketKeys.NetworkingNodeId) ?? NetworkingNode_Id.Zero,
                          binaryMessage,
                          eventTrackingId,
                          cancellationToken
                      );


            ocppWebSocketServer.OnCBORMessageReceived2 += (requestTimestamp,
                                                           wwcpWebSocketServer,
                                                           webSocketServerConnection,
                                                           messageTimestamp,
                                                           eventTrackingId,
                                                           sourceNodeId,
                                                           cborMessage,
                                                           cancellationToken) =>

                OCPP.IN.ProcessCBORMessage(
                    messageTimestamp,
                    webSocketServerConnection,
                    sourceNodeId,
                    cborMessage,
                    eventTrackingId,
                    cancellationToken
                );

            #endregion


            WireWebSocketServer(ocppWebSocketServer);

            if (AutoStart)
                ocppWebSocketServer.Start();

            return ocppWebSocketServer;

        }

        #endregion


        #region (protected) SSH: OCPP versions, and incoming messages

        /// <summary>
        /// OCPP 2.1 first, then 2.0.1 - as over HTTP WebSockets.
        /// </summary>
        protected override IEnumerable<String> DefaultOCPPSubprotocols
            => [ Version.WebSocketSubProtocolId, "ocpp2.0.1" ];

        /// <summary>
        /// A server takes OCPP 2.1 as CBOR as well: whoever calls chooses between the two.
        /// </summary>
        protected override IEnumerable<String> DefaultOCPPServerSubprotocols
            => [ Version.WebSocketSubProtocolId, "ocpp2.0.1", Version.WebSocketSubProtocolIdCBOR ];

        /// <summary>
        /// A JSON message that came over SSH goes where one over an HTTP WebSocket goes.
        /// </summary>
        protected override Task ProcessIncomingJSONMessage(IMessageConnection  Connection,
                                                           DateTimeOffset      MessageTimestamp,
                                                           NetworkingNode_Id   SourceNodeId,
                                                           JArray              JSONMessage,
                                                           EventTracking_Id    EventTrackingId,
                                                           CancellationToken   CancellationToken)

            => OCPP.IN.ProcessJSONMessage(
                   MessageTimestamp,
                   Connection,
                   SourceNodeId,
                   JSONMessage,
                   EventTrackingId,
                   CancellationToken
               );

        /// <summary>
        /// A binary message that came over SSH goes where one over an HTTP WebSocket goes.
        /// </summary>
        protected override Task ProcessIncomingBinaryMessage(IMessageConnection  Connection,
                                                             DateTimeOffset      MessageTimestamp,
                                                             NetworkingNode_Id   SourceNodeId,
                                                             Byte[]              BinaryMessage,
                                                             EventTracking_Id    EventTrackingId,
                                                             CancellationToken   CancellationToken)

            => OCPP.IN.ProcessBinaryMessage(
                   MessageTimestamp,
                   Connection,
                   SourceNodeId,
                   BinaryMessage,
                   EventTrackingId,
                   CancellationToken
               );

        #endregion

        #region (protected override) ProcessIncomingCBORMessage(Connection, MessageTimestamp, SourceNodeId, CBORMessage, EventTrackingId, CancellationToken)

        /// <summary>
        /// A CBOR message that came over SSH, decoded: for this node's OCPP adapter.
        /// </summary>
        protected override Task ProcessIncomingCBORMessage(IMessageConnection  Connection,
                                                           DateTimeOffset      MessageTimestamp,
                                                           NetworkingNode_Id   SourceNodeId,
                                                           CBORValue           CBORMessage,
                                                           EventTracking_Id    EventTrackingId,
                                                           CancellationToken   CancellationToken)

            => OCPP.IN.ProcessCBORMessage(
                   MessageTimestamp,
                   Connection,
                   SourceNodeId,
                   CBORMessage,
                   EventTrackingId,
                   CancellationToken
               );

        #endregion


        #region (protected override) DoMaintenanceAsync(State)

        /// <summary>
        /// Look after the routes of this node, too.
        /// </summary>
        protected override async Task DoMaintenanceAsync(Object? State)
        {

            await base.DoMaintenanceAsync(State);

            await OCPP.DynamicRouting.Maintain();

        }

        #endregion

        #region (Timer) DoMaintenance(State)

        //protected override async Task DoMaintenanceAsync(Object State)
        //{

        //    await Task.Delay(1);

        //    if (Timestamp.Now > lastRoutesBroadcast + TimeSpan.FromSeconds(10))
        //    {

        //        lastRoutesBroadcast = Timestamp.Now;

        //        var routes = Routing.GetNetworkRoutingInformation();
        //        if (routes.Any())
        //        {

        //        //    var notifyNetworkTopologyMessage = new NotifyNetworkTopologyMessage(
        //        //                                           Destination:                  SourceRouting.Broadcast,
        //        //                                           NetworkTopologyInformation:   new NetworkTopologyInformation(
        //        //                                                                             RoutingNode:  Id,
        //        //                                                                             Routes:       routes,
        //        //                                                                             NotBefore:    null,
        //        //                                                                             NotAfter:     null,
        //        //                                                                             Priority:     null
        //        //                                                                         )
        //        //                                       );

        //        //    var rr = OCPP.OUT.NotifyNetworkTopology(notifyNetworkTopologyMessage);

        //        }

        //    }

        //}

        #endregion


        #region LogEvent(OCPPIO, Logger, LogHandler, ...)

        //public async Task LogEvent<TDelegate>(String                                             OCPPIO,
        //                                      TDelegate?                                         Logger,
        //                                      Func<TDelegate, Task>                              LogHandler,
        //                                      [CallerArgumentExpression(nameof(Logger))] String  EventName     = "",
        //                                      [CallerMemberName()]                       String  OCPPCommand   = "")

        //    where TDelegate : Delegate

        //{
        //    if (Logger is not null)
        //    {
        //        try
        //        {

        //            await Task.WhenAll(
        //                      Logger.GetInvocationList().
        //                             OfType<TDelegate>().
        //                             Select(LogHandler)
        //                  );

        //        }
        //        catch (Exception e)
        //        {
        //            await HandleErrors(OCPPIO, $"{OCPPCommand}.{EventName}", e);
        //        }
        //    }
        //}

        #endregion

        #region (virtual) HandleErrors(Module, Caller, ErrorResponse)

        //public virtual Task HandleErrors(String  Module,
        //                                 String  Caller,
        //                                 String  ErrorResponse)
        //{

        //    DebugX.Log($"{Module}.{Caller}: {ErrorResponse}");

        //    return Task.CompletedTask;

        //}

        #endregion

        #region (virtual) HandleErrors(Module, Caller, ExceptionOccurred)

        //public virtual Task HandleErrors(String     Module,
        //                                 String     Caller,
        //                                 Exception  ExceptionOccurred)
        //{

        //    DebugX.LogException(ExceptionOccurred, Caller);

        //    return Task.CompletedTask;

        //}

        #endregion


    }

}
