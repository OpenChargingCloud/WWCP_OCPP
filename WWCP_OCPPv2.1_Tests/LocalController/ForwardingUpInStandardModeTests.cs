/*
 * Copyright (c) 2014-2027 GraphDefined GmbH <achim.friedland@graphdefined.com>
 * This file is part of WWCP OCPP <https://github.com/OpenChargingCloud/WWCP_OCPP>
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *     http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

#region Usings

using System.Collections.Concurrent;

using Newtonsoft.Json.Linq;

using NUnit.Framework;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.WebSockets;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPP.WebSockets;
using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.LC;
using cloud.charging.open.protocols.OCPPv2_1.LocalController;
using cloud.charging.open.protocols.OCPPv2_1.tests.CSMS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.LocalController
{

    /// <summary>
    /// A local controller that connects to its CSMS in standard networking mode - no
    /// network path on the wire, as a CSMS that knows nothing of overlay
    /// networks has it - and forwards its stations' requests up.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The CSMS answers what came over the controller's connection to the
    /// controller, and the answer comes back over the controller's client
    /// connection. Which of the stations behind it asked - or whether the
    /// controller asked for itself - only the controller can know.
    /// </para>
    /// <para>
    /// Every node numbers its requests from the same start, so the stations'
    /// requests and the controller's own carry the same ids as often as not.
    /// The CSMS here answers nothing until the controller has sent it both
    /// requests with the same id, so that both are on their way through the
    /// controller at once, every time.
    /// </para>
    /// </remarks>
    [TestFixture]
    public class ForwardingUpInStandardModeTests : ACSMSTests
    {

        #region Data

        private const String              Password = "1234abcd";

        private TestLocalControllerNode?  localController;
        private OCPPWebSocketServer?      localControllerServer;

        private readonly List<TestChargingStationNode> stations = [];

        #endregion

        #region Properties

        /// <summary>
        /// How the charging stations and the local controller write their messages:
        /// what a charging station offers the local controller.
        /// </summary>
        protected virtual MessageEncodings Downlink
            => MessageEncodings.JSON;

        /// <summary>
        /// How the local controller and the CSMS write their messages: what the local
        /// controller offers the CSMS.
        /// </summary>
        protected virtual MessageEncodings Uplink
            => MessageEncodings.JSON;

        #endregion

        #region TheConnectionsSpeakWhatTheyShall()

        /// <summary>
        /// Both sides of the local controller agreed on what the fixture asked for - or
        /// a fixture for CBOR ran its tests over JSON, and proved nothing.
        /// </summary>
        [Test]
        public async Task TheConnectionsSpeakWhatTheyShall()
        {

            var station = await AStation("CS-STD-00");

            static String Agreed(MessageEncodings Encoding)
                => Encoding == MessageEncodings.JSON
                       ? Version.WebSocketSubProtocolId
                       : Version.WebSocketSubProtocolIdCBOR;

            Assert.Multiple(() => {

                Assert.That(station.         WWCPWebSocketClients.OfType<WWCPWebSocketClient>().Single().WebSocketClientConnection?.Subprotocol,
                            Is.EqualTo(Agreed(Downlink)),
                            "Between a charging station and the local controller");

                Assert.That(localController!.WWCPWebSocketClients.OfType<WWCPWebSocketClient>().Single().WebSocketClientConnection?.Subprotocol,
                            Is.EqualTo(Agreed(Uplink)),
                            "Between the local controller and the CSMS");

            });

        }

        #endregion

        #region SetupOnce() / StopTheStations() / StopTheController()

        [OneTimeSetUp]
        public override async Task SetupOnce()
        {

            await base.SetupOnce();

            localController       = new TestLocalControllerNode(
                                        Id:                     NetworkingNode_Id.Parse("LC-STD-01"),
                                        VendorName:             "GraphDefined",
                                        Model:                  "LC.1",
                                        HTTPAPI_Disabled:       true,
                                        WebAPI_Disabled:        true,
                                        DisableSendHeartbeats:  true,
                                        DNSClient:              dnsClient
                                    );

            localControllerServer = localController.AttachWebSocketServer(
                                        HTTPServiceName:        "Forwarding up in standard mode",
                                        TCPPort:                null,   // Random port!
                                        RequireAuthentication:  true,
                                        DisableWebSocketPings:  true,
                                        AutoStart:              true
                                    );

            testCSMS1!.AddOrUpdateHTTPBasicAuth(localController.Id, Password);

            var response = await localController.ConnectOCPPWebSocketClient(
                                     NextHopNetworkingNodeId:  NetworkingNode_Id.CSMS,
                                     RemoteURL:                URL.Parse($"http://127.0.0.1:{testBackendWebSockets1!.IPPort}/{localController.Id}"),
                                     HTTPAuthentication:       HTTPBasicAuthentication.Create(localController.Id.ToString(), Password),
                                     SecWebSocketProtocols:    OCPPSubprotocols.Offer([ Version.WebSocketSubProtocolId ], Uplink),
                                     DisableWebSocketPings:    true,
                                     NetworkingMode:           NetworkingMode.Standard,
                                     HandshakeTimeout:         Handshakes.Within
                                 );

            Assert.That(response.HTTPStatusCode, Is.EqualTo(HTTPStatusCode.SwitchingProtocols));

        }

        [TearDown]
        public async Task StopTheStations()
        {

            foreach (var station in stations)
                await station.Stop();

            stations.Clear();

        }

        [OneTimeTearDown]
        public async Task StopTheController()
        {

            if (localController is not null)
                await localController.Stop();

            if (localControllerServer is not null)
                await localControllerServer.DisposeAsync();

        }

        #endregion

        #region (private) helpers

        /// <summary>
        /// A charging station connected to the local controller, in standard
        /// networking mode, with the CSMS as its next hop.
        /// </summary>
        private async Task<TestChargingStationNode> AStation(String Id)
        {

            var station = new TestChargingStationNode(
                              Id:                     NetworkingNode_Id.Parse(Id),
                              VendorName:             "GraphDefined",
                              Model:                  "CS.1",
                              DisableSendHeartbeats:  true,
                              HTTPAPI_Disabled:       true,
                              WebAPI_Disabled:        true,
                              DNSClient:              dnsClient
                          );

            stations.Add(station);

            localControllerServer!.AddOrUpdateHTTPBasicAuth(station.Id, Password);

            var response = await station.ConnectOCPPWebSocketClient(
                                     NextHopNetworkingNodeId:  NetworkingNode_Id.CSMS,
                                     RemoteURL:                URL.Parse($"http://127.0.0.1:{localControllerServer.IPPort}/{station.Id}"),
                                     HTTPAuthentication:       HTTPBasicAuthentication.Create(station.Id.ToString(), Password),
                                     SecWebSocketProtocols:    OCPPSubprotocols.Offer([ Version.WebSocketSubProtocolId ], Downlink),
                                     DisableWebSocketPings:    true,
                                     HandshakeTimeout:         Handshakes.Within
                                 );

            Assert.That(response.HTTPStatusCode, Is.EqualTo(HTTPStatusCode.SwitchingProtocols));

            return station;

        }

        /// <summary>
        /// Let the CSMS answer nothing until the controller has got the given number
        /// of requests from below, or five seconds have passed: so that all of them are in its
        /// hands at the same time, and it has to tell their answers apart.
        /// </summary>
        /// <remarks>
        /// In its hands, not all sent: there is one request at a time over the connection to
        /// the CSMS, whoever it is from (OCPP-J, 4.1.1).
        /// </remarks>
        /// <returns>What lets the CSMS go again, for the test's finally, and how many requests the controller had sent when the first one was answered.</returns>
        private (Action Release, Func<Int32> SentBeforeTheFirstAnswer) HoldTheCSMSUntilTheControllerHas(Int32 Requests)
        {

            var inHand      = 0;
            var sent        = 0;
            var sentBefore  = -1;
            var all         = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            void OneMore()
            {
                if (Interlocked.Increment(ref inHand) >= Requests)
                    all.TrySetResult();
            }

            async Task Hold()
            {

                await Task.WhenAny(all.Task, Task.Delay(TimeSpan.FromSeconds(5)));

                // Time enough to send them all, were they not to wait for each other.
                if (Volatile.Read(ref sentBefore) < 0)
                    await Task.Delay(250);

                Interlocked.CompareExchange(ref sentBefore, Volatile.Read(ref sent), -1);

            }

            OCPPv2_1.NetworkingNode.OnJSONRequestMessageReceivedDelegate  jsonInHand  = (timestamp, sender, connection, request, cancellationToken) => { OneMore(); return Task.CompletedTask; };
            OCPPv2_1.NetworkingNode.OnJSONRequestMessageSentDelegate      jsonSent    = (timestamp, sender, connection, request, result, cancellationToken) => { Interlocked.Increment(ref sent); return Task.CompletedTask; };
            OCPPv2_1.NetworkingNode.OnJSONRequestMessageReceivedDelegate  jsonHold    = (timestamp, sender, connection, request, cancellationToken) => Hold();

            OCPPv2_1.NetworkingNode.OnBinaryRequestMessageReceivedDelegate  binaryInHand  = (timestamp, sender, connection, request, cancellationToken) => { OneMore(); return Task.CompletedTask; };
            OCPPv2_1.NetworkingNode.OnBinaryRequestMessageSentDelegate      binarySent    = (timestamp, sender, connection, request, result, cancellationToken) => { Interlocked.Increment(ref sent); return Task.CompletedTask; };
            OCPPv2_1.NetworkingNode.OnBinaryRequestMessageReceivedDelegate  binaryHold    = (timestamp, sender, connection, request, cancellationToken) => Hold();

            localController!.OCPP.IN. OnJSONRequestMessageReceived += jsonInHand;
            localController!.OCPP.OUT.OnJSONRequestMessageSent     += jsonSent;
            testCSMS1!.OCPP.IN. OnJSONRequestMessageReceived += jsonHold;
            localController!.OCPP.IN. OnBinaryRequestMessageReceived += binaryInHand;
            localController!.OCPP.OUT.OnBinaryRequestMessageSent     += binarySent;
            testCSMS1!.OCPP.IN. OnBinaryRequestMessageReceived += binaryHold;

            return (() => {
                localController!.OCPP.IN. OnJSONRequestMessageReceived -= jsonInHand;
                localController!.OCPP.OUT.OnJSONRequestMessageSent     -= jsonSent;
                testCSMS1!.OCPP.IN. OnJSONRequestMessageReceived -= jsonHold;
                localController!.OCPP.IN. OnBinaryRequestMessageReceived -= binaryInHand;
                localController!.OCPP.OUT.OnBinaryRequestMessageSent     -= binarySent;
                testCSMS1!.OCPP.IN. OnBinaryRequestMessageReceived -= binaryHold;
            }, () => Volatile.Read(ref sentBefore));

        }

        #endregion


        #region TwoStations_AskingWithTheSameRequestId_EachGetTheirOwnAnswer()

        /// <summary>
        /// Two stations behind the controller send their BootNotifications with
        /// the same request id, both on their way at once: each is answered, and
        /// each with the answer to its own request.
        /// </summary>
        [Test]
        public async Task TwoStations_AskingWithTheSameRequestId_EachGetTheirOwnAnswer()
        {

            var cs1      = await AStation("CS-STD-01");
            var cs2      = await AStation("CS-STD-02");

            var sameId   = Request_Id.Parse("4711");
            var (release, sentBefore)  = HoldTheCSMSUntilTheControllerHas(2);

            try
            {

                var boots = await Task.WhenAll(
                                cs1.SendBootNotification(BootReason.PowerUp,       RequestId: sameId, RequestTimeout: TimeSpan.FromSeconds(10)),
                                cs2.SendBootNotification(BootReason.ApplicationReset, RequestId: sameId, RequestTimeout: TimeSpan.FromSeconds(10))
                            );

                Assert.That(sentBefore(), Is.EqualTo(1), "They did not wait for each other");

                Assert.Multiple(() => {

                    Assert.That(boots[0].Result.ResultCode,  Is.EqualTo(ResultCode.OK), $"CS-STD-01: {boots[0].Result}");
                    Assert.That(boots[0].Status,             Is.EqualTo(RegistrationStatus.Accepted));
                    Assert.That(boots[0].Request.RequestId,  Is.EqualTo(sameId));

                    Assert.That(boots[1].Result.ResultCode,  Is.EqualTo(ResultCode.OK), $"CS-STD-02: {boots[1].Result}");
                    Assert.That(boots[1].Status,             Is.EqualTo(RegistrationStatus.Accepted));
                    Assert.That(boots[1].Request.RequestId,  Is.EqualTo(sameId));

                });

            }
            finally
            {
                release();
            }

        }

        #endregion

        #region TheControllersOwnRequest_AndAForwardedOne_WithTheSameId_EachGetTheirOwnAnswer()

        /// <summary>
        /// The controller asks the CSMS for itself while a station's request
        /// with the same id is on its way through it: the controller gets the
        /// answer to its heartbeat, the station the one to its BootNotification.
        /// </summary>
        [Test]
        public async Task TheControllersOwnRequest_AndAForwardedOne_WithTheSameId_EachGetTheirOwnAnswer()
        {

            var cs1      = await AStation("CS-STD-03");

            var sameId   = Request_Id.Parse("4712");
            var (release, sentBefore)  = HoldTheCSMSUntilTheControllerHas(1);

            try
            {

                var boot       = cs1.            SendBootNotification(BootReason.PowerUp, RequestId: sameId, RequestTimeout: TimeSpan.FromSeconds(10));
                var heartbeat  = localController!.SendHeartbeat       (                   RequestId: sameId, RequestTimeout: TimeSpan.FromSeconds(10));

                await Task.WhenAll(boot, heartbeat);

                Assert.That(sentBefore(), Is.EqualTo(1), "They did not wait for each other");

                Assert.Multiple(() => {

                    Assert.That(boot.Result.Result.ResultCode,       Is.EqualTo(ResultCode.OK), $"The station: {boot.Result.Result}");
                    Assert.That(boot.Result.Status,                  Is.EqualTo(RegistrationStatus.Accepted));

                    Assert.That(heartbeat.Result.Result.ResultCode,  Is.EqualTo(ResultCode.OK), $"The controller: {heartbeat.Result.Result}");
                    Assert.That((heartbeat.Result.CurrentTime - Timestamp.Now).Duration(), Is.LessThan(TimeSpan.FromMinutes(1)));

                });

            }
            finally
            {
                release();
            }

        }

        #endregion

        #region TwoStations_TransferringBinaryDataWithTheSameRequestId_EachGetTheirOwnAnswer()

        /// <summary>
        /// The same for binary messages: two stations' binary data transfers
        /// with the same request id, both on their way at once, each answered
        /// with its own data reversed.
        /// </summary>
        [Test]
        public async Task TwoStations_TransferringBinaryDataWithTheSameRequestId_EachGetTheirOwnAnswer()
        {

            var cs1      = await AStation("CS-STD-04");
            var cs2      = await AStation("CS-STD-05");

            var sameId   = Request_Id.Parse("4713");
            var data1    = "Hello from 04".ToUTF8Bytes();
            var data2    = "Hello from 05".ToUTF8Bytes();
            var (release, sentBefore)  = HoldTheCSMSUntilTheControllerHas(2);

            try
            {

                var transfers = await Task.WhenAll(
                                    cs1.TransferBinaryData(VendorId: Vendor_Id.GraphDefined, MessageId: Message_Id.GraphDefined_TestMessage, Data: data1,
                                                           RequestId: sameId, RequestTimeout: TimeSpan.FromSeconds(10), SerializationFormat: SerializationFormats.BinaryTextIds),
                                    cs2.TransferBinaryData(VendorId: Vendor_Id.GraphDefined, MessageId: Message_Id.GraphDefined_TestMessage, Data: data2,
                                                           RequestId: sameId, RequestTimeout: TimeSpan.FromSeconds(10), SerializationFormat: SerializationFormats.BinaryTextIds)
                                );

                Assert.That(sentBefore(), Is.EqualTo(1), "They did not wait for each other");

                Assert.Multiple(() => {

                    Assert.That(transfers[0].Result.ResultCode,     Is.EqualTo(ResultCode.OK), $"CS-STD-04: {transfers[0].Result}");
                    Assert.That(transfers[0].Data?.ToUTF8String(),  Is.EqualTo(data1.Reverse().ToUTF8String()));

                    Assert.That(transfers[1].Result.ResultCode,     Is.EqualTo(ResultCode.OK), $"CS-STD-05: {transfers[1].Result}");
                    Assert.That(transfers[1].Data?.ToUTF8String(),  Is.EqualTo(data2.Reverse().ToUTF8String()));

                });

            }
            finally
            {
                release();
            }

        }

        #endregion

        #region AStationsHeartbeat_AndStatusNotification_ThroughTheController_AreAnsweredByTheCSMS()

        /// <summary>
        /// A heartbeat and a status notification - requests the controller has
        /// no filter of its own for - are forwarded up and answered by the
        /// CSMS, not turned away by the controller as "Filtered".
        /// </summary>
        [Test]
        public async Task AStationsHeartbeat_AndStatusNotification_ThroughTheController_AreAnsweredByTheCSMS()
        {

            var cs1        = await AStation("CS-STD-06");
            var atTheCSMS  = new ConcurrentQueue<String>();

            OCPPv2_1.NetworkingNode.OnJSONRequestMessageReceivedDelegate seen = (timestamp, sender, connection, request, cancellationToken) => {
                atTheCSMS.Enqueue(request.Action);
                return Task.CompletedTask;
            };

            testCSMS1!.OCPP.IN.OnJSONRequestMessageReceived += seen;

            try
            {

                var heartbeat  = await cs1.SendHeartbeat(
                                           RequestTimeout:  TimeSpan.FromSeconds(10)
                                       );

                var status     = await cs1.SendStatusNotification(
                                           EVSEId:          EVSE_Id.     Parse(1),
                                           ConnectorId:     Connector_Id.Parse(1),
                                           Timestamp:       Timestamp.Now,
                                           Status:          ConnectorStatus.Available,
                                           RequestTimeout:  TimeSpan.FromSeconds(10)
                                       );

                Assert.Multiple(() => {
                    Assert.That(heartbeat.Result.ResultCode,  Is.EqualTo(ResultCode.OK), $"The heartbeat: {heartbeat.Result}");
                    Assert.That(status.   Result.ResultCode,  Is.EqualTo(ResultCode.OK), $"The status notification: {status.Result}");
                    Assert.That(atTheCSMS,                    Does.Contain("Heartbeat"),          "The heartbeat did not reach the CSMS.");
                    Assert.That(atTheCSMS,                    Does.Contain("StatusNotification"), "The status notification did not reach the CSMS.");
                });

            }
            finally
            {
                testCSMS1!.OCPP.IN.OnJSONRequestMessageReceived -= seen;
            }

        }

        #endregion


        #region ARequestTheControllerHasNoProcessorFor_IsForwarded_AndNotRefused()

        /// <summary>
        /// A NotifyNetworkTimeResult - a request the controller has no forwarding processor
        /// for - goes the way of the controller's default decision, forward, and the station
        /// gets the CSMS's answer.
        /// </summary>
        /// <remarks>
        /// The controller used to refuse it first, with InternalError "Undefined
        /// 'NotifyNetworkTimeResult' JSON request message handler!", and then forward it
        /// all the same: the station took the refusal for the answer, and the CSMS's real
        /// one after it found nobody waiting. So for every JSON request of OCPP 2.1 without
        /// a processor of its own, the NTS and DNS messages among them.
        /// </remarks>
        [Test]
        public async Task ARequestTheControllerHasNoProcessorFor_IsForwarded_AndNotRefused()
        {

            var cs1        = await AStation("CS-STD-19");
            var atTheCSMS  = new TaskCompletionSource<Int32>(TaskCreationOptions.RunContinuationsAsynchronously);

            OCPPv2_1.NetworkingNode.OnNotifyNetworkTimeResultRequestReceivedDelegate told = (timestamp, sender, connection, request, cancellationToken) => {
                atTheCSMS.TrySetResult(request.NetworkTimeRequestId);
                return Task.CompletedTask;
            };

            testCSMS1!.OCPP.IN.OnNotifyNetworkTimeResultRequestReceived += told;

            try
            {

                var result  = await cs1.NotifyNetworkTimeResult(
                                        NetworkTimeRequestId:  4740,
                                        GeneratedAt:           Timestamp.Now,
                                        Round:                 new NetworkTimeRound(
                                                                   Group:      "legal",
                                                                   OK:         true,
                                                                   Duration:   0.021m,
                                                                   Answered:   1,
                                                                   Required:   1,
                                                                   Clients:    [ new NetworkTimeClient("ptbtime1.ptb.de", true, "ptb1", -0.0021m, 0.0183m, NetworkTimeClient.ReusedKeyExchange) ],
                                                                   Offset:     -0.0021m,
                                                                   LegalTime:  true
                                                               ),
                                        RequestTimeout:        TimeSpan.FromSeconds(10)
                                    );

                var arrived = await Task.WhenAny(atTheCSMS.Task, Task.Delay(TimeSpan.FromSeconds(5))) == atTheCSMS.Task;

                Assert.Multiple(() => {
                    Assert.That(result.Result.ResultCode,  Is.EqualTo(ResultCode.OK),  $"The station did not get the CSMS's answer: {result.Result}");
                    Assert.That(arrived,                   Is.True,                    "The request did not reach the CSMS.");
                    Assert.That(arrived ? atTheCSMS.Task.Result : 0,  Is.EqualTo(4740));
                });

            }
            finally
            {
                testCSMS1!.OCPP.IN.OnNotifyNetworkTimeResultRequestReceived -= told;
            }

        }

        #endregion


        #region (private) Waited(Started)

        /// <summary>
        /// How long a station waited for what came back: an error that is lost
        /// on its way leaves it waiting for its whole request timeout.
        /// </summary>
        private static TimeSpan Waited(DateTimeOffset Started)
            => Timestamp.Now - Started;

        #endregion

        #region ARequestError_ToAForwardedRequest_GoesBackToTheStationThatAsked()

        /// <summary>
        /// The CSMS cannot read a station's request the controller forwarded,
        /// and answers it with a request error: the error goes back down to the
        /// station, under the station's own request id, at once - rather than
        /// being taken by the controller for an error to a request of its own
        /// and dropped, which left the station waiting out its timeout.
        /// </summary>
        [Test]
        public async Task ARequestError_ToAForwardedRequest_GoesBackToTheStationThatAsked()
        {

            var cs1 = await AStation("CS-STD-07");

            testCSMS1!.OCPP.CustomDataTransferRequestParser = (json, request) => throw new ArgumentException("This CSMS cannot read it!");

            try
            {

                var started   = Timestamp.Now;

                var transfer  = await cs1.TransferData(
                                          VendorId:        Vendor_Id. GraphDefined,
                                          MessageId:       Message_Id.GraphDefined_TestMessage,
                                          Data:            "Hello world!",
                                          RequestId:       Request_Id.Parse("4714"),
                                          RequestTimeout:  TimeSpan.FromSeconds(10)
                                      );

                Assert.Multiple(() => {
                    Assert.That(transfer.Result.ResultCode,  Is.EqualTo(ResultCode.FormatViolation),  $"{transfer.Result}");
                    Assert.That(transfer.Result.ResultCode,  Is.Not.EqualTo(ResultCode.Timeout), $"The CSMS's request error did not reach the station: {transfer.Result}");
                    Assert.That(transfer.Request.RequestId,  Is.EqualTo(Request_Id.Parse("4714")));
                    Assert.That(Waited(started),             Is.LessThan(TimeSpan.FromSeconds(5)));
                });

            }
            finally
            {
                testCSMS1!.OCPP.CustomDataTransferRequestParser = null;
            }

        }

        #endregion

        #region AResponseError_IsNoAnswer_TheStationGetsTheCSMSsAnswer()

        /// <summary>
        /// The CSMS sends a response error under the id of a station's request that the
        /// controller forwarded, before it answers that request: the station gets the
        /// CSMS's answer, not the error.
        /// </summary>
        /// <remarks>
        /// <para>
        /// A response error - a CALLRESULTERROR in OCPP 2.1 - answers no request. It is
        /// "sent back on receipt of a CALLRESULT that contains errors", and its id is the
        /// one of that CALLRESULT (OCPP 2.1 Edition 2, Part 4, 4.2.3 and 4.1.4).
        /// </para>
        /// <para>
        /// The controller used to take it for the answer to the request it had forwarded
        /// under that id: the station heard the error, and the CSMS's answer after it
        /// found nobody waiting.
        /// </para>
        /// </remarks>
        [Test]
        public async Task AResponseError_IsNoAnswer_TheStationGetsTheCSMSsAnswer()
        {

            var cs1 = await AStation("CS-STD-08");

            OCPPv2_1.NetworkingNode.OnJSONRequestMessageReceivedDelegate anErrorFirst = async (timestamp, sender, connection, request, cancellationToken) => {

                if (request.Action == "DataTransfer")
                    await testCSMS1!.OCPP.OUT.SendJSONResponseError(
                              new OCPP_JSONResponseErrorMessage(
                                  Timestamp.Now,
                                  EventTracking_Id.New,
                                  NetworkingMode.Standard,
                                  SourceRouting.To(request.NetworkPath.Source),
                                  NetworkPath.From(testCSMS1.Id),
                                  request.RequestId,
                                  ResultCode.InternalError,
                                  "This is no answer!"
                              )
                          );

            };

            testCSMS1!.OCPP.IN.OnJSONRequestMessageReceived += anErrorFirst;

            try
            {

                var transfer = await cs1.TransferData(
                                         VendorId:        Vendor_Id. GraphDefined,
                                         MessageId:       Message_Id.GraphDefined_TestMessage,
                                         Data:            "Hello world!",
                                         RequestId:       Request_Id.Parse("4715"),
                                         RequestTimeout:  TimeSpan.FromSeconds(10)
                                     );

                Assert.Multiple(() => {
                    Assert.That(transfer.Result.ResultCode,  Is.EqualTo(ResultCode.OK),  $"{transfer.Result}");
                    Assert.That(transfer.Data?.ToString(),   Is.EqualTo("!dlrow olleH"));
                });

            }
            finally
            {
                testCSMS1!.OCPP.IN.OnJSONRequestMessageReceived -= anErrorFirst;
            }

        }

        #endregion

        #region ARequestError_ToAForwardedBinaryRequest_GoesBackToTheStationThatAsked()

        /// <summary>
        /// The same for a binary request the CSMS cannot read, which it answers
        /// - as it answers any request it cannot read - with a request error.
        /// </summary>
        [Test]
        public async Task ARequestError_ToAForwardedBinaryRequest_GoesBackToTheStationThatAsked()
        {

            var cs1 = await AStation("CS-STD-09");

            testCSMS1!.OCPP.CustomBinaryDataTransferRequestParser = (binary, request) => throw new ArgumentException("This CSMS cannot read it!");

            try
            {

                var started   = Timestamp.Now;

                var transfer  = await cs1.TransferBinaryData(
                                          VendorId:             Vendor_Id. GraphDefined,
                                          MessageId:            Message_Id.GraphDefined_TestMessage,
                                          Data:                 "Hello world!".ToUTF8Bytes(),
                                          RequestId:            Request_Id.Parse("4716"),
                                          RequestTimeout:       TimeSpan.FromSeconds(10),
                                          SerializationFormat:  SerializationFormats.BinaryTextIds
                                      );

                Assert.Multiple(() => {
                    Assert.That(transfer.Result.ResultCode,  Is.EqualTo(ResultCode.FormatViolation),  $"{transfer.Result}");
                    Assert.That(transfer.Result.ResultCode,  Is.Not.EqualTo(ResultCode.Timeout), $"The CSMS's request error did not reach the station: {transfer.Result}");
                    Assert.That(Waited(started),             Is.LessThan(TimeSpan.FromSeconds(5)));
                });

            }
            finally
            {
                testCSMS1!.OCPP.CustomBinaryDataTransferRequestParser = null;
            }

        }

        #endregion


        #region ABinaryRequestError_ToAForwardedBinaryRequest_GoesBackToTheStationThatAsked()

        /// <summary>
        /// The CSMS answers a station's forwarded binary request with a binary request
        /// error: the controller reads it as one, sends it on down, and the station hears
        /// the CSMS's code and description at once.
        /// </summary>
        /// <remarks>
        /// A binary error used to be written as JSON text into a binary frame. The
        /// controller's binary parsers took it for nothing they knew, and the station
        /// waited out its whole timeout.
        /// </remarks>
        [Test]
        public async Task ABinaryRequestError_ToAForwardedBinaryRequest_GoesBackToTheStationThatAsked()
        {

            var cs1 = await AStation("CS-STD-10");

            OCPPv2_1.NetworkingNode.OnBinaryRequestMessageReceivedDelegate answerWithABinaryError = async (timestamp, sender, connection, request, cancellationToken) => {

                if (request.Action == "BinaryDataTransfer")
                    await testCSMS1!.OCPP.OUT.SendBinaryRequestError(
                              new OCPP_BinaryRequestErrorMessage(
                                  Timestamp.Now,
                                  EventTracking_Id.New,
                                  NetworkingMode.Standard,
                                  SourceRouting.To(request.NetworkPath.Source),
                                  NetworkPath.From(testCSMS1.Id),
                                  request.RequestId,
                                  ResultCode.SecurityError,
                                  "The CSMS does not take this from you!"
                              )
                          );

            };

            testCSMS1!.OCPP.IN.OnBinaryRequestMessageReceived += answerWithABinaryError;

            try
            {

                var started   = Timestamp.Now;

                var transfer  = await cs1.TransferBinaryData(
                                          VendorId:             Vendor_Id. GraphDefined,
                                          MessageId:            Message_Id.GraphDefined_TestMessage,
                                          Data:                 "Hello world!".ToUTF8Bytes(),
                                          RequestId:            Request_Id.Parse("4720"),
                                          RequestTimeout:       TimeSpan.FromSeconds(10),
                                          SerializationFormat:  SerializationFormats.BinaryTextIds
                                      );

                Assert.Multiple(() => {
                    Assert.That(transfer.Result.ResultCode,   Is.EqualTo(ResultCode.SecurityError),  $"{transfer.Result}");
                    Assert.That(transfer.Result.Description,  Is.EqualTo("The CSMS does not take this from you!"));
                    Assert.That(transfer.Request.RequestId,   Is.EqualTo(Request_Id.Parse("4720")));
                    Assert.That(Waited(started),              Is.LessThan(TimeSpan.FromSeconds(5)));
                });

            }
            finally
            {
                testCSMS1!.OCPP.IN.OnBinaryRequestMessageReceived -= answerWithABinaryError;
            }

        }

        #endregion

        #region ABinaryResponseError_IsNoAnswer_TheStationGetsTheCSMSsAnswer()

        /// <summary>
        /// The same for a binary response error: the station gets the CSMS's answer to
        /// its binary data transfer, not the error.
        /// </summary>
        [Test]
        public async Task ABinaryResponseError_IsNoAnswer_TheStationGetsTheCSMSsAnswer()
        {

            var cs1 = await AStation("CS-STD-11");

            OCPPv2_1.NetworkingNode.OnBinaryRequestMessageReceivedDelegate aBinaryErrorFirst = async (timestamp, sender, connection, request, cancellationToken) => {

                if (request.Action == "BinaryDataTransfer")
                    await testCSMS1!.OCPP.OUT.SendBinaryResponseError(
                              new OCPP_BinaryResponseErrorMessage(
                                  Timestamp.Now,
                                  EventTracking_Id.New,
                                  NetworkingMode.Standard,
                                  SourceRouting.To(request.NetworkPath.Source),
                                  NetworkPath.From(testCSMS1.Id),
                                  request.RequestId,
                                  ResultCode.InternalError,
                                  "This is no answer!"
                              )
                          );

            };

            testCSMS1!.OCPP.IN.OnBinaryRequestMessageReceived += aBinaryErrorFirst;

            try
            {

                var data      = "Hello world!".ToUTF8Bytes();

                var transfer  = await cs1.TransferBinaryData(
                                          VendorId:             Vendor_Id. GraphDefined,
                                          MessageId:            Message_Id.GraphDefined_TestMessage,
                                          Data:                 data,
                                          RequestId:            Request_Id.Parse("4721"),
                                          RequestTimeout:       TimeSpan.FromSeconds(10),
                                          SerializationFormat:  SerializationFormats.BinaryTextIds
                                      );

                Assert.Multiple(() => {
                    Assert.That(transfer.Result.ResultCode,     Is.EqualTo(ResultCode.OK),  $"{transfer.Result}");
                    Assert.That(transfer.Data?.ToUTF8String(),  Is.EqualTo(data.Reverse().ToUTF8String()));
                });

            }
            finally
            {
                testCSMS1!.OCPP.IN.OnBinaryRequestMessageReceived -= aBinaryErrorFirst;
            }

        }

        #endregion

        #region AStationsResponseError_ToAnAnswerOfTheCSMS_ReachesTheCSMS(Format)

        /// <summary>
        /// A station cannot read the CSMS's answer to a request the controller forwarded,
        /// and says so with a response error, in JSON and in binary: the controller sends
        /// it on to the CSMS, under the id the CSMS answered.
        /// </summary>
        /// <remarks>
        /// <para>
        /// A response error goes from whoever asked to whoever answered (OCPP 2.1 Edition 2,
        /// Part 4, 4.2.3), under the id of the answer it is about (4.1.4). The station's id
        /// is not the CSMS's: the controller forwarded the request under one of its own.
        /// </para>
        /// <para>
        /// The controller looked the station's id up among the requests it still waited
        /// for an answer to, found none, and kept the error.
        /// </para>
        /// </remarks>
        [TestCase("JSON")]
        [TestCase("Binary")]
        public async Task AStationsResponseError_ToAnAnswerOfTheCSMS_ReachesTheCSMS(String Format)
        {

            var cs1         = await AStation(Format == "JSON" ? "CS-STD-17" : "CS-STD-18");
            var stationsId  = Request_Id.Parse(Format == "JSON" ? "4730" : "4731");

            var answered    = new TaskCompletionSource<Request_Id>(TaskCreationOptions.RunContinuationsAsynchronously);
            var heard       = new TaskCompletionSource<(Request_Id RequestId, ResultCode ErrorCode, String? ErrorDescription)>(TaskCreationOptions.RunContinuationsAsynchronously);

            OCPPv2_1.NetworkingNode.OnJSONRequestMessageReceivedDelegate         jsonAsked     = (timestamp, sender, connection, request, cancellationToken) => {
                if (request.Action == "DataTransfer")
                    answered.TrySetResult(request.RequestId);
                return Task.CompletedTask;
            };

            OCPPv2_1.NetworkingNode.OnBinaryRequestMessageReceivedDelegate       binaryAsked   = (timestamp, sender, connection, request, cancellationToken) => {
                if (request.Action == "BinaryDataTransfer")
                    answered.TrySetResult(request.RequestId);
                return Task.CompletedTask;
            };

            OCPPv2_1.NetworkingNode.OnJSONResponseErrorMessageReceivedDelegate   jsonHeard     = (timestamp, sender, connection, error, cancellationToken) => {
                heard.TrySetResult((error.RequestId, error.ErrorCode, error.ErrorDescription));
                return Task.CompletedTask;
            };

            OCPPv2_1.NetworkingNode.OnBinaryResponseErrorMessageReceivedDelegate binaryHeard   = (timestamp, sender, connection, error, cancellationToken) => {
                heard.TrySetResult((error.RequestId, error.ErrorCode, error.ErrorDescription));
                return Task.CompletedTask;
            };

            testCSMS1!.OCPP.IN.OnJSONRequestMessageReceived           += jsonAsked;
            testCSMS1!.OCPP.IN.OnBinaryRequestMessageReceived         += binaryAsked;
            testCSMS1!.OCPP.IN.OnJSONResponseErrorMessageReceived     += jsonHeard;
            testCSMS1!.OCPP.IN.OnBinaryResponseErrorMessageReceived   += binaryHeard;

            try
            {

                if (Format == "JSON")
                {

                    var transfer = await cs1.TransferData(
                                             VendorId:        Vendor_Id. GraphDefined,
                                             MessageId:       Message_Id.GraphDefined_TestMessage,
                                             Data:            "Hello world!",
                                             RequestId:       stationsId,
                                             RequestTimeout:  TimeSpan.FromSeconds(10)
                                         );

                    Assert.That(transfer.Result.ResultCode, Is.EqualTo(ResultCode.OK), $"{transfer.Result}");

                    await cs1.OCPP.OUT.SendJSONResponseError(
                              new OCPP_JSONResponseErrorMessage(
                                  Timestamp.Now,
                                  EventTracking_Id.New,
                                  NetworkingMode.Standard,
                                  SourceRouting.CSMS,
                                  NetworkPath.From(cs1.Id),
                                  stationsId,
                                  ResultCode.FormatViolation,
                                  "The station cannot read this answer!"
                              )
                          );

                }

                else
                {

                    var transfer = await cs1.TransferBinaryData(
                                             VendorId:             Vendor_Id. GraphDefined,
                                             MessageId:            Message_Id.GraphDefined_TestMessage,
                                             Data:                 "Hello world!".ToUTF8Bytes(),
                                             RequestId:            stationsId,
                                             RequestTimeout:       TimeSpan.FromSeconds(10),
                                             SerializationFormat:  SerializationFormats.BinaryTextIds
                                         );

                    Assert.That(transfer.Result.ResultCode, Is.EqualTo(ResultCode.OK), $"{transfer.Result}");

                    await cs1.OCPP.OUT.SendBinaryResponseError(
                              new OCPP_BinaryResponseErrorMessage(
                                  Timestamp.Now,
                                  EventTracking_Id.New,
                                  NetworkingMode.Standard,
                                  SourceRouting.CSMS,
                                  NetworkPath.From(cs1.Id),
                                  stationsId,
                                  ResultCode.FormatViolation,
                                  "The station cannot read this answer!"
                              )
                          );

                }

                var arrived = await Task.WhenAny(heard.Task, Task.Delay(TimeSpan.FromSeconds(5))) == heard.Task;

                Assert.That(arrived, Is.True, "The station's response error did not reach the CSMS.");

                Assert.Multiple(() => {
                    Assert.That(heard.Task.Result.RequestId,         Is.EqualTo(answered.Task.Result), "Not under the id the CSMS answered.");
                    Assert.That(heard.Task.Result.ErrorCode,         Is.EqualTo(ResultCode.FormatViolation));
                    Assert.That(heard.Task.Result.ErrorDescription,  Is.EqualTo("The station cannot read this answer!"));
                });

            }
            finally
            {
                testCSMS1!.OCPP.IN.OnJSONRequestMessageReceived           -= jsonAsked;
                testCSMS1!.OCPP.IN.OnBinaryRequestMessageReceived         -= binaryAsked;
                testCSMS1!.OCPP.IN.OnJSONResponseErrorMessageReceived     -= jsonHeard;
                testCSMS1!.OCPP.IN.OnBinaryResponseErrorMessageReceived   -= binaryHeard;
            }

        }

        #endregion

        #region AResponseError_DoesNotAnswerTheControllersOwnRequest(Format)

        /// <summary>
        /// The CSMS sends the controller a response error under the id of a request the
        /// controller is still waiting for an answer to, in JSON and in binary: the
        /// controller keeps waiting, and gets what the CSMS answers - here the refusal of
        /// an action it does not know.
        /// </summary>
        /// <remarks>
        /// A response error is about an answer the controller sent, under the id of the
        /// request that answer was to. Every node numbers its requests from the same start,
        /// so that id is one of the controller's own as often as not. The error used to
        /// end the controller's own request with that id.
        /// </remarks>
        [TestCase("JSON")]
        [TestCase("Binary")]
        public async Task AResponseError_DoesNotAnswerTheControllersOwnRequest(String Format)
        {

            var requestId  = Request_Id.NewRandom();

            OCPPv2_1.NetworkingNode.OnJSONRequestMessageReceivedDelegate   jsonErrorFirst    = async (timestamp, sender, connection, request, cancellationToken) => {

                if (request.RequestId == requestId)
                {

                    await testCSMS1!.OCPP.OUT.SendJSONResponseError(
                              new OCPP_JSONResponseErrorMessage(
                                  Timestamp.Now,
                                  EventTracking_Id.New,
                                  NetworkingMode.Standard,
                                  SourceRouting.To(request.NetworkPath.Source),
                                  NetworkPath.From(testCSMS1.Id),
                                  request.RequestId,
                                  ResultCode.InternalError,
                                  "This is no answer!"
                              )
                          );

                    // Its answer only later: a node that still took the error for one
                    // would have it, alone, long before.
                    await Task.Delay(TimeSpan.FromSeconds(1));

                }

            };

            OCPPv2_1.NetworkingNode.OnBinaryRequestMessageReceivedDelegate binaryErrorFirst  = async (timestamp, sender, connection, request, cancellationToken) => {

                if (request.RequestId == requestId)
                {

                    await testCSMS1!.OCPP.OUT.SendBinaryResponseError(
                              new OCPP_BinaryResponseErrorMessage(
                                  Timestamp.Now,
                                  EventTracking_Id.New,
                                  NetworkingMode.Standard,
                                  SourceRouting.To(request.NetworkPath.Source),
                                  NetworkPath.From(testCSMS1.Id),
                                  request.RequestId,
                                  ResultCode.InternalError,
                                  "This is no answer!"
                              )
                          );

                    // Its answer only later: a node that still took the error for one
                    // would have it, alone, long before.
                    await Task.Delay(TimeSpan.FromSeconds(1));

                }

            };

            testCSMS1!.OCPP.IN.OnJSONRequestMessageReceived   += jsonErrorFirst;
            testCSMS1!.OCPP.IN.OnBinaryRequestMessageReceived += binaryErrorFirst;

            try
            {

                var state = Format == "JSON"

                                ? await localController!.OCPP.OUT.SendJSONRequestAndWait(
                                            new OCPP_JSONRequestMessage(
                                                RequestTimestamp:  Timestamp.Now,
                                                EventTrackingId:   EventTracking_Id.New,
                                                NetworkingMode:    NetworkingMode.Standard,
                                                Destination:       SourceRouting.CSMS,
                                                NetworkPath:       NetworkPath.From(localController.Id),
                                                RequestId:         requestId,
                                                Action:            "NoSuchAction",
                                                Payload:           new JObject(),
                                                RequestTimeout:    Timestamp.Now + TimeSpan.FromSeconds(10)
                                            )
                                        )

                                : await localController!.OCPP.OUT.SendBinaryRequestAndWait(
                                            new OCPP_BinaryRequestMessage(
                                                RequestTimestamp:  Timestamp.Now,
                                                EventTrackingId:   EventTracking_Id.New,
                                                NetworkingMode:    NetworkingMode.Standard,
                                                Destination:       SourceRouting.CSMS,
                                                NetworkPath:       NetworkPath.From(localController.Id),
                                                RequestId:         requestId,
                                                Action:            "NoSuchBinaryAction",
                                                Payload:           "Hello world!".ToUTF8Bytes(),
                                                RequestTimeout:    Timestamp.Now + TimeSpan.FromSeconds(10)
                                            )
                                        );

                Assert.That(state.JSONRequestErrorMessage?.ErrorCode,  Is.EqualTo(ResultCode.NotImplemented),
                            $"The CSMS's refusal was not what the controller got: {state.JSONRequestErrorMessage?.ErrorCode}");

            }
            finally
            {
                testCSMS1!.OCPP.IN.OnJSONRequestMessageReceived   -= jsonErrorFirst;
                testCSMS1!.OCPP.IN.OnBinaryRequestMessageReceived -= binaryErrorFirst;
            }

        }

        #endregion

        #region AForwardedRequest_IsCountedAsForwarded_AndNotAsDropped()

        /// <summary>
        /// A request the controller forwards counts as forwarded, and as nothing else.
        /// </summary>
        /// <remarks>
        /// REPLACE used to begin a chain of its own after the FORWARD branch, whose last
        /// else counted every forwarded request as dropped, too.
        /// </remarks>
        [Test]
        public async Task AForwardedRequest_IsCountedAsForwarded_AndNotAsDropped()
        {

            var cs1        = await AStation("CS-STD-12");

            var forwarded  = localController!.OCPP.FORWARD.ForwardedMessages;
            var replaced   = localController!.OCPP.FORWARD.ReplacedMessages;
            var rejected   = localController!.OCPP.FORWARD.RejectedMessages;
            var dropped    = localController!.OCPP.FORWARD.DroppedMessages;

            var boot       = await cs1.SendBootNotification(BootReason.PowerUp, RequestTimeout: TimeSpan.FromSeconds(10));

            Assert.Multiple(() => {
                Assert.That(boot.Result.ResultCode,                              Is.EqualTo(ResultCode.OK), $"{boot.Result}");
                Assert.That(localController.OCPP.FORWARD.ForwardedMessages,     Is.EqualTo(forwarded + 1), "forwarded");
                Assert.That(localController.OCPP.FORWARD.ReplacedMessages,      Is.EqualTo(replaced),      "replaced");
                Assert.That(localController.OCPP.FORWARD.RejectedMessages,      Is.EqualTo(rejected),      "rejected");
                Assert.That(localController.OCPP.FORWARD.DroppedMessages,       Is.EqualTo(dropped),       "dropped");
            });

        }

        #endregion

        #region ARequestTheControllerRejects_WithoutARejectResponse_IsRefusedToTheStation()

        /// <summary>
        /// A filter of the controller REJECTs a station's request without saying what to
        /// answer: the station is told so at once, and the request counts as rejected.
        /// </summary>
        /// <remarks>
        /// A REJECT without a reject response used to fall through to DROP: no answer,
        /// and the station waited out its whole timeout.
        /// </remarks>
        [Test]
        public async Task ARequestTheControllerRejects_WithoutARejectResponse_IsRefusedToTheStation()
        {

            var cs1 = await AStation("CS-STD-13");

            OCPPv2_1.NetworkingNode.OnAnyJSONRequestFilterDelegate reject = (timestamp, sender, connection, request, cancellationToken) =>
                Task.FromResult(
                    request.Action == "DataTransfer"
                        ? OCPPv2_1.NetworkingNode.RequestForwardingDecision.REJECT("Not through this controller!")
                        : OCPPv2_1.NetworkingNode.RequestForwardingDecision.NEXT(request)
                );

            var rejected  = localController!.OCPP.FORWARD.RejectedMessages;
            var dropped   = localController!.OCPP.FORWARD.DroppedMessages;

            localController!.OCPP.FORWARD.OnAnyJSONRequestFilter += reject;

            try
            {

                var started   = Timestamp.Now;

                var transfer  = await cs1.TransferData(
                                          VendorId:        Vendor_Id. GraphDefined,
                                          MessageId:       Message_Id.GraphDefined_TestMessage,
                                          Data:            "Hello world!",
                                          RequestId:       Request_Id.Parse("4722"),
                                          RequestTimeout:  TimeSpan.FromSeconds(10)
                                      );

                Assert.Multiple(() => {
                    Assert.That(transfer.Result.ResultCode,                       Is.EqualTo(ResultCode.Filtered),  $"{transfer.Result}");
                    Assert.That(transfer.Result.Description,                      Is.EqualTo("Not through this controller!"));
                    Assert.That(Waited(started),                                  Is.LessThan(TimeSpan.FromSeconds(5)));
                    Assert.That(localController.OCPP.FORWARD.RejectedMessages,   Is.EqualTo(rejected + 1), "rejected");
                    Assert.That(localController.OCPP.FORWARD.DroppedMessages,    Is.EqualTo(dropped),      "dropped");
                });

            }
            finally
            {
                localController!.OCPP.FORWARD.OnAnyJSONRequestFilter -= reject;
            }

        }

        #endregion

        #region ARequestTheControllerRejects_WithARejectResponse_TheStationGetsThatResponse()

        /// <summary>
        /// A filter of the controller REJECTs a station's request and says what to
        /// answer: the station gets that response, as the answer to its request, and the
        /// request counts as rejected.
        /// </summary>
        /// <remarks>
        /// The reject response of a filter was never sent: every REJECT went as a request
        /// error "Filtered", and what the filter had made was thrown away.
        /// </remarks>
        [Test]
        public async Task ARequestTheControllerRejects_WithARejectResponse_TheStationGetsThatResponse()
        {

            var cs1 = await AStation("CS-STD-21");

            OCPPv2_1.NetworkingNode.OnAnyJSONRequestFilterDelegate reject = (timestamp, sender, connection, request, cancellationToken) =>
                Task.FromResult(
                    request.Action == "DataTransfer"
                        ? new OCPPv2_1.NetworkingNode.RequestForwardingDecision(
                              OCPP.NetworkingNode.ForwardingDecisions.REJECT,
                              new JObject(
                                  new JProperty("status",  "Rejected"),
                                  new JProperty("data",    "Not through this controller!")
                              )
                          )
                        : OCPPv2_1.NetworkingNode.RequestForwardingDecision.NEXT(request)
                );

            var rejected   = localController!.OCPP.FORWARD.RejectedMessages;
            var forwarded  = localController!.OCPP.FORWARD.ForwardedMessages;

            localController!.OCPP.FORWARD.OnAnyJSONRequestFilter += reject;

            try
            {

                var started   = Timestamp.Now;

                var transfer  = await cs1.TransferData(
                                          VendorId:        Vendor_Id. GraphDefined,
                                          MessageId:       Message_Id.GraphDefined_TestMessage,
                                          Data:            "Hello world!",
                                          RequestId:       Request_Id.Parse("4731"),
                                          RequestTimeout:  TimeSpan.FromSeconds(10)
                                      );

                Assert.Multiple(() => {
                    Assert.That(transfer.Result.ResultCode,                       Is.EqualTo(ResultCode.OK),  $"{transfer.Result}");
                    Assert.That(transfer.Status,                                  Is.EqualTo(DataTransferStatus.Rejected));
                    Assert.That(transfer.Data?.ToString(),                        Is.EqualTo("Not through this controller!"));
                    Assert.That(Waited(started),                                  Is.LessThan(TimeSpan.FromSeconds(5)));
                    Assert.That(localController.OCPP.FORWARD.RejectedMessages,   Is.EqualTo(rejected + 1), "rejected");
                    Assert.That(localController.OCPP.FORWARD.ForwardedMessages,  Is.EqualTo(forwarded),    "forwarded");
                });

            }
            finally
            {
                localController!.OCPP.FORWARD.OnAnyJSONRequestFilter -= reject;
            }

        }

        #endregion

        #region ARequestTheFilterOfItsActionRejects_WithARejectResponse_TheStationGetsThatResponse()

        /// <summary>
        /// The same of the filter of one action, which REJECTs with a response object
        /// and its JSON: a Heartbeat, answered by the controller with a time of its own.
        /// </summary>
        [Test]
        public async Task ARequestTheFilterOfItsActionRejects_WithARejectResponse_TheStationGetsThatResponse()
        {

            var cs1         = await AStation("CS-STD-22");
            var longAgo     = new DateTimeOffset(2001, 2, 3, 4, 5, 6, TimeSpan.Zero);
            var forwarded   = localController!.OCPP.FORWARD.ForwardedMessages;

            OCPPv2_1.NetworkingNode.OnHeartbeatRequestFilterDelegate reject = (timestamp, sender, connection, request, cancellationToken) => {

                var response = new OCPPv2_1.CSMS.HeartbeatResponse(
                                   request,
                                   longAgo
                               );

                return Task.FromResult(
                           OCPPv2_1.NetworkingNode.RequestForwardingDecision<HeartbeatRequest, OCPPv2_1.CSMS.HeartbeatResponse>.REJECT(
                               request,
                               response,
                               response.ToJSON()
                           )
                       );

            };

            localController!.OCPP.FORWARD.OnHeartbeatRequestFilter += reject;

            try
            {

                var heartbeat  = await cs1.SendHeartbeat(
                                           RequestTimeout:  TimeSpan.FromSeconds(10)
                                       );

                Assert.Multiple(() => {
                    Assert.That(heartbeat.Result.ResultCode,                      Is.EqualTo(ResultCode.OK),  $"{heartbeat.Result}");
                    Assert.That(heartbeat.CurrentTime,                            Is.EqualTo(longAgo));
                    Assert.That(localController.OCPP.FORWARD.ForwardedMessages,  Is.EqualTo(forwarded),      "forwarded");
                });

            }
            finally
            {
                localController!.OCPP.FORWARD.OnHeartbeatRequestFilter -= reject;
            }

        }

        #endregion

        #region ARequestTheFilterOfItsActionRejects_WithoutARejectResponse_IsRefused_AndNotAnsweredWithAMadeUpResponse()

        /// <summary>
        /// The filter of one action REJECTs without a response: the forwarding processor
        /// makes one up for its own books, and that one is not sent. The station is told
        /// with a request error.
        /// </summary>
        /// <remarks>
        /// The made-up response of a Heartbeat is a time, and that of a MeterValues an
        /// empty object: either would read as if the request was taken.
        /// </remarks>
        [Test]
        public async Task ARequestTheFilterOfItsActionRejects_WithoutARejectResponse_IsRefused_AndNotAnsweredWithAMadeUpResponse()
        {

            var cs1 = await AStation("CS-STD-23");

            OCPPv2_1.NetworkingNode.OnHeartbeatRequestFilterDelegate reject = (timestamp, sender, connection, request, cancellationToken) =>
                Task.FromResult(
                    OCPPv2_1.NetworkingNode.RequestForwardingDecision<HeartbeatRequest, OCPPv2_1.CSMS.HeartbeatResponse>.REJECT(
                        request,
                        "Not this one, and nothing to say to it!"
                    )
                );

            localController!.OCPP.FORWARD.OnHeartbeatRequestFilter += reject;

            try
            {

                var heartbeat  = await cs1.SendHeartbeat(
                                           RequestTimeout:  TimeSpan.FromSeconds(10)
                                       );

                Assert.That(heartbeat.Result.ResultCode,   Is.EqualTo(ResultCode.Filtered),  $"{heartbeat.Result}");

            }
            finally
            {
                localController!.OCPP.FORWARD.OnHeartbeatRequestFilter -= reject;
            }

        }

        #endregion

        #region ABinaryRequestTheControllerRejects_WithARejectResponse_TheStationGetsThatResponse()

        /// <summary>
        /// A filter of the controller REJECTs a station's binary request and says what
        /// to answer: the station gets that binary response.
        /// </summary>
        [Test]
        public async Task ABinaryRequestTheControllerRejects_WithARejectResponse_TheStationGetsThatResponse()
        {

            var cs1 = await AStation("CS-STD-24");

            OCPPv2_1.NetworkingNode.OnAnyBinaryRequestFilterDelegate reject = (timestamp, sender, connection, request, cancellationToken) => {

                if (request.Action != "BinaryDataTransfer" ||
                    !OCPPv2_1.NetworkingNode.BinaryDataTransferRequest.TryParse(request.Payload,
                                                                                request.RequestId,
                                                                                request.Destination,
                                                                                request.NetworkPath,
                                                                                out var transferRequest,
                                                                                out _))
                {
                    return Task.FromResult(new OCPPv2_1.NetworkingNode.RequestForwardingDecision(OCPP.NetworkingNode.ForwardingDecisions.NEXT));
                }

                return Task.FromResult(
                           new OCPPv2_1.NetworkingNode.RequestForwardingDecision(
                               OCPP.NetworkingNode.ForwardingDecisions.REJECT,
                               new OCPPv2_1.NetworkingNode.BinaryDataTransferResponse(
                                   transferRequest,
                                   BinaryDataTransferStatus.Rejected,
                                   "Not through this controller!",
                                   "Not here!".ToUTF8Bytes()
                               ).ToBinary()
                           )
                       );

            };

            var rejected  = localController!.OCPP.FORWARD.RejectedMessages;

            localController!.OCPP.FORWARD.OnAnyBinaryRequestFilter += reject;

            try
            {

                var transfer  = await cs1.TransferBinaryData(
                                          VendorId:             Vendor_Id. GraphDefined,
                                          MessageId:            Message_Id.GraphDefined_TestMessage,
                                          Data:                 "Hello world!".ToUTF8Bytes(),
                                          RequestId:            Request_Id.Parse("4734"),
                                          RequestTimeout:       TimeSpan.FromSeconds(10),
                                          SerializationFormat:  SerializationFormats.BinaryTextIds
                                      );

                Assert.Multiple(() => {
                    Assert.That(transfer.Result.ResultCode,                       Is.EqualTo(ResultCode.OK),  $"{transfer.Result}");
                    Assert.That(transfer.Status,                                  Is.EqualTo(BinaryDataTransferStatus.Rejected));
                    Assert.That(transfer.Data?.ToUTF8String(),                    Is.EqualTo("Not here!"));
                    Assert.That(localController.OCPP.FORWARD.RejectedMessages,   Is.EqualTo(rejected + 1), "rejected");
                });

            }
            finally
            {
                localController!.OCPP.FORWARD.OnAnyBinaryRequestFilter -= reject;
            }

        }

        #endregion

        #region ARequestTheControllerCannotRead_IsRefusedToTheStation()

        /// <summary>
        /// The controller cannot read a station's request it was to forward: the station
        /// is told so at once, with the reason.
        /// </summary>
        /// <remarks>
        /// A forwarding processor that cannot read a request REJECTs it without a reject
        /// response, which used to mean no answer at all.
        /// </remarks>
        [Test]
        public async Task ARequestTheControllerCannotRead_IsRefusedToTheStation()
        {

            var cs1 = await AStation("CS-STD-14");

            localController!.OCPP.CustomDataTransferRequestParser = (json, request) => throw new ArgumentException("This controller cannot read it!");

            try
            {

                var started   = Timestamp.Now;

                var transfer  = await cs1.TransferData(
                                          VendorId:        Vendor_Id. GraphDefined,
                                          MessageId:       Message_Id.GraphDefined_TestMessage,
                                          Data:            "Hello world!",
                                          RequestId:       Request_Id.Parse("4723"),
                                          RequestTimeout:  TimeSpan.FromSeconds(10)
                                      );

                Assert.Multiple(() => {
                    Assert.That(transfer.Result.ResultCode,   Is.EqualTo(ResultCode.Filtered),  $"{transfer.Result}");
                    Assert.That(transfer.Result.Description,  Does.Contain("This controller cannot read it!"));
                    Assert.That(Waited(started),              Is.LessThan(TimeSpan.FromSeconds(5)));
                });

            }
            finally
            {
                localController!.OCPP.CustomDataTransferRequestParser = null;
            }

        }

        #endregion

        #region AForwardedBinaryRequest_IsCountedAsForwarded_AndNotAsDropped()

        /// <summary>
        /// A binary request the controller forwards counts as forwarded, and as nothing else.
        /// </summary>
        /// <remarks>
        /// Binary requests were not counted at all, and their REPLACE began a chain of its
        /// own after the FORWARD branch, as for JSON requests.
        /// </remarks>
        [Test]
        public async Task AForwardedBinaryRequest_IsCountedAsForwarded_AndNotAsDropped()
        {

            var cs1        = await AStation("CS-STD-15");

            var forwarded  = localController!.OCPP.FORWARD.ForwardedMessages;
            var dropped    = localController!.OCPP.FORWARD.DroppedMessages;

            var transfer   = await cs1.TransferBinaryData(
                                       VendorId:             Vendor_Id. GraphDefined,
                                       MessageId:            Message_Id.GraphDefined_TestMessage,
                                       Data:                 "Hello world!".ToUTF8Bytes(),
                                       RequestTimeout:       TimeSpan.FromSeconds(10),
                                       SerializationFormat:  SerializationFormats.BinaryTextIds
                                   );

            Assert.Multiple(() => {
                Assert.That(transfer.Result.ResultCode,                          Is.EqualTo(ResultCode.OK), $"{transfer.Result}");
                Assert.That(localController.OCPP.FORWARD.ForwardedMessages,     Is.EqualTo(forwarded + 1), "forwarded");
                Assert.That(localController.OCPP.FORWARD.DroppedMessages,       Is.EqualTo(dropped),       "dropped");
            });

        }

        #endregion

        #region ABinaryRequestTheControllerRejects_WithoutARejectResponse_IsRefusedToTheStation()

        /// <summary>
        /// A filter of the controller REJECTs a station's binary request without saying
        /// what to answer: the station is told so at once, with a binary request error.
        /// </summary>
        [Test]
        public async Task ABinaryRequestTheControllerRejects_WithoutARejectResponse_IsRefusedToTheStation()
        {

            var cs1 = await AStation("CS-STD-16");

            OCPPv2_1.NetworkingNode.OnAnyBinaryRequestFilterDelegate reject = (timestamp, sender, connection, request, cancellationToken) =>
                Task.FromResult(
                    request.Action == "BinaryDataTransfer"
                        ? OCPPv2_1.NetworkingNode.RequestForwardingDecision.REJECT("Not through this controller!")
                        : new OCPPv2_1.NetworkingNode.RequestForwardingDecision(OCPP.NetworkingNode.ForwardingDecisions.NEXT)
                );

            var rejected  = localController!.OCPP.FORWARD.RejectedMessages;

            localController!.OCPP.FORWARD.OnAnyBinaryRequestFilter += reject;

            try
            {

                var started   = Timestamp.Now;

                var transfer  = await cs1.TransferBinaryData(
                                          VendorId:             Vendor_Id. GraphDefined,
                                          MessageId:            Message_Id.GraphDefined_TestMessage,
                                          Data:                 "Hello world!".ToUTF8Bytes(),
                                          RequestId:            Request_Id.Parse("4724"),
                                          RequestTimeout:       TimeSpan.FromSeconds(10),
                                          SerializationFormat:  SerializationFormats.BinaryTextIds
                                      );

                Assert.Multiple(() => {
                    Assert.That(transfer.Result.ResultCode,                       Is.EqualTo(ResultCode.Filtered),  $"{transfer.Result}");
                    Assert.That(transfer.Result.Description,                      Is.EqualTo("Not through this controller!"));
                    Assert.That(Waited(started),                                  Is.LessThan(TimeSpan.FromSeconds(5)));
                    Assert.That(localController.OCPP.FORWARD.RejectedMessages,   Is.EqualTo(rejected + 1), "rejected");
                });

            }
            finally
            {
                localController!.OCPP.FORWARD.OnAnyBinaryRequestFilter -= reject;
            }

        }

        #endregion

        #region ASendTheControllerDoesNotForward_IsNotAnswered(Format, Why)

        /// <summary>
        /// A station's SEND the controller has no processor for, or one a filter of the
        /// controller REJECTs - even with a reject response -: the station hears nothing
        /// of it, and a rejected one goes no further.
        /// </summary>
        /// <remarks>
        /// "The receiver SHALL NOT respond to a SEND message with a CALLRESULT or CALLERROR
        /// message" (OCPP 2.1 Edition 2, Part 4, 4.2.4). The controller used to send a
        /// request error for both.
        /// </remarks>
        [TestCase("JSON",   "unknown")]
        [TestCase("JSON",   "rejected")]
        [TestCase("Binary", "unknown")]
        [TestCase("Binary", "rejected")]
        public async Task ASendTheControllerDoesNotForward_IsNotAnswered(String Format, String Why)
        {

            var cs1      = await AStation("CS-STD-17");
            var sendId   = Request_Id.NewRandom();
            var seen     = new ConcurrentQueue<Request_Id>();
            var arrived  = new ConcurrentQueue<Request_Id>();
            var errors   = new ConcurrentQueue<Request_Id>();

            OCPPv2_1.NetworkingNode.OnAnyJSONSendMessageFilterDelegate rejectJSON = (timestamp, sender, connection, message, cancellationToken) => {
                seen.Enqueue(message.MessageId);
                return Task.FromResult(
                           Why == "rejected"
                               ? new OCPPv2_1.NetworkingNode.MessageForwardingDecision(OCPP.NetworkingNode.ForwardingDecisions.REJECT, new JObject(), RejectMessage: "Not through this controller!")
                               : new OCPPv2_1.NetworkingNode.MessageForwardingDecision(OCPP.NetworkingNode.ForwardingDecisions.NEXT)
                       );
            };

            OCPPv2_1.NetworkingNode.OnAnyBinarySendMessageFilterDelegate rejectBinary = (timestamp, sender, connection, message, cancellationToken) => {
                seen.Enqueue(message.MessageId);
                return Task.FromResult(
                           Why == "rejected"
                               ? new OCPPv2_1.NetworkingNode.MessageForwardingDecision(OCPP.NetworkingNode.ForwardingDecisions.REJECT, Array.Empty<Byte>(), RejectMessage: "Not through this controller!")
                               : new OCPPv2_1.NetworkingNode.MessageForwardingDecision(OCPP.NetworkingNode.ForwardingDecisions.NEXT)
                       );
            };

            OCPPv2_1.NetworkingNode.OnJSONRequestErrorMessageSentDelegate    jsonError     = (timestamp, sender, connection, error, result, cancellationToken) => { errors. Enqueue(error.  RequestId); return Task.CompletedTask; };
            OCPPv2_1.NetworkingNode.OnBinaryRequestErrorMessageSentDelegate  binaryError   = (timestamp, sender, connection, error, result, cancellationToken) => { errors. Enqueue(error.  RequestId); return Task.CompletedTask; };
            OCPPv2_1.NetworkingNode.OnJSONSendMessageReceivedDelegate        jsonArrived   = (timestamp, sender, connection, message,       cancellationToken) => { arrived.Enqueue(message.MessageId); return Task.CompletedTask; };
            OCPPv2_1.NetworkingNode.OnBinarySendMessageReceivedDelegate      binaryArrived = (timestamp, sender, connection, message,       cancellationToken) => { arrived.Enqueue(message.MessageId); return Task.CompletedTask; };

            localController!.OCPP.FORWARD.OnAnyJSONSendMessageFilter       += rejectJSON;
            localController!.OCPP.FORWARD.OnAnyBinarySendMessageFilter     += rejectBinary;
            localController!.OCPP.OUT.    OnJSONRequestErrorMessageSent    += jsonError;
            localController!.OCPP.OUT.    OnBinaryRequestErrorMessageSent  += binaryError;
            testCSMS1!.      OCPP.IN.     OnJSONSendMessageReceived        += jsonArrived;
            testCSMS1!.      OCPP.IN.     OnBinarySendMessageReceived      += binaryArrived;

            try
            {

                if (Format == "JSON")
                    await cs1.OCPP.OUT.SendJSONSendMessage(
                              new OCPP_JSONSendMessage(
                                  Timestamp.Now,
                                  EventTracking_Id.New,
                                  NetworkingMode.Standard,
                                  SourceRouting.CSMS,
                                  NetworkPath.From(cs1.Id),
                                  sendId,
                                  "NoSuchSend",
                                  new JObject()
                              )
                          );

                else
                    await cs1.OCPP.OUT.SendBinarySendMessage(
                              new OCPP_BinarySendMessage(
                                  Timestamp.Now,
                                  EventTracking_Id.New,
                                  NetworkingMode.Standard,
                                  SourceRouting.CSMS,
                                  NetworkPath.From(cs1.Id),
                                  sendId,
                                  "NoSuchSend",
                                  "Hello world!".ToUTF8Bytes()
                              )
                          );

                var until = DateTime.UtcNow + TimeSpan.FromSeconds(10);

                while (seen.IsEmpty && DateTime.UtcNow < until)
                    await Task.Delay(50);

                // An error would go right after it, and so would the SEND itself.
                await Task.Delay(500);

                Assert.Multiple(() => {

                    Assert.That(seen,    Has.Member(sendId),     "the SEND did not reach the controller's forwarding");
                    Assert.That(errors,  Has.No.Member(sendId),  "the controller answered a SEND with an error");

                    if (Why == "rejected")
                        Assert.That(arrived,  Has.No.Member(sendId),  "a rejected SEND was forwarded");

                });

            }
            finally
            {
                localController!.OCPP.FORWARD.OnAnyJSONSendMessageFilter       -= rejectJSON;
                localController!.OCPP.FORWARD.OnAnyBinarySendMessageFilter     -= rejectBinary;
                localController!.OCPP.OUT.    OnJSONRequestErrorMessageSent    -= jsonError;
                localController!.OCPP.OUT.    OnBinaryRequestErrorMessageSent  -= binaryError;
                testCSMS1!.      OCPP.IN.     OnJSONSendMessageReceived        -= jsonArrived;
                testCSMS1!.      OCPP.IN.     OnBinarySendMessageReceived      -= binaryArrived;
            }

        }

        #endregion

        #region AnUnknownAction_IsRefusedToTheControllerThatSentIt(Format)

        /// <summary>
        /// The controller asks its CSMS something the CSMS has no processor for, in JSON
        /// and in binary: the refusal comes back over the connection the CSMS accepted, at
        /// once.
        /// </summary>
        /// <remarks>
        /// The refusal was addressed to nobody. Over a client connection that did not
        /// matter (84b12cf2), but a server looks its connection up by the destination, and
        /// found none for nobody.
        /// </remarks>
        [TestCase("JSON")]
        [TestCase("Binary")]
        public async Task AnUnknownAction_IsRefusedToTheControllerThatSentIt(String Format)
        {

            var started  = Timestamp.Now;

            var state    = Format == "JSON"

                               ? await localController!.OCPP.OUT.SendJSONRequestAndWait(
                                           new OCPP_JSONRequestMessage(
                                               RequestTimestamp:  Timestamp.Now,
                                               EventTrackingId:   EventTracking_Id.New,
                                               NetworkingMode:    NetworkingMode.Standard,
                                               Destination:       SourceRouting.CSMS,
                                               NetworkPath:       NetworkPath.From(localController.Id),
                                               RequestId:         Request_Id.NewRandom(),
                                               Action:            "NoSuchAction",
                                               Payload:           new JObject(),
                                               RequestTimeout:    Timestamp.Now + TimeSpan.FromSeconds(10)
                                           )
                                       )

                               : await localController!.OCPP.OUT.SendBinaryRequestAndWait(
                                           new OCPP_BinaryRequestMessage(
                                               RequestTimestamp:  Timestamp.Now,
                                               EventTrackingId:   EventTracking_Id.New,
                                               NetworkingMode:    NetworkingMode.Standard,
                                               Destination:       SourceRouting.CSMS,
                                               NetworkPath:       NetworkPath.From(localController.Id),
                                               RequestId:         Request_Id.NewRandom(),
                                               Action:            "NoSuchBinaryAction",
                                               Payload:           "Hello world!".ToUTF8Bytes(),
                                               RequestTimeout:    Timestamp.Now + TimeSpan.FromSeconds(10)
                                           )
                                       );

            Assert.Multiple(() => {
                Assert.That(state.JSONRequestErrorMessage?.ErrorCode,  Is.EqualTo(ResultCode.NotImplemented),
                            $"The CSMS's refusal did not reach the controller: {state.JSONRequestErrorMessage?.ErrorCode}");
                Assert.That(Waited(started),                           Is.LessThan(TimeSpan.FromSeconds(5)));
            });

        }

        #endregion


        #region ADiagnosticsMessage_CanBeFiltered()

        /// <summary>
        /// The filter of a diagnostics message decides as that of any other message: what it
        /// rejects is not forwarded, and what it lets pass is.
        /// </summary>
        [Test]
        public async Task ADiagnosticsMessage_CanBeFiltered()
        {

            var cs1         = await AStation("CS-STD-40");
            var filtered    = new List<NotifyDNSPushTestResultRequest>();
            var forwards    = false;

            OCPPv2_1.NetworkingNode.OnNotifyDNSPushTestResultRequestFilterDelegate filter = (timestamp, sender, connection, request, cancellationToken) => {

                filtered.Add(request);

                return Task.FromResult(
                           forwards
                               ? new OCPPv2_1.NetworkingNode.RequestForwardingDecision<NotifyDNSPushTestResultRequest, OCPPv2_1.CSMS.NotifyDNSPushTestResultResponse>(request, cloud.charging.open.protocols.OCPP.NetworkingNode.ForwardingDecisions.FORWARD)
                               : OCPPv2_1.NetworkingNode.RequestForwardingDecision<NotifyDNSPushTestResultRequest, OCPPv2_1.CSMS.NotifyDNSPushTestResultResponse>.REJECT(request, "Not this one!")
                       );

            };

            localController!.OCPP.FORWARD.OnNotifyDNSPushTestResultRequestFilter += filter;

            try
            {

                var before    = localController.OCPP.FORWARD.ForwardedMessages;

                var rejected  = await cs1.NotifyDNSPushTestResult(
                                          TestRequestId:   42,
                                          Stage:           "Subscribed",
                                          RequestTimeout:  TimeSpan.FromSeconds(10)
                                      );

                var between   = localController.OCPP.FORWARD.ForwardedMessages;
                forwards      = true;

                await cs1.NotifyDNSPushTestResult(
                          TestRequestId:   43,
                          Stage:           "Subscribed",
                          RequestTimeout:  TimeSpan.FromSeconds(10)
                      );

                Assert.Multiple(() => {
                    Assert.That(rejected.Result.ResultCode,                      Is.EqualTo(ResultCode.Filtered),  $"{rejected.Result}");
                    Assert.That(between,                                         Is.EqualTo(before),               "not forwarded");
                    Assert.That(localController.OCPP.FORWARD.ForwardedMessages,  Is.GreaterThan(between),          "forwarded");
                    Assert.That(filtered.Select(request => request.TestRequestId),  Is.EqualTo(new[] { 42, 43 }));
                });

            }
            finally
            {
                localController!.OCPP.FORWARD.OnNotifyDNSPushTestResultRequestFilter -= filter;
            }

        }

        #endregion

        #region EveryDiagnosticsMessage_HasAFilter(Action)

        /// <summary>
        /// Without its method an action is treated by the default decision, and nobody is asked.
        /// </summary>
        [Test]
        public void EveryDiagnosticsMessage_HasAFilter([Values("AdjustTimeScale", "AttachCable",   "GetDNSSubscriptions", "GetExecutingEnvironment", "GetPWMValue",
                                                               "QueryDNS",        "QueryModbus",   "SetCEVoltage",        "SetCPVoltage",            "SetErrorState",
                                                               "SetIDVoltage",    "SwipeRFIDCard", "TestDNSPush",         "TimeTravel",              "NotifyDNSPushTestResult")] String Action)
        {

            var forward = typeof(OCPPv2_1.NetworkingNode.OCPPWebSocketAdapterFORWARD);

            Assert.Multiple(() => {
                Assert.That(forward.GetMethod($"Forward_{Action}"),           Is.Not.Null);
                Assert.That(forward.GetEvent ($"On{Action}RequestFilter"),    Is.Not.Null);
            });

        }

        #endregion

    }

}
