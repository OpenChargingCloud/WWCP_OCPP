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

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod.DNS;

using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPP.WebSockets;
using cloud.charging.open.protocols.OCPPv1_6.CS;
using cloud.charging.open.protocols.OCPPv1_6.NetworkingNode;
using cloud.charging.open.protocols.OCPPv1_6.tests.ChargePoint;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.tests.CentralSystem
{

    /// <summary>
    /// Unit tests for a central system sending messages to charge points.
    /// </summary>
    [TestFixture]
    public class CS_Messages_Tests : AChargePointTests
    {

        #region CentralSystem_Reset_Test()

        /// <summary>
        /// A test for sending a reset message to a charge point.
        /// </summary>
        [Test]
        public async Task CentralSystem_Reset_Test()
        {

            Assert.Multiple(() => {
                Assert.That(testCentralSystem01,      Is.Not.Null);
                Assert.That(testBackendWebSockets01,  Is.Not.Null);
                Assert.That(chargePoint1,             Is.Not.Null);
                Assert.That(chargePoint2,             Is.Not.Null);
                Assert.That(chargePoint3,             Is.Not.Null);
            });

            if (testCentralSystem01     is not null &&
                testBackendWebSockets01 is not null &&
                chargePoint1            is not null &&
                chargePoint2            is not null &&
                chargePoint3            is not null)
            {

                var resetRequests = new List<ResetRequest>();

                chargePoint1.OCPP.IN.OnResetRequestReceived += (timestamp, sender, connection, resetRequest, ct) => {
                    resetRequests.Add(resetRequest);
                    return Task.CompletedTask;
                };

                var resetType  = ResetType.Hard;
                var response   = await testCentralSystem01.Reset(
                                           Destination:  SourceRouting.To(chargePoint1.Id),
                                           ResetType:    resetType
                                       );

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,            Is.EqualTo(ResultCode. OK));
                    Assert.That(response.Status,                       Is.EqualTo(ResetStatus.Accepted));

                    Assert.That(resetRequests.Count,                   Is.EqualTo(1));
                    Assert.That(resetRequests.First().DestinationId,   Is.EqualTo(chargePoint1.Id));
                    Assert.That(resetRequests.First().ResetType,       Is.EqualTo(resetType));

                });

            }

        }

        #endregion

        #region CentralSystem_Reset_WhileThePolicyIsEnforced_Test()

        /// <summary>
        /// A charge point whose signature policy is enforced answers a reset
        /// nobody signed with a CALLERROR SecurityError that names the permission
        /// that was missing, and not with a ResetResponse, and tells the central
        /// system of it with a security event (white paper "Signed OCPP Messages
        /// and Signer Roles", section 5.4). All its keys asked for by nobody are
        /// one request, and one event. With the policy off again, the reset is
        /// accepted as before.
        /// </summary>
        [Test]
        public async Task CentralSystem_Reset_WhileThePolicyIsEnforced_Test()
        {

            Assert.Multiple(() => {
                Assert.That(testCentralSystem01,      Is.Not.Null);
                Assert.That(testBackendWebSockets01,  Is.Not.Null);
                Assert.That(chargePoint1,             Is.Not.Null);
            });

            if (testCentralSystem01     is not null &&
                testBackendWebSockets01 is not null &&
                chargePoint1            is not null)
            {

                var policy         = chargePoint1.OCPP.SignaturePolicy;
                var requestErrors  = new System.Collections.Concurrent.ConcurrentQueue<OCPP_JSONRequestErrorMessage>();
                var responses      = new System.Collections.Concurrent.ConcurrentQueue<OCPP_JSONResponseMessage>();
                var securityEvents = new System.Collections.Concurrent.ConcurrentQueue<CP.SecurityEventNotificationRequest>();

                OnSecurityEventNotificationRequestReceivedDelegate securityEventReceived = (timestamp, sender, connection, request, ct) => {
                    securityEvents.Enqueue(request);
                    return Task.CompletedTask;
                };

                async Task Until(Func<Boolean> condition)
                {
                    var patience = DateTime.UtcNow + TimeSpan.FromSeconds(10);
                    while (!condition() && DateTime.UtcNow < patience)
                        await Task.Delay(20);
                }

                OnJSONRequestErrorMessageSentDelegate requestErrorSent = (timestamp, sender, connection, requestError, result, ct) => {
                    requestErrors.Enqueue(requestError);
                    return Task.CompletedTask;
                };

                OnJSONResponseMessageSentDelegate responseSent = (timestamp, sender, connection, response, result, ct) => {
                    responses.Enqueue(response);
                    return Task.CompletedTask;
                };

                chargePoint1.OCPP.OUT.OnJSONRequestErrorMessageSent  += requestErrorSent;
                chargePoint1.OCPP.OUT.OnJSONResponseMessageSent      += responseSent;
                testCentralSystem01.OCPP.IN.OnSecurityEventNotificationRequestReceived += securityEventReceived;

                policy.Mode = cloud.charging.open.protocols.WWCP.MessagePolicyModes.Enforce;

                try
                {

                    var refused  = await testCentralSystem01.Reset(
                                             Destination:  SourceRouting.To(chargePoint1.Id),
                                             ResetType:    ResetType.Hard
                                         );

                    var error    = requestErrors.FirstOrDefault(requestError => requestError.RequestId == refused.Request.RequestId);

                    await Until(() => securityEvents.Count >= 1);

                    var allKeys  = await testCentralSystem01.GetConfiguration(
                                             Destination:  SourceRouting.To(chargePoint1.Id)
                                         );

                    await Until(() => securityEvents.Count >= 2);
                    await Task.Delay(200);   // ...and a third one would be one too many.

                    Assert.Multiple(() => {

                        Assert.That(refused.Result.ResultCode,     Is.EqualTo(ResultCode.SecurityError));
                        Assert.That(refused.Result.Description,    Does.Contain("reset-immediate:run"));
                        Assert.That(refused.Status,                Is.EqualTo(ResetStatus.Rejected));

                        Assert.That(error,                         Is.Not.Null,   "No CALLERROR was sent for the reset nobody signed!");
                        Assert.That(error?.ErrorCode,              Is.EqualTo(ResultCode.SecurityError));
                        Assert.That(error?.ErrorDescription,       Is.EqualTo(refused.Result.Description));

                        Assert.That(responses.Any(response => response.RequestId == refused.Request.RequestId),   Is.False,   "A refused reset was answered with a response, too!");

                        // The central system is told of the reset, and once of the keys nobody may read.
                        Assert.That(allKeys.ConfigurationKeys,                                     Is.Empty);
                        Assert.That(securityEvents.Select(securityEvent => securityEvent.Type),    Is.EqualTo(new[] { SecurityEvent.MessageSignatureMissing, SecurityEvent.MessageSignatureMissing }));
                        Assert.That(securityEvents.First().TechInfo,                               Does.StartWith("Reset: ").And.Contain("reset-immediate:run"));
                        Assert.That(securityEvents.Last(). TechInfo,                               Does.StartWith("GetConfiguration: "));

                    });

                }
                finally
                {
                    policy.Mode = cloud.charging.open.protocols.WWCP.MessagePolicyModes.Off;
                    chargePoint1.OCPP.OUT.OnJSONRequestErrorMessageSent  -= requestErrorSent;
                    chargePoint1.OCPP.OUT.OnJSONResponseMessageSent      -= responseSent;
                    testCentralSystem01.OCPP.IN.OnSecurityEventNotificationRequestReceived -= securityEventReceived;
                }

                var afterwards = await testCentralSystem01.Reset(
                                           Destination:  SourceRouting.To(chargePoint1.Id),
                                           ResetType:    ResetType.Hard
                                       );

                Assert.Multiple(() => {
                    Assert.That(afterwards.Result.ResultCode,   Is.EqualTo(ResultCode.OK));
                    Assert.That(afterwards.Status,              Is.EqualTo(ResetStatus.Accepted));
                });

            }

        }

        #endregion

        #region CentralSystem_Reset_OverAConnectionThatDoesNotAcceptIt_Test()

        /// <summary>
        /// The first step of the decision chain: a charge point whose signature
        /// policy is enforced refuses a reset that came over a connection whose
        /// peer is only asked for its configuration, before anybody asks who
        /// signed it (white paper "Signed OCPP Messages and Signer Roles",
        /// section 5.1).
        /// </summary>
        [Test]
        public async Task CentralSystem_Reset_OverAConnectionThatDoesNotAcceptIt_Test()
        {

            Assert.Multiple(() => {
                Assert.That(testCentralSystem01,      Is.Not.Null);
                Assert.That(testBackendWebSockets01,  Is.Not.Null);
                Assert.That(chargePoint1,             Is.Not.Null);
            });

            if (testCentralSystem01     is not null &&
                testBackendWebSockets01 is not null &&
                chargePoint1            is not null)
            {

                var policy = chargePoint1.OCPP.SignaturePolicy;

                chargePoint1.OCPP.IN.RightsOfConnection = connection => new cloud.charging.open.protocols.WWCP.ConnectionRights("secondary", Actions: [ "GetConfiguration" ]);
                policy.Mode = cloud.charging.open.protocols.WWCP.MessagePolicyModes.Enforce;

                try
                {

                    var refused = await testCentralSystem01.Reset(
                                            Destination:  SourceRouting.To(chargePoint1.Id),
                                            ResetType:    ResetType.Hard
                                        );

                    Assert.Multiple(() => {
                        Assert.That(refused.Result.ResultCode,    Is.EqualTo(ResultCode.SecurityError));
                        Assert.That(refused.Result.Description,   Does.Contain("the rights of the connection 'secondary' do not accept it"));
                        Assert.That(refused.Status,               Is.EqualTo(ResetStatus.Rejected));
                    });

                }
                finally
                {
                    policy.Mode = cloud.charging.open.protocols.WWCP.MessagePolicyModes.Off;
                    chargePoint1.OCPP.IN.RightsOfConnection = null;
                }

                var afterwards = await testCentralSystem01.Reset(
                                           Destination:  SourceRouting.To(chargePoint1.Id),
                                           ResetType:    ResetType.Hard
                                       );

                Assert.That(afterwards.Status, Is.EqualTo(ResetStatus.Accepted));

            }

        }

        #endregion

        #region CentralSystem_Reset_UnknownChargeBox_Test()

        /// <summary>
        /// A test for sending a reset message to a charge point.
        /// </summary>
        [Test]
        public async Task CentralSystem_Reset_UnknownChargeBox_Test()
        {

            Assert.Multiple(() => {
                Assert.That(testCentralSystem01,      Is.Not.Null);
                Assert.That(testBackendWebSockets01,  Is.Not.Null);
                Assert.That(chargePoint1,             Is.Not.Null);
                Assert.That(chargePoint2,             Is.Not.Null);
                Assert.That(chargePoint3,             Is.Not.Null);
            });

            if (testCentralSystem01     is not null &&
                testBackendWebSockets01 is not null &&
                chargePoint1            is not null &&
                chargePoint2            is not null &&
                chargePoint3            is not null)
            {

                var resetRequests = new List<ResetRequest>();

                chargePoint2.OCPP.IN.OnResetRequestReceived += (timestamp, sender, connection, resetRequest, ct) => {
                    resetRequests.Add(resetRequest);
                    return Task.CompletedTask;
                };

                var resetType  = ResetType.Hard;
                var response   = await testCentralSystem01.Reset(
                                           Destination:  SourceRouting.To(chargePoint2.Id),
                                           ResetType:    resetType
                                       );

                Assert.Multiple(() => {

                    // A charge box that is not connected is not reachable, and that is what
                    // the send reports: UnknownClient, naming the node. The status stays
                    // Rejected - the request never left the device, so nothing about the box
                    // itself is known. This is what the v2.1 counterpart asserts too.
                    Assert.That(response.Result.ResultCode,   Is.EqualTo(ResultCode.UnknownClient));
                    Assert.That(response.Result.Description,  Is.EqualTo($"The given networking node '{chargePoint2.Id}' is unknown or unreachable!"));
                    Assert.That(response.Status,              Is.EqualTo(ResetStatus.Rejected));

                    Assert.That(resetRequests.Count,          Is.EqualTo(0));

                });

            }

        }

        #endregion


        #region CentralSystem_ChangeAvailability_Test()

        /// <summary>
        /// A test for sending a change availability message to a charge point.
        /// </summary>
        [Test]
        public async Task CentralSystem_ChangeAvailability_Test()
        {

            Assert.Multiple(() => {
                Assert.That(testCentralSystem01,      Is.Not.Null);
                Assert.That(testBackendWebSockets01,  Is.Not.Null);
                Assert.That(chargePoint1,             Is.Not.Null);
                Assert.That(chargePoint2,             Is.Not.Null);
                Assert.That(chargePoint3,             Is.Not.Null);
            });

            if (testCentralSystem01     is not null &&
                testBackendWebSockets01 is not null &&
                chargePoint1            is not null &&
                chargePoint2            is not null &&
                chargePoint3            is not null)
            {

                var changeAvailabilityRequests = new List<ChangeAvailabilityRequest>();

                chargePoint1.OCPP.IN.OnChangeAvailabilityRequestReceived += (timestamp, sender, connection, changeAvailabilityRequest, ct) => {
                    changeAvailabilityRequests.Add(changeAvailabilityRequest);
                    return Task.CompletedTask;
                };

                var connectorId   = Connector_Id.Parse(1);
                var availability  = Availabilities.Operative;
                var response      = await testCentralSystem01.ChangeAvailability(
                                              Destination:   SourceRouting.To(chargePoint1.Id),
                                              ConnectorId:   connectorId,
                                              Availability:  availability
                                          );

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                         Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                    Is.EqualTo(AvailabilityStatus.Accepted));

                    Assert.That(changeAvailabilityRequests.Count,                   Is.EqualTo(1));
                    Assert.That(changeAvailabilityRequests.First().DestinationId,   Is.EqualTo(chargePoint1.Id));
                    Assert.That(changeAvailabilityRequests.First().ConnectorId,     Is.EqualTo(connectorId));
                    Assert.That(changeAvailabilityRequests.First().Availability,    Is.EqualTo(availability));

                });

            }

        }

        #endregion

        #region CentralSystem_ChangeAvailability_UnknownChargeBox_Test()

        /// <summary>
        /// A test for sending a change availability message to a charge point.
        /// </summary>
        [Test]
        public async Task CentralSystem_ChangeAvailability_UnknownChargeBox_Test()
        {

            Assert.Multiple(() => {
                Assert.That(testCentralSystem01,      Is.Not.Null);
                Assert.That(testBackendWebSockets01,  Is.Not.Null);
                Assert.That(chargePoint1,             Is.Not.Null);
                Assert.That(chargePoint2,             Is.Not.Null);
                Assert.That(chargePoint3,             Is.Not.Null);
            });

            if (testCentralSystem01     is not null &&
                testBackendWebSockets01 is not null &&
                chargePoint1            is not null &&
                chargePoint2            is not null &&
                chargePoint3            is not null)
            {

                var changeAvailabilityRequests = new List<ChangeAvailabilityRequest>();

                chargePoint2.OCPP.IN.OnChangeAvailabilityRequestReceived += (timestamp, sender, connection, changeAvailabilityRequest, ct) => {
                    changeAvailabilityRequests.Add(changeAvailabilityRequest);
                    return Task.CompletedTask;
                };

                var connectorId   = Connector_Id.Parse(1);
                var availability  = Availabilities.Operative;
                var response      = await testCentralSystem01.ChangeAvailability(
                                              Destination:   SourceRouting.To(chargePoint2.Id),
                                              ConnectorId:   connectorId,
                                              Availability:  availability
                                          );

                Assert.Multiple(() => {

                    // A charge box that is not connected is not reachable, and that is what
                    // the send reports: UnknownClient, naming the node. The status stays
                    // Rejected - the request never left the device, so nothing about the box
                    // itself is known. This is what the v2.1 counterpart asserts too.
                    Assert.That(response.Result.ResultCode,         Is.EqualTo(ResultCode.UnknownClient));
                    Assert.That(response.Result.Description,        Is.EqualTo($"The given networking node '{chargePoint2.Id}' is unknown or unreachable!"));
                    Assert.That(response.Status,                    Is.EqualTo(AvailabilityStatus.Rejected));

                    Assert.That(changeAvailabilityRequests.Count,   Is.EqualTo(0));

                });

            }

        }

        #endregion


        #region CentralSystem_GetConfiguration_All_Test()

        /// <summary>
        /// A test for getting the configuration from a charge point.
        /// </summary>
        [Test]
        public async Task CentralSystem_GetConfiguration_All_Test()
        {

            Assert.Multiple(() => {
                Assert.That(testCentralSystem01,      Is.Not.Null);
                Assert.That(testBackendWebSockets01,  Is.Not.Null);
                Assert.That(chargePoint1,             Is.Not.Null);
                Assert.That(chargePoint2,             Is.Not.Null);
                Assert.That(chargePoint3,             Is.Not.Null);
            });

            if (testCentralSystem01     is not null &&
                testBackendWebSockets01 is not null &&
                chargePoint1            is not null &&
                chargePoint2            is not null &&
                chargePoint3            is not null)
            {

                var getConfigurationRequests = new List<GetConfigurationRequest>();

                chargePoint1.OCPP.IN.OnGetConfigurationRequestReceived += (timestamp, sender, connection, getConfigurationRequest, ct) => {
                    getConfigurationRequests.Add(getConfigurationRequest);
                    return Task.CompletedTask;
                };

                var response = await testCentralSystem01.GetConfiguration(
                                         Destination:  SourceRouting.To(chargePoint1.Id)
                                     );

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                       Is.EqualTo(ResultCode.OK));
                    // The standard keys of chapter 9 are there by themselves.
                    Assert.That(response.ConfigurationKeys.Select(configurationKey => configurationKey.Key),
                                Is.SupersetOf(new[] { "HeartbeatInterval", "NumberOfConnectors", "SupportedFeatureProfiles" }));
                    Assert.That(response.UnknownKeys.      Count(),               Is.EqualTo(0));

                    Assert.That(getConfigurationRequests.Count,                   Is.EqualTo(1));
                    Assert.That(getConfigurationRequests.First().DestinationId,   Is.EqualTo(chargePoint1.Id));

                });

            }

        }

        #endregion

        #region CentralSystem_GetConfiguration_ValidKey_Test()

        /// <summary>
        /// A test for getting the configuration from a charge point.
        /// </summary>
        [Test]
        public async Task CentralSystem_GetConfiguration_ValidKey_Test()
        {

            Assert.Multiple(() => {
                Assert.That(testCentralSystem01,      Is.Not.Null);
                Assert.That(testBackendWebSockets01,  Is.Not.Null);
                Assert.That(chargePoint1,             Is.Not.Null);
                Assert.That(chargePoint2,             Is.Not.Null);
                Assert.That(chargePoint3,             Is.Not.Null);
            });

            if (testCentralSystem01     is not null &&
                testBackendWebSockets01 is not null &&
                chargePoint1            is not null &&
                chargePoint2            is not null &&
                chargePoint3            is not null)
            {

                var getConfigurationRequests = new List<GetConfigurationRequest>();

                chargePoint1.OCPP.IN.OnGetConfigurationRequestReceived += (timestamp, sender, connection, getConfigurationRequest, ct) => {
                    getConfigurationRequests.Add(getConfigurationRequest);
                    return Task.CompletedTask;
                };

                var response = await testCentralSystem01.GetConfiguration(
                                         Destination:  SourceRouting.To(chargePoint1.Id),
                                         Keys:         [ "hello" ]
                                     );

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                       Is.EqualTo(ResultCode.OK));
                    Assert.That(response.ConfigurationKeys.Count(),               Is.EqualTo(1));
                    Assert.That(response.UnknownKeys.      Count(),               Is.EqualTo(0));

                    Assert.That(getConfigurationRequests.Count,                   Is.EqualTo(1));
                    Assert.That(getConfigurationRequests.First().DestinationId,   Is.EqualTo(chargePoint1.Id));

                });

            }

        }

        #endregion

        #region CentralSystem_GetConfiguration_UnknownKeys_Test()

        /// <summary>
        /// A test for getting the configuration from a charge point.
        /// </summary>
        [Test]
        public async Task CentralSystem_GetConfiguration_UnknownKeys_Test()
        {

            Assert.Multiple(() => {
                Assert.That(testCentralSystem01,      Is.Not.Null);
                Assert.That(testBackendWebSockets01,  Is.Not.Null);
                Assert.That(chargePoint1,             Is.Not.Null);
                Assert.That(chargePoint2,             Is.Not.Null);
                Assert.That(chargePoint3,             Is.Not.Null);
            });

            if (testCentralSystem01     is not null &&
                testBackendWebSockets01 is not null &&
                chargePoint1            is not null &&
                chargePoint2            is not null &&
                chargePoint3            is not null)
            {

                var getConfigurationRequests = new List<GetConfigurationRequest>();

                chargePoint1.OCPP.IN.OnGetConfigurationRequestReceived += (timestamp, sender, connection, getConfigurationRequest, ct) => {
                    getConfigurationRequests.Add(getConfigurationRequest);
                    return Task.CompletedTask;
                };

                var response = await testCentralSystem01.GetConfiguration(
                                         Destination:  SourceRouting.To(chargePoint1.Id),
                                         Keys:         [ "ABCD", "BCDE" ]
                                     );

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                       Is.EqualTo(ResultCode.OK));
                    Assert.That(response.ConfigurationKeys.Count(),               Is.EqualTo(0));
                    Assert.That(response.UnknownKeys.      Count(),               Is.EqualTo(2));

                    Assert.That(getConfigurationRequests.Count,                   Is.EqualTo(1));
                    Assert.That(getConfigurationRequests.First().DestinationId,   Is.EqualTo(chargePoint1.Id));

                });

            }

        }

        #endregion


        #region CentralSystem_ChangeConfiguration_NoOverwrite_Test()

        /// <summary>
        /// A test for changing the configuration of a charge point.
        /// </summary>
        [Test]
        public async Task CentralSystem_ChangeConfiguration_NoOverwrite_Test()
        {

            Assert.Multiple(() => {
                Assert.That(testCentralSystem01,      Is.Not.Null);
                Assert.That(testBackendWebSockets01,  Is.Not.Null);
                Assert.That(chargePoint1,             Is.Not.Null);
                Assert.That(chargePoint2,             Is.Not.Null);
                Assert.That(chargePoint3,             Is.Not.Null);
            });

            if (testCentralSystem01     is not null &&
                testBackendWebSockets01 is not null &&
                chargePoint1            is not null &&
                chargePoint2            is not null &&
                chargePoint3            is not null)
            {

                var changeConfigurationRequests = new List<ChangeConfigurationRequest>();

                chargePoint1.OCPP.IN.OnChangeConfigurationRequestReceived += (timestamp, sender, connection, changeConfigurationRequest, ct) => {
                    changeConfigurationRequests.Add(changeConfigurationRequest);
                    return Task.CompletedTask;
                };

                var key       = "hello";
                var value     = "world!!!";
                var response  = await testCentralSystem01.ChangeConfiguration(
                                          Destination:  SourceRouting.To(chargePoint1.Id),
                                          Key:          key,
                                          Value:        value
                                      );

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                          Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                     Is.EqualTo(ConfigurationStatus.Rejected));

                    Assert.That(changeConfigurationRequests.Count,                   Is.EqualTo(1));
                    Assert.That(changeConfigurationRequests.First().DestinationId,   Is.EqualTo(chargePoint1.Id));
                    Assert.That(changeConfigurationRequests.First().Key,             Is.EqualTo(key));
                    Assert.That(changeConfigurationRequests.First().Value,           Is.EqualTo(value));

                });

            }

        }

        #endregion

        #region CentralSystem_ChangeConfiguration_Overwrite_Test()

        /// <summary>
        /// A test for changing the configuration of a charge point.
        /// </summary>
        [Test]
        public async Task CentralSystem_ChangeConfiguration_Overwrite_Test()
        {

            Assert.Multiple(() => {
                Assert.That(testCentralSystem01,      Is.Not.Null);
                Assert.That(testBackendWebSockets01,  Is.Not.Null);
                Assert.That(chargePoint1,             Is.Not.Null);
                Assert.That(chargePoint2,             Is.Not.Null);
                Assert.That(chargePoint3,             Is.Not.Null);
            });

            if (testCentralSystem01     is not null &&
                testBackendWebSockets01 is not null &&
                chargePoint1            is not null &&
                chargePoint2            is not null &&
                chargePoint3            is not null)
            {

                var changeConfigurationRequests = new List<ChangeConfigurationRequest>();

                chargePoint1.OCPP.IN.OnChangeConfigurationRequestReceived += (timestamp, sender, connection, changeConfigurationRequest, ct) => {
                    changeConfigurationRequests.Add(changeConfigurationRequest);
                    return Task.CompletedTask;
                };

                var key        = "changeMe";
                var value      = "now!!!";
                var response1  = await testCentralSystem01.ChangeConfiguration(
                                           Destination:  SourceRouting.To(chargePoint1.Id),
                                           Key:          key,
                                           Value:        value
                                       );

                Assert.Multiple(() => {

                    Assert.That(response1.Result.ResultCode,                         Is.EqualTo(ResultCode.OK));
                    Assert.That(response1.Status,                                    Is.EqualTo(ConfigurationStatus.Accepted));

                    Assert.That(changeConfigurationRequests.Count,                   Is.EqualTo(1));
                    Assert.That(changeConfigurationRequests.First().DestinationId,   Is.EqualTo(chargePoint1.Id));
                    Assert.That(changeConfigurationRequests.First().Key,             Is.EqualTo(key));
                    Assert.That(changeConfigurationRequests.First().Value,           Is.EqualTo(value));

                });


                // Validation...

                var getConfigurationRequests = new List<GetConfigurationRequest>();

                chargePoint1.OCPP.IN.OnGetConfigurationRequestReceived += (timestamp, sender, connection, getConfigurationRequest, ct) => {
                    getConfigurationRequests.Add(getConfigurationRequest);
                    return Task.CompletedTask;
                };

                var response2 = await testCentralSystem01.GetConfiguration(
                                          Destination:  SourceRouting.To(chargePoint1.Id),
                                          Keys:         [ key ]
                                      );

                Assert.Multiple(() => {

                    Assert.That(response2.Result.ResultCode,                      Is.EqualTo(ResultCode.OK));
                    Assert.That(response2.ConfigurationKeys.Count(),              Is.EqualTo(1));
                    Assert.That(response2.UnknownKeys.      Count(),              Is.EqualTo(0));
                    Assert.That(response2.ConfigurationKeys.First().Value,        Is.EqualTo(value));

                    Assert.That(getConfigurationRequests.Count,                   Is.EqualTo(1));
                    Assert.That(getConfigurationRequests.First().DestinationId,   Is.EqualTo(chargePoint1.Id));

                });

            }

        }

        #endregion

        #region CentralSystem_ChangeConfiguration_ReadOnly_Test()

        /// <summary>
        /// A test for changing the configuration of a charge point.
        /// </summary>
        [Test]
        public async Task CentralSystem_ChangeConfiguration_ReadOnly_Test()
        {

            Assert.Multiple(() => {
                Assert.That(testCentralSystem01,      Is.Not.Null);
                Assert.That(testBackendWebSockets01,  Is.Not.Null);
                Assert.That(chargePoint1,             Is.Not.Null);
                Assert.That(chargePoint2,             Is.Not.Null);
                Assert.That(chargePoint3,             Is.Not.Null);
            });

            if (testCentralSystem01     is not null &&
                testBackendWebSockets01 is not null &&
                chargePoint1            is not null &&
                chargePoint2            is not null &&
                chargePoint3            is not null)
            {

                var changeConfigurationRequests = new List<ChangeConfigurationRequest>();

                chargePoint1.OCPP.IN.OnChangeConfigurationRequestReceived += (timestamp, sender, connection, changeConfigurationRequest, ct) => {
                    changeConfigurationRequests.Add(changeConfigurationRequest);
                    return Task.CompletedTask;
                };

                var key        = "hello";
                var value      = "hell";
                var response1  = await testCentralSystem01.ChangeConfiguration(
                                           Destination:  SourceRouting.To(chargePoint1.Id),
                                           Key:          key,
                                           Value:        value
                                       );

                Assert.Multiple(() => {

                    Assert.That(response1.Result.ResultCode,                         Is.EqualTo(ResultCode.OK));
                    Assert.That(response1.Status,                                    Is.EqualTo(ConfigurationStatus.Rejected));

                    Assert.That(changeConfigurationRequests.Count,                   Is.EqualTo(1));
                    Assert.That(changeConfigurationRequests.First().DestinationId,   Is.EqualTo(chargePoint1.Id));
                    Assert.That(changeConfigurationRequests.First().Key,             Is.EqualTo(key));
                    Assert.That(changeConfigurationRequests.First().Value,           Is.EqualTo(value));

                });


                // Validation...

                var getConfigurationRequests = new List<GetConfigurationRequest>();

                chargePoint1.OCPP.IN.OnGetConfigurationRequestReceived += (timestamp, sender, connection, getConfigurationRequest, ct) => {
                    getConfigurationRequests.Add(getConfigurationRequest);
                    return Task.CompletedTask;
                };

                var response2  = await testCentralSystem01.GetConfiguration(
                                           Destination:  SourceRouting.To(chargePoint1.Id),
                                           Keys:         [ key ]
                                       );

                Assert.Multiple(() => {

                    Assert.That(response2.Result.ResultCode,                      Is.EqualTo(ResultCode.OK));
                    Assert.That(response2.ConfigurationKeys.Count(),              Is.EqualTo(1));
                    Assert.That(response2.UnknownKeys.      Count(),              Is.EqualTo(0));
                    Assert.That(response2.ConfigurationKeys.First().Value,        Is.EqualTo("world"));

                    Assert.That(getConfigurationRequests.Count,                   Is.EqualTo(1));
                    Assert.That(getConfigurationRequests.First().DestinationId,   Is.EqualTo(chargePoint1.Id));

                });


            }

        }

        #endregion

        #region CentralSystem_ChangeConfiguration_UnknownKey_Test()

        /// <summary>
        /// A key the charge point does not know is not supported, and changing
        /// it does not create it.
        /// </summary>
        [Test]
        public async Task CentralSystem_ChangeConfiguration_UnknownKey_Test()
        {

            Assert.Multiple(() => {
                Assert.That(testCentralSystem01,      Is.Not.Null);
                Assert.That(testBackendWebSockets01,  Is.Not.Null);
                Assert.That(chargePoint1,             Is.Not.Null);
            });

            if (testCentralSystem01     is not null &&
                testBackendWebSockets01 is not null &&
                chargePoint1            is not null)
            {

                var key        = "ABCD";
                var response1  = await testCentralSystem01.ChangeConfiguration(
                                           Destination:  SourceRouting.To(chargePoint1.Id),
                                           Key:          key,
                                           Value:        "1234"
                                       );

                var response2  = await testCentralSystem01.GetConfiguration(
                                           Destination:  SourceRouting.To(chargePoint1.Id),
                                           Keys:         [ key ]
                                       );

                Assert.Multiple(() => {

                    Assert.That(response1.Result.ResultCode,                      Is.EqualTo(ResultCode.OK));
                    Assert.That(response1.Status,                                 Is.EqualTo(ConfigurationStatus.NotSupported));

                    Assert.That(response2.Result.ResultCode,                      Is.EqualTo(ResultCode.OK));
                    Assert.That(response2.ConfigurationKeys,                      Is.Empty);
                    Assert.That(response2.UnknownKeys,                            Is.EqualTo(new[] { key }));

                });

            }

        }

        #endregion

        #region CentralSystem_Configuration_WhileThePolicyIsEnforced_Test()

        /// <summary>
        /// A charge point whose signature policy is enforced neither changes nor
        /// shows a key to a request nobody signed: the key stays as it is, and is
        /// unknown when asked for (white paper "Signed OCPP Messages and Signer
        /// Roles", section 5.3). With the policy off again, both work as before.
        /// </summary>
        [Test]
        public async Task CentralSystem_Configuration_WhileThePolicyIsEnforced_Test()
        {

            Assert.Multiple(() => {
                Assert.That(testCentralSystem01,      Is.Not.Null);
                Assert.That(testBackendWebSockets01,  Is.Not.Null);
                Assert.That(chargePoint1,             Is.Not.Null);
            });

            if (testCentralSystem01     is not null &&
                testBackendWebSockets01 is not null &&
                chargePoint1            is not null)
            {

                var key    = "changeMe";
                var policy = chargePoint1.OCPP.SignaturePolicy;

                policy.Mode = cloud.charging.open.protocols.WWCP.MessagePolicyModes.Enforce;

                try
                {

                    var changed  = await testCentralSystem01.ChangeConfiguration(
                                             Destination:  SourceRouting.To(chargePoint1.Id),
                                             Key:          key,
                                             Value:        "by nobody"
                                         );

                    var named    = await testCentralSystem01.GetConfiguration(
                                             Destination:  SourceRouting.To(chargePoint1.Id),
                                             Keys:         [ key ]
                                         );

                    var all      = await testCentralSystem01.GetConfiguration(
                                             Destination:  SourceRouting.To(chargePoint1.Id)
                                         );

                    Assert.Multiple(() => {

                        Assert.That(changed.Result.ResultCode,          Is.EqualTo(ResultCode.OK));
                        Assert.That(changed.Status,                     Is.EqualTo(ConfigurationStatus.Rejected), "A key was changed by a request nobody signed!");

                        Assert.That(named.Result.ResultCode,            Is.EqualTo(ResultCode.OK));
                        Assert.That(named.ConfigurationKeys,            Is.Empty,                                "A key was shown to a request nobody signed!");
                        Assert.That(named.UnknownKeys,                  Is.EqualTo(new[] { key }));

                        Assert.That(all.Result.ResultCode,              Is.EqualTo(ResultCode.OK));
                        Assert.That(all.ConfigurationKeys,              Is.Empty,                                "The keys were shown to a request nobody signed!");

                    });

                }
                finally
                {
                    policy.Mode = cloud.charging.open.protocols.WWCP.MessagePolicyModes.Off;
                }

                var afterwards  = await testCentralSystem01.GetConfiguration(
                                            Destination:  SourceRouting.To(chargePoint1.Id),
                                            Keys:         [ key ]
                                        );

                var changedNow  = await testCentralSystem01.ChangeConfiguration(
                                            Destination:  SourceRouting.To(chargePoint1.Id),
                                            Key:          key,
                                            Value:        "now!!!"
                                        );

                Assert.Multiple(() => {
                    Assert.That(afterwards.ConfigurationKeys.Count(),               Is.EqualTo(1));
                    Assert.That(afterwards.ConfigurationKeys.First().Value,         Is.Not.EqualTo("by nobody"));
                    Assert.That(changedNow.Status,                                  Is.EqualTo(ConfigurationStatus.Accepted));
                });

            }

        }

        #endregion

        #region CentralSystem_GetConfiguration_WriteOnlyKey_Test()

        /// <summary>
        /// A write-only key is reported without its value, whether it is asked
        /// for by name or along with all the others.
        /// </summary>
        [Test]
        public async Task CentralSystem_GetConfiguration_WriteOnlyKey_Test()
        {

            Assert.Multiple(() => {
                Assert.That(testCentralSystem01,      Is.Not.Null);
                Assert.That(testBackendWebSockets01,  Is.Not.Null);
                Assert.That(chargePoint1,             Is.Not.Null);
            });

            if (testCentralSystem01     is not null &&
                testBackendWebSockets01 is not null &&
                chargePoint1            is not null)
            {

                var response1  = await testCentralSystem01.GetConfiguration(
                                           Destination:  SourceRouting.To(chargePoint1.Id),
                                           Keys:         [ "password" ]
                                       );

                var response2  = await testCentralSystem01.GetConfiguration(
                                           Destination:  SourceRouting.To(chargePoint1.Id)
                                       );

                Assert.Multiple(() => {

                    Assert.That(response1.Result.ResultCode,                      Is.EqualTo(ResultCode.OK));
                    Assert.That(response1.ConfigurationKeys.Count(),              Is.EqualTo(1));
                    Assert.That(response1.ConfigurationKeys.First().Key,          Is.EqualTo("password"));
                    Assert.That(response1.ConfigurationKeys.First().Value,        Is.Null);

                    Assert.That(response2.Result.ResultCode,                      Is.EqualTo(ResultCode.OK));
                    Assert.That(response2.ConfigurationKeys.Single(configurationKey => configurationKey.Key == "password").Value,  Is.Null);
                    Assert.That(response2.ConfigurationKeys.Single(configurationKey => configurationKey.Key == "hello").   Value,  Is.EqualTo("world"));

                });

            }

        }

        #endregion

        #region CentralSystem_ChargePoint_HasNoKeysOfItsOwn_Test()

        /// <summary>
        /// A charge point that is given no configuration keys has none: no
        /// test keys, and no password that anybody could look up.
        /// </summary>
        [Test]
        public async Task CentralSystem_ChargePoint_HasNoKeysOfItsOwn_Test()
        {

            var chargePoint = new ChargePointShowingItsKeys(
                                  NetworkingNode_Id.Parse("CP-NO-KEYS"),
                                  testCentralSystem01?.DNSClient
                              );

            try
            {
                Assert.That(chargePoint.ConfigurationKeys, Is.Empty);
            }
            finally
            {
                await chargePoint.Stop();
            }

        }

        private sealed class ChargePointShowingItsKeys : TestChargePointNode
        {

            public IEnumerable<String> ConfigurationKeys
                => Configuration.Keys;

            public ChargePointShowingItsKeys(NetworkingNode_Id  Id,
                                             IDNSClient?        DNSClient)

                : base(Id,
                       [],
                       DNSClient: DNSClient)

            { }

        }

        #endregion


        #region CentralSystem_TransferTextData_OK_Test()

        /// <summary>
        /// A test for sending custom text data to a charge point.
        /// </summary>
        [Test]
        public async Task CentralSystem_TransferTextData_OK_Test()
        {

            Assert.Multiple(() => {
                Assert.That(testCentralSystem01,      Is.Not.Null);
                Assert.That(testBackendWebSockets01,  Is.Not.Null);
                Assert.That(chargePoint1,             Is.Not.Null);
                Assert.That(chargePoint2,             Is.Not.Null);
                Assert.That(chargePoint3,             Is.Not.Null);
            });

            if (testCentralSystem01     is not null &&
                testBackendWebSockets01 is not null &&
                chargePoint1            is not null &&
                chargePoint2            is not null &&
                chargePoint3            is not null)
            {

                var dataTransferRequests = new List<DataTransferRequest>();

                chargePoint1.OCPP.IN.OnDataTransferRequestReceived += (timestamp, sender, connection, dataTransferRequest, ct) => {
                    dataTransferRequests.Add(dataTransferRequest);
                    return Task.CompletedTask;
                };

                var vendorId   = Vendor_Id.       GraphDefined;
                var messageId  = Message_Id.      Parse       (RandomExtensions.RandomString(10));
                var data       = RandomExtensions.RandomString(40);

                var response   = await testCentralSystem01.TransferData(
                                     Destination:  SourceRouting.To(chargePoint1.Id),
                                     VendorId:     vendorId,
                                     MessageId:    messageId,
                                     Data:         data
                                 );

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                      Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                 Is.EqualTo(DataTransferStatus.Accepted));
                    Assert.That(response.Data,                                   Is.Not.Null);
                    Assert.That(response.Data?.Type,                             Is.EqualTo(JTokenType.String));
                    Assert.That(response.Data?.ToString(),                       Is.EqualTo(data.Reverse()));

                    Assert.That(dataTransferRequests.Count,                      Is.EqualTo(1));
                    Assert.That(dataTransferRequests.First().DestinationId,      Is.EqualTo(chargePoint1.Id));
                    Assert.That(dataTransferRequests.First().VendorId,           Is.EqualTo(vendorId));
                    Assert.That(dataTransferRequests.First().MessageId,          Is.EqualTo(messageId));
                    Assert.That(dataTransferRequests.First().Data?.Type,         Is.EqualTo(JTokenType.String));
                    Assert.That(dataTransferRequests.First().Data?.ToString(),   Is.EqualTo(data));

                });

            }

        }

        #endregion

        #region CentralSystem_TransferJObjectData_OK_Test()

        /// <summary>
        /// A test for sending custom JObject data to a charge point.
        /// </summary>
        [Test]
        public async Task CentralSystem_TransferJObjectData_OK_Test()
        {

            Assert.Multiple(() => {
                Assert.That(testCentralSystem01,      Is.Not.Null);
                Assert.That(testBackendWebSockets01,  Is.Not.Null);
                Assert.That(chargePoint1,             Is.Not.Null);
                Assert.That(chargePoint2,             Is.Not.Null);
                Assert.That(chargePoint3,             Is.Not.Null);
            });

            if (testCentralSystem01     is not null &&
                testBackendWebSockets01 is not null &&
                chargePoint1            is not null &&
                chargePoint2            is not null &&
                chargePoint3            is not null)
            {

                var dataTransferRequests = new List<DataTransferRequest>();

                chargePoint1.OCPP.IN.OnDataTransferRequestReceived += (timestamp, sender, connection, dataTransferRequest, ct) => {
                    dataTransferRequests.Add(dataTransferRequest);
                    return Task.CompletedTask;
                };

                var vendorId   = Vendor_Id. GraphDefined;
                var messageId  = Message_Id.Parse(RandomExtensions.RandomString(10));
                var data       = new JObject(
                                     new JProperty(
                                         "key",
                                         RandomExtensions.RandomString(40)
                                     )
                                 );

                var response   = await testCentralSystem01.TransferData(
                                     Destination:  SourceRouting.To(chargePoint1.Id),
                                     VendorId:     vendorId,
                                     MessageId:    messageId,
                                     Data:         data
                                 );

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                   Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                              Is.EqualTo(DataTransferStatus.Accepted));
                    Assert.That(response.Data,                                                Is.Not.Null);
                    Assert.That(response.Data?.Type,                                          Is.EqualTo(JTokenType.Object));
                    Assert.That(response.Data?["key"]?.Value<String>()?.Reverse(),            Is.EqualTo(data["key"]?.Value<String>()));

                    Assert.That(dataTransferRequests.Count,                                   Is.EqualTo(1));
                    Assert.That(dataTransferRequests.First().DestinationId,                   Is.EqualTo(chargePoint1.Id));
                    Assert.That(dataTransferRequests.First().VendorId,                        Is.EqualTo(vendorId));
                    Assert.That(dataTransferRequests.First().MessageId,                       Is.EqualTo(messageId));
                    Assert.That(dataTransferRequests.First().Data?.Type,                      Is.EqualTo(JTokenType.Object));
                    Assert.That(dataTransferRequests.First().Data?["key"]?.Value<String>(),   Is.EqualTo(data["key"]?.Value<String>()));

                });

            }

        }

        #endregion

        #region CentralSystem_TransferJArrayData_OK_Test()

        /// <summary>
        /// A test for sending custom JArray data to a charge point.
        /// </summary>
        [Test]
        public async Task CentralSystem_TransferJArrayData_OK_Test()
        {

            Assert.Multiple(() => {
                Assert.That(testCentralSystem01,      Is.Not.Null);
                Assert.That(testBackendWebSockets01,  Is.Not.Null);
                Assert.That(chargePoint1,             Is.Not.Null);
                Assert.That(chargePoint2,             Is.Not.Null);
                Assert.That(chargePoint3,             Is.Not.Null);
            });

            if (testCentralSystem01     is not null &&
                testBackendWebSockets01 is not null &&
                chargePoint1            is not null &&
                chargePoint2            is not null &&
                chargePoint3            is not null)
            {

                var dataTransferRequests = new List<DataTransferRequest>();

                chargePoint1.OCPP.IN.OnDataTransferRequestReceived += (timestamp, sender, connection, dataTransferRequest, ct) => {
                    dataTransferRequests.Add(dataTransferRequest);
                    return Task.CompletedTask;
                };

                var vendorId   = Vendor_Id. GraphDefined;
                var messageId  = Message_Id.Parse(RandomExtensions.RandomString(10));
                var data       = new JArray(
                                     RandomExtensions.RandomString(40)
                                 );

                var response   = await testCentralSystem01.TransferData(
                                     Destination:  SourceRouting.To(chargePoint1.Id),
                                     VendorId:     vendorId,
                                     MessageId:    messageId,
                                     Data:         data
                                 );

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                               Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                          Is.EqualTo(DataTransferStatus.Accepted));
                    Assert.That(response.Data,                                            Is.Not.Null);
                    Assert.That(response.Data?.Type,                                      Is.EqualTo(JTokenType.Array));
                    Assert.That(response.Data?[0]?.Value<String>()?.Reverse(),            Is.EqualTo(data[0]?.Value<String>()));

                    Assert.That(dataTransferRequests.Count,                               Is.EqualTo(1));
                    Assert.That(dataTransferRequests.First().DestinationId,               Is.EqualTo(chargePoint1.Id));
                    Assert.That(dataTransferRequests.First().VendorId,                    Is.EqualTo(vendorId));
                    Assert.That(dataTransferRequests.First().MessageId,                   Is.EqualTo(messageId));
                    Assert.That(dataTransferRequests.First().Data?.Type,                  Is.EqualTo(JTokenType.Array));
                    Assert.That(dataTransferRequests.First().Data?[0]?.Value<String>(),   Is.EqualTo(data[0]?.Value<String>()));

                });

            }

        }

        #endregion

        #region CentralSystem_DataTransfer_Rejected_Test()

        /// <summary>
        /// A test for sending custom text data to a charge point, but it is rejected.
        /// </summary>
        [Test]
        public async Task CentralSystem_DataTransfer_Rejected_Test()
        {

            Assert.Multiple(() => {
                Assert.That(testCentralSystem01,      Is.Not.Null);
                Assert.That(testBackendWebSockets01,  Is.Not.Null);
                Assert.That(chargePoint1,             Is.Not.Null);
                Assert.That(chargePoint2,             Is.Not.Null);
                Assert.That(chargePoint3,             Is.Not.Null);
            });

            if (testCentralSystem01     is not null &&
                testBackendWebSockets01 is not null &&
                chargePoint1            is not null &&
                chargePoint2            is not null &&
                chargePoint3            is not null)
            {

                var dataTransferRequests = new List<DataTransferRequest>();

                chargePoint1.OCPP.IN.OnDataTransferRequestReceived += (timestamp, sender, connection, dataTransferRequest, ct) => {
                    dataTransferRequests.Add(dataTransferRequest);
                    return Task.CompletedTask;
                };

                var vendorId   = Vendor_Id. Parse("ACME Inc.");
                var messageId  = Message_Id.Parse("hello");
                var data       = "world!";
                var response   = await testCentralSystem01.TransferData(
                                           Destination:  SourceRouting.To(chargePoint1.Id),
                                           VendorId:     vendorId,
                                           MessageId:    messageId,
                                           Data:         data
                                       );

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                      Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                 Is.EqualTo(DataTransferStatus.UnknownVendorId));
                    Assert.That(response.Data,                                   Is.Null);

                    Assert.That(dataTransferRequests.Count,                      Is.EqualTo(1));
                    Assert.That(dataTransferRequests.First().DestinationId,      Is.EqualTo(chargePoint1.Id));
                    Assert.That(dataTransferRequests.First().VendorId,           Is.EqualTo(vendorId));
                    Assert.That(dataTransferRequests.First().MessageId,          Is.EqualTo(messageId));
                    Assert.That(dataTransferRequests.First().Data?.Type,         Is.EqualTo(JTokenType.String));
                    Assert.That(dataTransferRequests.First().Data?.ToString(),   Is.EqualTo(data));

                });

            }

        }

        #endregion


    }

}
