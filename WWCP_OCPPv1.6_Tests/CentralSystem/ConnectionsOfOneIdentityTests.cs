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

using NUnit.Framework;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPPv1_6.CP;
using cloud.charging.open.protocols.OCPPv1_6.NetworkingNode;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.tests.CentralSystem
{

    /// <summary>
    /// Two charge points of one identity at one central system (white paper
    /// "EVQI Transport", section 12.6), as the OCPP 2.1 charging stations of
    /// their own test: the one kept out tells the central system after its
    /// third 409 in a row, the one whose place was taken after its 4000 - each
    /// with a security event, once it is connected again.
    /// </summary>
    /// <remarks>
    /// Either is what a stolen password looks like from the charge point. It
    /// cannot tell it from a copy of itself or from a path that changed without
    /// the central system noticing; the central system, told, sees both
    /// addresses.
    /// </remarks>
    [TestFixture]
    public class ConnectionsOfOneIdentityTests : ACentralSystemTests
    {

        #region Data

        private readonly List<TestChargePointNode> chargePoints = [];

        #endregion

        #region StopTheChargePoints()

        [TearDown]
        public async Task StopTheChargePoints()
        {

            foreach (var chargePoint in chargePoints)
                await chargePoint.Stop();

            chargePoints.Clear();

            if (testBackendWebSockets01 is not null)
            {
                testBackendWebSockets01.DuplicatePolicy      = WebSocketDuplicatePolicy.Probe;
                testBackendWebSockets01.DuplicateRetryAfter  = TimeSpan.FromSeconds(30);
            }

        }

        #endregion


        #region (private) NewChargePoint(Id)

        /// <summary>
        /// A charge point that comes back quickly - and, superseded, after a
        /// second - and tries its offline queue every second.
        /// </summary>
        private TestChargePointNode NewChargePoint(String Id)
        {

            var chargePoint = new TestChargePointNode(
                                  ChargeBoxId:            NetworkingNode_Id.Parse(Id),
                                  Connectors:             [ new ConnectorSpec(Availabilities.Operative, MaxPower: Watt.FromKW(22)) ],
                                  ChargePointVendor:      "GraphDefined OEM #1",
                                  ChargePointModel:       "VCP.1",
                                  DisableSendHeartbeats:  true,
                                  HTTPAPI_Disabled:       true,
                                  WebAPI_Disabled:        true,
                                  DNSClient:              testCentralSystem01!.DNSClient
                              ) {
                                      ReconnectPolicy    = new WebSocketClientReconnectPolicy(
                                                               InitialDelay:       TimeSpan.FromMilliseconds(100),
                                                               MaxDelay:           TimeSpan.FromMilliseconds(200),
                                                               SupersededBackOff:  TimeSpan.FromSeconds(1)
                                                           ),
                                      OfflineQueueRetry  = TimeSpan.FromSeconds(1)
                                  };

            chargePoints.Add(chargePoint);

            return chargePoint;

        }

        #endregion

        #region (private) Connect(ChargePoint)

        private Task<HTTPResponse> Connect(TestChargePointNode ChargePoint)
        {

            testCentralSystem01!.AddOrUpdateHTTPBasicAuth(ChargePoint.Id, "1234abcd");

            return ChargePoint.ConnectOCPPWebSocketClient(
                       RemoteURL:                URL.Parse($"http://127.0.0.1:{testBackendWebSockets01!.IPPort}/{ChargePoint.Id}"),
                       HTTPAuthentication:       HTTPBasicAuthentication.Create(ChargePoint.Id.ToString(), "1234abcd"),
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


        #region AChargePointKeptOut_TellsTheCentralSystem_AfterItsThirdRefusal()

        /// <summary>
        /// The first charge point answers the central system's probe, and the
        /// second is refused with 409 again and again: it keeps trying, and once
        /// the first is gone and it is let in, the central system learns of the
        /// "DuplicateIdentity" - once.
        /// </summary>
        [Test]
        [CancelAfter(90_000)]
        public async Task AChargePointKeptOut_TellsTheCentralSystem_AfterItsThirdRefusal()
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

            testBackendWebSockets01!.DuplicateRetryAfter     = TimeSpan.FromSeconds(1);
            testBackendWebSockets01. OnDuplicateConnection  += duplicate;
            testCentralSystem01!.OCPP.IN.OnSecurityEventNotificationRequestReceived += securityEventReceived;

            try
            {

                var first   = NewChargePoint("GD16-DUP-001");
                var second  = NewChargePoint("GD16-DUP-001");

                Assert.That((await Connect(first)). HTTPStatusCode, Is.EqualTo(HTTPStatusCode.SwitchingProtocols));
                Assert.That((await Connect(second)).HTTPStatusCode, Is.EqualTo(HTTPStatusCode.Conflict));

                Assert.That(await Eventually(() => Volatile.Read(ref refusals) >= 4, TimeSpan.FromSeconds(30)), Is.True,
                            $"The charge point kept out was refused {refusals} time(s), and stopped trying.");

                Assert.That(securityEvents, Is.Empty,
                            "The central system was told while the charge point kept out could not reach it.");

                await first.Stop();

                Assert.That(await Eventually(() => !securityEvents.IsEmpty, TimeSpan.FromSeconds(30)), Is.True,
                            "The charge point kept out did not tell the central system once it was let in.");

                // Long enough for a second one to arrive, had the fourth refusal been told as well.
                await Task.Delay(TimeSpan.FromSeconds(2));

                Assert.Multiple(() => {
                    Assert.That(securityEvents.Single().Type,      Is.EqualTo(SecurityEvent.DuplicateIdentity));
                    Assert.That(securityEvents.Single().TechInfo,  Does.Contain("409 3 times in a row"));
                });

            }
            finally
            {
                testBackendWebSockets01.OnDuplicateConnection -= duplicate;
                testCentralSystem01.OCPP.IN.OnSecurityEventNotificationRequestReceived -= securityEventReceived;
            }

        }

        #endregion

        #region AChargePointSuperseded_TellsTheCentralSystem_OnceItIsBack()

        /// <summary>
        /// Under Replace the second charge point takes the place of the first,
        /// which is closed with 4000: it stays away for its SupersededBackOff,
        /// comes back, and tells the central system of the "ConnectionSuperseded".
        /// </summary>
        [Test]
        [CancelAfter(90_000)]
        public async Task AChargePointSuperseded_TellsTheCentralSystem_OnceItIsBack()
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

            testBackendWebSockets01!.DuplicatePolicy         = WebSocketDuplicatePolicy.Replace;
            testBackendWebSockets01. OnDuplicateConnection  += duplicate;
            testCentralSystem01!.OCPP.IN.OnSecurityEventNotificationRequestReceived += securityEventReceived;

            try
            {

                var first   = NewChargePoint("GD16-DUP-002");
                var second  = NewChargePoint("GD16-DUP-002");

                Assert.That((await Connect(first)). HTTPStatusCode, Is.EqualTo(HTTPStatusCode.SwitchingProtocols));
                Assert.That((await Connect(second)).HTTPStatusCode, Is.EqualTo(HTTPStatusCode.SwitchingProtocols));

                Assert.That(await Eventually(() => !securityEvents.IsEmpty, TimeSpan.FromSeconds(30)), Is.True,
                            "The superseded charge point did not tell the central system once it was back.");

                var told = securityEvents.First();

                Assert.Multiple(() => {

                    Assert.That(told.Type,      Is.EqualTo(SecurityEvent.ConnectionSuperseded));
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
                testBackendWebSockets01.OnDuplicateConnection -= duplicate;
                testCentralSystem01.OCPP.IN.OnSecurityEventNotificationRequestReceived -= securityEventReceived;
            }

        }

        #endregion

    }

}
