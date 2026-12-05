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
using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.NetworkingNode;
using cloud.charging.open.protocols.OCPPv2_1.tests.CSMS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.SSH
{

    /// <summary>
    /// Two charging stations of one identity at one CSMS over SSH (white paper "EVQI Transport", section
    /// 12.6), as <see cref="ConnectionsOfOneIdentityTests"/> over WebSockets: the one kept out tells the CSMS
    /// after its third HELLO refused with "connection-exists" in a row, the one whose place was taken after
    /// its 4000 - each with a security event, once it is connected again.
    /// </summary>
    [TestFixture]
    public class SshConnectionsOfOneIdentityTests : ACSMSTests
    {

        #region Data

        private readonly ISshHostKey                    hostKey           = SshHostKey.GenerateEd25519();
        private readonly ISshHostKey                    stationKey        = SshHostKey.GenerateEd25519();

        private readonly List<TestChargingStationNode>  chargingStations  = [];

        // Under Probe, refusing for 1 to 2 seconds; and under Replace.
        private OCPPSshServer?                          probing;
        private SshServer?                              probingListener;
        private OCPPSshServer?                          replacing;
        private SshServer?                              replacingListener;

        #endregion

        #region StartTheSSHServers() / StopTheSSHServers() / StopTheChargingStations()

        [OneTimeSetUp]
        public async Task StartTheSSHServers()
        {

            probing            = testCSMS1!.AttachOCPPSshSubsystem(new SshMessageServerOptions {
                                                                       Subsystem            = OCPPSshServer.OCPPSubsystem,
                                                                       ProbeTimeout         = TimeSpan.FromSeconds(1),
                                                                       DuplicateRetryAfter  = TimeSpan.FromSeconds(1)
                                                                   });

            replacing          = testCSMS1!.AttachOCPPSshSubsystem(new SshMessageServerOptions {
                                                                       Subsystem            = OCPPSshServer.OCPPSubsystem,
                                                                       DuplicatePolicy      = SshDuplicatePolicy.Replace
                                                                   });

            probingListener    = await Listen(probing);
            replacingListener  = await Listen(replacing);

        }

        [OneTimeTearDown]
        public async Task StopTheSSHServers()
        {

            if (probingListener is not null)
                await probingListener.DisposeAsync();

            if (replacingListener is not null)
                await replacingListener.DisposeAsync();

        }

        [TearDown]
        public async Task StopTheChargingStations()
        {

            foreach (var chargingStation in chargingStations)
                await chargingStation.Stop();

            chargingStations.Clear();

        }

        #endregion


        #region (private) Listen(Server)

        private async Task<SshServer> Listen(OCPPSshServer Server)
        {

            var listener = new SshServer(new SshServerOptions {
                               HostKeys       = [ hostKey ],
                               Authenticator  = SshUserAuthenticator.ForAuthorizedKeys(stationKey.PublicKeyBlob),
                               Subsystems     = (session, name, ct) => ValueTask.FromResult(name == OCPPSshServer.OCPPSubsystem ? Server.Handler : null)
                           });

            await listener.StartAsync(new IPSocket(IPv4Address.Localhost, IPPort.Auto), CancellationToken.None);

            return listener;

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

        #region (private) Connect(ChargingStation, Listener)

        private Task<OCPPClientConnectResult> Connect(TestChargingStationNode  ChargingStation,
                                                      SshServer                Listener)

            => ChargingStation.ConnectOCPPClient(
                   URL.Parse($"ssh://{ChargingStation.Id}@127.0.0.1:{Listener.LocalEndPoint.Port}"),
                   Ssh: new SSHClientOptions {
                            Username       = User_Id.Parse(ChargingStation.Id.ToString()),
                            VerifyHostKey  = blob => blob.AsSpan().SequenceEqual(hostKey.PublicKeyBlob),
                            Credentials    = [ stationKey ]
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


        #region AStationKeptOut_TellsTheCSMS_AfterItsThirdRefusal()

        /// <summary>
        /// The first station answers the CSMS's probe, and the HELLO of the second
        /// is refused with "connection-exists" again and again: it keeps trying,
        /// and once the first is gone and it is let in, the CSMS learns of the
        /// "DuplicateIdentity" - once.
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

            OnSshDuplicateConnectionDelegate duplicate = (timestamp, sender, decision, ct) => {
                if (decision.Decision == SshDuplicateDecision.Refused)
                    Interlocked.Increment(ref refusals);
                return Task.CompletedTask;
            };

            probing!.MessageServer.OnDuplicateConnection += duplicate;
            testCSMS1!.OCPP.IN.OnSecurityEventNotificationRequestReceived += securityEventReceived;

            try
            {

                var first   = NewChargingStation("GD-SSH-DUP-001");
                var second  = NewChargingStation("GD-SSH-DUP-001");

                var firsts  = await Connect(first,  probingListener!);
                var seconds = await Connect(second, probingListener!);

                Assert.That(firsts. IsConnected,  Is.True,  firsts. ToString());
                Assert.That(seconds.IsConnected,  Is.False, seconds.ToString());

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
                    Assert.That(securityEvents.Single().TechInfo,  Does.StartWith("ssh://"));
                    Assert.That(securityEvents.Single().TechInfo,  Does.Contain("refused with \"connection-exists\" 3 times in a row"));
                });

            }
            finally
            {
                probing.MessageServer.OnDuplicateConnection -= duplicate;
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

            OnSshDuplicateConnectionDelegate duplicate = (timestamp, sender, decision, ct) => {
                if (decision.Decision == SshDuplicateDecision.Replaced)
                    replaced.Enqueue(timestamp);
                return Task.CompletedTask;
            };

            replacing!.MessageServer.OnDuplicateConnection += duplicate;
            testCSMS1!.OCPP.IN.OnSecurityEventNotificationRequestReceived += securityEventReceived;

            try
            {

                var first   = NewChargingStation("GD-SSH-DUP-002");
                var second  = NewChargingStation("GD-SSH-DUP-002");

                var firsts  = await Connect(first,  replacingListener!);
                var seconds = await Connect(second, replacingListener!);

                Assert.That(firsts. IsConnected,  Is.True, firsts. ToString());
                Assert.That(seconds.IsConnected,  Is.True, seconds.ToString());

                Assert.That(await Eventually(() => !securityEvents.IsEmpty, TimeSpan.FromSeconds(30)), Is.True,
                            "The superseded station did not tell the CSMS once it was back.");

                var told = securityEvents.First();

                Assert.Multiple(() => {

                    Assert.That(told.Type,      Is.EqualTo(SecurityEventType.ConnectionSuperseded));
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
                testCSMS1.OCPP.IN.OnSecurityEventNotificationRequestReceived -= securityEventReceived;
            }

        }

        #endregion

    }

}
