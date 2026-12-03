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

using System.Collections.Concurrent;

using NUnit.Framework;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.ChargingStation
{

    /// <summary>
    /// A SEND message for this node - JSON or binary - is held to the rights of
    /// the login or the peer it came from, as a request is: the login gate is
    /// asked before its handler (Node-Connections-Concept.md, sections 3.4 and
    /// 3.6.4). A SEND has no answer, so what the gate refuses is dropped.
    /// </summary>
    [TestFixture]
    public class SendLoginGateTests : AChargingStationTests
    {

        #region ASend_IsHeldToTheLoginGate_JSONAndBinary()

        /// <summary>
        /// The login gate of a station is asked of every SEND message for it,
        /// JSON with its payload and binary without one. A SEND it refuses
        /// reaches no handler; one it lets through is handled as before.
        /// </summary>
        [Test]
        public async Task ASend_IsHeldToTheLoginGate_JSONAndBinary()
        {

            Assert.Multiple(() => {
                Assert.That(testCSMS1,         Is.Not.Null);
                Assert.That(chargingStation1,  Is.Not.Null);
            });

            var asked      = new ConcurrentQueue<String>();
            var transfers  = new ConcurrentQueue<String>();

            chargingStation1!.OCPP.IN.LoginGate = (connection, action, payload) => {

                asked.Enqueue(payload?["vendorId"]?.Value<String>() is String vendorId
                                  ? $"{action}:{vendorId}"
                                  : action);

                return action == "TestSend" || payload?["vendorId"]?.Value<String>() == "GD-REFUSED"
                           ? "Not for this login."
                           : null;

            };

            chargingStation1.OCPP.IN.OnMessageTransferMessageReceived += (timestamp, sender, connection, message, ct) => {
                transfers.Enqueue(message.VendorId.TextId);
                return Task.CompletedTask;
            };

            var to = SourceRouting.To(chargingStation1.Id);

            await testCSMS1!.OCPP.OUT.MessageTransfer(new MessageTransferMessage(to, Vendor_Id.Parse("GD-REFUSED"), Data: "kept back"));
            await testCSMS1. OCPP.OUT.MessageTransfer(new MessageTransferMessage(to, Vendor_Id.Parse("GD-ALLOWED"), Data: "let through"));

            await testCSMS1. OCPP.OUT.SendBinarySendMessage(
                      new OCPP_BinarySendMessage(Timestamp.Now,
                                                 EventTracking_Id.New,
                                                 NetworkingMode.Standard,
                                                 to,
                                                 NetworkPath.From(testCSMS1.Id),
                                                 Request_Id.NewRandom(),
                                                 "TestSend",
                                                 "Hello world!".ToUTF8Bytes())
                  );

            var until = DateTime.UtcNow + TimeSpan.FromSeconds(10);

            while ((transfers.IsEmpty || !asked.Contains("TestSend")) && DateTime.UtcNow < until)
                await Task.Delay(50);

            // A refused one would arrive after the one let through, if at all.
            await Task.Delay(500);

            Assert.Multiple(() => {
                Assert.That(asked,      Has.Member("MessageTransfer:GD-REFUSED"), "the gate was not asked of a JSON SEND");
                Assert.That(asked,      Has.Member("MessageTransfer:GD-ALLOWED"));
                Assert.That(asked,      Has.Member("TestSend"),                   "the gate was not asked of a binary SEND");
                Assert.That(transfers,  Is.EqualTo(new[] { "GD-ALLOWED" }),       "a SEND the gate refused was handled");
            });

        }

        #endregion

    }

}
