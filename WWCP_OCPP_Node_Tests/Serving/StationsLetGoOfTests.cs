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

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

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
using cloud.charging.open.protocols.WWCP.Node.Logins;
using cloud.charging.open.protocols.WWCP.Node.TestKit;
using cloud.charging.open.protocols.OCPP.Node.Serving;

using OCPPv1_6 = cloud.charging.open.protocols.OCPPv1_6;
using OCPPv2_1 = cloud.charging.open.protocols.OCPPv2_1;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node.Tests.Serving
{

    /// <summary>
    /// A charging station that is connected, and what let it in is taken away:
    /// it is let go of, and not only refused the next time it connects.
    /// </summary>
    [TestFixture]
    public class StationsLetGoOfTests
    {

        #region (enum) Changed

        /// <summary>
        /// What is changed while the charging station is connected.
        /// </summary>
        public enum Changed
        {

            /// <summary>The chain its certificate leads to is removed; it has no login.</summary>
            ItsChain,

            /// <summary>The key pin it came in by is removed.</summary>
            ItsKeyPin,

            /// <summary>The login it signed in with a password is removed.</summary>
            ItsLogin,

            /// <summary>That login is switched off.</summary>
            ItsLogin_SwitchedOff,

            /// <summary>A chain its certificate does not lead to is removed: it stays.</summary>
            AnotherChain,

            /// <summary>Its password is another one now: it stays, and signs in with the new one the next time.</summary>
            ItsPassword

        }

        #endregion

        #region (class) ANode

        /// <summary>
        /// A serving node of the least kind: OCPP 2.1 alone, and a station port.
        /// </summary>
        private sealed class ANode : OCPPServingNode
        {

            private readonly OCPPv2_1.CS.TestChargingStationNode node21;

            protected override OCPPv1_6.NetworkingNode.AOCPPNetworkingNode?  Node16
                => null;

            protected override OCPPv2_1.NetworkingNode.AOCPPNetworkingNode   Node21
                => node21;

            public ANode(String Directory)

                : base(HTTPPort:          TestPorts.Free(),
                       AccountsPath:      Path.Combine(Directory, "accounts"),
                       ConfigFile:        new WWCPConfigFile(Path.Combine(Directory, WWCPConfigFile.DefaultFileName)),
                       DNSClient:         new DNSClient([ new DNSServerConfig(IPv4Address.Parse("192.0.2.53"), IPPort.DNS) ]),
                       CertificatesPath:  Path.Combine(Directory, "certificates"),
                       LogToConsole:      false,
                       BridgeDebugLog:    false)

            {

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

                BuildOCPPServer(new WebSocketServerConfiguration(
                                    Enabled:               true,
                                    Address:               IPv4Address.Localhost,
                                    TCPPort:               TestPorts.Free(),
                                    ClientAuthentication:  [ WebSocketClientAuthentication.HTTPAuthOverTLS,
                                                             WebSocketClientAuthentication.TLSClientCertificate ]
                                ));

                UseConnections(OCPPConnecting.Rules, "cs005@test", "ocpp");

            }

            public Task StartTheStationPort()
                => StartOCPPServer();

            public override async ValueTask DisposeAsync()
            {
                await StopOCPPServer();
                await base.DisposeAsync();
                await node21.Stop();
            }

        }

        #endregion

        #region Data

        private const String  Station     = "cs042";

        private String        directory   = default!;
        private TestCA        ca          = default!;
        private TestCA        anotherCA   = default!;
        private ANode?        node;

        #endregion

        #region SetUp / TearDown

        [SetUp]
        public void TwoAuthorities()
        {

            directory   = ServingTestDirectories.TemporaryDirectory("stations-let-go-of");
            Directory.CreateDirectory(directory);

            // No time server is asked.
            File.WriteAllText(Path.Combine(directory, WWCPConfigFile.DefaultFileName),
                              new JObject(new JProperty("nts", new JObject(new JProperty("groups", new JObject(new JProperty("legal", new JObject(new JProperty("enabled", false)))))))).ToString());

            ca          = TestCA.Create($"Site CA {Guid.NewGuid():N}");
            anotherCA   = TestCA.Create($"Another CA {Guid.NewGuid():N}");

        }

        [TearDown]
        public async Task StopIt()
        {

            if (node is not null)
                await node.DisposeAsync();

            ca.       Dispose();
            anotherCA.Dispose();

            ServingTestDirectories.Remove(directory);

        }

        #endregion

        #region (private) ACertificate(Name, Server) / ConnectTheStation(Certificate, Password) / Until(Condition, Within)

        private X509Certificate2 ACertificate(String   Name,
                                              Boolean  Server = false)
        {

            using var key      = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var request        = new CertificateRequest($"CN={Name}", key, HashAlgorithmName.SHA256);

            if (Server)
            {
                var names = new SubjectAlternativeNameBuilder();
                names.AddIpAddress(System.Net.IPAddress.Loopback);
                request.CertificateExtensions.Add(names.Build());
                request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([ new Oid("1.3.6.1.5.5.7.3.1") ], false));
            }

            using var issued   = ca.Sign(request.CreateSigningRequestPem(), DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1), ClientAuthentication: !Server);
            using var withKey  = issued.CopyWithPrivateKey(key);

            return X509CertificateLoader.LoadPkcs12(withKey.Export(X509ContentType.Pkcs12), null, X509KeyStorageFlags.Exportable);

        }

        /// <summary>
        /// The charging station, and the status it was answered with - none
        /// where the handshake of TLS was refused.
        /// </summary>
        private async Task<(WebSocketClient Client, HTTPStatusCode? Status)> ConnectTheStation(X509Certificate2?  Certificate,
                                                                                               String?            Password)
        {

            var client = new WebSocketClient(
                             URL.Parse($"wss://127.0.0.1:{node!.OCPPServerSettings.TCPPort}/{Station}"),
                             HTTPAuthentication:          Password is null ? null : HTTPBasicAuthentication.Create(Station, Password),
                             SecWebSocketProtocols:       [ "ocpp2.1" ],
                             RemoteCertificateValidator:  (sender, certificate, chain, tlsClient, errors) => TLSValidationResult.Success(),
                             ClientCertificates:          Certificate is null ? null : [ Certificate ]
                         );

            try
            {
                var (_, response) = await client.Connect(MaxNumberOfRetries: 0);
                return (client, response.HTTPStatusCode);
            }
            catch (Exception)
            {
                return (client, null);
            }

        }

        private static async Task<Boolean> Until(Func<Boolean>  Condition,
                                                 TimeSpan       Within)
        {

            var until = DateTimeOffset.UtcNow + Within;

            while (!Condition())
            {

                if (DateTimeOffset.UtcNow > until)
                    return false;

                await Task.Delay(20);

            }

            return true;

        }

        #endregion


        #region AStation_IsLetGoOf_OnceWhatLetItInIsTakenAway(What)

        /// <summary>
        /// A charging station is let go of once what let it in is taken away,
        /// and not let in again; it stays where something else changed.
        /// </summary>
        [Test]
        public async Task AStation_IsLetGoOf_OnceWhatLetItInIsTakenAway([Values] Changed What)
        {

            using var identity      = ACertificate("csms.example.org", Server: true);
            using var certificate   = ACertificate(Station);

            node                    = new ANode(directory);

            Assert.That(node.Certificates.Import(identity.Export(X509ContentType.Pkcs12), CertificateKind.TLSServerIdentity, null, OCPPServingNode.StationListener, out _, out var refused), Is.True, refused);

            await node.StartTheStationPort();

            Assert.That(node.StationPort!.TLS, Is.True, "The station port is not encrypted.");

            var logins              = node.WebSocketLogins;
            var trust               = node.ClientTrust;
            var login               = User_Id.Parse(Station);
            var password            = What is Changed.ItsLogin or Changed.ItsLogin_SwitchedOff or Changed.ItsPassword
                                          ? RandomExtensions.RandomString(32)
                                          : null;
            var nextPassword        = password;
            var pin                 = KeyPin.FromCertificate(certificate).ToCurl();

            Assert.That(trust.TryAdd(anotherCA.Certificate.ExportCertificatePem(), "Another", out var anotherChain, out _, out var notAnother), Is.True, notAnother);

            String? chain = null;

            if (What == Changed.ItsKeyPin)
                Assert.That(logins.TryAddKeyPin(login, pin, null, null, I18NString.Create("tests"), null, out _, out var notPinned), Is.True, notPinned);

            else if (password is not null)
                Assert.That(logins.TrySetPasswordAuthentication(login, password, null, I18NString.Create("tests"), out var notSet), Is.True, notSet);

            else
                Assert.That(trust.TryAdd(ca.Certificate.ExportCertificatePem(), "The site's", out chain, out _, out var notAccepted), Is.True, notAccepted);

            var shown               = password is null ? certificate : null;
            var (client, status)    = await ConnectTheStation(shown, password);

            try
            {

                Assert.That(status, Is.EqualTo(HTTPStatusCode.SwitchingProtocols), "The charging station did not get in at all.");

                Int32 Connected()
                    => node.StationServer!.WebSocketConnections.Count(connection => !connection.IsClosed);

                Assert.That(Connected(), Is.EqualTo(1));

                String? error = null;

                Assert.That(What switch {
                                Changed.ItsChain              => trust. TryRemove                   (chain!,        out error),
                                Changed.ItsKeyPin             => logins.TryRemoveKeyPin             (login, pin,    out error),
                                Changed.ItsLogin              => logins.TryRemove                   (login,         out error),
                                Changed.ItsLogin_SwitchedOff  => logins.TrySetEnabled               (login, false,  out error),
                                Changed.AnotherChain          => trust. TryRemove                   (anotherChain!, out error),
                                _                             => logins.TrySetPasswordAuthentication(login, nextPassword = RandomExtensions.RandomString(32), null, I18NString.Create("tests"), out error)
                            },
                            Is.True, error);

                var stays           = What is Changed.AnotherChain or Changed.ItsPassword;
                var letGo           = await Until(() => Connected() == 0, TimeSpan.FromSeconds(stays ? 3 : 10));

                await client.Close();
                await Until(() => Connected() == 0, TimeSpan.FromSeconds(10));

                var (next, again)   = await ConnectTheStation(shown, nextPassword);

                await next.Close();

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(letGo,                                       Is.EqualTo(!stays),  letGo ? "It was let go of." : "It is still in.");
                    Assert.That(again == HTTPStatusCode.SwitchingProtocols,  Is.EqualTo(stays),   $"Connecting again was answered with {again?.ToString() ?? "a refused handshake"}.");
                }

            }
            finally
            {
                await client.Close();
            }

        }

        #endregion

    }

}
