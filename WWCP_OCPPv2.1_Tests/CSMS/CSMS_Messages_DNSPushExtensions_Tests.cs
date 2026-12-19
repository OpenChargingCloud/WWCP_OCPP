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

namespace cloud.charging.open.protocols.OCPPv2_1.tests.CSMS
{

    /// <summary>
    /// SubscribeDNS and PushDNS of the white paper "DNS Push for OCPP" over a
    /// connection: the station subscribes at its CSMS, the CSMS pushes to the
    /// station - as the messages of OCPP 2.1 and as DataTransfer of the vendor
    /// "cloud.charging.open.dns" as OCPP 2.0.1 sends them, both answered by
    /// what answers SubscribeDNS or takes PushDNS, a refusal as a SecurityError.
    /// </summary>
    /// <remarks>
    /// The DSO messages are made up: a header of 12 octets and a TLV. Nothing
    /// here reads them - they are carried, as the paper says.
    /// </remarks>
    [TestFixture]
    public class CSMS_Messages_DNSPushExtensions_Tests : AChargingStationTests
    {

        #region Data

        // SUBSCRIBE example.com A IN, MESSAGE ID 1 and 2
        private static readonly Byte[] subscribe1   = Convert.FromBase64String("AAEwAAAAAAAAAAAAAEAAEQdleGFtcGxlA2NvbQAAAQAB");
        private static readonly Byte[] subscribe2   = Convert.FromBase64String("AAIwAAAAAAAAAAAAAEAAEQdleGFtcGxlA2NvbQAAHAAB");

        // UNSUBSCRIBE of MESSAGE ID 1: unidirectional, MESSAGE ID 0
        private static readonly Byte[] unsubscribe  = Convert.FromBase64String("AAAwAAAAAAAAAAAAAEIAAgAB");

        // PUSH example.com 3600 A 192.0.2.1, and a Retry Delay of 5 s
        private static readonly Byte[] push         = Convert.FromBase64String("AAAwAAAAAAAAAAAAAEEAGwdleGFtcGxlA2NvbQAAAQABAAAOEAAEwAACAQ==");
        private static readonly Byte[] retryDelay   = Convert.FromBase64String("AAAwAAAAAAAAAAAAAAIABAAAE4g=");

        #endregion


        #region ASubscribeDNSIsAnsweredForEveryMessageWithAMessageId()

        /// <summary>
        /// The DSO responses come back in the order of the messages that have a
        /// MESSAGE ID; an UNSUBSCRIBE has none, and gets none.
        /// </summary>
        [Test]
        public async Task ASubscribeDNSIsAnsweredForEveryMessageWithAMessageId()
        {

            Assert.That(testCSMS1,         Is.Not.Null);
            Assert.That(chargingStation1,  Is.Not.Null);

            var asked = AnswersWithTheMessagesAnswered(testCSMS1!);

            var response = await chargingStation1!.OCPP.OUT.SubscribeDNS(
                                     new SubscribeDNSRequest(
                                         SourceRouting.CSMS,
                                         [ subscribe1, unsubscribe, subscribe2 ]
                                     )
                                 );

            Assert.Multiple(() => {
                Assert.That(response.Result.ResultCode,     Is.EqualTo(ResultCode.OK), response.Result.Description);
                Assert.That(response.Answers,               Has.Count.EqualTo(2));
                Assert.That(response.Answers[0],            Is.EqualTo(Answered(subscribe1)));
                Assert.That(response.Answers[1],            Is.EqualTo(Answered(subscribe2)));
                Assert.That(asked.Single().Messages,        Has.Count.EqualTo(3));
                Assert.That(asked.Single().Messages[1],     Is.EqualTo(unsubscribe));
            });

        }

        #endregion

        #region ARefusedSubscribeDNSIsASecurityError()

        [Test]
        public async Task ARefusedSubscribeDNSIsASecurityError()
        {

            Answers(testCSMS1!, request => new SubscribeDNSResponse(request, [], Result.SignatureError("This CSMS serves no DNS Push.")));

            var response = await chargingStation1!.OCPP.OUT.SubscribeDNS(
                                     new SubscribeDNSRequest(SourceRouting.CSMS, [ subscribe1 ])
                                 );

            Assert.Multiple(() => {
                Assert.That(response.Result.ResultCode,  Is.EqualTo(ResultCode.SecurityError));
                Assert.That(response.Answers,            Is.Empty);
            });

        }

        #endregion

        #region ADataTransferOfTheVendorIsAnsweredAsSubscribeDNS()

        /// <summary>
        /// The same request as DataTransfer, as OCPP 2.0.1 sends it: answered by
        /// what answers SubscribeDNS, the DSO responses as its data, and never by
        /// what answers DataTransfer.
        /// </summary>
        [Test]
        public async Task ADataTransferOfTheVendorIsAnsweredAsSubscribeDNS()
        {

            var asked = AnswersWithTheMessagesAnswered(testCSMS1!);

            var response = await chargingStation1!.OCPP.OUT.DataTransfer(
                                     new DataTransferRequest(
                                         SourceRouting.CSMS,
                                         Vendor_Id. Parse(DNSPushWire.VendorId),
                                         Message_Id.Parse(DNSPushWire.SubscribeDNSMessageId),
                                         DNSPushWire.RequestData([ subscribe1, subscribe2 ])
                                     )
                                 );

            Assert.That(response.Result.ResultCode,  Is.EqualTo(ResultCode.OK), response.Result.Description);
            Assert.That(response.Status,             Is.EqualTo(DataTransferStatus.Accepted));

            Assert.That(DNSPushWire.TryParseSubscribeDNSResponseData(response.Data, 2, out var answers, out var error), Is.True, error);

            Assert.Multiple(() => {
                Assert.That(answers![0],                 Is.EqualTo(Answered(subscribe1)));
                Assert.That(answers [1],                 Is.EqualTo(Answered(subscribe2)));
                Assert.That(asked.Single().Messages,     Has.Count.EqualTo(2));
            });

        }

        #endregion

        #region ARefusalOfSubscribeDNSOverDataTransferIsASecurityErrorAsWell()

        [Test]
        public async Task ARefusalOfSubscribeDNSOverDataTransferIsASecurityErrorAsWell()
        {

            Answers(testCSMS1!, request => new SubscribeDNSResponse(request, [], Result.SignatureError("This CSMS serves no DNS Push.")));

            var response = await chargingStation1!.OCPP.OUT.DataTransfer(
                                     new DataTransferRequest(
                                         SourceRouting.CSMS,
                                         Vendor_Id. Parse(DNSPushWire.VendorId),
                                         Message_Id.Parse(DNSPushWire.SubscribeDNSMessageId),
                                         DNSPushWire.RequestData([ subscribe1 ])
                                     )
                                 );

            Assert.That(response.Result.ResultCode, Is.EqualTo(ResultCode.SecurityError));

        }

        #endregion

        #region AMalformedSubscribeDNSOverDataTransferIsAFormationViolation()

        /// <summary>
        /// A SubscribeDNS over DataTransfer whose data cannot be read - here a
        /// message longer than 512 octets - is answered as a FormationViolation,
        /// and what answers SubscribeDNS is not asked.
        /// </summary>
        [Test]
        public async Task AMalformedSubscribeDNSOverDataTransferIsAFormationViolation()
        {

            var asked = AnswersWithTheMessagesAnswered(testCSMS1!);
            var sent  = ResponsesSentBy(testCSMS1!.OCPP.OUT);

            var response = await chargingStation1!.OCPP.OUT.DataTransfer(
                                     new DataTransferRequest(
                                         SourceRouting.CSMS,
                                         Vendor_Id. Parse(DNSPushWire.VendorId),
                                         Message_Id.Parse(DNSPushWire.SubscribeDNSMessageId),
                                         DNSPushWire.RequestData([ new Byte[DNSPushWire.MaxSubscribeOctets + 1] ])
                                     )
                                 );

            await Sent(sent);

            Assert.Multiple(() => {
                Assert.That(response.Status,                         Is.EqualTo(DataTransferStatus.Rejected));
                Assert.That(sent.Last().Result.ResultCode,           Is.EqualTo(ResultCode.FormationViolation));
                Assert.That(asked,                                   Is.Empty);
            });

        }

        #endregion


        #region APushDNSIsTakenByTheStation()

        /// <summary>
        /// The CSMS pushes to the station it was dialled by: the messages reach
        /// what takes PushDNS there, as they were sent.
        /// </summary>
        [Test]
        public async Task APushDNSIsTakenByTheStation()
        {

            Assert.That(testCSMS1,         Is.Not.Null);
            Assert.That(chargingStation1,  Is.Not.Null);

            var taken = TakesEveryPush(chargingStation1!);

            var response = await testCSMS1!.OCPP.OUT.PushDNS(
                                     new PushDNSRequest(
                                         SourceRouting.To(chargingStation1!.Id),
                                         [ push, retryDelay ]
                                     )
                                 );

            Assert.Multiple(() => {
                Assert.That(response.Result.ResultCode,     Is.EqualTo(ResultCode.OK), response.Result.Description);
                Assert.That(taken.Single().Messages,        Has.Count.EqualTo(2));
                Assert.That(taken.Single().Messages[0],     Is.EqualTo(push));
                Assert.That(taken.Single().Messages[1],     Is.EqualTo(retryDelay));
            });

        }

        #endregion

        #region ARefusedPushDNSIsASecurityError()

        [Test]
        public async Task ARefusedPushDNSIsASecurityError()
        {

            Takes(chargingStation1!, request => new PushDNSResponse(request, Result.SignatureError("This station subscribed to nothing.")));

            var response = await testCSMS1!.OCPP.OUT.PushDNS(
                                     new PushDNSRequest(SourceRouting.To(chargingStation1!.Id), [ push ])
                                 );

            Assert.That(response.Result.ResultCode, Is.EqualTo(ResultCode.SecurityError));

        }

        #endregion

        #region ADataTransferOfTheVendorIsTakenAsPushDNS()

        /// <summary>
        /// The same push as DataTransfer, as OCPP 2.0.1 sends it: taken by what
        /// takes PushDNS, answered Accepted without data.
        /// </summary>
        [Test]
        public async Task ADataTransferOfTheVendorIsTakenAsPushDNS()
        {

            var taken = TakesEveryPush(chargingStation1!);

            var response = await testCSMS1!.OCPP.OUT.DataTransfer(
                                     new DataTransferRequest(
                                         SourceRouting.To(chargingStation1!.Id),
                                         Vendor_Id. Parse(DNSPushWire.VendorId),
                                         Message_Id.Parse(DNSPushWire.PushDNSMessageId),
                                         DNSPushWire.RequestData([ push ])
                                     )
                                 );

            Assert.Multiple(() => {
                Assert.That(response.Result.ResultCode,     Is.EqualTo(ResultCode.OK), response.Result.Description);
                Assert.That(response.Status,                Is.EqualTo(DataTransferStatus.Accepted));
                Assert.That(response.Data,                  Is.Null);
                Assert.That(taken.Single().Messages.Single(), Is.EqualTo(push));
            });

        }

        #endregion

        #region ARefusalOfPushDNSOverDataTransferIsASecurityErrorAsWell()

        [Test]
        public async Task ARefusalOfPushDNSOverDataTransferIsASecurityErrorAsWell()
        {

            Takes(chargingStation1!, request => new PushDNSResponse(request, Result.SignatureError("This station subscribed to nothing.")));

            var response = await testCSMS1!.OCPP.OUT.DataTransfer(
                                     new DataTransferRequest(
                                         SourceRouting.To(chargingStation1!.Id),
                                         Vendor_Id. Parse(DNSPushWire.VendorId),
                                         Message_Id.Parse(DNSPushWire.PushDNSMessageId),
                                         DNSPushWire.RequestData([ push ])
                                     )
                                 );

            Assert.That(response.Result.ResultCode, Is.EqualTo(ResultCode.SecurityError));

        }

        #endregion

        #region AMalformedPushDNSOverDataTransferIsAFormationViolation()

        /// <summary>
        /// A PushDNS over DataTransfer without its messages is answered as a
        /// FormationViolation, and what takes PushDNS is not asked.
        /// </summary>
        [Test]
        public async Task AMalformedPushDNSOverDataTransferIsAFormationViolation()
        {

            var taken = TakesEveryPush(chargingStation1!);
            var sent  = ResponsesSentBy(chargingStation1!.OCPP.OUT);

            var response = await testCSMS1!.OCPP.OUT.DataTransfer(
                                     new DataTransferRequest(
                                         SourceRouting.To(chargingStation1!.Id),
                                         Vendor_Id. Parse(DNSPushWire.VendorId),
                                         Message_Id.Parse(DNSPushWire.PushDNSMessageId),
                                         new JObject(new JProperty("messages", new JArray()))
                                     )
                                 );

            await Sent(sent);

            Assert.Multiple(() => {
                Assert.That(response.Status,                         Is.EqualTo(DataTransferStatus.Rejected));
                Assert.That(sent.Last().Result.ResultCode,           Is.EqualTo(ResultCode.FormationViolation));
                Assert.That(taken,                                   Is.Empty);
            });

        }

        #endregion


        #region TheMessagesComeBackAsTheyWent_AsJSONAndAsCBOR()

        /// <summary>
        /// The four messages, written as JSON and as CBOR and read back, are
        /// what they were.
        /// </summary>
        [Test]
        public void TheMessagesComeBackAsTheyWent_AsJSONAndAsCBOR()
        {

            var requestId    = Request_Id.Parse("1");
            var destination  = SourceRouting.CSMS;

            var subscribe    = new SubscribeDNSRequest(destination, [ subscribe1, unsubscribe ], RequestId: requestId);
            var answered     = new SubscribeDNSResponse(subscribe, [ Answered(subscribe1) ]);
            var pushed       = new PushDNSRequest(destination, [ push, retryDelay ], RequestId: requestId);
            var taken        = new PushDNSResponse(pushed);

            Assert.Multiple(() => {

                Assert.That(SubscribeDNSRequest. TryParse    (subscribe.ToJSON(), requestId, destination, NetworkPath.Empty, out var s1, out var e1), Is.True, e1);
                Assert.That(s1!.Messages,  Is.EqualTo(subscribe.Messages));
                Assert.That(SubscribeDNSRequest. TryParseCBOR(CBORValue.Parse(subscribe.ToCBOR().ToByteArray()), requestId, destination, NetworkPath.Empty, out var s2, out var e2), Is.True, e2);
                Assert.That(s2!.Messages,  Is.EqualTo(subscribe.Messages));

                Assert.That(SubscribeDNSResponse.TryParse    (subscribe, answered.ToJSON(), destination, NetworkPath.Empty, out var a1, out var e3), Is.True, e3);
                Assert.That(a1!.Answers,   Is.EqualTo(answered.Answers));
                Assert.That(SubscribeDNSResponse.TryParseCBOR(subscribe, CBORValue.Parse(answered.ToCBOR().ToByteArray()), destination, NetworkPath.Empty, out var a2, out var e4), Is.True, e4);
                Assert.That(a2!.Answers,   Is.EqualTo(answered.Answers));

                Assert.That(PushDNSRequest.      TryParse    (pushed.ToJSON(), requestId, destination, NetworkPath.Empty, out var p1, out var e5), Is.True, e5);
                Assert.That(p1!.Messages,  Is.EqualTo(pushed.Messages));
                Assert.That(PushDNSRequest.      TryParseCBOR(CBORValue.Parse(pushed.ToCBOR().ToByteArray()), requestId, destination, NetworkPath.Empty, out var p2, out var e6), Is.True, e6);
                Assert.That(p2!.Messages,  Is.EqualTo(pushed.Messages));

                Assert.That(PushDNSResponse.     TryParse    (pushed, taken.ToJSON(), destination, NetworkPath.Empty, out var t1, out var e7), Is.True, e7);
                Assert.That(PushDNSResponse.     TryParseCBOR(pushed, CBORValue.Parse(taken.ToCBOR().ToByteArray()), destination, NetworkPath.Empty, out var t2, out var e8), Is.True, e8);
                Assert.That(t1!.Result.ResultCode, Is.EqualTo(ResultCode.OK));
                Assert.That(t2!.Result.ResultCode, Is.EqualTo(ResultCode.OK));

            });

        }

        #endregion

        #region TheLimitsOfThePaperAreKept()

        /// <summary>
        /// At most 16 messages; a SUBSCRIBE at most 512 octets, a PUSH at most
        /// 16382; a response no more answers than its request had messages.
        /// </summary>
        [Test]
        public void TheLimitsOfThePaperAreKept()
        {

            var requestId    = Request_Id.Parse("1");
            var destination  = SourceRouting.CSMS;

            static JObject Messages(params Byte[][] Items)
                => DNSPushWire.RequestData(Items);

            var seventeen    = Enumerable.Repeat(subscribe1, 17).ToArray();
            var sixteen      = Enumerable.Repeat(subscribe1, 16).ToArray();

            Assert.Multiple(() => {

                Assert.That(SubscribeDNSRequest.TryParse(Messages(sixteen),                                           requestId, destination, NetworkPath.Empty, out _, out _),       Is.True);
                Assert.That(SubscribeDNSRequest.TryParse(Messages(seventeen),                                         requestId, destination, NetworkPath.Empty, out _, out _),       Is.False, "17 messages");
                Assert.That(SubscribeDNSRequest.TryParse(Messages(),                                                  requestId, destination, NetworkPath.Empty, out _, out _),       Is.False, "no message");
                Assert.That(SubscribeDNSRequest.TryParse(Messages(new Byte[DNSPushWire.MaxSubscribeOctets]),          requestId, destination, NetworkPath.Empty, out _, out _),       Is.True);
                Assert.That(SubscribeDNSRequest.TryParse(Messages(new Byte[DNSPushWire.MaxSubscribeOctets + 1]),      requestId, destination, NetworkPath.Empty, out _, out _),       Is.False, "513 octets");

                Assert.That(PushDNSRequest.     TryParse(Messages(new Byte[DNSPushWire.MaxPushOctets]),               requestId, destination, NetworkPath.Empty, out _, out _),       Is.True);
                Assert.That(PushDNSRequest.     TryParse(Messages(new Byte[DNSPushWire.MaxPushOctets + 1]),           requestId, destination, NetworkPath.Empty, out _, out _),       Is.False, "16383 octets");
                Assert.That(PushDNSRequest.     TryParse(Messages(Enumerable.Repeat(push, 17).ToArray()),             requestId, destination, NetworkPath.Empty, out _, out _),       Is.False, "17 pushes");

                var oneMessage = new SubscribeDNSRequest(destination, [ subscribe1 ], RequestId: requestId);

                Assert.That(SubscribeDNSResponse.TryParse(oneMessage, DNSPushWire.ResponseData([]),                            destination, NetworkPath.Empty, out _, out _), Is.True,  "no answer for a unidirectional message");
                Assert.That(SubscribeDNSResponse.TryParse(oneMessage, DNSPushWire.ResponseData([ subscribe1, subscribe2 ]),    destination, NetworkPath.Empty, out _, out _), Is.False, "two answers for one message");

            });

        }

        #endregion


        #region (private static) AnswersWithTheMessagesAnswered(CSMS) / Answers(CSMS, Answer) / Answered(Message)

        /// <summary>
        /// Let the CSMS answer every message with a MESSAGE ID with itself, the
        /// QR bit set - and keep the requests it was asked.
        /// </summary>
        private static List<SubscribeDNSRequest> AnswersWithTheMessagesAnswered(TestCSMSNode CSMS)
        {

            var asked = new List<SubscribeDNSRequest>();

            Answers(CSMS, request => {

                lock (asked)
                    asked.Add(request);

                return new SubscribeDNSResponse(request, [.. request.Messages.Where(HasAMessageId).Select(Answered)]);

            });

            return asked;

        }

        /// <summary>
        /// Let the CSMS answer as the given test says: the first handler of an
        /// event is the one asked, and the CSMS may outlive one test.
        /// </summary>
        private static void Answers(TestCSMSNode                                    CSMS,
                                    Func<SubscribeDNSRequest, SubscribeDNSResponse>  Answer)
        {

            lock (answers)
            {

                if (!answers.ContainsKey(CSMS))
                    CSMS.OCPP.IN.OnSubscribeDNS += (timestamp, sender, connection, request, cancellationToken) => {

                        Func<SubscribeDNSRequest, SubscribeDNSResponse> answer;

                        lock (answers)
                            answer = answers[CSMS];

                        return Task.FromResult(answer(request));

                    };

                answers[CSMS] = Answer;

            }

        }

        private static readonly Dictionary<TestCSMSNode, Func<SubscribeDNSRequest, SubscribeDNSResponse>> answers = [];

        private static Boolean HasAMessageId(Byte[] Message)
            => Message[0] != 0 || Message[1] != 0;

        private static Byte[] Answered(Byte[] Message)
        {
            var answer = (Byte[]) Message[..12].Clone();
            answer[2] |= 0x80;
            return answer;
        }

        #endregion

        #region (private static) TakesEveryPush(Station) / Takes(Station, Take)

        /// <summary>
        /// Let the station take every push - and keep the requests it was sent.
        /// </summary>
        private static List<PushDNSRequest> TakesEveryPush(TestChargingStationNode Station)
        {

            var taken = new List<PushDNSRequest>();

            Takes(Station, request => {

                lock (taken)
                    taken.Add(request);

                return new PushDNSResponse(request);

            });

            return taken;

        }

        /// <summary>
        /// Let the station take pushes as the given test says.
        /// </summary>
        private static void Takes(TestChargingStationNode                 Station,
                                  Func<PushDNSRequest, PushDNSResponse>   Take)
        {

            lock (takes)
            {

                if (!takes.ContainsKey(Station))
                    Station.OCPP.IN.OnPushDNS += (timestamp, sender, connection, request, cancellationToken) => {

                        Func<PushDNSRequest, PushDNSResponse> take;

                        lock (takes)
                            take = takes[Station];

                        return Task.FromResult(take(request));

                    };

                takes[Station] = Take;

            }

        }

        private static readonly Dictionary<TestChargingStationNode, Func<PushDNSRequest, PushDNSResponse>> takes = [];

        #endregion

        #region (private static) ResponsesSentBy(Node)

        /// <summary>
        /// The DataTransfer responses the given node sends from now on, as it
        /// made them - with the result a CALLRESULT does not carry.
        /// </summary>
        private static List<DataTransferResponse> ResponsesSentBy(OCPPv2_1.NetworkingNode.OCPPWebSocketAdapterOUT OUT)
        {

            var sent = new List<DataTransferResponse>();

            OUT.OnDataTransferResponseSent += (timestamp, sender, connection, request, response, runtime, result, cancellationToken) => {

                lock (sent)
                    sent.Add(response);

                return Task.CompletedTask;

            };

            return sent;

        }

        /// <summary>
        /// Wait until the given list has a response: the event of a response that
        /// was sent may come after the asker has it.
        /// </summary>
        private static async Task Sent(List<DataTransferResponse> Sent)
        {

            for (var i = 0; i < 100; i++)
            {

                lock (Sent)
                    if (Sent.Count > 0)
                        return;

                await Task.Delay(50);

            }

        }

        #endregion

    }

}
