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
using org.GraphDefined.Vanaheimr.Hermod.HTTP;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv1_6.CP;
using cloud.charging.open.protocols.OCPPv1_6.CS;
using cloud.charging.open.protocols.OCPPv1_6.tests.ChargePoint;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.tests.SSH
{

    /// <summary>
    /// The OpenSSHTunnel request of a central system, which asks a charge point to
    /// connect to a URL with "SSH over WebSocket": what its parser refuses, and how a
    /// charge point answers it - with whatever opens tunnels there, or without.
    /// </summary>
    [TestFixture]
    public class OpenSSHTunnelTests : AChargePointTests
    {

        #region Data

        private static readonly Request_Id     requestId    = Request_Id.Parse("1");
        private static readonly SourceRouting  destination  = SourceRouting.To(NetworkingNode_Id.Parse("cs001"));

        private static readonly URL            TunnelURL    = URL.Parse("wss://csms.example.org/sshTunnels/ssh-4711");

        #endregion

        #region (private static) AsCBOR(JSON)

        /// <summary>
        /// The CBOR of a request that has the values of the given JSON, read back from its bytes.
        /// </summary>
        /// <param name="JSON">The JSON of an OpenSSHTunnel request.</param>
        private static CBORValue AsCBOR(JObject JSON)

            => CBORValue.Parse(
                   OCPPCBORExtensions.Map(
                       ("tunnelId",    CBORValue.FromText(JSON["tunnelId"]!.Value<String>()!)),
                       ("url",         CBORValue.FromText(JSON["url"]!.     Value<String>()!)),
                       ("validUntil",  DateTimeOffset.Parse(JSON["validUntil"]!.Value<String>()!).ToCBOR())
                   ).ToByteArray()
               );

        #endregion


        #region TheRequestGoesThroughJSONUnchanged()

        /// <summary>
        /// A request written as JSON and read again is what it was.
        /// </summary>
        [Test]
        public void TheRequestGoesThroughJSONUnchanged()
        {

            var request  = new OpenSSHTunnelRequest(destination, "ssh-4711", TunnelURL, DateTimeOffset.Parse("2026-11-28T12:00:00Z"));
            var json     = request.ToJSON();

            Assert.That(OpenSSHTunnelRequest.TryParse(json, requestId, destination, NetworkPath.Empty, out var again, out var errorResponse), Is.True, errorResponse);

            Assert.Multiple(() => {
                Assert.That(again!.TunnelId,                       Is.EqualTo("ssh-4711"));
                Assert.That(again. URL,                            Is.EqualTo(TunnelURL));
                Assert.That(again. ValidUntil,                     Is.EqualTo(DateTimeOffset.Parse("2026-11-28T12:00:00Z")));
                Assert.That(json["url"]?.Value<String>(),          Is.EqualTo("wss://csms.example.org/sshTunnels/ssh-4711"));
            });

        }

        #endregion

        #region ABadTunnelId_IsRefused(TunnelId)

        /// <summary>
        /// A tunnel identification that is empty, longer than 64 characters or has a
        /// character other than A-Z, a-z, 0-9, '_' and '-' is refused by the parser,
        /// as JSON and as CBOR.
        /// </summary>
        [TestCase("")]
        [TestCase("ssh 4711")]
        [TestCase("ssh/4711")]
        [TestCase("ssh.4711")]
        [TestCase("tünnel")]
        [TestCase("12345678901234567890123456789012345678901234567890123456789012345")]
        public void ABadTunnelId_IsRefused(String TunnelId)
        {

            var json = new JObject(
                           new JProperty("tunnelId",    TunnelId),
                           new JProperty("url",         TunnelURL.ToString()),
                           new JProperty("validUntil",  "2026-11-28T12:00:00Z")
                       );

            Assert.Multiple(() => {

                Assert.That(OpenSSHTunnelRequest.TryParse(json, requestId, destination, NetworkPath.Empty, out var request, out var errorResponse),  Is.False);
                Assert.That(request,                                                                                                                 Is.Null);
                Assert.That(errorResponse,                                                                                                           Is.Not.Null.And.Not.Empty);

                Assert.That(OpenSSHTunnelRequest.TryParseCBOR(AsCBOR(json), requestId, destination, NetworkPath.Empty, out var fromCBOR, out var cborError),  Is.False);
                Assert.That(fromCBOR,                                                                                                                         Is.Null);
                Assert.That(cborError,                                                                                                                        Is.Not.Null.And.Not.Empty);

            });

        }

        #endregion

        #region AGoodTunnelId_IsRead(TunnelId)

        /// <summary>
        /// One character, 64 characters, and every kind of character allowed are read.
        /// </summary>
        [TestCase("a")]
        [TestCase("AZaz09_-")]
        [TestCase("1234567890123456789012345678901234567890123456789012345678901234")]
        public void AGoodTunnelId_IsRead(String TunnelId)
        {

            var json = new JObject(
                           new JProperty("tunnelId",    TunnelId),
                           new JProperty("url",         TunnelURL.ToString()),
                           new JProperty("validUntil",  "2026-11-28T12:00:00Z")
                       );

            Assert.That(OpenSSHTunnelRequest.TryParse(json, requestId, destination, NetworkPath.Empty, out var request, out var errorResponse), Is.True, errorResponse);
            Assert.That(request!.TunnelId, Is.EqualTo(TunnelId));

        }

        #endregion

        #region AURLThatIsNoWebSocket_IsRefused(URL)

        /// <summary>
        /// A URL with any scheme but ws and wss is refused by the parser, as JSON and as CBOR.
        /// </summary>
        [TestCase("https://csms.example.org/sshTunnels/ssh-4711")]
        [TestCase("http://csms.example.org/sshTunnels/ssh-4711")]
        [TestCase("ssh://csms.example.org/sshTunnels/ssh-4711")]
        public void AURLThatIsNoWebSocket_IsRefused(String URL)
        {

            var json = new JObject(
                           new JProperty("tunnelId",    "ssh-4711"),
                           new JProperty("url",         URL),
                           new JProperty("validUntil",  "2026-11-28T12:00:00Z")
                       );

            Assert.Multiple(() => {

                Assert.That(OpenSSHTunnelRequest.TryParse(json, requestId, destination, NetworkPath.Empty, out var request, out var errorResponse),  Is.False);
                Assert.That(request,                                                                                                                 Is.Null);
                Assert.That(errorResponse,                                                                                                           Is.Not.Null.And.Not.Empty);

                Assert.That(OpenSSHTunnelRequest.TryParseCBOR(AsCBOR(json), requestId, destination, NetworkPath.Empty, out var fromCBOR, out var cborError),  Is.False);
                Assert.That(fromCBOR,                                                                                                                         Is.Null);
                Assert.That(cborError,                                                                                                                        Is.Not.Null.And.Not.Empty);

            });

        }

        #endregion


        #region CentralSystem_OpenSSHTunnelRequest_Test()

        /// <summary>
        /// OpenSSHTunnel from the central system to a charge point that opens tunnels:
        /// the request arrives as it was sent, and the charge point's Accepted comes back.
        /// </summary>
        [Test]
        public async Task CentralSystem_OpenSSHTunnelRequest_Test()
        {

            Assert.That(testCentralSystem01,  Is.Not.Null);
            Assert.That(chargePoint1,         Is.Not.Null);

            var validUntil  = Timestamp.Now + TimeSpan.FromMinutes(5);
            var received    = new List<OpenSSHTunnelRequest>();

            chargePoint1!.OpenSSHTunnelProcessor = (timestamp, sender, connection, request, ct) => {

                received.Add(request);

                return Task.FromResult(
                           new OpenSSHTunnelResponse(
                               request,
                               GenericStatus.Accepted
                           )
                       );

            };

            try
            {

                var response = await testCentralSystem01!.OpenSSHTunnel(
                                         Destination:  SourceRouting.To(chargePoint1.Id),
                                         TunnelId:     "ssh-4711",
                                         URL:          TunnelURL,
                                         ValidUntil:   validUntil
                                     );

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,          Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                     Is.EqualTo(GenericStatus.Accepted));
                    Assert.That(response.StatusInfo,                 Is.Null);

                    Assert.That(received,                            Has.Count.EqualTo(1));
                    Assert.That(received.First().TunnelId,           Is.EqualTo("ssh-4711"));
                    Assert.That(received.First().URL,                Is.EqualTo(TunnelURL));
                    Assert.That(received.First().ValidUntil,         Is.EqualTo(validUntil).Within(TimeSpan.FromSeconds(1)));
                    Assert.That(received.First().DestinationId,      Is.EqualTo(chargePoint1.Id));

                });

            }
            finally
            {
                chargePoint1.OpenSSHTunnelProcessor = null;
            }

        }

        #endregion

        #region CentralSystem_OpenSSHTunnelRequest_WithoutTunnels_Test()

        /// <summary>
        /// A charge point with nothing that opens tunnels answers Rejected,
        /// with the reason code NotSupported.
        /// </summary>
        [Test]
        public async Task CentralSystem_OpenSSHTunnelRequest_WithoutTunnels_Test()
        {

            Assert.That(testCentralSystem01,  Is.Not.Null);
            Assert.That(chargePoint1,         Is.Not.Null);

            var response = await testCentralSystem01!.OpenSSHTunnel(
                                     Destination:  SourceRouting.To(chargePoint1!.Id),
                                     TunnelId:     "ssh-4712",
                                     URL:          URL.Parse("wss://csms.example.org/sshTunnels/ssh-4712"),
                                     ValidUntil:   Timestamp.Now + TimeSpan.FromMinutes(5)
                                 );

            Assert.Multiple(() => {
                Assert.That(response.Result.ResultCode,          Is.EqualTo(ResultCode.OK));
                Assert.That(response.Status,                     Is.EqualTo(GenericStatus.Rejected));
                Assert.That(response.StatusInfo?.ReasonCode,     Is.EqualTo("NotSupported"));
                Assert.That(response.StatusInfo?.AdditionalInfo, Is.Not.Null.And.Not.Empty);
            });

        }

        #endregion

        #region CentralSystem_OpenSSHTunnelRequest_InABinaryFormat_IsRejected()

        /// <summary>
        /// OpenSSHTunnel goes as JSON only: asked to send it in a binary format, the
        /// CSMS answers Rejected itself - with a response, not with none.
        /// </summary>
        [TestCase(SerializationFormats.BinaryCompact)]
        [TestCase(SerializationFormats.JSON_UTF8_Binary)]
        public async Task CentralSystem_OpenSSHTunnelRequest_InABinaryFormat_IsRejected(SerializationFormats Format)
        {

            Assert.That(testCentralSystem01,  Is.Not.Null);
            Assert.That(chargePoint1,  Is.Not.Null);

            var response = await testCentralSystem01!.OpenSSHTunnel(
                                     Destination:          SourceRouting.To(chargePoint1!.Id),
                                     TunnelId:             "ssh-4713",
                                     URL:                  URL.Parse("wss://csms.example.org/sshTunnels/ssh-4713"),
                                     ValidUntil:           Timestamp.Now + TimeSpan.FromMinutes(5),
                                     SerializationFormat:  Format
                                 );

            Assert.That(response,         Is.Not.Null, "No response at all.");
            Assert.That(response.Status,  Is.EqualTo(GenericStatus.Rejected));

        }

        #endregion

    }

}
