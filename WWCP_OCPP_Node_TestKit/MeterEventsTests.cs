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

using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using NUnit.Framework;

using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Certificates;
using cloud.charging.open.protocols.WWCP.Node.Configuration;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node.TestKit
{

    /// <summary>
    /// What the CSMS is told of the certificates of the energy meters a node
    /// reads without asking: the security events of the white paper "Secure
    /// Modbus" (section 9.3) - InvalidEnergyMeterCertificate,
    /// EnergyMeterPinMismatchTolerated, EnergyMeterCertificateChanged - and a
    /// pin learned on first use as ReconfigurationOfSecurityParameters
    /// (section 9.1), each told once.
    /// </summary>
    /// <remarks>
    /// The node reads no meter: a handshake is the node's judgement of the
    /// certificate a meter showed, said to it directly as the station's meter
    /// code and its wss:// connections say it - for the service "meter", as
    /// evidence. The node knows of no meter at the address, so it names the
    /// meter as it was judged.
    /// </remarks>
    public abstract class MeterEventsTests : ABridgeTests
    {

        #region Data

        private const String      Server       = "meter.example.org:802";

        private String            directory    = "";
        private IBridgedNode?     station;
        private X509Certificate2  certificate  = default!;
        private X509Certificate2  another      = default!;

        #endregion

        #region SetUp / TearDown

        [SetUp]
        public void ANodeThatReadsAMeterOverTLS()
        {

            directory    = TestNodes.TemporaryDirectory("meter-events");
            certificate  = SelfSigned();
            another      = SelfSigned();

            station      = Nodes.New(directory, TestNodes.Offline);

            Assert.That(station.TryConnect("ws://127.0.0.1:9/cs", "2.1", out var error),
                        Is.True,
                        error);

        }

        [TearDown]
        public async Task TakeItAwayAgain()
        {

            if (station is not null)
                await station.DisposeAsync();

            station = null;

            certificate.Dispose();
            another.    Dispose();

            TestNodes.Remove(directory);

        }

        #endregion


        #region ARefusedMeterCertificateIsToldOnce()

        /// <summary>
        /// A meter whose certificate chains to no root anybody trusts is
        /// refused, and the CSMS is told InvalidEnergyMeterCertificate, naming
        /// the meter and the certificate - once, and not again for the same
        /// verdict at the next connection.
        /// </summary>
        [Test]
        public void ARefusedMeterCertificateIsToldOnce()
        {

            Judge(null);
            Judge(null);

            var told = Security();

            Assert.Multiple(() => {
                Assert.That(told.Select(one => one.Type),  Is.EqualTo(new[] { "InvalidEnergyMeterCertificate" }));
                Assert.That(told.Single().TechInfo,        Is.EqualTo($"{Server}: untrusted, certificate {Fingerprint(certificate)}, root none"));
            });

        }

        #endregion

        #region AFingerprintThatDoesNotMatchIsTold(OnMismatch, Type, Outcome)

        /// <summary>
        /// A meter whose certificate is not the one it is held to is told as
        /// refused where it is refused for it, and as read all the same where
        /// its configuration says so - recorded or not.
        /// </summary>
        [TestCase(PinMismatch.Refuse,  "InvalidEnergyMeterCertificate",    "pinMismatch")]
        [TestCase(PinMismatch.Accept,  "EnergyMeterPinMismatchTolerated",  "tolerated")]
        [TestCase(PinMismatch.Record,  "EnergyMeterPinMismatchTolerated",  "recorded")]
        public void AFingerprintThatDoesNotMatchIsTold(PinMismatch  OnMismatch,
                                                       String       Type,
                                                       String       Outcome)
        {

            TrustForMeters(certificate);

            Judge(new ServerPins([ Fingerprint(another) ], [], OnMismatch));

            var told = Security();

            Assert.Multiple(() => {
                Assert.That(told.Select(one => one.Type),  Is.EqualTo(new[] { Type }));
                Assert.That(told.Single().TechInfo,        Does.StartWith($"{Server}: {Outcome}, certificate {Fingerprint(certificate)}, root {Fingerprint(certificate)}"));
            });

        }

        #endregion

        #region AnotherCertificateThanBeforeIsTold()

        /// <summary>
        /// A meter believed with another certificate than it was before is
        /// EnergyMeterCertificateChanged, with the one before and the one now.
        /// </summary>
        [Test]
        public void AnotherCertificateThanBeforeIsTold()
        {

            TrustForMeters(certificate);
            station!.Node.KnownServers.Observe(CertificateUsages.Meter, Server, Fingerprint(another), null, DateTimeOffset.UtcNow.AddDays(-3));

            Judge(null);

            var told = Security();

            Assert.Multiple(() => {
                Assert.That(told.Select(one => one.Type),  Is.EqualTo(new[] { "EnergyMeterCertificateChanged" }));
                Assert.That(told.Single().TechInfo,        Is.EqualTo($"{Server}: certificate {Fingerprint(another)} -> {Fingerprint(certificate)}, " +
                                                                      $"root unknown -> {Fingerprint(certificate)}"));
            });

        }

        #endregion

        #region APinLearnedOnFirstUseIsToldOnce()

        /// <summary>
        /// A root learned on first use changes RootPins without a request of the
        /// CSMS, and is told as ReconfigurationOfSecurityParameters by "tofu" -
        /// once: the next connection, held to it, is no news.
        /// </summary>
        [Test]
        public void APinLearnedOnFirstUseIsToldOnce()
        {

            TrustForMeters(certificate);

            var pins = new ServerPins([], [], TrustOnFirstUse: TrustOnFirstUse.Root);

            Judge(pins, (what, fingerprint) => {
                      pins = pins.Learning(what, fingerprint);
                      return true;
                  });

            Judge(pins);

            var told = Security();

            Assert.Multiple(() => {
                Assert.That(pins.Roots,                    Is.EqualTo(new[] { Fingerprint(certificate) }).Using((IEqualityComparer<String>) StringComparer.OrdinalIgnoreCase));
                Assert.That(told.Select(one => one.Type),  Is.EqualTo(new[] { "ReconfigurationOfSecurityParameters" }));
                Assert.That(told.Single().TechInfo,        Is.EqualTo($"{Server}: held to its root {Fingerprint(certificate)} from now on (by tofu)"));
            });

        }

        #endregion

        #region ANameServerIsNotToldAsAMeter()

        /// <summary>
        /// The same verdict of a name server is told as a name server's, and not
        /// as a meter's.
        /// </summary>
        [Test]
        public void ANameServerIsNotToldAsAMeter()
        {

            using var chain = new X509Chain();

            chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
            chain.Build(certificate);

            station!.Node.JudgeServer(CertificateUsages.DNS, Server, null, certificate, chain, SslPolicyErrors.RemoteCertificateChainErrors, Evidence: false);

            Assert.That(Security().Select(one => one.Type),
                        Has.None.Contains("EnergyMeter"));

        }

        #endregion


        #region (private) TrustForMeters(Root) / Judge(Pins, Learn = null) / Security()

        /// <summary>
        /// The given certificate as a root of the node's store for meters.
        /// </summary>
        private void TrustForMeters(X509Certificate2 Root)
        {
            Assert.That(station!.Node.Certificates.Import(System.Text.Encoding.ASCII.GetBytes(Root.ExportCertificatePem()), CertificateKind.TLSRoot, null, null,
                                                          [ CertificateUsages.Meter ], out _, out var error),
                        Is.True,
                        error);
        }

        /// <summary>
        /// The meter showed the test's certificate, which the machine trusts no
        /// root of: judged as the station judges a meter, as evidence.
        /// </summary>
        private void Judge(ServerPins?                              Pins,
                           Func<TrustOnFirstUse, String, Boolean>?  Learn   = null)
        {

            using var chain = new X509Chain();

            chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
            chain.Build(certificate);

            station!.Node.JudgeServer(CertificateUsages.Meter,
                                      Server,
                                      Pins,
                                      certificate,
                                      chain,
                                      SslPolicyErrors.RemoteCertificateChainErrors,
                                      Evidence:  true,
                                      Learn:     Learn);

        }

        /// <summary>
        /// The security events waiting in the queue of OCPP 2.1, with their techInfo.
        /// </summary>
        private (String Type, String? TechInfo)[] Security()

            => [.. station!.OCPPv2_1Node.OfflineQueue.Pending.Where (message => message.Kind == "SecurityEventNotification").
                                                             Select(message => (message.Payload.Value<String>("type")!, message.Payload.Value<String>("techInfo")))];

        #endregion

        #region (private static) SelfSigned() / Fingerprint(Certificate)

        /// <summary>
        /// A certificate for the meter's name that signed itself.
        /// </summary>
        private static X509Certificate2 SelfSigned()
        {

            using var key  = ECDsa.Create(ECCurve.NamedCurves.nistP256);

            var request    = new CertificateRequest("CN=meter.example.org", key, HashAlgorithmName.SHA256);
            var names      = new SubjectAlternativeNameBuilder();

            names.AddDnsName("meter.example.org");

            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
            request.CertificateExtensions.Add(names.Build());

            return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddDays(1));

        }

        private static String Fingerprint(X509Certificate2 Certificate)
            => CertificateEntry.ThumbprintOf(Certificate);

        #endregion

    }

}
