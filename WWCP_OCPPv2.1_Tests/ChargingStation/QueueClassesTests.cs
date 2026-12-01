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

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.ChargingStation
{

    /// <summary>
    /// What a charging station keeps for its CSMS is kept in the queue of WWCP_CoreData, by
    /// class (Node-Connections-Concept.md, round 3): a security event is evidence, which goes
    /// last where the queue is full; a monitor's event is ordinary.
    /// </summary>
    [TestFixture]
    public class QueueClassesTests : AChargingStationTests
    {

        #region ASecurityEvent_IsEvidence_AndAMonitorsEvent_IsOrdinary()

        [Test]
        public async Task ASecurityEvent_IsEvidence_AndAMonitorsEvent_IsOrdinary()
        {

            chargingStation1!.HoldOfflineQueue = true;

            try
            {

                await chargingStation1.QueueSecurityEventAsync(
                          SecurityEventType.Parse("KeptAsEvidence"),
                          "a security event"
                      );

                await chargingStation1.QueueEventsAsync([
                          new EventData(
                              EventId:                Event_Id.NewRandom,
                              Timestamp:              Timestamp.Now,
                              Trigger:                EventTriggers.Delta,
                              ActualValue:            "42",
                              EventNotificationType:  EventNotificationType.CustomMonitor,
                              Component:              new Component(Name: "Monitored"),
                              Variable:               new Variable (Name: "Value")
                          )
                      ]);

                var lines = chargingStation1.OfflineQueue.Pending.
                                Select(message => (message.Kind, Class: message.ToJSON()["class"]?.Value<String>())).
                                ToArray();

                Assert.That(lines, Is.EqualTo(new[] {
                    ("SecurityEventNotification", (String?) "evidence"),
                    ("NotifyEvent",               (String?) "ordinary")
                }));

            }
            finally
            {
                chargingStation1.OfflineQueue      = new();
                chargingStation1.HoldOfflineQueue  = false;
            }

        }

        #endregion

    }

}
