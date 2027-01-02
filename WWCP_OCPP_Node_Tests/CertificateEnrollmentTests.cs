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

using NUnit.Framework;

using Newtonsoft.Json.Linq;

using cloud.charging.open.protocols.WWCP.Node.Connections;
using cloud.charging.open.protocols.OCPP.Node.Tests.Serving;

using OCPPv1_6 = cloud.charging.open.protocols.OCPPv1_6;
using OCPPv2_1 = cloud.charging.open.protocols.OCPPv2_1;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node.Tests
{

    /// <summary>
    /// What every node checks alike of an EnrollCertificate before it makes a key
    /// (white paper "Certificate Enrollment over OCPP", sections 3.3 and 8.2), and
    /// how many keys wait for their certificates (section 8.3).
    /// </summary>
    [TestFixture]
    public class CertificateEnrollmentTests
    {

        #region (private class) KeyMakingNode

        /// <summary>
        /// A node that enrolls the given types, understands the given contexts, and
        /// accepts every request that reaches it.
        /// </summary>
        private sealed class KeyMakingNode(IReadOnlyList<String> Types, params String[] Contexts) : ICertificateEnrollmentNode
        {

            public IReadOnlyList<String> EnrollableCertificateTypes
                => Types;

            public IReadOnlyList<String> EnrollableKeyAlgorithms
                => [ "ecdsa-p256", "ed25519" ];

            public IReadOnlyList<String> EnrollmentExtensions
                => Contexts;

            public Boolean UnderstandsExtension(String CertificateType, String Context)
                => Contexts.Contains(Context);

            public Task<CertificateEnrollmentResult> EnrollCertificateAsync(CertificateEnrollmentAsk Ask, CancellationToken CancellationToken = default)
                => Task.FromResult(CertificateEnrollmentResult.Accept("made"));

        }

        #endregion

        #region (private static) Ask(...)

        private static CertificateEnrollmentAsk Ask(String                 CertificateType,
                                                    CertificateSubject?    Subject      = null,
                                                    SubjectAltNames?       Names        = null,
                                                    params EnrollmentExtension[] Extensions)

            => new (1,
                    CertificateType,
                    null,
                    Subject,
                    Names,
                    null,
                    null,
                    Extensions,
                    OCPPVersion.OCPP2_1,
                    "ocpp:CSMS");

        #endregion


        #region ANodeThatMakesNoKeys_RefusesEveryType()

        /// <summary>
        /// A node that makes no keys, and a type a node does not enroll, are refused
        /// with UnknownCertificateType.
        /// </summary>
        [Test]
        public void ANodeThatMakesNoKeys_RefusesEveryType()
        {

            var node = new KeyMakingNode([ CertificateEnrollment.ModbusTLSClientCertificate ]);

            Assert.Multiple(() => {
                Assert.That(DeviceModelBridge.Refusal(Ask(CertificateEnrollment.SSHKey), null, "node")?.ReasonCode,  Is.EqualTo(CertificateEnrollment.UnknownCertificateType));
                Assert.That(DeviceModelBridge.Refusal(Ask(CertificateEnrollment.SSHKey), node, "node")?.ReasonCode,  Is.EqualTo(CertificateEnrollment.UnknownCertificateType));
                Assert.That(DeviceModelBridge.Refusal(Ask(CertificateEnrollment.ModbusTLSClientCertificate), node, "node"),  Is.Null);
            });

        }

        #endregion

        #region ACriticalExtensionNotUnderstood_IsRefused()

        /// <summary>
        /// A critical extension the node does not understand is refused with
        /// UnknownExtension; one that is not critical is left to the node.
        /// </summary>
        [Test]
        public void ACriticalExtensionNotUnderstood_IsRefused()
        {

            var node     = new KeyMakingNode([ CertificateEnrollment.ModbusTLSClientCertificate ], CertificateEnrollment.ModbusTLS);
            var unknown  = "https://example.org/context/whatever";

            Assert.Multiple(() => {
                Assert.That(DeviceModelBridge.Refusal(Ask(CertificateEnrollment.ModbusTLSClientCertificate, null, null, new EnrollmentExtension(unknown, Critical: true)),  node, "node")?.ReasonCode,  Is.EqualTo(CertificateEnrollment.UnknownExtension));
                Assert.That(DeviceModelBridge.Refusal(Ask(CertificateEnrollment.ModbusTLSClientCertificate, null, null, new EnrollmentExtension(unknown)),                  node, "node"),              Is.Null);
                Assert.That(DeviceModelBridge.Refusal(Ask(CertificateEnrollment.ModbusTLSClientCertificate, null, null, new EnrollmentExtension(CertificateEnrollment.ModbusTLS, JObject.Parse("""{ "role": "ReadOnlySunSpec" }"""), Critical: true)), node, "node"), Is.Null);
            });

        }

        #endregion

        #region TheNodesOwnNameIsNotTheCSMSs()

        /// <summary>
        /// The common name and the organization of the station's own certificate,
        /// and of its certificates towards its file and name servers, are refused with
        /// SubjectNotAllowed; the organizational unit is not, nor is either of them
        /// for a meter's certificate.
        /// </summary>
        [TestCase(CertificateEnrollment.ChargingStationCertificate,         "cs001", null,       CertificateEnrollment.SubjectNotAllowed)]
        [TestCase(CertificateEnrollment.ChargingStationCertificate,         null,    "Example",  CertificateEnrollment.SubjectNotAllowed)]
        [TestCase(CertificateEnrollment.LogUploadClientCertificate,         "cs001", null,       CertificateEnrollment.SubjectNotAllowed)]
        [TestCase(CertificateEnrollment.FirmwareDownloadClientCertificate,  null,    "Example",  CertificateEnrollment.SubjectNotAllowed)]
        [TestCase(CertificateEnrollment.DNSClientCertificate,               "cs001", null,       CertificateEnrollment.SubjectNotAllowed)]
        [TestCase(CertificateEnrollment.LocalControllerCertificate,         "lc001", null,       CertificateEnrollment.SubjectNotAllowed)]
        [TestCase(CertificateEnrollment.ModbusTLSClientCertificate,         "cs001", "Example",  null)]
        public void TheNodesOwnNameIsNotTheCSMSs(String CertificateType, String? CommonName, String? Organization, String? ReasonCode)
        {

            var node = new KeyMakingNode(CertificateEnrollment.CertificateTypes);

            Assert.Multiple(() => {
                Assert.That(DeviceModelBridge.Refusal(Ask(CertificateType, new CertificateSubject(CommonName, Organization)), node, "node")?.ReasonCode,  Is.EqualTo(ReasonCode));
                Assert.That(DeviceModelBridge.Refusal(Ask(CertificateType, new CertificateSubject(OrganizationalUnitName: "Meters")), node, "node"),  Is.Null);
            });

        }

        #endregion

        #region AnSSHKeyHasNoSubject()

        /// <summary>
        /// An SSH key has no subject and no names: asked with them, it is refused.
        /// </summary>
        [Test]
        public void AnSSHKeyHasNoSubject()
        {

            var node = new KeyMakingNode(CertificateEnrollment.CertificateTypes);

            Assert.Multiple(() => {
                Assert.That(DeviceModelBridge.Refusal(Ask(CertificateEnrollment.SSHKey, new CertificateSubject(OrganizationalUnitName: "x")), node, "node")?.ReasonCode,  Is.EqualTo(CertificateEnrollment.InvalidExtension));
                Assert.That(DeviceModelBridge.Refusal(Ask(CertificateEnrollment.SSHKey, null, new SubjectAltNames([ "cs001.example" ])),         node, "node")?.ReasonCode,  Is.EqualTo(CertificateEnrollment.InvalidExtension));
                Assert.That(DeviceModelBridge.Refusal(Ask(CertificateEnrollment.SSHKey),                                                        node, "node"),              Is.Null);
            });

        }

        #endregion


        #region WhatANodeMakes_IsReadInSecurityCtrlrAndTheKeysOf16()

        /// <summary>
        /// What a node makes is read in SecurityCtrlr of OCPP 2.1 and in the keys
        /// security.* of OCPP 1.6 alike, and neither can be written (section 7.4).
        /// </summary>
        [Test]
        public async Task WhatANodeMakes_IsReadInSecurityCtrlrAndTheKeysOf16()
        {

            var node       = new KeyMakingNode([ CertificateEnrollment.ModbusTLSClientCertificate, CertificateEnrollment.SSHKey ],
                                               CertificateEnrollment.ModbusTLS, CertificateEnrollment.SSH);

            var variables  = DeviceModelBridge.EnrollmentVariables(node).ToDictionary(variable => variable.Name, variable => variable);
            var keys       = new DeviceModelBridge.EnrollmentKeys16(node);

            Assert.Multiple(() => {

                Assert.That(variables.Keys,  Is.EquivalentTo(new[] { "EnrollableCertificateTypes", "EnrollableKeyAlgorithms", "EnrollmentExtensions", "MaxPendingEnrollments" }));
                Assert.That(variables.Values.Select(variable => variable.Attributes?.Mutability),  Has.All.EqualTo(OCPPv2_1.MutabilityTypes.ReadOnly));

                Assert.That(variables["EnrollableCertificateTypes"].ValueGetter!(),  Is.EqualTo("ModbusTLSClientCertificate,SSHKey"));
                Assert.That(variables["EnrollableKeyAlgorithms"].   ValueGetter!(),  Is.EqualTo("ecdsa-p256,ed25519"));
                Assert.That(variables["EnrollmentExtensions"].      ValueGetter!(),  Is.EqualTo(CertificateEnrollment.ModbusTLS + "," + CertificateEnrollment.SSH));
                Assert.That(variables["MaxPendingEnrollments"].     ValueGetter!(),  Is.EqualTo("8"));

                Assert.That(keys.Get("Security.EnrollableCertificateTypes")?.Value,  Is.EqualTo("ModbusTLSClientCertificate,SSHKey"));
                Assert.That(keys.Get("security.maxPendingEnrollments")?.Value,       Is.EqualTo("8"));
                Assert.That(keys.Get("security.maxPendingEnrollments")?.AccessRights, Is.EqualTo(OCPPv1_6.AccessRights.ReadOnly));
                Assert.That(keys.Get("security.somethingElse"),                       Is.Null);

            });

            Assert.Multiple(async () => {
                Assert.That(await keys.ChangeAsync("security.maxPendingEnrollments", "100", "CS"),  Is.EqualTo(OCPPv1_6.ConfigurationStatus.Rejected));
                Assert.That(await keys.ChangeAsync("security.somethingElse",          "100", "CS"),  Is.Null);
            });

        }

        #endregion


        #region (private static) Pending(...)

        private static PendingEnrollment Pending(Int32 RequestId, String Target, DateTimeOffset At, String CertificateType = CertificateEnrollment.ModbusTLSClientCertificate)

            => new (RequestId, CertificateType, Target, $"key{RequestId}", Ask(CertificateType), At);

        #endregion

        #region EightKeysWaitAtMost()

        /// <summary>
        /// At most eight keys wait: the ninth for another target is refused, one for
        /// a target a key waits for already replaces that key.
        /// </summary>
        [Test]
        public void EightKeysWaitAtMost()
        {

            var clock    = TestClock.At(2026, 12, 7);
            var pending  = new PendingEnrollments(clock);

            for (var id = 1; id <= 8; id++)
                Assert.That(pending.TryAdd(Pending(id, $"evse{id}", clock.Now), out _, out _), Is.True, $"key {id}");

            Assert.Multiple(() => {

                Assert.That(pending.CanTake(CertificateEnrollment.ModbusTLSClientCertificate, "evse9"),  Is.False);
                Assert.That(pending.TryAdd(Pending(9, "evse9", clock.Now), out _, out _),                Is.False);

                Assert.That(pending.CanTake(CertificateEnrollment.ModbusTLSClientCertificate, "evse3"),  Is.True);
                Assert.That(pending.TryAdd(Pending(10, "evse3", clock.Now), out var replaced, out _),    Is.True);
                Assert.That(replaced?.RequestId,                                                         Is.EqualTo(3));

                Assert.That(pending.All,                                                                 Has.Count.EqualTo(8));
                Assert.That(pending.TryGet(3, out _),                                                    Is.False);
                Assert.That(pending.TryTake(10, out var taken),                                          Is.True);
                Assert.That(taken?.Target,                                                               Is.EqualTo("evse3"));
                Assert.That(pending.All,                                                                 Has.Count.EqualTo(7));

            });

        }

        #endregion

        #region AKeyWaitsSevenDays()

        /// <summary>
        /// A key waits seven days for its certificate, and is let go of after them.
        /// </summary>
        [Test]
        public void AKeyWaitsSevenDays()
        {

            var clock    = TestClock.At(2026, 12, 7);
            var pending  = new PendingEnrollments(clock);

            pending.TryAdd(Pending(1, "evse1", clock.Now), out _, out _);

            clock.Advance(TimeSpan.FromDays(7));

            Assert.That(pending.TryGet(1, out _), Is.True, "after exactly seven days");

            clock.Advance(TimeSpan.FromSeconds(1));

            var expired = pending.Expire();

            Assert.Multiple(() => {
                Assert.That(expired.Select(gone => gone.RequestId),  Is.EqualTo(new[] { 1 }));
                Assert.That(pending.TryGet(1, out _),                Is.False);
            });

        }

        #endregion

        #region ASecondRequestUnderTheSameId_ReplacesTheFirst()

        /// <summary>
        /// A request id is the CSMS's: a second request under the same id replaces
        /// the first, whatever it was for, and the first is handed back.
        /// </summary>
        [Test]
        public void ASecondRequestUnderTheSameId_ReplacesTheFirst()
        {

            var clock    = TestClock.At(2026, 12, 7);
            var pending  = new PendingEnrollments(clock);

            pending.TryAdd(Pending(1, "evse1", clock.Now), out _, out _);

            Assert.Multiple(() => {
                Assert.That(pending.TryAdd(Pending(1, "ssh:Station", clock.Now, CertificateEnrollment.SSHKey), out _, out var gone), Is.True);
                Assert.That(gone.Select(one => one.Target),  Is.EqualTo(new[] { "evse1" }));
                Assert.That(pending.All,                     Has.Count.EqualTo(1));
                Assert.That(pending.All[0].CertificateType,  Is.EqualTo(CertificateEnrollment.SSHKey));
            });

        }

        #endregion

    }

}
