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

namespace cloud.charging.open.protocols.OCPPv1_6.tests.Tariffs
{

    /// <summary>
    /// SetDefaultTariff of OCPP 1.6, written as CBOR and read back from its bytes as the
    /// same - and refused when a mandatory key is not there. The connector identification
    /// is an unsigned integer, as in UnlockConnector.
    /// </summary>
    [TestFixture]
    public class SetDefaultTariffCBORTests
    {

        #region Data

        private static readonly SourceRouting  destination   = SourceRouting.To(NetworkingNode_Id.Parse("cp001"));
        private static readonly Request_Id     requestId     = Request_Id.Parse("1234");
        private static readonly Connector_Id   connectorId   = Connector_Id.Parse(2);

        private static CustomData Custom()
            => CustomData.Parse(JObject.Parse("""{ "vendorId": "GraphDefined", "count": 3, "on": true }"""));

        private static Signature[] Signatures()
            => [
                   new Signature(
                       [ 0x01, 0x02, 0x03, 0x04 ],
                       [ 0x05, 0x06, 0x07, 0x08, 0x09 ],
                       Name:       "ahzf",
                       Timestamp:  new DateTimeOffset(2026, 12, 13, 10, 30, 0, TimeSpan.Zero)
                   )
               ];

        private static NetworkTimeStatusInfo Info()
            => new ("DuplicateTariffId", "Known here already", Custom());

        private static OCPPv1_6.CS.SetDefaultTariffRequest Request()
            => new (destination, connectorId, ChangeTransactionTariffTests.ATariff(), Signatures: Signatures(), CustomData: Custom(), RequestId: requestId);

        private static CBORValue Read(CBORValue CBOR)
            => CBORValue.Parse(CBOR.ToByteArray());

        private static void AreTheSame(JObject Again, JObject Original)
            => Assert.That(JToken.DeepEquals(Again, Original), Is.True,
                           $"{Again.ToString(Newtonsoft.Json.Formatting.None)}{Environment.NewLine}{Original.ToString(Newtonsoft.Json.Formatting.None)}");

        #endregion


        #region SetDefaultTariffRequest

        [Test]
        public void SetDefaultTariffRequest_AsCBOR()
        {

            var request = Request();
            var cbor    = Read(request.ToCBOR());

            Assert.That(OCPPv1_6.CS.SetDefaultTariffRequest.TryParseCBOR(cbor, requestId, destination, NetworkPath.Empty,
                                                                        out var again, out var errorResponse), Is.True, errorResponse);

            Assert.Multiple(() => {
                Assert.That(again!.ConnectorId,  Is.EqualTo(connectorId));
                Assert.That(again. Tariff,       Is.EqualTo(request.Tariff));
                AreTheSame(again.ToJSON(), request.ToJSON());
                Assert.That(cbor.GetValue(CBORValue.FromText("connectorId")).Kind, Is.EqualTo(CBORValueKind.UnsignedInteger));
            });

        }

        [Test]
        public void SetDefaultTariffRequest_WithoutItsTariff_IsRefused()
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("connectorId", CBORValue.FromUInt64(0))
                       );

            Assert.That(OCPPv1_6.CS.SetDefaultTariffRequest.TryParseCBOR(Read(cbor), requestId, destination, NetworkPath.Empty, out var request, out var errorResponse), Is.False);
            Assert.That(request,        Is.Null);
            Assert.That(errorResponse,  Does.Contain("tariff"));

        }

        [Test]
        public void SetDefaultTariffRequest_WithoutItsConnectorId_IsRefused()
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("tariff", ChangeTransactionTariffTests.ATariff().ToCBOR())
                       );

            Assert.That(OCPPv1_6.CS.SetDefaultTariffRequest.TryParseCBOR(Read(cbor), requestId, destination, NetworkPath.Empty, out var request, out var errorResponse), Is.False);
            Assert.That(request,        Is.Null);
            Assert.That(errorResponse,  Does.Contain("connector"));

        }

        #endregion

        #region SetDefaultTariffResponse

        [Test]
        public void SetDefaultTariffResponse_AsCBOR()
        {

            var response = new OCPPv1_6.CP.SetDefaultTariffResponse(Request(), TariffSetStatus.DuplicateTariffId, Info(), Signatures: Signatures(), CustomData: Custom());

            Assert.That(OCPPv1_6.CP.SetDefaultTariffResponse.TryParseCBOR(Request(), Read(response.ToCBOR()), destination, NetworkPath.Empty,
                                                                         out var again, out var errorResponse), Is.True, errorResponse);

            Assert.Multiple(() => {
                Assert.That(again!.Status,                 Is.EqualTo(TariffSetStatus.DuplicateTariffId));
                Assert.That(again. StatusInfo?.ReasonCode, Is.EqualTo("DuplicateTariffId"));
                AreTheSame(again.ToJSON(), response.ToJSON());
            });

        }

        [Test]
        public void SetDefaultTariffResponse_WithoutItsStatus_IsRefused()
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("statusInfo", Info().ToCBOR())
                       );

            Assert.That(OCPPv1_6.CP.SetDefaultTariffResponse.TryParseCBOR(Request(), Read(cbor), destination, NetworkPath.Empty, out var response, out var errorResponse), Is.False);
            Assert.That(response,       Is.Null);
            Assert.That(errorResponse,  Does.Contain("status"));

        }

        #endregion

    }

}
