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
using org.GraphDefined.Vanaheimr.Hermod.SSH;
using org.GraphDefined.Vanaheimr.Hermod.SSH.Client;
using org.GraphDefined.Vanaheimr.Hermod.SSH.Server;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;

using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP.SSH;
using cloud.charging.open.protocols.OCPP.NetworkingNode;
using cloud.charging.open.protocols.OCPPv1_6.CP;
using cloud.charging.open.protocols.OCPPv1_6.NetworkingNode;
using cloud.charging.open.protocols.OCPPv1_6.tests.CentralSystem;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.tests.SSH
{

    /// <summary>
    /// Two charge points of one identity at one central system over SSH (white paper "EVQI Transport",
    /// section 12.6), as <see cref="ConnectionsOfOneIdentityTests"/> over WebSockets: the one kept out tells
    /// the central system after its third HELLO refused with "connection-exists" in a row, the one whose
    /// place was taken after its 4000 - each with a security event, once it is connected again.
    /// </summary>
    [TestFixture]
    public class SshConnectionsOfOneIdentityTests : ACentralSystemTests
    {

        #region Data

        private readonly ISshHostKey                    hostKey           = SshHostKey.GenerateEd25519();
        private readonly ISshHostKey                    chargePointKey    = SshHostKey.GenerateEd25519();

        private readonly List<TestChargePointNode>      chargePoints      = [];

        // Under Probe, refusing for 1 to 2 seconds; and under Replace.
        private OCPPSshServer?                          probing;
        private SshServer?                              probingListener;
        private OCPPSshServer?                          replacing;
        private SshServer?                              replacingListener;

        #endregion

        #region SetupEachTest() / ShutdownEachTest()

        /// <summary>
        /// The central system of each test, with an SSH server under Probe -
        /// refusing for 1 to 2 seconds - and one under Replace.
        /// </summary>
        [SetUp]
        public override void SetupEachTest()
        {

            base.SetupEachTest();

            probing            = testCentralSystem01!.AttachOCPPSshSubsystem(new SshMessageServerOptions {
                                                                                Subsystem            = OCPPSshServer.OCPPSubsystem,
                                                                                ProbeTimeout         = TimeSpan.FromSeconds(1),
                                                                                DuplicateRetryAfter  = TimeSpan.FromSeconds(1)
                                                                            });

            replacing          = testCentralSystem01!.AttachOCPPSshSubsystem(new SshMessageServerOptions {
                                                                                Subsystem            = OCPPSshServer.OCPPSubsystem,
                                                                                DuplicatePolicy      = SshDuplicatePolicy.Replace
                                                                            });

            probingListener    = Listen(probing).  GetAwaiter().GetResult();
            replacingListener  = Listen(replacing).GetAwaiter().GetResult();

        }

        [TearDown]
        public override async Task ShutdownEachTest()
        {

            foreach (var chargePoint in chargePoints)
                await chargePoint.Stop();

            chargePoints.Clear();

            if (probingListener is not null)
                await probingListener.DisposeAsync();

            if (replacingListener is not null)
                await replacingListener.DisposeAsync();

            probingListener    = null;
            replacingListener  = null;

            await base.ShutdownEachTest();

        }

        #endregion


        #region (private) Listen(Server)

        private async Task<SshServer> Listen(OCPPSshServer Server)
        {

            var listener = new SshServer(new SshServerOptions {
                               HostKeys       = [ hostKey ],
                               Authenticator  = SshUserAuthenticator.ForAuthorizedKeys(chargePointKey.PublicKeyBlob),
                               Subsystems     = (session, name, ct) => ValueTask.FromResult(name == OCPPSshServer.OCPPSubsystem ? Server.Handler : null)
                           });

            await listener.StartAsync(new IPSocket(IPv4Address.Localhost, IPPort.Auto), CancellationToken.None);

            return listener;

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

        #region (private) Connect(ChargePoint, Listener)

        private Task<OCPPClientConnectResult> Connect(TestChargePointNode  ChargePoint,
                                                      SshServer                Listener)

            => ChargePoint.ConnectOCPPClient(
                   URL.Parse($"ssh://{ChargePoint.Id}@127.0.0.1:{Listener.LocalEndPoint.Port}"),
                   Subprotocols: Offered,
                   Ssh: new SSHClientOptions {
                            Username       = User_Id.Parse(ChargePoint.Id.ToString()),
                            VerifyHostKey  = blob => blob.AsSpan().SequenceEqual(hostKey.PublicKeyBlob),
                            Credentials    = [ chargePointKey ]
                        }
               );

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
        /// HELLO of the second is refused with "connection-exists" again and
        /// again: it keeps trying, and once the first is gone and it is let in,
        /// the central system learns of the "DuplicateIdentity" - once.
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

            OnSshDuplicateConnectionDelegate duplicate = (timestamp, sender, decision, ct) => {
                if (decision.Decision == SshDuplicateDecision.Refused)
                    Interlocked.Increment(ref refusals);
                return Task.CompletedTask;
            };

            probing!.MessageServer.OnDuplicateConnection += duplicate;
            testCentralSystem01!.OCPP.IN.OnSecurityEventNotificationRequestReceived += securityEventReceived;

            try
            {

                var first   = NewChargePoint("GD16-SSH-DUP-001");
                var second  = NewChargePoint("GD16-SSH-DUP-001");

                var firsts  = await Connect(first,  probingListener!);
                var seconds = await Connect(second, probingListener!);

                Assert.That(firsts. IsConnected,  Is.True,  firsts. ToString());
                Assert.That(seconds.IsConnected,  Is.False, seconds.ToString());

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
                    Assert.That(securityEvents.Single().TechInfo,  Does.StartWith("ssh://"));
                    Assert.That(securityEvents.Single().TechInfo,  Does.Contain("refused with \"connection-exists\" 3 times in a row"));
                });

            }
            finally
            {
                probing.MessageServer.OnDuplicateConnection -= duplicate;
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

            OnSshDuplicateConnectionDelegate duplicate = (timestamp, sender, decision, ct) => {
                if (decision.Decision == SshDuplicateDecision.Replaced)
                    replaced.Enqueue(timestamp);
                return Task.CompletedTask;
            };

            replacing!.MessageServer.OnDuplicateConnection += duplicate;
            testCentralSystem01!.OCPP.IN.OnSecurityEventNotificationRequestReceived += securityEventReceived;

            try
            {

                var first   = NewChargePoint("GD16-SSH-DUP-002");
                var second  = NewChargePoint("GD16-SSH-DUP-002");

                var firsts  = await Connect(first,  replacingListener!);
                var seconds = await Connect(second, replacingListener!);

                Assert.That(firsts. IsConnected,  Is.True, firsts. ToString());
                Assert.That(seconds.IsConnected,  Is.True, seconds.ToString());

                Assert.That(await Eventually(() => !securityEvents.IsEmpty, TimeSpan.FromSeconds(30)), Is.True,
                            "The superseded charge point did not tell the central system once it was back.");

                var told = securityEvents.First();

                Assert.Multiple(() => {

                    Assert.That(told.Type,      Is.EqualTo(SecurityEvent.ConnectionSuperseded));
                    Assert.That(told.TechInfo,  Does.StartWith("ssh://"));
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
                replacing.MessageServer.OnDuplicateConnection -= duplicate;
                testCentralSystem01.OCPP.IN.OnSecurityEventNotificationRequestReceived -= securityEventReceived;
            }

        }

        #endregion

    }

}
