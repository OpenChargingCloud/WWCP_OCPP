/*
 * Copyright (c) 2014-2025 GraphDefined GmbH <achim.friedland@graphdefined.com>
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

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.LC;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.NetworkingNode;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.OverlayNetworking.OverlayNetwork.Default
{

    /// <summary>
    /// A charging station behind a local controller asks the CSMS for something before it sent a
    /// BootNotification, which is where the CSMS learns a route to the station. The answer goes
    /// back over the connection the request came over and needs no such route.
    /// </summary>
    [TestFixture]
    [NonParallelizable]
    public class CS_2_CSMS_BeforeTheBootNotification : ADefaultOverlayNetwork
    {

        [Test]
        public async Task ARequestBeforeTheBootNotification_IsAnswered()
        {

            Assert.That(chargingStation,  Is.Not.Null);
            Assert.That(CSMS,             Is.Not.Null);

            // Otherwise this test would not ask what it is here to ask.
            Assert.That(CSMS!.Routing.LookupNetworkingNode(chargingStation!.Id, out _),  Is.False, "The CSMS already has a route to the charging station!");

            var response = await chargingStation.SendHeartbeat(RequestTimeout: TimeSpan.FromSeconds(5));

            Assert.That(response.Result.ResultCode,  Is.EqualTo(ResultCode.OK), response.Result.Description);

        }

    }

}
