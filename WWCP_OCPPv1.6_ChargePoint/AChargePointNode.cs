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

using System.Net.Security;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.DNS;
using org.GraphDefined.Vanaheimr.Hermod.Mail;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.SMTP;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.WebSockets;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv1_6.NetworkingNode;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;
using System.Security.Cryptography.X509Certificates;
using System.Security.Authentication;
using org.GraphDefined.Vanaheimr.Hermod.Logging;

using cloud.charging.open.protocols.OCPPv1_6.CS;
using Microsoft.Extensions.Logging;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.CP
{

    /// <summary>
    /// An abstract Charge Point node.
    /// </summary>
    public abstract partial class AChargePointNode : AOCPPNetworkingNode,
                                             IChargePointNode,
                                             IConfigurationKeysNode
    {

        #region Data

        //protected readonly ConcurrentDictionary<EVSE_Id,               ChargingStationEVSE> evses             = [];
        //protected readonly ConcurrentDictionary<DisplayMessage_Id,     MessageInfo>         displayMessages   = [];
        //protected readonly ConcurrentDictionary<Reservation_Id,        Reservation_Id>      reservations      = [];
        //protected readonly ConcurrentDictionary<Transaction_Id,        Transaction>         transactions      = [];
        //protected readonly ConcurrentDictionary<Transaction_Id,        Decimal>             totalCosts        = [];
        //protected readonly ConcurrentDictionary<InstallCertificateUse, Certificate>         certificates      = [];

        private   readonly Dictionary<Connector_Id, ChargePointConnector>   connectors      = [];

        // The names of configuration keys are case-insensitive.
        protected readonly ConcurrentDictionary<String, ConfigurationData>  Configuration   = new (StringComparer.OrdinalIgnoreCase);

        private readonly TLSOfTheCSMS  tlsOfTheCentralSystem;

        #endregion

        #region Properties

        /// <summary>
        /// Where the root certificates a central system installs, lists and
        /// deletes are kept: in memory, and by a source of their own for the
        /// types one was added for (<see cref="OCPP.CertificateSources.Add"/>).
        /// </summary>
        public OCPP.CertificateSources  CertificateSources    { get; } = new();

        /// <summary>
        /// The charge point vendor identification.
        /// </summary>
        [Mandatory]
        public String         ChargePointVendor         { get; } = "";

        /// <summary>
        /// The charge point model identification.
        /// </summary>
        [Mandatory]
        public String         ChargePointModel          { get; } = "";

        /// <summary>
        /// The serial number of the charge point.
        /// </summary>
        [Optional]
        public String?        ChargePointSerialNumber   { get; }

        /// <summary>
        /// The serial number of the charge box.
        /// </summary>
        [Optional]
        public String?        ChargeBoxSerialNumber     { get; }

        /// <summary>
        /// The firmware version of the charge point.
        /// </summary>
        [Optional]
        public String?        FirmwareVersion           { get; }

        /// <summary>
        /// The ICCID of the charge point's SIM card.
        /// </summary>
        [Optional]
        public String?        Iccid                     { get; }

        /// <summary>
        /// The IMSI of the charge point’s SIM card.
        /// </summary>
        [Optional]
        public String?        IMSI                      { get; }

        /// <summary>
        /// An optional uplink energy meter of the charge point.
        /// </summary>
        [Optional]
        public IEnergyMeter?  UplinkEnergyMeter         { get; }



        public IEnumerable<ChargePointConnector>  Connectors
            => connectors.Values;


        /// <summary>
        /// The time at the CSMS.
        /// </summary>
        public DateTimeOffset?                    CSMSTime                    { get; private set; }

        /// <summary>
        /// What the central system answered the last BootNotification of this node with,
        /// or null while it answered none.
        /// </summary>
        public RegistrationStatus?                LastRegistrationStatus      { get; private set; }

        /// <summary>
        /// The central system answered a BootNotification of this node.
        /// </summary>
        internal event Action<RegistrationStatus, TimeSpan>?  OnRegistered;

        /// <summary>
        /// This node boots: what the central system said the last time counts no more, and there are
        /// no heartbeats until it says something again.
        /// </summary>
        internal void ForgetRegistration()
        {
            this.LastRegistrationStatus  = null;
            this.DisableSendHeartbeats   = true;
            this.SendHeartbeatsTimer.Change(Timeout.Infinite, Timeout.Infinite);
        }

        /// <summary>
        /// How often to send a heartbeat from now on, where this node sends any.
        /// </summary>
        internal void SetHeartbeatInterval(TimeSpan Interval)
        {

            this.SendHeartbeatsEvery = Interval;

            if (!this.DisableSendHeartbeats)
                this.SendHeartbeatsTimer.Change(Interval, Interval);

        }


        //public HTTPAPI?                 HTTPAPI                     { get; }

        //public WebAPI?                  WebAPI                      { get; }
        //public HTTPPath?                WebAPI_Path                 { get; }

        #endregion

        #region Custom JSON serializer delegates

        #region CSMS Request  Messages
        //public CustomJObjectSerializerDelegate<CSMS.ResetRequest>?                                   CustomResetRequestSerializer                                 { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.UpdateFirmwareRequest>?                          CustomUpdateFirmwareRequestSerializer                        { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.PublishFirmwareRequest>?                         CustomPublishFirmwareRequestSerializer                       { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.UnpublishFirmwareRequest>?                       CustomUnpublishFirmwareRequestSerializer                     { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.GetBaseReportRequest>?                           CustomGetBaseReportRequestSerializer                         { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.GetReportRequest>?                               CustomGetReportRequestSerializer                             { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.GetLogRequest>?                                  CustomGetLogRequestSerializer                                { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.SetVariablesRequest>?                            CustomSetVariablesRequestSerializer                          { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.GetVariablesRequest>?                            CustomGetVariablesRequestSerializer                          { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.SetMonitoringBaseRequest>?                       CustomSetMonitoringBaseRequestSerializer                     { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.GetMonitoringReportRequest>?                     CustomGetMonitoringReportRequestSerializer                   { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.SetMonitoringLevelRequest>?                      CustomSetMonitoringLevelRequestSerializer                    { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.SetVariableMonitoringRequest>?                   CustomSetVariableMonitoringRequestSerializer                 { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.ClearVariableMonitoringRequest>?                 CustomClearVariableMonitoringRequestSerializer               { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.SetNetworkProfileRequest>?                       CustomSetNetworkProfileRequestSerializer                     { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.ChangeAvailabilityRequest>?                      CustomChangeAvailabilityRequestSerializer                    { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.TriggerMessageRequest>?                          CustomTriggerMessageRequestSerializer                        { get; set; }
        //public CustomJObjectSerializerDelegate<     DataTransferRequest>?                            CustomIncomingDataTransferRequestSerializer                  { get; set; }

        //public CustomJObjectSerializerDelegate<CSMS.CertificateSignedRequest>?                       CustomCertificateSignedRequestSerializer                     { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.InstallCertificateRequest>?                      CustomInstallCertificateRequestSerializer                    { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.GetInstalledCertificateIdsRequest>?              CustomGetInstalledCertificateIdsRequestSerializer            { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.DeleteCertificateRequest>?                       CustomDeleteCertificateRequestSerializer                     { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.NotifyCRLRequest>?                               CustomNotifyCRLRequestSerializer                             { get; set; }

        //public CustomJObjectSerializerDelegate<CSMS.GetLocalListVersionRequest>?                     CustomGetLocalListVersionRequestSerializer                   { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.SendLocalListRequest>?                           CustomSendLocalListRequestSerializer                         { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.ClearCacheRequest>?                              CustomClearCacheRequestSerializer                            { get; set; }


        //public CustomJObjectSerializerDelegate<CSMS.QRCodeScannedRequest>?                           CustomQRCodeScannedRequestSerializer                         { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.ReserveNowRequest>?                              CustomReserveNowRequestSerializer                            { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.CancelReservationRequest>?                       CustomCancelReservationRequestSerializer                     { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.RequestStartTransactionRequest>?                 CustomRequestStartTransactionRequestSerializer               { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.RequestStopTransactionRequest>?                  CustomRequestStopTransactionRequestSerializer                { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.GetTransactionStatusRequest>?                    CustomGetTransactionStatusRequestSerializer                  { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.SetChargingProfileRequest>?                      CustomSetChargingProfileRequestSerializer                    { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.GetChargingProfilesRequest>?                     CustomGetChargingProfilesRequestSerializer                   { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.ClearChargingProfileRequest>?                    CustomClearChargingProfileRequestSerializer                  { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.GetCompositeScheduleRequest>?                    CustomGetCompositeScheduleRequestSerializer                  { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.UpdateDynamicScheduleRequest>?                   CustomUpdateDynamicScheduleRequestSerializer                 { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.NotifyAllowedEnergyTransferRequest>?             CustomNotifyAllowedEnergyTransferRequestSerializer           { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.UsePriorityChargingRequest>?                     CustomUsePriorityChargingRequestSerializer                   { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.UnlockConnectorRequest>?                         CustomUnlockConnectorRequestSerializer                       { get; set; }

        //public CustomJObjectSerializerDelegate<CSMS.AFRRSignalRequest>?                              CustomAFRRSignalRequestSerializer                            { get; set; }

        //public CustomJObjectSerializerDelegate<CSMS.SetDisplayMessageRequest>?                       CustomSetDisplayMessageRequestSerializer                     { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.GetDisplayMessagesRequest>?                      CustomGetDisplayMessagesRequestSerializer                    { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.ClearDisplayMessageRequest>?                     CustomClearDisplayMessageRequestSerializer                   { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.CostUpdatedRequest>?                             CustomCostUpdatedRequestSerializer                           { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.CustomerInformationRequest>?                     CustomCustomerInformationRequestSerializer                   { get; set; }


        //// Binary Data Streams Extensions
        //public CustomBinarySerializerDelegate <BinaryDataTransferRequest>?                           CustomIncomingBinaryDataTransferRequestSerializer            { get; set; }
        //public CustomJObjectSerializerDelegate<GetFileRequest>?                                      CustomGetFileRequestSerializer                               { get; set; }
        //public CustomBinarySerializerDelegate <SendFileRequest>?                                     CustomSendFileRequestSerializer                              { get; set; }
        //public CustomJObjectSerializerDelegate<DeleteFileRequest>?                                   CustomDeleteFileRequestSerializer                            { get; set; }
        //public CustomJObjectSerializerDelegate<ListDirectoryRequest>?                                CustomListDirectoryRequestSerializer                         { get; set; }


        //// E2E Security Extensions
        //public CustomJObjectSerializerDelegate<AddSignaturePolicyRequest>?                           CustomAddSignaturePolicyRequestSerializer                    { get; set; }
        //public CustomJObjectSerializerDelegate<UpdateSignaturePolicyRequest>?                        CustomUpdateSignaturePolicyRequestSerializer                 { get; set; }
        //public CustomJObjectSerializerDelegate<DeleteSignaturePolicyRequest>?                        CustomDeleteSignaturePolicyRequestSerializer                 { get; set; }
        //public CustomJObjectSerializerDelegate<AddUserRoleRequest>?                                  CustomAddUserRoleRequestSerializer                           { get; set; }
        //public CustomJObjectSerializerDelegate<UpdateUserRoleRequest>?                               CustomUpdateUserRoleRequestSerializer                        { get; set; }
        //public CustomJObjectSerializerDelegate<DeleteUserRoleRequest>?                               CustomDeleteUserRoleRequestSerializer                        { get; set; }


        //// E2E Charging Tariffs Extensions
        //public CustomJObjectSerializerDelegate<CSMS.SetDefaultChargingTariffRequest>?                CustomSetDefaultChargingTariffRequestSerializer              { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.GetDefaultChargingTariffRequest>?                CustomGetDefaultChargingTariffRequestSerializer              { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.RemoveDefaultChargingTariffRequest>?             CustomRemoveDefaultChargingTariffRequestSerializer           { get; set; }

        #endregion

        #region CSMS Response Messages
        //public CustomJObjectSerializerDelegate<CSMS.BootNotificationResponse>?                       CustomBootNotificationResponseSerializer                     { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.FirmwareStatusNotificationResponse>?             CustomFirmwareStatusNotificationResponseSerializer           { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.PublishFirmwareStatusNotificationResponse>?      CustomPublishFirmwareStatusNotificationResponseSerializer    { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.HeartbeatResponse>?                              CustomHeartbeatResponseSerializer                            { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.NotifyEventResponse>?                            CustomNotifyEventResponseSerializer                          { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.SecurityEventNotificationResponse>?              CustomSecurityEventNotificationResponseSerializer            { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.NotifyReportResponse>?                           CustomNotifyReportResponseSerializer                         { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.NotifyMonitoringReportResponse>?                 CustomNotifyMonitoringReportResponseSerializer               { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.LogStatusNotificationResponse>?                  CustomLogStatusNotificationResponseSerializer                { get; set; }
        //public CustomJObjectSerializerDelegate<     DataTransferResponse>?                           CustomDataTransferResponseSerializer                         { get; set; }

        //public CustomJObjectSerializerDelegate<CSMS.SignCertificateResponse>?                        CustomSignCertificateResponseSerializer                      { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.Get15118EVCertificateResponse>?                  CustomGet15118EVCertificateResponseSerializer                { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.GetCertificateStatusResponse>?                   CustomGetCertificateStatusResponseSerializer                 { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.GetCRLResponse>?                                 CustomGetCRLResponseSerializer                               { get; set; }

        //public CustomJObjectSerializerDelegate<CSMS.ReservationStatusUpdateResponse>?                CustomReservationStatusUpdateResponseSerializer              { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.AuthorizeResponse>?                              CustomAuthorizeResponseSerializer                            { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.NotifyEVChargingNeedsResponse>?                  CustomNotifyEVChargingNeedsResponseSerializer                { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.TransactionEventResponse>?                       CustomTransactionEventResponseSerializer                     { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.StatusNotificationResponse>?                     CustomStatusNotificationResponseSerializer                   { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.MeterValuesResponse>?                            CustomMeterValuesResponseSerializer                          { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.NotifyChargingLimitResponse>?                    CustomNotifyChargingLimitResponseSerializer                  { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.ClearedChargingLimitResponse>?                   CustomClearedChargingLimitResponseSerializer                 { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.ReportChargingProfilesResponse>?                 CustomReportChargingProfilesResponseSerializer               { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.NotifyEVChargingScheduleResponse>?               CustomNotifyEVChargingScheduleResponseSerializer             { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.NotifyPriorityChargingResponse>?                 CustomNotifyPriorityChargingResponseSerializer               { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.NotifySettlementResponse>?                       CustomNotifySettlementResponseSerializer                     { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.PullDynamicScheduleUpdateResponse>?              CustomPullDynamicScheduleUpdateResponseSerializer            { get; set; }

        //public CustomJObjectSerializerDelegate<CSMS.NotifyDisplayMessagesResponse>?                  CustomNotifyDisplayMessagesResponseSerializer                { get; set; }
        //public CustomJObjectSerializerDelegate<CSMS.NotifyCustomerInformationResponse>?              CustomNotifyCustomerInformationResponseSerializer            { get; set; }


        //// Binary Data Streams Extensions
        //public CustomBinarySerializerDelegate <BinaryDataTransferResponse>?                          CustomBinaryDataTransferResponseSerializer                   { get; set; }

        #endregion


        #region Charging Station Request  Messages
        //public CustomJObjectSerializerDelegate<BootNotificationRequest>?                             CustomBootNotificationRequestSerializer                      { get; set; }
        //public CustomJObjectSerializerDelegate<FirmwareStatusNotificationRequest>?                   CustomFirmwareStatusNotificationRequestSerializer            { get; set; }
        //public CustomJObjectSerializerDelegate<PublishFirmwareStatusNotificationRequest>?            CustomPublishFirmwareStatusNotificationRequestSerializer     { get; set; }
        //public CustomJObjectSerializerDelegate<HeartbeatRequest>?                                    CustomHeartbeatRequestSerializer                             { get; set; }
        //public CustomJObjectSerializerDelegate<NotifyEventRequest>?                                  CustomNotifyEventRequestSerializer                           { get; set; }
        //public CustomJObjectSerializerDelegate<SecurityEventNotificationRequest>?                    CustomSecurityEventNotificationRequestSerializer             { get; set; }
        //public CustomJObjectSerializerDelegate<NotifyReportRequest>?                                 CustomNotifyReportRequestSerializer                          { get; set; }
        //public CustomJObjectSerializerDelegate<NotifyMonitoringReportRequest>?                       CustomNotifyMonitoringReportRequestSerializer                { get; set; }
        //public CustomJObjectSerializerDelegate<LogStatusNotificationRequest>?                        CustomLogStatusNotificationRequestSerializer                 { get; set; }
        //public CustomJObjectSerializerDelegate<DataTransferRequest>?                                 CustomDataTransferRequestSerializer                          { get; set; }

        //public CustomJObjectSerializerDelegate<SignCertificateRequest>?                              CustomSignCertificateRequestSerializer                       { get; set; }
        //public CustomJObjectSerializerDelegate<Get15118EVCertificateRequest>?                        CustomGet15118EVCertificateRequestSerializer                 { get; set; }
        //public CustomJObjectSerializerDelegate<GetCertificateStatusRequest>?                         CustomGetCertificateStatusRequestSerializer                  { get; set; }
        //public CustomJObjectSerializerDelegate<GetCRLRequest>?                                       CustomGetCRLRequestSerializer                                { get; set; }

        //public CustomJObjectSerializerDelegate<ReservationStatusUpdateRequest>?                      CustomReservationStatusUpdateRequestSerializer               { get; set; }
        //public CustomJObjectSerializerDelegate<AuthorizeRequest>?                                    CustomAuthorizeRequestSerializer                             { get; set; }
        //public CustomJObjectSerializerDelegate<NotifyEVChargingNeedsRequest>?                        CustomNotifyEVChargingNeedsRequestSerializer                 { get; set; }
        //public CustomJObjectSerializerDelegate<TransactionEventRequest>?                             CustomTransactionEventRequestSerializer                      { get; set; }
        //public CustomJObjectSerializerDelegate<StatusNotificationRequest>?                           CustomStatusNotificationRequestSerializer                    { get; set; }
        //public CustomJObjectSerializerDelegate<MeterValuesRequest>?                                  CustomMeterValuesRequestSerializer                           { get; set; }
        //public CustomJObjectSerializerDelegate<NotifyChargingLimitRequest>?                          CustomNotifyChargingLimitRequestSerializer                   { get; set; }
        //public CustomJObjectSerializerDelegate<ClearedChargingLimitRequest>?                         CustomClearedChargingLimitRequestSerializer                  { get; set; }
        //public CustomJObjectSerializerDelegate<ReportChargingProfilesRequest>?                       CustomReportChargingProfilesRequestSerializer                { get; set; }
        //public CustomJObjectSerializerDelegate<NotifyEVChargingScheduleRequest>?                     CustomNotifyEVChargingScheduleRequestSerializer              { get; set; }
        //public CustomJObjectSerializerDelegate<NotifyPriorityChargingRequest>?                       CustomNotifyPriorityChargingRequestSerializer                { get; set; }
        //public CustomJObjectSerializerDelegate<NotifySettlementRequest>?                             CustomNotifySettlementRequestSerializer                      { get; set; }
        //public CustomJObjectSerializerDelegate<PullDynamicScheduleUpdateRequest>?                    CustomPullDynamicScheduleUpdateRequestSerializer             { get; set; }

        //public CustomJObjectSerializerDelegate<NotifyDisplayMessagesRequest>?                        CustomNotifyDisplayMessagesRequestSerializer                 { get; set; }
        //public CustomJObjectSerializerDelegate<NotifyCustomerInformationRequest>?                    CustomNotifyCustomerInformationRequestSerializer             { get; set; }


        //// Binary Data Streams Extensions
        //public CustomBinarySerializerDelegate <BinaryDataTransferRequest>?                           CustomBinaryDataTransferRequestSerializer                    { get; set; }

        #endregion

        #region Charging Station Response Messages
        //public CustomJObjectSerializerDelegate<ResetResponse>?                                       CustomResetResponseSerializer                                { get; set; }
        //public CustomJObjectSerializerDelegate<UpdateFirmwareResponse>?                              CustomUpdateFirmwareResponseSerializer                       { get; set; }
        //public CustomJObjectSerializerDelegate<PublishFirmwareResponse>?                             CustomPublishFirmwareResponseSerializer                      { get; set; }
        //public CustomJObjectSerializerDelegate<UnpublishFirmwareResponse>?                           CustomUnpublishFirmwareResponseSerializer                    { get; set; }
        //public CustomJObjectSerializerDelegate<GetBaseReportResponse>?                               CustomGetBaseReportResponseSerializer                        { get; set; }
        //public CustomJObjectSerializerDelegate<GetReportResponse>?                                   CustomGetReportResponseSerializer                            { get; set; }
        //public CustomJObjectSerializerDelegate<GetLogResponse>?                                      CustomGetLogResponseSerializer                               { get; set; }
        //public CustomJObjectSerializerDelegate<SetVariablesResponse>?                                CustomSetVariablesResponseSerializer                         { get; set; }
        //public CustomJObjectSerializerDelegate<GetVariablesResponse>?                                CustomGetVariablesResponseSerializer                         { get; set; }
        //public CustomJObjectSerializerDelegate<SetMonitoringBaseResponse>?                           CustomSetMonitoringBaseResponseSerializer                    { get; set; }
        //public CustomJObjectSerializerDelegate<GetMonitoringReportResponse>?                         CustomGetMonitoringReportResponseSerializer                  { get; set; }
        //public CustomJObjectSerializerDelegate<SetMonitoringLevelResponse>?                          CustomSetMonitoringLevelResponseSerializer                   { get; set; }
        //public CustomJObjectSerializerDelegate<SetVariableMonitoringResponse>?                       CustomSetVariableMonitoringResponseSerializer                { get; set; }
        //public CustomJObjectSerializerDelegate<ClearVariableMonitoringResponse>?                     CustomClearVariableMonitoringResponseSerializer              { get; set; }
        //public CustomJObjectSerializerDelegate<SetNetworkProfileResponse>?                           CustomSetNetworkProfileResponseSerializer                    { get; set; }
        //public CustomJObjectSerializerDelegate<ChangeAvailabilityResponse>?                          CustomChangeAvailabilityResponseSerializer                   { get; set; }
        //public CustomJObjectSerializerDelegate<TriggerMessageResponse>?                              CustomTriggerMessageResponseSerializer                       { get; set; }
        //public CustomJObjectSerializerDelegate<DataTransferResponse>?                                CustomIncomingDataTransferResponseSerializer                 { get; set; }

        //public CustomJObjectSerializerDelegate<CertificateSignedResponse>?                           CustomCertificateSignedResponseSerializer                    { get; set; }
        //public CustomJObjectSerializerDelegate<InstallCertificateResponse>?                          CustomInstallCertificateResponseSerializer                   { get; set; }
        //public CustomJObjectSerializerDelegate<GetInstalledCertificateIdsResponse>?                  CustomGetInstalledCertificateIdsResponseSerializer           { get; set; }
        //public CustomJObjectSerializerDelegate<DeleteCertificateResponse>?                           CustomDeleteCertificateResponseSerializer                    { get; set; }
        //public CustomJObjectSerializerDelegate<NotifyCRLResponse>?                                   CustomNotifyCRLResponseSerializer                            { get; set; }

        //public CustomJObjectSerializerDelegate<GetLocalListVersionResponse>?                         CustomGetLocalListVersionResponseSerializer                  { get; set; }
        //public CustomJObjectSerializerDelegate<SendLocalListResponse>?                               CustomSendLocalListResponseSerializer                        { get; set; }
        //public CustomJObjectSerializerDelegate<ClearCacheResponse>?                                  CustomClearCacheResponseSerializer                           { get; set; }


        //public CustomJObjectSerializerDelegate<QRCodeScannedResponse>?                               CustomQRCodeScannedResponseSerializer                        { get; set; }
        //public CustomJObjectSerializerDelegate<ReserveNowResponse>?                                  CustomReserveNowResponseSerializer                           { get; set; }
        //public CustomJObjectSerializerDelegate<CancelReservationResponse>?                           CustomCancelReservationResponseSerializer                    { get; set; }
        //public CustomJObjectSerializerDelegate<RequestStartTransactionResponse>?                     CustomRequestStartTransactionResponseSerializer              { get; set; }
        //public CustomJObjectSerializerDelegate<RequestStopTransactionResponse>?                      CustomRequestStopTransactionResponseSerializer               { get; set; }
        //public CustomJObjectSerializerDelegate<GetTransactionStatusResponse>?                        CustomGetTransactionStatusResponseSerializer                 { get; set; }
        //public CustomJObjectSerializerDelegate<SetChargingProfileResponse>?                          CustomSetChargingProfileResponseSerializer                   { get; set; }
        //public CustomJObjectSerializerDelegate<GetChargingProfilesResponse>?                         CustomGetChargingProfilesResponseSerializer                  { get; set; }
        //public CustomJObjectSerializerDelegate<ClearChargingProfileResponse>?                        CustomClearChargingProfileResponseSerializer                 { get; set; }
        //public CustomJObjectSerializerDelegate<GetCompositeScheduleResponse>?                        CustomGetCompositeScheduleResponseSerializer                 { get; set; }
        //public CustomJObjectSerializerDelegate<UpdateDynamicScheduleResponse>?                       CustomUpdateDynamicScheduleResponseSerializer                { get; set; }
        //public CustomJObjectSerializerDelegate<NotifyAllowedEnergyTransferResponse>?                 CustomNotifyAllowedEnergyTransferResponseSerializer          { get; set; }
        //public CustomJObjectSerializerDelegate<UsePriorityChargingResponse>?                         CustomUsePriorityChargingResponseSerializer                  { get; set; }
        //public CustomJObjectSerializerDelegate<UnlockConnectorResponse>?                             CustomUnlockConnectorResponseSerializer                      { get; set; }

        //public CustomJObjectSerializerDelegate<AFRRSignalResponse>?                                  CustomAFRRSignalResponseSerializer                           { get; set; }

        //public CustomJObjectSerializerDelegate<SetDisplayMessageResponse>?                           CustomSetDisplayMessageResponseSerializer                    { get; set; }
        //public CustomJObjectSerializerDelegate<GetDisplayMessagesResponse>?                          CustomGetDisplayMessagesResponseSerializer                   { get; set; }
        //public CustomJObjectSerializerDelegate<ClearDisplayMessageResponse>?                         CustomClearDisplayMessageResponseSerializer                  { get; set; }
        //public CustomJObjectSerializerDelegate<CostUpdatedResponse>?                                 CustomCostUpdatedResponseSerializer                          { get; set; }
        //public CustomJObjectSerializerDelegate<CustomerInformationResponse>?                         CustomCustomerInformationResponseSerializer                  { get; set; }


        //// Binary Data Streams Extensions
        //public CustomBinarySerializerDelegate <BinaryDataTransferResponse>?                          CustomIncomingBinaryDataTransferResponseSerializer           { get; set; }
        //public CustomBinarySerializerDelegate <GetFileResponse>?                                     CustomGetFileResponseSerializer                              { get; set; }
        //public CustomJObjectSerializerDelegate<SendFileResponse>?                                    CustomSendFileResponseSerializer                             { get; set; }
        //public CustomJObjectSerializerDelegate<DeleteFileResponse>?                                  CustomDeleteFileResponseSerializer                           { get; set; }
        //public CustomJObjectSerializerDelegate<ListDirectoryResponse>?                               CustomListDirectoryResponseSerializer                        { get; set; }


        //// E2E Security Extensions
        //public CustomJObjectSerializerDelegate<AddSignaturePolicyResponse>?                          CustomAddSignaturePolicyResponseSerializer                   { get; set; }
        //public CustomJObjectSerializerDelegate<UpdateSignaturePolicyResponse>?                       CustomUpdateSignaturePolicyResponseSerializer                { get; set; }
        //public CustomJObjectSerializerDelegate<DeleteSignaturePolicyResponse>?                       CustomDeleteSignaturePolicyResponseSerializer                { get; set; }
        //public CustomJObjectSerializerDelegate<AddUserRoleResponse>?                                 CustomAddUserRoleResponseSerializer                          { get; set; }
        //public CustomJObjectSerializerDelegate<UpdateUserRoleResponse>?                              CustomUpdateUserRoleResponseSerializer                       { get; set; }
        //public CustomJObjectSerializerDelegate<DeleteUserRoleResponse>?                              CustomDeleteUserRoleResponseSerializer                       { get; set; }


        //// E2E Charging Tariff Extensions
        //public CustomJObjectSerializerDelegate<SetDefaultChargingTariffResponse>?                    CustomSetDefaultChargingTariffResponseSerializer             { get; set; }
        //public CustomJObjectSerializerDelegate<GetDefaultChargingTariffResponse>?                    CustomGetDefaultChargingTariffResponseSerializer             { get; set; }
        //public CustomJObjectSerializerDelegate<RemoveDefaultChargingTariffResponse>?                 CustomRemoveDefaultChargingTariffResponseSerializer          { get; set; }

        #endregion


        #region Data Structures

        //public CustomJObjectSerializerDelegate<StatusInfo>?                                          CustomStatusInfoSerializer                                   { get; set; }
        //public CustomJObjectSerializerDelegate<EVSEStatusInfo<SetDefaultChargingTariffStatus>>?      CustomEVSEStatusInfoSerializer                               { get; set; }
        //public CustomJObjectSerializerDelegate<EVSEStatusInfo<RemoveDefaultChargingTariffStatus>>?   CustomEVSEStatusInfoSerializer2                              { get; set; }
        //public CustomJObjectSerializerDelegate<Signature>?                                           CustomSignatureSerializer                                    { get; set; }
        //public CustomJObjectSerializerDelegate<CustomData>?                                          CustomCustomDataSerializer                                   { get; set; }
        //public CustomJObjectSerializerDelegate<Firmware>?                                            CustomFirmwareSerializer                                     { get; set; }
        //public CustomJObjectSerializerDelegate<ComponentVariable>?                                   CustomComponentVariableSerializer                            { get; set; }
        //public CustomJObjectSerializerDelegate<Component>?                                           CustomComponentSerializer                                    { get; set; }
        //public CustomJObjectSerializerDelegate<EVSE>?                                                CustomEVSESerializer                                         { get; set; }
        //public CustomJObjectSerializerDelegate<Variable>?                                            CustomVariableSerializer                                     { get; set; }
        //public CustomJObjectSerializerDelegate<PeriodicEventStreamParameters>?                       CustomPeriodicEventStreamParametersSerializer                { get; set; }
        //public CustomJObjectSerializerDelegate<LogParameters>?                                       CustomLogParametersSerializer                                { get; set; }
        //public CustomJObjectSerializerDelegate<SetVariableData>?                                     CustomSetVariableDataSerializer                              { get; set; }
        //public CustomJObjectSerializerDelegate<GetVariableData>?                                     CustomGetVariableDataSerializer                              { get; set; }
        //public CustomJObjectSerializerDelegate<SetMonitoringData>?                                   CustomSetMonitoringDataSerializer                            { get; set; }
        //public CustomJObjectSerializerDelegate<NetworkConnectionProfile>?                            CustomNetworkConnectionProfileSerializer                     { get; set; }
        //public CustomJObjectSerializerDelegate<VPNConfiguration>?                                    CustomVPNConfigurationSerializer                             { get; set; }
        //public CustomJObjectSerializerDelegate<APNConfiguration>?                                    CustomAPNConfigurationSerializer                             { get; set; }
        //public CustomJObjectSerializerDelegate<CertificateHashData>?                                 CustomCertificateHashDataSerializer                          { get; set; }
        //public CustomJObjectSerializerDelegate<AuthorizationData>?                                   CustomAuthorizationDataSerializer                            { get; set; }
        //public CustomJObjectSerializerDelegate<IdToken>?                                             CustomIdTokenSerializer                                      { get; set; }
        //public CustomJObjectSerializerDelegate<AdditionalInfo>?                                      CustomAdditionalInfoSerializer                               { get; set; }
        //public CustomJObjectSerializerDelegate<IdTokenInfo>?                                         CustomIdTokenInfoSerializer                                  { get; set; }
        //public CustomJObjectSerializerDelegate<MessageContent>?                                      CustomMessageContentSerializer                               { get; set; }
        //public CustomJObjectSerializerDelegate<ChargingProfile>?                                     CustomChargingProfileSerializer                              { get; set; }
        //public CustomJObjectSerializerDelegate<LimitBeyondSoC>?                                      CustomLimitAtSoCSerializer                               { get; set; }
        //public CustomJObjectSerializerDelegate<ChargingSchedule>?                                    CustomChargingScheduleSerializer                             { get; set; }
        //public CustomJObjectSerializerDelegate<ChargingSchedulePeriod>?                              CustomChargingSchedulePeriodSerializer                       { get; set; }
        //public CustomJObjectSerializerDelegate<V2XFreqWattEntry>?                                    CustomV2XFreqWattEntrySerializer                             { get; set; }
        //public CustomJObjectSerializerDelegate<V2XSignalWattEntry>?                                  CustomV2XSignalWattEntrySerializer                           { get; set; }
        //public CustomJObjectSerializerDelegate<SalesTariff>?                                         CustomSalesTariffSerializer                                  { get; set; }
        //public CustomJObjectSerializerDelegate<SalesTariffEntry>?                                    CustomSalesTariffEntrySerializer                             { get; set; }
        //public CustomJObjectSerializerDelegate<RelativeTimeInterval>?                                CustomRelativeTimeIntervalSerializer                         { get; set; }
        //public CustomJObjectSerializerDelegate<ConsumptionCost>?                                     CustomConsumptionCostSerializer                              { get; set; }
        //public CustomJObjectSerializerDelegate<Cost>?                                                CustomCostSerializer                                         { get; set; }

        //public CustomJObjectSerializerDelegate<ISO15118_20.CommonMessages.AbsolutePriceSchedule>?    CustomAbsolutePriceScheduleSerializer                        { get; set; }
        //public CustomJObjectSerializerDelegate<ISO15118_20.CommonMessages.PriceRuleStack>?           CustomPriceRuleStackSerializer                               { get; set; }
        //public CustomJObjectSerializerDelegate<ISO15118_20.CommonMessages.PriceRule>?                CustomPriceRuleSerializer                                    { get; set; }
        //public CustomJObjectSerializerDelegate<ISO15118_20.CommonMessages.TaxRule>?                  CustomTaxRuleSerializer                                      { get; set; }
        //public CustomJObjectSerializerDelegate<ISO15118_20.CommonMessages.OverstayRuleList>?         CustomOverstayRuleListSerializer                             { get; set; }
        //public CustomJObjectSerializerDelegate<ISO15118_20.CommonMessages.OverstayRule>?             CustomOverstayRuleSerializer                                 { get; set; }
        //public CustomJObjectSerializerDelegate<ISO15118_20.CommonMessages.AdditionalService>?        CustomAdditionalServiceSerializer                            { get; set; }

        //public CustomJObjectSerializerDelegate<ISO15118_20.CommonMessages.PriceLevelSchedule>?       CustomPriceLevelScheduleSerializer                           { get; set; }
        //public CustomJObjectSerializerDelegate<ISO15118_20.CommonMessages.PriceLevelScheduleEntry>?  CustomPriceLevelScheduleEntrySerializer                      { get; set; }

        //public CustomJObjectSerializerDelegate<TransactionLimits>?                                   CustomTransactionLimitsSerializer                            { get; set; }

        //public CustomJObjectSerializerDelegate<ChargingProfileCriterion>?                            CustomChargingProfileCriterionSerializer                     { get; set; }
        //public CustomJObjectSerializerDelegate<ClearChargingProfile>?                                CustomClearChargingProfileSerializer                         { get; set; }
        //public CustomJObjectSerializerDelegate<MessageInfo>?                                         CustomMessageInfoSerializer                                  { get; set; }



        //public CustomJObjectSerializerDelegate<OCPPv2_1.ChargingStation>?                                     CustomChargingStationSerializer                              { get; set; }
        //public CustomJObjectSerializerDelegate<EventData>?                                           CustomEventDataSerializer                                    { get; set; }
        //public CustomJObjectSerializerDelegate<ReportData>?                                          CustomReportDataSerializer                                   { get; set; }
        //public CustomJObjectSerializerDelegate<VariableAttribute>?                                   CustomVariableAttributeSerializer                            { get; set; }
        //public CustomJObjectSerializerDelegate<VariableCharacteristics>?                             CustomVariableCharacteristicsSerializer                      { get; set; }
        //public CustomJObjectSerializerDelegate<MonitoringData>?                                      CustomMonitoringDataSerializer                               { get; set; }
        //public CustomJObjectSerializerDelegate<VariableMonitoring>?                                  CustomVariableMonitoringSerializer                           { get; set; }
        //public CustomJObjectSerializerDelegate<OCSPRequestData>?                                     CustomOCSPRequestDataSerializer                              { get; set; }

        //public CustomJObjectSerializerDelegate<ChargingNeeds>?                                       CustomChargingNeedsSerializer                                { get; set; }
        //public CustomJObjectSerializerDelegate<ACChargingParameters>?                                CustomACChargingParametersSerializer                         { get; set; }
        //public CustomJObjectSerializerDelegate<DCChargingParameters>?                                CustomDCChargingParametersSerializer                         { get; set; }
        //public CustomJObjectSerializerDelegate<V2XChargingParameters>?                               CustomV2XChargingParametersSerializer                        { get; set; }
        //public CustomJObjectSerializerDelegate<EVEnergyOffer>?                                       CustomEVEnergyOfferSerializer                                { get; set; }
        //public CustomJObjectSerializerDelegate<EVPowerSchedule>?                                     CustomEVPowerScheduleSerializer                              { get; set; }
        //public CustomJObjectSerializerDelegate<EVPowerScheduleEntry>?                                CustomEVPowerScheduleEntrySerializer                         { get; set; }
        //public CustomJObjectSerializerDelegate<EVAbsolutePriceSchedule>?                             CustomEVAbsolutePriceScheduleSerializer                      { get; set; }
        //public CustomJObjectSerializerDelegate<EVAbsolutePriceScheduleEntry>?                        CustomEVAbsolutePriceScheduleEntrySerializer                 { get; set; }
        //public CustomJObjectSerializerDelegate<EVPriceRule>?                                         CustomEVPriceRuleSerializer                                  { get; set; }

        //public CustomJObjectSerializerDelegate<Transaction>?                                         CustomTransactionSerializer                                  { get; set; }
        //public CustomJObjectSerializerDelegate<MeterValue>?                                          CustomMeterValueSerializer                                   { get; set; }
        //public CustomJObjectSerializerDelegate<SampledValue>?                                        CustomSampledValueSerializer                                 { get; set; }
        //public CustomJObjectSerializerDelegate<SignedMeterValue>?                                    CustomSignedMeterValueSerializer                             { get; set; }
        //public CustomJObjectSerializerDelegate<UnitsOfMeasure>?                                      CustomUnitsOfMeasureSerializer                               { get; set; }

        //public CustomJObjectSerializerDelegate<SetVariableResult>?                                   CustomSetVariableResultSerializer                            { get; set; }
        //public CustomJObjectSerializerDelegate<GetVariableResult>?                                   CustomGetVariableResultSerializer                            { get; set; }
        //public CustomJObjectSerializerDelegate<SetMonitoringResult>?                                 CustomSetMonitoringResultSerializer                          { get; set; }
        //public CustomJObjectSerializerDelegate<ClearMonitoringResult>?                               CustomClearMonitoringResultSerializer                        { get; set; }
        //public CustomJObjectSerializerDelegate<CompositeSchedule>?                                   CustomCompositeScheduleSerializer                            { get; set; }


        //// Binary Data Streams Extensions
        //public CustomBinarySerializerDelegate <Signature>?                                           CustomBinarySignatureSerializer                              { get; set; }


        //// E2E Security Extensions



        //// E2E Charging Tariff Extensions

        //public CustomJObjectSerializerDelegate<ChargingTariff>?                                      CustomChargingTariffSerializer                               { get; set; }
        //public CustomJObjectSerializerDelegate<Price>?                                               CustomPriceSerializer                                        { get; set; }
        //public CustomJObjectSerializerDelegate<TariffElement>?                                       CustomTariffElementSerializer                                { get; set; }
        //public CustomJObjectSerializerDelegate<PriceComponent>?                                      CustomPriceComponentSerializer                               { get; set; }
        //public CustomJObjectSerializerDelegate<TaxRate>?                                             CustomTaxRateSerializer                                      { get; set; }
        //public CustomJObjectSerializerDelegate<TariffRestrictions>?                                  CustomTariffRestrictionsSerializer                           { get; set; }
        //public CustomJObjectSerializerDelegate<EnergyMix>?                                           CustomEnergyMixSerializer                                    { get; set; }
        //public CustomJObjectSerializerDelegate<EnergySource>?                                        CustomEnergySourceSerializer                                 { get; set; }
        //public CustomJObjectSerializerDelegate<EnvironmentalImpact>?                                 CustomEnvironmentalImpactSerializer                          { get; set; }

        #endregion

        #endregion

        #region Events

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new charge point for testing.
        /// </summary>
        /// <param name="ChargeBoxId">The unique identification of this charge point.</param>
        public AChargePointNode(NetworkingNode_Id                  ChargeBoxId,
                                IEnumerable<ConnectorSpec>         Connectors,

                                I18NString?                        Description                    = null,

                                //Operator_Id                          OperatorId         
                                //String?                              OperatorName.......
                                //ChargingPool_Id?                     ChargingPoolId     

                                //Boolean                              IsOpen24Hours      
                                //IEnumerable<OpeningTime>?            OpeningTimes       

                                String?                            ChargePointVendor              = null,
                                String?                            ChargePointModel               = null,
                                String?                            ChargePointSerialNumber        = null,
                                String?                            ChargeBoxSerialNumber          = null,
                                String?                            FirmwareVersion                = null,
                                String?                            Iccid                          = null,
                                String?                            IMSI                           = null,
                                IEnergyMeter?                      UplinkEnergyMeter              = null,

                                SignaturePolicy?                   SignaturePolicy                = null,
                                SignaturePolicy?                   ForwardingSignaturePolicy      = null,

                                Boolean                            HTTPAPI_Disabled               = false,
                                IPPort?                            HTTPAPI_Port                   = null,
                                String?                            HTTPAPI_ServerName             = null,
                                String?                            HTTPAPI_ServiceName            = null,
                                EMailAddress?                      HTTPAPI_RobotEMailAddress      = null,
                                String?                            HTTPAPI_RobotGPGPassphrase     = null,
                                Boolean                            HTTPAPI_EventLoggingDisabled   = false,

                                //WebAPI?                            WebAPI                         = null,
                                Boolean                            WebAPI_Disabled                = false,
                                HTTPPath?                          WebAPI_Path                    = null,

                                WebSocketServer?                   ControlWebSocketServer         = null,

                                TimeSpan?                          DefaultRequestTimeout          = null,

                                Boolean                            DisableSendHeartbeats          = false,
                                TimeSpan?                          SendHeartbeatsEvery            = null,

                                Boolean                            DisableMaintenanceTasks        = false,
                                TimeSpan?                          MaintenanceEvery               = null,

                                CustomData?                        CustomData                     = null,
                                IDNSClient?                        DNSClient                      = null,

                                TimeProvider?                      Clock                          = null)

            : base(ChargeBoxId,
                   Description,
                   CustomData,

                   SignaturePolicy,
                   ForwardingSignaturePolicy,

                   null, //!HTTPAPI_Disabled
                   //    ? new HTTPExtAPI(
                   //          HTTPServerPort:          HTTPAPI_Port ?? IPPort.Auto,
                   //          HTTPServerName:          "GraphDefined OCPP Test Charging Station",
                   //          HTTPServiceName:         "GraphDefined OCPP Test Charging Station Service",
                   //          APIRobotEMailAddress:    EMailAddress.Parse("GraphDefined OCPP Test Charging Station Robot <robot@charging.cloud>"),
                   //          APIRobotGPGPassphrase:   "test123",
                   //          SMTPClient:              new NullMailer(),
                   //          DNSClient:               DNSClient,
                   //          AutoStart:               true
                   //      )
                   //    : null,
                   ControlWebSocketServer,

                   DisableSendHeartbeats,
                   SendHeartbeatsEvery,

                   DefaultRequestTimeout ?? TimeSpan.FromMinutes(1),

                   DisableMaintenanceTasks,
                   MaintenanceEvery,

                   DNSClient,
                   Clock)

        {

            // Not a property initialiser: those run before the constructor
            // and so cannot reach this node's clock. Until a CSMS says
            // otherwise, the time this node was built is the best guess.
            CSMSTime = Now;

            // Whatever the signature policy finds wrong with a request, the central system is told.
            OCPP.SignaturePolicy.OnPolicyViolation += TellOfPolicyViolation;

            // And of every change of who may sign as what, also of one made at the charge point.
            OnSignerRolesChanged                   += TellOfRoleTableChange;

            if (ChargeBoxId.IsNullOrEmpty)
                throw new ArgumentNullException(nameof(ChargeBoxId),        "The given charge box identification must not be null or empty!");

            if (ChargePointVendor.IsNullOrEmpty())
                throw new ArgumentNullException(nameof(ChargePointVendor),  "The given charge point vendor must not be null or empty!");

            if (ChargePointModel.IsNullOrEmpty())
                throw new ArgumentNullException(nameof(ChargePointModel),   "The given charge point model must not be null or empty!");

            // OCPP 1.6 says nothing about wildcards.
            this.tlsOfTheCentralSystem    = new TLSOfTheCSMS(
                                                () => true,
                                                (what, why) => QueueSecurityEventAsync(
                                                                   what switch {
                                                                       WrongTLS.InvalidVersion      => SecurityEvent.InvalidTLSVersion,
                                                                       WrongTLS.InvalidCipherSuite  => SecurityEvent.InvalidTLSCipherSuite,
                                                                       _                            => SecurityEvent.InvalidCentralSystemCertificate
                                                                   },
                                                                   why
                                                               )
                                            );

            this.ChargePointVendor        = ChargePointVendor;
            this.ChargePointModel         = ChargePointModel;
            this.ChargePointSerialNumber  = ChargePointSerialNumber;
            this.ChargeBoxSerialNumber    = ChargeBoxSerialNumber;
            this.FirmwareVersion          = FirmwareVersion;
            this.Iccid                    = Iccid;
            this.IMSI                     = IMSI;
            this.UplinkEnergyMeter        = UplinkEnergyMeter;

            var connectorSpec             = Connectors.ToArray();

            for (var i = 1; i <= connectorSpec.Length; i++)
            {
                connectors.Add(

                    Connector_Id.Parse(i.ToString()),

                    new ChargePointConnector(

                        Connector_Id.Parse(i.ToString()),

                        connectorSpec[i - 1].Availability,

                        connectorSpec[i - 1].MaxPower,
                        connectorSpec[i - 1].MaxEnergy,
                        connectorSpec[i - 1].EnergyMeter,

                        connectorSpec[i - 1].HasLock

                    )

                );
            }


            #region Setup HTTP- and WebAPI

            //this.WebAPI_Path            = WebAPI_Path ?? HTTPPath.Parse("webapi");

            //if (HTTPExtAPI is not null)
            //{

            //    this.HTTPAPI            = HTTPAPI ?? new HTTPAPI(
            //                                             this,
            //                                             HTTPExtAPI,
            //                                             EventLoggingDisabled: HTTPAPI_EventLoggingDisabled
            //                                         );

            //    #region HTTP API Security Settings

            //    this.HTTPExtAPI.HTTPServer.AddPipeline(
            //        new AnonymousAccessPipeline(
            //            // Allow some URLs for anonymous access...
            //            request => request.Path.StartsWith(HTTPExtAPI.URLPathPrefix + this.WebAPI_Path)
            //        )
            //    );

            //    #endregion

            //    if (!WebAPI_Disabled)
            //    {

            //        this.WebAPI  = WebAPI ?? new WebAPI(
            //                                     this,
            //                                     HTTPExtAPI.HTTPServer,
            //                                     URLPathPrefix:   this.WebAPI_Path
            //                                 );

            //    }

            //}

            #endregion


            // While it is rejected, it does not respond to its central system either (OCPP 1.6, 4.2).
            OCPP.IN.StaysSilent = (connection, action) =>
                LastRegistrationStatus == RegistrationStatus.Rejected && ComesFromItsCSMS(connection);

            OCPP.IN.OnBootNotificationResponseReceived += (timestamp, sender, connection, request, response, runtime, ct) => {

                // Only the CSMS this node sends its own messages to sets its heartbeat:
                // a second back end it registered with as well answers about its own
                // connection, and a refusal from there stopped the heartbeat to the first.
                if (!ComesFromItsCSMS(connection))
                    return Task.CompletedTask;

                // No answer, or an error, says "Rejected" here as well, but the central system did
                // not: whatever it said before still holds.
                if (response.Result.ResultCode != ResultCode.OK)
                {

                    if (LastRegistrationStatus != RegistrationStatus.Accepted)
                    {
                        this.DisableSendHeartbeats  = true;
                        this.SendHeartbeatsTimer.Change(Timeout.Infinite, Timeout.Infinite);
                    }

                    return Task.CompletedTask;

                }

                this.LastRegistrationStatus     = response.Status;

                if (response.Status == RegistrationStatus.Accepted)
                {
                    this.DisableSendHeartbeats  = false;
                    this.SendHeartbeatsEvery    = response.HeartbeatInterval >= TimeSpan.FromSeconds(5) ? response.HeartbeatInterval : TimeSpan.FromSeconds(5);
                    this.SendHeartbeatsTimer.Change(this.SendHeartbeatsEvery, this.SendHeartbeatsEvery);
                    this.CSMSTime               = response.CurrentTime;
                }

                // Pending or Rejected: the interval is how long to wait before
                // the next BootNotification, not how often to send a heartbeat,
                // and until a BootNotification is accepted there is none.
                else
                {

                    this.DisableSendHeartbeats  = true;
                    this.SendHeartbeatsTimer.Change(Timeout.Infinite, Timeout.Infinite);

                    if (response.Status == RegistrationStatus.Pending)
                        this.CSMSTime           = response.CurrentTime;

                }

                OnRegistered?.Invoke(response.Status, response.HeartbeatInterval);

                return Task.CompletedTask;

            };

        }

        #endregion


        #region NextRequestId

        //public Request_Id NextRequestId
        //{
        //    get
        //    {

        //        Interlocked.Increment(ref internalRequestId);

        //        return Request_Id.Parse(internalRequestId.ToString());

        //    }
        //}

        #endregion


        #region ConnectWebSocketClient(...)

        public override async Task<HTTPResponse>

            ConnectOCPPWebSocketClient(URL                                                             RemoteURL,
                                       I18NString?                                                     Description                      = null,

                                       NetworkingMode?                                                 NetworkingMode                   = null,

                                       HTTPHostname?                                                   VirtualHostname                  = null,
                                       String?                                                         HTTPUserAgent                    = null,
                                       IHTTPAuthentication?                                            HTTPAuthentication               = null,
                                       IEnumerable<String>?                                            SecWebSocketProtocols            = null,
                                       TimeSpan?                                                       RequestTimeout                   = null,

                                       NetworkingNode_Id?                                              NextHopNetworkingNodeId          = null,
                                       IEnumerable<NetworkingNode_Id>?                                 RoutingNetworkingNodeIds         = null,

                                       Boolean                                                         DisableWebSocketPings            = false,
                                       TimeSpan?                                                       WebSocketPingEvery               = null,
                                       TimeSpan?                                                       SlowNetworkSimulationDelay       = null,

                                       Boolean                                                         DisableMaintenanceTasks          = false,
                                       TimeSpan?                                                       MaintenanceEvery                 = null,

                                       String?                                                         TLSHostname                      = null,
                                       RemoteTLSServerCertificateValidationHandler<IWebSocketClient>?  RemoteCertificateValidator       = null,
                                       LocalCertificateSelectionHandler?                               LocalCertificateSelector         = null,
                                       IEnumerable<X509Certificate2>?                                  ClientCertificates               = null,
                                       SslStreamCertificateContext?                                    ClientCertificateContext         = null,
                                       IEnumerable<X509Certificate2>?                                  ClientCertificateChain           = null,
                                       SslProtocols?                                                   TLSProtocols                     = null,
                                       CipherSuitesPolicy?                                             CipherSuitesPolicy               = null,
                                       X509ChainPolicy?                                                CertificateChainPolicy           = null,
                                       X509RevocationMode?                                             CertificateRevocationCheckMode   = null,
                                       Boolean?                                                        EnforceTLS                       = null,
                                       IEnumerable<SslApplicationProtocol>?                            ApplicationProtocols             = null,
                                       WebSocketHTTPVersion?                                           WebSocketOver                    = null,
                                       Boolean?                                                        AllowRenegotiation               = null,
                                       Boolean?                                                        AllowTLSResume                   = null,
                                       TOTPConfig?                                                     TOTPConfig                       = null,
                                       String?                                                         TOTPLogin                        = null,

                                       IPVersionPreference?                                            IPVersionPreference              = null,
                                       TimeSpan?                                                       ConnectTimeout                   = null,
                                       TimeSpan?                                                       ReceiveTimeout                   = null,
                                       TimeSpan?                                                       SendTimeout                      = null,
                                       TransmissionRetryDelayDelegate?                                 TransmissionRetryDelay           = null,
                                       UInt16?                                                         MaxNumberOfRetries               = null,
                                       UInt32?                                                         InternalBufferSize               = null,

                                       Boolean?                                                        DisableLogging                   = null,
                                       String?                                                         LoggingPath                      = null,
                                       String                                                          LoggingContext                   = "logcontext", //CPClientLogger.DefaultContext,
                                       LogfileCreatorDelegate?                                         LogfileCreator                   = null,
                                       HTTPClientLogger?                                               HTTPLogger                       = null,

                                       IDNSClient?                                                     DNSClient                        = null,
                                       ILogger<ATLSClient>?                                            Logger                           = null,
                                       ILoggerFactory?                                                 LoggerFactory                    = null,

                                       EventTracking_Id?                                               EventTrackingId                  = null,
                                       CancellationToken                                               CancellationToken                = default,
                                       TimeSpan?                                                       HandshakeTimeout                 = null)

        {

            var isIt             = (NextHopNetworkingNodeId ?? NetworkingNode_Id.CentralSystem) == NetworkingNode_Id.CentralSystem;

            var hasACertificate  = LocalCertificateSelector is not null ||
                                   ClientCertificateContext is not null ||
                                   ClientCertificates?.    Any() == true ||
                                   ClientCertificateChain?.Any() == true;

            async Task<(HTTPResponse, IWWCPWebSocketClient?)>

                Connect(HowToConnect       How,
                        CancellationToken  Cancellation)

            {

                var its       = How.WithCertificate && How.Certificate is null;
                var before    = WWCPWebSocketClients.ToArray();

                // Before the handshake begins, as this is where it may fail.
                void IsConnecting(DateTimeOffset timestamp, AWWCPNetworkingNode sender, IWWCPWebSocketClient newClient)
                {
                    if (isIt && newClient is ATLSClient tlsClient && newClient.RemoteURL == How.URL && !before.Contains(newClient))
                        tlsClient.NotesTLSServerAnswer = true;
                }

                OnWebSocketClientConnecting += IsConnecting;

                try
                {

                    var response  = await base.ConnectOCPPWebSocketClient(

                               How.URL,
                               Description,

                               NetworkingMode,

                               VirtualHostname,
                               HTTPUserAgent,
                               How.Login,
                               SecWebSocketProtocols,
                               RequestTimeout,

                               NextHopNetworkingNodeId,
                               RoutingNetworkingNodeIds,

                               DisableWebSocketPings,
                               WebSocketPingEvery,
                               SlowNetworkSimulationDelay,

                               DisableMaintenanceTasks,
                               MaintenanceEvery,

                               TLSHostname,
                               isIt
                                   ? tlsOfTheCentralSystem.Judge(RemoteCertificateValidator, TLSHostname ?? How.URL.Host.ToString())
                                   : RemoteCertificateValidator,
                               its ? LocalCertificateSelector : null,
                               its ? ClientCertificates       : null,
                               its ? ClientCertificateContext : null,
                               its ? ClientCertificateChain   : How.WithCertificate ? How.Certificate!.Chain : null,
                               TLSProtocols,
                               CipherSuitesPolicy,
                               How.Trusting(CertificateChainPolicy),
                               CertificateRevocationCheckMode,
                               EnforceTLS,
                               ApplicationProtocols,
                               WebSocketOver,
                               AllowRenegotiation,
                               AllowTLSResume,
                               TOTPConfig,
                               TOTPLogin,

                               IPVersionPreference,
                               ConnectTimeout,
                               ReceiveTimeout,
                               SendTimeout,
                               TransmissionRetryDelay,
                               MaxNumberOfRetries,
                               InternalBufferSize,

                               DisableLogging,
                               LoggingPath,
                               LoggingContext,
                               LogfileCreator,
                               HTTPLogger,

                               DNSClient,
                               Logger,
                               LoggerFactory,

                               EventTrackingId,
                               Cancellation,
                               HandshakeTimeout

                           );

                    var client    = WWCPWebSocketClients.Except(before).LastOrDefault();

                    if (isIt)
                    {

                        if (response.HTTPStatusCode == HTTPStatusCode.SwitchingProtocols)
                            tlsOfTheCentralSystem.Worked();
                        else
                            tlsOfTheCentralSystem.Failed(client);

                        if (client is not null)
                            ConnectsToItsCentralSystem(client, response.HTTPStatusCode == HTTPStatusCode.SwitchingProtocols);

                    }

                    return (response, client);

                }
                finally
                {
                    OnWebSocketClientConnecting -= IsConnecting;
                }

            }

            var how = new HowToConnect(
                          RemoteURL,
                          HTTPAuthentication,
                          hasACertificate,
                          []
                      );

            if (isIt)
                how = await WillConnectToItsCentralSystem(
                                how,
                                ClientCertificateChain?.FirstOrDefault(certificate => certificate.HasPrivateKey) ??
                                ClientCertificates?.    FirstOrDefault() ??
                                ClientCertificateContext?.TargetCertificate,
                                CertificateChainPolicy?.TrustMode == X509ChainTrustMode.CustomRootTrust
                                    ? CertificateChainPolicy.CustomTrustStore
                                    : []
                            );

            var (httpResponse, newClient) = await Connect(how, CancellationToken);

            if (isIt && httpResponse.HTTPStatusCode == HTTPStatusCode.SwitchingProtocols)
                await WasConnectedToItsCentralSystem(
                          new ConnectionToItsCentralSystem(
                              RemoteURL,
                              HTTPAuthentication,
                              async (again, cancellation) => {
                                  var (response, client) = await Connect(again, cancellation);
                                  return (response.HTTPStatusCode == HTTPStatusCode.SwitchingProtocols, client);
                              }
                          ),
                          newClient,
                          how
                      );

            return httpResponse;

        }

        #endregion

        #region (protected virtual) WillConnectToItsCentralSystem(...) / WasConnectedToItsCentralSystem(...)

        /// <summary>
        /// Somebody connects the charge point to its central system.
        /// </summary>
        /// <param name="How">How.</param>
        /// <param name="Certificate">The certificate it is given, if any.</param>
        /// <param name="Roots">The root certificates it is given.</param>
        /// <returns>How it connects instead.</returns>
        protected virtual Task<HowToConnect> WillConnectToItsCentralSystem(HowToConnect                   How,
                                                                           X509Certificate2?              Certificate,
                                                                           IEnumerable<X509Certificate2>  Roots)
            => Task.FromResult(How);

        /// <summary>
        /// The charge point was connected to its central system by somebody.
        /// </summary>
        /// <param name="Connection">How, and how to do this again.</param>
        /// <param name="Client">The client.</param>
        /// <param name="How">What was different.</param>
        protected virtual Task WasConnectedToItsCentralSystem(ConnectionToItsCentralSystem  Connection,
                                                              IWWCPWebSocketClient?         Client,
                                                              HowToConnect                  How)
            => Task.CompletedTask;

        #endregion

        #region (protected virtual) ConnectsToItsCentralSystem(Client, IsConnected)

        /// <summary>
        /// The charge point has a client that connects to its central system.
        /// </summary>
        /// <param name="Client">The client.</param>
        /// <param name="IsConnected">Whether it is connected already. Otherwise it may still try by itself.</param>
        protected virtual void ConnectsToItsCentralSystem(IWWCPWebSocketClient  Client,
                                                          Boolean               IsConnected)
        { }

        #endregion


        #region (Timer) DoSendHeartbeatsAsync(State)

        /// <summary>
        /// Send a heartbeat to the central system, at a tick of the node's
        /// heartbeat timer, which neither waits for it nor asks again before it
        /// is sent.
        /// </summary>
        protected override async Task DoSendHeartbeatsAsync(Object? State)
        {
            try
            {
                await this.SendHeartbeat();
            }
            catch (Exception e)
            {
                DebugX.LogException(e, nameof(DoSendHeartbeatsAsync));
            }
        }

        #endregion



        #region (Timer) DoMaintenance(State)

        protected override async Task DoMaintenanceAsync(Object? State)
        {

            RetryOfflineQueue();

        }

        #endregion


        public JObject ToJSON()
        {

            var json = JSONObject.Create(

                           new JProperty("id",  Id.ToString())

                       );

            return json;

        }


        #region (private)  LogEvent    (Logger, LogHandler,    ...)

        private Task LogEvent<TDelegate>(TDelegate?                                         Logger,
                                         Func<TDelegate, Task>                              LogHandler,
                                         [CallerArgumentExpression(nameof(Logger))] String  EventName     = "",
                                         [CallerMemberName()]                       String  OCPPCommand   = "")

            where TDelegate : Delegate

            => LogEvent(
                   nameof(AChargePointNode),
                   Logger,
                   LogHandler,
                   EventName,
                   OCPPCommand
               );

        #endregion

        #region (override) HandleErrors(Module, Caller, ErrorResponse)

        public override Task HandleErrors(String  Module,
                                          String  Caller,
                                          String  ErrorResponse)
        {

            DebugX.Log($"{Module}.{Caller}: {ErrorResponse}");

            return base.HandleErrors(
                       Module,
                       Caller,
                       ErrorResponse
                   );

        }

        #endregion

        #region (override) HandleErrors(Module, Caller, ExceptionOccurred)

        public override Task HandleErrors(String     Module,
                                          String     Caller,
                                          Exception  ExceptionOccurred)
        {

            DebugX.LogException(ExceptionOccurred, $"{Module}.{Caller}");

            return base.HandleErrors(
                       Module,
                       Caller,
                       ExceptionOccurred
                   );

        }

        #endregion


    }

}
