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

using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

using NUnit.Framework;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;

using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Certificates;
using cloud.charging.open.protocols.WWCP.Node.TestKit;

using OCPPC  = cloud.charging.open.protocols.OCPP;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node.TestKit
{

    /// <summary>
    /// The roots for energy meters a CSMS installs, lists and deletes as
    /// EnergyMeterRootCertificate (white paper "Secure Modbus", section 9.2),
    /// against the node's certificate store - and the root a meter was last
    /// believed through, which is not deleted while no other root vouches for
    /// it.
    /// </summary>
    /// <remarks>
    /// The meter is a connection of the type "EnergyMeter" over wss://, never
    /// connected to: its judgement is made as the node makes it at a
    /// handshake, with the chain a handshake hands over for a root the
    /// machine does not know.
    /// </remarks>
    public abstract class MeterRootCertificatesTests : ABridgeTests
    {

        #region Data

        private const String EnergyMeter  = MeterRootCertificates.CertificateType;
        private const String Server       = "meter.example.org";

        private String            directory  = "";
        private IBridgedNode?     station;
        private String            meter      = "";
        private X509Certificate2  root       = default!;
        private X509Certificate2  leaf       = default!;

        #endregion

        #region SetUp / TearDown

        [SetUp]
        public void ANodeThatReadsAMeterOverAWebSocket()
        {

            directory  = TestNodes.TemporaryDirectory("meter-root-certificates");
            station    = Nodes.New(directory, TestNodes.Offline);
            root       = Root("Meter CA");
            leaf       = Leaf(root);

            Assert.That(station.Node.Connections!.TryAddConnection(I18NString.Create("The meter"), URL.Parse($"wss://{Server}:802/meter"), "EnergyMeter", false, null, null,
                                                                   out var id, out var error),
                        Is.True,
                        error);

            meter = id!;

        }

        [TearDown]
        public async Task TakeItAwayAgain()
        {

            root.Dispose();
            leaf.Dispose();

            if (station is not null)
                await station.DisposeAsync();

            station = null;

            TestNodes.Remove(directory);

        }

        #endregion


        #region ARootInstalledInAGroupIsAMeterRootMarkedForIt()

        /// <summary>
        /// A root installed in a group is a TLS root of the store for the
        /// meters, marked for its group - and written into the metrological
        /// log with the CSMS that installed it.
        /// </summary>
        [Test]
        public async Task ARootInstalledInAGroupIsAMeterRootMarkedForIt()
        {

            var before  = station!.Node.Log.LastId;
            var answer  = await Install(root, "MeterCA");
            var again   = await Install(root, null);
            var wrong   = await Install(root, "meter CA");

            Assert.Multiple(() => {
                Assert.That(answer.Status,                                         Is.EqualTo(OCPPC.CertificateAnswerStatus.Accepted));
                Assert.That(again. Status,                                         Is.EqualTo(OCPPC.CertificateAnswerStatus.Accepted));
                Assert.That(TLSRoot(root)?.Usages?.Select(usage => usage.ToString()),  Is.EquivalentTo(new[] { "meter", "meterca-meterca" }));
                Assert.That(wrong.Status,                                          Is.EqualTo(OCPPC.CertificateAnswerStatus.Rejected));
                Assert.That(wrong.AdditionalInfo,                                  Does.Contain("cannot name a group of roots for energy meters"));
                Assert.That(Metrological(before),                                  Has.Some.Contains("EnergyMeterRootCertificate").
                                                                                       And.Contains("in group MeterCA").
                                                                                       And.Contains("by ocpp:CSMS"));
            });

        }

        #endregion

        #region TheRootsThatVouchForMetersAreListed()

        /// <summary>
        /// Listed are the roots that vouch for meters, whoever put them into the
        /// store: those for the meters, and those for every use - and not those
        /// for the time servers alone.
        /// </summary>
        [Test]
        public void TheRootsThatVouchForMetersAreListed()
        {

            using var everyUse  = Root("Every Use CA");
            using var time      = Root("Time CA");

            Import(root,     [ "meter" ]);
            Import(everyUse, null);
            Import(time,     [ "nts" ]);

            var listed = station!.OCPPv2_1Node.CertificateSources.Installed([ EnergyMeter ]).
                                                                  Select(installed => installed.Certificate.Thumbprint);

            Assert.That(listed,  Is.EquivalentTo(new[] { root.Thumbprint, everyUse.Thumbprint }));

        }

        #endregion

        #region TheRootAMeterIsBelievedThroughIsNotDeleted()

        /// <summary>
        /// The root a configured meter was last believed through is not deleted
        /// while no other root vouches for it: the answer names the meter, and
        /// the root stays.
        /// </summary>
        [Test]
        public async Task TheRootAMeterIsBelievedThroughIsNotDeleted()
        {

            await Install(root, null);

            var judgement  = Judge();
            var check      = await station!.Bridge.MeterRootCertificates.CheckDeletionAsync(OCPPC.CertificateHashes.Of(root));
            var deleted    = await station. OCPPv2_1Node.CertificateSources.DeleteAsync       (OCPPC.CertificateHashes.Of(root), "CSMS");

            Assert.Multiple(() => {
                Assert.That(judgement.Accepted,      Is.True,  String.Join(" | ", judgement.Steps.Select(step => step.Text)));
                Assert.That(check?.Status,           Is.EqualTo(OCPPC.CertificateAnswerStatus.Failed));
                Assert.That(check?.ReasonCode,       Is.EqualTo(MeterRootCertificates.EnergyMeterUntrusted));
                Assert.That(deleted.Status,          Is.EqualTo(OCPPC.CertificateAnswerStatus.Failed));
                Assert.That(deleted.AdditionalInfo,  Does.Contain(Server).And.Contain("Meter CA"));
                Assert.That(TLSRoot(root),           Is.Not.Null);
            });

        }

        #endregion

        #region ARootIssuedAnewWithTheSameKeyLetsTheOldOneGo()

        /// <summary>
        /// A root of the same name and key vouches for the meter as well: the
        /// first of the two is deleted, and the last one is not.
        /// </summary>
        [Test]
        public async Task ARootIssuedAnewWithTheSameKeyLetsTheOldOneGo()
        {

            using var anew = Anew(root);

            await Install(root, null);
            await Install(anew, null);

            Assert.That(Judge().Accepted, Is.True);

            var first  = await station!.OCPPv2_1Node.CertificateSources.DeleteAsync(OCPPC.CertificateHashes.Of(root), "CSMS");
            var last   = await station. OCPPv2_1Node.CertificateSources.DeleteAsync(OCPPC.CertificateHashes.Of(anew), "CSMS");

            Assert.Multiple(() => {
                Assert.That(first.Status,      Is.EqualTo(OCPPC.CertificateAnswerStatus.Accepted));
                Assert.That(TLSRoot(root),     Is.Null);
                Assert.That(last.Status,       Is.EqualTo(OCPPC.CertificateAnswerStatus.Failed));
                Assert.That(last.ReasonCode,   Is.EqualTo(MeterRootCertificates.EnergyMeterUntrusted));
                Assert.That(TLSRoot(anew),     Is.Not.Null);
            });

        }

        #endregion

        #region ARootNoConfiguredMeterOwesAnythingToIsDeleted()

        /// <summary>
        /// A root no meter was believed through is deleted: one never judged,
        /// and one a meter was believed through that is no longer one of the
        /// node's - and a root kept for the grid operators as well stays for
        /// them, without "meter" and its marks. (One listed as a root of time
        /// servers or name servers as well goes from those too, as
        /// DeleteCertificate deletes a certificate from every type it is.)
        /// </summary>
        [Test]
        public async Task ARootNoConfiguredMeterOwesAnythingToIsDeleted()
        {

            using var shared = Root("Shared CA");

            Import(shared, [ "meter", "meterca-legal", "openadr" ]);
            await Install(root, null);

            Judge();

            foreach (var connection in station!.Node.Connections!.Connections.ToArray())
                Assert.That(station.Node.Connections.TryRemoveConnection(connection.Id, out var error), Is.True, error);

            var unjudged  = await station.OCPPv2_1Node.CertificateSources.DeleteAsync(OCPPC.CertificateHashes.Of(shared), "CSMS");
            var gone      = await station.OCPPv2_1Node.CertificateSources.DeleteAsync(OCPPC.CertificateHashes.Of(root),   "CSMS");

            Assert.Multiple(() => {
                Assert.That(unjudged.Status,  Is.EqualTo(OCPPC.CertificateAnswerStatus.Accepted));
                Assert.That(TLSRoot(shared)?.Usages?.Select(usage => usage.ToString()),  Is.EqualTo(new[] { "openadr" }));
                Assert.That(gone.Status,      Is.EqualTo(OCPPC.CertificateAnswerStatus.Accepted));
                Assert.That(TLSRoot(root),    Is.Null);
            });

        }

        #endregion

        #region TheChargePointKeepsItsMeterRootsInTheStoreAsWell()

        /// <summary>
        /// A root installed through OCPP 1.6 lands in the same store, and is
        /// listed through OCPP 2.1.
        /// </summary>
        [Test]
        public async Task TheChargePointKeepsItsMeterRootsInTheStoreAsWell()
        {

            var answer = await station!.OCPPv1_6Node.CertificateSources.InstallAsync(EnergyMeter, "MeterCA", OCPPC.Certificate.Parse(root.ExportCertificatePem()), "CentralSystem");

            Assert.Multiple(() => {
                Assert.That(answer.Status,  Is.EqualTo(OCPPC.CertificateAnswerStatus.Accepted));
                Assert.That(station.OCPPv2_1Node.CertificateSources.Installed([ EnergyMeter ]).Single().Certificate.Thumbprint,
                            Is.EqualTo(root.Thumbprint));
            });

        }

        #endregion


        #region (private) Install(Certificate, Group) / Import(Certificate, Usages) / TLSRoot(Certificate) / Metrological(Since) / Judge()

        private Task<OCPPC.CertificateAnswer> Install(X509Certificate2  Certificate,
                                                     String?           Group)

            => station!.OCPPv2_1Node.CertificateSources.InstallAsync(EnergyMeter, Group, OCPPC.Certificate.Parse(Certificate.ExportCertificatePem()), "CSMS");

        /// <summary>
        /// A TLS root put into the store as the certificate page puts it.
        /// </summary>
        private void Import(X509Certificate2  Certificate,
                            String[]?         Usages)
        {
            Assert.That(station!.Node.Certificates.Import(Encoding.ASCII.GetBytes(Certificate.ExportCertificatePem()), CertificateKind.TLSRoot, null, null, Usages, out _, out var error),
                        Is.True,
                        error);
        }

        private CertificateEntry? TLSRoot(X509Certificate2 Certificate)

            => station!.Node.Certificates.ByKind(CertificateKind.TLSRoot).
                                     FirstOrDefault(entry => entry.Thumbprint == CertificateEntry.ThumbprintOf(Certificate));

        private String[] Metrological(UInt64 Since)

            => [.. station!.Node.Log.Recent(100, Since, null).Where(entry => entry.Metrological).Select(entry => entry.Message)];

        /// <summary>
        /// The meter showed the leaf, which the machine trusts no root of:
        /// judged as the node judges the meter's connection at a handshake,
        /// which keeps what it showed.
        /// </summary>
        private ServerJudgement Judge()
        {

            using var chain = new X509Chain();

            chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;

            var errors = chain.Build(leaf) ? SslPolicyErrors.None : SslPolicyErrors.RemoteCertificateChainErrors;

            return station!.Node.JudgeConnection(meter,
                                                 URL.Parse($"wss://{Server}:802/meter"),
                                                 leaf,
                                                 chain,
                                                 errors);

        }

        #endregion

        #region (private static) Root(Name) / Anew(Root) / Leaf(Issuer)

        /// <summary>
        /// A root with its key, which signs the meter's certificate; the store
        /// is given it without.
        /// </summary>
        private static X509Certificate2 Root(String Name)
        {

            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

            return SelfSigned($"CN={Name}", key);

        }

        /// <summary>
        /// The same root issued anew: the same name and key, another serial
        /// number and fingerprint.
        /// </summary>
        private static X509Certificate2 Anew(X509Certificate2 Root)
        {

            using var key = Root.GetECDsaPrivateKey()!;

            return SelfSigned(Root.Subject, key);

        }

        private static X509Certificate2 SelfSigned(String Subject, ECDsa Key)
        {

            var request = new CertificateRequest(Subject, Key, HashAlgorithmName.SHA256);

            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
            request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
            request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, false));

            return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(365));

        }

        private static X509Certificate2 Leaf(X509Certificate2 Issuer)
        {

            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

            var request = new CertificateRequest($"CN={Server}", key, HashAlgorithmName.SHA256);
            var names   = new SubjectAlternativeNameBuilder();

            names.AddDnsName(Server);

            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
            request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
            request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([ new Oid("1.3.6.1.5.5.7.3.1") ], false));
            request.CertificateExtensions.Add(names.Build());
            request.CertificateExtensions.Add(X509AuthorityKeyIdentifierExtension.CreateFromCertificate(Issuer, true, false));

            return request.Create(Issuer, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(90), Guid.NewGuid().ToByteArray());

        }

        #endregion

    }

}
