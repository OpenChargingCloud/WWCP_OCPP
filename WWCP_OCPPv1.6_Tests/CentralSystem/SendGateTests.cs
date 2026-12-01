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

using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv1_6.CP;
using cloud.charging.open.protocols.OCPPv1_6.CS;
using cloud.charging.open.protocols.OCPPv1_6.tests.ChargePoint;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.tests.CentralSystem
{

    /// <summary>
    /// What a central system may not send to the node a message goes to next
    /// stays with it, as of OCPP 2.1 (Node-Connections-Concept.md, section
    /// 3.4, round 2b).
    /// </summary>
    [TestFixture]
    public class SendGateTests : AChargePointTests
    {

        #region WhatTheGateKeepsBack_IsNotSent_AndTheSenderIsToldWhy()

        /// <summary>
        /// A reset the gate keeps back is a security error that says why, and
        /// the gate is given the next node, the action and the payload; without
        /// a gate it goes as ever.
        /// </summary>
        [Test]
        public async Task WhatTheGateKeepsBack_IsNotSent_AndTheSenderIsToldWhy()
        {

            Assert.Multiple(() => {
                Assert.That(testCentralSystem01,  Is.Not.Null);
                Assert.That(chargePoint1,         Is.Not.Null);
            });

            var asked = new ConcurrentQueue<(NetworkingNode_Id NextHop, String Action, JObject? Payload)>();

            async Task<ResetResponse> Reset()

                => await testCentralSystem01!.Reset(
                             Destination:  SourceRouting.To(chargePoint1!.Id),
                             ResetType:    ResetType.Soft
                         );

            try
            {

                testCentralSystem01!.OCPP.OUT.SendGate = (nextHop, action, payload) => {
                    asked.Enqueue((nextHop, action, payload));
                    return "the login of that charge point may only read";
                };

                var keptBack = await Reset();

                Assert.Multiple(() => {

                    Assert.That(keptBack.Result.ResultCode,     Is.EqualTo(ResultCode.SecurityError));
                    Assert.That(keptBack.Result.Description,    Does.Contain("the login of that charge point may only read"));
                    Assert.That(keptBack.Status,                Is.Not.EqualTo(ResetStatus.Accepted));

                    var reset = asked.Single();

                    Assert.That(reset.NextHop,                  Is.EqualTo(chargePoint1!.Id));
                    Assert.That(reset.Action,                   Is.EqualTo("Reset"));
                    Assert.That(reset.Payload?["type"]?.Value<String>(),  Is.EqualTo("Soft"));

                });

            }
            finally
            {
                // The central system outlives this test method.
                testCentralSystem01!.OCPP.OUT.SendGate = null;
            }

            var asEver = await Reset();

            Assert.That(asEver.Status, Is.EqualTo(ResetStatus.Accepted));

        }

        #endregion

    }

}
