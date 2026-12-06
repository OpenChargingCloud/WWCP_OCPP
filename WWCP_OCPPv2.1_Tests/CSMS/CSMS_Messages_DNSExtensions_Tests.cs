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

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.tests.ChargingStation;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.CSMS
{

    /// <summary>
    /// ResolveDNS of the white paper "DNS over OCPP" over a connection: the
    /// station asks its CSMS, as the message of OCPP 2.1 and as DataTransfer of
    /// the vendor "cloud.charging.open.dns" as OCPP 2.0.1 sends it - both
    /// answered by what answers ResolveDNS, a refusal as a SecurityError.
    /// </summary>
    /// <remarks>
    /// The CSMS's processor stands in for a node's resolver here, which the
    /// tests of WWCP_Node ask.
    /// </remarks>
    [TestFixture]
    public class CSMS_Messages_DNSExtensions_Tests : AChargingStationTests
    {

        #region Data

        private static readonly Byte[] query1 = [ 0x12, 0x34, 0x01, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x03, (Byte) 'o', (Byte) 'n', (Byte) 'e', 0x00, 0x00, 0x01, 0x00, 0x01 ];
        private static readonly Byte[] query2 = [ 0x56, 0x78, 0x01, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x03, (Byte) 't', (Byte) 'w', (Byte) 'o', 0x00, 0x00, 0x1c, 0x00, 0x01 ];

        #endregion


        #region AResolveDNSIsAnsweredQueryByQuery()

        /// <summary>
        /// The answers come back in the order of the queries, with the timeout
        /// and the way the station sent.
        /// </summary>
        [Test]
        public async Task AResolveDNSIsAnsweredQueryByQuery()
        {

            Assert.That(testCSMS1,         Is.Not.Null);
            Assert.That(chargingStation1,  Is.Not.Null);

            var asked = AnswersWithTheQueriesMarked(testCSMS1!);

            var response = await chargingStation1!.OCPP.OUT.ResolveDNS(
                                     new ResolveDNSRequest(
                                         SourceRouting.CSMS,
                                         [ query1, query2 ],
                                         Timeout:  3,
                                         Via:      [ "cs7" ]
                                     )
                                 );

            Assert.Multiple(() => {
                Assert.That(response.Result.ResultCode,  Is.EqualTo(ResultCode.OK), response.Result.Description);
                Assert.That(response.Answers,            Has.Count.EqualTo(2));
                Assert.That(response.Answers[0],         Is.EqualTo(Marked(query1)));
                Assert.That(response.Answers[1],         Is.EqualTo(Marked(query2)));
                Assert.That(asked.Single().Timeout,      Is.EqualTo(3));
                Assert.That(asked.Single().Via,          Is.EqualTo(new[] { "cs7" }));
            });

        }

        #endregion

        #region ARefusedResolveDNSIsASecurityError()

        /// <summary>
        /// A resolver that refuses the request - it is off, or it came over a
        /// connection the CSMS dialled - answers a CALLERROR SecurityError.
        /// </summary>
        [Test]
        public async Task ARefusedResolveDNSIsASecurityError()
        {

            AnswersWith(testCSMS1!, request => new ResolveDNSResponse(request, [], Result.SignatureError("This CSMS answers no DNS queries.")));

            var response = await chargingStation1!.OCPP.OUT.ResolveDNS(
                                     new ResolveDNSRequest(SourceRouting.CSMS, [ query1 ])
                                 );

            Assert.Multiple(() => {
                Assert.That(response.Result.ResultCode,  Is.EqualTo(ResultCode.SecurityError));
                Assert.That(response.Answers,            Is.Empty);
            });

        }

        #endregion

        #region ADataTransferOfTheVendorIsAnsweredAsResolveDNS()

        /// <summary>
        /// The same request as DataTransfer, as OCPP 2.0.1 sends it: answered by
        /// what answers ResolveDNS, the answers as its data, and never by what
        /// answers DataTransfer.
        /// </summary>
        [Test]
        public async Task ADataTransferOfTheVendorIsAnsweredAsResolveDNS()
        {

            var asked = AnswersWithTheQueriesMarked(testCSMS1!);

            var response = await chargingStation1!.OCPP.OUT.DataTransfer(
                                     new DataTransferRequest(
                                         SourceRouting.CSMS,
                                         Vendor_Id. Parse(ResolveDNSWire.VendorId),
                                         Message_Id.Parse(ResolveDNSWire.MessageId),
                                         ResolveDNSWire.RequestData([ query1, query2 ], 4, [ "cs7", "lc1" ])
                                     )
                                 );

            Assert.That(response.Result.ResultCode,  Is.EqualTo(ResultCode.OK), response.Result.Description);
            Assert.That(response.Status,             Is.EqualTo(DataTransferStatus.Accepted));

            Assert.That(ResolveDNSWire.TryParseResponseData(response.Data, 2, out var answers, out var error), Is.True, error);

            Assert.Multiple(() => {
                Assert.That(answers![0],                 Is.EqualTo(Marked(query1)));
                Assert.That(answers [1],                 Is.EqualTo(Marked(query2)));
                Assert.That(asked.Single().Timeout,      Is.EqualTo(4));
                Assert.That(asked.Single().Via,          Is.EqualTo(new[] { "cs7", "lc1" }));
            });

        }

        #endregion

        #region ARefusalOverDataTransferIsASecurityErrorAsWell()

        [Test]
        public async Task ARefusalOverDataTransferIsASecurityErrorAsWell()
        {

            AnswersWith(testCSMS1!, request => new ResolveDNSResponse(request, [], Result.SignatureError("This CSMS answers no DNS queries.")));

            var response = await chargingStation1!.OCPP.OUT.DataTransfer(
                                     new DataTransferRequest(
                                         SourceRouting.CSMS,
                                         Vendor_Id. Parse(ResolveDNSWire.VendorId),
                                         Message_Id.Parse(ResolveDNSWire.MessageId),
                                         ResolveDNSWire.RequestData([ query1 ])
                                     )
                                 );

            Assert.That(response.Result.ResultCode, Is.EqualTo(ResultCode.SecurityError));

        }

        #endregion


        #region (private static) AnswersWithTheQueriesMarked(CSMS) / Marked(Query)

        /// <summary>
        /// Let the CSMS answer every query with itself, the QR bit set - and
        /// keep the requests it was asked.
        /// </summary>
        private static List<ResolveDNSRequest> AnswersWithTheQueriesMarked(TestCSMSNode CSMS)
        {

            var asked = new List<ResolveDNSRequest>();

            AnswersWith(CSMS, request => {

                lock (asked)
                    asked.Add(request);

                return new ResolveDNSResponse(request, [.. request.Queries.Select(Marked)]);

            });

            return asked;

        }

        /// <summary>
        /// Let the CSMS answer as the given test says: the first handler of an
        /// event is the one asked, and the CSMS may outlive one test.
        /// </summary>
        private static void AnswersWith(TestCSMSNode                                CSMS,
                                         Func<ResolveDNSRequest, ResolveDNSResponse>  Answer)
        {

            lock (answers)
            {

                if (!answers.ContainsKey(CSMS))
                    CSMS.OCPP.IN.OnResolveDNS += (timestamp, sender, connection, request, cancellationToken) => {

                        Func<ResolveDNSRequest, ResolveDNSResponse> answer;

                        lock (answers)
                            answer = answers[CSMS];

                        return Task.FromResult(answer(request));

                    };

                answers[CSMS] = Answer;

            }

        }

        private static readonly Dictionary<TestCSMSNode, Func<ResolveDNSRequest, ResolveDNSResponse>> answers = [];

        private static Byte[] Marked(Byte[] Query)
        {
            var answer = (Byte[]) Query.Clone();
            answer[2] |= 0x80;
            return answer;
        }

        #endregion

    }

}
