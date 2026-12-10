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

using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.DNS;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.DataStructures
{

    /// <summary>
    /// The example of the white paper "DNS over OCPP", section 3.5, octet for
    /// octet: a station asks for the addresses of its NTS-KE server, and is
    /// answered. The four DNS messages were checked with dnspython 2.7.0,
    /// which reads each of them as the paper says and writes the same octets
    /// from the same records; here they are read by Hermod, and the queries
    /// written by it, so that the paper and the code cannot drift apart.
    /// </summary>
    [TestFixture]
    public class ResolveDNSPaperExampleTests
    {

        #region Data

        private const String Request  = """
                                        { "queries": [ "AAABAAABAAAAAAABBG50czEDY3BvB2V4YW1wbGUAAAEAAQAAKRAAAAAAAAAA",
                                                       "AAABAAABAAAAAAABBG50czEDY3BvB2V4YW1wbGUAABwAAQAAKRAAAAAAAAAA" ],
                                          "timeout": 5 }
                                        """;

        private const String Response = """
                                        { "answers": [ "AACBgAABAAEAAAABBG50czEDY3BvB2V4YW1wbGUAAAEAAcAMAAEAAQAADhAABMAAAnsAACkQAAAAAAAAAA==",
                                                       "AACBgAABAAAAAQABBG50czEDY3BvB2V4YW1wbGUAABwAAcARAAYAAQAADhAAJwNuczHAEQpob3N0bWFzdGVywBF4xCWZAAAcIAAADhAAEnUAAAAOEAAAKRAAAAAAAAAA" ] }
                                        """;

        private static readonly Request_Id     requestId    = Request_Id.Parse("19223201");
        private static readonly SourceRouting  destination  = SourceRouting.To(NetworkingNode_Id.Parse("lc1"));

        private static DNSPacket Read(Byte[] Message)

            => DNSPacket.Parse(IPSocket.Zero, IPSocket.Zero, new MemoryStream(Message));

        /// <summary>
        /// The records of the answer and of the authority section of a
        /// response, read as Hermod's DNS client reads them, record by record
        /// (DNSPacket.Parse reads requests, and leaves every record but A and
        /// OPT opaque).
        /// </summary>
        private static (List<IDNSResourceRecord> Answers, List<IDNSResourceRecord> Authority) RecordsOf(Byte[] Message)
        {

            using var stream = new MemoryStream(Message) { Position = 12 };

            var count = (Int32 offset) => Message[offset] << 8 | Message[offset + 1];

            for (var i = 0; i < count(4); i++)
            {
                DNSTools.ExtractName(stream);
                stream.Position += 4;
            }

            var answers    = Enumerable.Range(0, count(6)).Select(_ => DNSInfo.ReadResourceRecord(stream)!).ToList();
            var authority  = Enumerable.Range(0, count(8)).Select(_ => DNSInfo.ReadResourceRecord(stream)!).ToList();

            return (answers, authority);

        }

        private static ResolveDNSRequest TheRequest()
        {
            Assert.That(ResolveDNSRequest.TryParse(JObject.Parse(Request), requestId, destination, NetworkPath.Empty, out var request, out var error), Is.True, error);
            return request!;
        }

        #endregion


        #region TheQueriesAreWhatThePaperSays()

        /// <summary>
        /// Both queries: 45 octets, ID 0, the RD bit, one question for
        /// nts1.cpo.example - type A, then AAAA - and an OPT record offering
        /// 4096 octets; the timeout is 5 seconds.
        /// </summary>
        [Test]
        public void TheQueriesAreWhatThePaperSays()
        {

            var request = TheRequest();

            Assert.That(request.Queries, Has.Count.EqualTo(2));
            Assert.That(request.Timeout, Is.EqualTo(5));

            foreach (var (query, type) in request.Queries.Zip([ DNSResourceRecordTypes.A, DNSResourceRecordTypes.AAAA ]))
            {

                var packet = Read(query);

                Assert.Multiple(() => {
                    Assert.That(query,                                          Has.Length.EqualTo(45));
                    Assert.That(packet.TransactionId,                           Is.EqualTo(0));
                    Assert.That(packet.QueryOrResponse,                         Is.EqualTo(DNSQueryResponse.Query));
                    Assert.That(packet.RecursionDesired,                        Is.True);
                    Assert.That(packet.Questions.Select(q => q.DomainName.FullName.TrimEnd('.')),
                                                                                Is.EqualTo(new[] { "nts1.cpo.example" }));
                    Assert.That(packet.Questions.Single().QueryType,            Is.EqualTo(type));
                    Assert.That(packet.AdditionalRRs.OfType<OPT>().Single().UDPPayloadSize,
                                                                                Is.EqualTo(4096));
                });

            }

        }

        #endregion

        #region HermodWritesTheSameQueries()

        /// <summary>
        /// Hermod writes the same two queries, but for the ID it draws.
        /// </summary>
        [Test]
        public void HermodWritesTheSameQueries()
        {

            var request = TheRequest();

            foreach (var (query, type) in request.Queries.Zip([ DNSResourceRecordTypes.A, DNSResourceRecordTypes.AAAA ]))
            {

                using var stream = new MemoryStream();
                DNSPacket.Query(DNSServiceName.Parse("nts1.cpo.example"), 4096, true, type).Serialize(stream, false, []);

                var written = stream.ToArray();
                written[0]  = 0;
                written[1]  = 0;

                Assert.That(Convert.ToHexString(written), Is.EqualTo(Convert.ToHexString(query)), type.ToString());

            }

        }

        #endregion

        #region TheAnswersAreWhatThePaperSays()

        /// <summary>
        /// The first answer (61 octets): 192.0.2.123 for nts1.cpo.example, for
        /// 3600 seconds. The second (96 octets): no AAAA record - NOERROR, no
        /// answers, and the SOA of cpo.example in the authority section.
        /// </summary>
        [Test]
        public void TheAnswersAreWhatThePaperSays()
        {

            var request = TheRequest();

            Assert.That(ResolveDNSResponse.TryParse(request, JObject.Parse(Response), destination, NetworkPath.Empty, out var response, out var error), Is.True, error);
            Assert.That(response!.Answers, Has.Count.EqualTo(2));

            var a     = Read(response.Answers[0]);
            var aaaa  = Read(response.Answers[1]);
            var ofA   = RecordsOf(response.Answers[0]);
            var ofAAAA = RecordsOf(response.Answers[1]);
            var soa   = ofAAAA.Authority.OfType<SOA>().SingleOrDefault();

            Assert.Multiple(() => {

                Assert.That(response.Answers[0],                                Has.Length.EqualTo(61));
                Assert.That(a.TransactionId,                                    Is.EqualTo(0));
                Assert.That(a.QueryOrResponse,                                  Is.EqualTo(DNSQueryResponse.Response));
                Assert.That(a.RecursionDesired && a.RecursionAvailable,         Is.True);
                Assert.That(a.ResponseCode,                                     Is.EqualTo(DNSResponseCodes.NoError));
                Assert.That(ofA.Answers.OfType<A>().Select(rr => rr.IPv4Address.ToString()),
                                                                                Is.EqualTo(new[] { "192.0.2.123" }));
                Assert.That(ofA.Answers.Single().TimeToLive,                    Is.EqualTo(TimeSpan.FromSeconds(3600)));
                Assert.That(ofA.Authority,                                      Is.Empty);

                Assert.That(response.Answers[1],                                Has.Length.EqualTo(96));
                Assert.That(aaaa.ResponseCode,                                  Is.EqualTo(DNSResponseCodes.NoError));
                Assert.That(aaaa.Questions.Single().QueryType,                  Is.EqualTo(DNSResourceRecordTypes.AAAA));
                Assert.That(ofAAAA.Answers,                                     Is.Empty);
                Assert.That(soa,                                                Is.Not.Null);
                Assert.That(soa?.DomainName.FullName.TrimEnd('.'),              Is.EqualTo("cpo.example"));
                Assert.That(soa?.Server.FullName.TrimEnd('.'),                  Is.EqualTo("ns1.cpo.example"));
                Assert.That(soa?.EMail.ToString(),                              Is.EqualTo("hostmaster@cpo.example"));
                Assert.That(soa?.Serial,                                        Is.EqualTo(2026120601));
                Assert.That(soa?.Minimum,                                       Is.EqualTo(TimeSpan.FromSeconds(3600)));

            });

        }

        #endregion

        #region OverDataTransferTheSameQueriesTravel()

        /// <summary>
        /// Over OCPP 2.0.1 and 1.6 the same object is the data of a
        /// DataTransfer of vendor cloud.charging.open.dns.
        /// </summary>
        [Test]
        public void OverDataTransferTheSameQueriesTravel()
        {

            Assert.That(ResolveDNSWire.TryParseRequestData(JObject.Parse(Request), out var queries, out var timeout, out var via, out var error), Is.True, error);

            Assert.Multiple(() => {
                Assert.That(queries!.Select(Convert.ToHexString), Is.EqualTo(TheRequest().Queries.Select(Convert.ToHexString)));
                Assert.That(timeout,                              Is.EqualTo(5));
                Assert.That(via,                                  Is.Empty);
            });

        }

        #endregion

    }

}
