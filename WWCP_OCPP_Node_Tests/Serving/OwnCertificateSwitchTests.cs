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

using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using NUnit.Framework;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.DNS;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.PKI;
using org.GraphDefined.Vanaheimr.Hermod.TCP;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Certificates;
using cloud.charging.open.protocols.WWCP.Node.Configuration;
using cloud.charging.open.protocols.WWCP.Node.Connections;
using cloud.charging.open.protocols.WWCP.Node.TestKit;
using cloud.charging.open.protocols.OCPP.Node.Serving;

using OCPPv1_6 = cloud.charging.open.protocols.OCPPv1_6;
using OCPPv2_1 = cloud.charging.open.protocols.OCPPv2_1;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node.Tests.Serving
{

    /// <summary>
    /// The switch of a serving node's connections to a certificate its CSMS signed: which of
    /// them the new certificate got through on, and which go back to the one before.
    /// </summary>
    /// <remarks>
    /// Hermod WebSocket servers stand in for the CSMS, over wss:// and asking for a client
    /// certificate, and hold a handshake for as long as a test needs it held.
    /// </remarks>
    [TestFixture]
    public class OwnCertificateSwitchTests
    {

        #region (class) ANode

        /// <summary>
        /// A serving node of the least kind: OCPP 2.1 alone, and a certificate it asks for.
        /// </summary>
        private sealed class ANode : OCPPServingNode
        {

            private readonly OCPPv2_1.CS.TestChargingStationNode node21;

            protected override OCPPv1_6.NetworkingNode.AOCPPNetworkingNode?  Node16
                => null;

            protected override OCPPv2_1.NetworkingNode.AOCPPNetworkingNode   Node21
                => node21;

            protected override OCPPv2_1.CertificateSigningUse?               OwnCertificateType
                => OCPPv2_1.CertificateSigningUse.ChargingStationCertificate;

            public ANode(String Directory)

                : base(HTTPPort:          TestPorts.Free(),
                       AccountsPath:      Path.Combine(Directory, "accounts"),
                       ConfigFile:        new WWCPConfigFile(Path.Combine(Directory, WWCPConfigFile.DefaultFileName)),
                       DNSClient:         new DNSClient([ new DNSServerConfig(IPv4Address.Parse("192.0.2.53"), IPPort.DNS) ]),
                       CertificatesPath:  Path.Combine(Directory, "certificates"),
                       LogToConsole:      false,
                       BridgeDebugLog:    false,
                       CertificateRequestKinds:  [ CertificateKind.TLSIdentity ])

            {

                // It connects by itself, once it is started.
                UseConnections(OCPPConnecting.Rules, "cs005@test", "ocpp");

                node21 = new OCPPv2_1.CS.TestChargingStationNode(
                             Id:                             NetworkingNode_Id.Parse("cs005"),
                             VendorName:                     "GraphDefined",
                             Model:                          "WWCP_OCPP_Node_Tests",
                             Description:                    I18NString.Empty,
                             SerialNumber:                   null,
                             FirmwareVersion:                null,
                             Modem:                          null,
                             EVSEs:                          [],
                             UplinkEnergyMeter:              null,
                             DefaultRequestTimeout:          null,
                             SignaturePolicy:                null,
                             ForwardingSignaturePolicy:      null,
                             HTTPAPI_Disabled:               true,
                             HTTPAPI_Port:                   null,
                             HTTPAPI_ServerName:             null,
                             HTTPAPI_ServiceName:            null,
                             HTTPAPI_RobotEMailAddress:      null,
                             HTTPAPI_RobotGPGPassphrase:     null,
                             HTTPAPI_EventLoggingDisabled:   true,
                             WebAPI:                         null,
                             WebAPI_Disabled:                true,
                             WebAPI_Path:                    null,
                             ControlWebSocketServer:         null,
                             DisableSendHeartbeats:          true,
                             SendHeartbeatsEvery:            null,
                             DisableMaintenanceTasks:        true,
                             MaintenanceEvery:               null,
                             CustomData:                     null,
                             DNSClient:                      this.DNSClient,
                             Clock:                          this.TimeProvider
                         );

            }

            /// <summary>
            /// What a CSMS brings in CertificateSigned.
            /// </summary>
            public Task<OCPPv2_1.CS.CertificateSignedResponse?> IsBrought(X509Certificate2 Certificate)

                => CertificateSigned(
                       new OCPPv2_1.CSMS.CertificateSignedRequest(
                           SourceRouting.To(node21.Id),
                           CertificateChain.Parse(Certificate.ExportCertificatePem()),
                           OCPPv2_1.CertificateSigningUse.ChargingStationCertificate
                       ),
                       CancellationToken.None
                   );

            public override async ValueTask DisposeAsync()
            {
                await base.DisposeAsync();
                await node21.Stop();
            }

        }

        #endregion

        #region (class) CSMS

        /// <summary>
        /// A CSMS of the least kind that asks for a client certificate, may turn one away, and
        /// may take its time about it.
        /// </summary>
        private sealed class CSMS : IAsyncDisposable
        {

            private readonly ConcurrentQueue<String>  shown            = new ();
            private readonly ConcurrentQueue<String>  signingRequests  = new ();

            public WebSocketServer  Server       { get; }
            public IPPort           Port         { get; }

            /// <summary>
            /// The serial number of a client certificate it turns away.
            /// </summary>
            public volatile String? TurnsAway;

            /// <summary>
            /// Called with the serial number of every client certificate before it is judged.
            /// </summary>
            public volatile Action<String>? BeforeItJudges;

            public CSMS(X509Certificate2 Certificate)
            {

                Port   = TestPorts.Free();

                Server = new WebSocketServer(HTTPPort:                    Port,
                                             RequireAuthentication:       false,
                                             ServerCertificateSelector:   (tcpServer, tcpClient) => Certificate,
                                             ClientCertificateValidator:  (sender, certificate, chain, tlsServer, policyErrors) => {

                                                                              if (certificate is null)
                                                                                  return TLSValidationResult.Failed("No client certificate was shown.");

                                                                              BeforeItJudges?.Invoke(certificate.SerialNumber);

                                                                              if (certificate.SerialNumber == TurnsAway)
                                                                                  return TLSValidationResult.Failed("This certificate is not let in.");

                                                                              shown.Enqueue(certificate.SerialNumber);

                                                                              return TLSValidationResult.Success();

                                                                          },
                                             ClientCertificateRequired:   true,
                                             SecWebSocketProtocols:       [ "ocpp2.1" ],
                                             DisableWebSocketPings:       true,
                                             AutoStart:                   true);

                Server.OnTextMessageReceived += async (timestamp, server, connection, frame, eventTrackingId, text, cancellationToken) => {

                    using var reader  = new JsonTextReader(new StringReader(text)) { DateParseHandling = DateParseHandling.None };
                    var       message = JArray.Load(reader);

                    if (message[0].Value<Int32>() != 2)
                        return;

                    var action = message[2].Value<String>();

                    if (action == "SignCertificate")
                        signingRequests.Enqueue(message[3]["csr"]!.Value<String>()!);

                    await Server.SendTextMessage(connection,
                                                 new JArray(3, message[1], action switch {

                                                     "BootNotification"  => new JObject(
                                                                                new JProperty("status",       "Accepted"),
                                                                                new JProperty("currentTime",  DateTimeOffset.UtcNow.ToString("o")),
                                                                                new JProperty("interval",     300)
                                                                            ),

                                                     "SignCertificate"   => new JObject(
                                                                                new JProperty("status",       "Accepted")
                                                                            ),

                                                     _                   => new JObject()

                                                 }).ToString(Formatting.None));

                };

            }

            /// <summary>
            /// The serial numbers of the client certificates it let in, in the order of their
            /// handshakes.
            /// </summary>
            public String[] Shown
                => [.. shown];

            public String[] SigningRequests
                => [.. signingRequests];

            /// <summary>
            /// Hang up on whoever is connected.
            /// </summary>
            public async Task Drop()
            {
                foreach (var connection in Server.WebSocketConnections.ToArray())
                    await connection.Close();
            }

            public ValueTask DisposeAsync()
                => Server.DisposeAsync();

        }

        #endregion

        #region Data

        private static readonly TimeSpan           Guard              = TimeSpan.FromSeconds(45);

        private readonly ConcurrentQueue<String>   said               = [];

        private String             directory          = default!;
        private TestCA             ca                 = default!;
        private X509Certificate2   serverCertificate  = default!;
        private CSMS               first              = default!;
        private CSMS               second             = default!;
        private ANode              node               = default!;

        #endregion

        #region SetUp / TearDown

        [SetUp]
        public void TwoCSMSAndANode()
        {

            said.Clear();

            directory          = ServingTestDirectories.TemporaryDirectory("own-certificate");
            Directory.CreateDirectory(directory);

            // No time server is asked.
            File.WriteAllText(Path.Combine(directory, WWCPConfigFile.DefaultFileName),
                              new JObject(new JProperty("nts", new JObject(new JProperty("groups", new JObject(new JProperty("legal", new JObject(new JProperty("enabled", false)))))))).ToString());

            ca                 = TestCA.Create($"Site CA {Guid.NewGuid():N}");
            serverCertificate  = AServerCertificate();
            first              = new CSMS(serverCertificate);
            second             = new CSMS(serverCertificate);
            node               = new ANode(directory);

            node.Log.OnLogged += entry => said.Enqueue(entry.Message);

            Assert.That(node.Certificates.Import(Encoding.ASCII.GetBytes(TestCA.ToPEM(ca.Certificate)), CertificateKind.TLSRoot, null, "The site's CA", null, out _, out var error),
                        Is.True, error);

        }

        [TearDown]
        public async Task StopThem()
        {

            await node.  DisposeAsync();
            await first. DisposeAsync();
            await second.DisposeAsync();

            serverCertificate.Dispose();
            ca.Dispose();

            ServingTestDirectories.Remove(directory);

        }

        #endregion

        #region (private) Helpers

        /// <summary>
        /// A server certificate of the site's CA for this machine, with its key.
        /// </summary>
        private X509Certificate2 AServerCertificate()
        {

            using var key      = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var request        = new CertificateRequest("CN=csms.example.org", key, HashAlgorithmName.SHA256);
            var names          = new SubjectAlternativeNameBuilder();

            names.AddIpAddress(System.Net.IPAddress.Loopback);
            request.CertificateExtensions.Add(names.Build());
            request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([ new Oid("1.3.6.1.5.5.7.3.1") ], false));

            using var issued   = ca.Sign(request.CreateSigningRequestPem(), DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
            using var withKey  = issued.CopyWithPrivateKey(key);

            return X509CertificateLoader.LoadPkcs12(withKey.Export(X509ContentType.Pkcs12), null, X509KeyStorageFlags.Exportable);

        }

        /// <summary>
        /// What the site's CA makes of a signing request of the node.
        /// </summary>
        private X509Certificate2 Issued(String CSR)
            => ca.Sign(CSR, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1), ClientAuthentication: true);

        private static String IdOf(X509Certificate2 Certificate)
            => CertificateEntry.ThumbprintOf(Certificate)[..CertificateEntry.IdLength];

        private String AConnection(CSMS To, String CertificateId)
        {

            Assert.That(node.Connections.TryAddConnection(I18NString.Create(To == first ? "The first CSMS" : "The second CSMS"),
                                                          URL.Parse($"wss://127.0.0.1:{To.Port}/cs005"),
                                                          "CSMS", true, null, CertificateId,
                                                          out var id, out var error),
                        Is.True, error);

            return id!;

        }

        private String? NamedBy(String Connection)
            => node.Connections.CopyOf(Connection)?.CertificateId;

        private Boolean IsConnected(String Connection)
            => node.ConnectionStates.TryGetValue(Connection, out var state) && state.Status == ConnectionStatus.Connected;

        private async Task Until(Func<Boolean> Condition, String What)
        {

            var until = DateTimeOffset.UtcNow + Guard;

            while (!Condition())
            {

                if (DateTimeOffset.UtcNow > until)
                    Assert.Fail($"{What} did not happen within {Guard.TotalSeconds} s.{Environment.NewLine}{String.Join(Environment.NewLine, said)}");

                await Task.Delay(20);

            }

        }

        #endregion


        #region AConnectionThatCameBackWithTheOneBefore_DidNotGetThrough()

        /// <summary>
        /// A connection drops after the switch, and its client comes back by itself with the
        /// certificate before, as the node is busy with another connection. That is not the new
        /// certificate getting through: where its CSMS turns the new one away afterwards, the
        /// connection goes back to the one before.
        /// </summary>
        /// <remarks>
        /// Taken for "got through", nobody watched it any longer, and the connection showed a
        /// certificate its CSMS does not let in, for good.
        /// </remarks>
        [Test]
        [CancelAfter(180000)]
        public async Task AConnectionThatCameBackWithTheOneBefore_DidNotGetThrough(CancellationToken CancellationToken)
        {

            #region Two connections, which show the same certificate

            Assert.That(node.Certificates.TryCreateRequest(CertificateKind.TLSIdentity, "cs005", null, null, null, null, out var request, out var error, out _),
                        Is.True, error);

            using var before = Issued(request!.CSR);

            Assert.That(node.Certificates.TryAnswerRequest(before.ExportCertificatePem(), out var identity, out _, out _, out error, out _),
                        Is.True, error);

            var idBefore  = identity!.Id;
            var one       = AConnection(first,  idBefore);
            var other     = AConnection(second, idBefore);

            node.SwitchesToANewCertificateAfter    = TimeSpan.FromMilliseconds(200);
            node.ANewCertificateGetsThroughWithin  = TimeSpan.FromSeconds(15);

            await node.Start();

            await Until(() => IsConnected(one) && IsConnected(other), "Connecting to both");

            #endregion

            #region A new certificate, which the second CSMS turns away

            var (accepted, why)  = await node.AskForItsOwnCertificate("a test asked for it");

            Assert.That(accepted, Is.True, why);

            using var next       = Issued(first.SigningRequests.Concat(second.SigningRequests).Single());
            var serialBefore     = before.SerialNumber;
            var serialNext       = next.  SerialNumber;

            using var isHeld     = new ManualResetEventSlim();
            using var letGo      = new ManualResetEventSlim();

            // The first one is slow to let it in: the node is busy with it meanwhile.
            first. BeforeItJudges = serial => {
                if (serial == serialNext)
                {
                    isHeld.Set();
                    letGo.Wait(TimeSpan.FromSeconds(30));
                }
            };

            second.TurnsAway      = serialNext;

            Assert.That((await node.IsBrought(next))?.Status, Is.EqualTo(OCPPv2_1.CertificateSignedStatus.Accepted));

            await Until(() => NamedBy(one) == IdOf(next) && NamedBy(other) == IdOf(next), "The switch to the new certificate");

            #endregion

            try
            {

                await first.Drop();
                await Until(() => isHeld.IsSet, "The first CSMS being shown the new certificate");

                var shownUntilNow = second.Shown.Length;

                await second.Drop();
                await Until(() => second.Shown.Length > shownUntilNow && IsConnected(other), "The second connection coming back by itself");

                Assert.That(second.Shown.Last(), Is.EqualTo(serialBefore), "it came back as it was made before");

                // For as long as it takes to be looked at.
                await Task.Delay(TimeSpan.FromSeconds(2), CancellationToken);

            }
            finally
            {
                letGo.Set();
            }

            await Until(() => NamedBy(other) == idBefore && IsConnected(other), "The second connection going back to the certificate before");

            Assert.Multiple(() => {
                Assert.That(NamedBy(one),         Is.EqualTo(IdOf(next)),  "the connection the new certificate got through on lost it");
                Assert.That(IsConnected(one),     Is.True);
                Assert.That(first. Shown.Last(),  Is.EqualTo(serialNext));
                Assert.That(second.Shown.Last(),  Is.EqualTo(serialBefore));
            });

        }

        #endregion

    }

}
