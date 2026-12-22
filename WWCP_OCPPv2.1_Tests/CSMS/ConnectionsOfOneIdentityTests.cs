/*
 * Copyright (c) 2014-2026 GraphDefined GmbH <achim.friedland@graphdefined.com>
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

using NUnit.Framework;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.CSMS
{

    /// <summary>
    /// Two charging stations of one identity at one CSMS (white paper "EVQI
    /// Transport", section 12.6): the one kept out tells the CSMS after its
    /// third 409 in a row, the one whose place was taken after its 4000 - each
    /// with a security event, once it is connected again.
    /// </summary>
    /// <remarks>
    /// Either is what a stolen password looks like from the station. The
    /// station cannot tell it from a copy of itself or from a path that changed
    /// without the CSMS noticing; the CSMS, told, sees both addresses.
    /// </remarks>
    [TestFixture]
    public class ConnectionsOfOneIdentityTests : ACSMSTests
    {

        #region Data

        private readonly List<TestChargingStationNode> chargingStations = [];

        #endregion

        #region StopTheChargingStations()

        [TearDown]
        public async Task StopTheChargingStations()
        {

            foreach (var chargingStation in chargingStations)
                await chargingStation.Stop();

            chargingStations.Clear();

            if (testBackendWebSockets1 is not null)
            {
                testBackendWebSockets1.DuplicatePolicy      = WebSocketDuplicatePolicy.Probe;
                testBackendWebSockets1.DuplicateRetryAfter  = TimeSpan.FromSeconds(30);
            }

        }

        #endregion


        #region (private) NewChargingStation(Id)

        /// <summary>
        /// A charging station that comes back quickly - and, superseded, after a
        /// second - and tries its offline queue every second.
        /// </summary>
        private TestChargingStationNode NewChargingStation(String Id)
        {

            var chargingStation = new TestChargingStationNode(
                                      Id:                     NetworkingNode_Id.Parse(Id),
                                      VendorName:             "GraphDefined OEM #1",
                                      Model:                  "VCP.1",
                                      DisableSendHeartbeats:  true,
                                      HTTPAPI_Disabled:       true,
                                      WebAPI_Disabled:        true,
                                      DNSClient:              testCSMS1!.DNSClient
                                  ) {
                                      ReconnectPolicy    = new WebSocketClientReconnectPolicy(
                                                               InitialDelay:       TimeSpan.FromMilliseconds(100),
                                                               MaxDelay:           TimeSpan.FromMilliseconds(200),
                                                               SupersededBackOff:  TimeSpan.FromSeconds(1)
                                                           ),
                                      OfflineQueueRetry  = TimeSpan.FromSeconds(1)
                                  };

            chargingStations.Add(chargingStation);

            return chargingStation;

        }

        #endregion

        #region (private) Connect(ChargingStation)

        private Task<HTTPResponse> Connect(TestChargingStationNode ChargingStation)
        {

            testCSMS1!.AddOrUpdateHTTPBasicAuth(ChargingStation.Id, "1234abcd");

            return ChargingStation.ConnectOCPPWebSocketClient(
                       NextHopNetworkingNodeId:  NetworkingNode_Id.CSMS,
                       RemoteURL:                URL.Parse($"http://127.0.0.1:{testBackendWebSockets1!.IPPort}/{ChargingStation.Id}"),
                       HTTPAuthentication:       HTTPBasicAuthentication.Create(ChargingStation.Id.ToString(), "1234abcd"),
                       DisableWebSocketPings:    true,
                       HandshakeTimeout:         Handshakes.Within
                   );

        }

        #endregion

        #region (private static) Eventually(Condition, Within)

        private static async Task<Boolean> Eventually(Func<Boolean>  Condition,
                                                      TimeSpan       Within)
        {

            var until = DateTimeOffset.UtcNow + Within;

            while (DateTimeOffset.UtcNow < until)
            {

                if (Condition())
                    return true;

                await Task.Delay(50);

            }

            return Condition();

        }

        #endregion


        #region AStationKeptOut_TellsTheCSMS_AfterItsThirdRefusal()

        /// <summary>
        /// The first station answers the CSMS's probe, and the second is refused
        /// with 409 again and again: it keeps trying, and once the first is gone
        /// and it is let in, the CSMS learns of the "DuplicateIdentity" - once.
        /// </summary>
        [Test]
        [CancelAfter(90_000)]
        public async Task AStationKeptOut_TellsTheCSMS_AfterItsThirdRefusal()
        {

            var securityEvents  = new ConcurrentQueue<SecurityEventNotificationRequest>();
            var refusals        = 0;

            OnSecurityEventNotificationRequestReceivedDelegate securityEventReceived = (timestamp, sender, connection, request, ct) => {
                securityEvents.Enqueue(request);
                return Task.CompletedTask;
            };

            OnWebSocketDuplicateConnectionDelegate duplicate = (timestamp, sender, decision, ct) => {
                if (decision.Decision == WebSocketDuplicateDecision.Refused)
                    Interlocked.Increment(ref refusals);
                return Task.CompletedTask;
            };

            testBackendWebSockets1!.DuplicateRetryAfter     = TimeSpan.FromSeconds(1);
            testBackendWebSockets1. OnDuplicateConnection  += duplicate;
            testCSMS1!.OCPP.IN.OnSecurityEventNotificationRequestReceived += securityEventReceived;

            try
            {

                var first   = NewChargingStation("GD-DUP-001");
                var second  = NewChargingStation("GD-DUP-001");

                Assert.That((await Connect(first)). HTTPStatusCode, Is.EqualTo(HTTPStatusCode.SwitchingProtocols));
                Assert.That((await Connect(second)).HTTPStatusCode, Is.EqualTo(HTTPStatusCode.Conflict));

                Assert.That(await Eventually(() => Volatile.Read(ref refusals) >= 4, TimeSpan.FromSeconds(30)), Is.True,
                            $"The station kept out was refused {refusals} time(s), and stopped trying.");

                Assert.That(securityEvents, Is.Empty,
                            "The CSMS was told while the station kept out could not reach it.");

                await first.Stop();

                Assert.That(await Eventually(() => !securityEvents.IsEmpty, TimeSpan.FromSeconds(30)), Is.True,
                            "The station kept out did not tell the CSMS once it was let in.");

                // Long enough for a second one to arrive, had the fourth refusal been told as well.
                await Task.Delay(TimeSpan.FromSeconds(2));

                Assert.Multiple(() => {
                    Assert.That(securityEvents.Single().Type,      Is.EqualTo(SecurityEventType.DuplicateIdentity));
                    Assert.That(securityEvents.Single().TechInfo,  Does.Contain("409 3 times in a row"));
                });

            }
            finally
            {
                testBackendWebSockets1.OnDuplicateConnection -= duplicate;
                testCSMS1.OCPP.IN.OnSecurityEventNotificationRequestReceived -= securityEventReceived;
            }

        }

        #endregion

        #region AStationSuperseded_TellsTheCSMS_OnceItIsBack()

        /// <summary>
        /// Under Replace the second station takes the place of the first, which
        /// is closed with 4000: it stays away for its SupersededBackOff, comes
        /// back, and tells the CSMS of the "ConnectionSuperseded".
        /// </summary>
        [Test]
        [CancelAfter(90_000)]
        public async Task AStationSuperseded_TellsTheCSMS_OnceItIsBack()
        {

            var securityEvents  = new ConcurrentQueue<SecurityEventNotificationRequest>();
            var replaced        = new ConcurrentQueue<DateTimeOffset>();

            OnSecurityEventNotificationRequestReceivedDelegate securityEventReceived = (timestamp, sender, connection, request, ct) => {
                securityEvents.Enqueue(request);
                return Task.CompletedTask;
            };

            OnWebSocketDuplicateConnectionDelegate duplicate = (timestamp, sender, decision, ct) => {
                if (decision.Decision == WebSocketDuplicateDecision.Replaced)
                    replaced.Enqueue(timestamp);
                return Task.CompletedTask;
            };

            testBackendWebSockets1!.DuplicatePolicy         = WebSocketDuplicatePolicy.Replace;
            testBackendWebSockets1. OnDuplicateConnection  += duplicate;
            testCSMS1!.OCPP.IN.OnSecurityEventNotificationRequestReceived += securityEventReceived;

            try
            {

                var first   = NewChargingStation("GD-DUP-002");
                var second  = NewChargingStation("GD-DUP-002");

                Assert.That((await Connect(first)). HTTPStatusCode, Is.EqualTo(HTTPStatusCode.SwitchingProtocols));
                Assert.That((await Connect(second)).HTTPStatusCode, Is.EqualTo(HTTPStatusCode.SwitchingProtocols));

                Assert.That(await Eventually(() => !securityEvents.IsEmpty, TimeSpan.FromSeconds(30)), Is.True,
                            "The superseded station did not tell the CSMS once it was back.");

                var told = securityEvents.First();

                Assert.Multiple(() => {

                    Assert.That(told.Type,      Is.EqualTo(SecurityEventType.ConnectionSuperseded));
                    Assert.That(told.TechInfo,  Does.Contain("closed with 4000"));

                    // Each comes back after its second of SupersededBackOff, and not
                    // within a fifth of one, as it did before.
                    var takeovers = replaced.ToArray();

                    for (var i = 1; i < takeovers.Length; i++)
                        Assert.That(takeovers[i] - takeovers[i - 1], Is.GreaterThanOrEqualTo(TimeSpan.FromMilliseconds(900)),
                                    $"Takeover {i} came {(takeovers[i] - takeovers[i - 1]).TotalMilliseconds:F0} ms after the one before.");

                });

            }
            finally
            {
                testBackendWebSockets1.OnDuplicateConnection -= duplicate;
                testCSMS1.OCPP.IN.OnSecurityEventNotificationRequestReceived -= securityEventReceived;
            }

        }

        #endregion

    }

}
