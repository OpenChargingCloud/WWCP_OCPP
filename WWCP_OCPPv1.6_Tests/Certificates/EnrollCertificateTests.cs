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

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv1_6.CP;
using cloud.charging.open.protocols.OCPPv1_6.CS;
using cloud.charging.open.protocols.OCPPv1_6.tests.ChargePoint;
using cloud.charging.open.protocols.OCPPv1_6.tests.DataTypes;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.tests.Certificates
{

    /// <summary>
    /// EnrollCertificate over OCPP 1.6 (white paper "Certificate Enrollment over
    /// OCPP", section 7.1): the native message, and the optional requestId and
    /// certificateType of SignCertificate and CertificateSigned that the key's
    /// signing request and its certificate carry.
    /// </summary>
    [TestFixture]
    public class EnrollCertificateTests : AChargePointTests
    {

        #region Data

        private static readonly Request_Id     requestId    = Request_Id.Parse("1");
        private static readonly SourceRouting  destination  = SourceRouting.To(NetworkingNode_Id.Parse("cp001"));

        private const String Everything = """
            {
                "requestId":        4711,
                "certificateType":  "LogUploadClientCertificate",
                "keyAlgorithm":     "ed25519",
                "subject":          { "commonName": "CP001-logs" },
                "subjectAltNames":  { "dnsNames": [ "cp001.cpo.example" ] },
                "replaces":         { "hashAlgorithm": "SHA256", "issuerNameHash": "AA", "issuerKeyHash": "BB", "serialNumber": "01" },
                "extensions": [
                    { "@context": "https://open.charging.cloud/context/pki/file-server", "critical": true, "hosts": [ "logs.cpo.example" ] }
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
                Assert.That(request!.EnrollCertificateRequestId,                                Is.EqualTo(4711));
                Assert.That(request. CertificateType,                                           Is.EqualTo(CertificateEnrollment.LogUploadClientCertificate));
                Assert.That(request. KeyAlgorithm,                                              Is.EqualTo("ed25519"));
                Assert.That(request. Subject?.CommonName,                                       Is.EqualTo("CP001-logs"));
                Assert.That(request. Extension(CertificateEnrollment.FileServer)?.Texts("hosts"),  Is.EqualTo(new[] { "logs.cpo.example" }));
            });

            var json = request!.ToJSON();

            Assert.That(JToken.DeepEquals(json, JObject.Parse(Everything)), Is.True, json.ToString());

            Assert.That(EnrollCertificateRequest.TryParseCBOR(CBORValue.Parse(request.ToCBOR().ToByteArray()), requestId, destination, NetworkPath.Empty, out var fromCBOR, out var cborError), Is.True, cborError);
            Assert.That(JToken.DeepEquals(fromCBOR!.ToJSON(), request.ToJSON()), Is.True, fromCBOR.ToJSON().ToString());

        }

        #endregion

        #region WhatIsNotAllowed_IsRefused(JSON)

        /// <summary>
        /// A request without what it must have, or with a value its parser cannot read, is refused.
        /// </summary>
        [TestCase("""{ "certificateType": "SSHKey" }""",                                                             TestName = "without a requestId")]
        [TestCase("""{ "requestId": 1 }""",                                                                          TestName = "without a certificateType")]
        [TestCase("""{ "requestId": 1, "certificateType": "" }""",                                                   TestName = "an empty certificateType")]
        [TestCase("""{ "requestId": 1, "certificateType": "123456789012345678901234567890123456789012345678901" }""",  TestName = "a certificateType of 51 characters")]
        [TestCase("""{ "requestId": 1, "certificateType": "SSHKey", "extensions": [ { "critical": true } ] }""",     TestName = "an extension without @context")]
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

        #region SignCertificate_CarriesRequestIdAndCertificateType()

        /// <summary>
        /// The signing request of an enrolled key names the EnrollCertificate request
        /// and the certificate type, as JSON and as CBOR; without them it is what
        /// SignCertificate always was.
        /// </summary>
        [Test]
        public void SignCertificate_CarriesRequestIdAndCertificateType()
        {

            var request = new SignCertificateRequest(destination, "csr1", SignCertificateRequestId: 4711, CertificateType: CertificateEnrollment.ModbusTLSClientCertificate);
            var json    = request.ToJSON();

            Assert.Multiple(() => {
                Assert.That(json["requestId"]?.      Value<Int32>(),   Is.EqualTo(4711));
                Assert.That(json["certificateType"]?.Value<String>(),  Is.EqualTo(CertificateEnrollment.ModbusTLSClientCertificate));
            });

            Assert.That(SignCertificateRequest.TryParse    (json,                                                requestId, destination, NetworkPath.Empty, out var fromJSON, out var jsonError), Is.True, jsonError);
            Assert.That(SignCertificateRequest.TryParseCBOR(CBORValue.Parse(request.ToCBOR().ToByteArray()), requestId, destination, NetworkPath.Empty, out var fromCBOR, out var cborError), Is.True, cborError);

            Assert.Multiple(() => {
                Assert.That(fromJSON!.SignCertificateRequestId,  Is.EqualTo(4711));
                Assert.That(fromJSON. CertificateType,           Is.EqualTo(CertificateEnrollment.ModbusTLSClientCertificate));
                Assert.That(JToken.DeepEquals(fromCBOR!.ToJSON(), request.ToJSON()), Is.True, fromCBOR.ToJSON().ToString());
                Assert.That(fromJSON, Is.Not.EqualTo(new SignCertificateRequest(destination, "csr1")));
            });

            var plain = new SignCertificateRequest(destination, "csr1").ToJSON();

            Assert.Multiple(() => {
                Assert.That(plain["requestId"],        Is.Null);
                Assert.That(plain["certificateType"],  Is.Null);
            });

        }

        #endregion

        #region CertificateSigned_CarriesRequestIdAndCertificateType()

        /// <summary>
        /// The certificate of an enrolled key names the EnrollCertificate request and
        /// the certificate type, as JSON and as CBOR.
        /// </summary>
        [Test]
        public void CertificateSigned_CarriesRequestIdAndCertificateType()
        {

            var sample = JObject.Parse(MessageSamples.FromTheSchemas["CertificateSignedRequest"]);
            sample["requestId"]       = 4711;
            sample["certificateType"] = CertificateEnrollment.ModbusTLSClientCertificate;

            Assert.That(CertificateSignedRequest.TryParse(sample, requestId, destination, NetworkPath.Empty, out var request, out var errorResponse), Is.True, errorResponse);

            Assert.Multiple(() => {
                Assert.That(request!.SignCertificateRequestId,  Is.EqualTo(4711));
                Assert.That(request. CertificateType,           Is.EqualTo(CertificateEnrollment.ModbusTLSClientCertificate));
                Assert.That(request. ToJSON()["requestId"]?.Value<Int32>(),          Is.EqualTo(4711));
                Assert.That(request. ToJSON()["certificateType"]?.Value<String>(),   Is.EqualTo(CertificateEnrollment.ModbusTLSClientCertificate));
            });

            Assert.That(CertificateSignedRequest.TryParseCBOR(CBORValue.Parse(request!.ToCBOR().ToByteArray()), requestId, destination, NetworkPath.Empty, out var fromCBOR, out var cborError), Is.True, cborError);
            Assert.That(JToken.DeepEquals(fromCBOR!.ToJSON(), request.ToJSON()), Is.True, fromCBOR.ToJSON().ToString());

        }

        #endregion


        #region CentralSystem_EnrollCertificate_Test()

        /// <summary>
        /// EnrollCertificate from the central system to a charge point that makes keys:
        /// the request arrives as it was sent, and the Accepted comes back with the
        /// identity the key was made for.
        /// </summary>
        [Test]
        public async Task CentralSystem_EnrollCertificate_Test()
        {

            Assert.That(testCentralSystem01,  Is.Not.Null);
            Assert.That(chargePoint1,         Is.Not.Null);

            var received = new List<EnrollCertificateRequest>();

            chargePoint1!.EnrollCertificateProcessor = (timestamp, sender, connection, request, ct) => {

                received.Add(request);

                return Task.FromResult(
                           new EnrollCertificateResponse(
                               request,
                               GenericStatus.Accepted,
                               IdentityId: "sftp:logs:cp001"
                           )
                       );

            };

            try
            {

                var response = await testCentralSystem01!.EnrollCertificate(
                                         Destination:                 SourceRouting.To(chargePoint1.Id),
                                         EnrollCertificateRequestId:  4711,
                                         CertificateType:             CertificateEnrollment.LogUploadSSHKey,
                                         KeyAlgorithm:                "ed25519",
                                         Extensions:                  [
                                                                          new EnrollmentExtension(
                                                                              CertificateEnrollment.FileServer,
                                                                              JObject.Parse("""{ "peer": "logs", "login": "cp001" }"""),
                                                                              Critical: true
                                                                          )
                                                                      ]
                                     );

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                                    Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                                               Is.EqualTo(GenericStatus.Accepted));
                    Assert.That(response.IdentityId,                                                           Is.EqualTo("sftp:logs:cp001"));

                    Assert.That(received,                                                                      Has.Count.EqualTo(1));
                    Assert.That(received.First().CertificateType,                                              Is.EqualTo(CertificateEnrollment.LogUploadSSHKey));
                    Assert.That(received.First().Extension(CertificateEnrollment.FileServer)?.Text("login"),   Is.EqualTo("cp001"));

                });

            }
            finally
            {
                chargePoint1.EnrollCertificateProcessor = null;
            }

        }

        #endregion

        #region CentralSystem_EnrollCertificate_WithoutKeys_Test()

        /// <summary>
        /// A charge point with nothing that makes keys answers Rejected, with the
        /// reason code UnknownCertificateType.
        /// </summary>
        [Test]
        public async Task CentralSystem_EnrollCertificate_WithoutKeys_Test()
        {

            Assert.That(testCentralSystem01,  Is.Not.Null);
            Assert.That(chargePoint1,         Is.Not.Null);

            var response = await testCentralSystem01!.EnrollCertificate(
                                     Destination:                 SourceRouting.To(chargePoint1!.Id),
                                     EnrollCertificateRequestId:  4712,
                                     CertificateType:             CertificateEnrollment.SSHKey
                                 );

            Assert.Multiple(() => {
                Assert.That(response.Result.ResultCode,       Is.EqualTo(ResultCode.OK));
                Assert.That(response.Status,                  Is.EqualTo(GenericStatus.Rejected));
                Assert.That(response.StatusInfo?.ReasonCode,  Is.EqualTo(CertificateEnrollment.UnknownCertificateType));
            });

        }

        #endregion

    }

}
