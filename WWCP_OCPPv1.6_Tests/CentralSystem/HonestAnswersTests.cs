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

using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv1_6.CP;
using cloud.charging.open.protocols.OCPPv1_6.CS;
using cloud.charging.open.protocols.OCPPv1_6.tests.ChargePoint;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.tests.CentralSystem
{

    /// <summary>
    /// A charge point says "Accepted" only of what it does, as of OCPP 2.1:
    /// whoever builds one on the node says what it does not support, and what a
    /// ChangeAvailability comes to.
    /// </summary>
    [TestFixture]
    public class HonestAnswersTests : AChargePointTests
    {

        #region WhatThisNodeDoesNotSupport_IsAnsweredNotSupported()

        /// <summary>
        /// What the owner of the node says it does not do is answered with a
        /// NotSupported that says why - unless a gate keeps it, which comes
        /// first. Everything else is answered as ever.
        /// </summary>
        [Test]
        public async Task WhatThisNodeDoesNotSupport_IsAnsweredNotSupported()
        {

            Assert.That(testCentralSystem01,  Is.Not.Null);
            Assert.That(chargePoint1,         Is.Not.Null);

            Task<ResetResponse> Reset()
                => testCentralSystem01!.Reset(
                       Destination:  SourceRouting.To(chargePoint1!.Id),
                       ResetType:    ResetType.Soft
                   );

            try
            {

                chargePoint1!.OCPP.IN.NotSupportedHere = (connection, action, payload) => action == "Reset"
                                                                                              ? "this one never restarts"
                                                                                              : null;

                var notSupported  = await Reset();

                chargePoint1.OCPP.IN.RequestGate = (connection, action, payload) => "not for you";

                var forbidden     = await Reset();

                Assert.Multiple(() => {
                    Assert.That(notSupported.Result.ResultCode,   Is.EqualTo(ResultCode.NotSupported));
                    Assert.That(notSupported.Result.Description,  Does.Contain("this one never restarts"));
                    Assert.That(notSupported.Status,              Is.Not.EqualTo(ResetStatus.Accepted));
                    Assert.That(forbidden.   Result.ResultCode,   Is.EqualTo(ResultCode.SecurityError));
                });

            }
            finally
            {
                chargePoint1!.OCPP.IN.RequestGate      = null;
                chargePoint1. OCPP.IN.NotSupportedHere = null;
            }

            Assert.That((await Reset()).Status, Is.EqualTo(ResetStatus.Accepted));

        }

        #endregion

        #region AChangeAvailability_IsTheOwnersToAnswer_AndTheNodesWhereItSaysNothing()

        [Test]
        public async Task AChangeAvailability_IsTheOwnersToAnswer_AndTheNodesWhereItSaysNothing()
        {

            Assert.That(testCentralSystem01,  Is.Not.Null);
            Assert.That(chargePoint1,         Is.Not.Null);

            Task<ChangeAvailabilityResponse> Ask(Availabilities Availability)
                => testCentralSystem01!.ChangeAvailability(
                       Destination:   SourceRouting.To(chargePoint1!.Id),
                       ConnectorId:   Connector_Id.Parse(1),
                       Availability:  Availability
                   );

            chargePoint1!.OnChangeAvailabilityByOwner = (request, cancellationToken) =>
                Task.FromResult<ChangeAvailabilityResponse?>(
                    request.Availability == Availabilities.Inoperative
                        ? new ChangeAvailabilityResponse(request, AvailabilityStatus.Rejected)
                        : null
                );

            try
            {

                var inoperative  = await Ask(Availabilities.Inoperative);
                var operative    = await Ask(Availabilities.Operative);

                Assert.Multiple(() => {
                    Assert.That(inoperative.Status,  Is.EqualTo(AvailabilityStatus.Rejected));
                    Assert.That(operative.  Status,  Is.EqualTo(AvailabilityStatus.Accepted));
                });

            }
            finally
            {
                chargePoint1.OnChangeAvailabilityByOwner = null;
            }

        }

        #endregion

    }

}
