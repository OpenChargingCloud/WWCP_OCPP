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
using System.Security.Authentication;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Security.Cryptography.X509Certificates;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.DNS;
using org.GraphDefined.Vanaheimr.Hermod.Mail;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.SMTP;
using org.GraphDefined.Vanaheimr.Hermod.Logging;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.WebSockets;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.NetworkingNode;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using Microsoft.Extensions.Logging;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    public static class ChargingStationSettings
    {

        /// <summary>
        /// Well-known User Roles for Charging Stations.
        /// </summary>
        public static class UserRoles
        {

            /// <summary>
            /// Vendor User Role.
            /// </summary>
            public static readonly UserRole_Id Vendor  = UserRole_Id.Parse("vendor");

            /// <summary>
            /// Admin User Role.
            /// </summary>
            public static readonly UserRole_Id Admin   = UserRole_Id.Parse("admin");

            /// <summary>
            /// User User Role.
            /// </summary>
            public static readonly UserRole_Id User    = UserRole_Id.Parse("user");

        }

    }

}

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    public delegate Task OnQRCodeChangedDelegate (DateTimeOffset        Timestamp,
                                                  AChargingStationNode  ChargingStation,
                                                  EVSE_Id               EVSEId,
                                                  String                QRCodeURL,
                                                  TimeSpan              RemainingTime,
                                                  DateTimeOffset        EndTime,
                                                  CancellationToken     CancellationToken);


    /// <summary>
    /// An abstract charging station node.
    /// </summary>
    public abstract partial class AChargingStationNode : AOCPPNetworkingNode,
                                                 IChargingStationNode,
                                                 IDeviceModelNode
    {

        #region Data

        protected readonly ConcurrentDictionary<EVSE_Id,               ChargingStationEVSE> evses             = [];
        protected readonly ConcurrentDictionary<DisplayMessage_Id,     MessageInfo>         displayMessages   = [];
        private   readonly List<INewInstancesSource>                                         newInstancesSources = [];
        /// <summary>
        /// The outlets held for somebody who is on their way.
        /// </summary>
        /// <remarks>
        /// The truth about reservations. <see cref="ChargingStationEVSE.IsReserved"/>
        /// and <see cref="ChargingStationEVSE.ReservationId"/> are kept in step
        /// with this and are a convenience for whoever has an EVSE in their
        /// hand - they are never written to from anywhere else, because two
        /// places that may disagree about whether an outlet is taken is one
        /// place too many.
        /// </remarks>
        protected readonly ConcurrentDictionary<Reservation_Id,        Reservation>         reservations      = [];
        protected readonly ConcurrentDictionary<Transaction_Id,        Transaction>         transactions      = [];
        protected readonly ConcurrentDictionary<Transaction_Id,        Decimal>             totalCosts        = [];

        #endregion

        #region Properties

        /// <summary>
        /// What the CSMS answered the last BootNotification of this node with,
        /// or null while it answered none.
        /// </summary>
        public RegistrationStatus?  LastRegistrationStatus    { get; private set; }

        /// <summary>
        /// The CSMS answered a BootNotification of this node.
        /// </summary>
        internal event Action<RegistrationStatus, TimeSpan>?  OnRegistered;

        /// <summary>
        /// This node boots: what the CSMS said the last time counts no more, and there are no
        /// heartbeats until it says something again.
        /// </summary>
        internal void ForgetRegistration()
        {
            this.LastRegistrationStatus  = null;
            this.DisableSendHeartbeats   = true;
            this.SendHeartbeatsTimer.Change(Timeout.Infinite, Timeout.Infinite);
        }

        /// <summary>
        /// Where the root certificates a CSMS installs, lists and deletes are
        /// kept: in memory, and by a source of their own for the types one was
        /// added for (<see cref="CertificateSources.Add"/>).
        /// </summary>
        public CertificateSources  CertificateSources    { get; } = new();

        /// <summary>
        /// The charging station vendor identification.
        /// </summary>
        [Mandatory]
        public String                   VendorName                  { get; }      = "";

        /// <summary>
        ///  The charging station model identification.
        /// </summary>
        [Mandatory]
        public String                   Model                       { get; }      = "";

        /// <summary>
        /// The optional serial number of the charging station.
        /// </summary>
        [Optional]
        public String?                  SerialNumber                { get; }

        /// <summary>
        /// The optional firmware version of the charging station.
        /// </summary>
        [Optional]
        public String?                  FirmwareVersion             { get; }

        /// <summary>
        /// The modem of the charging station.
        /// </summary>
        [Optional]
        public Modem?                   Modem                       { get; }


        /// <summary>
        /// An optional energy meter for the entire charging station.
        /// </summary>
        public OCPP.IEnergyMeter?       UplinkEnergyMeter           { get; }




        /// <summary>
        /// The time at the CSMS.
        /// </summary>
        public DateTimeOffset?          CSMSTime                    { get; private set; }


        public HTTPAPI?                 HTTPAPI                     { get; }

        public OCPP_WebAPI?                  WebAPI                      { get; }
        public HTTPPath?                WebAPI_Path                 { get; }

        #endregion

        #region Controllers

        #region Generics

        public IEnumerable<T> GetComponentConfigs<T>(String Name)
            where T : ComponentConfig

        {

            var componentConfigs = OCPP.TryGetComponentConfig(Name, out var controllerList)
                                       ? controllerList.Cast<T>().ToList()
                                       : [];

            foreach (var evse in evses.Values)
                foreach (var componentConfig in evse.GetComponentConfigs<T>(Name))
                    componentConfigs.Add(componentConfig);

            return componentConfigs;

        }

        public IEnumerable<T> GetComponentConfigs<T>(String  Name,
                                                     String  Instance)
            where T : ComponentConfig

            => OCPP.GetComponentConfigs<T>(
                   Name,
                   Instance
               );




        public IEnumerable<T> GetComponentConfigs<T>(String   Name,
                                                     EVSE_Id  EVSEId)
            where T : ComponentConfig

            => evses.TryGetValue(EVSEId, out var evse)
                   ? evse.GetComponentConfigs<T>(Name)
                   : [] ;


        public IEnumerable<T> GetComponentConfigs<T>(String        Name,
                                                     EVSE_Id       EVSEId,
                                                     Connector_Id  ConnectorId)
            where T : ComponentConfig

            => OCPP.TryGetComponentConfig(Name, out var controllerList)
                   ? controllerList.Where  (componentConfig => componentConfig.EVSE?.Id          == EVSEId &&
                                                               componentConfig.EVSE?.ConnectorId == ConnectorId).
                                    Cast<T>()
                   : [];

        #endregion


        #region WebPaymentsController(s)

        /// <summary>
        /// All Web Payments Controllers
        /// </summary>
        public IEnumerable<WebPaymentsCtrlr>  WebPaymentsControllers()
            => GetComponentConfigs<WebPaymentsCtrlr>(nameof(WebPaymentsCtrlr));

        /// <summary>
        /// The Web Payments Controller for the given EVSE.
        /// </summary>
        /// <param name="EVSEId">An EVSE identification.</param>
        public WebPaymentsCtrlr?              WebPaymentsController(EVSE_Id EVSEId)
            => GetComponentConfigs<WebPaymentsCtrlr>(nameof(WebPaymentsCtrlr), EVSEId).FirstOrDefault();

        #endregion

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

        public event OnQRCodeChangedDelegate? OnQRCodeChanged;

        #endregion

        #region (internal) CommCtrlr / SecurityCtrlr / ConnectionToItsCSMS

        /// <summary>
        /// The component of the communication with the CSMS.
        /// </summary>
        internal OCPPCommCtrlr       CommCtrlr              { get; }

        /// <summary>
        /// The component of the security of this communication.
        /// </summary>
        internal SecurityCtrlr       SecurityCtrlr          { get; }

        /// <summary>
        /// The clock of this station, and its time zone.
        /// </summary>
        internal ClockCtrlr          ClockSettings          { get; private set; }

        /// <summary>
        /// Somebody keeps the time of this node: it says so in its device model from now on, unless
        /// its owner has a ClockCtrlr of its own.
        /// </summary>
        /// <param name="Source">Keeps the time.</param>
        protected void KeptBy(TimeKeeperSource Source)
        {

            var settings   = ClockSettings;

            ClockSettings  = new ClockCtrlr(() => Now, Source, settings.TimeZone) {
                                 TimeZoneChanged = settings.TimeZoneChanged
                             };

            if (GetComponentConfigs(nameof(ClockCtrlr)).Any(component => ReferenceEquals(component, settings)))
            {
                RemoveComponent(nameof(ClockCtrlr));
                AddComponent(ClockSettings);
            }

            foreach (var component in Source.Components())
                AddComponent(component);

        }

        /// <summary>
        /// How the station was connected to its CSMS, or null as long as it was not.
        /// </summary>
        internal ConnectionToACSMS?  ConnectionToItsCSMS    { get; private set; }

        /// <summary>
        /// The certificates of the station, where it keeps them itself.
        /// </summary>
        public ChargingStationCertificates?  Certificates   { get; private protected set; }

        private readonly TLSOfTheCSMS        tlsOfTheCSMS;

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new charging station for testing.
        /// </summary>
        /// <param name="Id">The unique identification of this charging station.</param>
        public AChargingStationNode(NetworkingNode_Id       Id,
                                    String                  VendorName,
                                    String                  Model,
                                    I18NString?             Description                    = null,
                                    String?                 SerialNumber                   = null,
                                    String?                 FirmwareVersion                = null,
                                    Modem?                  Modem                          = null,

                                    IEnumerable<EVSESpec>?  EVSEs                          = null,
                                    OCPP.IEnergyMeter?      UplinkEnergyMeter              = null,

                                    TimeSpan?               DefaultRequestTimeout          = null,

                                    SignaturePolicy?        SignaturePolicy                = null,
                                    SignaturePolicy?        ForwardingSignaturePolicy      = null,

                                    Boolean                 HTTPAPI_Disabled               = false,
                                    IPPort?                 HTTPAPI_Port                   = null,
                                    String?                 HTTPAPI_ServerName             = null,
                                    String?                 HTTPAPI_ServiceName            = null,
                                    EMailAddress?           HTTPAPI_RobotEMailAddress      = null,
                                    String?                 HTTPAPI_RobotGPGPassphrase     = null,
                                    Boolean                 HTTPAPI_EventLoggingDisabled   = false,

                                    OCPP_WebAPI?            WebAPI                         = null,
                                    Boolean                 WebAPI_Disabled                = false,
                                    HTTPPath?               WebAPI_Path                    = null,

                                    WebSocketServer?        ControlWebSocketServer         = null,

                                    Boolean                 DisableSendHeartbeats          = false,
                                    TimeSpan?               SendHeartbeatsEvery            = null,

                                    Boolean                 DisableMaintenanceTasks        = false,
                                    TimeSpan?               MaintenanceEvery               = null,

                                    CustomData?             CustomData                     = null,
                                    IDNSClient?             DNSClient                      = null,

                                    TimeProvider?           Clock                          = null)

            : base(Id,
                   Description,
                   CustomData,

                   SignaturePolicy,
                   ForwardingSignaturePolicy,

                   null,//!HTTPAPI_Disabled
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

            // Whatever the signature policy finds wrong with a request, the CSMS is told.
            OCPP.SignaturePolicy.OnPolicyViolation += TellOfPolicyViolation;

            // And of every change of who may sign as what, also of one made at the station.
            OnSignerRolesChanged                   += TellOfRoleTableChange;

            if (VendorName.IsNullOrEmpty())
                throw new ArgumentNullException(nameof(VendorName),  "The given vendor name must not be null or empty!");

            if (Model.     IsNullOrEmpty())
                throw new ArgumentNullException(nameof(Model),       "The given model must not be null or empty!");

            this.VendorName             = VendorName;
            this.Model                  = Model;
            this.SerialNumber           = SerialNumber;
            this.FirmwareVersion        = FirmwareVersion;
            this.Modem                  = Modem;
            this.UplinkEnergyMeter      = UplinkEnergyMeter;

            foreach (var evseSpec in EVSEs ?? [])
            {

                var evse = AddEVSE(evseSpec.AdminStatus,
                                   evseSpec.ConnectorTypes,
                                   evseSpec.MeterType,
                                   evseSpec.MeterSerialNumber,
                                   evseSpec.MeterPublicKey,
                                   evseSpec.SupplyPhases,
                                   evseSpec.MaxPower);

                if (evse is not null)
                {
                    evse.OnWebPaymentURLChanged += (timestamp, evseId, qrCodeURL, remainingTime, endTime, ct) =>
                        LogEvent(OnQRCodeChanged, logger => logger.Invoke(timestamp, this, evseId, qrCodeURL, remainingTime, endTime, ct));
                }

            }


            #region Setup HTTP- and WebAPI

            this.WebAPI_Path            = WebAPI_Path ?? HTTPPath.Parse("webapi");

            if (HTTPExtAPI is not null)
            {

                //this.HTTPAPI            = HTTPAPI ?? new HTTPAPI(
                //                                         this,
                //                                         HTTPExtAPI,
                //                                         EventLoggingDisabled: HTTPAPI_EventLoggingDisabled
                //                                     );

                #region HTTP API Security Settings

                this.HTTPExtAPI.HTTPServer.AddPipeline(
                    new AnonymousAccessPipeline(
                        // Allow some URLs for anonymous access...
                        request => request.Path.StartsWith(HTTPExtAPI.URLPathPrefix + this.WebAPI_Path)
                    )
                );

                #endregion

                if (!WebAPI_Disabled)
                {

                    //this.WebAPI  = WebAPI ?? new WebAPI(
                    //                             this,
                    //                             HTTPExtAPI.HTTPServer,
                    //                             URLPathPrefix:   this.WebAPI_Path
                    //                         );

                }

            }

            #endregion


            #region Register Component Configurations

            // Where every cable is attached to the charging station there is nothing to unlock.
            var mayUnlock = this.evses.IsEmpty ||
                            this.evses.Values.SelectMany(evse => evse.Connectors).Any(connector => connector.Lock is not null);

            var commCtrlr = AddComponentX(new OCPPCommCtrlr(
                             DefaultMessageTimeout:              TimeSpan.FromSeconds(30),
                             FileTransferProtocols:              [ FileTransferProtocol.HTTPS, FileTransferProtocol.HTTP ],
                             NetworkConfigurationPriority:       [ "1" ],
                             NetworkProfileConnectionAttempts:   3,
                             OfflineThreshold:                   TimeSpan.FromSeconds(30),
                             MessageAttempts:                    5,
                             MessageAttemptInterval:             TimeSpan.FromSeconds(30),
                             UnlockOnEVSideDisconnect:           mayUnlock,
                             ResetRetries:                       3,
                             UnlockOnEVSideDisconnectIsFixed:    !mayUnlock,
                             NetworkConfigurationSlots:          NetworkConfigurations.SlotNames
                         ));

            CommCtrlr     = commCtrlr;

            commCtrlr.OnHeartbeatIntervalSet += interval => {

                this.SendHeartbeatsEvery = interval;

                if (!this.DisableSendHeartbeats)
                    this.SendHeartbeatsTimer.Change(interval, interval);

            };

            AddComponent(new ReservationCtrlr(
                             Enabled:                            true,
                             Available:                          true,
                             NonEvseSpecific:                    true
                         ));

            tlsOfTheCSMS  = new TLSOfTheCSMS(
                                () => SecurityCtrlr?.AllowCSMSTLSWildcards == true,
                                (what, why) => QueueSecurityEventAsync(
                                                   what switch {
                                                       WrongTLS.InvalidVersion      => SecurityEventType.InvalidTLSVersion,
                                                       WrongTLS.InvalidCipherSuite  => SecurityEventType.InvalidTLSCipherSuite,
                                                       _                            => SecurityEventType.InvalidCSMSCertificate
                                                   },
                                                   why
                                               )
                            );

            SecurityCtrlr = AddComponentX(new SecurityCtrlr(
                             OrganizationName:                   "GraphDefined CSO",
                             CertificateEntries:                 128,
                             SecurityProfile:                    SecurityProfiles.SecurityProfile2,

                             // The identity is the station's own; a password it only gets from whoever gives it one.
                             Identity:                           Id.ToString(),
                             AdditionalRootCertificateCheck:     false,
                             MaxCertificateChainSize:            10000,
                             AllowSecurityProfileDowngrade:      false,
                             AllowCSMSTLSWildcards:              false
                         ));

            AddComponent(DeviceDataCtrlr.ForNode(this));

            ClockSettings = new ClockCtrlr(() => Now);
            AddComponent(ClockSettings);

            // A CSMS can request a report of the CustomizationCtrlr component to get a list of all customizations that are supported by the charging station.

            #endregion


            // B03.FR.08. Another back end is another matter: whether that one accepted this
            // node is not known here.
            OCPP.IN.RegistrationGate = (connection, action, payload) =>
                LastRegistrationStatus == RegistrationStatus.Rejected && ComesFromItsCSMS(connection)
                    ? $"This charging station does not take a {action} from a CSMS that has rejected it."
                    : null;

            OCPP.IN.OnBootNotificationResponseReceived += (timestamp, sender, connection, request, response, runtime, ct) => {

                // Only the CSMS this node sends its own messages to sets its heartbeat:
                // a second back end it registered with as well answers about its own
                // connection, and a refusal from there stopped the heartbeat to the first.
                if (!ComesFromItsCSMS(connection))
                    return Task.CompletedTask;

                // No answer, or an error, says "Rejected" here as well, but the CSMS did not:
                // whatever it said before still holds.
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
                    this.SendHeartbeatsEvery    = response.Interval >= TimeSpan.FromSeconds(5) ? response.Interval : TimeSpan.FromSeconds(5);
                    this.SendHeartbeatsTimer.Change(this.SendHeartbeatsEvery, this.SendHeartbeatsEvery);
                    commCtrlr.HeartbeatInterval = this.SendHeartbeatsEvery;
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

                OnRegistered?.Invoke(response.Status, response.Interval);

                return Task.CompletedTask;

            };

        }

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

            var hasACertificate = LocalCertificateSelector is not null ||
                                  ClientCertificateContext is not null ||
                                  ClientCertificates?.    Any() == true ||
                                  ClientCertificateChain?.Any() == true;

            var isTheCSMS       = (NextHopNetworkingNodeId ?? NetworkingNode_Id.CSMS) == NetworkingNode_Id.CSMS;

            async Task<(HTTPResponse, IWWCPWebSocketClient?)>

                Connect(HowToConnect       How,
                        CancellationToken  Cancellation)

            {

                var ToURL     = How.URL;
                var its       = How.WithCertificate && How.Certificate is null;
                var before    = WWCPWebSocketClients.ToArray();

                // Before the connection is there: the CSMS may ask something the moment it is.
                void IsConnecting(DateTimeOffset timestamp, AWWCPNetworkingNode sender, IWWCPWebSocketClient newClient)
                {
                    if (isTheCSMS && newClient.RemoteURL == ToURL && !before.Contains(newClient))
                    {

                        if (newClient is ATLSClient tlsClient)
                            tlsClient.NotesTLSServerAnswer = true;

                        WillConnectToItsCSMS(newClient);

                    }
                }

                OnWebSocketClientConnecting += IsConnecting;

                var itsHostname  = ToURL.Host == RemoteURL.Host
                                       ? TLSHostname
                                       : null;

                try
                {

                    var response  = await
                        base.ConnectOCPPWebSocketClient(

                            ToURL,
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

                            itsHostname,
                            isTheCSMS
                                ? tlsOfTheCSMS.Judge(RemoteCertificateValidator, itsHostname ?? ToURL.Host.ToString())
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

                    if (isTheCSMS)
                    {

                        if (response.HTTPStatusCode == HTTPStatusCode.SwitchingProtocols)
                            tlsOfTheCSMS.Worked();
                        else
                            tlsOfTheCSMS.Failed(client);

                        if (client is not null)
                            ConnectsToItsCSMS(client, response.HTTPStatusCode == HTTPStatusCode.SwitchingProtocols);

                    }

                    return (response, client);

                }
                finally
                {
                    OnWebSocketClientConnecting -= IsConnecting;
                }

            }

            // Another back end is another matter.
            var kept   = isTheCSMS
                             ? Certificates
                             : null;

            if (kept is not null)
                await kept.WasStartedWith(
                          ClientCertificateChain?.FirstOrDefault(certificate => certificate.HasPrivateKey) ??
                          ClientCertificates?.    FirstOrDefault() ??
                          ClientCertificateContext?.TargetCertificate,
                          CertificateChainPolicy?.TrustMode == X509ChainTrustMode.CustomRootTrust
                              ? CertificateChainPolicy.CustomTrustStore
                              : []
                      );

            // A certificate the station got since is newer than the one it was given.
            var own    = kept?.Kept.Renewed ?? kept?.Kept.InUse;
            var roots  = kept?.Kept.Roots   ?? [];

            var (httpResponse, client) = await Connect(
                                                   new HowToConnect(
                                                       RemoteURL,
                                                       HTTPAuthentication,
                                                       hasACertificate || own is not null,
                                                       roots,
                                                       NoOtherRoots:  roots.Length > 0,
                                                       Certificate:   own
                                                   ),
                                                   CancellationToken
                                               );

            if (isTheCSMS &&
                httpResponse.HTTPStatusCode == HTTPStatusCode.SwitchingProtocols)
            {

                ConnectionToItsCSMS = new ConnectionToACSMS(
                                          RemoteURL,
                                          HTTPAuthentication,
                                          hasACertificate || own is not null,
                                          RemoteCertificateValidator is not null || CertificateChainPolicy is not null,
                                          client,
                                          async (how, cancellation) => {
                                              var (response, newClient) = await Connect(how, cancellation);
                                              return (response.HTTPStatusCode == HTTPStatusCode.SwitchingProtocols, newClient);
                                          }
                                      );

                WasConnectedToItsCSMS(ConnectionToItsCSMS);

                if (kept is not null && own is not null)
                    await kept.Worked(WithTheNewOne: ReferenceEquals(own, kept.Kept.Renewed));

            }

            return httpResponse;

        }

        #endregion

        #region (protected virtual) WillConnectToItsCSMS(Client) / ConnectsToItsCSMS(Client, IsConnected) / WasConnectedToItsCSMS(Connection)

        /// <summary>
        /// The station has a client that is about to connect to its CSMS, and is not connected yet.
        /// </summary>
        /// <param name="Client">The client.</param>
        protected virtual void WillConnectToItsCSMS(IWWCPWebSocketClient Client)
        { }

        /// <summary>
        /// The station has a client that connects to its CSMS.
        /// </summary>
        /// <param name="Client">The client.</param>
        /// <param name="IsConnected">Whether it is connected already. Otherwise it may still try by itself.</param>
        protected virtual void ConnectsToItsCSMS(IWWCPWebSocketClient  Client,
                                                 Boolean               IsConnected)
        { }

        /// <summary>
        /// The station was connected to its CSMS.
        /// </summary>
        protected virtual void WasConnectedToItsCSMS(ConnectionToACSMS Connection)
        { }

        #endregion


        #region (Timer) DoSendHeartbeatsAsync(State)

        /// <summary>
        /// Send a heartbeat to the CSMS, at a tick of the node's heartbeat
        /// timer, which neither waits for it nor asks again before it is sent.
        /// </summary>
        protected override async Task DoSendHeartbeatsAsync(Object? State)
        {
            try
            {

                await OCPP.OUT.Heartbeat(
                    new HeartbeatRequest(

                       Destination:        SourceRouting.CSMS,

                       SignKeys:           null, //SignKeys
                       SignInfos:          null, //SignInfos
                       Signatures:         null, //Signatures

                       CustomData:         null, //CustomData

                       RequestId:          null, //RequestId        ?? ChargingStation.NextRequestId
                       RequestTimestamp:   null, //RequestTimestamp ?? Now
                       RequestTimeout:     null  //RequestTimeout   ?? ChargingStation.DefaultRequestTimeout

                    )
                );

            }
            catch (Exception e)
            {
                DebugX.LogException(e, nameof(DoSendHeartbeatsAsync));
            }
        }

        #endregion



        #region Display messages

        /// <summary>
        /// The messages a CSMS has asked this station to show, minus the ones
        /// whose time has passed.
        /// </summary>
        /// <remarks>
        /// A message may carry a start and an end, and one that has run out is
        /// not a message any more. Noticed when somebody looks rather than by a
        /// timer, for the same reason as the reservations below.
        /// </remarks>
        public IEnumerable<MessageInfo> DisplayMessages
        {
            get
            {

                ExpireDisplayMessages();

                return displayMessages.Values;

            }
        }

        /// <summary>
        /// The formats this station can put in front of somebody.
        /// </summary>
        /// <remarks>
        /// Text, and only text. A display driven by this software draws a line
        /// of characters; it does not lay out HTML, follow a URI or render a
        /// second QR code beside the one it already shows. Saying so is the
        /// point of <c>NotSupportedMessageFormat</c> existing: a CSMS that is
        /// told "accepted" and then sees nothing has no way to find out why.
        /// </remarks>
        public static readonly IReadOnlySet<MessageFormat> SupportedMessageFormats =
            new HashSet<MessageFormat> {
                MessageFormat.ASCII,
                MessageFormat.UTF8
            };

        /// <summary>
        /// The states a message may be tied to here.
        /// </summary>
        public static readonly IReadOnlySet<MessageState> SupportedMessageStates =
            new HashSet<MessageState> {
                MessageState.Charging,
                MessageState.Faulted,
                MessageState.Idle,
                MessageState.Unavailable,
                MessageState.Suspended,
                MessageState.Discharging
            };


        /// <summary>
        /// Take a message to show, or say why not.
        /// </summary>
        /// <remarks>
        /// A message that arrives under an id this station already holds
        /// replaces it. That is what a CSMS correcting or extending a message
        /// does, and refusing it - which is what adding to a dictionary and
        /// reporting failure amounted to - leaves the CSMS with no way to
        /// change a message short of clearing it and hoping nothing reads the
        /// screen in between.
        /// </remarks>
        public DisplayMessageStatus SetDisplayMessage(MessageInfo     Message,
                                                      DateTimeOffset  Now)
        {

            ExpireDisplayMessages();

            if (Message.Messages.Any(content => !SupportedMessageFormats.Contains(content.Format)))
                return DisplayMessageStatus.NotSupportedMessageFormat;

            if (Message.Priority != MessagePriority.AlwaysFront &&
                Message.Priority != MessagePriority.InFront     &&
                Message.Priority != MessagePriority.NormalCycle)
            {
                return DisplayMessageStatus.NotSupportedPriority;
            }

            if (Message.State.HasValue && !SupportedMessageStates.Contains(Message.State.Value))
                return DisplayMessageStatus.NotSupportedState;

            // A message for an outlet this station does not have is a message
            // nobody can walk up to.
            if (Message.Display?.EVSE is not null &&
                !evses.ContainsKey(Message.Display.EVSE.Id))
            {
                return DisplayMessageStatus.Rejected;
            }

            if (Message.StartTimestamp.HasValue &&
                Message.EndTimestamp.  HasValue &&
                Message.EndTimestamp.Value <= Message.StartTimestamp.Value)
            {
                return DisplayMessageStatus.Rejected;
            }

            // Already over before it was asked for.
            if (Message.EndTimestamp.HasValue && Message.EndTimestamp.Value <= Now)
                return DisplayMessageStatus.Rejected;

            // Only one message is always in front: a new one takes the place of
            // the old one (O01.FR.16) - on the same display.
            if (Message.Priority == MessagePriority.AlwaysFront)
                foreach (var other in displayMessages.Values.
                                          Where(other => other.Id               != Message.Id                  &&
                                                         other.Priority         == MessagePriority.AlwaysFront &&
                                                         other.Display?.EVSE?.Id == Message.Display?.EVSE?.Id).
                                          ToArray())
                {
                    displayMessages.TryRemove(other.Id, out _);
                }

            displayMessages[Message.Id] = Message;

            return DisplayMessageStatus.Accepted;

        }

        /// <summary>
        /// Take a message off the screen again.
        /// </summary>
        public Boolean ClearDisplayMessage(DisplayMessage_Id DisplayMessageId)

            => displayMessages.TryRemove(DisplayMessageId, out _);

        /// <summary>
        /// Take the messages of a transaction off the screen, as it has ended (O02.FR.02).
        /// </summary>
        public void ClearDisplayMessagesOf(Transaction_Id TransactionId)
        {
            foreach (var message in displayMessages.Values.Where(message => message.TransactionId == TransactionId).ToArray())
                displayMessages.TryRemove(message.Id, out _);
        }

        /// <summary>
        /// The messages to put in front of somebody standing at the given
        /// outlet right now, the ones that matter most first.
        /// </summary>
        /// <remarks>
        /// Three things decide whether a message belongs on the screen, and all
        /// three are in the message rather than in the caller: when it applies,
        /// where it applies, and what the thing it applies to is doing.
        ///
        /// A message with no state applies whatever is happening; one with a
        /// state applies only then, which is what makes "unplug before you
        /// leave" a message for somebody charging and not for somebody walking
        /// past. A message with no EVSE belongs to the whole station; one with
        /// an EVSE belongs beside that outlet and nowhere else.
        ///
        /// The order is the priority: AlwaysFront, then InFront, then the
        /// normal cycle - and within a priority, by id, so that two messages of
        /// equal standing do not swap places between one look and the next.
        /// Whoever draws the screen decides what to do with the order; this
        /// only says what it is.
        /// </remarks>
        /// <param name="State">What the thing being looked at is doing.</param>
        /// <param name="EVSEId">Which outlet, or null for the station itself.</param>
        /// <param name="Now">The moment to judge the time windows against.</param>
        public IEnumerable<MessageInfo> DisplayMessagesFor(MessageState     State,
                                                           EVSE_Id?         EVSEId,
                                                           DateTimeOffset   Now)

            => DisplayMessages.
                   Where  (message => (!message.StartTimestamp.HasValue || message.StartTimestamp.Value <= Now) &&
                                      (!message.State.         HasValue || message.State.         Value == State) &&
                                      (message.Display?.EVSE is null
                                           ? EVSEId is null
                                           : EVSEId.HasValue && message.Display.EVSE.Id == EVSEId.Value)).
                   OrderBy(message => message.Priority == MessagePriority.AlwaysFront ? 0
                                    : message.Priority == MessagePriority.InFront     ? 1
                                    : 2).
                   ThenBy (message => message.Id.ToString(), StringComparer.Ordinal);

        /// <summary>
        /// Put a message back, as it was.
        /// </summary>
        /// <remarks>
        /// For carrying messages across a rebuild of this node, which is what
        /// happens when the charging station around it is reconfigured. Not the
        /// same thing as <see cref="SetDisplayMessage"/> and deliberately not
        /// checked the same way: this message was accepted once already, by
        /// this station, and whoever sent it has been told so. Whether it still
        /// makes sense after the change is for the caller to decide - that is
        /// the only place that knows what the change was.
        /// </remarks>
        public void RestoreDisplayMessage(MessageInfo Message)
        {

            displayMessages[Message.Id] = Message;

        }

        /// <summary>
        /// Let go of everything whose time has passed.
        /// </summary>
        private void ExpireDisplayMessages()
        {

            var now = Now;

            foreach (var over in displayMessages.Values.
                                     Where(message => message.EndTimestamp.HasValue &&
                                                      message.EndTimestamp.Value <= now).
                                     ToArray())
            {
                displayMessages.TryRemove(over.Id, out _);
            }

        }

        #endregion

        #region Reservations

        /// <summary>
        /// Every reservation that has not run out.
        /// </summary>
        /// <remarks>
        /// Expiry is noticed when somebody looks rather than by a timer: a
        /// reservation that ran out while nobody was asking changed nothing,
        /// and a timer for it would be a timer to start, stop and get wrong
        /// when this station is reconfigured.
        /// </remarks>
        public IEnumerable<Reservation> Reservations
        {
            get
            {

                ExpireReservations();

                return reservations.Values;

            }
        }

        /// <summary>
        /// The reservation holding the given EVSE, or null when it is free.
        /// </summary>
        /// <remarks>
        /// A reservation that named no EVSE holds none of them in particular:
        /// it is a promise that one will be free, and the display should not
        /// show an outlet as taken because of it.
        /// </remarks>
        public Reservation? ReservationOf(EVSE_Id EVSEId)

            => Reservations.FirstOrDefault(reservation => reservation.EVSEId == EVSEId);

        /// <summary>
        /// Hold an outlet, as a ReserveNow request asks.
        /// </summary>
        /// <remarks>
        /// The whole of what a charging station may answer here is in the
        /// status it returns, so each refusal says something different:
        /// Rejected for a request this station cannot make sense of - an EVSE
        /// it does not have, a date that has already passed - Unavailable for
        /// an outlet that is out of service, and Occupied for one that is
        /// charging or already held for somebody else. Where no EVSE was
        /// named, the same goes for all of them together.
        ///
        /// A request repeating a reservation id replaces it, which is what a
        /// CSMS extending a reservation does.
        /// </remarks>
        public ReservationStatus Reserve(ReserveNowRequest  Request,
                                         DateTimeOffset     Now)
        {

            ExpireReservations();

            if (Request.ExpiryDate <= Now)
                return ReservationStatus.Rejected;

            var reservation = Reservation.From(Request, Now);

            if (Request.EVSEId.HasValue)
            {

                if (!evses.TryGetValue(Request.EVSEId.Value, out var evse))
                    return ReservationStatus.Rejected;

                if (!IsInService(evse, Request.ConnectorType))
                    return ReservationStatus.Unavailable;

                if (evse.IsCharging)
                    return ReservationStatus.Occupied;

                // Already held for somebody else. The same reservation id is
                // the same reservation being extended, and is allowed.
                if (reservations.Values.Any(other => other.EVSEId == Request.EVSEId &&
                                                     other.Id     != Request.Id))
                {
                    return ReservationStatus.Occupied;
                }

                if (Request.ConnectorType.HasValue &&
                    !evse.Connectors.Any(connector => connector.ConnectorType == Request.ConnectorType.Value))
                {
                    return ReservationStatus.Rejected;
                }

            }

            else
            {

                // None is taken where none is in service: waiting for somebody
                // to leave would not help.
                if (!evses.Values.Any(evse => IsInService(evse)))
                    return ReservationStatus.Unavailable;

                // A reservation for no EVSE in particular is a promise that one
                // will be free, so there has to be one that could be.
                var free = evses.Values.Count(evse => IsInService(evse) &&
                                                      !evse.IsCharging);

                var held = reservations.Values.Count(other => other.Id != Request.Id);

                if (free <= held)
                    return ReservationStatus.Occupied;

            }

            reservations[Request.Id] = reservation;

            Project(reservation.EVSEId);
            ReservationsChanged();

            return ReservationStatus.Accepted;

        }

        /// <summary>
        /// Let an outlet go again.
        /// </summary>
        public Boolean CancelReservation(Reservation_Id ReservationId)
        {

            if (!reservations.TryRemove(ReservationId, out var gone))
                return false;

            Project(gone.EVSEId);
            ReservationsChanged();

            return true;

        }

        /// <summary>
        /// Put a reservation back, as it was.
        /// </summary>
        /// <remarks>
        /// For carrying reservations across a rebuild of this node, which is
        /// what happens when the charging station around it is reconfigured.
        /// Not the same thing as <see cref="Reserve"/> and deliberately not
        /// validated the same way: this reservation was accepted once already,
        /// by this station, and whoever asked for it has been told so. Whether
        /// it still makes sense after the change is for the caller to decide -
        /// that is the only place that knows what the change was.
        /// </remarks>
        public void Restore(Reservation Reservation)
        {

            reservations[Reservation.Id] = Reservation;

            Project(Reservation.EVSEId);
            ReservationsChanged();

        }

        /// <summary>
        /// Let go of everything that has run out.
        /// </summary>
        private void ExpireReservations()
        {

            var now = Now;

            foreach (var expired in reservations.Values.Where(reservation => reservation.HasExpired(now)).ToArray())
                if (reservations.TryRemove(expired.Id, out _))
                    Project(expired.EVSEId);

        }

        /// <summary>
        /// Write the reservations of one EVSE onto the EVSE itself.
        /// </summary>
        /// <remarks>
        /// See the remarks on <see cref="reservations"/>: this is a projection
        /// and never a second opinion.
        /// </remarks>
        private void Project(EVSE_Id? EVSEId)
        {

            if (!EVSEId.HasValue || !evses.TryGetValue(EVSEId.Value, out var evse))
                return;

            var reservation = reservations.Values.FirstOrDefault(candidate => candidate.EVSEId == EVSEId);

            evse.IsReserved     = reservation is not null;
            evse.ReservationId  = reservation?.Id;

        }

        /// <summary>
        /// There is another reservation, or one of them is gone.
        /// </summary>
        protected virtual void ReservationsChanged()
        { }

        #endregion

        #region EVSEs

        public IEnumerable<ChargingStationEVSE> EVSEs
            => evses.Values;

        public Boolean TryGetEVSE(EVSE_Id EVSEId, [NotNullWhen(true)] out ChargingStationEVSE? EVSE)
            => evses.TryGetValue(EVSEId, out EVSE);


        /// <summary>
        /// Whether this charging station is in service as a whole. Its EVSEs and their connectors
        /// have an operational status of their own.
        /// </summary>
        public OperationalStatus AdminStatus { get; set; } = OperationalStatus.Operative;

        /// <summary>
        /// Whether somebody can charge at the given EVSE: the charging station, the EVSE and one of
        /// its connectors have to be in service - the one a cable is in, where there is one.
        /// </summary>
        /// <param name="EVSE">An EVSE of this charging station.</param>
        /// <param name="ConnectorType">The type of the connector, or null for any.</param>
        public Boolean IsInService(ChargingStationEVSE  EVSE,
                                   ConnectorType?       ConnectorType   = null)
        {

            if (AdminStatus      != OperationalStatus.Operative ||
                EVSE.AdminStatus != OperationalStatus.Operative)
            {
                return false;
            }

            var connectors = EVSE.Connectors.Where(connector => !ConnectorType.HasValue || connector.ConnectorType == ConnectorType.Value).ToArray();

            // What it does not have is not out of service.
            if (connectors.Length == 0)
                return true;

            return connectors.FirstOrDefault(connector => connector.IsPluggedIn) is ChargingStationConnector used
                       ? used.AdminStatus == OperationalStatus.Operative
                       : connectors.Any(connector => connector.AdminStatus == OperationalStatus.Operative);

        }



        private ChargingStationEVSE? AddEVSE(OperationalStatus                       AdminStatus,
                                             IEnumerable<ConnectorType>?             ConnectorTypes      = null,
                                             String?                                 MeterType           = null,
                                             String?                                 MeterSerialNumber   = null,
                                             String?                                 MeterPublicKey      = null,
                                             Byte?                                   SupplyPhases        = null,
                                             Watt?                                   MaxPower            = null
                                             //IEnumerable<ChargingStationConnector>?  Connectors          = null
                                             )
        {

            lock (evses)
            {

                var evse = new ChargingStationEVSE(
                               this,
                               EVSE_Id.Parse((Byte) (evses.Count + 1)),
                               AdminStatus,
                               ConnectorTypes,
                               MeterType,
                               MeterSerialNumber,
                               MeterPublicKey,
                               SupplyPhases,
                               MaxPower
                           );

                return evses.TryAdd(evse.Id, evse)
                           ? evse
                           : null;

            }

        }

        #endregion


        /// <summary>
        /// Add the given component, unless a component with the same name and instance is already there.
        /// </summary>
        /// <param name="Component">A component configuration.</param>
        public Boolean AddComponent(ComponentConfig Component)
        {

            // Whoever knows more about the time of this node comes first.
            if (Component is not ClockCtrlr &&
                String.Equals(Component.Name, nameof(ClockCtrlr), StringComparison.OrdinalIgnoreCase) &&
                GetComponentConfigs(nameof(ClockCtrlr)).Any(component => component is ClockCtrlr))
            {
                RemoveComponent(nameof(ClockCtrlr));
            }

            return OCPP.TryAddComponentConfig(Component);

        }

        /// <summary>
        /// Add the given component, unless a component with the same name and instance is already there,
        /// and return it.
        /// </summary>
        /// <param name="Component">A component configuration.</param>
        public T AddComponentX<T>(T Component)
            where T : ComponentConfig
        {

            OCPP.TryAddComponentConfig(Component);

            return Component;

        }

        /// <summary>
        /// Remove the component with the given name and instance, at the given EVSE if one is given.
        /// </summary>
        /// <param name="Name">The case insensitive name of the component.</param>
        /// <param name="Instance">The optional case insensitive instance of the component.</param>
        /// <param name="EVSE">The optional EVSE of the component.</param>
        public Boolean RemoveComponent(String   Name,
                                       String?  Instance   = null,
                                       EVSE?    EVSE       = null)

            => EVSE is null
                   ? OCPP.TryRemoveComponentConfig(Name, Instance)
                   : evses.TryGetValue(EVSE.Id, out var evse) &&
                     evse.ComponentConfigs.TryRemove(Name, Instance, EVSE, out _);


        public IEnumerable<ComponentConfig> GetComponentConfigs(String Name, EVSE? EVSE = null)
        {

            IEnumerable<ComponentConfig>? componentConfigList = null;

            if (EVSE is null)
                OCPP.TryGetComponentConfig(Name, out componentConfigList);

            else if (evses.TryGetValue(EVSE.Id, out var evse))
            {
                if (evse.ComponentConfigs.TryGet(Name, out var _componentConfigList))
                    componentConfigList = _componentConfigList;
            }

            return componentConfigList ?? [];

        }

        /// <summary>
        /// Let the given source make the instances of its components that a
        /// SetVariables request names and this charging station does not have
        /// yet - see <see cref="INewInstancesSource"/>.
        /// </summary>
        /// <param name="Source">A source of new instances.</param>
        public void AddNewInstancesSource(INewInstancesSource Source)
        {
            lock (newInstancesSources)
            {
                if (!newInstancesSources.Contains(Source))
                    newInstancesSources.Add(Source);
            }
        }

        /// <summary>
        /// The instance the given SetVariables request makes of the given
        /// component, from the first source of new instances of that component
        /// that makes one - or null where none does.
        /// </summary>
        /// <param name="Component">A component, with an instance this charging station does not have.</param>
        /// <param name="Request">The whole request.</param>
        public ComponentConfig? NewInstanceOf(Component            Component,
                                              SetVariablesRequest  Request)
        {

            INewInstancesSource[] sources;

            lock (newInstancesSources)
            {
                sources = [.. newInstancesSources];
            }

            return sources.Where (source => source.NewInstanceComponents.Contains(Component.Name, StringComparer.OrdinalIgnoreCase)).
                           Select(source => source.NewInstance(Component, Request)).
                           FirstOrDefault(made => made is not null);

        }

        /// <summary>
        /// All components of this charging station and of its EVSEs, as they are at this moment.
        /// </summary>
        public IEnumerable<ComponentConfig> AllComponentConfigs

            => [.. OCPP.ComponentConfigs,
                .. evses.Values.SelectMany(evse => evse.ComponentConfigs)];


        #region (Timer) DoMaintenance(State)

        protected override async Task DoMaintenanceAsync(Object? State)
        {

            //await base.DoMaintenanceAsync(State);

            foreach (var evse in EVSEs)
                await evse.DoMaintenanceAsync(this, State);

            RetryOfflineQueue();
            CheckMonitorsInTime();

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
                   nameof(ChargingStationEVSE),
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
