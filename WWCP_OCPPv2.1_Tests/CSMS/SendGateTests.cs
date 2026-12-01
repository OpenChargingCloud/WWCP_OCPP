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

using Newtonsoft.Json.Linq;

using NUnit.Framework;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.NetworkingNode;
using cloud.charging.open.protocols.OCPPv2_1.tests.ChargingStation;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.CSMS
{

    /// <summary>
    /// What a node may not send to the node a message goes to next stays
    /// with it: the send gate is asked with that node, the action and the
    /// payload before anything goes out (Node-Connections-Concept.md,
    /// section 3.4, round 2b).
    /// </summary>
    [TestFixture]
    public class SendGateTests : AChargingStationTests
    {

        #region WhatTheGateKeepsBack_IsNotSent_AndTheSenderIsToldWhy()

        /// <summary>
        /// A reset the gate keeps back does not reach the charging station, and
        /// the CSMS is told why; what it lets go is sent as ever; a gate that
        /// fails keeps the message back; without a gate everything goes.
        /// </summary>
        [Test]
        public async Task WhatTheGateKeepsBack_IsNotSent_AndTheSenderIsToldWhy()
        {

            Assert.Multiple(() => {
                Assert.That(testCSMS1,        Is.Not.Null);
                Assert.That(chargingStation1, Is.Not.Null);
            });

            var resetsReceived  = new ConcurrentQueue<ResetRequest>();
            var asked           = new ConcurrentQueue<(NetworkingNode_Id NextHop, String Action, JObject? Payload)>();

            OnResetRequestReceivedDelegate resetReceived = (timestamp, sender, connection, request, ct) => {
                resetsReceived.Enqueue(request);
                return Task.CompletedTask;
            };

            async Task<ResetResponse> Reset()

                => await testCSMS1!.Reset(
                             Destination:  SourceRouting.To(chargingStation1!.Id),
                             ResetType:    ResetType.OnIdle
                         );

            async Task<GetVariablesResponse> Read()

                => await testCSMS1!.GetVariables(
                             Destination:   SourceRouting.To(chargingStation1!.Id),
                             VariableData:  [
                                                new GetVariableData(
                                                    Component:  new Component(Name: "SecurityCtrlr"),
                                                    Variable:   new Variable (Name: "OrganizationName")
                                                )
                                            ]
                         );

            chargingStation1!.OCPP.IN.OnResetRequestReceived += resetReceived;

            try
            {

                #region A gate that keeps back what is not read

                testCSMS1!.OCPP.OUT.SendGate = (nextHop, action, payload) => {
                    asked.Enqueue((nextHop, action, payload));
                    return action == "GetVariables" ? null : "the login of that station may only read";
                };

                var keptBack  = await Reset();
                var let       = await Read();

                Assert.Multiple(() => {

                    Assert.That(keptBack.Result.ResultCode,          Is.Not.EqualTo(ResultCode.OK));
                    Assert.That(keptBack.Result.Description,         Does.Contain("the login of that station may only read"));
                    Assert.That(resetsReceived,                      Is.Empty, "The reset reached the charging station.");

                    Assert.That(let.Result.ResultCode,               Is.EqualTo(ResultCode.OK), let.Result.Description);
                    Assert.That(let.Results.First().AttributeStatus, Is.EqualTo(GetVariableStatus.Accepted));

                    var reset = asked.First(question => question.Action == "Reset");

                    Assert.That(reset.NextHop,                       Is.EqualTo(chargingStation1.Id));
                    Assert.That(reset.Payload?["type"]?.Value<String>(),  Is.EqualTo("OnIdle"), "The gate was not given the payload.");

                });

                #endregion

                #region A gate that fails keeps it back

                testCSMS1.OCPP.OUT.SendGate = (nextHop, action, payload) => throw new InvalidOperationException("No idea!");

                var failed = await Reset();

                Assert.Multiple(() => {
                    Assert.That(failed.Result.ResultCode,   Is.Not.EqualTo(ResultCode.OK));
                    Assert.That(failed.Result.Description,  Does.Contain("the send gate failed: No idea!"));
                    Assert.That(resetsReceived,             Is.Empty);
                });

                #endregion

                #region Without a gate everything goes

                testCSMS1.OCPP.OUT.SendGate = null;

                var asEver = await Reset();

                Assert.Multiple(() => {
                    Assert.That(asEver.Result.ResultCode,   Is.EqualTo(ResultCode.OK), asEver.Result.Description);
                    Assert.That(asEver.Status,              Is.EqualTo(ResetStatus.Accepted));
                    Assert.That(resetsReceived.Count,       Is.EqualTo(1));
                });

                #endregion

            }
            finally
            {
                // The CSMS and the charging station outlive this test method.
                testCSMS1!.OCPP.OUT.SendGate = null;
                chargingStation1.OCPP.IN.OnResetRequestReceived -= resetReceived;
            }

        }

        #endregion

    }

}
