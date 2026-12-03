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

using System.Collections.Concurrent;

using NUnit.Framework;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.tests.CPwithCS
{

    /// <summary>
    /// A SEND message for this node - JSON or binary - is held to the rights of
    /// the login or the peer it came from, as a request is, in OCPP 1.6 as in
    /// OCPP 2.1: the login gate is asked before its handler
    /// (Node-Connections-Concept.md, sections 3.4 and 3.6.4). A SEND has no
    /// answer, so what the gate refuses is dropped.
    /// </summary>
    [TestFixture]
    public class SendLoginGateTests : ACPwithCSTests
    {

        #region (private) Send(From, Destination, Path, Action, Payload)

        private static Task Send(TestChargePointNode  From,
                                 SourceRouting        Destination,
                                 NetworkPath          Path,
                                 String               Action,
                                 JObject              Payload)

            => From.OCPP.OUT.SendJSONSendMessage(
                   new OCPP_JSONSendMessage(
                       Timestamp.Now,
                       EventTracking_Id.New,
                       NetworkingMode.Standard,
                       Destination,
                       Path,
                       Request_Id.NewRandom(),
                       Action,
                       Payload
                   )
               );

        #endregion


        #region ASend_IsHeldToTheLoginGate_JSONAndBinary()

        /// <summary>
        /// The login gate of a central system is asked of every SEND message for
        /// it, JSON with its payload and binary without one. A SEND it refuses
        /// reaches no handler; one it lets through is handled as before.
        /// </summary>
        [Test]
        public async Task ASend_IsHeldToTheLoginGate_JSONAndBinary()
        {

            Assert.Multiple(() => {
                Assert.That(centralSystem,  Is.Not.Null);
                Assert.That(chargePoint,    Is.Not.Null);
            });

            var asked      = new ConcurrentQueue<String>();
            var transfers  = new ConcurrentQueue<String>();

            centralSystem!.OCPP.IN.LoginGate = (connection, action, payload) => {

                asked.Enqueue(payload?["vendorId"]?.Value<String>() is String vendorId
                                  ? $"{action}:{vendorId}"
                                  : action);

                return action == "BinaryDataTransfer" || payload?["vendorId"]?.Value<String>() == "GD-REFUSED"
                           ? "Not for this login."
                           : null;

            };

            centralSystem.OCPP.IN.OnDataTransferRequestReceived += (timestamp, sender, connection, request, ct) => {
                transfers.Enqueue(request.VendorId.TextId);
                return Task.CompletedTask;
            };

            try
            {

                var destination  = SourceRouting.To(NetworkingNode_Id.CentralSystem);
                var path         = NetworkPath.From(chargePoint!.Id);

                await Send(chargePoint, destination, path, "DataTransfer", new JObject(new JProperty("vendorId", "GD-REFUSED"), new JProperty("data", "kept back")));
                await Send(chargePoint, destination, path, "DataTransfer", new JObject(new JProperty("vendorId", "GD-ALLOWED"), new JProperty("data", "let through")));

                // A binary SEND of a charge point in the standard networking mode
                // is for the central system too: its destination is read as
                // "CentralSystem", as a JSON one's is, not as "CSMS".
                await chargePoint.OCPP.OUT.SendBinarySendMessage(
                          new OCPP_BinarySendMessage(
                              Timestamp.Now,
                              EventTracking_Id.New,
                              NetworkingMode.Standard,
                              destination,
                              path,
                              Request_Id.NewRandom(),
                              "BinaryDataTransfer",
                              [ 4, 5, 6 ]
                          )
                      );

                var until = DateTime.UtcNow + TimeSpan.FromSeconds(10);

                while ((transfers.IsEmpty || !asked.Contains("BinaryDataTransfer")) && DateTime.UtcNow < until)
                    await Task.Delay(50);

                // A refused one would arrive after the one let through, if at all.
                await Task.Delay(500);

                Assert.Multiple(() => {
                    Assert.That(asked,      Has.Member("DataTransfer:GD-REFUSED"),  "the gate was not asked of a JSON SEND");
                    Assert.That(asked,      Has.Member("DataTransfer:GD-ALLOWED"));
                    Assert.That(asked,      Has.Member("BinaryDataTransfer"),       "the gate was not asked of a binary SEND");
                    Assert.That(transfers,  Is.EqualTo(new[] { "GD-ALLOWED" }),     "a SEND the gate refused was handled");
                });

            }
            finally
            {
                centralSystem.OCPP.IN.LoginGate = null;
            }

        }

        #endregion

    }

}
