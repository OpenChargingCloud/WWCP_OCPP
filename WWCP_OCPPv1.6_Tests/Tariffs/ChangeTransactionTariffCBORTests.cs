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

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.tests.Tariffs
{

    /// <summary>
    /// ChangeTransactionTariff of OCPP 1.6 and its tariff, written as CBOR and read back
    /// from its bytes as the same - and refused when a mandatory key is not there. The
    /// transaction identification is an unsigned integer, as in RemoteStopTransaction.
    /// </summary>
    [TestFixture]
    public class ChangeTransactionTariffCBORTests
    {

        #region Data

        private static readonly SourceRouting   destination    = SourceRouting.To(NetworkingNode_Id.Parse("cp001"));
        private static readonly Request_Id      requestId      = Request_Id.Parse("1234");
        private static readonly Transaction_Id  transactionId  = Transaction_Id.Parse(4711);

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
            => new ("UnknownTransaction", "No such transaction here", Custom());

        private static OCPPv1_6.CS.ChangeTransactionTariffRequest Request()
            => new (destination, transactionId, ChangeTransactionTariffTests.ATariff(), Signatures: Signatures(), CustomData: Custom(), RequestId: requestId);

        private static CBORValue Read(CBORValue CBOR)
            => CBORValue.Parse(CBOR.ToByteArray());

        private static void AreTheSame(JObject Again, JObject Original)
            => Assert.That(JToken.DeepEquals(Again, Original), Is.True,
                           $"{Again.ToString(Newtonsoft.Json.Formatting.None)}{Environment.NewLine}{Original.ToString(Newtonsoft.Json.Formatting.None)}");

        #endregion


        #region Tariff

        [Test]
        public void Tariff_AsCBOR()
        {

            var tariff = ChangeTransactionTariffTests.ATariff();

            Assert.That(Tariff.TryParseCBOR(Read(tariff.ToCBOR()), out var again, out var errorResponse), Is.True, errorResponse);
            Assert.That(again, Is.EqualTo(tariff));
            AreTheSame(again!.ToJSON(), tariff.ToJSON());

        }

        #endregion

        #region ChangeTransactionTariffRequest

        [Test]
        public void ChangeTransactionTariffRequest_AsCBOR()
        {

            var request = Request();
            var cbor    = Read(request.ToCBOR());

            Assert.That(OCPPv1_6.CS.ChangeTransactionTariffRequest.TryParseCBOR(cbor, requestId, destination, NetworkPath.Empty,
                                                                               out var again, out var errorResponse), Is.True, errorResponse);

            Assert.Multiple(() => {
                Assert.That(again!.TransactionId,  Is.EqualTo(transactionId));
                Assert.That(again. Tariff,         Is.EqualTo(request.Tariff));
                AreTheSame(again.ToJSON(), request.ToJSON());
                Assert.That(cbor.GetValue(CBORValue.FromText("transactionId")).Kind, Is.EqualTo(CBORValueKind.UnsignedInteger));
            });

        }

        [Test]
        public void ChangeTransactionTariffRequest_WithoutItsTariff_IsRefused()
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("transactionId", CBORValue.FromUInt64(4711))
                       );

            Assert.That(OCPPv1_6.CS.ChangeTransactionTariffRequest.TryParseCBOR(Read(cbor), requestId, destination, NetworkPath.Empty, out var request, out var errorResponse), Is.False);
            Assert.That(request,        Is.Null);
            Assert.That(errorResponse,  Does.Contain("tariff"));

        }

        [Test]
        public void ChangeTransactionTariffRequest_WithoutItsTransactionId_IsRefused()
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("tariff", ChangeTransactionTariffTests.ATariff().ToCBOR())
                       );

            Assert.That(OCPPv1_6.CS.ChangeTransactionTariffRequest.TryParseCBOR(Read(cbor), requestId, destination, NetworkPath.Empty, out var request, out var errorResponse), Is.False);
            Assert.That(request,        Is.Null);
            Assert.That(errorResponse,  Does.Contain("transaction"));

        }

        #endregion

        #region ChangeTransactionTariffResponse

        [Test]
        public void ChangeTransactionTariffResponse_AsCBOR()
        {

            var response = new OCPPv1_6.CP.ChangeTransactionTariffResponse(Request(), TariffChangeStatus.TxNotFound, Info(), Signatures: Signatures(), CustomData: Custom());

            Assert.That(OCPPv1_6.CP.ChangeTransactionTariffResponse.TryParseCBOR(Request(), Read(response.ToCBOR()), destination, NetworkPath.Empty,
                                                                                out var again, out var errorResponse), Is.True, errorResponse);

            Assert.Multiple(() => {
                Assert.That(again!.Status,                Is.EqualTo(TariffChangeStatus.TxNotFound));
                Assert.That(again. StatusInfo?.ReasonCode, Is.EqualTo("UnknownTransaction"));
                AreTheSame(again.ToJSON(), response.ToJSON());
            });

        }

        [Test]
        public void ChangeTransactionTariffResponse_WithoutItsStatus_IsRefused()
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("statusInfo", Info().ToCBOR())
                       );

            Assert.That(OCPPv1_6.CP.ChangeTransactionTariffResponse.TryParseCBOR(Request(), Read(cbor), destination, NetworkPath.Empty, out var response, out var errorResponse), Is.False);
            Assert.That(response,       Is.Null);
            Assert.That(errorResponse,  Does.Contain("status"));

        }

        #endregion

    }

}
