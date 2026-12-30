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

using System.Collections.Concurrent;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.DNS;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.Mail;
using org.GraphDefined.Vanaheimr.Hermod.Logging;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.WebSockets;

using cloud.charging.open.protocols.OCPPv1_6.CP;
using cloud.charging.open.protocols.OCPPv1_6.CS;
using cloud.charging.open.protocols.OCPPv1_6.NetworkingNode;
using cloud.charging.open.protocols.OCPP;
using Newtonsoft.Json.Linq;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6
{

    /// <summary>
    /// A Charge Point for testing.
    /// </summary>
    public partial class TestChargePointNode : AChargePointNode,
                                       IChargePointNode,
                                       IQueryDNSNode,
                                       IDNSPushTestNode,
                                       IQueryModbusNode,
                                       IOpenSSHTunnelNode,
                                       IEnrollCertificateNode,
                                       IFileTransferNode
    {

        #region Events

        #region Outgoing messages: Charge Point --(NN)-> Central System

        //#region OnBootNotification                 (Request/-Response)

        ///// <summary>
        ///// An event fired whenever a BootNotification request will be sent to the central system.
        ///// </summary>
        //public event OnBootNotificationRequestDelegate?                     OnBootNotificationRequest;

        ///// <summary>
        ///// An event fired whenever a response to a BootNotification request was received.
        ///// </summary>
        //public event OnBootNotificationResponseDelegate?                    OnBootNotificationResponse;

        //#endregion

        //#region OnHeartbeat                        (Request/-Response)

        ///// <summary>
        ///// An event fired whenever a Heartbeat request will be sent to the central system.
        ///// </summary>
        //public event OnHeartbeatRequestDelegate?                            OnHeartbeatRequest;

        ///// <summary>
        ///// An event fired whenever a response to a Heartbeat request was received.
        ///// </summary>
        //public event OnHeartbeatResponseDelegate?                           OnHeartbeatResponse;

        //#endregion

        //#region OnDiagnosticsStatusNotification    (Request/-Response)

        ///// <summary>
        ///// An event fired whenever a DiagnosticsStatusNotification request will be sent to the central system.
        ///// </summary>
        //public event OnDiagnosticsStatusNotificationRequestDelegate?        OnDiagnosticsStatusNotificationRequest;

        ///// <summary>
        ///// An event fired whenever a response to a DiagnosticsStatusNotification request was received.
        ///// </summary>
        //public event OnDiagnosticsStatusNotificationResponseDelegate?       OnDiagnosticsStatusNotificationResponse;

        //#endregion

        //#region OnFirmwareStatusNotification       (Request/-Response)

        ///// <summary>
        ///// An event fired whenever a FirmwareStatusNotification request will be sent to the central system.
        ///// </summary>
        //public event OnFirmwareStatusNotificationRequestDelegate?           OnFirmwareStatusNotificationRequest;

        ///// <summary>
        ///// An event fired whenever a response to a FirmwareStatusNotification request was received.
        ///// </summary>
        //public event OnFirmwareStatusNotificationResponseDelegate?          OnFirmwareStatusNotificationResponse;

        //#endregion


        //#region OnAuthorize                        (Request/-Response)

        ///// <summary>
        ///// An event fired whenever an Authorize request will be sent to the central system.
        ///// </summary>
        //public event OnAuthorizeRequestDelegate?                            OnAuthorizeRequest;

        ///// <summary>
        ///// An event fired whenever a response to an Authorize request was received.
        ///// </summary>
        //public event OnAuthorizeResponseDelegate?                           OnAuthorizeResponse;

        //#endregion

        //#region OnStartTransaction                 (Request/-Response)

        ///// <summary>
        ///// An event fired whenever a StartTransaction request will be sent to the central system.
        ///// </summary>
        //public event OnStartTransactionRequestDelegate?                     OnStartTransactionRequest;

        ///// <summary>
        ///// An event fired whenever a response to a StartTransaction request was received.
        ///// </summary>
        //public event OnStartTransactionResponseDelegate?                    OnStartTransactionResponse;

        //#endregion

        //#region OnStatusNotification               (Request/-Response)

        ///// <summary>
        ///// An event fired whenever a StatusNotification request will be sent to the central system.
        ///// </summary>
        //public event OnStatusNotificationRequestDelegate?                   OnStatusNotificationRequest;

        ///// <summary>
        ///// An event fired whenever a response to a StatusNotification request was received.
        ///// </summary>
        //public event OnStatusNotificationResponseDelegate?                  OnStatusNotificationResponse;

        //#endregion

        //#region OnMeterValues                      (Request/-Response)

        ///// <summary>
        ///// An event fired whenever a MeterValues request will be sent to the central system.
        ///// </summary>
        //public event OnMeterValuesRequestDelegate?                          OnMeterValuesRequest;

        ///// <summary>
        ///// An event fired whenever a response to a MeterValues request was received.
        ///// </summary>
        //public event OnMeterValuesResponseDelegate?                         OnMeterValuesResponse;

        //#endregion

        //#region OnStopTransaction                  (Request/-Response)

        ///// <summary>
        ///// An event fired whenever a StopTransaction request will be sent to the central system.
        ///// </summary>
        //public event OnStopTransactionRequestDelegate?                      OnStopTransactionRequest;

        ///// <summary>
        ///// An event fired whenever a response to a StopTransaction request was received.
        ///// </summary>
        //public event OnStopTransactionResponseDelegate?                     OnStopTransactionResponse;

        //#endregion


        //#region OnDataTransfer                     (Request/-Response)

        ///// <summary>
        ///// An event fired whenever a DataTransfer request will be sent to the central system.
        ///// </summary>
        //public event OnDataTransferRequestDelegate?                         OnDataTransferRequest;

        ///// <summary>
        ///// An event fired whenever a response to a DataTransfer request was received.
        ///// </summary>
        //public event OnDataTransferResponseDelegate?                        OnDataTransferResponse;

        //#endregion


        //// Security Extensions

        //#region OnLogStatusNotification            (Request/-Response)

        ///// <summary>
        ///// An event fired whenever a LogStatusNotification request will be sent to the central system.
        ///// </summary>
        //public event OnLogStatusNotificationRequestDelegate?                OnLogStatusNotificationRequest;

        ///// <summary>
        ///// An event fired whenever a response to a LogStatusNotification request was received.
        ///// </summary>
        //public event OnLogStatusNotificationResponseDelegate?               OnLogStatusNotificationResponse;

        //#endregion

        //#region OnSecurityEventNotification        (Request/-Response)

        ///// <summary>
        ///// An event fired whenever a SecurityEventNotification request will be sent to the central system.
        ///// </summary>
        //public event OnSecurityEventNotificationRequestDelegate?            OnSecurityEventNotificationRequest;

        ///// <summary>
        ///// An event fired whenever a response to a SecurityEventNotification request was received.
        ///// </summary>
        //public event OnSecurityEventNotificationResponseDelegate?           OnSecurityEventNotificationResponse;

        //#endregion

        //#region OnSignCertificate                  (Request/-Response)

        ///// <summary>
        ///// An event fired whenever a SignCertificate request will be sent to the central system.
        ///// </summary>
        //public event OnSignCertificateRequestDelegate?                      OnSignCertificateRequest;

        ///// <summary>
        ///// An event fired whenever a response to a SignCertificate request was received.
        ///// </summary>
        //public event OnSignCertificateResponseDelegate?                     OnSignCertificateResponse;

        //#endregion

        //#region OnSignedFirmwareStatusNotification (Request/-Response)

        ///// <summary>
        ///// An event fired whenever a SignedFirmwareStatusNotification request will be sent to the central system.
        ///// </summary>
        //public event OnSignedFirmwareStatusNotificationRequestDelegate?     OnSignedFirmwareStatusNotificationRequest;

        ///// <summary>
        ///// An event fired whenever a response to a SignedFirmwareStatusNotification request was received.
        ///// </summary>
        //public event OnSignedFirmwareStatusNotificationResponseDelegate?    OnSignedFirmwareStatusNotificationResponse;

        //#endregion


        //// Binary Data Streams Extensions

        //#region OnBinaryDataTransfer               (Request/-Response)

        /////// <summary>
        /////// An event fired whenever a BinaryDataTransfer request will be sent to the central system.
        /////// </summary>
        ////public event OnBinaryDataTransferRequestSentDelegate?                   OnBinaryDataTransferRequestSent;

        /////// <summary>
        /////// An event fired whenever a response to a BinaryDataTransfer request was received.
        /////// </summary>
        ////public event OnBinaryDataTransferResponseReceivedDelegate?                  OnBinaryDataTransferResponseReceived;

        //#endregion

        #endregion

        #region Incoming messages: Charge Point <-(NN)-- Central System

        //#region OnReset                  (Request/-Response)

        ///// <summary>
        ///// An event sent whenever a Reset request was received.
        ///// </summary>
        //public event OnResetRequestDelegate?                      OnResetRequest;

        ///// <summary>
        ///// An event sent whenever a response to a Reset request was sent.
        ///// </summary>
        //public event OnResetResponseDelegate?                     OnResetResponse;

        //#endregion

        //#region OnChangeAvailability     (Request/-Response)

        ///// <summary>
        ///// An event sent whenever a ChangeAvailability request was received.
        ///// </summary>
        //public event OnChangeAvailabilityRequestDelegate?         OnChangeAvailabilityRequest;

        ///// <summary>
        ///// An event sent whenever a response to a ChangeAvailability request was sent.
        ///// </summary>
        //public event OnChangeAvailabilityResponseDelegate?        OnChangeAvailabilityResponse;

        //#endregion

        //#region OnGetConfiguration       (Request/-Response)

        ///// <summary>
        ///// An event sent whenever a GetConfiguration request was received.
        ///// </summary>
        //public event OnGetConfigurationRequestDelegate?           OnGetConfigurationRequest;

        ///// <summary>
        ///// An event sent whenever a response to a GetConfiguration request was sent.
        ///// </summary>
        //public event OnGetConfigurationResponseDelegate?          OnGetConfigurationResponse;

        //#endregion

        //#region OnChangeConfiguration    (Request/-Response)

        ///// <summary>
        ///// An event sent whenever a reset request was received.
        ///// </summary>
        //public event OnChangeConfigurationRequestDelegate?        OnChangeConfigurationRequest;

        ///// <summary>
        ///// An event sent whenever a response to a reset request was sent.
        ///// </summary>
        //public event OnChangeConfigurationResponseDelegate?       OnChangeConfigurationResponse;

        //#endregion

        //#region OnIncomingDataTransfer   (Request/-Response)

        ///// <summary>
        ///// An event sent whenever a data transfer request was received.
        ///// </summary>
        //public event OnIncomingDataTransferRequestDelegate?   OnIncomingDataTransferRequest;

        ///// <summary>
        ///// An event sent whenever a response to a data transfer request was sent.
        ///// </summary>
        //public event OnIncomingDataTransferResponseDelegate?  OnIncomingDataTransferResponse;

        //#endregion

        //#region GetDiagnostics (Request/-Response)

        ///// <summary>
        ///// An event sent whenever a reset request was received.
        ///// </summary>
        //public event OnGetDiagnosticsRequestDelegate?   OnGetDiagnosticsRequest;

        ///// <summary>
        ///// An event sent whenever a response to a reset request was sent.
        ///// </summary>
        //public event OnGetDiagnosticsResponseDelegate?  OnGetDiagnosticsResponse;

        //#endregion

        //#region TriggerMessage (Request/-Response)

        ///// <summary>
        ///// An event sent whenever a reset request was received.
        ///// </summary>
        //public event OnTriggerMessageRequestDelegate?   OnTriggerMessageRequest;

        ///// <summary>
        ///// An event sent whenever a response to a reset request was sent.
        ///// </summary>
        //public event OnTriggerMessageResponseDelegate?  OnTriggerMessageResponse;

        //#endregion

        //#region UpdateFirmware (Request/-Response)

        ///// <summary>
        ///// An event sent whenever a reset request was received.
        ///// </summary>
        //public event OnUpdateFirmwareRequestDelegate?   OnUpdateFirmwareRequest;

        ///// <summary>
        ///// An event sent whenever a response to a reset request was sent.
        ///// </summary>
        //public event OnUpdateFirmwareResponseDelegate?  OnUpdateFirmwareResponse;

        //#endregion


        //#region OnReserveNow (Request/-Response)

        ///// <summary>
        ///// An event sent whenever a reserve now request was received.
        ///// </summary>
        //public event OnReserveNowRequestDelegate?   OnReserveNowRequest;

        ///// <summary>
        ///// An event sent whenever a response to a reserve now request was sent.
        ///// </summary>
        //public event OnReserveNowResponseDelegate?  OnReserveNowResponse;

        //#endregion

        //#region OnCancelReservation      (Request/-Response)

        ///// <summary>
        ///// An event sent whenever a cancel reservation request was received.
        ///// </summary>
        //public event OnCancelReservationRequestDelegate?          OnCancelReservationRequest;

        ///// <summary>
        ///// An event sent whenever a response to a cancel reservation request was sent.
        ///// </summary>
        //public event OnCancelReservationResponseDelegate?         OnCancelReservationResponse;

        //#endregion

        //#region OnRemoteStartTransaction (Request/-Response)

        ///// <summary>
        ///// An event sent whenever a remote start transaction request was received.
        ///// </summary>
        //public event OnRemoteStartTransactionRequestDelegate?     OnRemoteStartTransactionRequest;

        ///// <summary>
        ///// An event sent whenever a response to a remote start transaction request was sent.
        ///// </summary>
        //public event OnRemoteStartTransactionResponseDelegate?    OnRemoteStartTransactionResponse;

        //#endregion

        //#region OnRemoteStopTransaction  (Request/-Response)

        ///// <summary>
        ///// An event sent whenever a remote stop transaction request was received.
        ///// </summary>
        //public event OnRemoteStopTransactionRequestDelegate?   OnRemoteStopTransactionRequest;

        ///// <summary>
        ///// An event sent whenever a response to a remote stop transaction request was sent.
        ///// </summary>
        //public event OnRemoteStopTransactionResponseDelegate?  OnRemoteStopTransactionResponse;

        //#endregion

        //#region SetChargingProfile (Request/-Response)

        ///// <summary>
        ///// An event sent whenever a reset request was received.
        ///// </summary>
        //public event OnSetChargingProfileRequestDelegate?   OnSetChargingProfileRequest;

        ///// <summary>
        ///// An event sent whenever a response to a reset request was sent.
        ///// </summary>
        //public event OnSetChargingProfileResponseDelegate?  OnSetChargingProfileResponse;

        //#endregion

        //#region ClearChargingProfile (Request/-Response)

        ///// <summary>
        ///// An event sent whenever a reset request was received.
        ///// </summary>
        //public event OnClearChargingProfileRequestDelegate?   OnClearChargingProfileRequest;

        ///// <summary>
        ///// An event sent whenever a response to a reset request was sent.
        ///// </summary>
        //public event OnClearChargingProfileResponseDelegate?  OnClearChargingProfileResponse;

        //#endregion

        //#region GetCompositeSchedule (Request/-Response)

        ///// <summary>
        ///// An event sent whenever a reset request was received.
        ///// </summary>
        //public event OnGetCompositeScheduleRequestDelegate?   OnGetCompositeScheduleRequest;

        ///// <summary>
        ///// An event sent whenever a response to a reset request was sent.
        ///// </summary>
        //public event OnGetCompositeScheduleResponseDelegate?  OnGetCompositeScheduleResponse;

        //#endregion

        //#region UnlockConnector (Request/-Response)

        ///// <summary>
        ///// An event sent whenever a reset request was received.
        ///// </summary>
        //public event OnUnlockConnectorRequestDelegate?   OnUnlockConnectorRequest;

        ///// <summary>
        ///// An event sent whenever a response to a reset request was sent.
        ///// </summary>
        //public event OnUnlockConnectorResponseDelegate?  OnUnlockConnectorResponse;

        //#endregion


        //#region GetLocalListVersion (Request/-Response)

        ///// <summary>
        ///// An event sent whenever a reset request was received.
        ///// </summary>
        //public event OnGetLocalListVersionRequestDelegate?   OnGetLocalListVersionRequest;

        ///// <summary>
        ///// An event sent whenever a response to a reset request was sent.
        ///// </summary>
        //public event OnGetLocalListVersionResponseDelegate?  OnGetLocalListVersionResponse;

        //#endregion

        //#region SendLocalList (Request/-Response)

        ///// <summary>
        ///// An event sent whenever a reset request was received.
        ///// </summary>
        //public event OnSendLocalListRequestDelegate?   OnSendLocalListRequest;

        ///// <summary>
        ///// An event sent whenever a response to a reset request was sent.
        ///// </summary>
        //public event OnSendLocalListResponseDelegate?  OnSendLocalListResponse;

        //#endregion

        //#region ClearCache (Request/-Response)

        ///// <summary>
        ///// An event sent whenever a reset request was received.
        ///// </summary>
        //public event OnClearCacheRequestDelegate?   OnClearCacheRequest;

        ///// <summary>
        ///// An event sent whenever a response to a reset request was sent.
        ///// </summary>
        //public event OnClearCacheResponseDelegate?  OnClearCacheResponse;

        //#endregion


        ////public event OnBinaryDataTransferRequestReceivedDelegate?             OnIncomingBinaryDataTransferRequest;
        ////public event OnBinaryDataTransferResponseSentDelegate?            OnIncomingBinaryDataTransferResponse;

        //public event OCPP.CS.OnGetFileRequestDelegate?                        OnGetFileRequest;
        //public event OCPP.CS.OnGetFileResponseDelegate?                       OnGetFileResponse;

        //public event OCPP.CS.OnSendFileRequestDelegate?                       OnSendFileRequest;
        //public event OCPP.CS.OnSendFileResponseDelegate?                      OnSendFileResponse;

        //public event OCPP.CS.OnDeleteFileRequestDelegate?                     OnDeleteFileRequest;
        //public event OCPP.CS.OnDeleteFileResponseDelegate?                    OnDeleteFileResponse;

        //public event OCPP.CS.OnAddSignaturePolicyRequestDelegate?             OnAddSignaturePolicyRequest;
        //public event OCPP.CS.OnAddSignaturePolicyResponseDelegate?            OnAddSignaturePolicyResponse;

        //public event OCPP.CS.OnUpdateSignaturePolicyRequestDelegate?          OnUpdateSignaturePolicyRequest;
        //public event OCPP.CS.OnUpdateSignaturePolicyResponseDelegate?         OnUpdateSignaturePolicyResponse;

        //public event OCPP.CS.OnDeleteSignaturePolicyRequestDelegate?          OnDeleteSignaturePolicyRequest;
        //public event OCPP.CS.OnDeleteSignaturePolicyResponseDelegate?         OnDeleteSignaturePolicyResponse;

        //public event OCPP.CS.OnAddUserRoleRequestDelegate?                    OnAddUserRoleRequest;
        //public event OCPP.CS.OnAddUserRoleResponseDelegate?                   OnAddUserRoleResponse;

        //public event OCPP.CS.OnUpdateUserRoleRequestDelegate?                 OnUpdateUserRoleRequest;
        //public event OCPP.CS.OnUpdateUserRoleResponseDelegate?                OnUpdateUserRoleResponse;

        //public event OCPP.CS.OnDeleteUserRoleRequestDelegate?                 OnDeleteUserRoleRequest;
        //public event OCPP.CS.OnDeleteUserRoleResponseDelegate?                OnDeleteUserRoleResponse;

        #endregion

        #endregion

        #region Custom JSON serializer delegates

        #region Request/Response Messages
        //public CustomJObjectSerializerDelegate<CS.DataTransferRequest>?                              CustomIncomingDataTransferRequestSerializer                  { get; set; }
        //public CustomJObjectSerializerDelegate<CP.DataTransferResponse>?                             CustomIncomingDataTransferResponseSerializer                 { get; set; }


        // Binary Data Streams Extensions
        //public CustomBinarySerializerDelegate <BinaryDataTransferRequest>?                           CustomBinaryDataTransferRequestSerializer                    { get; set; }
        //public CustomBinarySerializerDelegate <BinaryDataTransferResponse>?                          CustomBinaryDataTransferResponseSerializer                   { get; set; }

        #endregion

        #region Data Structures
     //   public CustomJObjectSerializerDelegate<OCPP.Signature>?                                      CustomSignatureSerializer                                    { get; set; }
        public CustomJObjectSerializerDelegate<CustomData>?                                          CustomCustomDataSerializer                                   { get; set; }


        // Binary Data Streams Extensions
        //  public CustomBinarySerializerDelegate <OCPP.Signature>?                                      CustomBinarySignatureSerializer                              { get; set; }

        #endregion

        #endregion

        #region Properties

        /// <summary>
        /// What answers a QueryDNS request: the name resolution of whatever this
        /// charge point runs in. Without one, a QueryDNS is answered Rejected with
        /// "Disabled", since nothing here resolves names that could be asked.
        /// </summary>
        public OnQueryDNSDelegate? QueryDNSProcessor { get; set; }

        /// <summary>
        /// What answers a GetDNSSubscriptions request: the DNS Push client of whatever
        /// this charge point runs in. Without one, it is answered Rejected with "Disabled".
        /// </summary>
        public OnGetDNSSubscriptionsDelegate? GetDNSSubscriptionsProcessor { get; set; }

        /// <summary>
        /// What answers a TestDNSPush request, and runs the test. Without one, it is
        /// answered Rejected with "Disabled".
        /// </summary>
        public OnTestDNSPushDelegate? TestDNSPushProcessor { get; set; }

        /// <summary>
        /// What answers a QueryModbus request: the meters of whatever this
        /// charge point runs in. Without one, a QueryModbus is answered Rejected
        /// with "NoMeter", since nothing here reads a meter that could be asked.
        /// </summary>
        public OnQueryModbusDelegate? QueryModbusProcessor { get; set; }

        /// <summary>
        /// What answers an OpenSSHTunnel request: whatever connects this charge
        /// point to the URL of the request and serves its SSH there. Without one,
        /// an OpenSSHTunnel is answered Rejected with "NotSupported", since
        /// nothing here would connect.
        /// </summary>
        public OnOpenSSHTunnelDelegate? OpenSSHTunnelProcessor { get; set; }

        /// <summary>
        /// What answers an EnrollCertificate request: whoever holds the keys of
        /// what this charge point runs in. Without one, an EnrollCertificate is
        /// answered Rejected with "UnknownCertificateType", since nothing here
        /// would make a key.
        /// </summary>
        public OnEnrollCertificateDelegate? EnrollCertificateProcessor { get; set; }

        #region File transfers: the four requests are answered once somebody answers them

        // A request has a handler only once it has a processor: without one, a
        // charge point uploads its own logs, and does not know the firmware.

        private OnGetLogDelegate?                getLogProcessor;
        private OnGetDiagnosticsDelegate?        getDiagnosticsProcessor;
        private OnUpdateFirmwareDelegate?        updateFirmwareProcessor;
        private OnSignedUpdateFirmwareDelegate?  signedUpdateFirmwareProcessor;

        // How the files went the last time the central system was told.
        private (UploadLogStatus Status, Int32? RequestId)?  logStatus;
        private DiagnosticsStatus?                           diagnosticsStatus;
        private FirmwareStatus?                              firmwareStatus;
        private (FirmwareStatus  Status, Int32? RequestId)?  signedFirmwareStatus;

        /// <summary>
        /// What answers a GetLog request: whoever moves the files of the WWCP
        /// node this charge point runs in.
        /// </summary>
        public OnGetLogDelegate? GetLogProcessor
        {
            get => getLogProcessor;
            set
            {

                if (getLogProcessor is null && value is not null)
                    OCPP.IN.OnGetLog += (timestamp, sender, connection, request, cancellationToken)
                                            => getLogProcessor is OnGetLogDelegate processor
                                                   ? processor(timestamp, sender, connection, request, cancellationToken)
                                                   : Task.FromResult(AnswerTo(request));

                getLogProcessor = value;

            }
        }

        /// <summary>
        /// What answers a GetDiagnostics request.
        /// </summary>
        public OnGetDiagnosticsDelegate? GetDiagnosticsProcessor
        {
            get => getDiagnosticsProcessor;
            set
            {

                if (getDiagnosticsProcessor is null && value is not null)
                    OCPP.IN.OnGetDiagnostics += (timestamp, sender, connection, request, cancellationToken)
                                                    => getDiagnosticsProcessor is OnGetDiagnosticsDelegate processor
                                                           ? processor(timestamp, sender, connection, request, cancellationToken)
                                                           : Task.FromResult(AnswerTo(request));

                getDiagnosticsProcessor = value;

            }
        }

        /// <summary>
        /// What answers an UpdateFirmware request.
        /// </summary>
        public OnUpdateFirmwareDelegate? UpdateFirmwareProcessor
        {
            get => updateFirmwareProcessor;
            set
            {

                if (updateFirmwareProcessor is null && value is not null)
                    OCPP.IN.OnUpdateFirmware += (timestamp, sender, connection, request, cancellationToken)
                                                    => updateFirmwareProcessor is OnUpdateFirmwareDelegate processor
                                                           ? processor(timestamp, sender, connection, request, cancellationToken)
                                                           : Task.FromResult(new UpdateFirmwareResponse(request));

                updateFirmwareProcessor = value;

            }
        }

        /// <summary>
        /// What answers a SignedUpdateFirmware request.
        /// </summary>
        public OnSignedUpdateFirmwareDelegate? SignedUpdateFirmwareProcessor
        {
            get => signedUpdateFirmwareProcessor;
            set
            {

                if (signedUpdateFirmwareProcessor is null && value is not null)
                    OCPP.IN.OnSignedUpdateFirmware += (timestamp, sender, connection, request, cancellationToken)
                                                          => signedUpdateFirmwareProcessor is OnSignedUpdateFirmwareDelegate processor
                                                                 ? processor(timestamp, sender, connection, request, cancellationToken)
                                                                 : Task.FromResult(new SignedUpdateFirmwareResponse(request, UpdateFirmwareStatus.Rejected));

                signedUpdateFirmwareProcessor = value;

            }
        }

        /// <summary>
        /// Tell the central system how the upload of a log goes.
        /// </summary>
        public Task SendLogStatus(UploadLogStatus    Status,
                                  Int32?             LogRequestId,
                                  SourceRouting?     Destination         = null,
                                  CancellationToken  CancellationToken   = default)

        {
            this.logStatus = (Status, LogRequestId);
            return this.SendLogStatusNotification(Status, LogRequestId, Destination: Destination, CancellationToken: CancellationToken);
        }

        /// <summary>
        /// Tell the central system how the upload of the diagnostics goes.
        /// </summary>
        public Task SendDiagnosticsStatus(DiagnosticsStatus  Status,
                                          SourceRouting?     Destination         = null,
                                          CancellationToken  CancellationToken   = default)

        {
            this.diagnosticsStatus = Status;
            return this.SendDiagnosticsStatusNotification(Status, Destination: Destination, CancellationToken: CancellationToken);
        }

        /// <summary>
        /// Tell the central system how the download of a firmware image goes.
        /// </summary>
        public Task SendFirmwareStatus(FirmwareStatus     Status,
                                       SourceRouting?     Destination         = null,
                                       CancellationToken  CancellationToken   = default)

        {
            this.firmwareStatus = Status;
            return this.SendFirmwareStatusNotification(Status, Destination: Destination, CancellationToken: CancellationToken);
        }

        /// <summary>
        /// Tell the central system how the download of a signed firmware image goes.
        /// </summary>
        public Task SendSignedFirmwareStatus(FirmwareStatus     Status,
                                             Int32?             UpdateRequestId,
                                             SourceRouting?     Destination         = null,
                                             CancellationToken  CancellationToken   = default)

        {
            this.signedFirmwareStatus = (Status, UpdateRequestId);
            return this.SendSignedFirmwareStatusNotification(Status, UpdateRequestId: UpdateRequestId, Destination: Destination, CancellationToken: CancellationToken);
        }

        #endregion

        /// <summary>
        /// Answers a Reset - the owner of this node knows what a restart is, and
        /// whether something is charging that it waits for - or null to leave
        /// it to this node, which accepts it and does nothing.
        /// </summary>
        public Func<ResetRequest, CancellationToken, Task<ResetResponse?>>?  OnResetByOwner  { get; set; }

        /// <summary>
        /// Answers a RemoteStartTransaction - the owner of this node has the
        /// sessions and the transactions, and starts one of its own - or null
        /// to leave it to the <see cref="Transactions"/> of this node. Where
        /// there is an owner without an answer, nothing starts.
        /// </summary>
        public Func<RemoteStartTransactionRequest, CancellationToken, Task<RemoteStartTransactionResponse?>>?  OnRemoteStartTransactionByOwner  { get; set; }

        /// <summary>
        /// Answers a RemoteStopTransaction - the owner of this node knows which
        /// of its transactions that is, and ends it - or null to leave it to
        /// the <see cref="Transactions"/> of this node. Where there is an owner
        /// without an answer, nothing stops.
        /// </summary>
        public Func<RemoteStopTransactionRequest, CancellationToken, Task<RemoteStopTransactionResponse?>>?  OnRemoteStopTransactionByOwner  { get; set; }

        /// <summary>
        /// Answers a ChangeTransactionTariff - the owner of this node knows which
        /// of its transactions that is, and what its tariff is - or null to leave
        /// it to this node, which has no transactions and rejects it.
        /// </summary>
        public Func<ChangeTransactionTariffRequest, CancellationToken, Task<ChangeTransactionTariffResponse?>>?  OnChangeTransactionTariffByOwner  { get; set; }

        /// <summary>
        /// Answers a SetDefaultTariff - the owner of this node knows its connectors
        /// and keeps their default tariffs - or null to leave it to this node, which
        /// keeps no tariffs and rejects it.
        /// </summary>
        public Func<SetDefaultTariffRequest, CancellationToken, Task<SetDefaultTariffResponse?>>?  OnSetDefaultTariffByOwner  { get; set; }

        /// <summary>
        /// Answers a DataTransfer before this node does - the owner of this node
        /// knows the vendor extensions it speaks, such as the web payments of
        /// cloud.charging.open - or null where it knows none, and this node
        /// answers as it always has.
        /// </summary>
        public Func<DataTransferRequest, CancellationToken, Task<DataTransferResponse?>>?  OnDataTransferByOwner  { get; set; }

        /// <summary>
        /// Answers a ChangeAvailability - the owner of this node knows what is in
        /// service, and whether it can change that - or null to leave it to this
        /// node, which changes what it has, once no transaction is in the way.
        /// </summary>
        public Func<ChangeAvailabilityRequest, CancellationToken, Task<ChangeAvailabilityResponse?>>?  OnChangeAvailabilityByOwner  { get; set; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new charge point for testing.
        /// </summary>
        /// <param name="ChargeBoxId">The charge box identification.</param>
        /// <param name="NumberOfConnectors">Number of available connectors.</param>
        /// 
        /// <param name="Description">An optional multi-language charge box description.</param>
        /// <param name="ChargePointVendor">An optional charge point vendor identification.</param>
        /// <param name="ChargePointModel">An optional charge point model identification.</param>
        /// <param name="ChargePointSerialNumber">An optional serial number of the charge point.</param>
        /// <param name="ChargeBoxSerialNumber">An optional serial number of the charge point.</param>
        /// <param name="FirmwareVersion">An optional firmware version of the charge point.</param>
        /// <param name="Iccid">An optional ICCID of the charge point's SIM card.</param>
        /// <param name="IMSI">An optional IMSI of the charge point’s SIM card.</param>
        /// <param name="MeterType">An optional meter type of the main power meter of the charge point.</param>
        /// <param name="MeterSerialNumber">An optional serial number of the main power meter of the charge point.</param>
        /// <param name="MeterPublicKey">An optional public key of the main power meter of the charge point.</param>
        /// <param name="ConfigurationKeys">The configuration keys of the charge point, if any.</param>
        /// 
        /// <param name="DefaultRequestTimeout">The default request timeout for all requests.</param>
        /// 
        /// 
        /// <param name="DisableSendHeartbeats">Whether to disable sending heartbeat requests.</param>
        /// <param name="SendHeartbeatsEvery">The time span between heartbeat requests.</param>
        /// 
        /// <param name="DisableMaintenanceTasks">Whether to disable maintenance tasks.</param>
        /// <param name="MaintenanceEvery">The time span between maintenance task runs.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        public TestChargePointNode(NetworkingNode_Id           ChargeBoxId,
                                   IEnumerable<ConnectorSpec>  Connectors,

                                   I18NString?                 Description                    = null,
                                   String?                     ChargePointVendor              = null,
                                   String?                     ChargePointModel               = null,
                                   String?                     ChargePointSerialNumber        = null,
                                   String?                     ChargeBoxSerialNumber          = null,
                                   String?                     FirmwareVersion                = null,
                                   String?                     Iccid                          = null,
                                   String?                     IMSI                           = null,
                                   IEnergyMeter?               UplinkEnergyMeter              = null,
                                   IEnumerable<KeyValuePair<String, ConfigurationData>>?   ConfigurationKeys   = null,

                                   TimeSpan?                   DefaultRequestTimeout          = null,

                                   SignaturePolicy?            SignaturePolicy                = null,
                                   SignaturePolicy?            ForwardingSignaturePolicy      = null,

                                   Boolean                     HTTPAPI_Disabled               = false,
                                   IPPort?                     HTTPAPI_Port                   = null,
                                   String?                     HTTPAPI_ServerName             = null,
                                   String?                     HTTPAPI_ServiceName            = null,
                                   EMailAddress?               HTTPAPI_RobotEMailAddress      = null,
                                   String?                     HTTPAPI_RobotGPGPassphrase     = null,
                                   Boolean                     HTTPAPI_EventLoggingDisabled   = false,

                                   //WebAPI?                     WebAPI                         = null,
                                   Boolean                     WebAPI_Disabled                = false,
                                   HTTPPath?                   WebAPI_Path                    = null,

                                   WebSocketServer?            ControlWebSocketServer         = null,

                                   Boolean                     DisableSendHeartbeats          = false,
                                   TimeSpan?                   SendHeartbeatsEvery            = null,

                                   Boolean                     DisableMaintenanceTasks        = false,
                                   TimeSpan?                   MaintenanceEvery               = null,

                                   CustomData?                 CustomData                     = null,
                                   IDNSClient?                 DNSClient                      = null,

                                   TimeProvider?               Clock                          = null)

            : base(ChargeBoxId,
                   Connectors,

                   Description,
                   ChargePointVendor        ?? "GraphDefined",
                   ChargePointModel         ?? "CP1.6",
                   ChargePointSerialNumber  ?? "CP-S/N-00000005",
                   ChargeBoxSerialNumber    ?? "CB-S/N-00000023",
                   FirmwareVersion          ?? "FW-1.01a",
                   Iccid                    ?? "891004234814455936F",
                   IMSI                     ?? "262012345678901",
                   UplinkEnergyMeter,

                   SignaturePolicy,
                   ForwardingSignaturePolicy,

                   HTTPAPI_Disabled,
                   HTTPAPI_Port,
                   HTTPAPI_ServerName,
                   HTTPAPI_ServiceName,
                   HTTPAPI_RobotEMailAddress,
                   HTTPAPI_RobotGPGPassphrase,
                   HTTPAPI_EventLoggingDisabled,

                   //null,//WebAPI,
                   WebAPI_Disabled,
                   WebAPI_Path,

                   ControlWebSocketServer,

                   DefaultRequestTimeout,

                   DisableSendHeartbeats,
                   SendHeartbeatsEvery,

                   DisableMaintenanceTasks,
                   MaintenanceEvery,

                   CustomData,
                   DNSClient,
                   Clock)

        {

            #region The policy table (white paper "Signed OCPP Messages and Signer Roles", chapter 5)

            // What this node's signature policy needs to hold a signer against the policy
            // table. Nothing of it is looked at while the mode of the policy is "Off".
            OCPP.SignaturePolicy.IncomingDirection  ??= "CSMS->CS";

            // The roles of a test node are its user roles, and only the admin may do anything:
            // a real charge point asks its node's role model instead.
            OCPP.SignaturePolicy.PermissionsOfRole  ??= role => role == "admin"
                                                                    ? [ "*:read", "*:edit", "*:run" ]
                                                                    : [];

            // What a role may do is what its role assignment says of it, where it says
            // less than the node does (section 6.2). A role nobody may do anything as is
            // none of this node's.
            var permissionsOfTheNode                  = OCPP.SignaturePolicy.PermissionsOfRole;

            SignerRoles.OwnerRole                     = "admin";
            SignerRoles.PermissionsOfRole             = role => permissionsOfTheNode(role).ToArray() is { Length: > 0 } permissions
                                                                    ? permissions
                                                                    : null;

            OCPP.SignaturePolicy.PermissionsOfRole    = role => SignerRoles.PermissionsOf(role);

            if (!OCPP.SignaturePolicy.ActionPermissions.Any())
                OCPP.SignaturePolicy.AddActionPermissions(ChargePointActionPermissions.Default(
                                                              TakesItsFirstOwner: () => SignerRoles.AllowFirstOwnerByNetwork && !SignerRoles.HasOwner
                                                          ));

            foreach (var action in ChargePointActionPermissions.ActionsDecidedPerKey)
                OCPP.SignaturePolicy.ActionsDecidedPerEntry.Add(action);

            #endregion

            // No secrets of its own: a password every charge point brought along would be known to all. The
            // keys of the specification are there without being given (StandardConfigurationKeys).
            foreach (var configurationKey in ConfigurationKeys ?? [])
                this.Configuration.TryAdd(configurationKey.Key, configurationKey.Value);

            this.standardKeys   = new StandardConfigurationKeys(this);
            this.Connectivity   = new ChargePointConnectivity (this);
            this.Transactions   = new ChargePointTransactions (this);
            this.Authorization  = new ChargePointAuthorization(this);
            this.SmartCharging  = new ChargePointSmartCharging(this);
            this.Simulator      = new ChargePointSimulator    (this);

            FollowTheClock();

            // The file server may well be the central system (security white paper, N01).
            this.LogUploads     = new LogUploads(
                                      this.Clock,
                                      () => CertificateSources.
                                                Installed([ CertificateUse.CentralSystemRootCertificate.ToString() ]).
                                                Select   (installed => installed.Certificate)
                                  );

            // The interval of the central system goes before the one that was configured.
            OnRegistered       += (status, interval) => {
                if (status == RegistrationStatus.Accepted &&
                    Configuration.TryGetValue(ConfigurationKey.Keys.HeartbeatInterval, out var heartbeatInterval))
                {
                    heartbeatInterval.Value = ((Int64) this.SendHeartbeatsEvery.TotalSeconds).ToString();
                }
            };

            NoteDownWhatIsSaid();
            WireEvents();

        }

        #endregion


        #region (private) AfterTheResponse(Request, Send) / ResponseSent(Request, SentMessageResult)

        /// <summary>
        /// What to do once the response to a request is out.
        /// </summary>
        private readonly ConcurrentDictionary<Object, Func<Task>> afterTheResponse = new (ReferenceEqualityComparer.Instance);

        /// <summary>
        /// Do something once the response to the given request is out, and not before.
        /// </summary>
        private void AfterTheResponse(Object      Request,
                                      Func<Task>  Send)

            => afterTheResponse[Request] = Send;

        /// <summary>
        /// The response to the given request is out: do what waited for it.
        /// </summary>
        private Task ResponseSent(Object              Request,
                                  SentMessageResults  SentMessageResult)
        {

            if (afterTheResponse.TryRemove(Request, out var send) &&
                SentMessageResult == SentMessageResults.Success)
            {

                // Not awaited here: this runs while the response is being sent, and the
                // answers to what is sent now come in over that same connection.
                _ = Task.Run(async () => {
                    try
                    {
                        await send();
                    }
                    catch (Exception e)
                    {
                        DebugX.LogException(e, $"What follows the response to a {Request.GetType().Name}");
                    }
                });

            }

            return Task.CompletedTask;

        }

        #endregion

        #region (internal) Memory / RememberIn(Directory) / TryConfigure(Key, Value, out Status)

        /// <summary>
        /// What this node still knows when its process starts the next time, or null for nothing.
        /// </summary>
        internal ChargePointMemory? Memory { get; private set; }

        /// <summary>
        /// Know again what was known the last time, and remember from now on what happens: see
        /// <see cref="ChargePointMemory"/>. This includes what the central system has not been told yet.
        /// </summary>
        /// <param name="Directory">Where to keep this. No other node may use it.</param>
        public void RememberIn(String Directory)
        {

            if (Memory is not null || Connectivity.IsOnline)
                throw new InvalidOperationException("A charge point remembers what it knew before it connects, and does so once!");

            OfflineQueue        = new MessageQueue(
                                      Path.Combine(Directory, "events.jsonl"),
                                      Clock:  Clock.SteadyClock()
                                  );

            Transactions.Queue  = new MessageQueue(
                                      Path.Combine(Directory, "transactions.jsonl"),
                                      ChargePointTransactions.MaxMessages,
                                      Clock:  Clock.SteadyClock()
                                  );

            var memory          = new ChargePointMemory(this, Directory);

            memory.Restore();

            Memory              = memory;

        }

        /// <summary>
        /// Change a configuration key of this node.
        /// </summary>
        /// <returns>Whether it has the new value now, or will have it once it has booted.</returns>
        internal Boolean TryConfigure(String                   Key,
                                      String                   Value,
                                      out ConfigurationStatus  Status)
        {

            var standardKey = standardKeys.Find(Key);

            // A key the charge point does not have is not supported, and is not created either.
            if (!Configuration.TryGetValue(Key, out var configurationData) && standardKey is null)
            {
                Status = ConfigurationStatus.NotSupported;
                return false;
            }

            configurationData ??= new ConfigurationData(standardKey!.Value(), standardKey.AccessRights);

            // A read-only key keeps its value, whoever asks; and a value has to be in range, and
            // in the expected format (5.3).
            if (configurationData.AccessRights == AccessRights.ReadOnly ||
               (standardKey?.Check is Func<String, String?> check
                    ? check(Value)
                    : Value) is not String value)
            {
                Status = ConfigurationStatus.Rejected;
                return false;
            }

            configurationData.Value = value;

            if (standardKey is not null)
            {
                Configuration.TryAdd(standardKey.Name, configurationData);
                standardKey.Changed?.Invoke(value);
            }

            Status = configurationData.RebootRequired
                         ? ConfigurationStatus.RebootRequired
                         : ConfigurationStatus.Accepted;

            return true;

        }

        #endregion

        #region Availability / Simulator / Transactions / Authorization / (internal) IsAccepted / ValueOf(Key)

        /// <summary>
        /// Whether the charge point itself, connector 0, is in service. Its connectors have an
        /// availability of their own.
        /// </summary>
        public Availabilities Availability { get; set; } = Availabilities.Operative;

        /// <summary>
        /// The hardware of this node: cables, EVs, identification tags and the power switch.
        /// </summary>
        public ChargePointSimulator Simulator { get; }

        /// <summary>
        /// Whether this node is online, and what it tells its central system once it is again.
        /// </summary>
        public ChargePointConnectivity Connectivity { get; }

        /// <summary>
        /// The transactions of this node, where no owner has them.
        /// </summary>
        public ChargePointTransactions Transactions { get; }

        /// <summary>
        /// Who may charge at this node: its authorization cache and its local authorization list.
        /// </summary>
        public ChargePointAuthorization Authorization { get; }

        /// <summary>
        /// The charging profiles of this node, and what they allow at its connectors.
        /// </summary>
        public ChargePointSmartCharging  SmartCharging  { get; }

        /// <summary>
        /// Whether the central system has accepted this node, or was never asked to: only then it
        /// may send something by itself (OCPP 1.6, 4.2).
        /// </summary>
        internal Boolean IsAccepted

            => !Simulator.IsBooting &&
               (LastRegistrationStatus is not RegistrationStatus status ||
                status == RegistrationStatus.Accepted);

        /// <summary>
        /// Whether this node may send what its central system asks it to: while it is Pending,
        /// that is all it may send (OCPP 1.6, 4.2).
        /// </summary>
        private Boolean MaySendWhatIsAskedFor

            => IsAccepted || LastRegistrationStatus == RegistrationStatus.Pending;

        /// <summary>
        /// The configuration keys of the specification.
        /// </summary>
        private readonly StandardConfigurationKeys standardKeys;

        /// <summary>
        /// The value of a configuration key, or null where this node does not have it.
        /// </summary>
        internal String? ValueOf(String Key)

            => ConfigurationKeySources.Select(source => source.Get(Key)).FirstOrDefault(found => found is not null) is ConfigurationKey fromSource
                   ? fromSource.Value
                   : Configuration.TryGetValue(Key, out var configurationData)
                         ? configurationData.Value
                         : standardKeys.Find(Key)?.Value();

        #endregion

        #region (protected override) ConnectsToItsCentralSystem(Client, IsConnected)

        /// <inheritdoc/>
        protected override void ConnectsToItsCentralSystem(WWCP.WebSockets.IWWCPWebSocketClient  Client,
                                                           Boolean                               IsConnected)
            => Connectivity.Watch(Client, IsConnected);

        #endregion

        #region (private) StatusOfTrigger(...) / WhatIsTriggered(...) / Send...StatusAsItIs()

        /// <summary>
        /// Whether what a central system asks for is sent, which happens once it was told so (5.17).
        /// </summary>
        /// <param name="Request">The request.</param>
        /// <param name="Send">How to send it, or null where this node does not know such a message.</param>
        /// <param name="RequestedMessage">What is asked for.</param>
        /// <param name="ConnectorId">The connector it is asked for, or null for all of them.</param>
        private TriggerMessageStatus StatusOfTrigger(Object          Request,
                                                     Func<Task>?     Send,
                                                     MessageTrigger  RequestedMessage,
                                                     Connector_Id?   ConnectorId)
        {

            if (Send is null)
                return TriggerMessageStatus.NotImplemented;

            if (!MaySendWhatIsAskedFor)
                return TriggerMessageStatus.Rejected;

            // Security white paper, A02: it has to know for whom it works.
            if (RequestedMessage == MessageTrigger.SignChargePointCertificate && Security?.CanAsk != true)
                return TriggerMessageStatus.Rejected;

            // A connector that does not matter to the message is ignored.
            if (ConnectorId is Connector_Id connectorId                                               &&
               (RequestedMessage == MessageTrigger.StatusNotification && connectorId.Value != 0 ||
                RequestedMessage == MessageTrigger.MeterValues)                                       &&
               !Connectors.Any(connector => connector.Id == connectorId))
            {
                return TriggerMessageStatus.Rejected;
            }

            AfterTheResponse(Request, Send);

            return TriggerMessageStatus.Accepted;

        }

        /// <summary>
        /// How to send what both requests can ask for.
        /// </summary>
        private Func<Task>? WhatIsTriggered(MessageTrigger  RequestedMessage,
                                            Connector_Id?   ConnectorId)
        {

            if (RequestedMessage == MessageTrigger.BootNotification)
                return () => this.SendBootNotification();

            if (RequestedMessage == MessageTrigger.Heartbeat)
                return () => this.SendHeartbeat();

            if (RequestedMessage == MessageTrigger.StatusNotification)
                return () => Simulator.SendStatusOf(ConnectorId);

            // The transactions of an owner are metered by the owner.
            if (RequestedMessage == MessageTrigger.MeterValues && OnRemoteStartTransactionByOwner is null)
                return () => Transactions.SendMeterValues(ConnectorId);

            return null;

        }

        // Nothing is going on where the last thing that was said is that it has come to an end.

        private Task SendLogStatusAsItIs()

            => logStatus is { Status: UploadLogStatus.Uploading } log
                   ? this.SendLogStatusNotification(log.Status, log.RequestId)
                   : this.SendLogStatusNotification(UploadLogStatus.Idle);

        private Task SendDiagnosticsStatusAsItIs()

            => this.SendDiagnosticsStatusNotification(
                   diagnosticsStatus == DiagnosticsStatus.Uploading
                       ? DiagnosticsStatus.Uploading
                       : DiagnosticsStatus.Idle
               );

        private Task SendFirmwareStatusAsItIs()

            => this.SendFirmwareStatusNotification(
                   IsUnderWay(firmwareStatus)
                       ? firmwareStatus!.Value
                       : FirmwareStatus.Idle
               );

        private Task SendSignedFirmwareStatusAsItIs()

            => IsUnderWay(signedFirmwareStatus?.Status)
                   ? this.SendSignedFirmwareStatusNotification(signedFirmwareStatus!.Value.Status, UpdateRequestId: signedFirmwareStatus.Value.RequestId)
                   : this.SendSignedFirmwareStatusNotification(FirmwareStatus.Idle);

        private static Boolean IsUnderWay(FirmwareStatus? Status)

            => Status is FirmwareStatus.Downloaded        or
                         FirmwareStatus.Downloading       or
                         FirmwareStatus.DownloadScheduled or
                         FirmwareStatus.DownloadPaused    or
                         FirmwareStatus.Installing        or
                         FirmwareStatus.InstallRebooting  or
                         FirmwareStatus.InstallScheduled  or
                         FirmwareStatus.SignatureVerified;

        #endregion

        #region (private static) ToConfigurationKey(Key, ConfigurationData)

        /// <summary>
        /// A configuration key of the specification nobody has set, as GetConfiguration reports it.
        /// </summary>
        private static ConfigurationKey ToConfigurationKey(StandardConfigurationKeys.StandardKey Key)

            => new (Key.Name, Key.AccessRights, Key.Value());


        /// <summary>
        /// The given configuration value as GetConfiguration reports it:
        /// a write-only key is listed, but without its value.
        /// </summary>
        /// <param name="Key">The configuration key.</param>
        /// <param name="ConfigurationData">The configuration value.</param>
        private static ConfigurationKey ToConfigurationKey(String             Key,
                                                           ConfigurationData  ConfigurationData)

            => new (
                   Key,
                   ConfigurationData.AccessRights,
                   ConfigurationData.AccessRights == AccessRights.WriteOnly
                       ? null
                       : ConfigurationData.Value
               );

        #endregion

        #region (private static) Shown(Key)

        /// <summary>
        /// A key of a source as GetConfiguration reports it: a write-only key is
        /// listed, but without its value.
        /// </summary>
        private static ConfigurationKey Shown(ConfigurationKey Key)

            => Key.AccessRights == AccessRights.WriteOnly
                   ? new ConfigurationKey(Key.Key, Key.AccessRights)
                   : Key;

        #endregion

        #region (private static) SenderOf(Path)

        /// <summary>
        /// Who sent a request, as a certificate source writes it down: the node
        /// it came from, or "CentralSystem" where its path does not say.
        /// </summary>
        private static String SenderOf(NetworkPath Path)

            => Path is { Length: > 0 }
                   ? Path.Source.ToString()
                   : "CentralSystem";

        #endregion


        private Task HandleErrors(String     Module,
                                  String     Caller,
                                  Exception  ExceptionOccurred)
        {

            DebugX.LogException(ExceptionOccurred, $"{Module}.{Caller}");

            return Task.CompletedTask;

        }


        #region InitSOAP(...)

        public async Task InitSOAP(String                                                     From,
                                   String                                                     To,

                                   URL                                                        RemoteURL,
                                   HTTPHostname?                                              VirtualHostname              = null,
                                   String?                                                    Description                  = null,
                                   RemoteTLSServerCertificateValidationHandler<IHTTPClient>?  RemoteCertificateValidator   = null,
                                   LocalCertificateSelectionHandler?                          LocalCertificateSelector     = null,
                                   X509Certificate?                                           ClientCert                   = null,
                                   SslProtocols?                                              TLSProtocol                  = null,
                                   Boolean?                                                   PreferIPv4                   = null,
                                   String?                                                    HTTPUserAgent                = null,
                                   HTTPPath?                                                  URLPathPrefix                = null,
                                   Tuple<String, String>?                                     WSSLoginPassword             = null,
                                   HTTPContentType?                                           HTTPContentType              = null,
                                   TimeSpan?                                                  RequestTimeout               = null,
                                   TransmissionRetryDelayDelegate?                            TransmissionRetryDelay       = null,
                                   UInt16?                                                    MaxNumberOfRetries           = null,
                                   UInt32?                                                    InternalBufferSize           = null,
                                   Boolean                                                    UseHTTPPipelining            = false,
                                   String?                                                    LoggingPath                  = null,
                                   String?                                                    LoggingContext               = null,
                                   LogfileCreatorDelegate?                                    LogfileCreator               = null,
                                   Boolean?                                                   DisableLogging               = false,
                                   HTTPClientLogger?                                          HTTPLogger                   = null,

                                   String?                                                    HTTPServerName               = null,
                                   IPPort?                                                    TCPPort                      = null,
                                   String?                                                    ServiceName                  = null,
                                   HTTPPath?                                                  URLPrefix                    = null,
                                   HTTPContentType?                                           ContentType                  = null,
                                   Boolean                                                    RegisterHTTPRootService      = true,
                                   DNSClient?                                                 DNSClient                    = null,
                                   Boolean                                                    AutoStart                    = false)

        {

            //this.CPClient = new ChargePointSOAPClient(
            //                    Id,
            //                    From,
            //                    To,

            //                    RemoteURL,
            //                    VirtualHostname,
            //                    Description,
            //                    PreferIPv4,
            //                    RemoteCertificateValidator,
            //                    LocalCertificateSelector,
            //                    ClientCert,
            //                    TLSProtocol,
            //                    HTTPUserAgent,
            //                    URLPathPrefix,
            //                    WSSLoginPassword,
            //                    HTTPContentType,
            //                    RequestTimeout,
            //                    TransmissionRetryDelay,
            //                    MaxNumberOfRetries,
            //                    InternalBufferSize,
            //                    UseHTTPPipelining,
            //                    LoggingPath,
            //                    LoggingContext,
            //                    LogfileCreator,
            //                    DisableLogging,
            //                    HTTPLogger,
            //                    DNSClient ?? this.DNSClient
            //                );

            //this.CPServer = new ChargePointSOAPServer(
            //                    HTTPServerName,
            //                    TCPPort,
            //                    ServiceName,
            //                    URLPrefix,
            //                    ContentType,
            //                    RegisterHTTPRootService,
            //                    DNSClient ?? this.DNSClient,
            //                    AutoStart
            //                );

            //WireEvents(CPServer);

        }

        #endregion


        #region WireEvents(CPServer)

        public void WireEvents()//ICPIncomingMessages CPServer)
        {

        //    #region OnReset

        //    CPServer.OnReset += async (LogTimestamp,
        //                               Sender,
        //                               connection,
        //                               Request,
        //                               CancellationToken) => {

        //        #region Send OnResetRequest event

        //        var startTime = Timestamp.Now;

        //        try
        //        {

        //            OnResetRequest?.Invoke(startTime,
        //                                   this,
        //                                   connection,
        //                                   Request);
        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnResetRequest));
        //        }

        //        #endregion


        //        await Task.Delay(10);


        //        ResetResponse? response = null;


        //        DebugX.Log(String.Concat("ChargeBox[", Id, "] Incoming '", Request.ResetType, "' reset request accepted."));
        //        response = new ResetResponse(Request,
        //                                     ResetStatus.Accepted);


        //        #region Send OnResetResponse event

        //        try
        //        {

        //            var responseTimestamp = Timestamp.Now;

        //            OnResetResponse?.Invoke(responseTimestamp,
        //                                    this,
        //                                    connection,
        //                                    Request,
        //                                    response,
        //                                    responseTimestamp - startTime);

        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnResetResponse));
        //        }

        //        #endregion

        //        return response;

        //    };

        //    #endregion

        //    #region OnChangeAvailability

        //    CPServer.OnChangeAvailability += async (LogTimestamp,
        //                                            Sender,
        //                                            connection,
        //                                            Request,
        //                                            CancellationToken) => {

        //        #region Send OnChangeAvailabilityRequest event

        //        var startTime = Timestamp.Now;

        //        try
        //        {

        //            OnChangeAvailabilityRequest?.Invoke(startTime,
        //                                                this,
        //                                                connection,
        //                                                Request);
        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnChangeAvailabilityRequest));
        //        }

        //        #endregion


        //        await Task.Delay(10);


        //        ChangeAvailabilityResponse? response = null;


        //            DebugX.Log(String.Concat("ChargeBox[", Id, "] Incoming ChangeAvailability '", Request.Availability, "' request for connector '", Request.ConnectorId, "'."));

        //            if (connectors.ContainsKey(Request.ConnectorId))
        //            {

        //                connectors[Request.ConnectorId].Availability = Request.Availability;

        //                response = new ChangeAvailabilityResponse(Request,
        //                                                          AvailabilityStatus.Accepted);

        //            }
        //            else
        //                response = new ChangeAvailabilityResponse(Request,
        //                                                          AvailabilityStatus.Rejected);


        //        #region Send OnChangeAvailabilityResponse event

        //        try
        //        {

        //            var responseTimestamp = Timestamp.Now;

        //            OnChangeAvailabilityResponse?.Invoke(responseTimestamp,
        //                                                 this,
        //                                                 connection,
        //                                                 Request,
        //                                                 response,
        //                                                 responseTimestamp - startTime);

        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnChangeAvailabilityResponse));
        //        }

        //        #endregion

        //        return response;

        //    };

        //    #endregion

        //    #region OnGetConfiguration

        //    CPServer.OnGetConfiguration += async (LogTimestamp,
        //                                          Sender,
        //                                          connection,
        //                                          Request,
        //                                          CancellationToken) => {

        //        #region Send OnGetConfigurationRequest event

        //        var startTime = Timestamp.Now;

        //        try
        //        {

        //            OnGetConfigurationRequest?.Invoke(startTime,
        //                                              this,
        //                                              connection,
        //                                              Request);
        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnGetConfigurationRequest));
        //        }

        //        #endregion


        //        await Task.Delay(10);


        //        GetConfigurationResponse? response = null;

        //        DebugX.Log(String.Concat("ChargeBox[", Id, "] Incoming get configuration request."));

        //        var configurationKeys  = new List<ConfigurationKey>();
        //        var unkownKeys         = new List<String>();

        //        if (Request.Keys.Any())
        //        {
        //            foreach (var key in Request.Keys)
        //            {

        //                if (Configuration.TryGetValue(key, out var configurationData))
        //                    configurationKeys.Add(new ConfigurationKey(key,
        //                                                               configurationData.AccessRights,
        //                                                               configurationData.Value));

        //                else
        //                    unkownKeys.Add(key);

        //            }
        //        }
        //        else
        //        {
        //            foreach (var configuration in Configuration)
        //            {
        //                configurationKeys.Add(new ConfigurationKey(configuration.Key,
        //                                                           configuration.Value.AccessRights,
        //                                                           configuration.Value.Value));
        //            }
        //        }


        //        response = new GetConfigurationResponse(Request,
        //                                                configurationKeys,
        //                                                unkownKeys);


        //        #region Send OnGetConfigurationResponse event

        //        try
        //        {

        //            var responseTimestamp = Timestamp.Now;

        //            OnGetConfigurationResponse?.Invoke(responseTimestamp,
        //                                               this,
        //                                               connection,
        //                                               Request,
        //                                               response,
        //                                               responseTimestamp - startTime);

        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnGetConfigurationResponse));
        //        }

        //        #endregion

        //        return response;

        //    };

        //    #endregion

        //    #region OnChangeConfiguration

        //    CPServer.OnChangeConfiguration += async (LogTimestamp,
        //                                             Sender,
        //                                             connection,
        //                                             Request,
        //                                             CancellationToken) => {

        //        #region Send OnChangeConfigurationRequest event

        //        var startTime = Timestamp.Now;

        //        try
        //        {

        //            OnChangeConfigurationRequest?.Invoke(startTime,
        //                                                 this,
        //                                                 connection,
        //                                                 Request);
        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnChangeConfigurationRequest));
        //        }

        //        #endregion


        //        await Task.Delay(10);


        //        ChangeConfigurationResponse? response = null;



        //        DebugX.Log(String.Concat("ChargeBox[", Id, "] Incoming change configuration for '", Request.Key, "' with value '", Request.Value, "'."));

        //        if (Configuration.TryGetValue(Request.Key, out var configurationData))
        //        {
        //            if (configurationData.AccessRights == AccessRights.ReadOnly)
        //            {

        //                response                 = new ChangeConfigurationResponse(Request,
        //                                                                           ConfigurationStatus.Rejected);

        //            }
        //            else
        //            {

        //                configurationData.Value  = Request.Value;

        //                response                 = new ChangeConfigurationResponse(Request,
        //                                                                           configurationData.RebootRequired
        //                                                                               ? ConfigurationStatus.RebootRequired
        //                                                                               : ConfigurationStatus.Accepted);

        //            }
        //        }
        //        else
        //        {

        //            Configuration.Add(Request.Key,
        //                              new ConfigurationData(Request.Value,
        //                                                    AccessRights.ReadWrite,
        //                                                    false));

        //            response  = new ChangeConfigurationResponse(Request,
        //                                                        ConfigurationStatus.Accepted);

        //        }



        //        #region Send OnChangeConfigurationResponse event

        //        try
        //        {

        //            var responseTimestamp = Timestamp.Now;

        //            OnChangeConfigurationResponse?.Invoke(responseTimestamp,
        //                                                  this,
        //                                                  connection,
        //                                                  Request,
        //                                                  response,
        //                                                  responseTimestamp - startTime);

        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnChangeConfigurationResponse));
        //        }

        //        #endregion

        //        return response;

        //    };

        //    #endregion

            #region OnReset

            OCPP.IN.OnReset += async (timestamp,
                                      sender,
                                      connection,
                                      request,
                                      cancellationToken) => {

                // The owner's to answer, where it has an answer: this node
                // restarts nothing by itself.
                if (OnResetByOwner is Func<ResetRequest, CancellationToken, Task<ResetResponse?>> owner &&
                    await owner(request, cancellationToken) is ResetResponse answered)
                    return answered;

                DebugX.Log($"ChargeBox[{Id}] Incoming '{request.ResetType}' reset request accepted.");

                if (Simulator.BootAfterReset)
                    AfterTheResponse(request, async () => {

                        // Before the reset, a hard one too, as long as it is possible (5.14).
                        await Transactions.StopAll(
                                  request.ResetType == ResetType.Hard
                                      ? Reasons.HardReset
                                      : Reasons.SoftReset
                              );

                        await Simulator.Boot(AfterAReset: true);

                    });

                return new ResetResponse(
                           request,
                           ResetStatus.Accepted
                       );

            };

            // Once the answer is out: the charge point may hang up while it boots.
            OCPP.OUT.OnResetResponseSent += (timestamp,
                                             sender,
                                             connection,
                                             request,
                                             response,
                                             runtime,
                                             sentMessageResult,
                                             cancellationToken)

                => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnRemoteStartTransaction / OnRemoteStopTransaction

            OCPP.IN.OnRemoteStartTransaction += async (timestamp,
                                                       sender,
                                                       connection,
                                                       request,
                                                       cancellationToken) => {

                // The owner's to answer, where it has an answer: its sessions
                // are the ones that charge.
                if (OnRemoteStartTransactionByOwner is Func<RemoteStartTransactionRequest, CancellationToken, Task<RemoteStartTransactionResponse?>> owner &&
                    await owner(request, cancellationToken) is RemoteStartTransactionResponse answered)
                    return answered;

                if (OnRemoteStartTransactionByOwner is null                        &&
                    ChargePointSmartCharging.CanBeginWith(request.ChargingProfile) &&
                    Transactions.ConnectorFor(request) is ChargePointConnector connector)
                {

                    AfterTheResponse(request, () => Transactions.Start(request, connector));

                    return new RemoteStartTransactionResponse(
                               request,
                               RemoteStartStopStatus.Accepted
                           );

                }

                DebugX.Log($"ChargeBox[{Id}] Incoming RemoteStartTransaction for connector '{request.ConnectorId?.ToString() ?? "-"}' rejected.");

                return new RemoteStartTransactionResponse(
                           request,
                           RemoteStartStopStatus.Rejected
                       );

            };

            OCPP.OUT.OnRemoteStartTransactionResponseSent += (timestamp,
                                                              sender,
                                                              connection,
                                                              request,
                                                              response,
                                                              runtime,
                                                              sentMessageResult,
                                                              cancellationToken)

                => ResponseSent(request, sentMessageResult);


            OCPP.IN.OnRemoteStopTransaction += async (timestamp,
                                                      sender,
                                                      connection,
                                                      request,
                                                      cancellationToken) => {

                if (OnRemoteStopTransactionByOwner is Func<RemoteStopTransactionRequest, CancellationToken, Task<RemoteStopTransactionResponse?>> owner &&
                    await owner(request, cancellationToken) is RemoteStopTransactionResponse answered)
                    return answered;

                // Neither is allowed while the charge point is Pending (4.2).
                if (OnRemoteStopTransactionByOwner is null &&
                    IsAccepted                             &&
                    Transactions.ConnectorOf(request.TransactionId) is ChargePointConnector connector)
                {

                    AfterTheResponse(request, () => Transactions.Stop(connector, Reasons.Remote));

                    return new RemoteStopTransactionResponse(
                               request,
                               RemoteStartStopStatus.Accepted
                           );

                }

                DebugX.Log($"ChargeBox[{Id}] Incoming RemoteStopTransaction of transaction '{request.TransactionId}' rejected: there is none here.");

                return new RemoteStopTransactionResponse(
                           request,
                           RemoteStartStopStatus.Rejected
                       );

            };

            OCPP.OUT.OnRemoteStopTransactionResponseSent += (timestamp,
                                                             sender,
                                                             connection,
                                                             request,
                                                             response,
                                                             runtime,
                                                             sentMessageResult,
                                                             cancellationToken)

                => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnChangeTransactionTariff

            OCPP.IN.OnChangeTransactionTariff += async (timestamp,
                                                        sender,
                                                        connection,
                                                        request,
                                                        cancellationToken) => {

                // The owner's to answer, where it has an answer: its transactions
                // are the ones that have a tariff.
                if (OnChangeTransactionTariffByOwner is Func<ChangeTransactionTariffRequest, CancellationToken, Task<ChangeTransactionTariffResponse?>> owner &&
                    await owner(request, cancellationToken) is ChangeTransactionTariffResponse answered)
                    return answered;

                DebugX.Log($"ChargeBox[{Id}] Incoming ChangeTransactionTariff of transaction '{request.TransactionId}' to tariff '{request.Tariff.Id}' rejected: there is none here.");

                return new ChangeTransactionTariffResponse(
                           request,
                           TariffChangeStatus.Rejected
                       );

            };

            #endregion

            #region OnSetDefaultTariff

            OCPP.IN.OnSetDefaultTariff += async (timestamp,
                                                 sender,
                                                 connection,
                                                 request,
                                                 cancellationToken) => {

                // The owner's to answer, where it has an answer: its connectors are
                // the ones that have default tariffs.
                if (OnSetDefaultTariffByOwner is Func<SetDefaultTariffRequest, CancellationToken, Task<SetDefaultTariffResponse?>> owner &&
                    await owner(request, cancellationToken) is SetDefaultTariffResponse answered)
                    return answered;

                DebugX.Log($"ChargeBox[{Id}] Incoming SetDefaultTariff of tariff '{request.Tariff.Id}' for connector {request.ConnectorId} rejected: no tariffs are kept here.");

                return new SetDefaultTariffResponse(
                           request,
                           TariffSetStatus.Rejected
                       );

            };

            #endregion

            #region OnChangeAvailability

            OCPP.IN.OnChangeAvailability += async (timestamp,
                                                   sender,
                                                   connection,
                                                   request,
                                                   cancellationToken) => {

                // The owner's to answer, where it has an answer.
                if (OnChangeAvailabilityByOwner is Func<ChangeAvailabilityRequest, CancellationToken, Task<ChangeAvailabilityResponse?>> owner &&
                    await owner(request, cancellationToken) is ChangeAvailabilityResponse answered)
                    return answered;

                DebugX.Log($"ChargeBox[{Id}] Incoming ChangeAvailability '{request.Availability}' request for connector '{request.ConnectorId}'.");

                var (status, then) = Transactions.ChangeAvailability(request.ConnectorId, request.Availability);

                if (then is not null)
                    AfterTheResponse(request, then);

                return new ChangeAvailabilityResponse(
                           request,
                           status
                       );

            };

            OCPP.OUT.OnChangeAvailabilityResponseSent += (timestamp,
                                                          sender,
                                                          connection,
                                                          request,
                                                          response,
                                                          runtime,
                                                          sentMessageResult,
                                                          cancellationToken)

                => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnSetChargingProfile

            OCPP.IN.OnSetChargingProfileByDefault = (timestamp,
                                                     sender,
                                                     connection,
                                                     request,
                                                     cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming SetChargingProfile request for connector '{request.ConnectorId}'.");

                // The transactions of an owner are not limited here.
                var status = OnRemoteStartTransactionByOwner is not null
                                 ? ChargingProfileStatus.NotSupported
                                 : SmartCharging.Set(request.ConnectorId, request.ChargingProfile)
                                       ? ChargingProfileStatus.Accepted
                                       : ChargingProfileStatus.Rejected;

                if (status == ChargingProfileStatus.Accepted)
                    AfterTheResponse(request, SmartCharging.ApplyAndTell);

                return Task.FromResult(
                           new SetChargingProfileResponse(
                               request,
                               status
                           )
                       );

            };

            OCPP.OUT.OnSetChargingProfileResponseSent += (timestamp,
                                                          sender,
                                                          connection,
                                                          request,
                                                          response,
                                                          runtime,
                                                          sentMessageResult,
                                                          cancellationToken)

                => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnClearChargingProfile

            OCPP.IN.OnClearChargingProfileByDefault = (timestamp,
                                                       sender,
                                                       connection,
                                                       request,
                                                       cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming ClearChargingProfile request.");

                var hasCleared = SmartCharging.Clear(request);

                if (hasCleared)
                    AfterTheResponse(request, SmartCharging.ApplyAndTell);

                return Task.FromResult(
                           new ClearChargingProfileResponse(
                               request,
                               hasCleared
                                   ? ClearChargingProfileStatus.Accepted
                                   : ClearChargingProfileStatus.Unknown
                           )
                       );

            };

            OCPP.OUT.OnClearChargingProfileResponseSent += (timestamp,
                                                            sender,
                                                            connection,
                                                            request,
                                                            response,
                                                            runtime,
                                                            sentMessageResult,
                                                            cancellationToken)

                => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnGetCompositeSchedule

            OCPP.IN.OnGetCompositeScheduleByDefault = (timestamp,
                                                       sender,
                                                       connection,
                                                       request,
                                                       cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming GetCompositeSchedule request for connector '{request.ConnectorId}'.");

                return Task.FromResult(
                           OnRemoteStartTransactionByOwner is null &&
                           SmartCharging.CompositeSchedule(request.ConnectorId, request.Duration, request.ChargingRateUnit) is (DateTimeOffset start, ChargingSchedule schedule)
                               ? new GetCompositeScheduleResponse(
                                     request,
                                     GetCompositeScheduleStatus.Accepted,
                                     request.ConnectorId,
                                     start,
                                     schedule
                                 )
                               : new GetCompositeScheduleResponse(
                                     request,
                                     GetCompositeScheduleStatus.Rejected
                                 )
                       );

            };

            #endregion

            #region OnUnlockConnector

            // Whoever has a real lock listens to OnUnlockConnector, and is asked instead.
            OCPP.IN.OnUnlockConnectorByDefault = (timestamp,
                                                  sender,
                                                  connection,
                                                  request,
                                                  cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming UnlockConnector request for connector '{request.ConnectorId}'.");

                var (status, then) = Transactions.Unlock(request.ConnectorId);

                if (then is not null)
                    AfterTheResponse(request, then);

                return Task.FromResult(
                           new UnlockConnectorResponse(
                               request,
                               status
                           )
                       );

            };

            OCPP.OUT.OnUnlockConnectorResponseSent += (timestamp,
                                                       sender,
                                                       connection,
                                                       request,
                                                       response,
                                                       runtime,
                                                       sentMessageResult,
                                                       cancellationToken)

                => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnClearCache / OnSendLocalList / OnGetLocalListVersion

            // Whoever has a cache or a list of its own listens to these, and is asked instead.
            OCPP.IN.OnClearCacheByDefault = (timestamp,
                                             sender,
                                             connection,
                                             request,
                                             cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming ClearCache request.");

                return Task.FromResult(
                           new ClearCacheResponse(
                               request,
                               Authorization.ClearCache()
                           )
                       );

            };

            OCPP.IN.OnSendLocalListByDefault = (timestamp,
                                                sender,
                                                connection,
                                                request,
                                                cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming SendLocalList request: '{request.UpdateType}' version '{request.ListVersion}'.");

                return Task.FromResult(
                           new SendLocalListResponse(
                               request,
                               Authorization.UpdateTheLocalList(request)
                           )
                       );

            };

            OCPP.IN.OnGetLocalListVersionByDefault = (timestamp,
                                                      sender,
                                                      connection,
                                                      request,
                                                      cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming GetLocalListVersion request.");

                return Task.FromResult(
                           new GetLocalListVersionResponse(
                               request,
                               Authorization.VersionOfTheLocalList
                           )
                       );

            };

            #endregion

            #region OnGetLog / OnGetDiagnostics

            // Whoever moves the files of the node this charge point runs in listens to these, and is asked instead.
            OCPP.IN.OnGetLogByDefault         = (timestamp,
                                                 sender,
                                                 connection,
                                                 request,
                                                 cancellationToken)

                => Task.FromResult(AnswerTo(request));

            OCPP.IN.OnGetDiagnosticsByDefault = (timestamp,
                                                 sender,
                                                 connection,
                                                 request,
                                                 cancellationToken)

                => Task.FromResult(AnswerTo(request));

            OCPP.OUT.OnGetLogResponseSent         += (timestamp,
                                                      sender,
                                                      connection,
                                                      request,
                                                      response,
                                                      runtime,
                                                      sentMessageResult,
                                                      cancellationToken)

                => ResponseSent(request, sentMessageResult);

            OCPP.OUT.OnGetDiagnosticsResponseSent += (timestamp,
                                                      sender,
                                                      connection,
                                                      request,
                                                      response,
                                                      runtime,
                                                      sentMessageResult,
                                                      cancellationToken)

                => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnTriggerMessage / OnExtendedTriggerMessage

            // Whoever knows more listens to OnTriggerMessage or OnExtendedTriggerMessage, and is asked instead.
            OCPP.IN.OnTriggerMessageByDefault = (timestamp,
                                                 sender,
                                                 connection,
                                                 request,
                                                 cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming TriggerMessage request for '{request.RequestedMessage}'.");

                return Task.FromResult(
                           new TriggerMessageResponse(
                               request,
                               StatusOfTrigger(
                                   request,
                                   request.RequestedMessage == MessageTrigger.DiagnosticsStatusNotification
                                       ? SendDiagnosticsStatusAsItIs
                                       : request.RequestedMessage == MessageTrigger.FirmwareStatusNotification
                                             ? SendFirmwareStatusAsItIs
                                             : WhatIsTriggered(request.RequestedMessage, request.ConnectorId),
                                   request.RequestedMessage,
                                   request.ConnectorId
                               )
                           )
                       );

            };

            // Security white paper, 6.16: the logs and the signed firmware go before the
            // diagnostics and the firmware of the core profile.
            OCPP.IN.OnExtendedTriggerMessageByDefault = (timestamp,
                                                         sender,
                                                         connection,
                                                         request,
                                                         cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming ExtendedTriggerMessage request for '{request.RequestedMessage}'.");

                return Task.FromResult(
                           new ExtendedTriggerMessageResponse(
                               request,
                               StatusOfTrigger(
                                   request,
                                   request.RequestedMessage == MessageTrigger.LogStatusNotification
                                       ? SendLogStatusAsItIs
                                       : request.RequestedMessage == MessageTrigger.FirmwareStatusNotification
                                             ? SendSignedFirmwareStatusAsItIs
                                             : request.RequestedMessage == MessageTrigger.SignChargePointCertificate
                                                   ? Security is not null ? Security.AskFor : null
                                                   : WhatIsTriggered(request.RequestedMessage, request.ConnectorId),
                                   request.RequestedMessage,
                                   request.ConnectorId
                               )
                           )
                       );

            };

            OCPP.OUT.OnExtendedTriggerMessageResponseSent += (timestamp,
                                                              sender,
                                                              connection,
                                                              request,
                                                              response,
                                                              runtime,
                                                              sentMessageResult,
                                                              cancellationToken)

                => ResponseSent(request, sentMessageResult);

            OCPP.OUT.OnTriggerMessageResponseSent += (timestamp,
                                                      sender,
                                                      connection,
                                                      request,
                                                      response,
                                                      runtime,
                                                      sentMessageResult,
                                                      cancellationToken)

                => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnGetConfiguration

            OCPP.IN.OnGetConfiguration += (timestamp,
                                           sender,
                                           connection,
                                           request,
                                           cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming get configuration request.");

                var configurationKeys  = new List<ConfigurationKey>();
                var unknownKeys        = new List<String>();

                // A key the signers of the request may not read is not shown to them: asked
                // for by name it is unknown, and among all keys it is left out.
                Boolean mayBeRead(String key)
                    => OCPP.SignaturePolicy.DecideVariable(request, ChargePointActionPermissions.ComponentOfKey(key), key, null, null, "read", out _);

                // No keys asked for means all of them: those of the sources,
                // computed now, and the charge point's own.
                if (request.Keys.Any())
                {
                    foreach (var key in request.Keys)
                    {

                        if (!mayBeRead(key))
                            unknownKeys.Add(key);
                        else if (ConfigurationKeySources.Select(source => source.Get(key)).FirstOrDefault(found => found is not null) is ConfigurationKey fromSource)
                            configurationKeys.Add(Shown(fromSource));

                        else if (Configuration.TryGetValue(key, out var configurationData))
                            configurationKeys.Add(
                                ToConfigurationKey(
                                    key,
                                    configurationData
                                )
                            );

                        else if (standardKeys.Find(key) is { } standardKey)
                            configurationKeys.Add(ToConfigurationKey(standardKey));

                        else
                            unknownKeys.Add(key);

                    }
                }

                else
                {

                    foreach (var source in ConfigurationKeySources)
                        foreach (var key in source.Keys)
                            if (mayBeRead(key) && source.Get(key) is ConfigurationKey fromSource)
                                configurationKeys.Add(Shown(fromSource));

                    foreach (var configuration in Configuration.Where(configuration => mayBeRead(configuration.Key)))
                        configurationKeys.Add(
                            ToConfigurationKey(
                                configuration.Key,
                                configuration.Value
                            )
                        );

                    foreach (var standardKey in standardKeys.All)
                        if (mayBeRead(standardKey.Name)                  &&
                           !Configuration.ContainsKey(standardKey.Name)  &&
                            ConfigurationKeySources.All(source => source.Get(standardKey.Name) is null))
                        {
                            configurationKeys.Add(ToConfigurationKey(standardKey));
                        }

                }

                return Task.FromResult(
                           new GetConfigurationResponse(
                               request,
                               configurationKeys,
                               unknownKeys
                           )
                       );

            };

            #endregion

            #region OnChangeConfiguration

            OCPP.IN.OnChangeConfiguration += async (timestamp,
                                                    sender,
                                                    connection,
                                                    request,
                                                    cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming change configuration for '{request.Key}' with value '{request.Value}'.");

                // A key the signers of the request may not change stays as it is.
                if (!OCPP.SignaturePolicy.DecideVariable(request, ChargePointActionPermissions.ComponentOfKey(request.Key), request.Key, null, null, "edit", out _))
                    return new ChangeConfigurationResponse(
                               request,
                               ConfigurationStatus.Rejected
                           );

                // A source that knows the key answers for it.
                foreach (var source in ConfigurationKeySources)
                    if (await source.ChangeAsync(request.Key, request.Value, SenderOf(request.NetworkPath), cancellationToken) is ConfigurationStatus status)
                        return new ChangeConfigurationResponse(request, status);

                if (TryConfigure(request.Key, request.Value, out var outcome) &&
                    Configuration.TryGetValue(request.Key, out var configurationData) &&
                    configurationData.AccessRights != AccessRights.WriteOnly)
                {
                    Memory?.Note(request.Key, configurationData.Value);
                }

                // Security white paper, A01 and A05.FR.06
                if (Security?.IsToConnectAnew == true)
                    AfterTheResponse(request, Security.ConnectAnew);

                return new ChangeConfigurationResponse(request, outcome);

            };

            OCPP.OUT.OnChangeConfigurationResponseSent += (timestamp,
                                                           sender,
                                                           connection,
                                                           request,
                                                           response,
                                                           runtime,
                                                           sentMessageResult,
                                                           cancellationToken)

                => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnCertificateSigned

            // Whoever has the key listens to OnCertificateSigned, and is asked instead.
            OCPP.IN.OnCertificateSignedByDefault = (timestamp,
                                                    sender,
                                                    connection,
                                                    request,
                                                    cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming CertificateSigned request.");

                return Task.FromResult(
                           Security?.Take(request, send => AfterTheResponse(request, send)) ??
                           new CertificateSignedResponse(request, CertificateSignedStatus.Rejected)
                       );

            };

            OCPP.OUT.OnCertificateSignedResponseSent += (timestamp,
                                                         sender,
                                                         connection,
                                                         request,
                                                         response,
                                                         runtime,
                                                         sentMessageResult,
                                                         cancellationToken)

                => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnInstallCertificate

            OCPP.IN.OnInstallCertificate += async (timestamp,
                                                   sender,
                                                   connection,
                                                   request,
                                                   cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming InstallCertificate request (certificate type: {request.CertificateType}).");

                var answer = Security is not null

                                 ? await Security.Kept.InstallAsync(
                                       request.CertificateType.ToString(),
                                       request.CertificateGroup?.ToString(),
                                       request.Certificate,
                                       SenderOf(request.NetworkPath),
                                       cancellationToken
                                   )

                                 : await CertificateSources.InstallAsync(
                                       request.CertificateType.ToString(),
                                       request.CertificateGroup?.ToString(),
                                       request.Certificate,
                                       SenderOf(request.NetworkPath),
                                       cancellationToken
                                   );

                // 1.6 has no reason to give: Rejected and Failed say all it can.
                return new InstallCertificateResponse(
                           request,
                           answer.Status switch {
                               CertificateAnswerStatus.Accepted  => CertificateStatus.Accepted,
                               CertificateAnswerStatus.Rejected  => CertificateStatus.Rejected,
                               _                                 => CertificateStatus.Failed
                           }
                       );

            };

            #endregion

            #region OnGetInstalledCertificateIds

            OCPP.IN.OnGetInstalledCertificateIds += (timestamp,
                                                     sender,
                                                     connection,
                                                     request,
                                                     cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming GetInstalledCertificateIds request (certificate type: {request.CertificateType}).");

                var certificateHashData = CertificateSources.Installed([ request.CertificateType.ToString() ]).
                                                             Select   (installed => {
                                                                           var hashes = CertificateHashes.Of(installed.Certificate);
                                                                           return new CertificateHashData(
                                                                                      HashAlgorithmsExtensions.Parse(hashes.HashAlgorithm),
                                                                                      hashes.IssuerNameHash,
                                                                                      hashes.IssuerKeyHash,
                                                                                      hashes.SerialNumber
                                                                                  );
                                                                       }).
                                                             ToArray();

                return Task.FromResult(
                           new GetInstalledCertificateIdsResponse(
                               request,
                               certificateHashData.Length > 0
                                   ? GetInstalledCertificateStatus.Accepted
                                   : GetInstalledCertificateStatus.NotFound,
                               certificateHashData
                           )
                       );

            };

            #endregion

            #region OnDeleteCertificate

            OCPP.IN.OnDeleteCertificate += async (timestamp,
                                                  sender,
                                                  connection,
                                                  request,
                                                  cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming DeleteCertificate request.");

                var hashes = new CertificateHashes(
                                 request.CertificateHashData.HashAlgorithm.AsText(),
                                 request.CertificateHashData.IssuerNameHash,
                                 request.CertificateHashData.IssuerPublicKeyHash,
                                 request.CertificateHashData.SerialNumber
                             );

                var answer = Security?.Kept.IsTheOneItShows(hashes) == true

                                 // M04.FR.06: it is not deleted by a DeleteCertificate.
                                 ? CertificateAnswer.Failed("InUse", "This is the certificate of the charge point.")

                                 : await CertificateSources.DeleteAsync(
                                       hashes,
                                       SenderOf(request.NetworkPath),
                                       cancellationToken,
                                       // Nothing asked over the connection of the request.
                                       AnsweringOver: request.NetworkPath is { Length: > 0 } path ? path.Last : null
                                   );

                if (answer.Status == CertificateAnswerStatus.Accepted)
                    Security?.Kept.Save();

                return new DeleteCertificateResponse(
                           request,
                           answer.Status switch {
                               CertificateAnswerStatus.Accepted  => DeleteCertificateStatus.Accepted,
                               CertificateAnswerStatus.NotFound  => DeleteCertificateStatus.NotFound,
                               _                                 => DeleteCertificateStatus.Failed
                           }
                       );

            };

            #endregion

            // SyncNetworkTime and TestTimeServer - see TestChargePointNode.NetworkTime.cs.
            WireNetworkTimeOnDemand();

            // TestConnection, GetConnections and CloseConnection - see TestChargePointNode.Connections.cs.
            WireConnectionsOnDemand();

            #region OnTimeTravel

            OCPP.IN.OnTimeTravel += (timestamp,
                                         sender,
                                         connection,
                                         request,
                                         cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming time travel request accepted.");

                return Task.FromResult(
                           new TimeTravelResponse(
                               request,
                               Clock is not SynchronizedClock || TravelTo(request, request.Timestamp)
                                   ? GenericStatus.Accepted
                                   : GenericStatus.Rejected
                           )
                       );

            };

            OCPP.OUT.OnTimeTravelResponseSent += (timestamp, sender, connection, request, response, runtime, sentMessageResult, ct) =>
                ResponseSent(request, sentMessageResult);

            #endregion

            #region Signer roles and the signature policy (white paper "Signed OCPP Messages and Signer Roles", section 6.4)

            #region OnAddSignerRole

            OCPP.IN.OnAddSignerRole += (timestamp,
                                  sender,
                                  connection,
                                  request,
                                  cancellationToken) => {

                var accepted = SignerRoles.TryAdd   (request.SignerRole, out var reason, out var errorResponse);

                return Task.FromResult(
                           new AddSignerRoleResponse(
                               request,
                               accepted ? GenericStatus.Accepted : GenericStatus.Rejected,
                               ReasonCode:      accepted ? null : reason.ToString(),
                               AdditionalInfo:  accepted ? null : errorResponse
                           )
                       );

            };

            #endregion

            #region OnUpdateSignerRole

            OCPP.IN.OnUpdateSignerRole += (timestamp,
                                  sender,
                                  connection,
                                  request,
                                  cancellationToken) => {

                var accepted = SignerRoles.TryUpdate(request.SignerRole, out var reason, out var errorResponse);

                return Task.FromResult(
                           new UpdateSignerRoleResponse(
                               request,
                               accepted ? GenericStatus.Accepted : GenericStatus.Rejected,
                               ReasonCode:      accepted ? null : reason.ToString(),
                               AdditionalInfo:  accepted ? null : errorResponse
                           )
                       );

            };

            #endregion

            #region OnDeleteSignerRole

            OCPP.IN.OnDeleteSignerRole += (timestamp,
                                  sender,
                                  connection,
                                  request,
                                  cancellationToken) => {

                var accepted = SignerRoles.TryDelete(request.Role, request.Version, out var reason, out var errorResponse);

                return Task.FromResult(
                           new DeleteSignerRoleResponse(
                               request,
                               accepted ? GenericStatus.Accepted : GenericStatus.Rejected,
                               ReasonCode:      accepted ? null : reason.ToString(),
                               AdditionalInfo:  accepted ? null : errorResponse
                           )
                       );

            };

            #endregion

            #region OnGetSignerRoles

            OCPP.IN.OnGetSignerRoles += (timestamp,
                                  sender,
                                  connection,
                                  request,
                                  cancellationToken) => {

                return Task.FromResult(
                           new GetSignerRolesResponse(
                               request,
                               GenericStatus.Accepted,
                               SignerRoles:  SignerRoles.Assignments.
                                                 Where (assignment => !request.Roles.Any() || request.Roles.Contains(assignment.Role)).
                                                 Select(assignment => assignment.JSON)
                           )
                       );

            };

            #endregion

            #region OnSetSignaturePolicy

            OCPP.IN.OnSetSignaturePolicy += (timestamp,
                                  sender,
                                  connection,
                                  request,
                                  cancellationToken) => {

                var accepted = SignerRoles.TrySetPolicy(request.Policy, OCPP.SignaturePolicy, out var reason, out var errorResponse);

                return Task.FromResult(
                           new SetSignaturePolicyResponse(
                               request,
                               accepted ? GenericStatus.Accepted : GenericStatus.Rejected,
                               ReasonCode:      accepted ? null : reason.ToString(),
                               AdditionalInfo:  accepted ? null : errorResponse
                           )
                       );

            };

            #endregion

            #region OnGetSignaturePolicy

            OCPP.IN.OnGetSignaturePolicy += (timestamp,
                                  sender,
                                  connection,
                                  request,
                                  cancellationToken) => {

                return Task.FromResult(
                           new GetSignaturePolicyResponse(
                               request,
                               GenericStatus.Accepted,
                               Policy:  SignerRoles.Policy
                           )
                       );

            };

            #endregion

            #endregion

            #region OnAdjustTimeScale

            OCPP.IN.OnAdjustTimeScale += (timestamp,
                                              sender,
                                              connection,
                                              request,
                                              cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming time scale adjustment request accepted.");

                return Task.FromResult(
                           new AdjustTimeScaleResponse(
                               request,
                               Clock is not SynchronizedClock || RunAt(request, request.Scale)
                                   ? GenericStatus.Accepted
                                   : GenericStatus.Rejected
                           )
                       );

            };

            OCPP.OUT.OnAdjustTimeScaleResponseSent += (timestamp, sender, connection, request, response, runtime, sentMessageResult, ct) =>
                ResponseSent(request, sentMessageResult);

            #endregion

            #region OnSetErrorState

            OCPP.IN.OnSetErrorState += (timestamp,
                                            sender,
                                            connection,
                                            request,
                                            cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming error state request accepted.");

                return Task.FromResult(
                           new SetErrorStateResponse(
                               request,
                               GenericStatus.Accepted
                           )
                       );

            };

            #endregion

            #region OnAttachCable

            OCPP.IN.OnAttachCable += (timestamp,
                                          sender,
                                          connection,
                                          request,
                                          cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming cable attachment request accepted.");

                return Task.FromResult(
                           new AttachCableResponse(
                               request,
                               GenericStatus.Accepted
                           )
                       );

            };

            #endregion

            #region OnSetCPVoltage

            OCPP.IN.OnSetCPVoltage += (timestamp,
                                           sender,
                                           connection,
                                           request,
                                           cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming control pilot voltage request accepted.");

                return Task.FromResult(
                           new SetCPVoltageResponse(
                               request,
                               GenericStatus.Accepted
                           )
                       );

            };

            #endregion

            #region OnGetPWMValue

            OCPP.IN.OnGetPWMValue += (timestamp,
                                          sender,
                                          connection,
                                          request,
                                          cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming PWM value request accepted.");

                return Task.FromResult(
                           new GetPWMValueResponse(
                               request,
                               GenericStatus.Accepted
                           )
                       );

            };

            #endregion

            #region OnSwipeRFIDCard

            OCPP.IN.OnSwipeRFIDCard += (timestamp,
                                            sender,
                                            connection,
                                            request,
                                            cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming RFID card swipe request accepted.");

                return Task.FromResult(
                           new SwipeRFIDCardResponse(
                               request,
                               GenericStatus.Accepted
                           )
                       );

            };

            #endregion

            #region OnGetExecutingEnvironment

            OCPP.IN.OnGetExecutingEnvironment += (timestamp,
                                                  sender,
                                                  connection,
                                                  request,
                                                  cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming executing environment request accepted.");

                return Task.FromResult(
                           new GetExecutingEnvironmentResponse(
                               request,
                               GenericStatus.Accepted
                           )
                       );

            };

            #endregion

            #region OnQueryDNS

            OCPP.IN.OnQueryDNS += async (timestamp,
                                         sender,
                                         connection,
                                         request,
                                         cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming QueryDNS request.");

                if (QueryDNSProcessor is OnQueryDNSDelegate processor)
                    return await processor(timestamp, sender, connection, request, cancellationToken);

                return QueryDNSResponse.Rejected(
                           request,
                           "Disabled",
                           "This charge point has no name resolution that could be asked."
                       );

            };

            #endregion

            #region OnGetDNSSubscriptions

            OCPP.IN.OnGetDNSSubscriptions += async (timestamp,
                                                    sender,
                                                    connection,
                                                    request,
                                                    cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming GetDNSSubscriptions!");

                if (GetDNSSubscriptionsProcessor is OnGetDNSSubscriptionsDelegate processor)
                    return await processor(timestamp, sender, connection, request, cancellationToken);

                return GetDNSSubscriptionsResponse.Rejected(
                           request,
                           "Disabled",
                           "This charge point has no DNS Push client."
                       );

            };

            #endregion

            #region OnTestDNSPush

            OCPP.IN.OnTestDNSPush += async (timestamp,
                                            sender,
                                            connection,
                                            request,
                                            cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming TestDNSPush!");

                if (TestDNSPushProcessor is OnTestDNSPushDelegate processor)
                    return await processor(timestamp, sender, connection, request, cancellationToken);

                return TestDNSPushResponse.Rejected(
                           request,
                           "Disabled",
                           "This charge point has no DNS Push client."
                       );

            };

            #endregion

            #region OnQueryModbus

            OCPP.IN.OnQueryModbus += async (timestamp,
                                            sender,
                                            connection,
                                            request,
                                            cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming QueryModbus request.");

                if (QueryModbusProcessor is OnQueryModbusDelegate processor)
                    return await processor(timestamp, sender, connection, request, cancellationToken);

                return QueryModbusResponse.Rejected(
                           request,
                           "NoMeter",
                           "This charge point reads no meter.",
                           request.EVSE
                       );

            };

            #endregion

            #region OnEnrollCertificate

            OCPP.IN.OnEnrollCertificate += async (timestamp,
                                                  sender,
                                                  connection,
                                                  request,
                                                  ct) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming EnrollCertificate request.");

                if (EnrollCertificateProcessor is OnEnrollCertificateDelegate processor)
                    return await processor(timestamp, sender, connection, request, ct);

                return new EnrollCertificateResponse(
                           Request:      request,
                           Status:       GenericStatus.Rejected,
                           StatusInfo:   new NetworkTimeStatusInfo(
                                             ReasonCode:      global::cloud.charging.open.protocols.OCPP.CertificateEnrollment.UnknownCertificateType,
                                             AdditionalInfo:  "This charge point enrolls no certificates."
                                         )
                       );

            };

            #endregion

            #region OnOpenSSHTunnel

            OCPP.IN.OnOpenSSHTunnel += async (timestamp,
                                              sender,
                                              connection,
                                              request,
                                              cancellationToken) => {

                DebugX.Log($"ChargeBox[{Id}] Incoming OpenSSHTunnel request.");

                if (OpenSSHTunnelProcessor is OnOpenSSHTunnelDelegate processor)
                    return await processor(timestamp, sender, connection, request, cancellationToken);

                return new OpenSSHTunnelResponse(
                           Request:      request,
                           Status:       GenericStatus.Rejected,
                           StatusInfo:   new NetworkTimeStatusInfo(
                                             ReasonCode:      "NotSupported",
                                             AdditionalInfo:  "This charge point opens no SSH tunnels."
                                         )
                       );

            };

            #endregion

            #region OnIncomingDataTransfer

            OCPP.IN.OnDataTransfer += async (LogTimestamp,
                                             Sender,
                                             connection,
                                             request,
                                             cancellationToken) => {

                // The owner's to answer, where it knows the vendor extension.
                if (OnDataTransferByOwner is Func<DataTransferRequest, CancellationToken, Task<DataTransferResponse?>> owner &&
                    await owner(request, cancellationToken) is DataTransferResponse answered)
                    return answered;

                #region Send OnDataTransferRequest event

                //var startTime = Timestamp.Now;

                //var onIncomingDataTransferRequest = OnIncomingDataTransferRequest;
                //if (onIncomingDataTransferRequest is not null)
                //{
                //    try
                //    {

                //        await Task.WhenAll(onIncomingDataTransferRequest.GetInvocationList().
                //                               OfType <OnIncomingDataTransferRequestDelegate>().
                //                               Select (loggingDelegate => loggingDelegate.Invoke(startTime,
                //                                                                                 this,
                //                                                                                 connection,
                //                                                                                 request)).
                //                               ToArray());

                //    }
                //    catch (Exception e)
                //    {
                //        await HandleErrors(
                //                  nameof(TestChargePoint),
                //                  nameof(OnIncomingDataTransferRequest),
                //                  e
                //              );
                //    }

                //}

                #endregion


                #region Check charging station identification

                DataTransferResponse? response = null;

                if (request.DestinationId != Id)
                {
                    response = new DataTransferResponse(
                                   Request:  request,
                                   Status:   DataTransferStatus.Rejected,
                                   Result:   Result.GenericError(
                                                 $"Charging station '{Id}': Invalid DataTransfer request for charging station '{request.DestinationId}'!"
                                             )
                               );
                }

                #endregion

                #region Check request signature(s)

                else
                {

                    if (!OCPP.SignaturePolicy.VerifyRequestMessage(
                             request,
                             request.ToJSON(
                              //   CustomIncomingDataTransferRequestSerializer,
                              //   CustomSignatureSerializer,
                              //   CustomCustomDataSerializer
                             ),
                             out var errorResponse
                         ))
                    {

                        response = new DataTransferResponse(
                                       Request:  request,
                                       Status:   DataTransferStatus.Rejected,
                                       Result:   Result.SignatureError(
                                                     $"Invalid signature: {errorResponse}"
                                                 )
                                   );

                    }

                #endregion

                    else
                    {

                        DebugX.Log($"Charging Station '{Id}': Incoming data transfer request: {request.VendorId}.{request.MessageId?.ToString() ?? "-"}: {request.Data ?? "-"}!");

                        // VendorId
                        // MessageId
                        // Data

                        var responseData = request.Data;

                        if (request.Data is not null)
                        {

                            if      (request.Data.Type == JTokenType.String)
                                responseData = request.Data.ToString().Reverse();

                            else if (request.Data.Type == JTokenType.Object) {

                                var responseObject = new JObject();

                                foreach (var property in (request.Data as JObject)!)
                                {
                                    if (property.Value?.Type == JTokenType.String)
                                        responseObject.Add(property.Key,
                                                           property.Value.ToString().Reverse());
                                }

                                responseData = responseObject;

                            }

                            else if (request.Data.Type == JTokenType.Array) {

                                var responseArray = new JArray();

                                foreach (var element in (request.Data as JArray)!)
                                {
                                    if (element?.Type == JTokenType.String)
                                        responseArray.Add(element.ToString().Reverse());
                                }

                                responseData = responseArray;

                            }

                        }

                        if (request.VendorId == Vendor_Id.GraphDefined)
                        {
                            response = new DataTransferResponse(
                                           request,
                                           DataTransferStatus.Accepted,
                                           responseData
                                       );
                        }

                        // The web payment notifications ride inside a DataTransfer rather than
                        // having a message of their own, so they arrive here. Without this the
                        // charge point refused its own vendor's messages.
                        else if (request.VendorId == Vendor_Id.Parse("cloud.charging.open"))
                        {
                            response = new DataTransferResponse(
                                           request,
                                           DataTransferStatus.Accepted,
                                           JSONObject.Create(
                                               new JProperty("vendorId",   request.VendorId. ToString()),
                                               new JProperty("messageId",  request.MessageId?.ToString() ?? "")
                                           )
                                       );
                        }

                        else
                            response = new DataTransferResponse(
                                           request,
                                           DataTransferStatus.UnknownVendorId
                                       );

                    }

                }

                #region Sign response message

                OCPP.SignaturePolicy.SignResponseMessage(
                    response,
                    response.ToJSON(
                     //   CustomIncomingDataTransferResponseSerializer,
                     //   null, //CustomStatusInfoSerializer,
                     //   CustomSignatureSerializer,
                     //   CustomCustomDataSerializer
                    ),
                    out var errorResponse2);

                #endregion


                #region Send OnDataTransferResponse event

                //var responseLogger = OnIncomingDataTransferResponse;
                //if (responseLogger is not null)
                //{

                //    var responseTime         = Timestamp.Now;

                //    var responseLoggerTasks  = responseLogger.GetInvocationList().
                //                                              OfType <OnIncomingDataTransferResponseDelegate>().
                //                                              Select (loggingDelegate => loggingDelegate.Invoke(responseTime,
                //                                                                                                this,
                //                                                                                                connection,
                //                                                                                                request,
                //                                                                                                response,
                //                                                                                                responseTime - startTime)).
                //                                              ToArray();

                //    try
                //    {
                //        await Task.WhenAll(responseLoggerTasks);
                //    }
                //    catch (Exception e)
                //    {
                //        await HandleErrors(
                //                  nameof(TestChargePoint),
                //                  nameof(OnIncomingDataTransferResponse),
                //                  e
                //              );
                //    }

                //}

                #endregion

                return response;

            };

            #endregion

        //    #region OnGetDiagnostics

        //    CPServer.OnGetDiagnostics += async (LogTimestamp,
        //                                        Sender,
        //                                        connection,
        //                                        Request,
        //                                        CancellationToken) => {

        //        #region Send OnGetDiagnosticsRequest event

        //        var startTime = Timestamp.Now;

        //        try
        //        {

        //            OnGetDiagnosticsRequest?.Invoke(startTime,
        //                                            this,
        //                                            connection,
        //                                            Request);
        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnGetDiagnosticsRequest));
        //        }

        //        #endregion


        //        await Task.Delay(10);


        //        GetDiagnosticsResponse? response = null;


        //            DebugX.Log(String.Concat("ChargeBox[", Id, "] Incoming get diagnostics request"));

        //            response = new GetDiagnosticsResponse(Request);


        //        #region Send OnGetDiagnosticsResponse event

        //        try
        //        {

        //            var responseTimestamp = Timestamp.Now;

        //            OnGetDiagnosticsResponse?.Invoke(responseTimestamp,
        //                                             this,
        //                                             connection,
        //                                             Request,
        //                                             response,
        //                                             responseTimestamp - startTime);

        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnGetDiagnosticsResponse));
        //        }

        //        #endregion

        //        return response;

        //    };

        //    #endregion

        //    #region OnTriggerMessage

        //    CPServer.OnTriggerMessage += async (LogTimestamp,
        //                                        Sender,
        //                                        connection,
        //                                        Request,
        //                                        CancellationToken) => {

        //        #region Send OnTriggerMessageRequest event

        //        var startTime = Timestamp.Now;

        //        try
        //        {

        //            OnTriggerMessageRequest?.Invoke(startTime,
        //                                            this,
        //                                            connection,
        //                                            Request);
        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnTriggerMessageRequest));
        //        }

        //        #endregion


        //        await Task.Delay(10);


        //        TriggerMessageResponse? response = null;

        //        DebugX.Log($"ChargeBox[{Id}] Incoming TriggerMessage request for '" + Request.RequestedMessage + "' at connector '" + Request.ConnectorId + "'.");

        //        response = new TriggerMessageResponse(Request,
        //                                              TriggerMessageStatus.Rejected);


        //        #region Send OnTriggerMessageResponse event

        //        try
        //        {

        //            var responseTimestamp = Timestamp.Now;

        //            OnTriggerMessageResponse?.Invoke(responseTimestamp,
        //                                             this,
        //                                             connection,
        //                                             Request,
        //                                             response,
        //                                             responseTimestamp - startTime);

        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnTriggerMessageResponse));
        //        }

        //        #endregion

        //        return response;

        //    };

        //    #endregion

        //    #region OnUpdateFirmware

        //    CPServer.OnUpdateFirmware += async (LogTimestamp,
        //                                        Sender,
        //                                        connection,
        //                                        Request,
        //                                        CancellationToken) => {

        //        #region Send OnUpdateFirmwareRequest event

        //        var startTime = Timestamp.Now;

        //        try
        //        {

        //            OnUpdateFirmwareRequest?.Invoke(startTime,
        //                                            this,
        //                                            connection,
        //                                            Request);
        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnUpdateFirmwareRequest));
        //        }

        //        #endregion


        //        await Task.Delay(10);


        //        UpdateFirmwareResponse? response = null;


        //        DebugX.Log($"ChargeBox[{Id}] Incoming UpdateFirmware request for '" + Request.FirmwareURL + "'.");

        //        response = new UpdateFirmwareResponse(Request);


        //        #region Send OnUpdateFirmwareResponse event

        //        try
        //        {

        //            var responseTimestamp = Timestamp.Now;

        //            OnUpdateFirmwareResponse?.Invoke(responseTimestamp,
        //                                             this,
        //                                             connection,
        //                                             Request,
        //                                             response,
        //                                             responseTimestamp - startTime);

        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnUpdateFirmwareResponse));
        //        }

        //        #endregion

        //        return response;

        //    };

        //    #endregion


        //    #region OnReserveNow

        //    CPServer.OnReserveNow += async (LogTimestamp,
        //                                    Sender,
        //                                    connection,
        //                                    Request,
        //                                    CancellationToken) => {

        //        #region Send OnReserveNowRequest event

        //        var startTime = Timestamp.Now;

        //        try
        //        {

        //            OnReserveNowRequest?.Invoke(startTime,
        //                                        this,
        //                                        connection,
        //                                        Request);
        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnReserveNowRequest));
        //        }

        //        #endregion

        //        //transactionId1 = Request.ChargingProfile?.TransactionId;

        //        var response = new ReserveNowResponse(Request,
        //                                              ReservationStatus.Accepted);

        //        #region Send OnReserveNowResponse event

        //        try
        //        {

        //            var responseTimestamp = Timestamp.Now;

        //            OnReserveNowResponse?.Invoke(responseTimestamp,
        //                                         this,
        //                                         connection,
        //                                         Request,
        //                                         response,
        //                                         responseTimestamp - startTime);

        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnReserveNowResponse));
        //        }

        //        #endregion

        //        return response;

        //    };

        //    #endregion

        //    #region OnCancelReservation

        //    CPServer.OnCancelReservation += async (LogTimestamp,
        //                                           Sender,
        //                                           connection,
        //                                           Request,
        //                                           CancellationToken) => {

        //        #region Send OnCancelReservationRequest event

        //        var startTime = Timestamp.Now;

        //        try
        //        {

        //            OnCancelReservationRequest?.Invoke(startTime,
        //                                               this,
        //                                               connection,
        //                                               Request);
        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnCancelReservationRequest));
        //        }

        //        #endregion

        //        //transactionId1 = Request.ChargingProfile?.TransactionId;

        //        var response = new CancelReservationResponse(Request,
        //                                                     CancelReservationStatus.Accepted);

        //        #region Send OnCancelReservationResponse event

        //        try
        //        {

        //            var responseTimestamp = Timestamp.Now;

        //            OnCancelReservationResponse?.Invoke(responseTimestamp,
        //                                                this,
        //                                                connection,
        //                                                Request,
        //                                                response,
        //                                                responseTimestamp - startTime);

        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnCancelReservationResponse));
        //        }

        //        #endregion

        //        return response;

        //    };

        //    #endregion

        //    #region OnRemoteStartTransaction

        //    CPServer.OnRemoteStartTransaction += async (LogTimestamp,
        //                                                Sender,
        //                                                connection,
        //                                                Request,
        //                                                CancellationToken) => {

        //        #region Send OnRemoteStartTransactionRequest event

        //        var startTime = Timestamp.Now;

        //        try
        //        {

        //            OnRemoteStartTransactionRequest?.Invoke(startTime,
        //                                                    this,
        //                                                    connection,
        //                                                    Request);
        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnRemoteStartTransactionRequest));
        //        }

        //        #endregion


        //        await Task.Delay(10);


        //        RemoteStartTransactionResponse? response = null;


        //        {

        //            DebugX.Log($"ChargeBox[{Id}] Incoming RemoteStartTransaction for '" + Request.ConnectorId + "' with IdTag '" + Request.IdTag + "'.");

        //            // ToDo: lock(connectors)

        //            ChargePointConnector connector = null;

        //            if (!Request.ConnectorId.HasValue && connectors.Count == 1)
        //                connector = connectors.First().Value;

        //            else
        //                connectors.TryGetValue(Request.ConnectorId.Value, out connector);

        //            if (connector != null && connector.IsCharging == false)
        //            {

        //                connector.IsCharging         = true;
        //                connector.StartTimestamp     = Timestamp.Now;

        //                var startTransactionRequest  = new StartTransactionRequest(Id,
        //                                                                           Request.ConnectorId ?? Connector_Id.Parse(0),
        //                                                                           Request.IdTag,
        //                                                                           Timestamp.Now,
        //                                                                           connector.MeterStartValue,
        //                                                                           null); // ReservationId

        //                EnqueuedRequests.Add(new EnqueuedRequest("StartTransaction",
        //                                                     startTransactionRequest,
        //                                                     startTransactionRequest.ToJSON(),
        //                                                     Timestamp.Now,
        //                                                     EnqueuedRequest.EnqueuedStatus.New,
        //                                                     response => {
        //                                                         if (response is OCPP.WebSockets.OCPP_JSONResponseMessage wsResponseMessage &&
        //                                                             CS.StartTransactionResponse.TryParse(startTransactionRequest,
        //                                                                                                  wsResponseMessage.Payload,
        //                                                                                                  out var startTransactionResponse,
        //                                                                                                  out var ErrorResponse))
        //                                                         {


        //                                                             connector.IdToken          = Request.IdTag;
        //                                                             connector.ChargingProfile  = Request.ChargingProfile;
        //                                                             connector.IdTagInfo        = startTransactionResponse.IdTagInfo;
        //                                                             connector.TransactionId    = startTransactionResponse.TransactionId;

        //                                                             DebugX.Log(nameof(TestChargePoint), "Connector " + startTransactionRequest.ConnectorId + " started charging... " + startTransactionResponse.TransactionId);

        //                                                         }
        //                                                     }));

        //                // ToDo: StartTransaction request might fail!
        //                var statusNotificationRequest  = new StatusNotificationRequest(Id,
        //                                                                               Request.ConnectorId ?? Connector_Id.Parse(0),
        //                                                                               ChargePointStatus.Charging,
        //                                                                               ChargePointErrorCodes.NoError);

        //                EnqueuedRequests.Add(new EnqueuedRequest("StatusNotification",
        //                                                     statusNotificationRequest,
        //                                                     statusNotificationRequest.ToJSON(),
        //                                                     Timestamp.Now,
        //                                                     EnqueuedRequest.EnqueuedStatus.New,
        //                                                     response => {
        //                                                         //if (response is WebSockets.WSResponseMessage wsResponseMessage &&
        //                                                         //    CS.StartTransactionResponse.TryParse(startTransactionRequest,
        //                                                         //                                         wsResponseMessage.Message,
        //                                                         //                                         out CS.StartTransactionResponse  startTransactionResponse,
        //                                                         //                                         out String                       ErrorResponse))
        //                                                         //{
        //                                                         //    connector.IdToken          = Request.IdTag;
        //                                                         //    connector.ChargingProfile  = Request.ChargingProfile;
        //                                                         //    connector.IdTagInfo        = startTransactionResponse.IdTagInfo;
        //                                                         //    connector.TransactionId    = startTransactionResponse.TransactionId;
        //                                                         //    DebugX.Log(nameof(TestChargePoint), "Connector " + startTransactionRequest.ConnectorId + " started charging...");
        //                                                         //}
        //                                                     }));

        //                response = new RemoteStartTransactionResponse(Request,
        //                                                              RemoteStartStopStatus.Accepted);

        //            }
        //            else
        //                response = new RemoteStartTransactionResponse(Request,
        //                                                              RemoteStartStopStatus.Rejected);

        //        }


        //        #region Send OnRemoteStartTransactionResponse event

        //        try
        //        {

        //            var responseTimestamp = Timestamp.Now;

        //            OnRemoteStartTransactionResponse?.Invoke(responseTimestamp,
        //                                                     this,
        //                                                     connection,
        //                                                     Request,
        //                                                     response,
        //                                                     responseTimestamp - startTime);

        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnRemoteStartTransactionResponse));
        //        }

        //        #endregion

        //        return response;

        //    };

        //    #endregion

        //    #region OnRemoteStopTransaction

        //    CPServer.OnRemoteStopTransaction += async (LogTimestamp,
        //                                               Sender,
        //                                               connection,
        //                                               Request,
        //                                               CancellationToken) => {

        //        #region Send OnRemoteStopTransactionRequest event

        //        var startTime = Timestamp.Now;

        //        try
        //        {

        //            OnRemoteStopTransactionRequest?.Invoke(startTime,
        //                                                   this,
        //                                                   connection,
        //                                                   Request);
        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnRemoteStopTransactionRequest));
        //        }

        //        #endregion


        //        await Task.Delay(10);


        //        RemoteStopTransactionResponse? response = null;


        //        DebugX.Log($"ChargeBox[{Id}] Incoming RemoteStopTransaction for '" + Request.TransactionId + "'.");

        //        // ToDo: lock(connectors)

        //        var connector = connectors.Values.Where(conn => conn.IsCharging && conn.TransactionId == Request.TransactionId).FirstOrDefault();

        //        if (connector != null)
        //        {

        //            connector.StopTimestamp  = Timestamp.Now;
        //            connector.IsCharging     = false;

        //            var stopTransactionRequest = new StopTransactionRequest(Id,
        //                                                                    Request.TransactionId,
        //                                                                    Timestamp.Now,
        //                                                                    connector.MeterStopValue,
        //                                                                    null,  // IdTag
        //                                                                    Reasons.Remote,
        //                                                                    null);

        //            EnqueuedRequests.Add(new EnqueuedRequest("StopTransaction",
        //                                                 stopTransactionRequest, // TransactionData
        //                                                 stopTransactionRequest.ToJSON(),
        //                                                 Timestamp.Now,
        //                                                 EnqueuedRequest.EnqueuedStatus.New,
        //                                                 response => {
        //                                                     if (response is OCPP.WebSockets.OCPP_JSONResponseMessage wsResponseMessage &&
        //                                                         CS.StopTransactionResponse.TryParse(stopTransactionRequest,
        //                                                                                             wsResponseMessage.Payload,
        //                                                                                             out var stopTransactionResponse,
        //                                                                                             out var ErrorResponse))
        //                                                     {
        //                                                         DebugX.Log(nameof(TestChargePoint), "Connector " + connector.Id + " stopped charging...");
        //                                                     }
        //                                                 }));


        //            // ToDo: StopTransaction request might fail!
        //            var statusNotificationRequest  = new StatusNotificationRequest(Id,
        //                                                                           connector.Id,
        //                                                                           ChargePointStatus.Available,
        //                                                                           ChargePointErrorCodes.NoError);

        //            EnqueuedRequests.Add(new EnqueuedRequest("StatusNotification",
        //                                                 statusNotificationRequest,
        //                                                 statusNotificationRequest.ToJSON(),
        //                                                 Timestamp.Now,
        //                                                 EnqueuedRequest.EnqueuedStatus.New,
        //                                                 response => {
        //                                                     //if (response is WebSockets.WSResponseMessage wsResponseMessage &&
        //                                                     //    CS.StartTransactionResponse.TryParse(startTransactionRequest,
        //                                                     //                                         wsResponseMessage.Message,
        //                                                     //                                         out CS.StartTransactionResponse  startTransactionResponse,
        //                                                     //                                         out String                       ErrorResponse))
        //                                                     //{
        //                                                     //    connector.IdToken          = Request.IdTag;
        //                                                     //    connector.ChargingProfile  = Request.ChargingProfile;
        //                                                     //    connector.IdTagInfo        = startTransactionResponse.IdTagInfo;
        //                                                     //    connector.TransactionId    = startTransactionResponse.TransactionId;
        //                                                     //    DebugX.Log(nameof(TestChargePoint), "Connector " + startTransactionRequest.ConnectorId + " started charging...");
        //                                                     //}
        //                                                 }));


        //            response = new RemoteStopTransactionResponse(Request,
        //                                                         RemoteStartStopStatus.Accepted);

        //        }
        //        else
        //            response = new RemoteStopTransactionResponse(Request,
        //                                                         RemoteStartStopStatus.Rejected);


        //        #region Send OnRemoteStopTransactionResponse event

        //        try
        //        {

        //            var responseTimestamp = Timestamp.Now;

        //            OnRemoteStopTransactionResponse?.Invoke(responseTimestamp,
        //                                                    this,
        //                                                    connection,
        //                                                    Request,
        //                                                    response,
        //                                                    responseTimestamp - startTime);

        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnRemoteStopTransactionResponse));
        //        }

        //        #endregion

        //        return response;

        //    };

        //    #endregion

        //    #region OnSetChargingProfile

        //    CPServer.OnSetChargingProfile += async (LogTimestamp,
        //                                            Sender,
        //                                            connection,
        //                                            Request,
        //                                            CancellationToken) => {

        //        #region Send OnSetChargingProfileRequest event

        //        var startTime = Timestamp.Now;

        //        try
        //        {

        //            OnSetChargingProfileRequest?.Invoke(startTime,
        //                                                this,
        //                                                connection,
        //                                                Request);
        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnSetChargingProfileRequest));
        //        }

        //        #endregion


        //        await Task.Delay(10);


        //        SetChargingProfileResponse? response = null;

        //        if (Request.ChargingProfile is null)
        //        {

        //            response = new SetChargingProfileResponse(Request,
        //                                                      ChargingProfileStatus.Rejected);

        //        }
        //        else
        //        {

        //            DebugX.Log($"ChargeBox[{Id}] Incoming SetChargingProfile for '" + Request.ConnectorId + "'.");

        //            // ToDo: lock(connectors)

        //            if (Request.ConnectorId.ToString() == "0")
        //            {
        //                foreach (var conn in connectors.Values)
        //                {

        //                    if (!Request.ChargingProfile.TransactionId.HasValue)
        //                        conn.ChargingProfile = Request.ChargingProfile;

        //                    else if (conn.TransactionId == Request.ChargingProfile.TransactionId.Value)
        //                        conn.ChargingProfile = Request.ChargingProfile;

        //                }
        //            }
        //            else if (connectors.ContainsKey(Request.ConnectorId))
        //            {

        //                connectors[Request.ConnectorId].ChargingProfile = Request.ChargingProfile;

        //                response = new SetChargingProfileResponse(Request,
        //                                                          ChargingProfileStatus.Accepted);

        //            }
        //            else
        //                response = new SetChargingProfileResponse(Request,
        //                                                          ChargingProfileStatus.Rejected);

        //        }


        //        #region Send OnSetChargingProfileResponse event

        //        try
        //        {

        //            var responseTimestamp = Timestamp.Now;

        //            OnSetChargingProfileResponse?.Invoke(responseTimestamp,
        //                                                 this,
        //                                                 connection,
        //                                                 Request,
        //                                                 response,
        //                                                 responseTimestamp - startTime);

        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnSetChargingProfileResponse));
        //        }

        //        #endregion

        //        return response;

        //    };

        //    #endregion

        //    #region OnClearChargingProfile

        //    CPServer.OnClearChargingProfile += async (LogTimestamp,
        //                                              Sender,
        //                                              connection,
        //                                              Request,
        //                                              CancellationToken) => {

        //        #region Send OnClearChargingProfileRequest event

        //        var startTime = Timestamp.Now;

        //        try
        //        {

        //            OnClearChargingProfileRequest?.Invoke(startTime,
        //                                                  this,
        //                                                  connection,
        //                                                  Request);
        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnClearChargingProfileRequest));
        //        }

        //        #endregion


        //        ClearChargingProfileResponse? response = null;



        //        #region Send OnClearChargingProfileResponse event

        //        try
        //        {

        //            var responseTimestamp = Timestamp.Now;

        //            OnClearChargingProfileResponse?.Invoke(responseTimestamp,
        //                                                   this,
        //                                                   connection,
        //                                                   Request,
        //                                                   response,
        //                                                   responseTimestamp - startTime);

        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnClearChargingProfileResponse));
        //        }

        //        #endregion

        //        return response;

        //    };

        //    #endregion

        //    #region OnGetCompositeSchedule

        //    CPServer.OnGetCompositeSchedule += async (LogTimestamp,
        //                                              Sender,
        //                                              connection,
        //                                              Request,
        //                                              CancellationToken) => {

        //        #region Send OnGetCompositeScheduleRequest event

        //        var startTime = Timestamp.Now;

        //        try
        //        {

        //            OnGetCompositeScheduleRequest?.Invoke(startTime,
        //                                                  this,
        //                                                  connection,
        //                                                  Request);
        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnGetCompositeScheduleRequest));
        //        }

        //        #endregion


        //        GetCompositeScheduleResponse? response = null;



        //        #region Send OnGetCompositeScheduleResponse event

        //        try
        //        {

        //            var responseTimestamp = Timestamp.Now;

        //            OnGetCompositeScheduleResponse?.Invoke(responseTimestamp,
        //                                                   this,
        //                                                   connection,
        //                                                   Request,
        //                                                   response,
        //                                                   responseTimestamp - startTime);

        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnGetCompositeScheduleResponse));
        //        }

        //        #endregion

        //        return response;

        //    };

        //    #endregion

        //    #region OnUnlockConnector

        //    CPServer.OnUnlockConnector += async (LogTimestamp,
        //                                         Sender,
        //                                         connection,
        //                                         Request,
        //                                         CancellationToken) => {

        //        #region Send OnUnlockConnectorRequest event

        //        var startTime = Timestamp.Now;

        //        try
        //        {

        //            OnUnlockConnectorRequest?.Invoke(startTime,
        //                                             this,
        //                                             connection,
        //                                             Request);
        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnUnlockConnectorRequest));
        //        }

        //        #endregion


        //        await Task.Delay(10);


        //        UnlockConnectorResponse? response = null;


        //        DebugX.Log($"ChargeBox[{Id}] Incoming UnlockConnector for '" + Request.ConnectorId + "'.");

        //        // ToDo: lock(connectors)

        //        if (connectors.ContainsKey(Request.ConnectorId))
        //        {

        //            // What to do here?!

        //            response = new UnlockConnectorResponse(Request,
        //                                                   UnlockStatus.Unlocked);

        //        }
        //        else
        //            response = new UnlockConnectorResponse(Request,
        //                                                   UnlockStatus.UnlockFailed);


        //        #region Send OnUnlockConnectorResponse event

        //        try
        //        {

        //            var responseTimestamp = Timestamp.Now;

        //            OnUnlockConnectorResponse?.Invoke(responseTimestamp,
        //                                              this,
        //                                              connection,
        //                                              Request,
        //                                              response,
        //                                              responseTimestamp - startTime);

        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnUnlockConnectorResponse));
        //        }

        //        #endregion

        //        return response;

        //    };

        //    #endregion


        //    #region OnGetLocalListVersion

        //    CPServer.OnGetLocalListVersion += async (LogTimestamp,
        //                                             Sender,
        //                                             connection,
        //                                             Request,
        //                                             CancellationToken) => {

        //        #region Send OnGetLocalListVersionRequest event

        //        var startTime = Timestamp.Now;

        //        try
        //        {

        //            OnGetLocalListVersionRequest?.Invoke(startTime,
        //                                                 this,
        //                                                 connection,
        //                                                 Request);
        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnGetLocalListVersionRequest));
        //        }

        //        #endregion


        //        await Task.Delay(10);


        //        GetLocalListVersionResponse? response = null;



        //        DebugX.Log($"ChargeBox[{Id}] Incoming GetLocalListVersion request.");

        //        response = new GetLocalListVersionResponse(Request,
        //                                                   0);


        //        #region Send OnGetLocalListVersionResponse event

        //        try
        //        {

        //            var responseTimestamp = Timestamp.Now;

        //            OnGetLocalListVersionResponse?.Invoke(responseTimestamp,
        //                                                  this,
        //                                                  connection,
        //                                                  Request,
        //                                                  response,
        //                                                  responseTimestamp - startTime);

        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnGetLocalListVersionResponse));
        //        }

        //        #endregion

        //        return response;

        //    };

        //    #endregion

        //    #region OnSendLocalList

        //    CPServer.OnSendLocalList += async (LogTimestamp,
        //                                       Sender,
        //                                       connection,
        //                                       Request,
        //                                       CancellationToken) => {

        //        #region Send OnSendLocalListRequest event

        //        var startTime = Timestamp.Now;

        //        try
        //        {

        //            OnSendLocalListRequest?.Invoke(startTime,
        //                                           this,
        //                                           connection,
        //                                           Request);
        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnSendLocalListRequest));
        //        }

        //        #endregion


        //        await Task.Delay(10);


        //        SendLocalListResponse? response = null;


        //        DebugX.Log($"ChargeBox[{Id}] Incoming SendLocalList request: '" + Request.UpdateType + "' version '" + Request.ListVersion + "'.");

        //        response = new SendLocalListResponse(Request,
        //                                             UpdateStatus.NotSupported);


        //        #region Send OnSendLocalListResponse event

        //        try
        //        {

        //            var responseTimestamp = Timestamp.Now;

        //            OnSendLocalListResponse?.Invoke(responseTimestamp,
        //                                            this,
        //                                            connection,
        //                                            Request,
        //                                            response,
        //                                            responseTimestamp - startTime);

        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnSendLocalListResponse));
        //        }

        //        #endregion

        //        return response;

        //    };

        //    #endregion

        //    #region OnClearCache

        //    CPServer.OnClearCache += async (LogTimestamp,
        //                                    Sender,
        //                                    connection,
        //                                    Request,
        //                                    CancellationToken) => {

        //        #region Send OnClearCacheRequest event

        //        var startTime = Timestamp.Now;

        //        try
        //        {

        //            OnClearCacheRequest?.Invoke(startTime,
        //                                        this,
        //                                        connection,
        //                                        Request);
        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnClearCacheRequest));
        //        }

        //        #endregion


        //        await Task.Delay(10);


        //        ClearCacheResponse? response = null;


        //        DebugX.Log($"ChargeBox[{Id}] Incoming ClearCache request.");

        //        response = new ClearCacheResponse(Request,
        //                                          ClearCacheStatus.Rejected);


        //        #region Send OnClearCacheResponse event

        //        try
        //        {

        //            var responseTimestamp = Timestamp.Now;

        //            OnClearCacheResponse?.Invoke(responseTimestamp,
        //                                         this,
        //                                         connection,
        //                                         Request,
        //                                         response,
        //                                         responseTimestamp - startTime);

        //        }
        //        catch (Exception e)
        //        {
        //            DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnClearCacheResponse));
        //        }

        //        #endregion

        //        return response;

        //    };

        //    #endregion


        //    //ToDo: Add security extensions

        //    //ToDo: Add Binary Data Streams Extensions

        }

        #endregion




        public String? ClientCloseMessage => throw new NotImplementedException();

        public URL RemoteURL => throw new NotImplementedException();

        public HTTPHostname? VirtualHostname => throw new NotImplementedException();

     //   string? IHTTPClient.Description { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

        public RemoteTLSServerCertificateValidationHandler<IWebSocketClient>? RemoteCertificateValidator => throw new NotImplementedException();

        public X509Certificate? ClientCert => throw new NotImplementedException();

        public SslProtocols TLSProtocol => throw new NotImplementedException();

        public Boolean PreferIPv4 => throw new NotImplementedException();

        public String HTTPUserAgent => throw new NotImplementedException();

        public TimeSpan RequestTimeout { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

        public TransmissionRetryDelayDelegate TransmissionRetryDelay => throw new NotImplementedException();

        public UInt16 MaxNumberOfRetries => throw new NotImplementedException();

        public Boolean UseHTTPPipelining => throw new NotImplementedException();

        public HTTPClientLogger? HTTPLogger => throw new NotImplementedException();

     //   RemoteTLSServerCertificateValidationHandler<IHTTPClient>? IHTTPClient.RemoteCertificateValidator => throw new NotImplementedException();



        #region Charge Point -> Central System Messages

        //#region BootNotification                 (Request)

        ///// <summary>
        ///// Send a boot notification to the central system.
        ///// </summary>
        ///// <param name="Request">A BootNotification request.</param>
        //public async Task<CS.BootNotificationResponse> BootNotification(BootNotificationRequest Request)
        //{

        //    #region Send OnBootNotificationRequest event

        //    var startTime = Timestamp.Now;

        //    try
        //    {

        //        OnBootNotificationRequest?.Invoke(startTime,
        //                                          this,
        //                                          Request);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnBootNotificationRequest));
        //    }

        //    #endregion


        //    CS.BootNotificationResponse? response = null;

        //    if (CPClient is not null)
        //        response = await CPClient.BootNotification   (Request);

        //    if (response is not null)
        //    {
        //        switch (response.Status)
        //        {

        //            case RegistrationStatus.Accepted:
        //                this.CentralSystemTime      = response.CurrentTime;
        //                this.SendHeartbeatEvery     = response.HeartbeatInterval >= TimeSpan.FromSeconds(5) ? response.HeartbeatInterval : TimeSpan.FromSeconds(5);
        //                this.SendHeartbeatTimer.Change(this.SendHeartbeatEvery, this.SendHeartbeatEvery);
        //                this.DisableSendHeartbeats  = false;
        //                break;

        //            case RegistrationStatus.Pending:
        //                // Do not reconnect before: response.HeartbeatInterval
        //                break;

        //            case RegistrationStatus.Rejected:
        //                // Do not reconnect before: response.HeartbeatInterval
        //                break;

        //        }
        //    }

        //    response ??= new CS.BootNotificationResponse(Request,
        //                                                 Result.Server("Response is null!"));


        //    #region Send OnBootNotificationResponse event

        //    var endTime = Timestamp.Now;

        //    try
        //    {

        //        OnBootNotificationResponse?.Invoke(endTime,
        //                                           this,
        //                                           Request,
        //                                           response,
        //                                           endTime - startTime);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnBootNotificationResponse));
        //    }

        //    #endregion

        //    return response;

        //}

        //#endregion

        //#region Heartbeat                        (Request)

        ///// <summary>
        ///// Send a heartbeat to the central system.
        ///// </summary>
        ///// <param name="Request">A Heartbeat request.</param>
        //public async Task<CS.HeartbeatResponse> Heartbeat(HeartbeatRequest Request)
        //{

        //    #region Send OnHeartbeatRequest event

        //    var startTime = Timestamp.Now;

        //    try
        //    {

        //        OnHeartbeatRequest?.Invoke(startTime,
        //                                   this,
        //                                   Request);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnHeartbeatRequest));
        //    }

        //    #endregion


        //    CS.HeartbeatResponse? response = null;

        //    if (CPClient is not null)
        //        response = await CPClient.Heartbeat   (Request);

        //    if (response is not null)
        //    {
        //        this.CentralSystemTime = response.CurrentTime;
        //    }

        //    response ??= new CS.HeartbeatResponse(Request,
        //                                          Result.Server("Response is null!"));


        //    #region Send OnHeartbeatResponse event

        //    var endTime = Timestamp.Now;

        //    try
        //    {

        //        OnHeartbeatResponse?.Invoke(endTime,
        //                                    this,
        //                                    Request,
        //                                    response,
        //                                    endTime - startTime);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnHeartbeatResponse));
        //    }

        //    #endregion

        //    return response;

        //}

        //#endregion

        //#region DiagnosticsStatusNotification    (Request)

        ///// <summary>
        ///// Send a diagnostics status notification to the central system.
        ///// </summary>
        ///// <param name="Request">A DiagnosticsStatusNotification request.</param>
        //public async Task<CS.DiagnosticsStatusNotificationResponse> DiagnosticsStatusNotification(DiagnosticsStatusNotificationRequest Request)
        //{

        //    #region Send OnDiagnosticsStatusNotificationRequest event

        //    var startTime = Timestamp.Now;

        //    try
        //    {

        //        OnDiagnosticsStatusNotificationRequest?.Invoke(startTime,
        //                                                       this,
        //                                                       Request);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnDiagnosticsStatusNotificationRequest));
        //    }

        //    #endregion


        //    CS.DiagnosticsStatusNotificationResponse? response = null;

        //    if (CPClient is not null)
        //        response = await CPClient.DiagnosticsStatusNotification   (Request);

        //    response ??= new CS.DiagnosticsStatusNotificationResponse(Request,
        //                                                              Result.Server("Response is null!"));


        //    #region Send OnDiagnosticsStatusNotificationResponse event

        //    var endTime = Timestamp.Now;

        //    try
        //    {

        //        OnDiagnosticsStatusNotificationResponse?.Invoke(endTime,
        //                                                        this,
        //                                                        Request,
        //                                                        response,
        //                                                        endTime - startTime);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnDiagnosticsStatusNotificationResponse));
        //    }

        //    #endregion

        //    return response;

        //}

        //#endregion

        //#region FirmwareStatusNotification       (Request)

        ///// <summary>
        ///// Send a firmware status notification to the central system.
        ///// </summary>
        ///// <param name="Request">A FirmwareStatusNotification request.</param>
        //public async Task<CS.FirmwareStatusNotificationResponse> FirmwareStatusNotification(FirmwareStatusNotificationRequest Request)
        //{

        //    #region Send OnFirmwareStatusNotificationRequest event

        //    var startTime = Timestamp.Now;

        //    try
        //    {

        //        OnFirmwareStatusNotificationRequest?.Invoke(startTime,
        //                                                    this,
        //                                                    Request);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnFirmwareStatusNotificationRequest));
        //    }

        //    #endregion


        //    CS.FirmwareStatusNotificationResponse? response = null;

        //    if (CPClient is not null)
        //        response = await CPClient.FirmwareStatusNotification   (Request);

        //    response ??= new CS.FirmwareStatusNotificationResponse(Request,
        //                                                           Result.Server("Response is null!"));


        //    #region Send OnFirmwareStatusNotificationResponse event

        //    var endTime = Timestamp.Now;

        //    try
        //    {

        //        OnFirmwareStatusNotificationResponse?.Invoke(endTime,
        //                                                     this,
        //                                                     Request,
        //                                                     response,
        //                                                     endTime - startTime);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnFirmwareStatusNotificationResponse));
        //    }

        //    #endregion

        //    return response;

        //}

        //#endregion


        //#region Authorize                        (Request)

        ///// <summary>
        ///// Authorize the given (RFID) token.
        ///// </summary>
        ///// <param name="Request">An Authorize request.</param>
        //public async Task<CS.AuthorizeResponse> Authorize(AuthorizeRequest Request)
        //{

        //    #region Send OnAuthorizeRequest event

        //    var startTime = Timestamp.Now;

        //    try
        //    {

        //        OnAuthorizeRequest?.Invoke(startTime,
        //                                   this,
        //                                   Request);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnAuthorizeRequest));
        //    }

        //    #endregion


        //    CS.AuthorizeResponse? response = null;

        //    if (CPClient is not null)
        //        response = await CPClient.Authorize   (Request);

        //    response ??= new CS.AuthorizeResponse(Request,
        //                                          Result.Server("Response is null!"));


        //    #region Send OnAuthorizeResponse event

        //    var endTime = Timestamp.Now;

        //    try
        //    {

        //        OnAuthorizeResponse?.Invoke(endTime,
        //                                    this,
        //                                    Request,
        //                                    response,
        //                                    endTime - startTime);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnAuthorizeResponse));
        //    }

        //    #endregion

        //    return response;

        //}

        //#endregion

        //#region StartTransaction                 (Request)

        ///// <summary>
        ///// Send a notification about a started charging process at the given connector.
        ///// </summary>
        ///// <param name="Request">A StartTransaction request.</param>
        //public async Task<CS.StartTransactionResponse> StartTransaction(StartTransactionRequest Request)
        //{

        //    #region Send OnStartTransactionRequest event

        //    var startTime = Timestamp.Now;

        //    try
        //    {

        //        OnStartTransactionRequest?.Invoke(startTime,
        //                                          this,
        //                                          Request);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnStartTransactionRequest));
        //    }

        //    #endregion


        //    CS.StartTransactionResponse? response = null;

        //    if (CPClient is not null)
        //        response = await CPClient.StartTransaction   (Request);

        //    if (response is not null)
        //    {

        //        if (connectors.TryGetValue(Request.ConnectorId, out var connector))
        //        {

        //            connector.IsCharging     = true;
        //            connector.IdToken        = Request.IdTag;
        //            connector.IdTagInfo      = response.IdTagInfo;
        //            connector.TransactionId  = response.TransactionId;

        //            DebugX.Log(nameof(TestChargePoint), "Connector " + Request.ConnectorId + " started (local) charging with transaction identification " + response.TransactionId + "...");

        //        }
        //        else
        //            DebugX.Log(nameof(TestChargePoint), "Unkown connector " + Request.ConnectorId + "!");

        //    }

        //    response ??= new CS.StartTransactionResponse(Request,
        //                                                 OCPP.Result.Server("Response is null!"));


        //    #region Send OnStartTransactionResponse event

        //    var endTime = Timestamp.Now;

        //    try
        //    {

        //        OnStartTransactionResponse?.Invoke(endTime,
        //                                           this,
        //                                           Request,
        //                                           response,
        //                                           endTime - startTime);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnStartTransactionResponse));
        //    }

        //    #endregion

        //    return response;

        //}

        //#endregion

        //#region StatusNotification               (Request)

        ///// <summary>
        ///// Send a status notification for the given connector.
        ///// </summary>
        ///// <param name="Request">A StatusNotification request.</param>
        //public async Task<CS.StatusNotificationResponse> StatusNotification(StatusNotificationRequest Request)
        //{

        //    #region Send OnStatusNotificationRequest event

        //    var startTime = Timestamp.Now;

        //    try
        //    {

        //        OnStatusNotificationRequest?.Invoke(startTime,
        //                                            this,
        //                                            Request);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnStatusNotificationRequest));
        //    }

        //    #endregion


        //    CS.StatusNotificationResponse? response = null;

        //    if (CPClient is not null)
        //        response = await CPClient.StatusNotification   (Request);

        //    response ??= new CS.StatusNotificationResponse(Request,
        //                                                   Result.Server("Response is null!"));


        //    #region Send OnStatusNotificationResponse event

        //    var endTime = Timestamp.Now;

        //    try
        //    {

        //        OnStatusNotificationResponse?.Invoke(endTime,
        //                                             this,
        //                                             Request,
        //                                             response,
        //                                             endTime - startTime);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnStatusNotificationResponse));
        //    }

        //    #endregion

        //    return response;

        //}

        //#endregion

        //#region MeterValues                      (Request)

        ///// <summary>
        ///// Send meter values for the given connector.
        ///// </summary>
        ///// <param name="Request">A MeterValues request.</param>
        //public async Task<CS.MeterValuesResponse> MeterValues(MeterValuesRequest Request)
        //{

        //    #region Send OnMeterValuesRequest event

        //    var startTime = Timestamp.Now;

        //    try
        //    {

        //        OnMeterValuesRequest?.Invoke(startTime,
        //                                     this,
        //                                     Request);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnMeterValuesRequest));
        //    }

        //    #endregion


        //    CS.MeterValuesResponse? response = null;

        //    if (CPClient is not null)
        //        response = await CPClient.MeterValues   (Request);

        //    response ??= new CS.MeterValuesResponse(Request,
        //                                            Result.Server("Response is null!"));


        //    #region Send OnMeterValuesResponse event

        //    var endTime = Timestamp.Now;

        //    try
        //    {

        //        OnMeterValuesResponse?.Invoke(endTime,
        //                                      this,
        //                                      Request,
        //                                      response,
        //                                      endTime - startTime);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnMeterValuesResponse));
        //    }

        //    #endregion

        //    return response;

        //}

        //#endregion

        //#region StopTransaction                  (Request)

        ///// <summary>
        ///// Stop a charging process at the given connector.
        ///// </summary>
        ///// <param name="Request">A StopTransaction request.</param>
        //public async Task<CS.StopTransactionResponse> StopTransaction(StopTransactionRequest Request)
        //{

        //    #region Send OnStopTransactionRequest event

        //    var startTime = Timestamp.Now;

        //    try
        //    {

        //        OnStopTransactionRequest?.Invoke(startTime,
        //                                         this,
        //                                         Request);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnStopTransactionRequest));
        //    }

        //    #endregion


        //    CS.StopTransactionResponse? response = null;

        //    if (CPClient is not null)
        //        response = await CPClient.StopTransaction   (Request);

        //    response ??= new CS.StopTransactionResponse(Request,
        //                                                Result.Server("Response is null!"));


        //    #region Send OnStopTransactionResponse event

        //    var endTime = Timestamp.Now;

        //    try
        //    {

        //        OnStopTransactionResponse?.Invoke(endTime,
        //                                          this,
        //                                          Request,
        //                                          response,
        //                                          endTime - startTime);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnStopTransactionResponse));
        //    }

        //    #endregion

        //    return response;

        //}

        //#endregion


        //#region DataTransfer                     (Request)

        ///// <summary>
        ///// Send the given vendor-specific data to the central system.
        ///// </summary>
        ///// <param name="Request">A DataTransfer request.</param>
        //public async Task<CS.DataTransferResponse> DataTransfer(CP.DataTransferRequest Request)
        //{

        //    #region Send OnDataTransferRequest event

        //    var startTime = Timestamp.Now;

        //    try
        //    {

        //        OnDataTransferRequest?.Invoke(startTime,
        //                                      this,
        //                                      Request);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnDataTransferRequest));
        //    }

        //    #endregion


        //    CS.DataTransferResponse? response = null;

        //    if (CPClient is not null)
        //        response = await CPClient.DataTransfer(Request);

        //    response ??= new CS.DataTransferResponse(Request,
        //                                             Result.Server("Response is null!"));


        //    #region Send OnDataTransferResponse event

        //    var endTime = Timestamp.Now;

        //    try
        //    {

        //        OnDataTransferResponse?.Invoke(endTime,
        //                                       this,
        //                                       Request,
        //                                       response,
        //                                       endTime - startTime);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnDataTransferResponse));
        //    }

        //    #endregion

        //    return response;

        //}

        //#endregion


        //// Security Extensions

        //#region LogStatusNotification            (Request)

        ///// <summary>
        ///// Stop a charging process at the given connector.
        ///// </summary>
        ///// <param name="Request">A LogStatusNotification request.</param>
        //public async Task<CS.LogStatusNotificationResponse> LogStatusNotification(LogStatusNotificationRequest Request)
        //{

        //    #region Send OnLogStatusNotificationRequest event

        //    var startTime = Timestamp.Now;

        //    try
        //    {

        //        OnLogStatusNotificationRequest?.Invoke(startTime,
        //                                               this,
        //                                               Request);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnLogStatusNotificationRequest));
        //    }

        //    #endregion


        //    CS.LogStatusNotificationResponse? response = null;

        //    if (CPClient is not null)
        //        response = await CPClient.LogStatusNotification(Request);

        //    response ??= new CS.LogStatusNotificationResponse(Request,
        //                                                Result.Server("Response is null!"));


        //    #region Send OnLogStatusNotificationResponse event

        //    var endTime = Timestamp.Now;

        //    try
        //    {

        //        OnLogStatusNotificationResponse?.Invoke(endTime,
        //                                                this,
        //                                                Request,
        //                                                response,
        //                                                endTime - startTime);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnLogStatusNotificationResponse));
        //    }

        //    #endregion

        //    return response;

        //}

        //#endregion

        //#region SecurityEventNotification        (Request)

        ///// <summary>
        ///// Stop a charging process at the given connector.
        ///// </summary>
        ///// <param name="Request">A SendSecurityEventNotification request.</param>
        //public async Task<CS.SecurityEventNotificationResponse> SecurityEventNotification(SecurityEventNotificationRequest Request)
        //{

        //    #region Send OnSecurityEventNotificationRequest event

        //    var startTime = Timestamp.Now;

        //    try
        //    {

        //        OnSecurityEventNotificationRequest?.Invoke(startTime,
        //                                                   this,
        //                                                   Request);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnSecurityEventNotificationRequest));
        //    }

        //    #endregion


        //    CS.SecurityEventNotificationResponse? response = null;

        //    if (CPClient is not null)
        //        response = await CPClient.SecurityEventNotification(Request);

        //    response ??= new CS.SecurityEventNotificationResponse(Request,
        //                                                          Result.Server("Response is null!"));


        //    #region Send OnSecurityEventNotificationResponse event

        //    var endTime = Timestamp.Now;

        //    try
        //    {

        //        OnSecurityEventNotificationResponse?.Invoke(endTime,
        //                                                    this,
        //                                                    Request,
        //                                                    response,
        //                                                    endTime - startTime);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnSecurityEventNotificationResponse));
        //    }

        //    #endregion

        //    return response;

        //}

        //#endregion

        //#region SignCertificate                  (Request)

        ///// <summary>
        ///// Stop a charging process at the given connector.
        ///// </summary>
        ///// <param name="Request">A SignCertificate request.</param>
        //public async Task<CS.SignCertificateResponse> SignCertificate(SignCertificateRequest Request)
        //{

        //    #region Send OnSignCertificateRequest event

        //    var startTime = Timestamp.Now;

        //    try
        //    {

        //        OnSignCertificateRequest?.Invoke(startTime,
        //                                         this,
        //                                         Request);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnSignCertificateRequest));
        //    }

        //    #endregion


        //    CS.SignCertificateResponse? response = null;

        //    if (CPClient is not null)
        //        response = await CPClient.SignCertificate(Request);

        //    response ??= new CS.SignCertificateResponse(Request,
        //                                                Result.Server("Response is null!"));


        //    #region Send OnSignCertificateResponse event

        //    var endTime = Timestamp.Now;

        //    try
        //    {

        //        OnSignCertificateResponse?.Invoke(endTime,
        //                                          this,
        //                                          Request,
        //                                          response,
        //                                          endTime - startTime);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnSignCertificateResponse));
        //    }

        //    #endregion

        //    return response;

        //}

        //#endregion

        //#region SignedFirmwareStatusNotification (Request)

        ///// <summary>
        ///// Stop a charging process at the given connector.
        ///// </summary>
        ///// <param name="Request">A SignedFirmwareStatusNotification request.</param>
        //public async Task<CS.SignedFirmwareStatusNotificationResponse> SignedFirmwareStatusNotification(SignedFirmwareStatusNotificationRequest Request)
        //{

        //    #region Send OnSignedFirmwareStatusNotificationRequest event

        //    var startTime = Timestamp.Now;

        //    try
        //    {

        //        OnSignedFirmwareStatusNotificationRequest?.Invoke(startTime,
        //                                                          this,
        //                                                          Request);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnSignedFirmwareStatusNotificationRequest));
        //    }

        //    #endregion


        //    CS.SignedFirmwareStatusNotificationResponse? response = null;

        //    if (CPClient is not null)
        //        response = await CPClient.SignedFirmwareStatusNotification(Request);

        //    response ??= new CS.SignedFirmwareStatusNotificationResponse(Request,
        //                                                                 Result.Server("Response is null!"));


        //    #region Send OnSignedFirmwareStatusNotificationResponse event

        //    var endTime = Timestamp.Now;

        //    try
        //    {

        //        OnSignedFirmwareStatusNotificationResponse?.Invoke(endTime,
        //                                                           this,
        //                                                           Request,
        //                                                           response,
        //                                                           endTime - startTime);

        //    }
        //    catch (Exception e)
        //    {
        //        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnSignedFirmwareStatusNotificationResponse));
        //    }

        //    #endregion

        //    return response;

        //}

        //#endregion


        //// Binary Data Streams Extensions

        //#region BinaryDataTransfer               (Request)

        /////// <summary>
        /////// Send the given vendor-specific binary data to the central system.
        /////// </summary>
        /////// <param name="Request">A BinaryDataTransfer request.</param>
        ////public async Task<BinaryDataTransferResponse>
        ////    BinaryDataTransfer(BinaryDataTransferRequest Request)

        ////{

        ////    #region Send OnBinaryDataTransferRequest event

        ////    var startTime = Timestamp.Now;

        ////    try
        ////    {

        ////        OnBinaryDataTransferRequestSent?.Invoke(startTime,
        ////                                            this,
        ////                                            Request);

        ////    }
        ////    catch (Exception e)
        ////    {
        ////        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnBinaryDataTransferRequestSent));
        ////    }

        ////    #endregion


        ////    var response = CPClient is not null

        ////                       ? SignaturePolicy.SignRequestMessage(
        ////                             Request,
        ////                             Request.ToBinary(
        ////                                 CustomBinaryDataTransferRequestSerializer,
        ////                                 CustomBinarySignatureSerializer,
        ////                                 IncludeSignatures: false
        ////                             ),
        ////                             out var errorResponse
        ////                         )

        ////                             ? await CPClient.BinaryDataTransfer(Request)

        ////                             : new BinaryDataTransferResponse(
        ////                                   Request,
        ////                                   Result.SignatureError(errorResponse)
        ////                               )

        ////                       : new BinaryDataTransferResponse(
        ////                             Request,
        ////                             Result.UnknownOrUnreachable(Request.DestinationId)
        ////                         );

        ////    SignaturePolicy.VerifyResponseMessage(
        ////        response,
        ////        response.ToBinary(
        ////            CustomBinaryDataTransferResponseSerializer,
        ////            null, //CustomStatusInfoSerializer,
        ////            CustomBinarySignatureSerializer,
        ////            IncludeSignatures: false
        ////        ),
        ////        out errorResponse
        ////    );


        ////    #region Send OnBinaryDataTransferResponse event

        ////    var endTime = Timestamp.Now;

        ////    try
        ////    {

        ////        OnBinaryDataTransferResponseReceived?.Invoke(endTime,
        ////                                             this,
        ////                                             Request,
        ////                                             response,
        ////                                             endTime - startTime);

        ////    }
        ////    catch (Exception e)
        ////    {
        ////        DebugX.Log(e, nameof(TestChargePoint) + "." + nameof(OnBinaryDataTransferResponseReceived));
        ////    }

        ////    #endregion

        ////    return response;

        ////}

        //#endregion

        #endregion


        #region Dispose()

        public void Dispose()
        {
            
        }

        #endregion


    }

}
