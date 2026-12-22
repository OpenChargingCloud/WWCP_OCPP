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

using NUnit.Framework;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.tests.ChargingStation;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.Certificates
{

    /// <summary>
    /// The EnrollCertificate request of a CSMS, which has a node make a key and ask
    /// for its certificate (white paper "Certificate Enrollment over OCPP"): what its
    /// parser reads and refuses, and how a station answers it - with whatever makes
    /// its keys, or without.
    /// </summary>
    [TestFixture]
    public class EnrollCertificateTests : AChargingStationTests
    {

        #region Data

        private static readonly Request_Id     requestId    = Request_Id.Parse("1");
        private static readonly SourceRouting  destination  = SourceRouting.To(NetworkingNode_Id.Parse("cs001"));

        /// <summary>
        /// A request with every property: a client certificate for the meters of two
        /// EVSEs read over Modbus/TLS, with a critical extension and one that is not.
        /// </summary>
        private const String Everything = """
            {
                "requestId":        4711,
                "certificateType":  "ModbusTLSClientCertificate",
                "keyAlgorithm":     "ecdsa-p256",
                "subject":          { "commonName": "CS001-meter", "organizationName": "Example CPO", "organizationalUnitName": "Meters", "countryName": "DE", "serialNumber": "4711" },
                "subjectAltNames":  { "dnsNames": [ "cs001.cpo.example" ], "ipAddresses": [ "192.0.2.1", "2001:db8::1" ] },
                "replaces":         { "hashAlgorithm": "SHA256", "issuerNameHash": "AA", "issuerKeyHash": "BB", "serialNumber": "01" },
                "hashRootCertificate": { "hashAlgorithm": "SHA256", "issuerNameHash": "CC", "issuerKeyHash": "DD", "serialNumber": "02" },
                "extensions": [
                    { "@context": "https://open.charging.cloud/context/pki/modbus-tls", "critical": true, "role": "ReadOnlySunSpec", "evses": [ 1, 2 ], "use": "read" },
                    { "@context": "https://example.org/context/whatever", "colour": "blue" }
                ]
            }
            """;

        #endregion


        #region EverythingGoesThroughJSONAndCBORUnchanged()

        /// <summary>
        /// A request with every property is read, written as JSON and as CBOR, and
        /// read back from both as what it was.
        /// </summary>
        [Test]
        public void EverythingGoesThroughJSONAndCBORUnchanged()
        {

            Assert.That(EnrollCertificateRequest.TryParse(JObject.Parse(Everything), requestId, destination, NetworkPath.Empty, out var request, out var errorResponse), Is.True, errorResponse);

            Assert.Multiple(() => {

                Assert.That(request!.EnrollCertificateRequestId,                       Is.EqualTo(4711));
                Assert.That(request. CertificateType.ToString(),                       Is.EqualTo(CertificateEnrollment.ModbusTLSClientCertificate));
                Assert.That(request. KeyAlgorithm,                                     Is.EqualTo("ecdsa-p256"));
                Assert.That(request. Subject?.CommonName,                              Is.EqualTo("CS001-meter"));
                Assert.That(request. Subject?.CountryName,                             Is.EqualTo("DE"));
                Assert.That(request. SubjectAltNames?.DNSNames,                        Is.EqualTo(new[] { "cs001.cpo.example" }));
                Assert.That(request. SubjectAltNames?.IPAddresses,                     Is.EqualTo(new[] { "192.0.2.1", "2001:db8::1" }));
                Assert.That(request. Replaces,                                         Is.Not.Null);
                Assert.That(request. HashRootCertificate,                              Is.Not.Null);
                Assert.That(request. Extensions.Count(),                               Is.EqualTo(2));

                var modbus = request.Extension(CertificateEnrollment.ModbusTLS);

                Assert.That(modbus,                                                    Is.Not.Null);
                Assert.That(modbus!.Critical,                                          Is.True);
                Assert.That(modbus. Text("role"),                                      Is.EqualTo("ReadOnlySunSpec"));
                Assert.That(modbus. Integers("evses"),                                 Is.EqualTo(new Int64[] { 1, 2 }));
                Assert.That(modbus. Properties["@context"],                            Is.Null);
                Assert.That(modbus. Properties["critical"],                            Is.Null);

                Assert.That(request.Extension("https://example.org/context/whatever")?.Critical,  Is.False);

            });

            var json = request!.ToJSON();

            Assert.That(JToken.DeepEquals(json, JObject.Parse(Everything)), Is.True, json.ToString());

            Assert.That(EnrollCertificateRequest.TryParse    (json,                                       requestId, destination, NetworkPath.Empty, out var fromJSON, out var jsonError), Is.True, jsonError);
            Assert.That(EnrollCertificateRequest.TryParseCBOR(CBORValue.Parse(request.ToCBOR().ToByteArray()), requestId, destination, NetworkPath.Empty, out var fromCBOR, out var cborError), Is.True, cborError);

            Assert.Multiple(() => {
                // What the message carries; a parsed request has a timestamp and
                // an event tracking id of its own.
                Assert.That(JToken.DeepEquals(fromJSON!.ToJSON(), json), Is.True, fromJSON.ToJSON().ToString());
                Assert.That(JToken.DeepEquals(fromCBOR!.ToJSON(), json), Is.True, fromCBOR.ToJSON().ToString());
            });

        }

        #endregion

        #region TheLeastIsRequestIdAndCertificateType()

        /// <summary>
        /// A request id and a certificate type are all a request needs: nothing else
        /// is written for it.
        /// </summary>
        [Test]
        public void TheLeastIsRequestIdAndCertificateType()
        {

            var request = new EnrollCertificateRequest(destination, 1, CertificateSigningUse.Parse(CertificateEnrollment.SSHKey));

            Assert.That(JToken.DeepEquals(request.ToJSON(), JObject.Parse("""{ "requestId": 1, "certificateType": "SSHKey" }""")), Is.True, request.ToJSON().ToString());

        }

        #endregion

        #region WhatIsNotAllowed_IsRefused(JSON)

        /// <summary>
        /// A request without what it must have, or with a value its parser cannot
        /// read, is refused - as JSON and as CBOR.
        /// </summary>
        [TestCase("""{ "certificateType": "SSHKey" }""",                                                                     TestName = "without a requestId")]
        [TestCase("""{ "requestId": 1 }""",                                                                                  TestName = "without a certificateType")]
        [TestCase("""{ "requestId": 1, "certificateType": "SSHKey", "keyAlgorithm": "" }""",                                 TestName = "an empty keyAlgorithm")]
        [TestCase("""{ "requestId": 1, "certificateType": "SSHKey", "keyAlgorithm": "123456789012345678901234567890123456789012345678901" }""", TestName = "a keyAlgorithm of 51 characters")]
        [TestCase("""{ "requestId": 1, "certificateType": "SSHKey", "keyAlgorithm": 7 }""",                                  TestName = "a keyAlgorithm that is no text")]
        [TestCase("""{ "requestId": 1, "certificateType": "SSHKey", "subject": { "countryName": "Germany" } }""",            TestName = "a countryName of more than two letters")]
        [TestCase("""{ "requestId": 1, "certificateType": "SSHKey", "subject": { "commonName": 7 } }""",                     TestName = "a commonName that is no text")]
        [TestCase("""{ "requestId": 1, "certificateType": "SSHKey", "subjectAltNames": { "ipAddresses": [ "cs001" ] } }""",  TestName = "an IP address that is none")]
        [TestCase("""{ "requestId": 1, "certificateType": "SSHKey", "subjectAltNames": { "dnsNames": [ "a b" ] } }""",       TestName = "a DNS name that is none")]
        [TestCase("""{ "requestId": 1, "certificateType": "SSHKey", "extensions": {} }""",                                   TestName = "extensions that are no array")]
        [TestCase("""{ "requestId": 1, "certificateType": "SSHKey", "extensions": [ "ssh" ] }""",                            TestName = "an extension that is no object")]
        [TestCase("""{ "requestId": 1, "certificateType": "SSHKey", "extensions": [ { "purpose": "Station" } ] }""",         TestName = "an extension without @context")]
        [TestCase("""{ "requestId": 1, "certificateType": "SSHKey", "extensions": [ { "@context": "https://open.charging.cloud/context/pki/ssh", "critical": "yes" } ] }""", TestName = "a critical that is no boolean")]
        public void WhatIsNotAllowed_IsRefused(String JSON)
        {

            var json = JObject.Parse(JSON);

            Assert.Multiple(() => {

                Assert.That(EnrollCertificateRequest.TryParse(json, requestId, destination, NetworkPath.Empty, out var request, out var errorResponse),  Is.False);
                Assert.That(request,                                                                                                                     Is.Null);
                Assert.That(errorResponse,                                                                                                               Is.Not.Null.And.Not.Empty);

                Assert.That(EnrollCertificateRequest.TryParseCBOR(CBORJSON.ToCBOR(json), requestId, destination, NetworkPath.Empty, out var fromCBOR, out var cborError),  Is.False);
                Assert.That(fromCBOR,                                                                                                                                       Is.Null);
                Assert.That(cborError,                                                                                                                                      Is.Not.Null.And.Not.Empty);

            });

        }

        #endregion

        #region TheResponseCarriesTheIdentityId()

        /// <summary>
        /// The identity a node made the key for goes back with the response, as JSON
        /// and as CBOR.
        /// </summary>
        [Test]
        public void TheResponseCarriesTheIdentityId()
        {

            var request  = new EnrollCertificateRequest(destination, 1, CertificateSigningUse.Parse(CertificateEnrollment.ModbusTLSClientCertificate));
            var response = new EnrollCertificateResponse(request, GenericStatus.Accepted, IdentityId: "3f2a9c1d0b7e6a55");
            var json     = response.ToJSON();

            Assert.That(json["identityId"]?.Value<String>(), Is.EqualTo("3f2a9c1d0b7e6a55"));

            Assert.That(EnrollCertificateResponse.TryParse    (request, json,                                                 destination, NetworkPath.Empty, out var fromJSON, out var jsonError), Is.True, jsonError);
            Assert.That(EnrollCertificateResponse.TryParseCBOR(request, CBORValue.Parse(response.ToCBOR().ToByteArray()), destination, NetworkPath.Empty, out var fromCBOR, out var cborError), Is.True, cborError);

            Assert.Multiple(() => {
                Assert.That(fromJSON!.IdentityId,  Is.EqualTo("3f2a9c1d0b7e6a55"));
                Assert.That(fromJSON. Status,      Is.EqualTo(GenericStatus.Accepted));
                Assert.That(fromCBOR!.IdentityId,  Is.EqualTo("3f2a9c1d0b7e6a55"));
            });

        }

        #endregion

        #region TheNewCertificateTypesAreKnown()

        /// <summary>
        /// Every certificate type of the white paper is a CertificateSigningUse,
        /// read back as itself.
        /// </summary>
        [Test]
        public void TheNewCertificateTypesAreKnown()
        {

            foreach (var type in CertificateEnrollment.CertificateTypes)
            {
                Assert.That(CertificateSigningUse.TryParse(type, out var use), Is.True, type);
                Assert.That(use.ToString(),                                     Is.EqualTo(type));
            }

            Assert.Multiple(() => {
                Assert.That(CertificateEnrollment.IsSSHKey(CertificateEnrollment.SSHKey),                      Is.True);
                Assert.That(CertificateEnrollment.IsSSHKey(CertificateEnrollment.LogUploadSSHKey),             Is.True);
                Assert.That(CertificateEnrollment.IsSSHKey(CertificateEnrollment.FirmwareDownloadSSHKey),      Is.True);
                Assert.That(CertificateEnrollment.IsSSHKey(CertificateEnrollment.LogUploadClientCertificate),  Is.False);
                Assert.That(CertificateEnrollment.IsSSHKey(CertificateEnrollment.ChargingStationCertificate),  Is.False);
            });

        }

        #endregion


        #region CSMS_EnrollCertificate_Test()

        /// <summary>
        /// EnrollCertificate from the CSMS to a charging station that makes keys: the
        /// request arrives as it was sent, extensions and all, and the station's
        /// Accepted comes back with the identity it made the key for.
        /// </summary>
        [Test]
        public async Task CSMS_EnrollCertificate_Test()
        {

            Assert.That(testCSMS1,         Is.Not.Null);
            Assert.That(chargingStation1,  Is.Not.Null);

            var received = new List<EnrollCertificateRequest>();

            chargingStation1!.EnrollCertificateProcessor = (timestamp, sender, connection, request, ct) => {

                received.Add(request);

                return Task.FromResult(
                           new EnrollCertificateResponse(
                               request,
                               GenericStatus.Accepted,
                               IdentityId: "3f2a9c1d0b7e6a55"
                           )
                       );

            };

            try
            {

                var response = await testCSMS1!.EnrollCertificate(
                                         Destination:                 SourceRouting.To(chargingStation1.Id),
                                         EnrollCertificateRequestId:  4711,
                                         CertificateType:             CertificateSigningUse.Parse(CertificateEnrollment.ModbusTLSClientCertificate),
                                         KeyAlgorithm:                "ecdsa-p256",
                                         Subject:                     new CertificateSubject(CommonName: "CS001-meter"),
                                         Extensions:                  [
                                                                          new EnrollmentExtension(
                                                                              CertificateEnrollment.ModbusTLS,
                                                                              JObject.Parse("""{ "role": "ReadOnlySunSpec", "evses": [ 1 ] }"""),
                                                                              Critical: true
                                                                          )
                                                                      ]
                                     );

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                           Is.EqualTo(GenericStatus.Accepted));
                    Assert.That(response.IdentityId,                                       Is.EqualTo("3f2a9c1d0b7e6a55"));

                    Assert.That(received,                                                  Has.Count.EqualTo(1));
                    Assert.That(received.First().EnrollCertificateRequestId,               Is.EqualTo(4711));
                    Assert.That(received.First().CertificateType.ToString(),               Is.EqualTo(CertificateEnrollment.ModbusTLSClientCertificate));
                    Assert.That(received.First().KeyAlgorithm,                             Is.EqualTo("ecdsa-p256"));
                    Assert.That(received.First().Subject?.CommonName,                      Is.EqualTo("CS001-meter"));
                    Assert.That(received.First().Extension(CertificateEnrollment.ModbusTLS)?.Critical,       Is.True);
                    Assert.That(received.First().Extension(CertificateEnrollment.ModbusTLS)?.Text("role"),   Is.EqualTo("ReadOnlySunSpec"));
                    Assert.That(received.First().DestinationId,                            Is.EqualTo(chargingStation1.Id));

                });

            }
            finally
            {
                chargingStation1.EnrollCertificateProcessor = null;
            }

        }

        #endregion

        #region CSMS_EnrollCertificate_WithoutKeys_Test()

        /// <summary>
        /// A charging station with nothing that makes keys answers Rejected, with the
        /// reason code UnknownCertificateType.
        /// </summary>
        [Test]
        public async Task CSMS_EnrollCertificate_WithoutKeys_Test()
        {

            Assert.That(testCSMS1,         Is.Not.Null);
            Assert.That(chargingStation1,  Is.Not.Null);

            var response = await testCSMS1!.EnrollCertificate(
                                     Destination:                 SourceRouting.To(chargingStation1!.Id),
                                     EnrollCertificateRequestId:  4712,
                                     CertificateType:             CertificateSigningUse.Parse(CertificateEnrollment.SSHKey)
                                 );

            Assert.Multiple(() => {
                Assert.That(response.Result.ResultCode,          Is.EqualTo(ResultCode.OK));
                Assert.That(response.Status,                     Is.EqualTo(GenericStatus.Rejected));
                Assert.That(response.StatusInfo?.ReasonCode,     Is.EqualTo(CertificateEnrollment.UnknownCertificateType));
                Assert.That(response.IdentityId,                 Is.Null);
            });

        }

        #endregion

    }

}
