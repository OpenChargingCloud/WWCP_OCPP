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

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.ChargingStation
{

    /// <summary>
    /// What a station queues of a kind its node does not send by itself - its
    /// transactions - waits in the node's queue as everything else does, and is
    /// sent by the station's SendQueued (Node-Connections-Concept.md 3.6.10,
    /// round T1).
    /// </summary>
    [TestFixture]
    public class QueuedKindsOfItsOwnTests : AChargingStationTests
    {

        #region AKindOfItsOwn_WaitsWhileHeld_AndIsSentBySendQueued()

        [Test]
        public async Task AKindOfItsOwn_WaitsWhileHeld_AndIsSentBySendQueued()
        {

            var sent = new List<(String Kind, String? Says)>();

            chargingStation1!.HoldOfflineQueue = true;
            chargingStation1.SendQueued        = (message, destination) => {
                                                     lock (sent)
                                                         sent.Add((message.Kind, message.Payload.Value<String>("says")));
                                                     return Task.FromResult(true);
                                                 };

            try
            {

                await chargingStation1.QueueAsync("TransactionEvent", new JObject(new JProperty("says", "started")), QueuedMessageClass.Transaction);

                Assert.Multiple(() => {
                    Assert.That(sent,                                                               Is.Empty, "a held queue sent it");
                    Assert.That(chargingStation1.OfflineQueue.Pending.Select(message => message.Class), Is.EqualTo(new[] { QueuedMessageClass.Transaction }));
                });

                chargingStation1.HoldOfflineQueue = false;

                var taken = await chargingStation1.FlushOfflineQueueAsync();

                Assert.Multiple(() => {
                    Assert.That(taken,                                  Is.EqualTo(1));
                    Assert.That(sent,                                   Is.EqualTo(new[] { ("TransactionEvent", (String?) "started") }));
                    Assert.That(chargingStation1.OfflineQueue.Pending,  Is.Empty);
                });

            }
            finally
            {
                chargingStation1.SendQueued        = null;
                chargingStation1.OfflineQueue      = new();
                chargingStation1.HoldOfflineQueue  = false;
            }

        }

        #endregion

        #region AKindOfItsOwn_NotTaken_StaysQueued()

        [Test]
        public async Task AKindOfItsOwn_NotTaken_StaysQueued()
        {

            var tries = 0;

            chargingStation1!.HoldOfflineQueue = true;
            chargingStation1.SendQueued        = (message, destination) => {
                                                     Interlocked.Increment(ref tries);
                                                     return Task.FromResult(false);
                                                 };

            try
            {

                await chargingStation1.QueueAsync("TransactionEvent", new JObject(new JProperty("says", "started")), QueuedMessageClass.Transaction);

                chargingStation1.HoldOfflineQueue = false;

                var taken = await chargingStation1.FlushOfflineQueueAsync();

                Assert.Multiple(() => {
                    Assert.That(taken,                                        Is.Zero);
                    Assert.That(tries,                                        Is.EqualTo(1));
                    Assert.That(chargingStation1.OfflineQueue.Pending.Count,  Is.EqualTo(1), "what was not taken went");
                });

            }
            finally
            {
                chargingStation1.SendQueued        = null;
                chargingStation1.OfflineQueue      = new();
                chargingStation1.HoldOfflineQueue  = false;
            }

        }

        #endregion

        #region AKindItSendsByItself_IsRefused()

        [Test]
        public void AKindItSendsByItself_IsRefused()
        {

            Assert.Multiple(() => {
                Assert.That(() => chargingStation1!.QueueAsync("SecurityEventNotification", new JObject(), QueuedMessageClass.Evidence), Throws.ArgumentException);
                Assert.That(() => chargingStation1!.QueueAsync("NotifyEvent",               new JObject(), QueuedMessageClass.Ordinary), Throws.ArgumentException);
                Assert.That(chargingStation1!.OfflineQueue.Pending,                                                                        Is.Empty);
            });

        }

        #endregion

    }

}
