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

using NUnit.Framework;

using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv1_6.tests.ChargePoint;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.tests.CentralSystem
{

    /// <summary>
    /// ResolveDNS of the white paper "DNS over OCPP" over OCPP 1.6: DataTransfer
    /// of the vendor "cloud.charging.open.dns", answered by what answers
    /// ResolveDNS before what answers DataTransfer; a refusal a SecurityError.
    /// </summary>
    [TestFixture]
    public class CS_Messages_DNSExtensions_Tests : AChargePointTests
    {

        #region Data

        private static readonly Byte[] query1 = [ 0x12, 0x34, 0x01, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x03, (Byte) 'o', (Byte) 'n', (Byte) 'e', 0x00, 0x00, 0x01, 0x00, 0x01 ];

        #endregion


        #region ADataTransferOfTheVendorIsAnsweredAsResolveDNS()

        [Test]
        public async Task ADataTransferOfTheVendorIsAnsweredAsResolveDNS()
        {

            Assert.That(testCentralSystem01,  Is.Not.Null);
            Assert.That(chargePoint1,         Is.Not.Null);

            var asked = new List<(String Asker, Byte? Timeout, IReadOnlyList<String> Via)>();

            testCentralSystem01!.OCPP.IN.OnResolveDNS = (connection, asker, queries, timeout, via, cancellationToken) => {

                lock (asked)
                    asked.Add((asker, timeout, via));

                return Task.FromResult(new ResolveDNSOutcome([.. queries.Select(Marked)], null));

            };

            var response = await chargePoint1!.OCPP.OUT.DataTransfer(
                                     new DataTransferRequest(
                                         SourceRouting.To(NetworkingNode_Id.CentralSystem),
                                         Vendor_Id. Parse(ResolveDNSWire.VendorId),
                                         Message_Id.Parse(ResolveDNSWire.MessageId),
                                         ResolveDNSWire.RequestData([ query1 ], 2, [ "cs7" ])
                                     )
                                 );

            Assert.That(response.Status, Is.EqualTo(DataTransferStatus.Accepted), response.Result.Description);
            Assert.That(ResolveDNSWire.TryParseResponseData(response.Data, 1, out var answers, out var error), Is.True, error);

            Assert.Multiple(() => {
                Assert.That(answers!.Single(),           Is.EqualTo(Marked(query1)));
                Assert.That(asked.Single().Asker,        Is.EqualTo(chargePoint1.Id.ToString()));
                Assert.That(asked.Single().Timeout,      Is.EqualTo(2));
                Assert.That(asked.Single().Via,          Is.EqualTo(new[] { "cs7" }));
            });

        }

        #endregion

        #region ARefusalIsASecurityError()

        [Test]
        public async Task ARefusalIsASecurityError()
        {

            testCentralSystem01!.OCPP.IN.OnResolveDNS = (connection, asker, queries, timeout, via, cancellationToken)
                => Task.FromResult(new ResolveDNSOutcome(null, "This central system answers no DNS queries."));

            var response = await chargePoint1!.OCPP.OUT.DataTransfer(
                                     new DataTransferRequest(
                                         SourceRouting.To(NetworkingNode_Id.CentralSystem),
                                         Vendor_Id. Parse(ResolveDNSWire.VendorId),
                                         Message_Id.Parse(ResolveDNSWire.MessageId),
                                         ResolveDNSWire.RequestData([ query1 ])
                                     )
                                 );

            Assert.That(response.Result.ResultCode, Is.EqualTo(ResultCode.SecurityError));

        }

        #endregion


        #region (private static) Marked(Query)

        private static Byte[] Marked(Byte[] Query)
        {
            var answer = (Byte[]) Query.Clone();
            answer[2] |= 0x80;
            return answer;
        }

        #endregion

    }

}
