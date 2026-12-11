﻿/*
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

using NUnit.Framework;
using NUnit.Framework.Legacy;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.DNS;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.NetworkingNode;
using cloud.charging.open.protocols.OCPPv2_1.LocalController;
using cloud.charging.open.protocols.OCPPv2_1.WebSockets;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.WebSockets;
using cloud.charging.open.protocols.OCPP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.OverlayNetworking.OverlayNetwork.Default
{

    /// <summary>
    /// An OCPP Overlay Network consisting of a charging station connected to a local controller using normal networking mode and
    /// the local controller connected to the CSMS using the networking extensions.
    /// </summary>
    public abstract class ADefaultOverlayNetwork
    {

        #region Data

        protected TestCSMSNode?                 CSMS;

        protected OCPPWebSocketServer?          csmsWSServer;

        protected List<LogJSONRequest>          csmsWebSocketJSONMessagesReceived                        = [];
        protected List<LogDataJSONResponse>     csmsWebSocketJSONMessageResponsesSent                    = [];
        protected List<LogJSONRequest>          csmsWebSocketJSONMessagesSent                            = [];
        protected List<LogDataJSONResponse>     csmsWebSocketJSONMessageResponsesReceived                = [];

        protected List<LogBinaryRequest>        csmsWebSocketBinaryMessagesReceived                      = [];
        protected List<LogDataBinaryResponse>   csmsWebSocketBinaryMessageResponsesSent                  = [];
        protected List<LogBinaryRequest>        csmsWebSocketBinaryMessagesSent                          = [];
        protected List<LogDataBinaryResponse>   csmsWebSocketBinaryMessageResponsesReceived              = [];

        protected KeyPair?                      csmsKeyPair;

        // -------------------------------------------------------------------------------------------------------

        protected TestLocalControllerNode?      localController;

        protected OCPPWebSocketServer?          lcOCPPWebSocketServer;

        protected List<LogJSONRequest>          networkingNodeWebSocketJSONMessagesReceived              = [];
        protected List<LogDataJSONResponse>     networkingNodeWebSocketJSONMessageResponsesSent          = [];
        protected List<LogJSONRequest>          networkingNodeWebSocketJSONMessagesSent                  = [];
        protected List<LogDataJSONResponse>     networkingNodeWebSocketJSONMessageResponsesReceived      = [];

        protected List<LogBinaryRequest>        networkingNodeWebSocketBinaryMessagesReceived            = [];
        protected List<LogDataBinaryResponse>   networkingNodeWebSocketBinaryMessageResponsesSent        = [];
        protected List<LogBinaryRequest>        networkingNodeWebSocketBinaryMessagesSent                = [];
        protected List<LogDataBinaryResponse>   networkingNodeWebSocketBinaryMessageResponsesReceived    = [];

        protected KeyPair?                      localControllerKeyPair;

        // -------------------------------------------------------------------------------------------------------

        protected TestChargingStationNode?      chargingStation;

        protected List<LogJSONRequest>          chargingStation1WebSocketJSONMessagesReceived             = [];
        protected List<LogDataJSONResponse>     chargingStation1WebSocketJSONMessageResponsesSent         = [];
        protected List<LogJSONRequest>          chargingStation1WebSocketJSONMessagesSent                 = [];
        protected List<LogDataJSONResponse>     chargingStation1WebSocketJSONMessageResponsesReceived     = [];

        protected List<LogBinaryRequest>        chargingStation1WebSocketBinaryMessagesReceived           = [];
        protected List<LogDataBinaryResponse>   chargingStation1WebSocketBinaryMessageResponsesSent       = [];
        protected List<LogBinaryRequest>        chargingStation1WebSocketBinaryMessagesSent               = [];
        protected List<LogDataBinaryResponse>   chargingStation1WebSocketBinaryMessageResponsesReceived   = [];

        protected KeyPair?                      chargingStationKeyPair;

        #endregion

        #region Properties

        /// <summary>
        /// How the charging station and the local controller write their messages:
        /// what the charging station offers the local controller.
        /// </summary>
        protected virtual MessageEncodings Downlink
            => MessageEncodings.JSON;

        /// <summary>
        /// How the local controller and the CSMS write their messages: what the local
        /// controller offers the CSMS.
        /// </summary>
        protected virtual MessageEncodings Uplink
            => MessageEncodings.JSON;

        /// <summary>
        /// The networking mode the local controller connects to the CSMS in: the overlay network, unless a fixture
        /// says otherwise.
        /// </summary>
        protected virtual NetworkingMode UplinkNetworkingMode
            => NetworkingMode.OverlayNetwork;

        #endregion

        #region (private static) Agreed(Encoding)

        private static String Agreed(MessageEncodings Encoding)

            => Encoding == MessageEncodings.JSON
                   ? Version.WebSocketSubProtocolId
                   : Version.WebSocketSubProtocolIdCBOR;

        #endregion

        #region TheConnectionsSpeakWhatTheyShall()

        /// <summary>
        /// Both connections agreed on what the fixture asked for - or a fixture for
        /// CBOR ran its tests over JSON, and proved nothing.
        /// </summary>
        [Test]
        public void TheConnectionsSpeakWhatTheyShall()
        {

            Assert.Multiple(() => {

                Assert.That(chargingStation!.WWCPWebSocketClients.OfType<WWCPWebSocketClient>().Single().WebSocketClientConnection?.Subprotocol,
                            Is.EqualTo(Agreed(Downlink)),
                            "Between the charging station and the local controller");

                Assert.That(localController!.WWCPWebSocketClients.OfType<WWCPWebSocketClient>().Single().WebSocketClientConnection?.Subprotocol,
                            Is.EqualTo(Agreed(Uplink)),
                            "Between the local controller and the CSMS");

            });

        }

        #endregion


        #region SetupOnce()

        [OneTimeSetUp]
        public async Task SetupOnce()
        {

            #region Init

            Timestamp.Reset();

            var dnsClient   = new DNSClient(
                                  SearchForIPv6DNSServers: false,
                                  SearchForIPv4DNSServers: false
                              );

            #endregion

            #region Create the CSMS

            CSMS = new TestCSMSNode(
                       Id:                      NetworkingNode_Id.Parse("csms01"),
                       VendorName:              "GraphDefined",
                       Model:                   "CSMS M.1",
                       //HTTPUploadPort:          IPPort.Parse(9100),
                       HTTPAPI_Disabled:          true,
                       HTTPDownloadAPI_Disabled:  true,
                       HTTPUploadAPI_Disabled:    true,
                       WebPaymentsAPI_Disabled:   true,
                       WebAPI_Disabled:           true,
                       DNSClient:               dnsClient
                   );

            Assert.That(CSMS, Is.Not.Null);

            #region Define signature policy

            csmsKeyPair = ECCKeyPair.GenerateKeys()!;

            // The local controller sends what it forwards on under request ids of its own, so a
            // signature binds a nonce instead of the message id (white paper "Signed OCPP
            // Messages and Signer Roles", section 4.3).
            CSMS.OCPP.SignaturePolicy.NonceInsteadOfMessageId = true;

            CSMS.OCPP.SignaturePolicy.AddVerificationRule(JSONContext.OCPP.Any,
                                                          VerificationRuleActions. VerifyAll);

            CSMS.OCPP.SignaturePolicy.AddSigningRule     (JSONContext.OCPP.Any,
                                                          KeyPair:                 csmsKeyPair!,
                                                          UserIdGenerator:         (signableMessage) => "csms001",
                                                          DescriptionGenerator:    (signableMessage) => I18NString.Create("Just a CSMS test!"),
                                                          TimestampGenerator:      (signableMessage) => Timestamp.Now);

            #endregion

            #region Attach HTTP WebSocket Server

            csmsWSServer = CSMS.AttachWebSocketServer(
                               HTTPServiceName:         $"GraphDefined OCPP {Version.String} HTTP/WebSocket/JSON CSMS API",
                               TCPPort:                 null,   // Random port!
                               RequireAuthentication:   true,
                               DisableWebSocketPings:   true,
                               AutoStart:               true
                           );

            Assert.That(csmsWSServer, Is.Not.Null);

            #endregion


            //csmsWSServer.OnTextMessageReceived         += (timestamp, webSocketServer, webSocketConnection, eventTrackingId, requestMessage, cancellationToken) => {
            //    csmsWebSocketJSONMessagesReceived.        Add(new LogJSONRequest(timestamp, JArray.Parse(requestMessage)));
            //    return Task.CompletedTask;
            //};

            //csmsWSServer.OnJSONMessageResponseSent     += (timestamp, webSocketServer, webSocketConnection, networkingNodeId, networkPath, eventTrackingId, requestTimestamp, jsonRequestMessage, binaryRequestMessage, responseTimestamp, responseMessage, cancellationToken) => {
            //    csmsWebSocketJSONMessageResponsesSent.    Add(new LogDataJSONResponse(requestTimestamp, jsonRequestMessage, binaryRequestMessage, responseTimestamp, responseMessage ?? []));
            //    return Task.CompletedTask;
            //};

            //csmsWSServer.OnTextMessageSent             += (timestamp, webSocketServer, webSocketConnection, eventTrackingId, requestMessage, cancellationToken) => {
            //    csmsWebSocketJSONMessagesSent.            Add(new LogJSONRequest(timestamp, JArray.Parse(requestMessage)));
            //    return Task.CompletedTask;
            //};

            //csmsWSServer.OnJSONMessageResponseReceived += (timestamp, webSocketServer, webSocketConnection, networkingNodeId, networkPath, eventTrackingId, requestTimestamp, jsonRequestMessage, binaryRequestMessage, responseTimestamp, responseMessage, cancellationToken) => {
            //    csmsWebSocketJSONMessageResponsesReceived.Add(new LogDataJSONResponse(requestTimestamp, jsonRequestMessage, binaryRequestMessage, responseTimestamp, responseMessage ?? []));
            //    return Task.CompletedTask;
            //};

            #endregion

            #region Create the Networking Node

            localController = new TestLocalControllerNode(
                                 Id:                      NetworkingNode_Id.Parse("nn01"),
                                 VendorName:              "GraphDefined OEM #1",
                                 Model:                   "VCP.1",
                                 Description:             I18NString.Create(Languages.en, "Our first virtual networking node!"),
                                 SerialNumber:            "SN-NN0001",
                                 SoftwareVersion:         "v0.1",
                                 Modem:                   new Modem(
                                                              ICCID:   "0001",
                                                              IMSI:    "1112"
                                                          ),
                                 DisableSendHeartbeats:   true,

                                 //HTTPBasicAuth:           new Tuple<String, String>("GDNN001", "1234"),
                                 HTTPAPI_Disabled:          true,
                                 HTTPDownloadAPI_Disabled:  true,
                                 HTTPUploadAPI_Disabled:    true,
                                 WebAPI_Disabled:           true,
                                 DNSClient:               dnsClient
                             );

            Assert.That(localController, Is.Not.Null);

            #region Define signature policy

            localControllerKeyPair = ECCKeyPair.GenerateKeys()!;

            // As the CSMS: the local controller forwards under request ids of its own.
            localController.OCPP.SignaturePolicy.NonceInsteadOfMessageId = true;

            localController.OCPP.SignaturePolicy.AddSigningRule     (JSONContext.OCPP.Any,
                                                                    KeyPair:                 localControllerKeyPair!,
                                                                    UserIdGenerator:         (signableMessage) => "nn001",
                                                                    DescriptionGenerator:    (signableMessage) => I18NString.Create("Just a networking node test!"),
                                                                    TimestampGenerator:      (signableMessage) => Timestamp.Now);

            localController.OCPP.SignaturePolicy.AddVerificationRule(JSONContext.OCPP.Any,
                                                                    VerificationRuleActions. VerifyAll);

            #endregion

            #region Attach HTTP WebSocket Server

            lcOCPPWebSocketServer = localController.AttachWebSocketServer(
                                        HTTPServiceName:         $"GraphDefined OCPP {Version.String} Networking Node HTTP/WebSocket/JSON API",
                                        TCPPort:                 null,   // Random port!
                                        DisableWebSocketPings:   true,
                                        AutoStart:               true
                                    );

            Assert.That(lcOCPPWebSocketServer, Is.Not.Null);

            #endregion

            #region Connect to CSMS

            CSMS.WWCPWebSocketServers.ForEach(wss => wss.AddOrUpdateHTTPBasicAuth(localController.Id, "1234abcd"));

            var connectionSetupResponse1 = await localController.ConnectOCPPWebSocketClient(
                                                     NextHopNetworkingNodeId:  NetworkingNode_Id.CSMS,
                                                     RemoteURL:                URL.Parse($"http://127.0.0.1:{csmsWSServer.IPPort}/{localController.Id}"),
                                                     HTTPAuthentication:       HTTPBasicAuthentication.Create(localController.Id.ToString(), "1234abcd"),
                                                     SecWebSocketProtocols:    OCPPSubprotocols.Offer([ Version.WebSocketSubProtocolId ], Uplink),
                                                     DisableWebSocketPings:    true,
                                                     NetworkingMode:           UplinkNetworkingMode,
                                                     HandshakeTimeout:         Handshakes.Within
                                                 );

            Assert.That(connectionSetupResponse1, Is.Not.Null);

            // HTTP/1.1 101 Switching Protocols
            // Date:                    Mon, 02 Apr 2023 15:55:18 GMT
            // Server:                  GraphDefined OCPP v2.0.1 HTTP/WebSocket/JSON CSMS API
            // Connection:              Upgrade
            // Upgrade:                 websocket
            // Sec-WebSocket-Accept:    HSmrc0sMlYUkAGmm5OPpG2HaGWk=
            // Sec-WebSocket-Protocol:  ocpp2.0.1
            // Sec-WebSocket-Version:   13

            Assert.That(connectionSetupResponse1.HTTPStatusCode, Is.EqualTo(HTTPStatusCode.SwitchingProtocols));
            Assert.That(connectionSetupResponse1.Server, Is.EqualTo($"GraphDefined OCPP {Version.String} HTTP/WebSocket/JSON CSMS API"));
            Assert.That(connectionSetupResponse1.Connection, Is.EqualTo(ConnectionType.Upgrade));
            Assert.That(connectionSetupResponse1.Upgrade, Is.EqualTo("websocket"));
            Assert.That(connectionSetupResponse1.SecWebSocketProtocol!.Contains(Agreed(Uplink)), Is.True);
            Assert.That(connectionSetupResponse1.SecWebSocketVersion, Is.EqualTo("13"));

            #endregion


            //networkingNode.OCPP.IN.OnTextMessageReceived         += async (timestamp, webSocketServer, webSocketConnection, webSocketFrame, eventTrackingId, message, cancellationToken) => {
            //    networkingNode1WebSocketJSONMessagesReceived.        Add(new LogJSONRequest(timestamp, JArray.Parse(message)));
            //};

            //networkingNode1WebSocketClient.OnJSONMessageResponseSent     += async (timestamp, client, eventTrackingId, requestTimestamp, jsonRequestMessage, binaryRequestMessage, responseTimestamp, responseMessage) => {
            //    networkingNode1WebSocketJSONMessageResponsesSent.    Add(new LogDataJSONResponse(requestTimestamp, jsonRequestMessage, binaryRequestMessage, responseTimestamp, responseMessage));
            //};

            //networkingNode1WebSocketClient.OnTextMessageSent             += async (timestamp, webSocketServer, webSocketConnection, webSocketFrame, eventTrackingId, message, cancellationToken) => {
            //    networkingNode1WebSocketJSONMessagesSent.            Add(new LogJSONRequest(timestamp, JArray.Parse(message)));
            //};

            //networkingNode1WebSocketClient.OnJSONMessageResponseReceived += async (timestamp, client, eventTrackingId, requestTimestamp, jsonRequestMessage, binaryRequestMessage, responseTimestamp, responseMessage) => {
            //    networkingNode1WebSocketJSONMessageResponsesReceived.Add(new LogDataJSONResponse(requestTimestamp, jsonRequestMessage, binaryRequestMessage, responseTimestamp, responseMessage));
            //};

            #endregion

            #region Create the Charging Station

            chargingStation = new TestChargingStationNode(
                                   Id:                      NetworkingNode_Id.Parse("GD-CP001"),
                                   VendorName:              "GraphDefined OEM #1",
                                   Model:                   "VCP.1",
                                   Description:             I18NString.Create(Languages.en, "Our first virtual charging station!"),
                                   SerialNumber:            "SN-CS0001",
                                   FirmwareVersion:         "v0.1",
                                   Modem:                   new Modem(
                                                                ICCID:   "0000",
                                                                IMSI:    "1111"
                                                            ),
                                   EVSEs:                   [
                                                                new EVSESpec(
                                                                    AdminStatus:         OperationalStatus.Operative,
                                                                    ConnectorTypes:      [ ConnectorType.sType2 ],
                                                                    MeterType:           "MT1",
                                                                    MeterSerialNumber:   "MSN1",
                                                                    MeterPublicKey:      "MPK1"
                                                                )
                                                            ],
                                   UplinkEnergyMeter:       new Energy_Meter(
                                                                Id:             OCPP.EnergyMeter_Id.Parse("SN-EN0001"),
                                                                Model:          "Virtual Energy Meter",
                                                                SerialNumber:   "SN-EN0001"
                                                                //PublicKeys:     [ ECCPublicKey.ParseASN1("0xcafebabe") ]
                                                            ),
                                   DisableSendHeartbeats:   true,

                                   //HTTPBasicAuth:           new Tuple<String, String>("OLI_001", "1234"),
                                   //HTTPBasicAuth:           new Tuple<String, String>("GD001", "1234"),
                                   HTTPAPI_Disabled:  true,
                                   WebAPI_Disabled:   true,
                                   DNSClient:               dnsClient
                               );

            Assert.That(chargingStation, Is.Not.Null);

            #region Define signature policy

            chargingStationKeyPair = ECCKeyPair.GenerateKeys()!;

            // As the CSMS: the local controller forwards under request ids of its own.
            chargingStation.OCPP.SignaturePolicy.NonceInsteadOfMessageId = true;

            chargingStation.OCPP.SignaturePolicy.AddSigningRule     (JSONContext.OCPP.Any,
                                                                     KeyPair:                 localControllerKeyPair!,
                                                                     UserIdGenerator:         (signableMessage) => "cs001",
                                                                     DescriptionGenerator:    (signableMessage) => I18NString.Create("Just a networking node test!"),
                                                                     TimestampGenerator:      (signableMessage) => Timestamp.Now);

            chargingStation.OCPP.SignaturePolicy.AddVerificationRule(JSONContext.OCPP.Any,
                                                                     VerificationRuleActions. VerifyAll);

            #endregion

            #region Connect to networking node

            lcOCPPWebSocketServer.AddOrUpdateHTTPBasicAuth(chargingStation.Id, "1234abcd");

            var connectionSetupResponse2  = await chargingStation.ConnectOCPPWebSocketClient(
                                                      NextHopNetworkingNodeId:  NetworkingNode_Id.CSMS,
                                                      RemoteURL:                URL.Parse("http://127.0.0.1:" + lcOCPPWebSocketServer.IPPort.ToString() + "/" + chargingStation.Id),
                                                      HTTPAuthentication:       HTTPBasicAuthentication.Create(chargingStation.Id.ToString(), "1234abcd"),
                                                      SecWebSocketProtocols:    OCPPSubprotocols.Offer([ Version.WebSocketSubProtocolId ], Downlink),
                                                      DisableWebSocketPings:    true,
                                                      HandshakeTimeout:         Handshakes.Within
                                                  );

            Assert.That(connectionSetupResponse2, Is.Not.Null);

            // HTTP/1.1 101 Switching Protocols
            // Date:                    Mon, 02 Apr 2023 15:55:18 GMT
            // Server:                  GraphDefined OCPP v2.0.1 HTTP/WebSocket/JSON CSMS API
            // Connection:              Upgrade
            // Upgrade:                 websocket
            // Sec-WebSocket-Accept:    HSmrc0sMlYUkAGmm5OPpG2HaGWk=
            // Sec-WebSocket-Protocol:  ocpp2.0.1
            // Sec-WebSocket-Version:   13

            Assert.That(connectionSetupResponse2.HTTPStatusCode, Is.EqualTo(HTTPStatusCode.SwitchingProtocols));
            Assert.That(connectionSetupResponse2.Server, Is.EqualTo($"GraphDefined OCPP {Version.String} Networking Node HTTP/WebSocket/JSON API"));
            Assert.That(connectionSetupResponse2.Connection, Is.EqualTo(ConnectionType.Upgrade));
            Assert.That(connectionSetupResponse2.Upgrade, Is.EqualTo("websocket"));
            Assert.That(connectionSetupResponse2.SecWebSocketProtocol!.Contains(Agreed(Downlink)), Is.True);
            Assert.That(connectionSetupResponse2.SecWebSocketVersion, Is.EqualTo("13"));

            #endregion


            //var chargingStation1WebSocketClient = chargingStation.CSClient as ChargingStationWSClient;
            //ClassicAssert.IsNotNull(chargingStation1WebSocketClient);

            //if (chargingStation1WebSocketClient is not null)
            //{

            //    chargingStation1WebSocketClient.OnTextMessageReceived         += async (timestamp, webSocketServer, webSocketConnection, webSocketFrame, eventTrackingId, message, cancellationToken) => {
            //        chargingStation1WebSocketJSONMessagesReceived.        Add(new LogJSONRequest(timestamp, JArray.Parse(message)));
            //    };

            //    chargingStation1WebSocketClient.OnJSONMessageResponseSent     += async (timestamp, client, eventTrackingId, requestTimestamp, jsonRequestMessage, binaryRequestMessage, responseTimestamp, responseMessage) => {
            //        chargingStation1WebSocketJSONMessageResponsesSent.    Add(new LogDataJSONResponse(requestTimestamp, jsonRequestMessage, binaryRequestMessage, responseTimestamp, responseMessage));
            //    };

            //    chargingStation1WebSocketClient.OnTextMessageSent             += async (timestamp, webSocketServer, webSocketConnection, webSocketFrame, eventTrackingId, message, cancellationToken) => {
            //        chargingStation1WebSocketJSONMessagesSent.            Add(new LogJSONRequest(timestamp, JArray.Parse(message)));
            //    };

            //    chargingStation1WebSocketClient.OnJSONMessageResponseReceived += async (timestamp, client, eventTrackingId, requestTimestamp, jsonRequestMessage, binaryRequestMessage, responseTimestamp, responseMessage) => {
            //        chargingStation1WebSocketJSONMessageResponsesReceived.Add(new LogDataJSONResponse(requestTimestamp, jsonRequestMessage, binaryRequestMessage, responseTimestamp, responseMessage));
            //    };

            //}

            #endregion

        }

        #endregion

        #region SetupEachTest()

        [SetUp]
        public void SetupEachTest()
        {

        }

        #endregion

        #region ShutdownEachTest()

        [TearDown]
        public void ShutdownEachTest()
        {

        }

        #endregion

        #region (protected static) Until(Condition, Timeout = null)

        /// <summary>
        /// Wait until the given condition holds, 10 seconds at most.
        /// The handlers counting what a node sent run after it was sent, and a
        /// loaded machine may schedule them after the answer reached the test.
        /// </summary>
        /// <param name="Condition">The condition to wait for.</param>
        /// <param name="Timeout">How long to wait at most, 10 seconds by default.</param>
        protected static async Task Until(Func<Boolean>  Condition,
                                          TimeSpan?      Timeout   = null)
        {

            var waited = System.Diagnostics.Stopwatch.StartNew();

            while (!Condition() &&
                   waited.Elapsed < (Timeout ?? TimeSpan.FromSeconds(10)))
            {
                await Task.Delay(5);
            }

        }

        #endregion

        #region ShutdownOnce()

        [OneTimeTearDown]
        public virtual async Task ShutdownOnce()
        {

            if (csmsWSServer is not null)
                await csmsWSServer.  Shutdown();

            if (localController is not null)
                await localController.Stop();

            if (chargingStation is not null)
                await chargingStation.Stop();

            if (CSMS is not null)
                await CSMS.Stop();

            if (csmsWSServer is not null)
                await csmsWSServer.DisposeAsync();

            if (lcOCPPWebSocketServer is not null)
                await lcOCPPWebSocketServer.DisposeAsync();

            CSMS             = null;
            csmsWSServer     = null;
            localController   = null;
            chargingStation  = null;

        }

        #endregion


    }

}
