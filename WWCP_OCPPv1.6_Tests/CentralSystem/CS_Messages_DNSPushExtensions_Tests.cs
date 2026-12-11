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

using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv1_6.tests.ChargePoint;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.tests.CentralSystem
{

    /// <summary>
    /// SubscribeDNS and PushDNS of the white paper "DNS Push for OCPP" over
    /// OCPP 1.6: DataTransfer of the vendor "cloud.charging.open.dns" - a
    /// SubscribeDNS from the charge point to its central system, a PushDNS from
    /// the central system to the charge point - answered by what answers
    /// SubscribeDNS or takes PushDNS before what answers DataTransfer; a
    /// refusal a SecurityError.
    /// </summary>
    [TestFixture]
    public class CS_Messages_DNSPushExtensions_Tests : AChargePointTests
    {

        #region Data

        // SUBSCRIBE example.com A IN, MESSAGE ID 1; UNSUBSCRIBE of it, MESSAGE ID 0
        private static readonly Byte[] subscribe    = Convert.FromBase64String("AAEwAAAAAAAAAAAAAEAAEQdleGFtcGxlA2NvbQAAAQAB");
        private static readonly Byte[] unsubscribe  = Convert.FromBase64String("AAAwAAAAAAAAAAAAAEIAAgAB");

        // PUSH example.com 3600 A 192.0.2.1
        private static readonly Byte[] push         = Convert.FromBase64String("AAAwAAAAAAAAAAAAAEEAGwdleGFtcGxlA2NvbQAAAQABAAAOEAAEwAACAQ==");

        #endregion


        #region ADataTransferOfTheVendorIsAnsweredAsSubscribeDNS()

        [Test]
        public async Task ADataTransferOfTheVendorIsAnsweredAsSubscribeDNS()
        {

            Assert.That(testCentralSystem01,  Is.Not.Null);
            Assert.That(chargePoint1,         Is.Not.Null);

            var asked = new List<(String Asker, IReadOnlyList<Byte[]> Messages)>();

            testCentralSystem01!.OCPP.IN.OnSubscribeDNS = (connection, asker, messages, cancellationToken) => {

                lock (asked)
                    asked.Add((asker, messages));

                return Task.FromResult(new SubscribeDNSOutcome([.. messages.Where(HasAMessageId).Select(Answered)], null));

            };

            var response = await chargePoint1!.OCPP.OUT.DataTransfer(
                                     new DataTransferRequest(
                                         SourceRouting.To(NetworkingNode_Id.CentralSystem),
                                         Vendor_Id. Parse(DNSPushWire.VendorId),
                                         Message_Id.Parse(DNSPushWire.SubscribeDNSMessageId),
                                         DNSPushWire.RequestData([ subscribe, unsubscribe ])
                                     )
                                 );

            Assert.That(response.Status, Is.EqualTo(DataTransferStatus.Accepted), response.Result.Description);
            Assert.That(DNSPushWire.TryParseSubscribeDNSResponseData(response.Data, 2, out var answers, out var error), Is.True, error);

            Assert.Multiple(() => {
                Assert.That(answers!.Single(),                   Is.EqualTo(Answered(subscribe)));
                Assert.That(asked.Single().Asker,                Is.EqualTo(chargePoint1.Id.ToString()));
                Assert.That(asked.Single().Messages,             Has.Count.EqualTo(2));
                Assert.That(asked.Single().Messages[1],          Is.EqualTo(unsubscribe));
            });

        }

        #endregion

        #region ARefusedSubscribeDNSIsASecurityError()

        [Test]
        public async Task ARefusedSubscribeDNSIsASecurityError()
        {

            testCentralSystem01!.OCPP.IN.OnSubscribeDNS = (connection, asker, messages, cancellationToken)
                => Task.FromResult(new SubscribeDNSOutcome(null, "This central system serves no DNS Push."));

            var response = await chargePoint1!.OCPP.OUT.DataTransfer(
                                     new DataTransferRequest(
                                         SourceRouting.To(NetworkingNode_Id.CentralSystem),
                                         Vendor_Id. Parse(DNSPushWire.VendorId),
                                         Message_Id.Parse(DNSPushWire.SubscribeDNSMessageId),
                                         DNSPushWire.RequestData([ subscribe ])
                                     )
                                 );

            Assert.That(response.Result.ResultCode, Is.EqualTo(ResultCode.SecurityError));

        }

        #endregion

        #region AMalformedSubscribeDNSIsAFormationViolation()

        /// <summary>
        /// A SubscribeDNS whose data cannot be read - more than 16 messages - is
        /// answered as a FormationViolation, and what answers SubscribeDNS is not
        /// asked.
        /// </summary>
        [Test]
        public async Task AMalformedSubscribeDNSIsAFormationViolation()
        {

            var asked = 0;

            testCentralSystem01!.OCPP.IN.OnSubscribeDNS = (connection, asker, messages, cancellationToken) => {
                Interlocked.Increment(ref asked);
                return Task.FromResult(new SubscribeDNSOutcome([], null));
            };

            var sent = ResponsesSentBy(testCentralSystem01.OCPP.OUT);

            var response = await chargePoint1!.OCPP.OUT.DataTransfer(
                                     new DataTransferRequest(
                                         SourceRouting.To(NetworkingNode_Id.CentralSystem),
                                         Vendor_Id. Parse(DNSPushWire.VendorId),
                                         Message_Id.Parse(DNSPushWire.SubscribeDNSMessageId),
                                         DNSPushWire.RequestData(Enumerable.Repeat(subscribe, DNSPushWire.MaxMessages + 1))
                                     )
                                 );

            await Sent(sent);

            Assert.Multiple(() => {
                Assert.That(response.Status,                     Is.EqualTo(DataTransferStatus.Rejected));
                Assert.That(sent.Last().Result.ResultCode,       Is.EqualTo(ResultCode.FormationViolation));
                Assert.That(asked,                               Is.Zero);
            });

        }

        #endregion


        #region ADataTransferOfTheVendorIsTakenAsPushDNS_AtTheChargePoint()

        /// <summary>
        /// A PushDNS goes the other way: the central system sends it to the
        /// charge point that dialled it, and the same path of DataTransfer hands
        /// it to what takes PushDNS there.
        /// </summary>
        [Test]
        public async Task ADataTransferOfTheVendorIsTakenAsPushDNS_AtTheChargePoint()
        {

            Assert.That(testCentralSystem01,  Is.Not.Null);
            Assert.That(chargePoint1,         Is.Not.Null);

            var taken = new List<(String Sender, IReadOnlyList<Byte[]> Messages)>();

            chargePoint1!.OCPP.IN.OnPushDNS = (connection, sender, messages, cancellationToken) => {

                lock (taken)
                    taken.Add((sender, messages));

                return Task.FromResult(new PushDNSOutcome(true, null));

            };

            var response = await testCentralSystem01!.OCPP.OUT.DataTransfer(
                                     new DataTransferRequest(
                                         SourceRouting.To(chargePoint1.Id),
                                         Vendor_Id. Parse(DNSPushWire.VendorId),
                                         Message_Id.Parse(DNSPushWire.PushDNSMessageId),
                                         DNSPushWire.RequestData([ push ])
                                     )
                                 );

            Assert.Multiple(() => {
                Assert.That(response.Status,                     Is.EqualTo(DataTransferStatus.Accepted), response.Result.Description);
                Assert.That(taken.Single().Messages.Single(),    Is.EqualTo(push));
                Assert.That(taken.Single().Sender,               Is.EqualTo(NetworkingNode_Id.CentralSystem.ToString()));
            });

        }

        #endregion

        #region ARefusedPushDNSIsASecurityError()

        [Test]
        public async Task ARefusedPushDNSIsASecurityError()
        {

            chargePoint1!.OCPP.IN.OnPushDNS = (connection, sender, messages, cancellationToken)
                => Task.FromResult(new PushDNSOutcome(false, "This charge point subscribed to nothing."));

            var response = await testCentralSystem01!.OCPP.OUT.DataTransfer(
                                     new DataTransferRequest(
                                         SourceRouting.To(chargePoint1.Id),
                                         Vendor_Id. Parse(DNSPushWire.VendorId),
                                         Message_Id.Parse(DNSPushWire.PushDNSMessageId),
                                         DNSPushWire.RequestData([ push ])
                                     )
                                 );

            Assert.That(response.Result.ResultCode, Is.EqualTo(ResultCode.SecurityError));

        }

        #endregion

        #region AMalformedPushDNSIsAFormationViolation()

        /// <summary>
        /// A PushDNS whose data is no JSON object is answered as a
        /// FormationViolation, and what takes PushDNS is not asked.
        /// </summary>
        [Test]
        public async Task AMalformedPushDNSIsAFormationViolation()
        {

            var taken = 0;

            chargePoint1!.OCPP.IN.OnPushDNS = (connection, sender, messages, cancellationToken) => {
                Interlocked.Increment(ref taken);
                return Task.FromResult(new PushDNSOutcome(true, null));
            };

            var sent = ResponsesSentBy(chargePoint1.OCPP.OUT);

            var response = await testCentralSystem01!.OCPP.OUT.DataTransfer(
                                     new DataTransferRequest(
                                         SourceRouting.To(chargePoint1.Id),
                                         Vendor_Id. Parse(DNSPushWire.VendorId),
                                         Message_Id.Parse(DNSPushWire.PushDNSMessageId),
                                         new JObject(new JProperty("messages", "no array"))
                                     )
                                 );

            await Sent(sent);

            Assert.Multiple(() => {
                Assert.That(response.Status,                     Is.EqualTo(DataTransferStatus.Rejected));
                Assert.That(sent.Last().Result.ResultCode,       Is.EqualTo(ResultCode.FormationViolation));
                Assert.That(taken,                               Is.Zero);
            });

        }

        #endregion


        #region (private static) HasAMessageId(Message) / Answered(Message)

        private static Boolean HasAMessageId(Byte[] Message)
            => Message[0] != 0 || Message[1] != 0;

        private static Byte[] Answered(Byte[] Message)
        {
            var answer = Message[..12];
            answer[2] |= 0x80;
            return answer;
        }

        #endregion

        #region (private static) ResponsesSentBy(OUT) / Sent(Sent)

        /// <summary>
        /// The DataTransfer responses the given adapter sends from now on, as it
        /// made them - with the result a CALLRESULT does not carry.
        /// </summary>
        private static List<DataTransferResponse> ResponsesSentBy(OCPPv1_6.NetworkingNode.OCPPWebSocketAdapterOUT OUT)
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
