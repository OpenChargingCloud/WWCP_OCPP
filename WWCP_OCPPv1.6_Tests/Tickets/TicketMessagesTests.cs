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
using cloud.charging.open.protocols.OCPPv1_6.CP;
using cloud.charging.open.protocols.OCPPv1_6.CS;
using cloud.charging.open.protocols.OCPPv1_6.tests.ChargePoint;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.tests.Tickets
{

    /// <summary>
    /// The messages of the white paper "Charging Tickets" (section 10) for a charge point that
    /// checks charging tickets offline, as messages of their own in OCPP 1.6: SetTicketIssuers
    /// and SetTicketStatus from a central system to a charge point - as JSON, and over a connection.
    /// </summary>
    [TestFixture]
    public class TicketMessagesTests : AChargePointTests
    {

        #region Data

        private const String EMSP   = "DE*GDF";
        private const String KeyId  = "3f1e2d4c5b6a79881726354453627180f9e8d7c6b5a4938271605f4e3d2c1b0a";
        private const String PEM    = "-----BEGIN CERTIFICATE-----\nMIIBszCCAVmgAwIBAgIUGD\n-----END CERTIFICATE-----";

        // Bytes as a COSE_Sign begins (tag 98), with a zero and an 0xFF among them.
        private static readonly Byte[]       Status     = [ 0xD8, 0x62, 0x84, 0x40, 0xA0, 0x00, 0xFF, 0x58, 0x20, 0x01 ];

        private static readonly NetworkPath  Path       = NetworkPath.From(NetworkingNode_Id.Parse("cs"));
        private static readonly Request_Id   RequestId  = Request_Id.Parse("1");

        private static TicketIssuer[] Issuers()
            => [
                   new TicketIssuer("ML-DSA-44-Ed25519", KeyId, PEM),
                   new TicketIssuer("ES256",             "0a1b2c3d4e5f60718293a4b5c6d7e8f90a1b2c3d4e5f60718293a4b5c6d7e8f9", PEM)
               ];

        #endregion


        #region TheRequestsAndResponsesGoThroughJSONUnchanged()

        /// <summary>
        /// Both requests and their responses, written as JSON and read again, are what they were; the
        /// status list is Base64; no issuers at all are written as an empty list, and read as one; a
        /// request without what it must have is refused.
        /// </summary>
        [Test]
        public void TheRequestsAndResponsesGoThroughJSONUnchanged()
        {

            var to                = SourceRouting.To(NetworkingNode_Id.Parse("cp001"));

            var setTicketIssuers  = new SetTicketIssuersRequest(to, EMSP, Issuers());
            var noLonger          = new SetTicketIssuersRequest(to, EMSP, []);
            var setTicketStatus   = new SetTicketStatusRequest (to, EMSP, Status);

            Assert.Multiple(() => {

                Assert.That(SetTicketIssuersRequest.Parse(setTicketIssuers.ToJSON(), RequestId, to, Path).ToJSON().ToString(), Is.EqualTo(setTicketIssuers.ToJSON().ToString()));
                Assert.That(SetTicketIssuersRequest.Parse(noLonger.        ToJSON(), RequestId, to, Path).ToJSON().ToString(), Is.EqualTo(noLonger.ToJSON().ToString()));
                Assert.That(SetTicketStatusRequest. Parse(setTicketStatus. ToJSON(), RequestId, to, Path).ToJSON().ToString(), Is.EqualTo(setTicketStatus.ToJSON().ToString()));

                Assert.That(SetTicketIssuersRequest.Parse(setTicketIssuers.ToJSON(), RequestId, to, Path).Issuers, Is.EqualTo(Issuers()));
                Assert.That(SetTicketStatusRequest. Parse(setTicketStatus. ToJSON(), RequestId, to, Path).Status,  Is.EqualTo(Status));

                Assert.That(noLonger.ToJSON().ToString(Newtonsoft.Json.Formatting.None),
                            Is.EqualTo("""{"emsp":"DE*GDF","issuers":[]}"""));

                Assert.That(setTicketIssuers.ToJSON()["issuers"]![0]!.ToString(Newtonsoft.Json.Formatting.None),
                            Is.EqualTo(new JObject(new JProperty("algorithm", "ML-DSA-44-Ed25519"),
                                                   new JProperty("kid",       KeyId),
                                                   new JProperty("pem",       PEM)).ToString(Newtonsoft.Json.Formatting.None)));

                Assert.That(setTicketStatus.ToJSON().ToString(Newtonsoft.Json.Formatting.None),
                            Is.EqualTo($$"""{"emsp":"DE*GDF","status":"{{Convert.ToBase64String(Status)}}"}"""));

                Assert.That(SetTicketIssuersRequest.TryParse(JObject.Parse("""{ "emsp": "DE*GDF" }"""),
                                                             RequestId, to, Path, out _, out var noIssuers), Is.False);
                Assert.That(noIssuers, Does.Contain("issuers"));

                Assert.That(SetTicketIssuersRequest.TryParse(JObject.Parse("""{ "issuers": [] }"""),
                                                             RequestId, to, Path, out _, out var noEMSP), Is.False);
                Assert.That(noEMSP, Does.Contain("e-mobility provider"));

                Assert.That(SetTicketIssuersRequest.TryParse(JObject.Parse("""{ "emsp": "DE*GDF", "issuers": [ { "algorithm": "ES256", "kid": "00" } ] }"""),
                                                             RequestId, to, Path, out _, out var noPEM), Is.False);
                Assert.That(noPEM, Is.Not.Null);

                Assert.That(SetTicketStatusRequest.TryParse(JObject.Parse("""{ "emsp": "DE*GDF" }"""),
                                                            RequestId, to, Path, out _, out var noStatus), Is.False);
                Assert.That(noStatus, Does.Contain("status"));

                Assert.That(SetTicketStatusRequest.TryParse(JObject.Parse("""{ "emsp": "DE*GDF", "status": "not Base64!" }"""),
                                                            RequestId, to, Path, out _, out var notBase64), Is.False);
                Assert.That(notBase64, Does.Contain("status"));

            });

            var accepted  = new SetTicketIssuersResponse(setTicketIssuers, GenericStatus.Accepted);
            var refused   = new SetTicketStatusResponse (setTicketStatus,  GenericStatus.Rejected, new NetworkTimeStatusInfo("UnknownIssuer", "No issuer of DE*GDF signed this list."));

            Assert.Multiple(() => {

                Assert.That(SetTicketIssuersResponse.Parse(setTicketIssuers, accepted.ToJSON(), to, Path).ToJSON().ToString(), Is.EqualTo(accepted.ToJSON().ToString()));
                Assert.That(SetTicketStatusResponse. Parse(setTicketStatus,  refused. ToJSON(), to, Path).ToJSON().ToString(), Is.EqualTo(refused. ToJSON().ToString()));
                Assert.That(SetTicketStatusResponse. Parse(setTicketStatus,  refused. ToJSON(), to, Path).StatusInfo?.ReasonCode, Is.EqualTo("UnknownIssuer"));

                Assert.That(accepted.ToJSON().ToString(Newtonsoft.Json.Formatting.None), Is.EqualTo("""{"status":"Accepted"}"""));

            });

        }

        #endregion

        #region ACentralSystemGivesAChargePointTheIssuersAndTheStatusOfAnEMSP()

        /// <summary>
        /// SetTicketIssuers and SetTicketStatus from a central system to a charge point: the charge
        /// point is asked with the issuers and with the status list byte for byte, and its answers
        /// come back.
        /// </summary>
        [Test]
        public async Task ACentralSystemGivesAChargePointTheIssuersAndTheStatusOfAnEMSP()
        {

            Assert.That(testCentralSystem01,  Is.Not.Null);
            Assert.That(chargePoint1,         Is.Not.Null);

            SetTicketIssuersRequest?  issuersAsked  = null;
            SetTicketStatusRequest?   statusAsked   = null;

            chargePoint1!.OCPP.IN.OnSetTicketIssuers += (timestamp, sender, connection, request, ct) => {
                issuersAsked = request;
                return Task.FromResult(new SetTicketIssuersResponse(request, GenericStatus.Accepted));
            };

            chargePoint1. OCPP.IN.OnSetTicketStatus  += (timestamp, sender, connection, request, ct) => {
                statusAsked = request;
                return Task.FromResult(new SetTicketStatusResponse(request, GenericStatus.Rejected, new NetworkTimeStatusInfo("UnknownIssuer")));
            };

            var to          = SourceRouting.To(chargePoint1.Id);
            var issuersSet  = await testCentralSystem01!.OCPP.OUT.SetTicketIssuers(new SetTicketIssuersRequest(to, EMSP, Issuers()));
            var statusSet   = await testCentralSystem01. OCPP.OUT.SetTicketStatus (new SetTicketStatusRequest (to, EMSP, Status));

            Assert.Multiple(() => {
                Assert.That(issuersSet.Result.ResultCode,     Is.EqualTo(ResultCode.OK), issuersSet.Result.ToString());
                Assert.That(issuersSet.Status,                Is.EqualTo(GenericStatus.Accepted));
                Assert.That(issuersAsked?.EMSP,               Is.EqualTo(EMSP));
                Assert.That(issuersAsked?.Issuers,            Is.EqualTo(Issuers()));
                Assert.That(statusSet.Result.ResultCode,      Is.EqualTo(ResultCode.OK), statusSet.Result.ToString());
                Assert.That(statusSet.Status,                 Is.EqualTo(GenericStatus.Rejected));
                Assert.That(statusSet.StatusInfo?.ReasonCode, Is.EqualTo("UnknownIssuer"));
                Assert.That(statusAsked?.EMSP,                Is.EqualTo(EMSP));
                Assert.That(statusAsked?.Status,              Is.EqualTo(Status));
            });

        }

        #endregion

        #region AChargePointWithoutTickets_DoesNotAcceptThem()

        /// <summary>
        /// A charge point that does nothing with charging tickets does not answer Accepted.
        /// </summary>
        [Test]
        public async Task AChargePointWithoutTickets_DoesNotAcceptThem()
        {

            Assert.That(testCentralSystem01,  Is.Not.Null);
            Assert.That(chargePoint1,         Is.Not.Null);

            var to          = SourceRouting.To(chargePoint1!.Id);
            var issuersSet  = await testCentralSystem01!.OCPP.OUT.SetTicketIssuers(new SetTicketIssuersRequest(to, EMSP, Issuers()));
            var statusSet   = await testCentralSystem01. OCPP.OUT.SetTicketStatus (new SetTicketStatusRequest (to, EMSP, Status));

            Assert.Multiple(() => {
                Assert.That(issuersSet.Status,  Is.Not.EqualTo(GenericStatus.Accepted), issuersSet.ToJSON().ToString());
                Assert.That(statusSet. Status,  Is.Not.EqualTo(GenericStatus.Accepted), statusSet. ToJSON().ToString());
            });

        }

        #endregion

    }

}
