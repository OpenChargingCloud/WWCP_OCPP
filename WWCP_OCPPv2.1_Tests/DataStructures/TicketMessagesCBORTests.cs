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

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.DataStructures
{

    /// <summary>
    /// The charging ticket messages (white paper "Charging Tickets", section 10), written
    /// as CBOR and read back from its bytes as the same - and refused when a
    /// mandatory key is not there. The status list is a byte string, not a text.
    /// </summary>
    [TestFixture]
    public class TicketMessagesCBORTests
    {

        #region Data

        private const String EMSP   = "DE*GDF";
        private const String KeyId  = "3f1e2d4c5b6a79881726354453627180f9e8d7c6b5a4938271605f4e3d2c1b0a";
        private const String PEM    = "-----BEGIN CERTIFICATE-----\nMIIBszCCAVmgAwIBAgIUGD\n-----END CERTIFICATE-----";

        // Bytes as a COSE_Sign begins (tag 98), with a zero and an 0xFF among them.
        private static readonly Byte[]             Status       = [ 0xD8, 0x62, 0x84, 0x40, 0xA0, 0x00, 0xFF, 0x58, 0x20, 0x01 ];

        private static readonly SourceRouting      destination  = SourceRouting.To(NetworkingNode_Id.Parse("cs001"));
        private static readonly Request_Id         requestId    = Request_Id.Parse("1234");

        private static CustomData Custom()
            => CustomData.Parse(JObject.Parse("""{ "vendorId": "GraphDefined", "count": 3, "on": true }"""));

        private static Signature[] Signatures()
            => [
                   new Signature(
                       [ 0x01, 0x02, 0x03, 0x04 ],
                       [ 0x05, 0x06, 0x07, 0x08, 0x09 ],
                       Name:       "ahzf",
                       Timestamp:  new DateTimeOffset(2026, 11, 12, 10, 30, 0, TimeSpan.Zero)
                   )
               ];

        private static StatusInfo Info()
            => new ("NoError", "All fine", Custom());

        private static TicketIssuer[] Issuers()
            => [
                   new TicketIssuer("ML-DSA-44-Ed25519", KeyId, PEM),
                   new TicketIssuer("ES256",             "0a1b2c3d4e5f60718293a4b5c6d7e8f90a1b2c3d4e5f60718293a4b5c6d7e8f9", PEM)
               ];

        private static CBORValue Read(CBORValue CBOR)
            => CBORValue.Parse(CBOR.ToByteArray());

        private static void AreTheSame(JObject Again, JObject Original)
            => Assert.That(JToken.DeepEquals(Again, Original), Is.True,
                           $"{Again.ToString(Newtonsoft.Json.Formatting.None)}{Environment.NewLine}{Original.ToString(Newtonsoft.Json.Formatting.None)}");

        #endregion


        #region TicketIssuer

        [Test]
        public void TicketIssuer_AsCBOR()
        {

            var issuer = Issuers()[0];

            Assert.That(TicketIssuer.TryParseCBOR(Read(issuer.ToCBOR()), out var again, out var errorResponse), Is.True, errorResponse);
            Assert.That(again, Is.EqualTo(issuer));
            Assert.That(again!.GetHashCode(), Is.EqualTo(issuer.GetHashCode()));

        }

        [Test]
        public void TicketIssuer_WithoutItsKeyId_IsRefused()
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("algorithm", CBORValue.FromText("ES256")),
                           ("pem",       CBORValue.FromText(PEM))
                       );

            Assert.That(TicketIssuer.TryParseCBOR(Read(cbor), out var issuer, out var errorResponse), Is.False);
            Assert.That(issuer,        Is.Null);
            Assert.That(errorResponse, Does.Contain("kid"));

        }

        #endregion

        #region SetTicketIssuers

        private static OCPPv2_1.CSMS.SetTicketIssuersRequest SetTicketIssuersRequest()
            => new (destination, EMSP, Issuers(), Signatures: Signatures(), CustomData: Custom(), RequestId: requestId);

        [Test]
        public void SetTicketIssuersRequest_AsCBOR()
        {

            var request = SetTicketIssuersRequest();

            Assert.That(OCPPv2_1.CSMS.SetTicketIssuersRequest.TryParseCBOR(Read(request.ToCBOR()), requestId, destination, NetworkPath.Empty, out var again, out var errorResponse), Is.True, errorResponse);

            AreTheSame(again!.ToJSON(), request.ToJSON());

            Assert.That(again.EMSP,    Is.EqualTo(EMSP));
            Assert.That(again.Issuers, Is.EqualTo(Issuers()));

        }

        /// <summary>
        /// No issuers at all are written as an empty array, and read as none: the
        /// station no longer believes the tickets of this EMSP.
        /// </summary>
        [Test]
        public void SetTicketIssuersRequest_WithNoIssuers_IsAnEmptyArray()
        {

            var request = new OCPPv2_1.CSMS.SetTicketIssuersRequest(destination, EMSP, [], RequestId: requestId);
            var cbor    = Read(request.ToCBOR());

            Assert.That(cbor.TryGetValue(CBORValue.FromText("issuers"), out var issuers), Is.True);
            Assert.That(issuers.Kind,             Is.EqualTo(CBORValueKind.Array));
            Assert.That(issuers.AsArray().Count,  Is.EqualTo(0));

            Assert.That(OCPPv2_1.CSMS.SetTicketIssuersRequest.TryParseCBOR(cbor, requestId, destination, NetworkPath.Empty, out var again, out var errorResponse), Is.True, errorResponse);
            Assert.That(again!.Issuers, Is.Empty);

        }

        [Test]
        public void SetTicketIssuersRequest_WithoutItsIssuers_IsRefused()
        {

            var cbor = OCPPCBORExtensions.Map(("emsp", CBORValue.FromText(EMSP)));

            Assert.That(OCPPv2_1.CSMS.SetTicketIssuersRequest.TryParseCBOR(Read(cbor), requestId, destination, NetworkPath.Empty, out var request, out var errorResponse), Is.False);
            Assert.That(request,       Is.Null);
            Assert.That(errorResponse, Is.Not.Null);

        }

        [Test]
        public void SetTicketIssuersRequest_WithoutItsEMSP_IsRefused()
        {

            var cbor = OCPPCBORExtensions.Map(("issuers", CBORValue.FromArray(Issuers().Select(issuer => issuer.ToCBOR()))));

            Assert.That(OCPPv2_1.CSMS.SetTicketIssuersRequest.TryParseCBOR(Read(cbor), requestId, destination, NetworkPath.Empty, out var request, out var errorResponse), Is.False);
            Assert.That(request,       Is.Null);
            Assert.That(errorResponse, Is.Not.Null);

        }

        [Test]
        public void SetTicketIssuersResponse_AsCBOR()
        {

            var response = new OCPPv2_1.CS.SetTicketIssuersResponse(SetTicketIssuersRequest(), GenericStatus.Accepted, Info(), Signatures: Signatures(), CustomData: Custom());

            Assert.That(OCPPv2_1.CS.SetTicketIssuersResponse.TryParseCBOR(SetTicketIssuersRequest(), Read(response.ToCBOR()), destination, NetworkPath.Empty, out var again, out var errorResponse), Is.True, errorResponse);

            AreTheSame(again!.ToJSON(), response.ToJSON());

            Assert.That(again.Status,                 Is.EqualTo(GenericStatus.Accepted));
            Assert.That(again.StatusInfo?.ReasonCode, Is.EqualTo("NoError"));

        }

        [Test]
        public void SetTicketIssuersResponse_WithoutItsStatus_IsRefused()
        {

            var cbor = OCPPCBORExtensions.Map(("statusInfo", Info().ToCBOR()));

            Assert.That(OCPPv2_1.CS.SetTicketIssuersResponse.TryParseCBOR(SetTicketIssuersRequest(), Read(cbor), destination, NetworkPath.Empty, out var response, out var errorResponse), Is.False);
            Assert.That(response,      Is.Null);
            Assert.That(errorResponse, Is.Not.Null);

        }

        #endregion

        #region SetTicketStatus

        private static OCPPv2_1.CSMS.SetTicketStatusRequest SetTicketStatusRequest()
            => new (destination, EMSP, Status, Signatures: Signatures(), CustomData: Custom(), RequestId: requestId);

        [Test]
        public void SetTicketStatusRequest_AsCBOR()
        {

            var request = SetTicketStatusRequest();

            Assert.That(OCPPv2_1.CSMS.SetTicketStatusRequest.TryParseCBOR(Read(request.ToCBOR()), requestId, destination, NetworkPath.Empty, out var again, out var errorResponse), Is.True, errorResponse);

            AreTheSame(again!.ToJSON(), request.ToJSON());

            Assert.That(again.EMSP,   Is.EqualTo(EMSP));
            Assert.That(again.Status, Is.EqualTo(Status));

        }

        /// <summary>
        /// The status list is written as a CBOR byte string (major type 2), not as
        /// Base64 text, and read back byte for byte.
        /// </summary>
        [Test]
        public void SetTicketStatusRequest_TheStatusIsAByteString()
        {

            var cbor = Read(SetTicketStatusRequest().ToCBOR());

            Assert.That(cbor.TryGetValue(CBORValue.FromText("status"), out var status), Is.True);
            Assert.That(status.Kind,      Is.EqualTo(CBORValueKind.ByteString));
            Assert.That(status.AsBytes(), Is.EqualTo(Status));

            Assert.That(OCPPv2_1.CSMS.SetTicketStatusRequest.TryParseCBOR(cbor, requestId, destination, NetworkPath.Empty, out var again, out var errorResponse), Is.True, errorResponse);
            Assert.That(again!.Status.SequenceEqual(Status), Is.True);

        }

        /// <summary>
        /// A status list as text - Base64, as JSON has it - is no status list in CBOR.
        /// </summary>
        [Test]
        public void SetTicketStatusRequest_WithItsStatusAsText_IsRefused()
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("emsp",   CBORValue.FromText(EMSP)),
                           ("status", CBORValue.FromText(Convert.ToBase64String(Status)))
                       );

            Assert.That(OCPPv2_1.CSMS.SetTicketStatusRequest.TryParseCBOR(Read(cbor), requestId, destination, NetworkPath.Empty, out var request, out var errorResponse), Is.False);
            Assert.That(request,       Is.Null);
            Assert.That(errorResponse, Is.Not.Null);

        }

        [Test]
        public void SetTicketStatusRequest_WithoutItsStatus_IsRefused()
        {

            var cbor = OCPPCBORExtensions.Map(("emsp", CBORValue.FromText(EMSP)));

            Assert.That(OCPPv2_1.CSMS.SetTicketStatusRequest.TryParseCBOR(Read(cbor), requestId, destination, NetworkPath.Empty, out var request, out var errorResponse), Is.False);
            Assert.That(request,       Is.Null);
            Assert.That(errorResponse, Is.Not.Null);

        }

        [Test]
        public void SetTicketStatusResponse_AsCBOR()
        {

            var response = new OCPPv2_1.CS.SetTicketStatusResponse(SetTicketStatusRequest(), GenericStatus.Rejected, Info(), Signatures: Signatures(), CustomData: Custom());

            Assert.That(OCPPv2_1.CS.SetTicketStatusResponse.TryParseCBOR(SetTicketStatusRequest(), Read(response.ToCBOR()), destination, NetworkPath.Empty, out var again, out var errorResponse), Is.True, errorResponse);

            AreTheSame(again!.ToJSON(), response.ToJSON());

            Assert.That(again.Status, Is.EqualTo(GenericStatus.Rejected));

        }

        [Test]
        public void SetTicketStatusResponse_WithoutItsStatus_IsRefused()
        {

            var cbor = OCPPCBORExtensions.Map(("statusInfo", Info().ToCBOR()));

            Assert.That(OCPPv2_1.CS.SetTicketStatusResponse.TryParseCBOR(SetTicketStatusRequest(), Read(cbor), destination, NetworkPath.Empty, out var response, out var errorResponse), Is.False);
            Assert.That(response,      Is.Null);
            Assert.That(errorResponse, Is.Not.Null);

        }

        #endregion

    }

}
