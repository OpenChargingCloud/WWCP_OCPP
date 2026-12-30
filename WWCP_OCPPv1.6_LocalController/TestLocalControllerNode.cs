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

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.DNS;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.Mail;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv1_6.CS;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.LocalController
{

    /// <summary>
    /// An OCPP 1.6 Local Controller node for testing.
    /// </summary>
    /// <remarks>
    /// It forwards what is not for itself. It has no filters of its own, as only the first filter
    /// of a request is asked: whoever wants to decide on something adds one to OCPP.FORWARD.
    ///
    /// What is for itself it answers where it can stand for a central system: when it answers to
    /// NetworkingNode_Id.CentralSystem as well (OCPP.IN.AnycastIds), the charge points
    /// behind it can boot and beat without one.
    /// </remarks>
    public class TestLocalControllerNode : ALocalControllerNode
    {

        #region Constructor(s)

        /// <summary>
        /// Create a new OCPP 1.6 local controller for testing.
        /// </summary>
        /// <param name="Id">The unique identification of this local controller.</param>
        /// <param name="VendorName">The vendor of this local controller.</param>
        /// <param name="Model">The model of this local controller.</param>
        public TestLocalControllerNode(NetworkingNode_Id  Id,
                                       String             VendorName,
                                       String             Model,
                                       String?            SerialNumber                     = null,
                                       String?            SoftwareVersion                  = null,
                                       I18NString?        Description                      = null,
                                       CustomData?        CustomData                       = null,

                                       SignaturePolicy?   SignaturePolicy                  = null,
                                       SignaturePolicy?   ForwardingSignaturePolicy        = null,

                                       Boolean            HTTPAPI_Disabled                 = false,
                                       IPPort?            HTTPAPI_Port                     = null,
                                       String?            HTTPAPI_ServerName               = null,
                                       String?            HTTPAPI_ServiceName              = null,
                                       EMailAddress?      HTTPAPI_RobotEMailAddress        = null,
                                       String?            HTTPAPI_RobotGPGPassphrase       = null,
                                       Boolean            HTTPAPI_EventLoggingDisabled     = false,

                                       DownloadAPI?       HTTPDownloadAPI                  = null,
                                       Boolean            HTTPDownloadAPI_Disabled         = false,
                                       HTTPPath?          HTTPDownloadAPI_Path             = null,
                                       String?            HTTPDownloadAPI_FileSystemPath   = null,

                                       UploadAPI?         HTTPUploadAPI                    = null,
                                       Boolean            HTTPUploadAPI_Disabled           = false,
                                       HTTPPath?          HTTPUploadAPI_Path               = null,
                                       String?            HTTPUploadAPI_FileSystemPath     = null,

                                       WebAPI?            WebAPI                           = null,
                                       Boolean            WebAPI_Disabled                  = false,
                                       HTTPPath?          WebAPI_Path                      = null,

                                       WebSocketServer?   ControlWebSocketServer           = null,

                                       TimeSpan?          DefaultRequestTimeout            = null,

                                       Boolean            DisableSendHeartbeats            = false,
                                       TimeSpan?          SendHeartbeatsEvery              = null,

                                       Boolean            DisableMaintenanceTasks          = false,
                                       TimeSpan?          MaintenanceEvery                 = null,

                                       DNSClient?         DNSClient                        = null,

                                       TimeProvider?      Clock                            = null)

            : base(Id,
                   VendorName,
                   Model,
                   SerialNumber,
                   SoftwareVersion,
                   Description,
                   CustomData,
                   SignaturePolicy,
                   ForwardingSignaturePolicy,
                   HTTPAPI_Disabled,
                   HTTPAPI_Port,
                   HTTPAPI_ServerName,
                   HTTPAPI_ServiceName,
                   HTTPAPI_RobotEMailAddress,
                   HTTPAPI_RobotGPGPassphrase,
                   HTTPAPI_EventLoggingDisabled,
                   HTTPDownloadAPI,
                   HTTPDownloadAPI_Disabled,
                   HTTPDownloadAPI_Path,
                   HTTPDownloadAPI_FileSystemPath,
                   HTTPUploadAPI,
                   HTTPUploadAPI_Disabled,
                   HTTPUploadAPI_Path,
                   HTTPUploadAPI_FileSystemPath,
                   WebAPI,
                   WebAPI_Disabled,
                   WebAPI_Path,
                   ControlWebSocketServer,
                   DefaultRequestTimeout,
                   DisableSendHeartbeats,
                   SendHeartbeatsEvery,
                   DisableMaintenanceTasks,
                   MaintenanceEvery,
                   DNSClient,
                   Clock)

        {

            #region OnBootNotification

            OCPP.IN.OnBootNotification += (timestamp,
                                           sender,
                                           connection,
                                           request,
                                           cancellationToken) =>

                Task.FromResult(
                    new BootNotificationResponse(
                        Request:             request,
                        Status:              RegistrationStatus.Accepted,
                        CurrentTime:         Now,
                        HeartbeatInterval:   TimeSpan.FromMinutes(5)
                    )
                );

            #endregion

            #region OnHeartbeat

            OCPP.IN.OnHeartbeat += (timestamp,
                                    sender,
                                    connection,
                                    request,
                                    cancellationToken) =>

                Task.FromResult(
                    new HeartbeatResponse(
                        Request:       request,
                        CurrentTime:   Now
                    )
                );

            #endregion

            #region OnDataTransfer

            // As the other test nodes: the text that came, backwards.
            OCPP.IN.OnDataTransfer += (timestamp,
                                       sender,
                                       connection,
                                       request,
                                       cancellationToken) =>

                Task.FromResult(
                    request.VendorId == Vendor_Id.GraphDefined

                        ? new DataTransferResponse(
                              Request:       request,
                              NetworkPath:   NetworkPath.From(Id),
                              Status:        DataTransferStatus.Accepted,
                              Data:          request.Data?.Type == JTokenType.String
                                                 ? request.Data.ToString().Reverse()
                                                 : request.Data
                          )

                        : new DataTransferResponse(
                              Request:       request,
                              NetworkPath:   NetworkPath.From(Id),
                              Status:        DataTransferStatus.UnknownVendorId
                          )
                );

            #endregion

        }

        #endregion

    }

}
