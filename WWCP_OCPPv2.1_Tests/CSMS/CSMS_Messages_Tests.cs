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

using System.Diagnostics;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using NUnit.Framework;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod.DNS;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.NetworkingNode;
using cloud.charging.open.protocols.OCPPv2_1.tests.ChargingStation;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.CSMS
{

    /// <summary>
    /// Unit tests for a CSMS sending messages to charging stations.
    /// </summary>
    [TestFixture]
    public class CSMS_Messages_Tests : AChargingStationTests
    {

        #region Reset_ChargingStation_Test()

        /// <summary>
        /// A test for sending a reset message to a charging station.
        /// </summary>
        [Test]
        public async Task Reset_ChargingStation_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var resetRequests = new ConcurrentList<ResetRequest>();

                chargingStation1.OCPP.IN.OnResetRequestReceived += (timestamp, sender, connection, resetRequest, ct) => {
                    resetRequests.TryAdd(resetRequest);
                    return Task.CompletedTask;
                };

                var resetType  = ResetType.Immediate;
                var response   = await testCSMS1.Reset(
                                           Destination:   SourceRouting.To(chargingStation1.Id),
                                           ResetType:     resetType,
                                           CustomData:    null
                                       );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(ResetStatus.Accepted));

                    Assert.That(resetRequests.Count,                                         Is.EqualTo(1));
                    Assert.That(resetRequests.First().ResetType,                             Is.EqualTo(resetType));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(Reset_ChargingStation_Test)} preconditions failed!");

        }

        #endregion

        #region Reset_UnknownChargingStation_Test()

        /// <summary>
        /// A test for sending a reset message to an unknown charging station.
        /// </summary>
        [Test]
        public async Task Reset_UnknownChargingStation_Test()
        {

            if (testCSMS1                                 is not null &&

                csms1WebSocketJSONRequestsSent            is not null &&
                csms1WebSocketJSONRequestErrorsReceived   is not null &&
                csms1WebSocketJSONResponsesReceived       is not null &&
                csms1WebSocketJSONRequestsReceived        is not null &&
                csms1WebSocketJSONResponsesSent           is not null &&
                csms1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var resetType       = ResetType.Immediate;
                var networkingNode  = NetworkingNode_Id.Parse(404);
                var response        = await testCSMS1.Reset(
                                                Destination:   SourceRouting.To(networkingNode),
                                                ResetType:     resetType,
                                                CustomData:    null
                                            );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                       Is.EqualTo(ResultCode.UnknownClient));
                    Assert.That(response.Result.Description,                      Is.EqualTo($"The given networking node '{networkingNode}' is unknown or unreachable!"));
                    Assert.That(response.Status,                                  Is.EqualTo(ResetStatus.Rejected));

                    Assert.That(csms1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));  // 0, as it never left the device!
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));  // 0, as it never left the device!
                    Assert.That(csms1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(csms1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(Reset_UnknownChargingStation_Test)} preconditions failed!");

        }

        #endregion

        #region Reset_EVSE_Test()

        /// <summary>
        /// A test for sending a reset message to an EVSE of a charging station.
        /// </summary>
        [Test]
        public async Task Reset_EVSE_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var resetRequests = new ConcurrentList<ResetRequest>();

                chargingStation1.OCPP.IN.OnResetRequestReceived += (timestamp, sender, connection, resetRequest, ct) => {
                    resetRequests.TryAdd(resetRequest);
                    return Task.CompletedTask;
                };

                var resetType  = ResetType.Immediate;
                var evseId     = EVSE_Id.  Parse(1);
                var response   = await testCSMS1.Reset(
                                           Destination:   SourceRouting.To(chargingStation1.Id),
                                           ResetType:     resetType,
                                           EVSEId:        evseId,
                                           CustomData:    null
                                       );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(ResetStatus.Accepted));

                    Assert.That(resetRequests.Count,                                         Is.EqualTo(1));
                    Assert.That(resetRequests.First().ResetType,                             Is.EqualTo(resetType));
                    Assert.That(resetRequests.First().EVSEId,                                Is.EqualTo(evseId));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(Reset_EVSE_Test)} preconditions failed!");

        }

        #endregion

        #region Reset_UnknownEVSE_Test()

        /// <summary>
        /// A test for sending a reset message to an unknown EVSE of a charging station.
        /// </summary>
        [Test]
        public async Task Reset_UnknownEVSE_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var resetRequests = new ConcurrentList<ResetRequest>();

                chargingStation1.OCPP.IN.OnResetRequestReceived += (timestamp, sender, connection, resetRequest, ct) => {
                    resetRequests.TryAdd(resetRequest);
                    return Task.CompletedTask;
                };

                var resetType  = ResetType.Immediate;
                var evseId     = EVSE_Id.  Parse(404);
                var response   = await testCSMS1.Reset(
                                           Destination:   SourceRouting.To(chargingStation1.Id),
                                           ResetType:     resetType,
                                           EVSEId:        evseId,
                                           CustomData:    null
                                       );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(ResetStatus.Rejected));

                    Assert.That(resetRequests.Count,                                         Is.EqualTo(1));
                    Assert.That(resetRequests.First().ResetType,                             Is.EqualTo(resetType));
                    Assert.That(resetRequests.First().EVSEId,                                Is.EqualTo(evseId));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(Reset_UnknownEVSE_Test)} preconditions failed!");

        }

        #endregion


        #region UpdateFirmware_Test()

        /// <summary>
        /// A test for updating the firmware of a charging station.
        /// </summary>
        [Test]
        public async Task UpdateFirmware_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var updateFirmwareRequests = new ConcurrentList<UpdateFirmwareRequest>();

                chargingStation1.OCPP.IN.OnUpdateFirmwareRequestReceived += (timestamp, sender, connection, updateFirmwareRequest, ct) => {
                    updateFirmwareRequests.TryAdd(updateFirmwareRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.UpdateFirmware(
                                         Destination:               SourceRouting.To(chargingStation1.Id),
                                         Firmware:                  new Firmware(
                                                                        FirmwareURL:          URL.Parse("https://example.org/fw0001.bin"),
                                                                        RetrieveTimestamp:    Timestamp.Now,
                                                                        InstallTimestamp:     Timestamp.Now,
                                                                        SigningCertificate:   "0x1234",
                                                                        Signature:            "0x5678",
                                                                        CustomData:           null
                                                                    ),
                                         UpdateFirmwareRequestId:   1,
                                         Retries:                   5,
                                         RetryInterval:             TimeSpan.FromMinutes(5),
                                         CustomData:                null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(UpdateFirmwareStatus.Accepted));

                    Assert.That(updateFirmwareRequests.Count,                                Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(UpdateFirmware_Test)} preconditions failed!");

        }

        #endregion

        #region PublishFirmware_Test()

        /// <summary>
        /// A test for publishing a firmware update onto a charging station/local controller.
        /// </summary>
        [Test]
        public async Task PublishFirmware_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var publishFirmwareRequests = new ConcurrentList<PublishFirmwareRequest>();

                chargingStation1.OCPP.IN.OnPublishFirmwareRequestReceived += (timestamp, sender, connection, publishFirmwareRequest, ct) => {
                    publishFirmwareRequests.TryAdd(publishFirmwareRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.PublishFirmware(
                                         Destination:                SourceRouting.To(chargingStation1.Id),
                                         PublishFirmwareRequestId:   1,
                                         DownloadLocation:           URL.Parse("https://example.org/fw0001.bin"),
                                         MD5Checksum:                "0x1234",
                                         Retries:                    5,
                                         RetryInterval:              TimeSpan.FromMinutes(5),
                                         CustomData:                 null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(GenericStatus.Accepted));

                    Assert.That(publishFirmwareRequests.Count,                               Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(PublishFirmware_Test)} preconditions failed!");

        }

        #endregion

        #region UnpublishFirmware_Test()

        /// <summary>
        /// A test for unpublishing a firmware update from a charging station/local controller.
        /// </summary>
        [Test]
        public async Task UnpublishFirmware_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var unpublishFirmwareRequests = new ConcurrentList<UnpublishFirmwareRequest>();

                chargingStation1.OCPP.IN.OnUnpublishFirmwareRequestReceived += (timestamp, sender, connection, unpublishFirmwareRequest, ct) => {
                    unpublishFirmwareRequests.TryAdd(unpublishFirmwareRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.UnpublishFirmware(
                                         Destination:   SourceRouting.To(chargingStation1.Id),
                                         MD5Checksum:   "0x1234",
                                         CustomData:    null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(UnpublishFirmwareStatus.Unpublished));

                    Assert.That(unpublishFirmwareRequests.Count,                             Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(UnpublishFirmware_Test)} preconditions failed!");

        }

        #endregion

        #region GetBaseReport_Test()

        /// <summary>
        /// A test for getting a base report from a charging station.
        /// </summary>
        [Test]
        public async Task GetBaseReport_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var getBaseReportRequests = new ConcurrentList<GetBaseReportRequest>();

                chargingStation1.OCPP.IN.OnGetBaseReportRequestReceived += (timestamp, sender, connection, getBaseReportRequest, ct) => {
                    getBaseReportRequests.TryAdd(getBaseReportRequest);
                    return Task.CompletedTask;
                };

                var notifyReportRequests = new ConcurrentList<CS.NotifyReportRequest>();

                testCSMS1.OCPP.IN.OnNotifyReportRequestReceived += (timestamp, sender, connection, notifyReportRequest, ct) => {
                    notifyReportRequests.TryAdd(notifyReportRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.GetBaseReport(
                                         Destination:              SourceRouting.To(chargingStation1.Id),
                                         GetBaseReportRequestId:   1,
                                         ReportBase:               ReportBase.FullInventory,
                                         CustomData:               null
                                     );

                // The report follows the response, in NotifyReport requests the CSMS answers.
                // The station is told that it sent a part only once sending it is done,
                // and on a loaded runner the answer to it can be in before that; so its
                // own count of what it sent is waited for as well.
                var deadline = Timestamp.Now + TimeSpan.FromSeconds(10);

                while (Timestamp.Now < deadline &&
                       !(notifyReportRequests.Any(notifyReportRequest => notifyReportRequest.ToBeContinued != true) &&
                         chargingStation1WebSocketJSONRequestsSent.     Count == notifyReportRequests.Count &&
                         chargingStation1WebSocketJSONResponsesReceived.Count == notifyReportRequests.Count))
                {
                    await Task.Delay(20);
                }

                var parts = notifyReportRequests.Count;


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(GenericDeviceModelStatus.Accepted));

                    Assert.That(getBaseReportRequests.Count,                                 Is.EqualTo(1));
                    Assert.That(parts,                                                       Is.GreaterThan(0));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(parts));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(parts));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(parts));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(parts));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(GetBaseReport_Test)} preconditions failed!");

        }

        #endregion

        #region GetReport_Test()

        /// <summary>
        /// A test for getting a report from a charging station.
        /// </summary>
        [Test]
        public async Task GetReport_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var getReportRequests = new ConcurrentList<GetReportRequest>();

                chargingStation1.OCPP.IN.OnGetReportRequestReceived += (timestamp, sender, connection, getReportRequest, ct) => {
                    getReportRequests.TryAdd(getReportRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.GetReport(
                                         Destination:          SourceRouting.To(chargingStation1.Id),
                                         GetReportRequestId:   1,
                                         ComponentCriteria:    [
                                                                   ComponentCriteria.Available
                                                               ],
                                         ComponentVariables:   [
                                                                   new ComponentVariable(
                                                                       Component:    new Component(
                                                                                         Name:         "Alert System!",
                                                                                         Instance:     "Alert System #1",
                                                                                         EVSE:         new EVSE(
                                                                                                           Id:            EVSE_Id.     Parse(1),
                                                                                                           ConnectorId:   Connector_Id.Parse(1),
                                                                                                           CustomData:    null
                                                                                                       ),
                                                                                         CustomData:   null
                                                                                     ),
                                                                       Variable:     new Variable(
                                                                                         Name:         "Temperature Sensors",
                                                                                         Instance:     "Temperature Sensor #1",
                                                                                         CustomData:   null
                                                                                     ),
                                                                       CustomData:   null
                                                                   )
                                                               ],
                                         CustomData:           null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    // The charging station has no "Alert System!", so there is nothing to report.
                    Assert.That(response.Status,                                             Is.EqualTo(GenericDeviceModelStatus.EmptyResultSet));

                    Assert.That(getReportRequests.Count,                                     Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(GetReport_Test)} preconditions failed!");

        }

        #endregion

        #region GetLog_Test()

        /// <summary>
        /// A test for getting a log file from a charging station.
        /// </summary>
        [Test]
        public async Task GetLog_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var setMonitoringBaseRequests = new ConcurrentList<GetLogRequest>();

                chargingStation1.OCPP.IN.OnGetLogRequestReceived += (timestamp, sender, connection, setMonitoringBaseRequest, ct) => {
                    setMonitoringBaseRequests.TryAdd(setMonitoringBaseRequest);
                    return Task.CompletedTask;
                };

                // A log with nothing in it is not sent anywhere.
                chargingStation1.StationLog.Add("Something happened!", Timestamp.Now - TimeSpan.FromMinutes(1));

                // Nobody listens there: the upload fails, and the CSMS is told so.
                var uploadStatus = new ConcurrentList<UploadLogStatus>();

                testCSMS1.OCPP.IN.OnLogStatusNotificationRequestReceived += (timestamp, sender, connection, logStatusNotificationRequest, ct) => {
                    uploadStatus.TryAdd(logStatusNotificationRequest.Status);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.GetLog(
                                         Destination:    SourceRouting.To( chargingStation1.Id),
                                         LogType:        LogType.DiagnosticsLog,
                                         LogRequestId:   1,
                                         Log:            new LogParameters(
                                                             RemoteLocation:    URL.Parse("http://127.0.0.1:9/log0001.log"),
                                                             OldestTimestamp:   Timestamp.Now - TimeSpan.FromDays(2),
                                                             LatestTimestamp:   Timestamp.Now,
                                                             CustomData:        null
                                                         ),
                                         CustomData:     null
                                     );


                for (var waited = Stopwatch.StartNew(); uploadStatus.Count < 2 && waited.Elapsed < TimeSpan.FromSeconds(15);)
                    await Task.Delay(20);

                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(LogStatus.Accepted));
                    Assert.That(response.Filename,                                           Is.EqualTo("log0001.log"));
                    Assert.That(uploadStatus.ToArray(),                                           Is.EqualTo(new[] { UploadLogStatus.Uploading, UploadLogStatus.UploadFailure }));

                    Assert.That(setMonitoringBaseRequests.Count,                             Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(2));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(2));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(2));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(2));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(GetLog_Test)} preconditions failed!");

        }

        #endregion


        // Notes: - When no variableInstance is provided, then the default or only instance of a variable is referenced.
        //
        //        - Each variable, in addition to its primary ("Actual") value, can have a set of associated secondary data
        //          that is linked to the same primary variable name and variableInstance.
        //
        //            • Variable characteristics meta-data (read-only)
        //                ◦ Unit of measure(V, W, kW, kWh, etc.)
        //                ◦ Data type(Integer, Decimal, String, Date, OptionList, etc.)
        //                ◦ Lower limit
        //                ◦ Upper limit
        //                ◦ List of allowed values for enumerated variables

        //            • Variable attributes(read-write):
        //                ◦ Actual value
        //                ◦ Target value
        //                ◦ Configured lower limit
        //                ◦ Configured upper limit
        //                ◦ Mutability  (whether the value can be altered or not, e.g.ReadOnly or ReadWrite)
        //                ◦ Persistence (whether the value is preserved in case of a reboot or power loss)
        //
        //        - The CSMS SHALL NOT send more SetVariableData elements in a SetVariablesRequest than reported by the Charging Station via ItemsPerMessageSetVariables.
        //        - When the Charging Station receives a SetVariablesRequest without an attributeType => Actual
        //        - The CSMS SHALL NOT include multiple SetVariableData elements, in a single SetVariablesRequest, with the same
        //          Component, Variable and AttributeType combination. Note that an omitted AttributeType counts as the value Actual.
        //

        #region SetVariables_Tests()

        /// <summary>
        /// Tests for setting variables of a charging station.
        /// </summary>
        [Test]
        public async Task SetVariables_Tests()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var setVariablesRequests = new ConcurrentList<SetVariablesRequest>();

                chargingStation1.OCPP.IN.OnSetVariablesRequestReceived += (timestamp, sender, connection, setLogRequest, ct) => {
                    setVariablesRequests.TryAdd(setLogRequest);
                    return Task.CompletedTask;
                };

                var setVariablesResponse = await testCSMS1.SetVariables(
                                                     Destination:         SourceRouting.To( chargingStation1.Id),
                                                     VariableData:        [

                                                                              #region 1. Known component & component instance...                  [must pass!]

                                                                              new SetVariableData(
                                                                                  Component:           new Component(
                                                                                                           Name:        "SecurityCtrlr",
                                                                                                           Instance:     null,
                                                                                                           CustomData:   null
                                                                                                       ),
                                                                                  Variable:            new Variable(
                                                                                                           Name:        "OrganizationName",
                                                                                                           Instance:     null,
                                                                                                           CustomData:   null
                                                                                                       ),
                                                                                  AttributeValue:      "Open Charging Cloud by GraphDefined GmbH",
                                                                                  OldAttributeValue:   null,
                                                                                  AttributeType:       null,
                                                                                  CustomData:          null
                                                                              ),

                                                                              #endregion

                                                                              #region 2. Unknown component...                                     [must fail!]

                                                                              new SetVariableData(
                                                                                  Component:           new Component(
                                                                                                           Name:        "SecurityCtrlXXXX",
                                                                                                           Instance:    "Alert System!",
                                                                                                           CustomData:   null
                                                                                                       ),
                                                                                  Variable:            new Variable(
                                                                                                           Name:        "OrganizationName",
                                                                                                           Instance:     null,
                                                                                                           CustomData:   null
                                                                                                       ),
                                                                                  AttributeValue:      "Open Charging Cloud by GraphDefined GmbH",
                                                                                  OldAttributeValue:   null,
                                                                                  AttributeType:       null,
                                                                                  CustomData:          null
                                                                              ),

                                                                              #endregion

                                                                              #region 3. Known component, unkown component instance...            [must fail!]

                                                                              new SetVariableData(
                                                                                  Component:           new Component(
                                                                                                           Name:        "SecurityCtrlr",
                                                                                                           Instance:    "Alert System!",
                                                                                                           CustomData:   null
                                                                                                       ),
                                                                                  Variable:            new Variable(
                                                                                                           Name:        "OrganizationName",
                                                                                                           Instance:     null,
                                                                                                           CustomData:   null
                                                                                                       ),
                                                                                  AttributeValue:      "Open Charging Cloud by GraphDefined GmbH",
                                                                                  OldAttributeValue:   null,
                                                                                  AttributeType:       null,
                                                                                  CustomData:          null
                                                                              ),

                                                                              #endregion

                                                                              #region 4. Known component, unknown variable...                     [must fail!]

                                                                              new SetVariableData(
                                                                                  Component:           new Component(
                                                                                                           Name:        "SecurityCtrlr",
                                                                                                           Instance:     null,
                                                                                                           CustomData:   null
                                                                                                       ),
                                                                                  Variable:            new Variable(
                                                                                                           Name:        "Temperature Sensors",
                                                                                                           Instance:     null,
                                                                                                           CustomData:   null
                                                                                                       ),
                                                                                  AttributeValue:      "Open Charging Cloud by GraphDefined GmbH",
                                                                                  OldAttributeValue:   null,
                                                                                  AttributeType:       null,
                                                                                  CustomData:          null
                                                                              ),

                                                                              #endregion

                                                                              #region 5. Known component & variable, unknown variable instance... [must fail!]

                                                                              new SetVariableData(
                                                                                  Component:           new Component(
                                                                                                           Name:        "SecurityCtrlr",
                                                                                                           Instance:     null,
                                                                                                           CustomData:   null
                                                                                                       ),
                                                                                  Variable:            new Variable(
                                                                                                           Name:        "OrganizationName",
                                                                                                           Instance:    "Section31CodeName",
                                                                                                           CustomData:   null
                                                                                                       ),
                                                                                  AttributeValue:      "Open Charging Cloud by GraphDefined GmbH",
                                                                                  OldAttributeValue:   null,
                                                                                  AttributeType:       null,
                                                                                  CustomData:          null
                                                                              )

                                                                              #endregion

                                                                          ],
                                                     CustomData:          null
                                                 );


                Assert.Multiple(() => {

                    Assert.That(setVariablesResponse.Result.ResultCode,                     Is.EqualTo(ResultCode.OK));
                    Assert.That(setVariablesRequests.Count,                                 Is.EqualTo(1));

                    Assert.That(setVariablesResponse.SetVariableResults.Count,              Is.EqualTo(5));

                    var firstResult  = setVariablesResponse.SetVariableResults.First();
                    Assert.That(firstResult. AttributeStatus,                               Is.EqualTo(SetVariableStatus.Accepted));

                    var secondResult = setVariablesResponse.SetVariableResults.Skip(1).First();
                    Assert.That(secondResult.AttributeStatus,                               Is.EqualTo(SetVariableStatus.UnknownComponent));

                    var thirdResult  = setVariablesResponse.SetVariableResults.Skip(2).First();
                    Assert.That(thirdResult. AttributeStatus,                               Is.EqualTo(SetVariableStatus.UnknownComponent));

                    var fourthResult = setVariablesResponse.SetVariableResults.Skip(3).First();
                    Assert.That(fourthResult.AttributeStatus,                               Is.EqualTo(SetVariableStatus.UnknownVariable));

                    var fifthResult  = setVariablesResponse.SetVariableResults.Skip(4).First();
                    Assert.That(fifthResult. AttributeStatus,                               Is.EqualTo(SetVariableStatus.UnknownVariable));

                });

            }

            else
                Assert.Fail($"{nameof(SetVariables_Tests)} preconditions failed!");

        }

        #endregion

        #region SetVariables_Conditional_Tests()

        /// <summary>
        /// Tests for setting variables of a charging station via safe conditional requests.
        /// </summary>
        [Test]
        public async Task SetVariables_Conditional_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var setVariablesRequests = new ConcurrentList<SetVariablesRequest>();

                chargingStation1.OCPP.IN.OnSetVariablesRequestReceived += (timestamp, sender, connection, setLogRequest, ct) => {
                    setVariablesRequests.TryAdd(setLogRequest);
                    return Task.CompletedTask;
                };

                var setVariablesResponse = await testCSMS1.SetVariables(
                                                     Destination:    SourceRouting.To( chargingStation1.Id),
                                                     VariableData:        [

                                                                              #region Correct old value...     [must pass!]

                                                                              new SetVariableData(
                                                                                  Component:           new Component(
                                                                                                           Name:        "SecurityCtrlr",
                                                                                                           Instance:     null,
                                                                                                           CustomData:   null
                                                                                                       ),
                                                                                  Variable:            new Variable(
                                                                                                           Name:        "OrganizationName",
                                                                                                           Instance:     null,
                                                                                                           CustomData:   null
                                                                                                       ),
                                                                                  AttributeValue:      "Open Charging Cloud #1 by GraphDefined GmbH",
                                                                                  OldAttributeValue:   "GraphDefined CSO",
                                                                                  AttributeType:       null,
                                                                                  CustomData:          null
                                                                              ),

                                                                              #endregion

                                                                              #region Outdated old value...    [must fail!]

                                                                              new SetVariableData(
                                                                                  Component:           new Component(
                                                                                                           Name:        "SecurityCtrlr",
                                                                                                           Instance:     null,
                                                                                                           CustomData:   null
                                                                                                       ),
                                                                                  Variable:            new Variable(
                                                                                                           Name:        "OrganizationName",
                                                                                                           Instance:     null,
                                                                                                           CustomData:   null
                                                                                                       ),
                                                                                  AttributeValue:      "Open Charging Cloud #2 by GraphDefined GmbH",
                                                                                  OldAttributeValue:   "GraphDefined CSO",
                                                                                  AttributeType:       null,
                                                                                  CustomData:          null
                                                                              ),

                                                                              #endregion

                                                                              #region Correct updated value... [must pass!]

                                                                              new SetVariableData(
                                                                                  Component:           new Component(
                                                                                                           Name:        "SecurityCtrlr",
                                                                                                           Instance:     null,
                                                                                                           CustomData:   null
                                                                                                       ),
                                                                                  Variable:            new Variable(
                                                                                                           Name:        "OrganizationName",
                                                                                                           Instance:     null,
                                                                                                           CustomData:   null
                                                                                                       ),
                                                                                  AttributeValue:      "Open Charging Cloud #2 by GraphDefined GmbH",
                                                                                  OldAttributeValue:   "Open Charging Cloud #1 by GraphDefined GmbH",
                                                                                  AttributeType:       null,
                                                                                  CustomData:          null
                                                                              ),

                                                                              #endregion

                                                                          ],
                                                     CustomData:          null
                                                 );


                Assert.Multiple(() => {

                    Assert.That(setVariablesResponse.Result.ResultCode,            Is.EqualTo(ResultCode.OK));
                    Assert.That(setVariablesRequests.Count,                        Is.EqualTo(1));


                    Assert.That(setVariablesResponse.SetVariableResults.Count(),   Is.EqualTo(3));

                    var firstResult  = setVariablesResponse.SetVariableResults.First();
                    Assert.That(firstResult. AttributeStatus,                               Is.EqualTo(SetVariableStatus.Accepted));

                    var secondResult = setVariablesResponse.SetVariableResults.Skip(1).First();
                    Assert.That(secondResult.AttributeStatus,                               Is.EqualTo(SetVariableStatus.Rejected));
                    Assert.That(secondResult.AttributeStatusInfo?.ReasonCode,               Is.EqualTo("ValueChanged"));

                    var thirdResult  = setVariablesResponse.SetVariableResults.Skip(2).First();
                    Assert.That(thirdResult. AttributeStatus,                               Is.EqualTo(SetVariableStatus.Accepted));

                });

            }

            else
                Assert.Fail($"{nameof(SetVariables_Conditional_Test)} preconditions failed!");

        }

        #endregion

        #region SetVariables_Conditional_WithinSameRequest_Passes_Test()

        /// <summary>
        /// A test for setting variables of a charging station.
        /// </summary>
        [Test]
        public async Task SetVariables_Conditional_WithinSameRequest_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var setVariablesRequests = new ConcurrentList<SetVariablesRequest>();

                chargingStation1.OCPP.IN.OnSetVariablesRequestReceived += (timestamp, sender, connection, setVariablesRequest, ct) => {
                    setVariablesRequests.TryAdd(setVariablesRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.SetVariables(
                                         Destination:    SourceRouting.To( chargingStation1.Id),
                                         VariableData:   [
                                                             new SetVariableData(
                                                                 AttributeValue:   "123",
                                                                 Component:        new Component(
                                                                                       Name:         "Alert System!",
                                                                                       Instance:     "Alert System #1",
                                                                                       EVSE:         new EVSE(
                                                                                                         Id:            EVSE_Id.     Parse(1),
                                                                                                         ConnectorId:   Connector_Id.Parse(1),
                                                                                                         CustomData:    null
                                                                                                     ),
                                                                                       CustomData:   null
                                                                                   ),
                                                                 Variable:         new Variable(
                                                                                       Name:         "Temperature Sensors",
                                                                                       Instance:     "Temperature Sensor #1",
                                                                                       CustomData:   null
                                                                                   ),
                                                                 AttributeType:    AttributeTypes.Actual,
                                                                 CustomData:       null
                                                             )
                                                         ],
                                         CustomData:     null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));

                    Assert.That(setVariablesRequests.Count,                                  Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(SetVariables_Conditional_WithinSameRequest_Test)} preconditions failed!");

        }

        #endregion

        #region SetVariables_Conditional_WithinSameRequest_Fails_Test()

        /// <summary>
        /// A test for setting variables of a charging station.
        /// </summary>
        [Test]
        public async Task SetVariables_Conditional_WithinSameRequest_Fails_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var setVariablesRequests = new ConcurrentList<SetVariablesRequest>();

                chargingStation1.OCPP.IN.OnSetVariablesRequestReceived += (timestamp, sender, connection, setVariablesRequest, ct) => {
                    setVariablesRequests.TryAdd(setVariablesRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.SetVariables(
                                         Destination:    SourceRouting.To( chargingStation1.Id),
                                         VariableData:   [
                                                             new SetVariableData(
                                                                 AttributeValue:   "123",
                                                                 Component:        new Component(
                                                                                       Name:         "Alert System!",
                                                                                       Instance:     "Alert System #1",
                                                                                       EVSE:         new EVSE(
                                                                                                         Id:            EVSE_Id.     Parse(1),
                                                                                                         ConnectorId:   Connector_Id.Parse(1),
                                                                                                         CustomData:    null
                                                                                                     ),
                                                                                       CustomData:   null
                                                                                   ),
                                                                 Variable:         new Variable(
                                                                                       Name:         "Temperature Sensors",
                                                                                       Instance:     "Temperature Sensor #1",
                                                                                       CustomData:   null
                                                                                   ),
                                                                 AttributeType:    AttributeTypes.Actual,
                                                                 CustomData:       null
                                                             )
                                                         ],
                                         CustomData:     null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));

                    Assert.That(setVariablesRequests.Count,                                  Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));


                });

            }

            else
                Assert.Fail($"{nameof(SetVariables_Conditional_WithinSameRequest_Fails_Test)} preconditions failed!");

        }

        #endregion


        #region GetVariables_Test()

        /// <summary>
        /// A test for getting variables of a charging station.
        /// </summary>
        [Test]
        public async Task GetVariables_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var getVariablesRequests = new ConcurrentList<GetVariablesRequest>();

                chargingStation1.OCPP.IN.OnGetVariablesRequestReceived += (timestamp, sender, connection, getVariablesRequest, ct) => {
                    getVariablesRequests.TryAdd(getVariablesRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.GetVariables(
                                         Destination:    SourceRouting.To(chargingStation1.Id),
                                         VariableData:   [

                                                             new GetVariableData(
                                                                 Component:       new Component(
                                                                                      Name:         "OCPPCommCtrlr"
                                                                                  ),
                                                                 Variable:        new Variable(
                                                                                      Name:         "FileTransferProtocols"
                                                                                  )
                                                             ),

                                                             new GetVariableData(
                                                                 Component:       new Component(
                                                                                      Name:         "SecurityCtrlr"
                                                                                  ),
                                                                 Variable:        new Variable(
                                                                                      Name:         "OrganizationName"
                                                                                  )
                                                             )

                                                             //new GetVariableData(
                                                             //    Component:       new Component(
                                                             //                         Name:         "Alert System!",
                                                             //                         Instance:     "Alert System #1",
                                                             //                         EVSE:         new EVSE(
                                                             //                                           Id:            EVSE_Id.     Parse(1),
                                                             //                                           ConnectorId:   Connector_Id.Parse(1),
                                                             //                                           CustomData:    null
                                                             //                                       ),
                                                             //                         CustomData:   null
                                                             //                     ),
                                                             //    Variable:        new Variable(
                                                             //                         Name:         "Temperature Sensors",
                                                             //                         Instance:     "Temperature Sensor #1",
                                                             //                         CustomData:   null
                                                             //                     ),
                                                             //    AttributeType:   AttributeTypes.Actual,
                                                             //    CustomData:      null
                                                             //)

                                                         ],
                                         CustomData:     null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));

                    Assert.That(getVariablesRequests.Count,                                  Is.EqualTo(1));


                    Assert.That(response.Results.Count, Is.EqualTo(2));

                    var firstResult = response.Results.First();

                    Assert.That(firstResult.AttributeValue, Is.EqualTo("HTTPS,HTTP"));


                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(GetVariables_Test)} preconditions failed!");

        }

        #endregion

        #region GetVariables_WriteOnly_Test()

        /// <summary>
        /// A write-only variable is not read out: the charging station rejects
        /// reading it and sends no value, and answers the other variables of
        /// the same request as usual.
        /// </summary>
        [Test]
        public async Task GetVariables_WriteOnly_Test()
        {

            if (testCSMS1        is not null &&
                chargingStation1 is not null)
            {

                chargingStation1.GetComponentConfigs<SecurityCtrlr>(nameof(SecurityCtrlr)).Single().BasicAuthPassword = "0123456789abcdef";

                var response = await testCSMS1.GetVariables(
                                         Destination:    SourceRouting.To(chargingStation1.Id),
                                         VariableData:   [

                                                             new GetVariableData(
                                                                 Component:   new Component(Name: nameof(SecurityCtrlr)),
                                                                 Variable:    new Variable (Name: "BasicAuthPassword")
                                                             ),

                                                             new GetVariableData(
                                                                 Component:   new Component(Name: nameof(SecurityCtrlr)),
                                                                 Variable:    new Variable (Name: "OrganizationName")
                                                             )

                                                         ]
                                     );

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                      Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Results.Count(),                        Is.EqualTo(2));

                    Assert.That(response.Results.ElementAt(0).AttributeStatus,   Is.EqualTo(GetVariableStatus.Rejected));
                    Assert.That(response.Results.ElementAt(0).AttributeValue,    Is.Null);

                    Assert.That(response.Results.ElementAt(1).AttributeStatus,   Is.EqualTo(GetVariableStatus.Accepted));
                    Assert.That(response.Results.ElementAt(1).AttributeValue,    Is.EqualTo("GraphDefined CSO"));

                });

            }

            else
                Assert.Fail($"{nameof(GetVariables_WriteOnly_Test)} preconditions failed!");

        }

        #endregion

        #region SecurityCtrlr_NoBuiltInCredentials_Test()

        /// <summary>
        /// A charging station is not born with HTTP Basic Authentication
        /// credentials: its identity is its own id, and it has no password
        /// until it is given one.
        /// </summary>
        [Test]
        public void SecurityCtrlr_NoBuiltInCredentials_Test()
        {

            if (chargingStation1 is not null)
            {

                var securityCtrlr = chargingStation1.GetComponentConfigs<SecurityCtrlr>(nameof(SecurityCtrlr)).Single();

                Assert.Multiple(() => {
                    Assert.That(securityCtrlr.Identity,            Is.EqualTo(chargingStation1.Id.ToString()));
                    Assert.That(securityCtrlr.BasicAuthPassword,   Is.Null);
                });

            }

            else
                Assert.Fail($"{nameof(SecurityCtrlr_NoBuiltInCredentials_Test)} preconditions failed!");

        }

        #endregion

        #region BatterySwapStation_SecurityCtrlr_NoBuiltInCredentials_Test()

        /// <summary>
        /// A battery swap station is not born with HTTP Basic Authentication
        /// credentials either.
        /// </summary>
        [Test]
        public async Task BatterySwapStation_SecurityCtrlr_NoBuiltInCredentials_Test()
        {

            var batterySwapStation = new BSS.TestBatterySwapStationNode(
                                         Id:                     NetworkingNode_Id.Parse("GD-BSS001"),
                                         VendorName:             "GraphDefined OEM #1",
                                         Model:                  "VBSS.1",
                                         HTTPAPI_Disabled:       true,
                                         WebAPI_Disabled:        true,
                                         DisableSendHeartbeats:  true,
                                         DNSClient:              testCSMS1?.DNSClient as DNSClient
                                     );

            try
            {

                var securityCtrlr = batterySwapStation.GetComponentConfigs<BSS.SecurityCtrlr>(nameof(BSS.SecurityCtrlr)).Single();

                Assert.Multiple(() => {
                    Assert.That(securityCtrlr.Identity,            Is.EqualTo(batterySwapStation.Id.ToString()));
                    Assert.That(securityCtrlr.BasicAuthPassword,   Is.Null);
                });

            }
            finally
            {
                await batterySwapStation.Stop();
            }

        }

        #endregion


        #region SetMonitoringBase_Test()

        /// <summary>
        /// A test for setting the monitoring base of a charging station.
        /// </summary>
        [Test]
        public async Task SetMonitoringBase_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var setMonitoringBaseRequests = new ConcurrentList<SetMonitoringBaseRequest>();

                chargingStation1.OCPP.IN.OnSetMonitoringBaseRequestReceived += (timestamp, sender, connection, setMonitoringBaseRequest, ct) => {
                    setMonitoringBaseRequests.TryAdd(setMonitoringBaseRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.SetMonitoringBase(
                                         Destination:    SourceRouting.To( chargingStation1.Id),
                                         MonitoringBase:  MonitoringBase.All,
                                         CustomData:      null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));

                    Assert.That(setMonitoringBaseRequests.Count,                             Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(SetMonitoringBase_Test)} preconditions failed!");

        }

        #endregion

        #region GetMonitoringReport_Test()

        /// <summary>
        /// A test for setting the monitoring base of a charging station.
        /// </summary>
        [Test]
        public async Task GetMonitoringReport_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var setMonitoringBaseRequests = new ConcurrentList<GetMonitoringReportRequest>();

                chargingStation1.OCPP.IN.OnGetMonitoringReportRequestReceived += (timestamp, sender, connection, setMonitoringBaseRequest, ct) => {
                    setMonitoringBaseRequests.TryAdd(setMonitoringBaseRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.GetMonitoringReport(
                                         Destination:                    SourceRouting.To(            chargingStation1.Id),
                                         GetMonitoringReportRequestId:   1,
                                         MonitoringCriteria:             new[] {
                                                                             MonitoringCriterion.PeriodicMonitoring
                                                                         },
                                         ComponentVariables:             new[] {
                                                                             new ComponentVariable(
                                                                                 Component:        new Component(
                                                                                                       Name:         "Alert System!",
                                                                                                       Instance:     "Alert System #1",
                                                                                                       EVSE:         new EVSE(
                                                                                                                         Id:            EVSE_Id.     Parse(1),
                                                                                                                         ConnectorId:   Connector_Id.Parse(1),
                                                                                                                         CustomData:    null
                                                                                                                     ),
                                                                                                       CustomData:   null
                                                                                                   ),
                                                                                 Variable:         new Variable(
                                                                                                       Name:         "Temperature Sensors",
                                                                                                       Instance:     "Temperature Sensor #1",
                                                                                                       CustomData:   null
                                                                                                   )
                                                                             )
                                                                         },
                                         CustomData:                     null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(GenericDeviceModelStatus.EmptyResultSet),  "no monitor is set on that component");

                    Assert.That(setMonitoringBaseRequests.Count,                             Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(GetMonitoringReport_Test)} preconditions failed!");

        }

        #endregion

        #region SetMonitoringLevel_Test()

        /// <summary>
        /// A test for setting the monitoring level of a charging station.
        /// </summary>
        [Test]
        public async Task SetMonitoringLevel_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var setMonitoringBaseRequests = new ConcurrentList<SetMonitoringLevelRequest>();

                chargingStation1.OCPP.IN.OnSetMonitoringLevelRequestReceived += (timestamp, sender, connection, setMonitoringBaseRequest, ct) => {
                    setMonitoringBaseRequests.TryAdd(setMonitoringBaseRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.SetMonitoringLevel(
                                         Destination:    SourceRouting.To( chargingStation1.Id),
                                         Severity:            Severities.Informational,
                                         CustomData:          null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(GenericStatus.Accepted));

                    Assert.That(setMonitoringBaseRequests.Count,                             Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(SetMonitoringLevel_Test)} preconditions failed!");

        }

        #endregion

        #region SetVariableMonitoring_Test()

        /// <summary>
        /// A test for creating a variable monitoring at a charging station.
        /// </summary>
        [Test]
        public async Task SetVariableMonitoring_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var setMonitoringBaseRequests = new ConcurrentList<SetVariableMonitoringRequest>();

                chargingStation1.OCPP.IN.OnSetVariableMonitoringRequestReceived += (timestamp, sender, connection, setMonitoringBaseRequest, ct) => {
                    setMonitoringBaseRequests.TryAdd(setMonitoringBaseRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.SetVariableMonitoring(
                                         Destination:    SourceRouting.To( chargingStation1.Id),
                                         MonitoringData:      new[] {
                                                                  new SetMonitoringData(
                                                                      Value:                  23.2M,
                                                                      MonitorType:            MonitorType.Delta,
                                                                      Severity:               Severities.Critical,
                                                                      Component:              new Component(
                                                                                                  Name:         "Alert System!",
                                                                                                  Instance:     "Alert System #1",
                                                                                                  EVSE:         new EVSE(
                                                                                                                    Id:            EVSE_Id.     Parse(1),
                                                                                                                    ConnectorId:   Connector_Id.Parse(1),
                                                                                                                    CustomData:    null
                                                                                                                ),
                                                                                                  CustomData:   null
                                                                                              ),
                                                                      Variable:               new Variable(
                                                                                                  Name:         "Temperature Sensors",
                                                                                                  Instance:     "Temperature Sensor #1",
                                                                                                  CustomData:   null
                                                                                              ),
                                                                      VariableMonitoringId:   VariableMonitoring_Id.NewRandom,
                                                                      Transaction:            true,
                                                                      CustomData:             null
                                                                  )
                                                              },
                                         CustomData:          null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));

                    Assert.That(setMonitoringBaseRequests.Count,                             Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(SetVariableMonitoring_Test)} preconditions failed!");

        }

        #endregion

        #region ClearVariableMonitoring_Test()

        /// <summary>
        /// A test for deleting a variable monitoring from a charging station.
        /// </summary>
        [Test]
        public async Task ClearVariableMonitoring_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var setMonitoringBaseRequests = new ConcurrentList<ClearVariableMonitoringRequest>();

                chargingStation1.OCPP.IN.OnClearVariableMonitoringRequestReceived += (timestamp, sender, connection, setMonitoringBaseRequest, ct) => {
                    setMonitoringBaseRequests.TryAdd(setMonitoringBaseRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.ClearVariableMonitoring(
                                         Destination:    SourceRouting.To(     chargingStation1.Id),
                                         VariableMonitoringIds:   new[] {
                                                                      VariableMonitoring_Id.NewRandom
                                                                  },
                                         CustomData:              null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));

                    Assert.That(setMonitoringBaseRequests.Count,                             Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(ClearVariableMonitoring_Test)} preconditions failed!");

        }

        #endregion

        #region SetNetworkProfile_Test()

        /// <summary>
        /// A test for setting the network profile of a charging station.
        /// </summary>
        [Test]
        public async Task SetNetworkProfile_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var setNetworkProfileRequests = new ConcurrentList<SetNetworkProfileRequest>();

                chargingStation1.OCPP.IN.OnSetNetworkProfileRequestReceived += (timestamp, sender, connection, setNetworkProfileRequest, ct) => {
                    setNetworkProfileRequests.TryAdd(setNetworkProfileRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.SetNetworkProfile(
                                         Destination:    SourceRouting.To(            chargingStation1.Id),
                                         ConfigurationSlot:          1,
                                         NetworkConnectionProfile:   new NetworkConnectionProfile(
                                                                         Version:             OCPPVersion.OCPP201,
                                                                         Transport:           TransportProtocols.JSON,
                                                                         CentralServiceURL:   URL.Parse("https://example.com/OCPPv2.0/"),
                                                                         MessageTimeout:      TimeSpan.FromSeconds(30),
                                                                         SecurityProfile:     SecurityProfiles.SecurityProfile3,
                                                                         NetworkInterface:    NetworkInterface.Wireless1,
                                                                         VPNConfiguration:    new VPNConfiguration(
                                                                                                  Server:                 "vpn.example.com",
                                                                                                  Login:                  "vpn",
                                                                                                  Password:               "pw123",
                                                                                                  SharedSecret:           "secret123",
                                                                                                  Protocol:               VPNProtocols.IPSec,
                                                                                                  AccessGroup:            "group1",
                                                                                                  CustomData:             null
                                                                                              ),
                                                                         APNConfiguration:    new APNConfiguration(
                                                                                                  AccessPointName:        "apn1",
                                                                                                  AuthenticationMethod:   APNAuthenticationMethods.PAP,
                                                                                                  Username:               "root",
                                                                                                  Password:               "pw234",
                                                                                                  SIMPINCode:             "7873",
                                                                                                  PreferredNetwork:       "Vanaheimr Wireless",
                                                                                                  OnlyPreferredNetwork:   false,
                                                                                                  CustomData:             null
                                                                                              ),
                                                                         CustomData:          null
                                                                     ),
                                         CustomData:                 null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    // The profile arrives as a whole, but this charging station has neither a VPN nor an APN.
                    Assert.That(response.Status,                                             Is.EqualTo(SetNetworkProfileStatus.Rejected));
                    Assert.That(response.StatusInfo?.ReasonCode,                             Is.EqualTo("InvalidNetworkConf"));

                    Assert.That(setNetworkProfileRequests.Count,                             Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(SetNetworkProfile_Test)} preconditions failed!");

        }

        #endregion

        #region ChangeAvailability_Test()

        /// <summary>
        /// A test for sending a change availability message to a charging station.
        /// </summary>
        [Test]
        public async Task ChangeAvailability_Test()
        {

            if (testCSMS1                                           is not null &&
                testBackendWebSockets1                              is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)

            {

                var changeAvailabilityRequests = new ConcurrentList<ChangeAvailabilityRequest>();

                chargingStation1.OCPP.IN.OnChangeAvailabilityRequestReceived += (timestamp, sender, connection, changeAvailabilityRequest, ct) => {
                    changeAvailabilityRequests.TryAdd(changeAvailabilityRequest);
                    return Task.CompletedTask;
                };

                var evseId             = EVSE_Id.     Parse(1);
                var connectorId        = Connector_Id.Parse(1);
                var operationalStatus  = OperationalStatus.Operative;

                var response           = await testCSMS1.ChangeAvailability(
                                                   Destination:         SourceRouting.To(chargingStation1.Id),
                                                   OperationalStatus:   operationalStatus,
                                                   EVSE:                new EVSE(
                                                                            Id:            evseId,
                                                                            ConnectorId:   connectorId,
                                                                            CustomData:    null
                                                                        ),
                                                   CustomData:          null
                                               );

                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(ChangeAvailabilityStatus.Accepted));

                    Assert.That(changeAvailabilityRequests.Count,                            Is.EqualTo(1));
                    Assert.That(changeAvailabilityRequests.First().EVSE?.Id,                 Is.EqualTo(evseId));
                    Assert.That(changeAvailabilityRequests.First().EVSE?.ConnectorId,        Is.EqualTo(connectorId));
                    Assert.That(changeAvailabilityRequests.First().OperationalStatus,        Is.EqualTo(operationalStatus));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(ChangeAvailability_Test)} preconditions failed!");

        }

        #endregion

        #region TriggerMessage_Test()

        /// <summary>
        /// A test for triggering a message at a charging station.
        /// </summary>
        [Test]
        public async Task TriggerMessage_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var triggerMessageRequests = new ConcurrentList<TriggerMessageRequest>();

                chargingStation1.OCPP.IN.OnTriggerMessageRequestReceived += (timestamp, sender, connection, triggerMessageRequest, ct) => {
                    triggerMessageRequests.TryAdd(triggerMessageRequest);
                    return Task.CompletedTask;
                };

                var evseId          = EVSE_Id.Parse(1);
                var messageTrigger  = MessageTrigger.StatusNotification;

                var response        = await testCSMS1.TriggerMessage(
                                                Destination:        SourceRouting.To(chargingStation1.Id),
                                                RequestedMessage:   messageTrigger,
                                                EVSE:               new EVSE(
                                                                        evseId
                                                                    ),
                                                CustomData:         null
                                            );


                // The charging station answers the trigger first and sends the triggered
                // StatusNotification after that, on its own.
                await FollowUpExchanged(1);

                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(TriggerMessageStatus.Accepted));

                    Assert.That(triggerMessageRequests.Count,                                Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(1));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(TriggerMessage_Test)} preconditions failed!");

        }

        #endregion


        #region TransferTextData_Test()

        /// <summary>
        /// A test for transfering text data to charging stations.
        /// </summary>
        [Test]
        public async Task TransferTextData_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var dataTransferRequests = new ConcurrentList<DataTransferRequest>();

                chargingStation1.OCPP.IN.OnDataTransferRequestReceived += (timestamp, sender, connection, dataTransferRequest, ct) => {
                    dataTransferRequests.TryAdd(dataTransferRequest);
                    return Task.CompletedTask;
                };

                var vendorId   = Vendor_Id.       GraphDefined;
                var messageId  = Message_Id.      Parse       (RandomExtensions.RandomString(10));
                var data       = RandomExtensions.RandomString(40);

                var response   = await testCSMS1.TransferData(
                                           Destination:   SourceRouting.To( chargingStation1.Id),
                                           VendorId:      vendorId,
                                           MessageId:     messageId,
                                           Data:          data
                                       );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));

                    Assert.That(response.Data?.ToString(),                                   Is.EqualTo(data.Reverse()));

                    Assert.That(dataTransferRequests.Count,                                  Is.EqualTo(1));
                    Assert.That(dataTransferRequests.First().VendorId,                       Is.EqualTo(vendorId));
                    Assert.That(dataTransferRequests.First().MessageId,                      Is.EqualTo(messageId));
                    Assert.That(dataTransferRequests.First().Data?.ToString(),               Is.EqualTo(data));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(TransferTextData_Test)} preconditions failed!");

        }

        #endregion

        #region TransferJObjectData_Test()

        /// <summary>
        /// A test for transfering JObject data to charging stations.
        /// </summary>
        [Test]
        public async Task TransferJObjectData_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var dataTransferRequests = new ConcurrentList<DataTransferRequest>();

                chargingStation1.OCPP.IN.OnDataTransferRequestReceived += (timestamp, sender, connection, dataTransferRequest, ct) => {
                    dataTransferRequests.TryAdd(dataTransferRequest);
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

                var response   = await testCSMS1.TransferData(
                                           Destination:   SourceRouting.To( chargingStation1.Id),
                                           VendorId:      vendorId,
                                           MessageId:     messageId,
                                           Data:          data
                                       );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));

                    Assert.That(response.Data?.Type,                                         Is.EqualTo(JTokenType.Object));
                    Assert.That(response.Data?["key"]?.Value<String>()?.Reverse(),           Is.EqualTo(data["key"]?.Value<String>()));

                    Assert.That(dataTransferRequests.Count,                                  Is.EqualTo(1));
                    Assert.That(dataTransferRequests.First().VendorId,                       Is.EqualTo(vendorId));
                    Assert.That(dataTransferRequests.First().MessageId,                      Is.EqualTo(messageId));
                    Assert.That(dataTransferRequests.First().Data?.Type,                     Is.EqualTo(JTokenType.Object));
                    Assert.That(dataTransferRequests.First().Data?["key"]?.Value<String>(),  Is.EqualTo(data["key"]?.Value<String>()));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(TransferJObjectData_Test)} preconditions failed!");

        }

        #endregion

        #region TransferJArrayData_Test()

        /// <summary>
        /// A test for transfering JArray data to charging stations.
        /// </summary>
        [Test]
        public async Task TransferJArrayData_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var dataTransferRequests = new ConcurrentList<DataTransferRequest>();

                chargingStation1.OCPP.IN.OnDataTransferRequestReceived += (timestamp, sender, connection, dataTransferRequest, ct) => {
                    dataTransferRequests.TryAdd(dataTransferRequest);
                    return Task.CompletedTask;
                };

                var vendorId   = Vendor_Id. GraphDefined;
                var messageId  = Message_Id.Parse(RandomExtensions.RandomString(10));
                var data       = new JArray(
                                     RandomExtensions.RandomString(40)
                                 );

                var response   = await testCSMS1.TransferData(
                                           Destination:   SourceRouting.To( chargingStation1.Id),
                                           VendorId:      vendorId,
                                           MessageId:     messageId,
                                           Data:          data
                                       );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));

                    Assert.That(response.Data?.Type,                                         Is.EqualTo(JTokenType.Array));
                    Assert.That(response.Data?[0]?.Value<String>(),                          Is.EqualTo(data[0]?.Value<String>()?.Reverse()));

                    Assert.That(dataTransferRequests.Count,                                  Is.EqualTo(1));
                    Assert.That(dataTransferRequests.First().VendorId,                       Is.EqualTo(vendorId));
                    Assert.That(dataTransferRequests.First().MessageId,                      Is.EqualTo(messageId));
                    Assert.That(dataTransferRequests.First().Data?.Type,                     Is.EqualTo(JTokenType.Array));
                    Assert.That(dataTransferRequests.First().Data?[0]?.Value<String>(),      Is.EqualTo(data[0]?.Value<String>()));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(TransferJArrayData_Test)} preconditions failed!");

        }

        #endregion

        #region TransferTextData_Rejected_Test()

        /// <summary>
        /// A test for sending data to a charging station.
        /// </summary>
        [Test]
        public async Task TransferTextData_Rejected_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var dataTransferRequests = new ConcurrentList<DataTransferRequest>();

                chargingStation1.OCPP.IN.OnDataTransferRequestReceived += (timestamp, sender, connection, dataTransferRequest, ct) => {
                    dataTransferRequests.TryAdd(dataTransferRequest);
                    return Task.CompletedTask;
                };

                var vendorId   = Vendor_Id. Parse("ACME Inc.");
                var messageId  = Message_Id.Parse("hello");
                var data       = "world!";
                var response   = await testCSMS1.TransferData(
                                           Destination:   SourceRouting.To( chargingStation1.Id),
                                           VendorId:      vendorId,
                                           MessageId:     messageId,
                                           Data:          data
                                       );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(DataTransferStatus.UnknownVendorId));

                    Assert.That(dataTransferRequests.Count,                                  Is.EqualTo(1));
                    Assert.That(dataTransferRequests.First().VendorId,                       Is.EqualTo(vendorId));
                    Assert.That(dataTransferRequests.First().MessageId,                      Is.EqualTo(messageId));
                    Assert.That(dataTransferRequests.First().Data?.ToString(),               Is.EqualTo(data));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(TransferTextData_Rejected_Test)} preconditions failed!");

        }

        #endregion


        #region CertificateSigned_Test()

        /// <summary>
        /// A test for triggering a message at a charging station.
        /// </summary>
        [Test]
        public async Task CertificateSigned_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var certificateSignedRequests = new ConcurrentList<CertificateSignedRequest>();

                chargingStation1.OCPP.IN.OnCertificateSignedRequestReceived += (timestamp, sender, connection, certificateSignedRequest, ct) => {
                    certificateSignedRequests.TryAdd(certificateSignedRequest);
                    return Task.CompletedTask;
                };


                var response = await testCSMS1.SendSignedCertificate(
                                         Destination:        SourceRouting.To(chargingStation1.Id),
                                         CertificateChain:   new OCPP.CertificateChain(
                                                                 Certificates:   [
                                                                                     OCPP.Certificate.Parse(
                                                                                         String.Concat(
                                                                                             "-----BEGIN CERTIFICATE-----\n",
                                                                                             "MIIFfDCCBGSgAwIBAgISAxm1F16JrzgdEDxpDfnyG2xaMA0GCSqGSIb3DQEBCwUA\n",
                                                                                             "MDIxCzAJBgNVBAYTAlVTMRYwFAYDVQQKEw1MZXQncyBFbmNyeXB0MQswCQYDVQQD\n",
                                                                                             "EwJSMzAeFw0yMzAxMDYwNDAwMjZaFw0yMzA0MDYwNDAwMjVaMCIxIDAeBgNVBAMT\n",
                                                                                             "F2phYmJlci5ncmFwaGRlZmluZWQuY29tMIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8A\n",
                                                                                             "MIIBCgKCAQEAtucIqzk30QB90mZxCNO+XP2kiY9QMFIsTfupU5IYrqGcQ1Zn+mYa\n",
                                                                                             "7yMW9UDZdJeMpi0Ls3bOOY6HbktNTglIETUD3/hUxtLlSIQXgPV/r7qPmx5+rNgT\n",
                                                                                             "H1uoCJ81Mk/vtGr0hWj/bbEv/FGRLo8KKr10ZZ/PNOs5JA/2SKolGGqst6Xd3Eh5\n",
                                                                                             "JPqSwOeCPv/2D6rWvdEJwsbHBBgXBvdtb4NzGibz/y4VyiPcDZbw1P+F4MucvVEg\n",
                                                                                             "cvFxCoupsolLcX/f49uq3FRgYGloPOAjCkHbbi8HCt0VfL0OKL4ooLtzAtm2VOJA\n",
                                                                                             "ZueprlXzEVES9RR9jfkB5OpE1PMFc4oSEQIDAQABo4ICmjCCApYwDgYDVR0PAQH/\n",
                                                                                             "BAQDAgWgMB0GA1UdJQQWMBQGCCsGAQUFBwMBBggrBgEFBQcDAjAMBgNVHRMBAf8E\n",
                                                                                             "AjAAMB0GA1UdDgQWBBTRSR2BPdSRXb+ifMhxcHkS+Dn9uTAfBgNVHSMEGDAWgBQU\n",
                                                                                             "LrMXt1hWy65QCUDmH6+dixTCxjBVBggrBgEFBQcBAQRJMEcwIQYIKwYBBQUHMAGG\n",
                                                                                             "FWh0dHA6Ly9yMy5vLmxlbmNyLm9yZzAiBggrBgEFBQcwAoYWaHR0cDovL3IzLmku\n",
                                                                                             "bGVuY3Iub3JnLzBqBgNVHREEYzBhghtjb25mZXJlbmNlLmdyYXBoZGVmaW5lZC5j\n",
                                                                                             "b22CEGdyYXBoZGVmaW5lZC5jb22CF2phYmJlci5ncmFwaGRlZmluZWQuY29tghdw\n",
                                                                                             "dWJzdWIuZ3JhcGhkZWZpbmVkLmNvbTBMBgNVHSAERTBDMAgGBmeBDAECATA3Bgsr\n",
                                                                                             "BgEEAYLfEwEBATAoMCYGCCsGAQUFBwIBFhpodHRwOi8vY3BzLmxldHNlbmNyeXB0\n",
                                                                                             "Lm9yZzCCAQQGCisGAQQB1nkCBAIEgfUEgfIA8AB2AHoyjFTYty22IOo44FIe6YQW\n",
                                                                                             "cDIThU070ivBOlejUutSAAABhYVzpcAAAAQDAEcwRQIhAJCxbUKgpq153bfWcnMv\n",
                                                                                             "4yrKTyqtYBttKHxtw+nWMPQ5AiAmwa2yn/7794mQS3dh2hI79p/hC8p8XKn4jx6j\n",
                                                                                             "ZscOngB2AOg+0No+9QY1MudXKLyJa8kD08vREWvs62nhd31tBr1uAAABhYVzpaAA\n",
                                                                                             "AAQDAEcwRQIhAORY8NM3uxbxTSECXlWNazCywl3Q0G7iAHBOXIqTzJ2iAiAgEkJ4\n",
                                                                                             "14UlG3TnHRgITx3wRXQsY0A95z7wa7YR3nkdWTANBgkqhkiG9w0BAQsFAAOCAQEA\n",
                                                                                             "bwnRFC0EiAs/32J48Ifnt6/hDjqmd5ATo1pCdhy4YIf72EKoPAnZ/kOtaNP5hD8U\n",
                                                                                             "CHVPQqYTaPE6bAPKs4JJOVIRdUJOTBHeYEHSD6iJHL93zWEKP3nB4ZYx5zOibtS0\n",
                                                                                             "dN/EqKU7djyvnwM6fTO5gs07cDu1uToV8lBjhH9EHJu8KJJ4vPXFNgyK30XPx1Fd\n",
                                                                                             "itTVGQId1kGwkuBmBBwbTd5uJiLFBwiJs5Vl/sUj1OHB6fp0pqzJ1M+WlNR3sYM2\n",
                                                                                             "i68/S4sQsqy8ui74d60lNkuFrZzYpB7NRVVKesHOSdGQeYqchGn6c33kI67fvF5a\n",
                                                                                             "Ra0DThYgIhij18nkpwaYHg==\n",
                                                                                             "-----END CERTIFICATE-----\n\n"
                                                                                         )
                                                                                     )
                                                                                 ]
                                                             ),
                                         CertificateType:    CertificateSigningUse.ChargingStationCertificate,
                                         CustomData:         null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(CertificateSignedStatus.Accepted));

                    Assert.That(certificateSignedRequests.Count,                             Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(CertificateSigned_Test)} preconditions failed!");

        }

        #endregion

        #region InstallCertificate_Test()

        /// <summary>
        /// A test for triggering a message at a charging station.
        /// </summary>
        [Test]
        public async Task InstallCertificate_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var installCertificateRequests = new ConcurrentList<InstallCertificateRequest>();

                chargingStation1.OCPP.IN.OnInstallCertificateRequestReceived += (timestamp, sender, connection, installCertificateRequest, ct) => {
                    installCertificateRequests.TryAdd(installCertificateRequest);
                    return Task.CompletedTask;
                };


                var response = await testCSMS1.InstallCertificate(
                                         Destination:       SourceRouting.To(chargingStation1.Id),
                                         CertificateType:   InstallCertificateUse.V2GRootCertificate,
                                         Certificate:       OCPP.Certificate.Parse(
                                                                String.Concat(
                                                                    "-----BEGIN CERTIFICATE-----\n",
                                                                    "MIIFfDCCBGSgAwIBAgISAxm1F16JrzgdEDxpDfnyG2xaMA0GCSqGSIb3DQEBCwUA\n",
                                                                    "MDIxCzAJBgNVBAYTAlVTMRYwFAYDVQQKEw1MZXQncyBFbmNyeXB0MQswCQYDVQQD\n",
                                                                    "EwJSMzAeFw0yMzAxMDYwNDAwMjZaFw0yMzA0MDYwNDAwMjVaMCIxIDAeBgNVBAMT\n",
                                                                    "F2phYmJlci5ncmFwaGRlZmluZWQuY29tMIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8A\n",
                                                                    "MIIBCgKCAQEAtucIqzk30QB90mZxCNO+XP2kiY9QMFIsTfupU5IYrqGcQ1Zn+mYa\n",
                                                                    "7yMW9UDZdJeMpi0Ls3bOOY6HbktNTglIETUD3/hUxtLlSIQXgPV/r7qPmx5+rNgT\n",
                                                                    "H1uoCJ81Mk/vtGr0hWj/bbEv/FGRLo8KKr10ZZ/PNOs5JA/2SKolGGqst6Xd3Eh5\n",
                                                                    "JPqSwOeCPv/2D6rWvdEJwsbHBBgXBvdtb4NzGibz/y4VyiPcDZbw1P+F4MucvVEg\n",
                                                                    "cvFxCoupsolLcX/f49uq3FRgYGloPOAjCkHbbi8HCt0VfL0OKL4ooLtzAtm2VOJA\n",
                                                                    "ZueprlXzEVES9RR9jfkB5OpE1PMFc4oSEQIDAQABo4ICmjCCApYwDgYDVR0PAQH/\n",
                                                                    "BAQDAgWgMB0GA1UdJQQWMBQGCCsGAQUFBwMBBggrBgEFBQcDAjAMBgNVHRMBAf8E\n",
                                                                    "AjAAMB0GA1UdDgQWBBTRSR2BPdSRXb+ifMhxcHkS+Dn9uTAfBgNVHSMEGDAWgBQU\n",
                                                                    "LrMXt1hWy65QCUDmH6+dixTCxjBVBggrBgEFBQcBAQRJMEcwIQYIKwYBBQUHMAGG\n",
                                                                    "FWh0dHA6Ly9yMy5vLmxlbmNyLm9yZzAiBggrBgEFBQcwAoYWaHR0cDovL3IzLmku\n",
                                                                    "bGVuY3Iub3JnLzBqBgNVHREEYzBhghtjb25mZXJlbmNlLmdyYXBoZGVmaW5lZC5j\n",
                                                                    "b22CEGdyYXBoZGVmaW5lZC5jb22CF2phYmJlci5ncmFwaGRlZmluZWQuY29tghdw\n",
                                                                    "dWJzdWIuZ3JhcGhkZWZpbmVkLmNvbTBMBgNVHSAERTBDMAgGBmeBDAECATA3Bgsr\n",
                                                                    "BgEEAYLfEwEBATAoMCYGCCsGAQUFBwIBFhpodHRwOi8vY3BzLmxldHNlbmNyeXB0\n",
                                                                    "Lm9yZzCCAQQGCisGAQQB1nkCBAIEgfUEgfIA8AB2AHoyjFTYty22IOo44FIe6YQW\n",
                                                                    "cDIThU070ivBOlejUutSAAABhYVzpcAAAAQDAEcwRQIhAJCxbUKgpq153bfWcnMv\n",
                                                                    "4yrKTyqtYBttKHxtw+nWMPQ5AiAmwa2yn/7794mQS3dh2hI79p/hC8p8XKn4jx6j\n",
                                                                    "ZscOngB2AOg+0No+9QY1MudXKLyJa8kD08vREWvs62nhd31tBr1uAAABhYVzpaAA\n",
                                                                    "AAQDAEcwRQIhAORY8NM3uxbxTSECXlWNazCywl3Q0G7iAHBOXIqTzJ2iAiAgEkJ4\n",
                                                                    "14UlG3TnHRgITx3wRXQsY0A95z7wa7YR3nkdWTANBgkqhkiG9w0BAQsFAAOCAQEA\n",
                                                                    "bwnRFC0EiAs/32J48Ifnt6/hDjqmd5ATo1pCdhy4YIf72EKoPAnZ/kOtaNP5hD8U\n",
                                                                    "CHVPQqYTaPE6bAPKs4JJOVIRdUJOTBHeYEHSD6iJHL93zWEKP3nB4ZYx5zOibtS0\n",
                                                                    "dN/EqKU7djyvnwM6fTO5gs07cDu1uToV8lBjhH9EHJu8KJJ4vPXFNgyK30XPx1Fd\n",
                                                                    "itTVGQId1kGwkuBmBBwbTd5uJiLFBwiJs5Vl/sUj1OHB6fp0pqzJ1M+WlNR3sYM2\n",
                                                                    "i68/S4sQsqy8ui74d60lNkuFrZzYpB7NRVVKesHOSdGQeYqchGn6c33kI67fvF5a\n",
                                                                    "Ra0DThYgIhij18nkpwaYHg==\n",
                                                                    "-----END CERTIFICATE-----\n\n"
                                                                )
                                                            ),
                                         CustomData:        null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(InstallCertificateStatus.Accepted));

                    Assert.That(installCertificateRequests.Count,                            Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(InstallCertificate_Test)} preconditions failed!");

        }

        #endregion

        #region InstallCertificate_Rejected_Test()

        /// <summary>
        /// A certificate the charging station rejects is not stored, so it does
        /// not replace the certificate installed before it.
        /// </summary>
        /// <remarks>
        /// A certificate that does not parse is refused by the request parser
        /// before any handler sees it. A custom request parser is the one way
        /// a certificate without its parsed form reaches the handler, so the
        /// second request goes through one.
        /// </remarks>
        [Test]
        public async Task InstallCertificate_Rejected_Test()
        {

            if (testCSMS1        is not null &&
                chargingStation1 is not null)
            {

                var installed  = SelfSignedCertificate("V2G Root installed");
                var rejected   = SelfSignedCertificate("V2G Root rejected");

                var response1  = await testCSMS1.InstallCertificate(
                                           Destination:       SourceRouting.To(chargingStation1.Id),
                                           CertificateType:   InstallCertificateUse.V2GRootCertificate,
                                           Certificate:       OCPP.Certificate.Parse(installed.ExportCertificatePem())
                                       );

                chargingStation1.OCPP.CustomInstallCertificateRequestParser = (json, request) =>
                    new InstallCertificateRequest(
                        Destination:       request.Destination,
                        CertificateType:   request.CertificateType,
                        Certificate:       request.Certificate.Clone,
                        RequestId:         request.RequestId,
                        RequestTimestamp:  request.RequestTimestamp,
                        RequestTimeout:    request.RequestTimeout,
                        EventTrackingId:   request.EventTrackingId,
                        NetworkPath:       request.NetworkPath
                    );

                var response2  = await testCSMS1.InstallCertificate(
                                           Destination:       SourceRouting.To(chargingStation1.Id),
                                           CertificateType:   InstallCertificateUse.V2GRootCertificate,
                                           Certificate:       OCPP.Certificate.Parse(rejected.ExportCertificatePem())
                                       );

                var response3  = await testCSMS1.GetInstalledCertificateIds(
                                           Destination:       SourceRouting.To(chargingStation1.Id),
                                           CertificateTypes:  [ GetCertificateIdUse.V2GRootCertificate ]
                                       );

                Assert.Multiple(() => {

                    Assert.That(response1.Status,   Is.EqualTo(InstallCertificateStatus.Accepted));
                    Assert.That(response2.Status,   Is.EqualTo(InstallCertificateStatus.Rejected));

                    Assert.That(response3.Status,   Is.EqualTo(GetInstalledCertificateStatus.Accepted));
                    Assert.That(response3.CertificateHashDataChain.Single().CertificateHashData.SerialNumber,
                                Is.EqualTo(OCPP.CertificateHashes.Of(installed).SerialNumber));

                });

            }

            else
                Assert.Fail($"{nameof(InstallCertificate_Rejected_Test)} preconditions failed!");

        }

        #endregion

        #region (private static) SelfSignedCertificate(Subject)

        private static X509Certificate2 SelfSignedCertificate(String Subject)
        {

            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

            return new System.Security.Cryptography.X509Certificates.CertificateRequest(
                           $"CN={Subject}",
                           key,
                           HashAlgorithmName.SHA256
                       ).CreateSelfSigned(
                           DateTimeOffset.UtcNow.AddMinutes(-1),
                           DateTimeOffset.UtcNow.AddDays(1)
                       );

        }

        #endregion

        #region GetInstalledCertificateIds_Test()

        /// <summary>
        /// A test for triggering a message at a charging station.
        /// </summary>
        [Test]
        public async Task GetInstalledCertificateIds_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var installCertificateRequests = new ConcurrentList<InstallCertificateRequest>();

                chargingStation1.OCPP.IN.OnInstallCertificateRequestReceived += (timestamp, sender, connection, installCertificateRequest, ct) => {
                    installCertificateRequests.TryAdd(installCertificateRequest);
                    return Task.CompletedTask;
                };

                var response1 = await testCSMS1.InstallCertificate(
                                          Destination:       SourceRouting.To(chargingStation1.Id),
                                          CertificateType:   InstallCertificateUse.V2GRootCertificate,
                                          Certificate:       OCPP.Certificate.Parse(
                                                                 String.Concat(
                                                                     "-----BEGIN CERTIFICATE-----\n",
                                                                     "MIIFfDCCBGSgAwIBAgISAxm1F16JrzgdEDxpDfnyG2xaMA0GCSqGSIb3DQEBCwUA\n",
                                                                     "MDIxCzAJBgNVBAYTAlVTMRYwFAYDVQQKEw1MZXQncyBFbmNyeXB0MQswCQYDVQQD\n",
                                                                     "EwJSMzAeFw0yMzAxMDYwNDAwMjZaFw0yMzA0MDYwNDAwMjVaMCIxIDAeBgNVBAMT\n",
                                                                     "F2phYmJlci5ncmFwaGRlZmluZWQuY29tMIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8A\n",
                                                                     "MIIBCgKCAQEAtucIqzk30QB90mZxCNO+XP2kiY9QMFIsTfupU5IYrqGcQ1Zn+mYa\n",
                                                                     "7yMW9UDZdJeMpi0Ls3bOOY6HbktNTglIETUD3/hUxtLlSIQXgPV/r7qPmx5+rNgT\n",
                                                                     "H1uoCJ81Mk/vtGr0hWj/bbEv/FGRLo8KKr10ZZ/PNOs5JA/2SKolGGqst6Xd3Eh5\n",
                                                                     "JPqSwOeCPv/2D6rWvdEJwsbHBBgXBvdtb4NzGibz/y4VyiPcDZbw1P+F4MucvVEg\n",
                                                                     "cvFxCoupsolLcX/f49uq3FRgYGloPOAjCkHbbi8HCt0VfL0OKL4ooLtzAtm2VOJA\n",
                                                                     "ZueprlXzEVES9RR9jfkB5OpE1PMFc4oSEQIDAQABo4ICmjCCApYwDgYDVR0PAQH/\n",
                                                                     "BAQDAgWgMB0GA1UdJQQWMBQGCCsGAQUFBwMBBggrBgEFBQcDAjAMBgNVHRMBAf8E\n",
                                                                     "AjAAMB0GA1UdDgQWBBTRSR2BPdSRXb+ifMhxcHkS+Dn9uTAfBgNVHSMEGDAWgBQU\n",
                                                                     "LrMXt1hWy65QCUDmH6+dixTCxjBVBggrBgEFBQcBAQRJMEcwIQYIKwYBBQUHMAGG\n",
                                                                     "FWh0dHA6Ly9yMy5vLmxlbmNyLm9yZzAiBggrBgEFBQcwAoYWaHR0cDovL3IzLmku\n",
                                                                     "bGVuY3Iub3JnLzBqBgNVHREEYzBhghtjb25mZXJlbmNlLmdyYXBoZGVmaW5lZC5j\n",
                                                                     "b22CEGdyYXBoZGVmaW5lZC5jb22CF2phYmJlci5ncmFwaGRlZmluZWQuY29tghdw\n",
                                                                     "dWJzdWIuZ3JhcGhkZWZpbmVkLmNvbTBMBgNVHSAERTBDMAgGBmeBDAECATA3Bgsr\n",
                                                                     "BgEEAYLfEwEBATAoMCYGCCsGAQUFBwIBFhpodHRwOi8vY3BzLmxldHNlbmNyeXB0\n",
                                                                     "Lm9yZzCCAQQGCisGAQQB1nkCBAIEgfUEgfIA8AB2AHoyjFTYty22IOo44FIe6YQW\n",
                                                                     "cDIThU070ivBOlejUutSAAABhYVzpcAAAAQDAEcwRQIhAJCxbUKgpq153bfWcnMv\n",
                                                                     "4yrKTyqtYBttKHxtw+nWMPQ5AiAmwa2yn/7794mQS3dh2hI79p/hC8p8XKn4jx6j\n",
                                                                     "ZscOngB2AOg+0No+9QY1MudXKLyJa8kD08vREWvs62nhd31tBr1uAAABhYVzpaAA\n",
                                                                     "AAQDAEcwRQIhAORY8NM3uxbxTSECXlWNazCywl3Q0G7iAHBOXIqTzJ2iAiAgEkJ4\n",
                                                                     "14UlG3TnHRgITx3wRXQsY0A95z7wa7YR3nkdWTANBgkqhkiG9w0BAQsFAAOCAQEA\n",
                                                                     "bwnRFC0EiAs/32J48Ifnt6/hDjqmd5ATo1pCdhy4YIf72EKoPAnZ/kOtaNP5hD8U\n",
                                                                     "CHVPQqYTaPE6bAPKs4JJOVIRdUJOTBHeYEHSD6iJHL93zWEKP3nB4ZYx5zOibtS0\n",
                                                                     "dN/EqKU7djyvnwM6fTO5gs07cDu1uToV8lBjhH9EHJu8KJJ4vPXFNgyK30XPx1Fd\n",
                                                                     "itTVGQId1kGwkuBmBBwbTd5uJiLFBwiJs5Vl/sUj1OHB6fp0pqzJ1M+WlNR3sYM2\n",
                                                                     "i68/S4sQsqy8ui74d60lNkuFrZzYpB7NRVVKesHOSdGQeYqchGn6c33kI67fvF5a\n",
                                                                     "Ra0DThYgIhij18nkpwaYHg==\n",
                                                                     "-----END CERTIFICATE-----\n\n"
                                                                 )
                                                             ),
                                          CustomData:        null
                                      );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response1.Result.ResultCode,                                 Is.EqualTo(ResultCode.OK));
                    Assert.That(response1.Status,                                            Is.EqualTo(InstallCertificateStatus.Accepted));

                    Assert.That(installCertificateRequests.Count,                            Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

                await Task.Delay(500);


                var getInstalledCertificateIdsRequests = new ConcurrentList<GetInstalledCertificateIdsRequest>();

                chargingStation1.OCPP.IN.OnGetInstalledCertificateIdsRequestReceived += (timestamp, sender, connection, getInstalledCertificateIdsRequest, ct) => {
                    getInstalledCertificateIdsRequests.TryAdd(getInstalledCertificateIdsRequest);
                    return Task.CompletedTask;
                };

                var response2  = await testCSMS1.GetInstalledCertificateIds(
                                           Destination:        SourceRouting.To(chargingStation1.Id),
                                           CertificateTypes:   [ GetCertificateIdUse.V2GRootCertificate ],
                                           CustomData:         null
                                       );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response2.Result.ResultCode,                                 Is.EqualTo(ResultCode.OK));
                    Assert.That(response2.Status,                                            Is.EqualTo(GetInstalledCertificateStatus.Accepted));

                    Assert.That(getInstalledCertificateIdsRequests.Count,                    Is.EqualTo(1));

                    // The counters run for the whole test, so these are running totals, not just the last exchange.
                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(2));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(2));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(2));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(2));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(GetInstalledCertificateIds_Test)} preconditions failed!");

        }

        #endregion

        #region DeleteCertificate_Test()

        /// <summary>
        /// A test for triggering a message at a charging station.
        /// </summary>
        [Test]
        public async Task DeleteCertificate_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                #region 1. Install Certificate

                var installCertificateRequests = new ConcurrentList<InstallCertificateRequest>();

                chargingStation1.OCPP.IN.OnInstallCertificateRequestReceived += (timestamp, sender, connection, installCertificateRequest, ct) => {
                    installCertificateRequests.TryAdd(installCertificateRequest);
                    return Task.CompletedTask;
                };

                var response1 = await testCSMS1.InstallCertificate(
                                          Destination:       SourceRouting.To(chargingStation1.Id),
                                          CertificateType:   InstallCertificateUse.V2GRootCertificate,
                                          Certificate:       OCPP.Certificate.Parse(
                                                                 String.Concat(
                                                                     "-----BEGIN CERTIFICATE-----\n",
                                                                     "MIIFfDCCBGSgAwIBAgISAxm1F16JrzgdEDxpDfnyG2xaMA0GCSqGSIb3DQEBCwUA\n",
                                                                     "MDIxCzAJBgNVBAYTAlVTMRYwFAYDVQQKEw1MZXQncyBFbmNyeXB0MQswCQYDVQQD\n",
                                                                     "EwJSMzAeFw0yMzAxMDYwNDAwMjZaFw0yMzA0MDYwNDAwMjVaMCIxIDAeBgNVBAMT\n",
                                                                     "F2phYmJlci5ncmFwaGRlZmluZWQuY29tMIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8A\n",
                                                                     "MIIBCgKCAQEAtucIqzk30QB90mZxCNO+XP2kiY9QMFIsTfupU5IYrqGcQ1Zn+mYa\n",
                                                                     "7yMW9UDZdJeMpi0Ls3bOOY6HbktNTglIETUD3/hUxtLlSIQXgPV/r7qPmx5+rNgT\n",
                                                                     "H1uoCJ81Mk/vtGr0hWj/bbEv/FGRLo8KKr10ZZ/PNOs5JA/2SKolGGqst6Xd3Eh5\n",
                                                                     "JPqSwOeCPv/2D6rWvdEJwsbHBBgXBvdtb4NzGibz/y4VyiPcDZbw1P+F4MucvVEg\n",
                                                                     "cvFxCoupsolLcX/f49uq3FRgYGloPOAjCkHbbi8HCt0VfL0OKL4ooLtzAtm2VOJA\n",
                                                                     "ZueprlXzEVES9RR9jfkB5OpE1PMFc4oSEQIDAQABo4ICmjCCApYwDgYDVR0PAQH/\n",
                                                                     "BAQDAgWgMB0GA1UdJQQWMBQGCCsGAQUFBwMBBggrBgEFBQcDAjAMBgNVHRMBAf8E\n",
                                                                     "AjAAMB0GA1UdDgQWBBTRSR2BPdSRXb+ifMhxcHkS+Dn9uTAfBgNVHSMEGDAWgBQU\n",
                                                                     "LrMXt1hWy65QCUDmH6+dixTCxjBVBggrBgEFBQcBAQRJMEcwIQYIKwYBBQUHMAGG\n",
                                                                     "FWh0dHA6Ly9yMy5vLmxlbmNyLm9yZzAiBggrBgEFBQcwAoYWaHR0cDovL3IzLmku\n",
                                                                     "bGVuY3Iub3JnLzBqBgNVHREEYzBhghtjb25mZXJlbmNlLmdyYXBoZGVmaW5lZC5j\n",
                                                                     "b22CEGdyYXBoZGVmaW5lZC5jb22CF2phYmJlci5ncmFwaGRlZmluZWQuY29tghdw\n",
                                                                     "dWJzdWIuZ3JhcGhkZWZpbmVkLmNvbTBMBgNVHSAERTBDMAgGBmeBDAECATA3Bgsr\n",
                                                                     "BgEEAYLfEwEBATAoMCYGCCsGAQUFBwIBFhpodHRwOi8vY3BzLmxldHNlbmNyeXB0\n",
                                                                     "Lm9yZzCCAQQGCisGAQQB1nkCBAIEgfUEgfIA8AB2AHoyjFTYty22IOo44FIe6YQW\n",
                                                                     "cDIThU070ivBOlejUutSAAABhYVzpcAAAAQDAEcwRQIhAJCxbUKgpq153bfWcnMv\n",
                                                                     "4yrKTyqtYBttKHxtw+nWMPQ5AiAmwa2yn/7794mQS3dh2hI79p/hC8p8XKn4jx6j\n",
                                                                     "ZscOngB2AOg+0No+9QY1MudXKLyJa8kD08vREWvs62nhd31tBr1uAAABhYVzpaAA\n",
                                                                     "AAQDAEcwRQIhAORY8NM3uxbxTSECXlWNazCywl3Q0G7iAHBOXIqTzJ2iAiAgEkJ4\n",
                                                                     "14UlG3TnHRgITx3wRXQsY0A95z7wa7YR3nkdWTANBgkqhkiG9w0BAQsFAAOCAQEA\n",
                                                                     "bwnRFC0EiAs/32J48Ifnt6/hDjqmd5ATo1pCdhy4YIf72EKoPAnZ/kOtaNP5hD8U\n",
                                                                     "CHVPQqYTaPE6bAPKs4JJOVIRdUJOTBHeYEHSD6iJHL93zWEKP3nB4ZYx5zOibtS0\n",
                                                                     "dN/EqKU7djyvnwM6fTO5gs07cDu1uToV8lBjhH9EHJu8KJJ4vPXFNgyK30XPx1Fd\n",
                                                                     "itTVGQId1kGwkuBmBBwbTd5uJiLFBwiJs5Vl/sUj1OHB6fp0pqzJ1M+WlNR3sYM2\n",
                                                                     "i68/S4sQsqy8ui74d60lNkuFrZzYpB7NRVVKesHOSdGQeYqchGn6c33kI67fvF5a\n",
                                                                     "Ra0DThYgIhij18nkpwaYHg==\n",
                                                                     "-----END CERTIFICATE-----\n\n"
                                                                 )
                                                             ),
                                          CustomData:        null
                                      );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response1.Result.ResultCode,                                 Is.EqualTo(ResultCode.OK));
                    Assert.That(response1.Status,                                            Is.EqualTo(InstallCertificateStatus.Accepted));

                    Assert.That(installCertificateRequests.Count,                            Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

                await Task.Delay(500);

                #endregion

                #region 2. Get installed certificate identifications

                var getInstalledCertificateIdsRequests = new ConcurrentList<GetInstalledCertificateIdsRequest>();

                chargingStation1.OCPP.IN.OnGetInstalledCertificateIdsRequestReceived += (timestamp, sender, connection, getInstalledCertificateIdsRequest, ct) => {
                    getInstalledCertificateIdsRequests.TryAdd(getInstalledCertificateIdsRequest);
                    return Task.CompletedTask;
                };

                var response2 = await testCSMS1.GetInstalledCertificateIds(
                                          Destination:        SourceRouting.To( chargingStation1.Id),
                                          CertificateTypes:   [ GetCertificateIdUse.V2GRootCertificate ],
                                          CustomData:         null
                                      );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response2.Result.ResultCode,                                 Is.EqualTo(ResultCode.OK));
                    Assert.That(response2.Status,                                            Is.EqualTo(GetInstalledCertificateStatus.Accepted));
                    Assert.That(response2.CertificateHashDataChain.Count(),                  Is.EqualTo(1));

                    Assert.That(getInstalledCertificateIdsRequests.Count,                    Is.EqualTo(1));

                    // The counters run for the whole test, so these are running totals, not just the last exchange.
                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(2));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(2));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(2));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(2));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

                await Task.Delay(500);

                #endregion

                #region 3. Delete certificate

                var deleteCertificateRequests = new ConcurrentList<DeleteCertificateRequest>();

                chargingStation1.OCPP.IN.OnDeleteCertificateRequestReceived += (timestamp, sender, connection, deleteCertificateRequest, ct) => {
                    deleteCertificateRequests.TryAdd(deleteCertificateRequest);
                    return Task.CompletedTask;
                };

                var response3 = await testCSMS1.DeleteCertificate(
                                          Destination:           SourceRouting.To(chargingStation1.Id),
                                          CertificateHashData:   response2.CertificateHashDataChain.First().CertificateHashData,
                                          CustomData:            null
                                      );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response3.Result.ResultCode,                                 Is.EqualTo(ResultCode.OK));
                    Assert.That(response3.Status,                                            Is.EqualTo(DeleteCertificateStatus.Accepted));

                    Assert.That(deleteCertificateRequests.Count,                             Is.EqualTo(1));

                    // The counters run for the whole test, so these are running totals, not just the last exchange.
                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(3));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(3));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(3));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(3));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });


                // Verification
                getInstalledCertificateIdsRequests.Clear();

                var response4  = await testCSMS1.GetInstalledCertificateIds(
                                           Destination:        SourceRouting.To( chargingStation1.Id),
                                           CertificateTypes:   [ GetCertificateIdUse.V2GRootCertificate ],
                                           CustomData:         null
                                       );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response4.Result.ResultCode,                                 Is.EqualTo(ResultCode.OK));
                    Assert.That(response4.Status,                                            Is.EqualTo(GetInstalledCertificateStatus.NotFound),  "none is installed any more");
                    Assert.That(response4.CertificateHashDataChain.Count(),                  Is.EqualTo(0));

                    Assert.That(getInstalledCertificateIdsRequests.Count,                    Is.EqualTo(1));

                    // The counters run for the whole test, so these are running totals, not just the last exchange.
                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(4));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(4));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(4));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(4));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

                await Task.Delay(500);

                #endregion

            }

            else
                Assert.Fail($"{nameof(DeleteCertificate_Test)} preconditions failed!");

        }

        #endregion

        #region NotifyCRL_Test()

        /// <summary>
        /// A test for notifing a charging station, that a certificate revocation list
        /// for a given certificate is available for download.
        /// </summary>
        [Test]
        public async Task NotifyCRL_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var notifyCRLRequests = new ConcurrentList<NotifyCRLRequest>();

                chargingStation1.OCPP.IN.OnNotifyCRLRequestReceived += (timestamp, sender, connection, notifyCRLRequest, ct) => {
                    notifyCRLRequests.TryAdd(notifyCRLRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.NotifyCRLAvailability(
                                         Destination:          SourceRouting.To(chargingStation1.Id),
                                         NotifyCRLRequestId:   1,
                                         Availability:         NotifyCRLStatus.Available,
                                         Location:             URL.Parse("https://localhost/clr.json"),
                                         CustomData:           null
                                     );;


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));

                    Assert.That(notifyCRLRequests.Count,                                     Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(NotifyCRL_Test)} preconditions failed!");

        }

        #endregion


        #region GetLocalListVersion_Test()

        /// <summary>
        /// A test for getting the local list of a charging station.
        /// </summary>
        [Test]
        public async Task GetLocalListVersion_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var getLocalListVersionRequests = new ConcurrentList<GetLocalListVersionRequest>();

                chargingStation1.OCPP.IN.OnGetLocalListVersionRequestReceived += (timestamp, sender, connection, getLocalListVersionRequest, ct) => {
                    getLocalListVersionRequests.TryAdd(getLocalListVersionRequest);
                    return Task.CompletedTask;
                };


                var response = await testCSMS1.GetLocalListVersion(
                                         Destination:    SourceRouting.To( chargingStation1.Id),
                                         CustomData:      null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    //Assert.That(response.Status,                                             Is.EqualTo(ReservationStatus.Accepted));

                    Assert.That(getLocalListVersionRequests.Count,                           Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(GetLocalListVersion_Test)} preconditions failed!");

        }

        #endregion

        #region SendLocalList_Test()

        /// <summary>
        /// A test for sending a local list to a charging station.
        /// </summary>
        [Test]
        public async Task SendLocalList_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var sendLocalListRequests = new ConcurrentList<SendLocalListRequest>();

                chargingStation1.OCPP.IN.OnSendLocalListRequestReceived += (timestamp, sender, connection, sendLocalListRequest, ct) => {
                    sendLocalListRequests.TryAdd(sendLocalListRequest);
                    return Task.CompletedTask;
                };


                var response  = await testCSMS1.SendLocalList(
                                          Destination:    SourceRouting.To(      chargingStation1.Id),
                                          ListVersion:              1,
                                          UpdateType:               UpdateTypes.Full,
                                          LocalAuthorizationList:   new[] {
                                                                        new AuthorizationData(
                                                                            IdToken:       new IdToken(
                                                                                               Value:                 "aabbccdd",
                                                                                               Type:                  IdTokenType.ISO14443,
                                                                                               AdditionalInfos:       [
                                                                                                                          new AdditionalInfo(
                                                                                                                              AdditionalIdToken:   "1234",
                                                                                                                              Type:                "PIN",
                                                                                                                              CustomData:          null
                                                                                                                          )
                                                                                                                      ],
                                                                                               CustomData:            null
                                                                                           ),
                                                                            IdTokenInfo:   new IdTokenInfo(
                                                                                               Status:                AuthorizationStatus.Accepted,
                                                                                               ChargingPriority:      8,
                                                                                               CacheExpiryDateTime:   Timestamp.Now + TimeSpan.FromDays(3),
                                                                                               ValidEVSEIds:          [
                                                                                                                          EVSE_Id.Parse(1)
                                                                                                                      ],
                                                                                               GroupIdToken:          new IdToken(
                                                                                                                          Value:                 "55667788",
                                                                                                                          Type:                  IdTokenType.ISO14443,
                                                                                                                          AdditionalInfos:       [
                                                                                                                                                     new AdditionalInfo(
                                                                                                                                                         AdditionalIdToken:   "1234",
                                                                                                                                                         Type:                "PIN",
                                                                                                                                                         CustomData:          null
                                                                                                                                                     )
                                                                                                                                                 ],
                                                                                                                          CustomData:            null
                                                                                                                      ),
                                                                                               Language1:             Language_Id.Parse("de"),
                                                                                               Language2:             Language_Id.Parse("en"),
                                                                                               PersonalMessage:       new MessageContents(
                                                                                                                          Content:      "Hello world!",
                                                                                                                          Format:       MessageFormat.UTF8,
                                                                                                                          Language:     Language_Id.Parse("en"),
                                                                                                                          CustomData:   null
                                                                                                                      ),
                                                                                               CustomData:            null
                                                                                           ),
                                                                            CustomData:    null
                                                                        )
                                                                    },
                                          CustomData:               null
                                      );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(SendLocalListStatus.Accepted));

                    Assert.That(sendLocalListRequests.Count,                                 Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(SendLocalList_Test)} preconditions failed!");

        }

        #endregion

        #region ClearCache_Test()

        /// <summary>
        /// A test for clearing the authorization cache of a charging station.
        /// </summary>
        [Test]
        public async Task ClearCache_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var clearCacheRequests = new ConcurrentList<ClearCacheRequest>();

                chargingStation1.OCPP.IN.OnClearCacheRequestReceived += (timestamp, sender, connection, clearCacheRequest, ct) => {
                    clearCacheRequests.TryAdd(clearCacheRequest);
                    return Task.CompletedTask;
                };


                var response = await testCSMS1.ClearCache(
                                         Destination:    SourceRouting.To( chargingStation1.Id),
                                         CustomData:      null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(ClearCacheStatus.Accepted));

                    Assert.That(clearCacheRequests.Count,                                    Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(ClearCache_Test)} preconditions failed!");

        }

        #endregion


        #region NotifyWebPaymentStarted_Test()

        /// <summary>
        /// A test for notifying a charging station, that a web payment has been started.
        /// </summary>
        [Test]
        public async Task NotifyWebPaymentStarted_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation3                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation3                                     is not null &&
                chargingStation3WebSocketJSONRequestsSent            is not null &&
                chargingStation3WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation3WebSocketJSONResponsesReceived       is not null &&
                chargingStation3WebSocketJSONRequestsReceived        is not null &&
                chargingStation3WebSocketJSONResponsesSent           is not null &&
                chargingStation3WebSocketJSONResponseErrorsReceived  is not null)
            {

                var notifyWebPaymentStartedRequests = new ConcurrentList<NotifyWebPaymentStartedRequest>();

                chargingStation3.OCPP.IN.OnNotifyWebPaymentStartedRequestReceived += (timestamp, sender, connection, notifyWebPaymentStartedRequest, ct) => {
                    notifyWebPaymentStartedRequests.TryAdd(notifyWebPaymentStartedRequest);
                    return Task.CompletedTask;
                };

                var reservationId   = Reservation_Id.NewRandom;
                var evseId          = EVSE_Id.       Parse(1);
                var timeout         = TimeSpan.      FromMinutes(1);

                var response        = await testCSMS1.NotifyWebPaymentStarted(
                                                Destination:   SourceRouting.To(chargingStation3.Id),
                                                EVSEId:        evseId,
                                                Timeout:       timeout,
                                                CustomData:    null
                                            );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));

                    Assert.That(notifyWebPaymentStartedRequests.Count,                       Is.EqualTo(1));


                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation3WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation3WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation3WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation3WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation3WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation3WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(NotifyWebPaymentStarted_Test)} preconditions failed!");

        }

        #endregion

        #region ReserveNow_Test()

        /// <summary>
        /// A test for creating a reservation at a charging station.
        /// </summary>
        [Test]
        public async Task ReserveNow_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var reserveNowRequests = new ConcurrentList<ReserveNowRequest>();

                chargingStation1.OCPP.IN.OnReserveNowRequestReceived += (timestamp, sender, connection, reserveNowRequest, ct) => {
                    reserveNowRequests.TryAdd(reserveNowRequest);
                    return Task.CompletedTask;
                };


                var reservationId   = Reservation_Id.NewRandom;
                var evseId          = EVSE_Id.       Parse(1);
                // Charging station 1 is built with a sType2 connector. Asking for one it does not
                // have is a reservation the simulator rejects, and rightly so.
                var connectorType   = ConnectorType.sType2;

                var response        = await testCSMS1.ReserveNow(
                                                Destination:     SourceRouting.To( chargingStation1.Id),
                                                ReservationId:   reservationId,
                                                ExpiryDate:      Timestamp.Now + TimeSpan.FromHours(2),
                                                IdToken:         new IdToken(
                                                                     Value:             "22334455",
                                                                     Type:              IdTokenType.ISO14443,
                                                                     AdditionalInfos:   [
                                                                                            new AdditionalInfo(
                                                                                                AdditionalIdToken:   "123",
                                                                                                Type:                "typetype",
                                                                                                CustomData:          null
                                                                                            )
                                                                                        ],
                                                                     CustomData:        null
                                                                 ),
                                                ConnectorType:   connectorType,
                                                EVSEId:          evseId,
                                                GroupIdToken:    new IdToken(
                                                                     Value:             "55667788",
                                                                     Type:              IdTokenType.ISO14443,
                                                                     AdditionalInfos:   [
                                                                                            new AdditionalInfo(
                                                                                                AdditionalIdToken:   "567",
                                                                                                Type:                "type2type2",
                                                                                                CustomData:          null
                                                                                            )
                                                                                        ],
                                                                     CustomData:        null
                                                                 ),
                                                CustomData:      null
                                            );


                // The charging station answers first, and reports the connector Reserved after that.
                await FollowUpExchanged(1);
                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(ReservationStatus.Accepted));

                    Assert.That(reserveNowRequests.Count,                                    Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(1));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(ReserveNow_Test)} preconditions failed!");

        }

        #endregion

        #region AReservationForNoEVSEInParticular_SaysWhetherAllAreTakenOrOutOfService()

        /// <summary>
        /// Without an EVSE, "Occupied" says that somebody else has them all, and
        /// "Unavailable" that none is in service.
        /// </summary>
        [Test]
        public void AReservationForNoEVSEInParticular_SaysWhetherAllAreTakenOrOutOfService()
        {

            Assert.That(chargingStation1, Is.Not.Null);

            ReservationStatus Reserve(UInt64 Id)
                => chargingStation1!.Reserve(
                       new ReserveNowRequest(
                           Destination:   SourceRouting.To(chargingStation1.Id),
                           Id:            Reservation_Id.Parse(Id),
                           ExpiryDate:    Timestamp.Now + TimeSpan.FromHours(2),
                           IdToken:       new IdToken("22334455", IdTokenType.ISO14443)
                       ),
                       Timestamp.Now
                   );

            chargingStation1!.AdminStatus  = OperationalStatus.Inoperative;
            var stationOutOfService        = Reserve(1);

            chargingStation1. AdminStatus  = OperationalStatus.Operative;
            var first                      = Reserve(1);
            var second                     = Reserve(2);

            Assert.That(chargingStation1.TryGetEVSE(EVSE_Id.Parse(1), out var evse), Is.True);

            evse!.AdminStatus              = OperationalStatus.Inoperative;
            var evseOutOfService           = Reserve(2);

            Assert.Multiple(() => {
                Assert.That(stationOutOfService,  Is.EqualTo(ReservationStatus.Unavailable));
                Assert.That(first,                Is.EqualTo(ReservationStatus.Accepted));
                Assert.That(second,               Is.EqualTo(ReservationStatus.Occupied));
                Assert.That(evseOutOfService,     Is.EqualTo(ReservationStatus.Unavailable));
            });

        }

        #endregion

        #region CancelReservation_Test()

        /// <summary>
        /// A test for creating and deleting a reservation at a charging station.
        /// </summary>
        [Test]
        public async Task CancelReservation_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var cancelReservationRequests = new ConcurrentList<CancelReservationRequest>();

                chargingStation1.OCPP.IN.OnCancelReservationRequestReceived += (timestamp, sender, connection, cancelReservationRequest, ct) => {
                    cancelReservationRequests.TryAdd(cancelReservationRequest);
                    return Task.CompletedTask;
                };

                var reservationId  = Reservation_Id.NewRandom;
                var response       = await testCSMS1.CancelReservation(
                                               Destination:     SourceRouting.To(chargingStation1.Id),
                                               ReservationId:   reservationId,
                                               CustomData:      null
                                           );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(CancelReservationStatus.Rejected));

                    Assert.That(cancelReservationRequests.Count,                             Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(CancelReservation_Test)} preconditions failed!");

        }

        #endregion

        #region RequestStartStopTransaction_Test()

        /// <summary>
        /// A test starting and stopping a charging session/transaction.
        /// </summary>
        [Test]
        public async Task RequestStartStopTransaction_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var requestStartTransactionRequests  = new ConcurrentList<RequestStartTransactionRequest>();
                var requestStopTransactionRequests   = new ConcurrentList<RequestStopTransactionRequest>();

                chargingStation1.OCPP.IN.OnRequestStartTransactionRequestReceived += (timestamp, sender, connection, requestStartTransactionRequest, ct) => {
                    requestStartTransactionRequests.TryAdd(requestStartTransactionRequest);
                    return Task.CompletedTask;
                };

                chargingStation1.OCPP.IN.OnRequestStopTransactionRequestReceived  += (timestamp, sender, connection, requestStopTransactionRequest, ct) => {
                    requestStopTransactionRequests. TryAdd(requestStopTransactionRequest);
                    return Task.CompletedTask;
                };

                var startResponse = await testCSMS1.StartCharging(
                                              Destination:                        SourceRouting.To(chargingStation1.Id),
                                              RequestStartTransactionRequestId:   RemoteStart_Id.NewRandom,
                                              IdToken:                            new IdToken(
                                                                                      Value:             "aabbccdd",
                                                                                      Type:              IdTokenType.ISO14443,
                                                                                      AdditionalInfos:   null,
                                                                                      CustomData:        null
                                                                                  ),
                                              EVSEId:                             EVSE_Id.Parse(1),
                                              ChargingProfile:                    null,
                                              GroupIdToken:                       new IdToken(
                                                                                      Value:             "cafebabe",
                                                                                      Type:              IdTokenType.ISO14443,
                                                                                      AdditionalInfos:   null,
                                                                                      CustomData:        null
                                                                                  ),
                                              CustomData:                         null
                                          );


                // The charging station answers first and sends its follow-up message after that,
                // on its own.
                await FollowUpExchanged(1);

                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(startResponse.Result.ResultCode,                             Is.EqualTo(ResultCode.OK));
                    Assert.That(startResponse.TransactionId.HasValue,                        Is.True);

                    Assert.That(requestStartTransactionRequests.Count,                       Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(1));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

                await Task.Delay(500);

                if (startResponse.TransactionId.HasValue)
                {

                    var stopResponse = await testCSMS1.StopCharging(
                                                 Destination:     SourceRouting.To(chargingStation1.Id),
                                                 TransactionId:   startResponse.TransactionId.Value,
                                                 CustomData:      null
                                             );

                    // As after the start: the charging station answers first and sends its
                    // follow-up message after that, on its own.
                    await FollowUpExchanged(2);

                    await EveryMessageHandled();

                    Assert.Multiple(() => {

                        Assert.That(stopResponse.Result.ResultCode,                              Is.EqualTo(ResultCode.OK));

                        Assert.That(requestStopTransactionRequests.Count,                        Is.EqualTo(1));

                        // The counters run for the whole test, so these are running totals, not just the last exchange.
                        Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(2));
                        Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                        Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(2));

                        Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(2));
                        Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(2));
                        Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                        Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(2));
                        Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                        Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(2));

                        Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(2));
                        Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(2));
                        Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                    });

                }

            }

            else
                Assert.Fail($"{nameof(RequestStartStopTransaction_Test)} preconditions failed!");

        }

        #endregion

        #region GetTransactionStatus_Test()

        /// <summary>
        /// A test gettig the current status of a charging session/transaction.
        /// </summary>
        [Test]
        public async Task GetTransactionStatus_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var unlockConnectorRequests = new ConcurrentList<GetTransactionStatusRequest>();

                chargingStation1.OCPP.IN.OnGetTransactionStatusRequestReceived += (timestamp, sender, connection, unlockConnectorRequest, ct) => {
                    unlockConnectorRequests.TryAdd(unlockConnectorRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.GetTransactionStatus(
                                         Destination:    SourceRouting.To( chargingStation1.Id),
                                         TransactionId:   null,
                                         CustomData:      null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    //Assert.That(response.Status,                                             Is.EqualTo(ChargingProfileStatus.Accepted));

                    Assert.That(unlockConnectorRequests.Count,                               Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(GetTransactionStatus_Test)} preconditions failed!");

        }

        #endregion

        #region SetChargingProfile_Test()

        /// <summary>
        /// A test setting a charging profile at a charging station.
        /// </summary>
        [Test]
        public async Task SetChargingProfile_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var setChargingProfileRequests = new ConcurrentList<SetChargingProfileRequest>();

                chargingStation1.OCPP.IN.OnSetChargingProfileRequestReceived += (timestamp, sender, connection, setChargingProfileRequest, ct) => {
                    setChargingProfileRequests.TryAdd(setChargingProfileRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.SetChargingProfile(
                                   Destination:    SourceRouting.To(   chargingStation1.Id),
                                   EVSEId:            chargingStation1.EVSEs.First().Id,
                                   ChargingProfile:   new ChargingProfile(
                                                          Id:        ChargingProfile_Id.NewRandom,
                                                          StackLevel:               1,
                                                          ChargingProfilePurpose:   ChargingProfilePurpose.TxDefaultProfile,
                                                          ChargingProfileKind:      ChargingProfileKinds.   Absolute,
                                                          ChargingSchedules:        [
                                                                                        new ChargingSchedule(
                                                                                            Id:                        ChargingSchedule_Id.NewRandom(),
                                                                                            ChargingRateUnit:          ChargingRateUnits.Watts,
                                                                                            ChargingSchedulePeriods:   [
                                                                                                                           new ChargingSchedulePeriod(
                                                                                                                               StartPeriod:      TimeSpan.Zero,
                                                                                                                               Limit:            ChargingRateValue.ParseWatts(20),
                                                                                                                               NumberOfPhases:   3,
                                                                                                                               PhaseToUse:       PhasesToUse.Three,
                                                                                                                               CustomData:       null
                                                                                                                           )
                                                                                                                       ],
                                                                                            StartSchedule:             Timestamp.Now,
                                                                                            Duration:                  TimeSpan.FromMinutes(30),
                                                                                            MinChargingRate:           ChargingRateValue.ParseWatts(6),
                                                                                            SalesTariff:               new SalesTariff(
                                                                                                                           Id:                   SalesTariff_Id.NewRandom,
                                                                                                                           SalesTariffEntries:   [
                                                                                                                                                     new SalesTariffEntry(
                                                                                                                                                         RelativeTimeInterval:   new RelativeTimeInterval(
                                                                                                                                                                                     Start:        TimeSpan.Zero,
                                                                                                                                                                                     Duration:     TimeSpan.FromMinutes(30),
                                                                                                                                                                                     CustomData:   null
                                                                                                                                                                                 ),
                                                                                                                                                         EPriceLevel:            1,
                                                                                                                                                         ConsumptionCosts:       [
                                                                                                                                                                                     new ConsumptionCost(
                                                                                                                                                                                         StartValue:   1,
                                                                                                                                                                                         Costs:        [
                                                                                                                                                                                                           new Cost(
                                                                                                                                                                                                               CostKind:           CostKinds.CarbonDioxideEmission,
                                                                                                                                                                                                               Amount:             200,
                                                                                                                                                                                                               AmountMultiplier:   3,
                                                                                                                                                                                                               CustomData:         null
                                                                                                                                                                                                           )
                                                                                                                                                                                                       ],
                                                                                                                                                                                         CustomData:   null
                                                                                                                                                                                     )
                                                                                                                                                                                 ],
                                                                                                                                                         CustomData:             null
                                                                                                                                                     )
                                                                                                                                                 ],
                                                                                                                           Description:          "Green Charging ++",
                                                                                                                           NumEPriceLevels:      1,
                                                                                                                           CustomData:           null
                                                                                                                       ),
                                                                                            CustomData:                null
                                                                                        )
                                                                                    ],
                                                          CustomData:               null
                                                      ),
                                   CustomData:        null
                               );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(ChargingProfileStatus.Accepted));

                    Assert.That(setChargingProfileRequests.Count,                            Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(SetChargingProfile_Test)} preconditions failed!");

        }

        #endregion

        #region GetChargingProfiles_Test()

        /// <summary>
        /// A test requesting charging profiles from a charging station.
        /// </summary>
        [Test]
        public async Task GetChargingProfiles_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var getChargingProfilesRequests = new ConcurrentList<GetChargingProfilesRequest>();

                chargingStation1.OCPP.IN.OnGetChargingProfilesRequestReceived += (timestamp, sender, connection, getChargingProfilesRequest, ct) => {
                    getChargingProfilesRequests.TryAdd(getChargingProfilesRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.GetChargingProfiles(
                                         Destination:    SourceRouting.To(                chargingStation1.Id),
                                         GetChargingProfilesRequestId:   1,
                                         ChargingProfile:                new ChargingProfileCriterion(
                                                                             ChargingProfilePurpose:   ChargingProfilePurpose.TxDefaultProfile,
                                                                             StackLevel:               1,
                                                                             ChargingProfileIds:       [
                                                                                                           ChargingProfile_Id.Parse(123)
                                                                                                       ],
                                                                             ChargingLimitSources:     [
                                                                                                           ChargingLimitSource.SO
                                                                                                       ],
                                                                             CustomData:               null
                                                                         ),
                                         EVSEId:                         EVSE_Id.Parse(1),
                                         CustomData:                     null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(GetChargingProfileStatus.NoProfiles));

                    Assert.That(getChargingProfilesRequests.Count,                           Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(GetChargingProfiles_Test)} preconditions failed!");

        }

        #endregion

        #region ClearChargingProfile_Test()

        /// <summary>
        /// A test deleting a charging profile from a charging station.
        /// </summary>
        [Test]
        public async Task ClearChargingProfile_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var getChargingProfilesRequests = new ConcurrentList<ClearChargingProfileRequest>();

                chargingStation1.OCPP.IN.OnClearChargingProfileRequestReceived += (timestamp, sender, connection, getChargingProfilesRequest, ct) => {
                    getChargingProfilesRequests.TryAdd(getChargingProfilesRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.ClearChargingProfile(
                                         Destination:    SourceRouting.To(           chargingStation1.Id),
                                         ChargingProfileId:         ChargingProfile_Id.Parse(123),
                                         ChargingProfileCriteria:   new ClearChargingProfile(
                                                                        EVSEId:                   EVSE_Id.Parse(1),
                                                                        ChargingProfilePurpose:   ChargingProfilePurpose.TxDefaultProfile,
                                                                        StackLevel:               1,
                                                                        CustomData:               null
                                                                    ),
                                         CustomData:                null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(ClearChargingProfileStatus.Unknown));

                    Assert.That(getChargingProfilesRequests.Count,                           Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(ClearChargingProfile_Test)} preconditions failed!");

        }

        #endregion

        #region GetCompositeSchedule_Test()

        /// <summary>
        /// A test requesting the composite schedule from a charging station.
        /// </summary>
        [Test]
        public async Task GetCompositeSchedule_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var getCompositeScheduleRequests = new ConcurrentList<GetCompositeScheduleRequest>();

                chargingStation1.OCPP.IN.OnGetCompositeScheduleRequestReceived += (timestamp, sender, connection, getCompositeScheduleRequest, ct) => {
                    getCompositeScheduleRequests.TryAdd(getCompositeScheduleRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.GetCompositeSchedule(
                                         Destination:    SourceRouting.To(    chargingStation1.Id),
                                         Duration:           TimeSpan.FromSeconds(1),
                                         EVSEId:             EVSE_Id.Parse(1),
                                         ChargingRateUnit:   ChargingRateUnits.Watts,
                                         CustomData:         null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(GenericStatus.Accepted));

                    Assert.That(getCompositeScheduleRequests.Count,                          Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(GetCompositeSchedule_Test)} preconditions failed!");

        }

        #endregion

        #region UpdateDynamicSchedule_Test()

        /// <summary>
        /// A test updating the dynamic charging schedule for the given charging profile.
        /// </summary>
        [Test]
        public async Task UpdateDynamicSchedule_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var updateDynamicScheduleRequests = new ConcurrentList<UpdateDynamicScheduleRequest>();

                chargingStation1.OCPP.IN.OnUpdateDynamicScheduleRequestReceived += (timestamp, sender, connection, updateDynamicScheduleRequest, ct) => {
                    updateDynamicScheduleRequests.TryAdd(updateDynamicScheduleRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.UpdateDynamicSchedule(

                                         Destination:           SourceRouting.To(chargingStation1.Id),

                                         ChargingProfileId:     ChargingProfile_Id.Parse(1),
                                         ScheduleUpdate:        new ChargingScheduleUpdate(

                                                                    Limit:                 ChargingRateValue.ParseWatts( 1),
                                                                    Limit_L2:              ChargingRateValue.ParseWatts( 2),
                                                                    Limit_L3:              ChargingRateValue.ParseWatts( 3),

                                                                    DischargeLimit:        ChargingRateValue.ParseWatts(-4),
                                                                    DischargeLimit_L2:     ChargingRateValue.ParseWatts(-5),
                                                                    DischargeLimit_L3:     ChargingRateValue.ParseWatts(-6),

                                                                    Setpoint:              ChargingRateValue.ParseWatts( 7),
                                                                    Setpoint_L2:           ChargingRateValue.ParseWatts( 8),
                                                                    Setpoint_L3:           ChargingRateValue.ParseWatts( 9),

                                                                    SetpointReactive:      ChargingRateValue.ParseWatts(10),
                                                                    SetpointReactive_L2:   ChargingRateValue.ParseWatts(11),
                                                                    SetpointReactive_L3:   ChargingRateValue.ParseWatts(12)

                                                                ),

                                         CustomData:            null

                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    // There is no dynamic charging profile 1 (K28.FR.11).
                    Assert.That(response.Status,                                             Is.EqualTo(ChargingProfileStatus.Rejected));
                    Assert.That(response.StatusInfo?.ReasonCode,                             Is.EqualTo("InvalidProfile"));

                    Assert.That(updateDynamicScheduleRequests.Count,                         Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(UpdateDynamicSchedule_Test)} preconditions failed!");

        }

        #endregion

        #region NotifyAllowedEnergyTransfer_Test()

        /// <summary>
        /// A test updating the list of authorized energy services.
        /// </summary>
        [Test]
        public async Task NotifyAllowedEnergyTransfer_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var notifyAllowedEnergyTransferRequests = new ConcurrentList<NotifyAllowedEnergyTransferRequest>();

                chargingStation1.OCPP.IN.OnNotifyAllowedEnergyTransferRequestReceived += (timestamp, sender, connection, notifyAllowedEnergyTransferRequest, ct) => {
                    notifyAllowedEnergyTransferRequests.TryAdd(notifyAllowedEnergyTransferRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.NotifyAllowedEnergyTransfer(
                                         Destination:    SourceRouting.To(              chargingStation1.Id),
                                         TransactionId:                Transaction_Id.Parse("DEGEFE12345678"),
                                         AllowedEnergyTransferModes:   [
                                                                           EnergyTransferMode.AC_SinglePhase,
                                                                           EnergyTransferMode.AC_ThreePhases
                                                                       ],
                                         CustomData:                   null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));

                    // This charging station does not speak ISO 15118, and knows no such transaction (Q02.FR.06).
                    Assert.That(response.Status,                                             Is.EqualTo(NotifyAllowedEnergyTransferStatus.Rejected));

                    Assert.That(notifyAllowedEnergyTransferRequests.Count,                   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(NotifyAllowedEnergyTransfer_Test)} preconditions failed!");

        }

        #endregion

        #region UsePriorityCharging_Test()

        /// <summary>
        /// A test switching to the priority charging profile.
        /// </summary>
        [Test]
        public async Task UsePriorityCharging_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var usePriorityChargingRequests = new ConcurrentList<UsePriorityChargingRequest>();

                chargingStation1.OCPP.IN.OnUsePriorityChargingRequestReceived += (timestamp, sender, connection, usePriorityChargingRequest, ct) => {
                    usePriorityChargingRequests.TryAdd(usePriorityChargingRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.UsePriorityCharging(
                                         Destination:    SourceRouting.To( chargingStation1.Id),
                                         TransactionId:   Transaction_Id.Parse("1234"),
                                         Activate:        true,
                                         CustomData:      null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    // There is no transaction "1234" (K21.FR.02).
                    Assert.That(response.Status,                                             Is.EqualTo(PriorityChargingStatus.Rejected));
                    Assert.That(response.StatusInfo?.ReasonCode,                             Is.EqualTo("TxNotFound"));

                    Assert.That(usePriorityChargingRequests.Count,                           Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(UsePriorityCharging_Test)} preconditions failed!");

        }

        #endregion

        #region UnlockConnector_Test()

        /// <summary>
        /// A test unlocking an EVSE/connector at a charging station.
        /// </summary>
        [Test]
        public async Task UnlockConnector_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var unlockConnectorRequests = new ConcurrentList<UnlockConnectorRequest>();

                chargingStation1.OCPP.IN.OnUnlockConnectorRequestReceived += (timestamp, sender, connection, unlockConnectorRequest, ct) => {
                    unlockConnectorRequests.TryAdd(unlockConnectorRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.UnlockConnector(
                                         Destination:     SourceRouting.To(chargingStation1.Id),
                                         EVSEId:          chargingStation1.EVSEs.First().Id,
                                         ConnectorId:     chargingStation1.EVSEs.First().Connectors.First().Id,
                                         CustomData:      null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(UnlockStatus.Unlocked));

                    Assert.That(unlockConnectorRequests.Count,                               Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(UnlockConnector_Test)} preconditions failed!");

        }

        #endregion


        #region SendAFRRSignal_Test()

        /// <summary>
        /// A test sending an AFRR signal to a charging station.
        /// </summary>
        [Test]
        public async Task SendAFRRSignal_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var afrrSignalRequestRequests = new ConcurrentList<AFRRSignalRequest>();

                chargingStation1.OCPP.IN.OnAFRRSignalRequestReceived += (timestamp, sender, connection, afrrSignalRequestRequest, ct) => {
                    afrrSignalRequestRequests.TryAdd(afrrSignalRequestRequest);
                    return Task.CompletedTask;
                };

                var response = await testCSMS1.SendAFRRSignal(
                                         Destination:    SourceRouting.To(       chargingStation1.Id),
                                         ActivationTimestamp:   Timestamp.Now,
                                         Signal:                AFRR_Signal.Parse(-1),
                                         CustomData:            null
                                     );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(GenericStatus.Accepted));

                    Assert.That(afrrSignalRequestRequests.Count,                             Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(SendAFRRSignal_Test)} preconditions failed!");

        }

        #endregion


        #region SetDisplayMessage_Test()

        /// <summary>
        /// A test setting the display message at a charging station.
        /// </summary>
        [Test]
        public async Task SetDisplayMessage_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var setDisplayMessageRequests = new ConcurrentList<SetDisplayMessageRequest>();

                chargingStation1.OCPP.IN.OnSetDisplayMessageRequestReceived += (timestamp, sender, connection, setDisplayMessageRequest, ct) => {
                    setDisplayMessageRequests.TryAdd(setDisplayMessageRequest);
                    return Task.CompletedTask;
                };

                var message   = RandomExtensions.RandomString(10);

                var response  = await testCSMS1.SetDisplayMessage(
                                          Destination:   SourceRouting.To(chargingStation1.Id),
                                          Message:       new MessageInfo(
                                                             Id:               DisplayMessage_Id.NewRandom,
                                                             Priority:         MessagePriority.AlwaysFront,
                                                             Messages:         new MessageContents(
                                                                                   Content:      message,
                                                                                   Format:       MessageFormat.UTF8,
                                                                                   Language:     Language_Id.Parse("de"),
                                                                                   CustomData:   null
                                                                               ),
                                                             State:            MessageState.Charging,
                                                             StartTimestamp:   Timestamp.Now,
                                                             EndTimestamp:     Timestamp.Now + TimeSpan.FromDays(1),
                                                             TransactionId:    null,
                                                             CustomData:       null
                                                         ),
                                          CustomData:    null
                                      );


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(response.Status,                                             Is.EqualTo(DisplayMessageStatus.Accepted));

                    Assert.That(setDisplayMessageRequests.Count,                             Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(SetDisplayMessage_Test)} preconditions failed!");

        }

        #endregion

        #region GetDisplayMessages_Test()

        /// <summary>
        /// A test getting the display messages from a charging station.
        /// </summary>
        [Test]
        public async Task GetDisplayMessages_Test()
        {

            if (testCSMS1                                           is not null &&
                testBackendWebSockets1                              is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)

            {

                var setDisplayMessageRequests = new ConcurrentList<SetDisplayMessageRequest>();

                chargingStation1.OCPP.IN.OnSetDisplayMessageRequestReceived += (timestamp, sender, connection, setDisplayMessageRequest, ct) => {
                    setDisplayMessageRequests.TryAdd(setDisplayMessageRequest);
                    return Task.CompletedTask;
                };

                var messageIds = new[] {
                                     DisplayMessage_Id.NewRandom,
                                     DisplayMessage_Id.NewRandom,
                                     DisplayMessage_Id.NewRandom,
                                     DisplayMessage_Id.NewRandom,
                                     DisplayMessage_Id.NewRandom,
                                     DisplayMessage_Id.NewRandom,
                                     DisplayMessage_Id.NewRandom,
                                     DisplayMessage_Id.NewRandom,
                                     DisplayMessage_Id.NewRandom,
                                     DisplayMessage_Id.NewRandom
                                 };

                for (var i = 1; i <= 10; i++) {

                    var setMessage   = RandomExtensions.RandomString(10);

                    var setResponse  = await testCSMS1.SetDisplayMessage(
                                                 Destination:   SourceRouting.To( chargingStation1.Id),
                                                 Message:       new MessageInfo(
                                                                    Id:               messageIds[i-1],
                                                                    Priority:         i > 7 ? MessagePriority.InFront : MessagePriority.NormalCycle,
                                                                    Messages:         new MessageContents(
                                                                                          Content:      $"{i}:{setMessage}",
                                                                                          Format:       MessageFormat.UTF8,
                                                                                          Language:     Language_Id.Parse("de"),
                                                                                          CustomData:   null
                                                                                      ),
                                                                    State:            i > 5 ? MessageState.Charging : MessageState.Idle,
                                                                    StartTimestamp:   Timestamp.Now,
                                                                    EndTimestamp:     Timestamp.Now + TimeSpan.FromDays(1),
                                                                    TransactionId:    null,
                                                                    CustomData:       null
                                                                ),
                                                 CustomData:    null
                                             );

                    Assert.Multiple(() => {
                        Assert.That(setResponse.Result.ResultCode,                           Is.EqualTo(ResultCode.OK));
                        Assert.That(setDisplayMessageRequests.Count,                         Is.EqualTo(i));
                    });

                }

                await EveryMessageHandled();

                Assert.Multiple(() => {

                    // The counters run for the whole test, so these are running totals, not just the last exchange.
                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(10));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo( 0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(10));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo( 0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo( 0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo( 0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo( 0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo( 0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo( 0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(10));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(10));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo( 0));

                });

                await Task.Delay(500);


                var getDisplayMessagesRequests     = new ConcurrentList<GetDisplayMessagesRequest>();
                var notifyDisplayMessagesRequests  = new ConcurrentList<CS.NotifyDisplayMessagesRequest>();

                chargingStation1.OCPP.IN. OnGetDisplayMessagesRequestReceived    += (timestamp, sender, connection, getDisplayMessagesRequest, ct) => {
                    getDisplayMessagesRequests.   TryAdd(getDisplayMessagesRequest);
                    return Task.CompletedTask;
                };

                testCSMS1.      OCPP.IN. OnNotifyDisplayMessagesRequestReceived += (timestamp, sender, connection, notifyDisplayMessagesRequest, ct) => {
                    notifyDisplayMessagesRequests.TryAdd(notifyDisplayMessagesRequest);
                    return Task.CompletedTask;
                };


                var getResponse1  = await testCSMS1.GetDisplayMessages(
                                              Destination:                   SourceRouting.To(chargingStation1.Id),
                                              GetDisplayMessagesRequestId:   1,
                                              Ids:                           null,
                                              Priority:                      null,
                                              State:                         null,
                                              CustomData:                    null
                                          );

                Assert.Multiple(() => {
                    Assert.That(getResponse1.Result.ResultCode,     Is.EqualTo(ResultCode.OK));
                    Assert.That(getDisplayMessagesRequests.Count,   Is.EqualTo(1));
                });

                await Task.Delay(500);

                await EveryMessageHandled();

                Assert.Multiple(() => {

                    // The counters run for the whole test, so these are running totals, not just the last exchange.
                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(11));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo( 0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(11));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo( 1));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo( 1));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo( 0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo( 1));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo( 0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo( 1));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(11));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(11));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo( 0));

                });


                var getResponse2  = await testCSMS1.GetDisplayMessages(
                                              Destination:                   SourceRouting.To(chargingStation1.Id),
                                              GetDisplayMessagesRequestId:   2,
                                              Ids:                           [
                                                                                 messageIds[0],
                                                                                 messageIds[2],
                                                                                 messageIds[4]
                                                                             ],
                                              Priority:                      null,
                                              State:                         null,
                                              CustomData:                    null
                                          );

                Assert.Multiple(() => {
                    Assert.That(getResponse2.Result.ResultCode,     Is.EqualTo(ResultCode.OK));
                    Assert.That(getDisplayMessagesRequests.Count,   Is.EqualTo(2));
                });

                await Task.Delay(500);


                var getResponse3  = await testCSMS1.GetDisplayMessages(
                                              Destination:                   SourceRouting.To(chargingStation1.Id),
                                              GetDisplayMessagesRequestId:   3,
                                              Ids:                           null,
                                              Priority:                      null,
                                              State:                         MessageState.Charging,
                                              CustomData:                    null
                                          );

                Assert.Multiple(() => {
                    Assert.That(getResponse3.Result.ResultCode,     Is.EqualTo(ResultCode.OK));
                    Assert.That(getDisplayMessagesRequests.Count,   Is.EqualTo(3));
                });

                await Task.Delay(500);


                var getResponse4  = await testCSMS1.GetDisplayMessages(
                                              Destination:                   SourceRouting.To(chargingStation1.Id),
                                              GetDisplayMessagesRequestId:   4,
                                              Ids:                           null,
                                              Priority:                      MessagePriority.InFront,
                                              State:                         null,
                                              CustomData:                    null
                                          );

                Assert.Multiple(() => {
                    Assert.That(getResponse4.Result.ResultCode,     Is.EqualTo(ResultCode.OK));
                    Assert.That(getDisplayMessagesRequests.Count,   Is.EqualTo(4));
                });

                await Task.Delay(500);


                Assert.Multiple(() => {

                    Assert.That(notifyDisplayMessagesRequests.Count,                     Is.EqualTo(4));

                    Assert.That(notifyDisplayMessagesRequests[0].MessageInfos.Count(),   Is.EqualTo(10));
                    Assert.That(notifyDisplayMessagesRequests[1].MessageInfos.Count(),   Is.EqualTo( 3));
                    Assert.That(notifyDisplayMessagesRequests[2].MessageInfos.Count(),   Is.EqualTo( 5));
                    Assert.That(notifyDisplayMessagesRequests[3].MessageInfos.Count(),   Is.EqualTo( 3));

                });

            }

            else
                Assert.Fail($"{nameof(GetDisplayMessages_Test)} preconditions failed!");

        }

        #endregion

        #region ClearDisplayMessage_Test()

        /// <summary>
        /// A test removing a display message from a charging station.
        /// </summary>
        [Test]
        public async Task ClearDisplayMessage_Test()
        {

            if (testCSMS1                                           is not null &&
                testBackendWebSockets1                              is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)

            {

                var setDisplayMessageRequests = new ConcurrentList<SetDisplayMessageRequest>();

                chargingStation1.OCPP.IN.OnSetDisplayMessageRequestReceived += (timestamp, sender, connection, setDisplayMessageRequest, ct) => {
                    setDisplayMessageRequests.TryAdd(setDisplayMessageRequest);
                    return Task.CompletedTask;
                };

                var messageId1    = DisplayMessage_Id.NewRandom;
                var message1      = RandomExtensions.RandomString(10);

                var setResponse1  = await testCSMS1.SetDisplayMessage(
                                              Destination:   SourceRouting.To( chargingStation1.Id),
                                              Message:       new MessageInfo(
                                                                 Id:               messageId1,
                                                                 Priority:         MessagePriority.InFront,
                                                                 Messages:         new MessageContents(
                                                                                       Content:      message1,
                                                                                       Format:       MessageFormat.UTF8,
                                                                                       Language:     Language_Id.Parse("de"),
                                                                                       CustomData:   null
                                                                                   ),
                                                                 State:            MessageState.Charging,
                                                                 StartTimestamp:   Timestamp.Now,
                                                                 EndTimestamp:     Timestamp.Now + TimeSpan.FromDays(1),
                                                                 TransactionId:    null,
                                                                 CustomData:       null
                                                             ),
                                              CustomData:    null
                                          );

                Assert.Multiple(() => {
                    Assert.That(setResponse1.Result.ResultCode,    Is.EqualTo(ResultCode.OK));
                    Assert.That(setDisplayMessageRequests.Count,   Is.EqualTo(1));
                });


                var messageId2    = DisplayMessage_Id.NewRandom;
                var message2      = RandomExtensions.RandomString(10);

                var setResponse2  = await testCSMS1.SetDisplayMessage(
                                              Destination:   SourceRouting.To( chargingStation1.Id),
                                              Message:       new MessageInfo(
                                                                 Id:               messageId2,
                                                                 Priority:         MessagePriority.InFront,
                                                                 Messages:         new MessageContents(
                                                                                       Content:      message2,
                                                                                       Format:       MessageFormat.UTF8,
                                                                                       Language:     Language_Id.Parse("de"),
                                                                                       CustomData:   null
                                                                                   ),
                                                                 State:            MessageState.Charging,
                                                                 StartTimestamp:   Timestamp.Now,
                                                                 EndTimestamp:     Timestamp.Now + TimeSpan.FromDays(1),
                                                                 TransactionId:    null,
                                                                 CustomData:       null
                                                             ),
                                              CustomData:    null
                                          );

                Assert.Multiple(() => {
                    Assert.That(setResponse2.Result.ResultCode,    Is.EqualTo(ResultCode.OK));
                    Assert.That(setDisplayMessageRequests.Count,   Is.EqualTo(2));
                });


                // Get Messages BEFORE
                var getDisplayMessagesRequests = new ConcurrentList<GetDisplayMessagesRequest>();

                chargingStation1.OCPP.IN.OnGetDisplayMessagesRequestReceived += (timestamp, sender, connection, getDisplayMessagesRequest, ct) => {
                    getDisplayMessagesRequests.TryAdd(getDisplayMessagesRequest);
                    return Task.CompletedTask;
                };


                var notifyDisplayMessagesRequests = new ConcurrentList<CS.NotifyDisplayMessagesRequest>();

                testCSMS1.OCPP.IN.OnNotifyDisplayMessagesRequestReceived += (timestamp, sender, connection, notifyDisplayMessagesRequest, ct) => {
                    notifyDisplayMessagesRequests.TryAdd(notifyDisplayMessagesRequest);
                    return Task.CompletedTask;
                };


                var getResponse1  = await testCSMS1.GetDisplayMessages(
                                              Destination:                   SourceRouting.To(chargingStation1.Id),
                                              GetDisplayMessagesRequestId:   1,
                                              Ids:                           null,
                                              Priority:                      null,
                                              State:                         null,
                                              CustomData:                    null
                                          );

                Assert.Multiple(() => {
                    Assert.That(getResponse1.Result.ResultCode,     Is.EqualTo(ResultCode.OK));
                    Assert.That(getDisplayMessagesRequests.Count,   Is.EqualTo(1));
                });

                await Task.Delay(500);


                // Delete message #1
                var clearDisplayMessageRequests = new ConcurrentList<ClearDisplayMessageRequest>();

                chargingStation1.OCPP.IN.OnClearDisplayMessageRequestReceived += (timestamp, sender, connection, clearDisplayMessageRequest, ct) => {
                    clearDisplayMessageRequests.TryAdd(clearDisplayMessageRequest);
                    return Task.CompletedTask;
                };

                var clearResponse  = await testCSMS1.ClearDisplayMessage(
                                               Destination:       SourceRouting.To(chargingStation1.Id),
                                               DisplayMessageId:  messageId1,
                                               CustomData:        null
                                           );

                Assert.Multiple(() => {
                    Assert.That(clearResponse.Result.ResultCode,     Is.EqualTo(ResultCode.OK));
                    Assert.That(clearDisplayMessageRequests.Count,   Is.EqualTo(1));
                });

                await Task.Delay(500);


                // Get Messages AFTER
                var getResponse2  = await testCSMS1.GetDisplayMessages(
                                              Destination:                   SourceRouting.To(chargingStation1.Id),
                                              GetDisplayMessagesRequestId:   2,
                                              Ids:                           null,
                                              Priority:                      null,
                                              State:                         null,
                                              CustomData:                    null
                                          );

                Assert.Multiple(() => {
                    Assert.That(getResponse2.Result.ResultCode,     Is.EqualTo(ResultCode.OK));
                    Assert.That(getDisplayMessagesRequests.Count,   Is.EqualTo(2));
                });

                await Task.Delay(500);


                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(notifyDisplayMessagesRequests[0].MessageInfos.Count(),       Is.EqualTo(2));
                    Assert.That(notifyDisplayMessagesRequests[1].MessageInfos.Count(),       Is.EqualTo(1));

                    // The counters run for the whole test, so these are running totals, not just the last exchange.
                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(5));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(5));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(2));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(2));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(2));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(2));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(5));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(5));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(ClearDisplayMessage_Test)} preconditions failed!");

        }

        #endregion


        #region SendCostUpdate_Test()

        /// <summary>
        /// A test sending updated total costs.
        /// </summary>
        [Test]
        public async Task SendCostUpdate_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var costUpdatedRequests = new ConcurrentList<CostUpdatedRequest>();

                chargingStation1.OCPP.IN.OnCostUpdatedRequestReceived += (timestamp, sender, connection, costUpdatedRequest, ct) => {
                    costUpdatedRequests.TryAdd(costUpdatedRequest);
                    return Task.CompletedTask;
                };

                var message   = RandomExtensions.RandomString(10);

                var response  = await testCSMS1.SendCostUpdated(
                                          Destination:    SourceRouting.To( chargingStation1.Id),
                                          TotalCost:       1.02M,
                                          TransactionId:   Transaction_Id.NewRandom,
                                          CustomData:      null
                                      );

                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    //ClassicAssert.AreEqual(data.Reverse(),        response.Data?.ToString());

                    Assert.That(costUpdatedRequests.                                Count,   Is.EqualTo(1));
                    //ClassicAssert.AreEqual(vendorId,              dataTransferRequests.First().VendorId);
                    //ClassicAssert.AreEqual(messageId,             dataTransferRequests.First().MessageId);
                    //ClassicAssert.AreEqual(data,                  dataTransferRequests.First().Data?.ToString());

                    //Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    //Assert.That(response.Status,                                             Is.EqualTo(ResetStatus.Accepted));

                    //Assert.That(setMonitoringBaseRequests.Count,                             Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(SendCostUpdate_Test)} preconditions failed!");

        }

        #endregion

        #region RequestCustomerInformation_Test()

        /// <summary>
        /// A test for requesting customer information from a charging station.
        /// </summary>
        [Test]
        public async Task RequestCustomerInformation_Test()
        {

            if (testCSMS1                                            is not null &&
                chargingStation1                                     is not null &&

                csms1WebSocketJSONRequestsSent                       is not null &&
                csms1WebSocketJSONRequestErrorsReceived              is not null &&
                csms1WebSocketJSONResponsesReceived                  is not null &&
                csms1WebSocketJSONRequestsReceived                   is not null &&
                csms1WebSocketJSONResponsesSent                      is not null &&
                csms1WebSocketJSONResponseErrorsReceived             is not null &&

                chargingStation1                                     is not null &&
                chargingStation1WebSocketJSONRequestsSent            is not null &&
                chargingStation1WebSocketJSONRequestErrorsReceived   is not null &&
                chargingStation1WebSocketJSONResponsesReceived       is not null &&
                chargingStation1WebSocketJSONRequestsReceived        is not null &&
                chargingStation1WebSocketJSONResponsesSent           is not null &&
                chargingStation1WebSocketJSONResponseErrorsReceived  is not null)
            {

                var customerInformationRequests        = new ConcurrentList<CustomerInformationRequest>();
                var notifyCustomerInformationRequests  = new ConcurrentList<CS.NotifyCustomerInformationRequest>();

                chargingStation1.OCPP.IN.OnCustomerInformationRequestReceived += (timestamp, sender, connection, customerInformationRequest, ct) => {
                    customerInformationRequests.      TryAdd(customerInformationRequest);
                    return Task.CompletedTask;
                };

                testCSMS1.OCPP.IN.OnNotifyCustomerInformationRequestReceived += (timestamp, sender, connection, notifyCustomerInformationRequest, ct) => {
                    notifyCustomerInformationRequests.TryAdd(notifyCustomerInformationRequest);
                    return Task.CompletedTask;
                };


                var response = await testCSMS1.RequestCustomerInformation(
                                         Destination:    SourceRouting.To(                chargingStation1.Id),
                                         CustomerInformationRequestId:   1,
                                         Report:                         true,
                                         Clear:                          false,
                                         // Only one of idToken, customerCertificate and customerIdentifier may be given (N09.FR.09).
                                         IdToken:                        new IdToken(
                                                                             Value:                 "aabbccdd",
                                                                             Type:                  IdTokenType.ISO14443,
                                                                             AdditionalInfos:       [
                                                                                                        new AdditionalInfo(
                                                                                                            AdditionalIdToken:   "1234",
                                                                                                            Type:                "PIN",
                                                                                                            CustomData:          null
                                                                                                        )
                                                                                                    ],
                                                                             CustomData:            null
                                                                         ),
                                         CustomData:                     null
                                     );

                Assert.Multiple(() => {
                    Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    Assert.That(customerInformationRequests.                        Count,   Is.EqualTo(1));
                });

                await Task.Delay(500);

                await EveryMessageHandled();

                Assert.Multiple(() => {

                    Assert.That(notifyCustomerInformationRequests.                  Count,   Is.EqualTo(1));

                    //Assert.That(response.Result.ResultCode,                                  Is.EqualTo(ResultCode.OK));
                    //Assert.That(response.Status,                                             Is.EqualTo(ResetStatus.Accepted));

                    //Assert.That(setMonitoringBaseRequests.Count,                             Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsSent.                     Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONRequestErrorsReceived.            Count,   Is.EqualTo(0));
                    Assert.That(csms1WebSocketJSONResponsesReceived.                Count,   Is.EqualTo(1));

                    Assert.That(csms1WebSocketJSONRequestsReceived.                 Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONResponsesSent.                    Count,   Is.EqualTo(1));
                    Assert.That(csms1WebSocketJSONResponseErrorsReceived.           Count,   Is.EqualTo(0));

                    Assert.That(chargingStation1WebSocketJSONRequestsSent.          Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONRequestErrorsReceived. Count,   Is.EqualTo(0));
                    Assert.That(chargingStation1WebSocketJSONResponsesReceived.     Count,   Is.EqualTo(1));

                    Assert.That(chargingStation1WebSocketJSONRequestsReceived.      Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponsesSent.         Count,   Is.EqualTo(1));
                    Assert.That(chargingStation1WebSocketJSONResponseErrorsReceived.Count,   Is.EqualTo(0));

                });

            }

            else
                Assert.Fail($"{nameof(RequestCustomerInformation_Test)} preconditions failed!");

        }

        #endregion


    }

}
