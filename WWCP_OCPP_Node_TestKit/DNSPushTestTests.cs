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

using org.GraphDefined.Vanaheimr.Hermod.SSH;

using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using OCPPv1_6 = cloud.charging.open.protocols.OCPPv1_6;
using OCPPv2_1 = cloud.charging.open.protocols.OCPPv2_1;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node.TestKit
{

    /// <summary>
    /// GetDNSSubscriptions and TestDNSPush of the white paper "DNS Push in
    /// Operation", chapter 5, answered by a node through its bridge, in OCPP 2.1
    /// and 1.6: the inventory Accepted, and what the node refuses before it asks
    /// anybody Rejected with the reason codes of the paper.
    /// </summary>
    /// <remarks>
    /// Nothing here is asked of a name server: "local" is one over TCP, which
    /// carries no DNS Push, and "pushing" one over SSH that takes subscriptions
    /// but is never dialled, as no test here gets that far. A test that does -
    /// subscribed, told and completed - is the station's and the node's, with a
    /// name server of their own.
    /// </remarks>
    public abstract class DNSPushTestTests : ABridgeTests
    {

        #region Data

        private static readonly String  pin        = SshFingerprint.Sha256(SshHostKey.GenerateEd25519().PublicKeyBlob);

        private String                  directory  = "";
        private IBridgedNode?           station;

        #endregion

        #region SetUp / TearDown

        [TearDown]
        public async Task TakeItAwayAgain()
        {

            if (station is not null)
                await station.DisposeAsync();

            station = null;

            TestNodes.Remove(directory);

        }

        /// <summary>
        /// A node with the name server "local" over TCP and - unless not - "pushing"
        /// over SSH, which takes subscriptions.
        /// </summary>
        private IBridgedNode AStation(Boolean WithAPushServer = true)
        {

            directory          = TestNodes.TemporaryDirectory("dns-push-test");

            var configuration  = TestNodes.Offline;

            configuration["dns"] = JObject.Parse($$"""
                                       { "servers": [ { "id": "local",   "address": "127.0.0.1", "port": 53, "transport": "TCP" }
                                                      {{(WithAPushServer ? $$""", { "id": "pushing", "address": "127.0.0.1", "port": 22, "transport": "SSH", "push": true, "ssh": { "hostKeyPins": [ "{{pin}}" ] } }""" : "")}} ],
                                         "maxRetries": 0 }
                                       """);

            return station = Nodes.New(directory, configuration);

        }

        #endregion

        #region (helpers) the requests, in 2.1 and in 1.6

        private Task<OCPPv2_1.CS.GetDNSSubscriptionsResponse> Inventory(String? ServerId = null)

            => station!.Bridge.GetDNSSubscriptions(
                   new OCPPv2_1.CSMS.GetDNSSubscriptionsRequest(
                       SourceRouting.To(station.OCPPv2_1Node.Id),
                       ServerId
                   )
               );

        private Task<OCPPv2_1.CS.TestDNSPushResponse> Test(String   Name,
                                                           String?  Type      = null,
                                                           String?  ServerId  = null)

            => station!.Bridge.TestDNSPush(
                   new OCPPv2_1.CSMS.TestDNSPushRequest(
                       SourceRouting.To(station.OCPPv2_1Node.Id),
                       1,
                       Name,
                       "\"t2\"",
                       Type,
                       ServerId
                   ),
                   (OCPPv2_1.NetworkingNode.INetworkingNode) station.OCPPv2_1Node
               );

        private OCPPv1_6.CS.IChargePointNode ChargePoint
            => (OCPPv1_6.CS.IChargePointNode) station!.OCPPv1_6Node;

        private Task<OCPPv1_6.CP.GetDNSSubscriptionsResponse> Inventory16(UInt32? Server = null)

            => station!.Bridge.GetDNSSubscriptions(
                   new OCPPv1_6.CS.GetDNSSubscriptionsRequest(
                       SourceRouting.To(ChargePoint.Id),
                       Server
                   )
               );

        private Task<OCPPv1_6.CP.TestDNSPushResponse> Test16(String   Name,
                                                             UInt32?  Server  = null)

            => station!.Bridge.TestDNSPush(
                   new OCPPv1_6.CS.TestDNSPushRequest(
                       SourceRouting.To(ChargePoint.Id),
                       1,
                       Name,
                       "\"t2\"",
                       Server: Server
                   ),
                   ChargePoint
               );

        #endregion


        #region TheNodeAnswersBothWithItsDNSClient

        /// <summary>
        /// The OCPP nodes of the node are given the bridge to answer both with, in
        /// 2.1 and in 1.6, and not left to say they have no DNS Push client.
        /// </summary>
        [Test]
        public void TheNodeAnswersBothWithItsDNSClient()
        {

            AStation();

            Assert.Multiple(() => {
                Assert.That(station!.OCPPv2_1Node,                                                      Is.InstanceOf<OCPPv2_1.IDNSPushTestNode>());
                Assert.That(((OCPPv2_1.IDNSPushTestNode) station.OCPPv2_1Node).GetDNSSubscriptionsProcessor,  Is.Not.Null);
                Assert.That(((OCPPv2_1.IDNSPushTestNode) station.OCPPv2_1Node).TestDNSPushProcessor,          Is.Not.Null);
                Assert.That(station.OCPPv1_6Node,                                                       Is.InstanceOf<OCPPv1_6.IDNSPushTestNode>());
                Assert.That(((OCPPv1_6.IDNSPushTestNode) station.OCPPv1_6Node).GetDNSSubscriptionsProcessor,  Is.Not.Null);
                Assert.That(((OCPPv1_6.IDNSPushTestNode) station.OCPPv1_6Node).TestDNSPushProcessor,          Is.Not.Null);
            });

        }

        #endregion

        #region TheInventory_IsAccepted

        /// <summary>
        /// The inventory of a node that holds nothing yet: Accepted, with empty
        /// lists, in both versions; a name server that is not there, UnknownServer.
        /// </summary>
        [Test]
        public async Task TheInventory_IsAccepted()
        {

            AStation();

            var all       = await Inventory();
            var unknown   = await Inventory("192.0.2.53");
            var all16     = await Inventory16();
            var atOne16   = await Inventory16(2);
            var unknown16 = await Inventory16(3);

            Assert.Multiple(() => {

                Assert.That(all.Status,                       Is.EqualTo(OCPPv2_1.GenericStatus.Accepted), all.StatusInfo?.ToString());
                Assert.That(all.Subscriptions,                Is.Empty);
                Assert.That(all.Connections,                  Is.Empty);
                Assert.That(unknown.Status,                   Is.EqualTo(OCPPv2_1.GenericStatus.Rejected));
                Assert.That(unknown.StatusInfo?.ReasonCode,   Is.EqualTo(DNSQueryRefusals.UnknownServer));

                Assert.That(all16.Status,                     Is.EqualTo(OCPPv1_6.GenericStatus.Accepted), all16.ReasonCode);
                Assert.That(all16.Subscriptions,              Is.Empty);
                Assert.That(atOne16.Status,                   Is.EqualTo(OCPPv1_6.GenericStatus.Accepted), atOne16.ReasonCode);
                Assert.That(unknown16.Status,                 Is.EqualTo(OCPPv1_6.GenericStatus.Rejected));
                Assert.That(unknown16.ReasonCode,             Is.EqualTo(DNSQueryRefusals.UnknownServer));

            });

        }

        #endregion

        #region WithoutAPushServer_BothAreDisabledOrHaveNoPushServer

        /// <summary>
        /// A node none of whose name servers takes subscriptions: the inventory
        /// Disabled, a test NoPushServer.
        /// </summary>
        [Test]
        public async Task WithoutAPushServer_BothAreDisabledOrHaveNoPushServer()
        {

            AStation(WithAPushServer: false);

            var inventory    = await Inventory();
            var test         = await Test("probe.example.test");
            var inventory16  = await Inventory16();
            var test16       = await Test16("probe.example.test");

            Assert.Multiple(() => {
                Assert.That(inventory.StatusInfo?.ReasonCode,  Is.EqualTo(DNSQueryRefusals.Disabled));
                Assert.That(test.Status,                       Is.EqualTo(OCPPv2_1.GenericStatus.Rejected));
                Assert.That(test.StatusInfo?.ReasonCode,       Is.EqualTo(DNSPushTestRefusals.NoPushServer));
                Assert.That(inventory16.ReasonCode,            Is.EqualTo(DNSQueryRefusals.Disabled));
                Assert.That(test16.Status,                     Is.EqualTo(OCPPv1_6.GenericStatus.Rejected));
                Assert.That(test16.ReasonCode,                 Is.EqualTo(DNSPushTestRefusals.NoPushServer));
            });

        }

        #endregion

        #region WhereNothingIsAsked_TheReasonCodeSaysWhy

        /// <summary>
        /// What the node refuses before it asks anybody (O20 as far as the node
        /// decides): names nobody subscribes to NotPermitted, a type that is none
        /// InvalidRecordType, a name server that is not there UnknownServer, and one
        /// that takes no subscriptions NoPushServer - in 2.1 by its id, in 1.6 by its
        /// place in dns.servers.
        /// </summary>
        [Test]
        public async Task WhereNothingIsAsked_TheReasonCodeSaysWhy()
        {

            AStation();

            var cases = new (OCPPv2_1.CS.TestDNSPushResponse Response, String ReasonCode)[] {
                            (await Test("192.0.2.1"),                                DNSPushTestRefusals.NotPermitted),
                            (await Test("localhost"),                                DNSPushTestRefusals.NotPermitted),
                            (await Test("printer.local"),                            DNSPushTestRefusals.NotPermitted),
                            (await Test("probe.example.test", Type:     "NOPE"),     DNSQueryRefusals.InvalidRecordType),
                            (await Test("probe.example.test", ServerId: "nope"),     DNSQueryRefusals.UnknownServer),
                            (await Test("probe.example.test", ServerId: "local"),    DNSPushTestRefusals.NoPushServer)
                        };

            var cases16 = new (OCPPv1_6.CP.TestDNSPushResponse Response, String ReasonCode)[] {
                              (await Test16("localhost"),                            DNSPushTestRefusals.NotPermitted),
                              (await Test16("probe.example.test", Server: 3),        DNSQueryRefusals.UnknownServer),
                              (await Test16("probe.example.test", Server: 1),        DNSPushTestRefusals.NoPushServer)
                          };

            Assert.Multiple(() => {

                foreach (var (response, reasonCode) in cases)
                {
                    Assert.That(response.Status,                  Is.EqualTo(OCPPv2_1.GenericStatus.Rejected), reasonCode);
                    Assert.That(response.StatusInfo?.ReasonCode,  Is.EqualTo(reasonCode));
                }

                foreach (var (response, reasonCode) in cases16)
                {
                    Assert.That(response.Status,                  Is.EqualTo(OCPPv1_6.GenericStatus.Rejected), reasonCode);
                    Assert.That(response.ReasonCode,              Is.EqualTo(reasonCode));
                }

                Assert.That(station!.Node.DNSPushTestState,       Is.Null, "nothing was tested");

            });

        }

        #endregion

    }

}
