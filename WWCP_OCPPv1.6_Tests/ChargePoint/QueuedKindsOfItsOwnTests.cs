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

using Newtonsoft.Json.Linq;

using NUnit.Framework;

using cloud.charging.open.protocols.WWCP.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.tests.ChargePoint
{

    /// <summary>
    /// What a charge point queues of a kind its node does not send by itself -
    /// StartTransaction, MeterValues, StopTransaction of its transactions -
    /// waits in the node's queue as its security events do, and is sent by its
    /// SendQueued (Node-Connections-Concept.md 3.6.10, round T1).
    /// </summary>
    [TestFixture]
    public class QueuedKindsOfItsOwnTests : AChargePointTests
    {

        #region AKindOfItsOwn_WaitsWhileHeld_AndIsSentBySendQueued()

        [Test]
        public async Task AKindOfItsOwn_WaitsWhileHeld_AndIsSentBySendQueued()
        {

            var sent = new List<(String Kind, String? Says)>();

            chargePoint1!.HoldOfflineQueue = true;
            chargePoint1.SendQueued        = (message, destination) => {
                                                 lock (sent)
                                                     sent.Add((message.Kind, message.Payload.Value<String>("says")));
                                                 return Task.FromResult(true);
                                             };

            try
            {

                await chargePoint1.QueueAsync("StartTransaction", new JObject(new JProperty("says", "started")), QueuedMessageClass.Transaction);
                await chargePoint1.QueueAsync("StopTransaction",  new JObject(new JProperty("says", "stopped")), QueuedMessageClass.Transaction);

                Assert.Multiple(() => {
                    Assert.That(sent,                                                               Is.Empty, "a held queue sent it");
                    Assert.That(chargePoint1.OfflineQueue.Pending.Select(message => message.Class), Is.EqualTo(new[] { QueuedMessageClass.Transaction, QueuedMessageClass.Transaction }));
                });

                chargePoint1.HoldOfflineQueue = false;

                var taken = await chargePoint1.FlushOfflineQueueAsync();

                Assert.Multiple(() => {
                    Assert.That(taken,                              Is.EqualTo(2));
                    Assert.That(sent,                               Is.EqualTo(new[] { ("StartTransaction", (String?) "started"), ("StopTransaction", (String?) "stopped") }));
                    Assert.That(chargePoint1.OfflineQueue.Pending,  Is.Empty);
                });

            }
            finally
            {
                chargePoint1.SendQueued        = null;
                chargePoint1.OfflineQueue      = new();
                chargePoint1.HoldOfflineQueue  = false;
            }

        }

        #endregion

        #region AKindOfItsOwn_NotTaken_StaysQueued_AndHoldsUpWhatComesAfter()

        [Test]
        public async Task AKindOfItsOwn_NotTaken_StaysQueued_AndHoldsUpWhatComesAfter()
        {

            var tries = new List<String>();

            chargePoint1!.HoldOfflineQueue = true;
            chargePoint1.SendQueued        = (message, destination) => {
                                                 lock (tries)
                                                     tries.Add(message.Kind);
                                                 return Task.FromResult(false);
                                             };

            try
            {

                await chargePoint1.QueueAsync("StartTransaction", new JObject(new JProperty("says", "started")), QueuedMessageClass.Transaction);
                await chargePoint1.QueueAsync("StopTransaction",  new JObject(new JProperty("says", "stopped")), QueuedMessageClass.Transaction);

                chargePoint1.HoldOfflineQueue = false;

                var taken = await chargePoint1.FlushOfflineQueueAsync();

                Assert.Multiple(() => {
                    Assert.That(taken,                                    Is.Zero);
                    Assert.That(tries,                                    Is.EqualTo(new[] { "StartTransaction" }), "what came after the one not taken was tried");
                    Assert.That(chargePoint1.OfflineQueue.Pending.Count,  Is.EqualTo(2), "what was not taken went");
                });

            }
            finally
            {
                chargePoint1.SendQueued        = null;
                chargePoint1.OfflineQueue      = new();
                chargePoint1.HoldOfflineQueue  = false;
            }

        }

        #endregion

        #region ASecurityEvent_IsRefused()

        [Test]
        public void ASecurityEvent_IsRefused()
        {

            Assert.Multiple(() => {
                Assert.That(() => chargePoint1!.QueueAsync("SecurityEventNotification", new JObject(), QueuedMessageClass.Evidence), Throws.ArgumentException);
                Assert.That(chargePoint1!.OfflineQueue.Pending,                                                                        Is.Empty);
            });

        }

        #endregion

    }

}
