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
using cloud.charging.open.protocols.WWCP.Node.Configuration;
using cloud.charging.open.protocols.WWCP.Node.Connections;
using cloud.charging.open.protocols.WWCP.Node.TestKit;
using cloud.charging.open.protocols.OCPP.Node.Connections;

using ConnectionType = cloud.charging.open.protocols.WWCP.Node.Connections.ConnectionType;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node.Tests.Connections
{

    /// <summary>
    /// The root a back end was last believed through is not deleted while no
    /// other root vouches for it (M04.FR.03): the station would let go of the
    /// connection and refuse the next handshake, and nobody could install a
    /// root over OCPP again.
    /// </summary>
    /// <remarks>
    /// The back end is never connected to: its judgement is made as the node
    /// makes it at a handshake, with the chain a handshake hands over for a
    /// root the machine does not know.
    /// </remarks>
    [TestFixture]
    public class CSMSRootCertificatesTests
    {

        #region (class) ANode

        private sealed class ANode : WWCPNode
        {

            public ANode(String Directory)

                : base(HTTPPort:          TestPorts.Free(),
                       AccountsPath:      Path.Combine(Directory, "accounts"),
                       ConfigFile:        new WWCPConfigFile(Path.Combine(Directory, WWCPConfigFile.DefaultFileName)),
                       CertificatesPath:  Path.Combine(Directory, "certificates"),
                       LogToConsole:      false,
                       BridgeDebugLog:    false)

            {

                UseConnections(new ConnectionRules {
                                   Types = [ ConnectionType.CSMS ]
                               },
                               "node@tests");

                // Not within a test: what a deletion takes along is not asked here.
                LetGoOfConnectionsAfter = TimeSpan.FromMinutes(10);

            }

        }

        #endregion

        #region Data

        private const String          OCPP       = WWCPNode.OCPPCertificateUsage;
        private const String          Server     = "csms.example.org";
        private const String          Another    = "backup.example.org";

        private String                directory  = "";
        private ANode                 node       = default!;
        private CSMSRootCertificates  roots      = default!;
        private X509Certificate2      root       = default!;

        #endregion

        #region SetUp / TearDown

        [SetUp]
        public void ANodeWithRootsForItsBackEnds()
        {

            directory  = Path.Combine(Path.GetTempPath(), "csms-root-certificates-" + Guid.NewGuid().ToString("N")[..12]);
            Directory.CreateDirectory(directory);

            File.WriteAllText(Path.Combine(directory, WWCPConfigFile.DefaultFileName),
                              """{ "nts": { "groups": { "legal": { "enabled": false } } }, "dns": { "servers": [ "192.0.2.1" ], "maxRetries": 0 } }""");

            node       = new ANode(directory);
            roots      = new CSMSRootCertificates(node);
            root       = Root("Back End CA");

        }

        [TearDown]
        public async Task TakeItAwayAgain()
        {

            root.Dispose();

            if (node is not null)
                await node.DisposeAsync();

            try
            {
                if (Directory.Exists(directory))
                    Directory.Delete(directory, recursive: true);
            }
            catch (Exception)
            { }

        }

        #endregion


        #region TheRootABackEndIsBelievedThrough_IsNotDeleted(Group)

        /// <summary>
        /// Asked before and asked to do it, the answer is no and names the back
        /// end, and the root stays - for a connection anchored at every root
        /// for back ends, and for one held to a group of them.
        /// </summary>
        [TestCase(null)]
        [TestCase("operator")]
        public async Task TheRootABackEndIsBelievedThrough_IsNotDeleted(String? Group)
        {

            await Install(root, Group);

            var judgement  = Judge(Connection(Server, Group is null ? null : new ServerPins([], [], RootGroup: Group)), Server, root);
            var check      = await roots.CheckDeletionAsync(CertificateHashes.Of(root));
            var deleted    = await roots.DeleteAsync       (CertificateHashes.Of(root), "CSMS");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(judgement.Accepted,      Is.True,  Steps(judgement));
                Assert.That(check?.Status,           Is.EqualTo(CertificateAnswerStatus.Failed));
                Assert.That(check?.ReasonCode,       Is.EqualTo(CSMSRootCertificates.CSMSUntrusted));
                Assert.That(deleted.Status,          Is.EqualTo(CertificateAnswerStatus.Failed));
                Assert.That(deleted.ReasonCode,      Is.EqualTo(CSMSRootCertificates.CSMSUntrusted));
                Assert.That(deleted.AdditionalInfo,  Does.Contain(Server).And.Contain("Back End CA"));
                Assert.That(UsagesOf(root),          Does.Contain(OCPP));
            }

        }

        #endregion

        #region ARootIsReplaced_OnceTheServerShowsACertificateOfTheNext()

        /// <summary>
        /// A root is replaced the way it has to be: the next one is installed,
        /// the server shows a certificate of it, and the old one goes. Not
        /// before - a next root alone vouches for nothing the server showed.
        /// </summary>
        [Test]
        public async Task ARootIsReplaced_OnceTheServerShowsACertificateOfTheNext()
        {

            using var next  = Root("Next Back End CA");

            var connection  = Connection(Server);

            await Install(root);
            Judge(connection, Server, root);
            await Install(next);

            var tooEarly    = await roots.DeleteAsync(CertificateHashes.Of(root), "CSMS");

            Judge(connection, Server, next);

            var inTime      = await roots.DeleteAsync(CertificateHashes.Of(root), "CSMS");
            var theLast     = await roots.DeleteAsync(CertificateHashes.Of(next), "CSMS");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(tooEarly.ReasonCode,  Is.EqualTo(CSMSRootCertificates.CSMSUntrusted));
                Assert.That(inTime.  Status,      Is.EqualTo(CertificateAnswerStatus.Accepted),  inTime.AdditionalInfo);
                Assert.That(theLast. ReasonCode,  Is.EqualTo(CSMSRootCertificates.CSMSUntrusted));
                Assert.That(UsagesOf(root),       Is.Null);
                Assert.That(UsagesOf(next),       Is.Not.Null);
            }

        }

        #endregion

        #region OfTwoRootsThatVouch_OnlyTheFirstIsDeleted()

        /// <summary>
        /// A root of the same name and key vouches for the back end as well: the
        /// first of the two is deleted, and the last is not - not even before
        /// the connection was made anew through it.
        /// </summary>
        [Test]
        public async Task OfTwoRootsThatVouch_OnlyTheFirstIsDeleted()
        {

            using var anew  = Anew(root);

            await Install(root);
            Judge(Connection(Server), Server, root);
            await Install(anew);

            var first       = await roots.DeleteAsync(CertificateHashes.Of(root), "CSMS");
            var last        = await roots.DeleteAsync(CertificateHashes.Of(anew), "CSMS");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(first.Status,      Is.EqualTo(CertificateAnswerStatus.Accepted),  first.AdditionalInfo);
                Assert.That(UsagesOf(root),    Is.Null);
                Assert.That(last. ReasonCode,  Is.EqualTo(CSMSRootCertificates.CSMSUntrusted));
                Assert.That(UsagesOf(anew),    Is.Not.Null);
            }

        }

        #endregion

        #region EveryBackEndThatWouldBeLost_IsNamed()

        /// <summary>
        /// Another back end than the one that asks may be the one cut off: each
        /// is named, and only those that would be.
        /// </summary>
        [Test]
        public async Task EveryBackEndThatWouldBeLost_IsNamed()
        {

            using var other = Root("Another CA");

            const String unaffected = "elsewhere.example.org";

            await Install(root);
            await Install(other);

            Judge(Connection(Server),     Server,     root);
            Judge(Connection(Another),    Another,    root);
            Judge(Connection(unaffected), unaffected, other);

            var answer = await roots.CheckDeletionAsync(CertificateHashes.Of(root));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer?.ReasonCode,      Is.EqualTo(CSMSRootCertificates.CSMSUntrusted));
                Assert.That(answer?.AdditionalInfo,  Does.Contain(Server).And.Contain(Another).And.Not.Contain(unaffected));
            }

        }

        #endregion

        #region ARootNoBackEndOwesAnythingTo_IsDeleted()

        /// <summary>
        /// Deleted is a root nothing was believed through, one whose back end
        /// the machine believes by itself, and one whose connection was taken
        /// away since.
        /// </summary>
        [Test]
        public async Task ARootNoBackEndOwesAnythingTo_IsDeleted()
        {

            using var unused  = Root("Unused CA");
            using var public_ = Root("Public CA");

            await Install(root);
            await Install(unused);
            await Install(public_);

            Judge(Connection(Another), Another, public_, TheMachineKnowsIt: true);

            var gone          = Connection(Server);
            Judge(gone, Server, root);
            Assert.That(node.Connections.TryRemoveConnection(gone, out var error),  Is.True,  error);

            using (Assert.EnterMultipleScope())
            {
                foreach (var one in new[] { root, unused, public_ })
                {

                    var answer = await roots.DeleteAsync(CertificateHashes.Of(one), "CSMS");

                    Assert.That(answer.Status,  Is.EqualTo(CertificateAnswerStatus.Accepted),  $"{one.Subject}: {answer.AdditionalInfo}");
                    Assert.That(UsagesOf(one),  Is.Null,                                       one.Subject);

                }
            }

        }

        #endregion

        #region ARootKeptForOthers_GoesWhereTheBackEndIsHeldToIt(Held)

        /// <summary>
        /// A root kept for the grid operators as well stays in the store: a
        /// back end held to it, by its fingerprint or its key, is still
        /// anchored at it, and one that is not is cut off - as is one held to a
        /// group of roots, which it is none of any more.
        /// </summary>
        [TestCase("byFingerprint",  true)]
        [TestCase("byKey",          true)]
        [TestCase("notAtAll",       false)]
        [TestCase("inAGroup",       false)]
        public async Task ARootKeptForOthers_GoesWhereTheBackEndIsHeldToIt(String Held, Boolean Goes)
        {

            Import(root, [ OCPP, "ocppca-operator", "openadr" ]);

            var fingerprint  = CertificateEntry.ThumbprintOf(root);
            var connection   = Connection(Server, Held switch {
                                   "byFingerprint"  => new ServerPins([], [ fingerprint ]),
                                   "byKey"          => new ServerPins([], [ ServerPins.KeyPinOf(root) ]),
                                   "inAGroup"       => new ServerPins([], [ fingerprint ], RootGroup: "operator"),
                                   _                => null
                               });

            var judgement    = Judge(connection, Server, root);
            var answer       = await roots.DeleteAsync(CertificateHashes.Of(root), "CSMS");

            // And what was said is so.
            var afterwards   = Judge(connection, Server, root);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(judgement.Accepted,   Is.True,  Steps(judgement));
                Assert.That(answer.Status,        Is.EqualTo(Goes ? CertificateAnswerStatus.Accepted : CertificateAnswerStatus.Failed),  answer.AdditionalInfo);
                Assert.That(UsagesOf(root),       Is.EqualTo(Goes ? [ "openadr" ] : new[] { OCPP, "ocppca-operator", "openadr" }));
                Assert.That(afterwards.Accepted,  Is.True,  Steps(afterwards));
            }

        }

        #endregion


        #region (private) Install / Import / UsagesOf / Connection / Judge / Steps

        private async Task Install(X509Certificate2 Certificate, String? Group = null)
        {

            var answer = await roots.InstallAsync(CSMSRootCertificates.CertificateType, Group, Certificate, "CSMS");

            Assert.That(answer.Status,  Is.EqualTo(CertificateAnswerStatus.Accepted),  answer.AdditionalInfo);

        }

        /// <summary>
        /// A TLS root put into the store as the certificate page puts it.
        /// </summary>
        private void Import(X509Certificate2 Certificate, String[] Usages)

            => Assert.That(node.Certificates.Import(Encoding.ASCII.GetBytes(Certificate.ExportCertificatePem()), CertificateKind.TLSRoot, null, null, Usages, out _, out var error),
                           Is.True,
                           error);

        /// <summary>
        /// What the store keeps a root for; null where it does not have it.
        /// </summary>
        private String[]? UsagesOf(X509Certificate2 Certificate)

            => node.Certificates.ByKind(CertificateKind.TLSRoot).
                                 FirstOrDefault(entry => entry.Thumbprint == CertificateEntry.ThumbprintOf(Certificate))?.
                                 Usages?.Select(usage => usage.ToString()).ToArray();

        /// <summary>
        /// A connection to a back end that is not made by itself.
        /// </summary>
        private String Connection(String Host, ServerPins? Pins = null)
        {

            Assert.That(node.Connections.TryAddConnection(I18NString.Create(Host), URL.Parse($"wss://{Host}/cs001"), "CSMS", false, null, null, out var id, out var error),
                        Is.True,
                        error);

            if (Pins is not null)
                Assert.That(node.Connections.TrySetPins(id!, Pins, out error, out _),
                            Is.True,
                            error);

            return id!;

        }

        /// <summary>
        /// The back end showed a certificate of the given root: judged as the
        /// node judges a connection at a handshake, which keeps what it showed.
        /// </summary>
        private ServerJudgement Judge(String            ConnectionId,
                                      String            Host,
                                      X509Certificate2  Issuer,
                                      Boolean           TheMachineKnowsIt   = false)
        {

            using var leaf   = Leaf(Issuer, Host);
            using var chain  = new X509Chain();

            chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;

            if (TheMachineKnowsIt)
            {
                chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
                chain.ChainPolicy.CustomTrustStore.Add(Issuer);
            }

            var built        = chain.Build(leaf);

            Assert.That(built,  Is.EqualTo(TheMachineKnowsIt));

            return node.JudgeConnection(ConnectionId,
                                        URL.Parse($"wss://{Host}/cs001"),
                                        leaf,
                                        chain,
                                        built ? SslPolicyErrors.None : SslPolicyErrors.RemoteCertificateChainErrors);

        }

        private static String Steps(ServerJudgement Judgement)
            => String.Join(" | ", Judgement.Steps.Select(step => step.Text));

        #endregion

        #region (private static) Root(Name) / Anew(Root) / Leaf(Issuer, Host)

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

        private static X509Certificate2 Leaf(X509Certificate2 Issuer, String Host)
        {

            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

            var request = new CertificateRequest($"CN={Host}", key, HashAlgorithmName.SHA256);
            var names   = new SubjectAlternativeNameBuilder();

            names.AddDnsName(Host);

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
