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

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;

using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.NetworkingNode;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.WebSockets;
using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.LC
{

    /// <summary>
    /// Extension methods for all local controllers.
    /// </summary>
    public static class ILocalControllerNodeExtensions
    {

        #region as Charging Station

        #region SendBootNotification                  (BootReason, ...)

        /// <summary>
        /// Send a boot notification to the given local controller (default: CSMS).
        /// </summary>
        /// <param name="BootReason">The the reason for sending this boot notification to the CSMS.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<BootNotificationResponse>

            SendBootNotification(this ILocalControllerNode     LocalController,

                                 BootReason                    BootReason,

                                 CustomData?                   CustomData            = null,

                                 SourceRouting?                Destination           = null,
                                 NetworkPath?                  NetworkPath           = null,

                                 IEnumerable<KeyPair>?         SignKeys              = null,
                                 IEnumerable<SignInfo>?        SignInfos             = null,
                                 IEnumerable<Signature>?       Signatures            = null,

                                 Request_Id?                   RequestId             = null,
                                 DateTimeOffset?               RequestTimestamp      = null,
                                 TimeSpan?                     RequestTimeout        = null,
                                 EventTracking_Id?             EventTrackingId       = null,
                                 SerializationFormats?         SerializationFormat   = null,
                                 CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.BootNotification(
                       new BootNotificationRequest(

                           Destination ?? SourceRouting.CSMS,

                           new ChargingStation(
                               LocalController.Model,
                               LocalController.VendorName,
                               LocalController.SerialNumber,
                               LocalController.SoftwareVersion,
                               LocalController.Modem,
                               LocalController.CustomData
                           ),
                           BootReason,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region SendFirmwareStatusNotification        (Status, ...)

        /// <summary>
        /// Send a firmware status notification to the CSMS.
        /// </summary>
        /// <param name="Status">The status of the firmware installation.</param>
        /// <param name="UpdateFirmwareRequestId">The (optional) request id that was provided in the UpdateFirmwareRequest that started this firmware update.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<FirmwareStatusNotificationResponse>

            SendFirmwareStatusNotification(this ILocalControllerNode     LocalController,

                                           FirmwareStatus                Status,
                                           Int64?                        UpdateFirmwareRequestId   = null,

                                           CustomData?                   CustomData                = null,

                                           SourceRouting?                Destination               = null,
                                           NetworkPath?                  NetworkPath               = null,

                                           IEnumerable<KeyPair>?         SignKeys                  = null,
                                           IEnumerable<SignInfo>?        SignInfos                 = null,
                                           IEnumerable<Signature>?       Signatures                = null,

                                           Request_Id?                   RequestId                 = null,
                                           DateTimeOffset?               RequestTimestamp          = null,
                                           TimeSpan?                     RequestTimeout            = null,
                                           EventTracking_Id?             EventTrackingId           = null,
                                           SerializationFormats?         SerializationFormat       = null,
                                           CancellationToken             CancellationToken         = default)


                => LocalController.OCPP.OUT.FirmwareStatusNotification(
                       new FirmwareStatusNotificationRequest(

                           Destination ?? SourceRouting.CSMS,

                           Status,
                           UpdateFirmwareRequestId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region SendPublishFirmwareStatusNotification (Status, PublishFirmwareStatusNotificationRequestId, DownloadLocations, ...)

        /// <summary>
        /// Send a publish firmware status notification to the CSMS.
        /// </summary>
        /// <param name="Status">The progress status of the publish firmware request.</param>
        /// <param name="PublishFirmwareStatusNotificationRequestId">The optional unique identification of the publish firmware status notification request.</param>
        /// <param name="DownloadLocations">The optional enumeration of downstream firmware download locations for all attached charging stations.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<PublishFirmwareStatusNotificationResponse>

            SendPublishFirmwareStatusNotification(this ILocalControllerNode     LocalController,

                                                  PublishFirmwareStatus         Status,
                                                  Int32?                        PublishFirmwareStatusNotificationRequestId,
                                                  IEnumerable<URL>?             DownloadLocations,

                                                  CustomData?                   CustomData            = null,

                                                  SourceRouting?                Destination           = null,
                                                  NetworkPath?                  NetworkPath           = null,

                                                  IEnumerable<KeyPair>?         SignKeys              = null,
                                                  IEnumerable<SignInfo>?        SignInfos             = null,
                                                  IEnumerable<Signature>?       Signatures            = null,

                                                  Request_Id?                   RequestId             = null,
                                                  DateTimeOffset?               RequestTimestamp      = null,
                                                  TimeSpan?                     RequestTimeout        = null,
                                                  EventTracking_Id?             EventTrackingId       = null,
                                                  SerializationFormats?         SerializationFormat   = null,
                                                  CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.PublishFirmwareStatusNotification(
                       new PublishFirmwareStatusNotificationRequest(

                           Destination ?? SourceRouting.CSMS,

                           Status,
                           PublishFirmwareStatusNotificationRequestId,
                           DownloadLocations,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region SendHeartbeat                         (...)

        /// <summary>
        /// Send a heartbeat.
        /// </summary>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<HeartbeatResponse>

            SendHeartbeat(this ILocalControllerNode     LocalController,

                          CustomData?                   CustomData            = null,

                          SourceRouting?                Destination           = null,
                          NetworkPath?                  NetworkPath           = null,

                          IEnumerable<KeyPair>?         SignKeys              = null,
                          IEnumerable<SignInfo>?        SignInfos             = null,
                          IEnumerable<Signature>?       Signatures            = null,

                          Request_Id?                   RequestId             = null,
                          DateTimeOffset?               RequestTimestamp      = null,
                          TimeSpan?                     RequestTimeout        = null,
                          EventTracking_Id?             EventTrackingId       = null,
                          SerializationFormats?         SerializationFormat   = null,
                          CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.Heartbeat(
                       new HeartbeatRequest(

                           Destination ?? SourceRouting.CSMS,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region NotifyEvent                           (GeneratedAt, SequenceNumber, EventData, ToBeContinued = null, ...)

        /// <summary>
        /// Notify about an event.
        /// </summary>
        /// <param name="GeneratedAt">The timestamp of the moment this message was generated at the charging station.</param>
        /// <param name="SequenceNumber">The sequence number of this message. First message starts at 0.</param>
        /// <param name="EventData">The enumeration of event data.</param>
        /// <param name="ToBeContinued">The optional "to be continued" indicator whether another part of the monitoring data follows in an upcoming NotifyCustomerInformationRequest message. Default value when omitted is false.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<NotifyEventResponse>

            NotifyEvent(this ILocalControllerNode     LocalController,

                        DateTime                      GeneratedAt,
                        UInt32                        SequenceNumber,
                        IEnumerable<EventData>        EventData,
                        Boolean?                      ToBeContinued         = null,

                        CustomData?                   CustomData            = null,

                        SourceRouting?                Destination           = null,
                        NetworkPath?                  NetworkPath           = null,

                        IEnumerable<KeyPair>?         SignKeys              = null,
                        IEnumerable<SignInfo>?        SignInfos             = null,
                        IEnumerable<Signature>?       Signatures            = null,

                        Request_Id?                   RequestId             = null,
                        DateTimeOffset?               RequestTimestamp      = null,
                        TimeSpan?                     RequestTimeout        = null,
                        EventTracking_Id?             EventTrackingId       = null,
                        SerializationFormats?         SerializationFormat   = null,
                        CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.NotifyEvent(
                       new NotifyEventRequest(

                           Destination ?? SourceRouting.CSMS,

                           GeneratedAt,
                           SequenceNumber,
                           EventData,
                           ToBeContinued,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region SendSecurityEventNotification         (Type, Timestamp, TechInfo = null, TechInfo = null, ...)

        /// <summary>
        /// Send a security event notification.
        /// </summary>
        /// <param name="Type">Type of the security event.</param>
        /// <param name="Timestamp">The timestamp of the security event.</param>
        /// <param name="TechInfo">Optional additional information about the occurred security event.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<SecurityEventNotificationResponse>

            SendSecurityEventNotification(this ILocalControllerNode     LocalController,

                                          SecurityEventType             Type,
                                          DateTime                      Timestamp,
                                          String?                       TechInfo              = null,

                                          CustomData?                   CustomData            = null,

                                          SourceRouting?                Destination           = null,
                                          NetworkPath?                  NetworkPath           = null,

                                          IEnumerable<KeyPair>?         SignKeys              = null,
                                          IEnumerable<SignInfo>?        SignInfos             = null,
                                          IEnumerable<Signature>?       Signatures            = null,

                                          Request_Id?                   RequestId             = null,
                                          DateTimeOffset?               RequestTimestamp      = null,
                                          TimeSpan?                     RequestTimeout        = null,
                                          EventTracking_Id?             EventTrackingId       = null,
                                          SerializationFormats?         SerializationFormat   = null,
                                          CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.SecurityEventNotification(
                       new SecurityEventNotificationRequest(

                           Destination ?? SourceRouting.CSMS,

                           Type,
                           Timestamp,
                           TechInfo,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region NotifyReport                          (SequenceNumber, GeneratedAt, ReportData, ...)

        /// <summary>
        /// Notify about a report.
        /// </summary>
        /// <param name="NotifyReportRequestId">The unique identification of the notify report request.</param>
        /// <param name="SequenceNumber">The sequence number of this message. First message starts at 0.</param>
        /// <param name="GeneratedAt">The timestamp of the moment this message was generated at the charging station.</param>
        /// <param name="ReportData">The enumeration of report data. A single report data element contains only the component, variable and variable report data that caused the event.</param>
        /// <param name="ToBeContinued">The optional "to be continued" indicator whether another part of the report follows in an upcoming NotifyReportRequest message. Default value when omitted is false.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<NotifyReportResponse>

            NotifyReport(this ILocalControllerNode     LocalController,

                         Int32                         NotifyReportRequestId,
                         UInt32                        SequenceNumber,
                         DateTime                      GeneratedAt,
                         IEnumerable<ReportData>       ReportData,
                         Boolean?                      ToBeContinued         = null,

                         CustomData?                   CustomData            = null,

                         SourceRouting?                Destination           = null,
                         NetworkPath?                  NetworkPath           = null,

                         IEnumerable<KeyPair>?         SignKeys              = null,
                         IEnumerable<SignInfo>?        SignInfos             = null,
                         IEnumerable<Signature>?       Signatures            = null,

                         Request_Id?                   RequestId             = null,
                         DateTimeOffset?               RequestTimestamp      = null,
                         TimeSpan?                     RequestTimeout        = null,
                         EventTracking_Id?             EventTrackingId       = null,
                         SerializationFormats?         SerializationFormat   = null,
                         CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.NotifyReport(
                       new NotifyReportRequest(

                           Destination ?? SourceRouting.CSMS,

                           NotifyReportRequestId,
                           SequenceNumber,
                           GeneratedAt,
                           ReportData,
                           ToBeContinued,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region NotifyMonitoringReport                (NotifyMonitoringReportRequestId, SequenceNumber, GeneratedAt, MonitoringData, ToBeContinued = null, ...)

        /// <summary>
        /// Notify about a monitoring report.
        /// </summary>
        /// <param name="NotifyMonitoringReportRequestId">The unique identification of the notify monitoring report request.</param>
        /// <param name="SequenceNumber">The sequence number of this message. First message starts at 0.</param>
        /// <param name="GeneratedAt">The timestamp of the moment this message was generated at the charging station.</param>
        /// <param name="MonitoringData">The enumeration of event data. A single event data element contains only the component, variable and variable monitoring data that caused the event.</param>
        /// <param name="ToBeContinued">The optional "to be continued" indicator whether another part of the monitoring data follows in an upcoming NotifyCustomerInformationRequest message. Default value when omitted is false.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<NotifyMonitoringReportResponse>

            NotifyMonitoringReport(this ILocalControllerNode     LocalController,

                                   Int32                         NotifyMonitoringReportRequestId,
                                   UInt32                        SequenceNumber,
                                   DateTime                      GeneratedAt,
                                   IEnumerable<MonitoringData>   MonitoringData,
                                   Boolean?                      ToBeContinued         = null,

                                   CustomData?                   CustomData            = null,

                                   SourceRouting?                Destination           = null,
                                   NetworkPath?                  NetworkPath           = null,

                                   IEnumerable<KeyPair>?         SignKeys              = null,
                                   IEnumerable<SignInfo>?        SignInfos             = null,
                                   IEnumerable<Signature>?       Signatures            = null,

                                   Request_Id?                   RequestId             = null,
                                   DateTimeOffset?               RequestTimestamp      = null,
                                   TimeSpan?                     RequestTimeout        = null,
                                   EventTracking_Id?             EventTrackingId       = null,
                                   SerializationFormats?         SerializationFormat   = null,
                                   CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.NotifyMonitoringReport(
                       new NotifyMonitoringReportRequest(

                           Destination ?? SourceRouting.CSMS,

                           NotifyMonitoringReportRequestId,
                           SequenceNumber,
                           GeneratedAt,
                           MonitoringData,
                           ToBeContinued,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region SendLogStatusNotification             (Status, LogRequestId = null, ...)

        /// <summary>
        /// Send a log status notification.
        /// </summary>
        /// <param name="Status">The status of the log upload.</param>
        /// <param name="LogRequestId">The optional request id that was provided in the GetLog request that started this log upload.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<LogStatusNotificationResponse>

            SendLogStatusNotification(this ILocalControllerNode     LocalController,

                                      UploadLogStatus               Status,
                                      Int32?                        LogRequestId          = null,

                                      CustomData?                   CustomData            = null,

                                      SourceRouting?                Destination           = null,
                                      NetworkPath?                  NetworkPath           = null,

                                      IEnumerable<KeyPair>?         SignKeys              = null,
                                      IEnumerable<SignInfo>?        SignInfos             = null,
                                      IEnumerable<Signature>?       Signatures            = null,

                                      Request_Id?                   RequestId             = null,
                                      DateTimeOffset?               RequestTimestamp      = null,
                                      TimeSpan?                     RequestTimeout        = null,
                                      EventTracking_Id?             EventTrackingId       = null,
                                      SerializationFormats?         SerializationFormat   = null,
                                      CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.LogStatusNotification(
                       new LogStatusNotificationRequest(

                           Destination ?? SourceRouting.CSMS,

                           Status,
                           LogRequestId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion


        #region SendCertificateSigningRequest         (SignCertificateRequestId, CSR, CertificateType = null, ...)

        /// <summary>
        /// Send a heartbeat.
        /// </summary>
        /// <param name="SignCertificateRequestId">A sign certificate request identification.</param>
        /// <param name="CSR">The PEM encoded RFC 2986 certificate signing request (CSR) [max 5500].</param>
        /// <param name="CertificateType">Whether the certificate is to be used for both the 15118 connection (if implemented) and the charging station to central system (CSMS) connection.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<SignCertificateResponse>

            SendCertificateSigningRequest(this ILocalControllerNode     LocalController,

                                          Int32?                        SignCertificateRequestId,
                                          String                        CSR,
                                          CertificateSigningUse?        CertificateType       = null,
                                          CertificateHashData?          HashRootCertificate   = null,

                                          CustomData?                   CustomData            = null,

                                          SourceRouting?                Destination           = null,
                                          NetworkPath?                  NetworkPath           = null,

                                          IEnumerable<KeyPair>?         SignKeys              = null,
                                          IEnumerable<SignInfo>?        SignInfos             = null,
                                          IEnumerable<Signature>?       Signatures            = null,

                                          Request_Id?                   RequestId             = null,
                                          DateTimeOffset?               RequestTimestamp      = null,
                                          TimeSpan?                     RequestTimeout        = null,
                                          EventTracking_Id?             EventTrackingId       = null,
                                          SerializationFormats?         SerializationFormat   = null,
                                          CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.SignCertificate(
                       new SignCertificateRequest(

                           Destination ?? SourceRouting.CSMS,

                           SignCertificateRequestId,
                           CSR,
                           CertificateType,
                           HashRootCertificate,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region Get15118EVCertificate                 (ISO15118SchemaVersion, CertificateAction, EXIRequest, ...)

        /// <summary>
        /// Get an ISO 15118 contract certificate.
        /// </summary>
        /// <param name="ISO15118SchemaVersion">ISO/IEC 15118 schema version used for the session between charging station and electric vehicle. Required for parsing the EXI data stream within the central system.</param>
        /// <param name="CertificateAction">Whether certificate needs to be installed or updated.</param>
        /// <param name="EXIRequest">Base64 encoded certificate installation request from the electric vehicle. [max 5600]</param>
        /// <param name="MaximumContractCertificateChains">Optional number of contracts that EV wants to install at most.</param>
        /// <param name="PrioritizedEMAIds">An optional enumeration of eMA Ids that have priority in case more contracts than maximumContractCertificateChains are available.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<Get15118EVCertificateResponse>

            Get15118EVCertificate(this ILocalControllerNode     LocalController,

                                  ISO15118SchemaVersion         ISO15118SchemaVersion,
                                  CertificateAction             CertificateAction,
                                  EXIData                       EXIRequest,
                                  UInt32?                       MaximumContractCertificateChains   = 1,
                                  IEnumerable<EMA_Id>?          PrioritizedEMAIds                  = null,

                                  CustomData?                   CustomData                         = null,

                                  SourceRouting?                Destination                        = null,
                                  NetworkPath?                  NetworkPath                        = null,

                                  IEnumerable<KeyPair>?         SignKeys                           = null,
                                  IEnumerable<SignInfo>?        SignInfos                          = null,
                                  IEnumerable<Signature>?       Signatures                         = null,

                                  Request_Id?                   RequestId                          = null,
                                  DateTimeOffset?               RequestTimestamp                   = null,
                                  TimeSpan?                     RequestTimeout                     = null,
                                  EventTracking_Id?             EventTrackingId                    = null,
                                  SerializationFormats?         SerializationFormat                = null,
                                  CancellationToken             CancellationToken                  = default)


                => LocalController.OCPP.OUT.Get15118EVCertificate(
                       new Get15118EVCertificateRequest(

                           Destination ?? SourceRouting.CSMS,

                           ISO15118SchemaVersion,
                           CertificateAction,
                           EXIRequest,
                           MaximumContractCertificateChains,
                           PrioritizedEMAIds,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region GetCertificateStatus                  (OCSPRequestData, ...)

        /// <summary>
        /// Get the status of a certificate.
        /// </summary>
        /// <param name="OCSPRequestData">The certificate of which the status is requested.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<GetCertificateStatusResponse>

            GetCertificateStatus(this ILocalControllerNode     LocalController,

                                 OCSPRequestData               OCSPRequestData,

                                 CustomData?                   CustomData            = null,

                                 SourceRouting?                Destination           = null,
                                 NetworkPath?                  NetworkPath           = null,

                                 IEnumerable<KeyPair>?         SignKeys              = null,
                                 IEnumerable<SignInfo>?        SignInfos             = null,
                                 IEnumerable<Signature>?       Signatures            = null,

                                 Request_Id?                   RequestId             = null,
                                 DateTimeOffset?               RequestTimestamp      = null,
                                 TimeSpan?                     RequestTimeout        = null,
                                 EventTracking_Id?             EventTrackingId       = null,
                                 SerializationFormats?         SerializationFormat   = null,
                                 CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.GetCertificateStatus(
                       new GetCertificateStatusRequest(

                           Destination ?? SourceRouting.CSMS,

                           OCSPRequestData,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region GetCRLRequest                         (GetCRLRequestId, CertificateHashData, ...)

        ///// <summary>
        ///// Get a certificate revocation list from CSMS for the specified certificate.
        ///// </summary>
        ///// 
        ///// <param name="GetCRLRequestId">The identification of this request.</param>
        ///// <param name="CertificateHashData">Certificate hash data.</param>
        ///// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        ///// 
        ///// <param name="RequestId">An optional request identification.</param>
        ///// <param name="RequestTimestamp">An optional request timestamp.</param>
        ///// <param name="RequestTimeout">An optional timeout for this request.</param>
        ///// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        ///// <param name="CancellationToken">An optional token to cancel this request.</param>
        //public static Task<GetCRLResponse>

        //    GetCRLRequest(this ILocalControllerNode     LocalController,

        //                  UInt32                        GetCRLRequestId,
        //                  CertificateHashData           CertificateHashData,

        //                  CustomData?                   CustomData            = null,

        //                  SourceRouting?                Destination           = null,
        //                  NetworkPath?                  NetworkPath           = null,

        //                  IEnumerable<KeyPair>?         SignKeys              = null,
        //                  IEnumerable<SignInfo>?        SignInfos             = null,
        //                  IEnumerable<Signature>?       Signatures            = null,

        //                  Request_Id?                   RequestId             = null,
        //                  DateTimeOffset?               RequestTimestamp      = null,
        //                  TimeSpan?                     RequestTimeout        = null,
        //                  EventTracking_Id?             EventTrackingId       = null,
        //                  SerializationFormats?         SerializationFormat   = null,
        //                  CancellationToken             CancellationToken     = default)


        //        => LocalController.OCPP.OUT.GetCRL(
        //               new GetCRLRequest(

        //                   Destination ?? SourceRouting.CSMS,

        //                   GetCRLRequestId,
        //                   CertificateHashData,

        //                   SignKeys,
        //                   SignInfos,
        //                   Signatures,

        //                   CustomData,

        //                   RequestId        ?? LocalController.OCPP.NextRequestId,
        //                   RequestTimestamp ?? LocalController.Now,
        //                   RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
        //                   EventTrackingId  ?? EventTracking_Id.New,
        //                   NetworkPath      ?? NetworkPath.From(LocalController.Id),
        //                   SerializationFormat,
        //                   CancellationToken

        //               )
        //           );

        #endregion


        #region SendReservationStatusUpdate           (ReservationId, ReservationUpdateStatus, ...)

        /// <summary>
        /// Send a reservation status update.
        /// </summary>
        /// <param name="ReservationId">The unique identification of the transaction to update.</param>
        /// <param name="ReservationUpdateStatus">The updated reservation status.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<ReservationStatusUpdateResponse>

            SendReservationStatusUpdate(this ILocalControllerNode     LocalController,

                                        Reservation_Id                ReservationId,
                                        ReservationUpdateStatus       ReservationUpdateStatus,

                                        CustomData?                   CustomData            = null,

                                        SourceRouting?                Destination           = null,
                                        NetworkPath?                  NetworkPath           = null,

                                        IEnumerable<KeyPair>?         SignKeys              = null,
                                        IEnumerable<SignInfo>?        SignInfos             = null,
                                        IEnumerable<Signature>?       Signatures            = null,

                                        Request_Id?                   RequestId             = null,
                                        DateTimeOffset?               RequestTimestamp      = null,
                                        TimeSpan?                     RequestTimeout        = null,
                                        EventTracking_Id?             EventTrackingId       = null,
                                        SerializationFormats?         SerializationFormat   = null,
                                        CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.ReservationStatusUpdate(
                       new ReservationStatusUpdateRequest(

                           Destination ?? SourceRouting.CSMS,

                           ReservationId,
                           ReservationUpdateStatus,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region Authorize                             (IdToken, CertificateChain = null, ISO15118CertificateHashData = null, ...)

        /// <summary>
        /// Authorize the given token.
        /// </summary>
        /// <param name="IdToken">The identifier that needs to be authorized.</param>
        /// <param name="CertificateChain">The X.509 certificate chain presented by EV and encoded in PEM format. Order of certificates in chain is from leaf up to (but excluding) root certificate. Only needed in case of central contract validation when Charging Station cannot validate the contract certificate (PEM format).</param>
        /// <param name="ISO15118CertificateHashData">Optional information to verify the electric vehicle/user contract certificate via OCSP.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<AuthorizeResponse>

            Authorize(this ILocalControllerNode      LocalController,

                      IdToken                        IdToken,
                      OCPP.CertificateChain?         CertificateChain              = null,
                      IEnumerable<OCSPRequestData>?  ISO15118CertificateHashData   = null,

                      CustomData?                    CustomData                    = null,

                      SourceRouting?                 Destination                   = null,
                      NetworkPath?                   NetworkPath                   = null,

                      IEnumerable<KeyPair>?          SignKeys                      = null,
                      IEnumerable<SignInfo>?         SignInfos                     = null,
                      IEnumerable<Signature>?        Signatures                    = null,

                      Request_Id?                    RequestId                     = null,
                      DateTimeOffset?                RequestTimestamp              = null,
                      TimeSpan?                      RequestTimeout                = null,
                      EventTracking_Id?              EventTrackingId               = null,
                      SerializationFormats?          SerializationFormat           = null,
                      CancellationToken              CancellationToken             = default)


                => LocalController.OCPP.OUT.Authorize(
                       new AuthorizeRequest(

                           Destination ?? SourceRouting.CSMS,

                           IdToken,
                           CertificateChain,
                           ISO15118CertificateHashData,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region NotifyEVChargingNeeds                 (EVSEId, ChargingNeeds, ReceivedTimestamp = null, MaxScheduleTuples = null, ...)

        /// <summary>
        /// Notify about EV charging needs.
        /// </summary>
        /// <param name="EVSEId">The EVSE and connector to which the EV is connected to.</param>
        /// <param name="ChargingNeeds">The characteristics of the energy delivery required.</param>
        /// <param name="ReceivedTimestamp">An optional timestamp when the EV charging needs had been received, e.g. when the charging station was offline.</param>
        /// <param name="MaxScheduleTuples">The optional maximum number of schedule tuples per schedule the car supports.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<NotifyEVChargingNeedsResponse>

            NotifyEVChargingNeeds(this ILocalControllerNode     LocalController,

                                  EVSE_Id                       EVSEId,
                                  ChargingNeeds                 ChargingNeeds,
                                  DateTimeOffset?               ReceivedTimestamp     = null,
                                  UInt16?                       MaxScheduleTuples     = null,

                                  CustomData?                   CustomData            = null,

                                  SourceRouting?                Destination           = null,
                                  NetworkPath?                  NetworkPath           = null,

                                  IEnumerable<KeyPair>?         SignKeys              = null,
                                  IEnumerable<SignInfo>?        SignInfos             = null,
                                  IEnumerable<Signature>?       Signatures            = null,

                                  Request_Id?                   RequestId             = null,
                                  DateTimeOffset?               RequestTimestamp      = null,
                                  TimeSpan?                     RequestTimeout        = null,
                                  EventTracking_Id?             EventTrackingId       = null,
                                  SerializationFormats?         SerializationFormat   = null,
                                  CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.NotifyEVChargingNeeds(
                       new NotifyEVChargingNeedsRequest(

                           Destination ?? SourceRouting.CSMS,

                           EVSEId,
                           ChargingNeeds,
                           ReceivedTimestamp,
                           MaxScheduleTuples,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region SendTransactionEvent                  (EventType, Timestamp, TriggerReason, SequenceNumber, TransactionInfo, ...)

        /// <summary>
        /// Send a transaction event.
        /// </summary>
        /// <param name="EventType">The type of this transaction event. The first event of a transaction SHALL be of type "started", the last of type "ended". All others should be of type "updated".</param>
        /// <param name="Timestamp">The timestamp at which this transaction event occurred.</param>
        /// <param name="TriggerReason">The reason the charging station sends this message.</param>
        /// <param name="SequenceNumber">This incremental sequence number, helps to determine whether all messages of a transaction have been received.</param>
        /// <param name="TransactionInfo">Transaction related information.</param>
        /// 
        /// <param name="Offline">An optional indication whether this transaction event happened when the charging station was offline.</param>
        /// <param name="NumberOfPhasesUsed">An optional numer of electrical phases used, when the charging station is able to report it.</param>
        /// <param name="CableMaxCurrent">An optional maximum current of the connected cable in amperes.</param>
        /// <param name="ReservationId">An optional unqiue reservation identification of the reservation that terminated as a result of this transaction.</param>
        /// <param name="IdToken">An optional identification token for which a transaction has to be/was started.</param>
        /// <param name="EVSE">An optional indication of the EVSE (and connector) used.</param>
        /// <param name="MeterValues">An optional enumeration of meter values.</param>
        /// <param name="PreconditioningStatus">The optional current status of the battery management system within the EV.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<TransactionEventResponse>

            SendTransactionEvent(this ILocalControllerNode     LocalController,

                                 TransactionEvents             EventType,
                                 DateTime                      Timestamp,
                                 TriggerReason                 TriggerReason,
                                 UInt32                        SequenceNumber,
                                 Transaction                   TransactionInfo,

                                 Boolean?                      Offline                 = null,
                                 Byte?                         NumberOfPhasesUsed      = null,
                                 Ampere?                       CableMaxCurrent         = null,
                                 Reservation_Id?               ReservationId           = null,
                                 IdToken?                      IdToken                 = null,
                                 EVSE?                         EVSE                    = null,
                                 IEnumerable<MeterValue>?      MeterValues             = null,
                                 PreconditioningStatus?        PreconditioningStatus   = null,

                                 CustomData?                   CustomData              = null,

                                 SourceRouting?                Destination             = null,
                                 NetworkPath?                  NetworkPath             = null,

                                 IEnumerable<KeyPair>?         SignKeys                = null,
                                 IEnumerable<SignInfo>?        SignInfos               = null,
                                 IEnumerable<Signature>?       Signatures              = null,

                                 Request_Id?                   RequestId               = null,
                                 DateTimeOffset?               RequestTimestamp        = null,
                                 TimeSpan?                     RequestTimeout          = null,
                                 EventTracking_Id?             EventTrackingId         = null,
                                 SerializationFormats?         SerializationFormat     = null,
                                 CancellationToken             CancellationToken       = default)


                => LocalController.OCPP.OUT.TransactionEvent(
                       new TransactionEventRequest(

                           Destination ?? SourceRouting.CSMS,

                           EventType,
                           Timestamp,
                           TriggerReason,
                           SequenceNumber,
                           TransactionInfo,

                           Offline,
                           NumberOfPhasesUsed,
                           CableMaxCurrent,
                           ReservationId,
                           IdToken,
                           EVSE,
                           MeterValues,
                           PreconditioningStatus,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region SendStatusNotification                (EVSEId, ConnectorId, Timestamp, Status, ...)

        /// <summary>
        /// Send a status notification for the given connector.
        /// </summary>
        /// <param name="EVSEId">The identification of the EVSE to which the connector belongs for which the the status is reported.</param>
        /// <param name="ConnectorId">The identification of the connector within the EVSE for which the status is reported.</param>
        /// <param name="Timestamp">The time for which the status is reported.</param>
        /// <param name="Status">The current status of the connector.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<StatusNotificationResponse>

            SendStatusNotification(this ILocalControllerNode     LocalController,

                                   EVSE_Id                       EVSEId,
                                   Connector_Id                  ConnectorId,
                                   DateTime                      Timestamp,
                                   ConnectorStatus               Status,

                                   CustomData?                   CustomData            = null,

                                   SourceRouting?                Destination           = null,
                                   NetworkPath?                  NetworkPath           = null,

                                   IEnumerable<KeyPair>?         SignKeys              = null,
                                   IEnumerable<SignInfo>?        SignInfos             = null,
                                   IEnumerable<Signature>?       Signatures            = null,

                                   Request_Id?                   RequestId             = null,
                                   DateTimeOffset?               RequestTimestamp      = null,
                                   TimeSpan?                     RequestTimeout        = null,
                                   EventTracking_Id?             EventTrackingId       = null,
                                   SerializationFormats?         SerializationFormat   = null,
                                   CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.StatusNotification(
                       new StatusNotificationRequest(

                           Destination ?? SourceRouting.CSMS,

                           Timestamp,
                           Status,
                           EVSEId,
                           ConnectorId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region SendMeterValues                       (EVSEId, MeterValues, ...)

        /// <summary>
        /// Send a meter values for the given connector.
        /// </summary>
        /// <param name="EVSEId">The EVSE identification at the charging station.</param>
        /// <param name="MeterValues">The sampled meter values with timestamps.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<MeterValuesResponse>

            SendMeterValues(this ILocalControllerNode     LocalController,

                            EVSE_Id                       EVSEId, // 0 => main power meter; 1 => first EVSE
                            IEnumerable<MeterValue>       MeterValues,

                            CustomData?                   CustomData            = null,

                            SourceRouting?                Destination           = null,
                            NetworkPath?                  NetworkPath           = null,

                            IEnumerable<KeyPair>?         SignKeys              = null,
                            IEnumerable<SignInfo>?        SignInfos             = null,
                            IEnumerable<Signature>?       Signatures            = null,

                            Request_Id?                   RequestId             = null,
                            DateTimeOffset?               RequestTimestamp      = null,
                            TimeSpan?                     RequestTimeout        = null,
                            EventTracking_Id?             EventTrackingId       = null,
                            SerializationFormats?         SerializationFormat   = null,
                            CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.MeterValues(
                       new MeterValuesRequest(

                           Destination ?? SourceRouting.CSMS,

                           EVSEId,
                           MeterValues,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region NotifyChargingLimit                   (ChargingLimit, ChargingSchedules, EVSEId = null, ...)

        /// <summary>
        /// Notify about a charging limit.
        /// </summary>
        /// <param name="ChargingLimit">The charging limit, its source and whether it is grid critical.</param>
        /// <param name="ChargingSchedules">Limits for the available power or current over time, as set by the external source.</param>
        /// <param name="EVSEId">An optional EVSE identification, when the charging schedule contained in this notification applies to an EVSE.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<NotifyChargingLimitResponse>

            NotifyChargingLimit(this ILocalControllerNode      LocalController,

                                ChargingLimit                  ChargingLimit,
                                IEnumerable<ChargingSchedule>  ChargingSchedules,
                                EVSE_Id?                       EVSEId                = null,

                                CustomData?                    CustomData            = null,

                                SourceRouting?                 Destination           = null,
                                NetworkPath?                   NetworkPath           = null,

                                IEnumerable<KeyPair>?          SignKeys              = null,
                                IEnumerable<SignInfo>?         SignInfos             = null,
                                IEnumerable<Signature>?        Signatures            = null,

                                Request_Id?                    RequestId             = null,
                                DateTimeOffset?                RequestTimestamp      = null,
                                TimeSpan?                      RequestTimeout        = null,
                                EventTracking_Id?              EventTrackingId       = null,
                                SerializationFormats?          SerializationFormat   = null,
                                CancellationToken              CancellationToken     = default)


                => LocalController.OCPP.OUT.NotifyChargingLimit(
                       new NotifyChargingLimitRequest(

                           Destination ?? SourceRouting.CSMS,

                           ChargingLimit,
                           ChargingSchedules,
                           EVSEId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region SendClearedChargingLimit              (ChargingLimitSource, EVSEId, ...)

        /// <summary>
        /// Send a heartbeat.
        /// </summary>
        /// <param name="ChargingLimitSource">A source of the charging limit.</param>
        /// <param name="EVSEId">An optional EVSE identification.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<ClearedChargingLimitResponse>

            SendClearedChargingLimit(this ILocalControllerNode     LocalController,

                                     ChargingLimitSource           ChargingLimitSource,
                                     EVSE_Id?                      EVSEId,

                                     CustomData?                   CustomData            = null,

                                     SourceRouting?                Destination           = null,
                                     NetworkPath?                  NetworkPath           = null,

                                     IEnumerable<KeyPair>?         SignKeys              = null,
                                     IEnumerable<SignInfo>?        SignInfos             = null,
                                     IEnumerable<Signature>?       Signatures            = null,

                                     Request_Id?                   RequestId             = null,
                                     DateTimeOffset?               RequestTimestamp      = null,
                                     TimeSpan?                     RequestTimeout        = null,
                                     EventTracking_Id?             EventTrackingId       = null,
                                     SerializationFormats?         SerializationFormat   = null,
                                     CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.ClearedChargingLimit(
                       new ClearedChargingLimitRequest(

                           Destination ?? SourceRouting.CSMS,

                           ChargingLimitSource,
                           EVSEId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region ReportChargingProfiles                (ReportChargingProfilesRequestId, ChargingLimitSource, EVSEId, ChargingProfiles, ToBeContinued = null, ...)

        /// <summary>
        /// Report about all charging profiles.
        /// </summary>
        /// <param name="ReportChargingProfilesRequestId">The request identification used to match the GetChargingProfilesRequest message with the resulting ReportChargingProfilesRequest messages. When the CSMS provided a requestId in the GetChargingProfilesRequest, this field SHALL contain the same value.</param>
        /// <param name="ChargingLimitSource">The source that has installed this charging profile.</param>
        /// <param name="EVSEId">The evse to which the charging profile applies. If evseId = 0, the message contains an overall limit for the charging station.</param>
        /// <param name="ChargingProfiles">The enumeration of charging profiles.</param>
        /// <param name="ToBeContinued">The optional "to be continued" indicator whether another part of the charging profiles follows. Default value when omitted is false.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<ReportChargingProfilesResponse>

            ReportChargingProfiles(this ILocalControllerNode     LocalController,

                                   Int32                         ReportChargingProfilesRequestId,
                                   ChargingLimitSource           ChargingLimitSource,
                                   EVSE_Id                       EVSEId,
                                   IEnumerable<ChargingProfile>  ChargingProfiles,
                                   Boolean?                      ToBeContinued         = null,

                                   CustomData?                   CustomData            = null,

                                   SourceRouting?                Destination           = null,
                                   NetworkPath?                  NetworkPath           = null,

                                   IEnumerable<KeyPair>?         SignKeys              = null,
                                   IEnumerable<SignInfo>?        SignInfos             = null,
                                   IEnumerable<Signature>?       Signatures            = null,

                                   Request_Id?                   RequestId             = null,
                                   DateTimeOffset?               RequestTimestamp      = null,
                                   TimeSpan?                     RequestTimeout        = null,
                                   EventTracking_Id?             EventTrackingId       = null,
                                   SerializationFormats?         SerializationFormat   = null,
                                   CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.ReportChargingProfiles(
                       new ReportChargingProfilesRequest(

                           Destination ?? SourceRouting.CSMS,

                           ReportChargingProfilesRequestId,
                           ChargingLimitSource,
                           EVSEId,
                           ChargingProfiles,
                           ToBeContinued,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region NotifyEVChargingSchedule              (TimeBase, EVSEId, ChargingSchedule, SelectedScheduleTupleId = null, PowerToleranceAcceptance = null, ...)

        /// <summary>
        /// Notify about an EV charging schedule.
        /// </summary>
        /// <param name="TimeBase">The charging periods contained within the charging schedule are relative to this time base.</param>
        /// <param name="EVSEId">The charging schedule applies to this EVSE.</param>
        /// <param name="ChargingSchedule">Planned energy consumption of the EV over time. Always relative to the time base.</param>
        /// <param name="SelectedScheduleTupleId">The optional identification of the selected charging schedule from the provided charging profile.</param>
        /// <param name="PowerToleranceAcceptance">True when power tolerance is accepted.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<NotifyEVChargingScheduleResponse>

            NotifyEVChargingSchedule(this ILocalControllerNode     LocalController,

                                     DateTime                      TimeBase,
                                     EVSE_Id                       EVSEId,
                                     ChargingSchedule              ChargingSchedule,
                                     UInt32?                       SelectedScheduleTupleId    = null,
                                     Boolean?                      PowerToleranceAcceptance   = null,

                                     CustomData?                   CustomData                 = null,

                                     SourceRouting?                Destination                = null,
                                     NetworkPath?                  NetworkPath                = null,

                                     IEnumerable<KeyPair>?         SignKeys                   = null,
                                     IEnumerable<SignInfo>?        SignInfos                  = null,
                                     IEnumerable<Signature>?       Signatures                 = null,

                                     Request_Id?                   RequestId                  = null,
                                     DateTimeOffset?               RequestTimestamp           = null,
                                     TimeSpan?                     RequestTimeout             = null,
                                     EventTracking_Id?             EventTrackingId            = null,
                                     SerializationFormats?         SerializationFormat        = null,
                                     CancellationToken             CancellationToken          = default)


                => LocalController.OCPP.OUT.NotifyEVChargingSchedule(
                       new NotifyEVChargingScheduleRequest(

                           Destination ?? SourceRouting.CSMS,

                           TimeBase,
                           EVSEId,
                           ChargingSchedule,
                           SelectedScheduleTupleId,
                           PowerToleranceAcceptance,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region NotifyPriorityCharging                (TransactionId, Activated, ...)

        /// <summary>
        /// Notify about priority charging.
        /// </summary>
        /// <param name="TransactionId">The transaction for which priority charging is requested.</param>
        /// <param name="Activated">True, when priority charging was activated, or false, when it has stopped using the priority charging profile.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<NotifyPriorityChargingResponse>

            NotifyPriorityCharging(this ILocalControllerNode     LocalController,

                                   Transaction_Id                TransactionId,
                                   Boolean                       Activated,

                                   CustomData?                   CustomData            = null,

                                   SourceRouting?                Destination           = null,
                                   NetworkPath?                  NetworkPath           = null,

                                   IEnumerable<KeyPair>?         SignKeys              = null,
                                   IEnumerable<SignInfo>?        SignInfos             = null,
                                   IEnumerable<Signature>?       Signatures            = null,

                                   Request_Id?                   RequestId             = null,
                                   DateTimeOffset?               RequestTimestamp      = null,
                                   TimeSpan?                     RequestTimeout        = null,
                                   EventTracking_Id?             EventTrackingId       = null,
                                   SerializationFormats?         SerializationFormat   = null,
                                   CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.NotifyPriorityCharging(
                       new NotifyPriorityChargingRequest(

                           Destination ?? SourceRouting.CSMS,

                           TransactionId,
                           Activated,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region PullDynamicScheduleUpdate             (ChargingProfileId, ...)

        /// <summary>
        /// Report about all charging profiles.
        /// </summary>
        /// <param name="ChargingProfileId">The identification of the charging profile for which an update is requested.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<PullDynamicScheduleUpdateResponse>

            PullDynamicScheduleUpdate(this ILocalControllerNode     LocalController,

                                      ChargingProfile_Id            ChargingProfileId,

                                      CustomData?                   CustomData            = null,

                                      SourceRouting?                Destination           = null,
                                      NetworkPath?                  NetworkPath           = null,

                                      IEnumerable<KeyPair>?         SignKeys              = null,
                                      IEnumerable<SignInfo>?        SignInfos             = null,
                                      IEnumerable<Signature>?       Signatures            = null,

                                      Request_Id?                   RequestId             = null,
                                      DateTimeOffset?               RequestTimestamp      = null,
                                      TimeSpan?                     RequestTimeout        = null,
                                      EventTracking_Id?             EventTrackingId       = null,
                                      SerializationFormats?         SerializationFormat   = null,
                                      CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.PullDynamicScheduleUpdate(
                       new PullDynamicScheduleUpdateRequest(

                           Destination ?? SourceRouting.CSMS,

                           ChargingProfileId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion


        #region NotifyDisplayMessages                 (NotifyDisplayMessagesRequestId, MessageInfos, ToBeContinued, ...)

        /// <summary>
        /// NotifyDisplayMessages the given token.
        /// </summary>
        /// <param name="NotifyDisplayMessagesRequestId">The unique identification of the notify display messages request.</param>
        /// <param name="MessageInfos">The requested display messages as configured in the charging station.</param>
        /// <param name="ToBeContinued">The optional "to be continued" indicator whether another part of the monitoring data follows in an upcoming NotifyDisplayMessagesRequest message. Default value when omitted is false.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<NotifyDisplayMessagesResponse>

            NotifyDisplayMessages(this ILocalControllerNode     LocalController,

                                  Int32                         NotifyDisplayMessagesRequestId,
                                  IEnumerable<MessageInfo>      MessageInfos,
                                  Boolean?                      ToBeContinued         = null,

                                  CustomData?                   CustomData            = null,

                                  SourceRouting?                Destination           = null,
                                  NetworkPath?                  NetworkPath           = null,

                                  IEnumerable<KeyPair>?         SignKeys              = null,
                                  IEnumerable<SignInfo>?        SignInfos             = null,
                                  IEnumerable<Signature>?       Signatures            = null,

                                  Request_Id?                   RequestId             = null,
                                  DateTimeOffset?               RequestTimestamp      = null,
                                  TimeSpan?                     RequestTimeout        = null,
                                  EventTracking_Id?             EventTrackingId       = null,
                                  SerializationFormats?         SerializationFormat   = null,
                                  CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.NotifyDisplayMessages(
                       new NotifyDisplayMessagesRequest(

                           Destination ?? SourceRouting.CSMS,

                           NotifyDisplayMessagesRequestId,
                           MessageInfos,
                           ToBeContinued,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region NotifyCustomerInformation             (NotifyCustomerInformationRequestId, Data, SequenceNumber, GeneratedAt, ToBeContinued = null, ...)

        /// <summary>
        /// NotifyCustomerInformation the given token.
        /// </summary>
        /// <param name="NotifyCustomerInformationRequestId">The unique identification of the notify customer information request.</param>
        /// <param name="Data">The requested data or a part of the requested data. No format specified in which the data is returned.</param>
        /// <param name="SequenceNumber">The sequence number of this message. First message starts at 0.</param>
        /// <param name="GeneratedAt">The timestamp of the moment this message was generated at the charging station.</param>
        /// <param name="ToBeContinued">The optional "to be continued" indicator whether another part of the monitoring data follows in an upcoming NotifyCustomerInformationRequest message. Default value when omitted is false.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<NotifyCustomerInformationResponse>

            NotifyCustomerInformation(this ILocalControllerNode     LocalController,

                                      Int64                         NotifyCustomerInformationRequestId,
                                      String                        Data,
                                      UInt32                        SequenceNumber,
                                      DateTime                      GeneratedAt,
                                      Boolean?                      ToBeContinued         = null,

                                      CustomData?                   CustomData            = null,

                                      SourceRouting?                Destination           = null,
                                      NetworkPath?                  NetworkPath           = null,

                                      IEnumerable<KeyPair>?         SignKeys              = null,
                                      IEnumerable<SignInfo>?        SignInfos             = null,
                                      IEnumerable<Signature>?       Signatures            = null,

                                      Request_Id?                   RequestId             = null,
                                      DateTimeOffset?               RequestTimestamp      = null,
                                      TimeSpan?                     RequestTimeout        = null,
                                      EventTracking_Id?             EventTrackingId       = null,
                                      SerializationFormats?         SerializationFormat   = null,
                                      CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.NotifyCustomerInformation(
                       new NotifyCustomerInformationRequest(

                           Destination ?? SourceRouting.CSMS,

                           NotifyCustomerInformationRequestId,
                           Data,
                           SequenceNumber,
                           GeneratedAt,
                           ToBeContinued,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #endregion

        #region as CSMS

        #region Reset                       (Destination, ResetType, EVSEId = null, ...)

        /// <summary>
        /// Reset the given charging station/local controller.
        /// </summary>
        /// <param name="Destination">The charging station/local controller identification.</param>
        /// <param name="ResetType">The type of reset that the charging station should perform.</param>
        /// <param name="EVSEId">An optional EVSE identification.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<ResetResponse>

            Reset(this ILocalControllerNode     LocalController,
                  SourceRouting                 Destination,
                  ResetType                     ResetType,
                  EVSE_Id?                      EVSEId                = null,

                  CustomData?                   CustomData            = null,

                  NetworkPath?                  NetworkPath           = null,

                  IEnumerable<KeyPair>?         SignKeys              = null,
                  IEnumerable<SignInfo>?        SignInfos             = null,
                  IEnumerable<Signature>?       Signatures            = null,

                  Request_Id?                   RequestId             = null,
                  DateTimeOffset?               RequestTimestamp      = null,
                  TimeSpan?                     RequestTimeout        = null,
                  EventTracking_Id?             EventTrackingId       = null,
                  SerializationFormats?         SerializationFormat   = null,
                  CancellationToken             CancellationToken     = default)

                => LocalController.OCPP.OUT.Reset(
                       new ResetRequest(
                           Destination,
                           ResetType,
                           EVSEId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region UpdateFirmware              (Destination, Firmware, UpdateFirmwareRequestId, ...)

        /// <summary>
        /// Initiate a firmware update of the given charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="Firmware">The firmware image to be installed at the charging station.</param>
        /// <param name="UpdateFirmwareRequestId">The update firmware request identification.</param>
        /// <param name="Retries">The optional number of retries of a charge point for trying to download the firmware before giving up. If this field is not present, it is left to the charge point to decide how many times it wants to retry.</param>
        /// <param name="RetryInterval">The interval after which a retry may be attempted. If this field is not present, it is left to charge point to decide how long to wait between attempts.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<UpdateFirmwareResponse>

            UpdateFirmware(this ILocalControllerNode     LocalController,
                           SourceRouting                 Destination,
                           Firmware                      Firmware,
                           Int32                         UpdateFirmwareRequestId,
                           Byte?                         Retries               = null,
                           TimeSpan?                     RetryInterval         = null,

                           CustomData?                   CustomData            = null,

                           NetworkPath?                  NetworkPath           = null,

                           IEnumerable<KeyPair>?         SignKeys              = null,
                           IEnumerable<SignInfo>?        SignInfos             = null,
                           IEnumerable<Signature>?       Signatures            = null,

                           Request_Id?                   RequestId             = null,
                           DateTimeOffset?               RequestTimestamp      = null,
                           TimeSpan?                     RequestTimeout        = null,
                           EventTracking_Id?             EventTrackingId       = null,
                           SerializationFormats?         SerializationFormat   = null,
                           CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.UpdateFirmware(
                       new UpdateFirmwareRequest(
                           Destination,
                           Firmware,
                           UpdateFirmwareRequestId,
                           Retries,
                           RetryInterval,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region PublishFirmware             (Destination, PublishFirmwareRequestId, DownloadLocation, MD5Checksum, Retries = null, RetryInterval = null, ...)

        /// <summary>
        /// Publish a firmware onto a local controller.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="PublishFirmwareRequestId">The unique identification of this publish firmware request</param>
        /// <param name="DownloadLocation">An URL for downloading the firmware.onto the local controller.</param>
        /// <param name="MD5Checksum">The MD5 checksum over the entire firmware file as a hexadecimal string of length 32.</param>
        /// <param name="Retries">The optional number of retries of a charging station for trying to download the firmware before giving up. If this field is not present, it is left to the charging station to decide how many times it wants to retry.</param>
        /// <param name="RetryInterval">The interval after which a retry may be attempted. If this field is not present, it is left to charging station to decide how long to wait between attempts.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<PublishFirmwareResponse>

            PublishFirmware(this ILocalControllerNode     LocalController,
                            SourceRouting                 Destination,
                            Int32                         PublishFirmwareRequestId,
                            URL                           DownloadLocation,
                            String                        MD5Checksum,
                            Byte?                         Retries               = null,
                            TimeSpan?                     RetryInterval         = null,

                            CustomData?                   CustomData            = null,

                            NetworkPath?                  NetworkPath           = null,

                            IEnumerable<KeyPair>?         SignKeys              = null,
                            IEnumerable<SignInfo>?        SignInfos             = null,
                            IEnumerable<Signature>?       Signatures            = null,

                            Request_Id?                   RequestId             = null,
                            DateTimeOffset?               RequestTimestamp      = null,
                            TimeSpan?                     RequestTimeout        = null,
                            EventTracking_Id?             EventTrackingId       = null,
                            SerializationFormats?         SerializationFormat   = null,
                            CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.PublishFirmware(
                       new PublishFirmwareRequest(
                           Destination,
                           PublishFirmwareRequestId,
                           DownloadLocation,
                           MD5Checksum,
                           Retries,
                           RetryInterval,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region UnpublishFirmware           (Destination, MD5Checksum, ...)

        /// <summary>
        /// Unpublish a firmware from a local controller.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="MD5Checksum">The MD5 checksum over the entire firmware file as a hexadecimal string of length 32.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<UnpublishFirmwareResponse>

            UnpublishFirmware(this ILocalControllerNode     LocalController,
                              SourceRouting                 Destination,
                              String                        MD5Checksum,

                              CustomData?                   CustomData            = null,

                              NetworkPath?                  NetworkPath           = null,

                              IEnumerable<KeyPair>?         SignKeys              = null,
                              IEnumerable<SignInfo>?        SignInfos             = null,
                              IEnumerable<Signature>?       Signatures            = null,

                              Request_Id?                   RequestId             = null,
                              DateTimeOffset?               RequestTimestamp      = null,
                              TimeSpan?                     RequestTimeout        = null,
                              EventTracking_Id?             EventTrackingId       = null,
                              SerializationFormats?         SerializationFormat   = null,
                              CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.UnpublishFirmware(
                       new UnpublishFirmwareRequest(
                           Destination,
                           MD5Checksum,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetBaseReport               (Destination, GetBaseReportRequestId, ReportBase, ...)

        /// <summary>
        /// Retrieve the base report from the charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="GetBaseReportRequestId">An unique identification of the get base report request.</param>
        /// <param name="ReportBase">The requested reporting base.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<GetBaseReportResponse>

            GetBaseReport(this ILocalControllerNode     LocalController,
                          SourceRouting                 Destination,
                          Int64                         GetBaseReportRequestId,
                          ReportBase                    ReportBase,

                          CustomData?                   CustomData            = null,

                          NetworkPath?                  NetworkPath           = null,

                          IEnumerable<KeyPair>?         SignKeys              = null,
                          IEnumerable<SignInfo>?        SignInfos             = null,
                          IEnumerable<Signature>?       Signatures            = null,

                          Request_Id?                   RequestId             = null,
                          DateTimeOffset?               RequestTimestamp      = null,
                          TimeSpan?                     RequestTimeout        = null,
                          EventTracking_Id?             EventTrackingId       = null,
                          SerializationFormats?         SerializationFormat   = null,
                          CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.GetBaseReport(
                       new GetBaseReportRequest(
                           Destination,
                           GetBaseReportRequestId,
                           ReportBase,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetReport                   (Destination, GetReportRequestId, ComponentCriteria, ComponentVariables, ...)

        /// <summary>
        /// Retrieve reports from the charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="GetReportRequestId">The local controller identification.</param>
        /// <param name="ComponentCriteria">An optional enumeration of criteria for components for which a report is requested.</param>
        /// <param name="ComponentVariables">An optional enumeration of components and variables for which a report is requested.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<GetReportResponse>

            GetReport(this ILocalControllerNode       LocalController,
                      SourceRouting                   Destination,
                      Int32                           GetReportRequestId,
                      IEnumerable<ComponentCriteria>  ComponentCriteria,
                      IEnumerable<ComponentVariable>  ComponentVariables,

                      CustomData?                     CustomData            = null,

                      NetworkPath?                    NetworkPath           = null,

                      IEnumerable<KeyPair>?           SignKeys              = null,
                      IEnumerable<SignInfo>?          SignInfos             = null,
                      IEnumerable<Signature>?         Signatures            = null,

                      Request_Id?                     RequestId             = null,
                      DateTimeOffset?                 RequestTimestamp      = null,
                      TimeSpan?                       RequestTimeout        = null,
                      EventTracking_Id?               EventTrackingId       = null,
                      SerializationFormats?           SerializationFormat   = null,
                      CancellationToken               CancellationToken     = default)


                => LocalController.OCPP.OUT.GetReport(
                       new GetReportRequest(
                           Destination,
                           GetReportRequestId,
                           ComponentCriteria,
                           ComponentVariables,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetLog                      (Destination, LogRequestId, LogType, Log, Retries = null, RetryInterval = null, ...)

        /// <summary>
        /// Retrieve log files from the charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="LogRequestId">The unique identification of this request.</param>
        /// <param name="LogType">The type of the certificates requested.</param>
        /// <param name="Log">This field specifies the requested log and the location to which the log should be sent.</param>
        /// <param name="Retries">This specifies how many times the Charge Point must try to upload the log before giving up. If this field is not present, it is left to Charge Point to decide how many times it wants to retry.</param>
        /// <param name="RetryInterval">The interval after which a retry may be attempted. If this field is not present, it is left to Charge Point to decide how long to wait between attempts.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<GetLogResponse>

            GetLog(this ILocalControllerNode     LocalController,
                   SourceRouting                 Destination,
                   Int32                         LogRequestId,
                   LogType                       LogType,
                   LogParameters                 Log,
                   Byte?                         Retries               = null,
                   TimeSpan?                     RetryInterval         = null,

                   CustomData?                   CustomData            = null,

                   NetworkPath?                  NetworkPath           = null,

                   IEnumerable<KeyPair>?         SignKeys              = null,
                   IEnumerable<SignInfo>?        SignInfos             = null,
                   IEnumerable<Signature>?       Signatures            = null,

                   Request_Id?                   RequestId             = null,
                   DateTimeOffset?               RequestTimestamp      = null,
                   TimeSpan?                     RequestTimeout        = null,
                   EventTracking_Id?             EventTrackingId       = null,
                   SerializationFormats?         SerializationFormat   = null,
                   CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.GetLog(
                       new GetLogRequest(
                           Destination,
                           LogRequestId,
                           LogType,
                           Log,
                           Retries,
                           RetryInterval,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion


        #region SetVariables                (Destination, VariableData, DataConsistencyModel = null, ...)

        /// <summary>
        /// Set variable data on a charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="VariableData">An enumeration of variable data to set/change.</param>
        /// <param name="DataConsistencyModel">An optional data consistency model for this request.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<SetVariablesResponse>

            SetVariables(this ILocalControllerNode     LocalController,
                         SourceRouting                 Destination,
                         IEnumerable<SetVariableData>  VariableData,
                         DataConsistencyModel?         DataConsistencyModel   = null,

                         CustomData?                   CustomData             = null,

                         NetworkPath?                  NetworkPath            = null,

                         IEnumerable<KeyPair>?         SignKeys               = null,
                         IEnumerable<SignInfo>?        SignInfos              = null,
                         IEnumerable<Signature>?       Signatures             = null,

                         Request_Id?                   RequestId              = null,
                         DateTimeOffset?               RequestTimestamp       = null,
                         TimeSpan?                     RequestTimeout         = null,
                         EventTracking_Id?             EventTrackingId        = null,
                         SerializationFormats?         SerializationFormat    = null,
                         CancellationToken             CancellationToken      = default)


                => LocalController.OCPP.OUT.SetVariables(
                       new SetVariablesRequest(
                           Destination,
                           VariableData,
                           DataConsistencyModel,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetVariables                (Destination, VariableData, ...)

        /// <summary>
        /// Get variable data from a charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="VariableData">An enumeration of requested variable data sets.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<GetVariablesResponse>

            GetVariables(this ILocalControllerNode     LocalController,
                         SourceRouting                 Destination,
                         IEnumerable<GetVariableData>  VariableData,

                         CustomData?                   CustomData            = null,

                         NetworkPath?                  NetworkPath           = null,

                         IEnumerable<KeyPair>?         SignKeys              = null,
                         IEnumerable<SignInfo>?        SignInfos             = null,
                         IEnumerable<Signature>?       Signatures            = null,

                         Request_Id?                   RequestId             = null,
                         DateTimeOffset?               RequestTimestamp      = null,
                         TimeSpan?                     RequestTimeout        = null,
                         EventTracking_Id?             EventTrackingId       = null,
                         SerializationFormats?         SerializationFormat   = null,
                         CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.GetVariables(
                       new GetVariablesRequest(
                           Destination,
                           VariableData,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SetMonitoringBase           (Destination, MonitoringBase, ...)

        /// <summary>
        /// Set the monitoring base of a charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="MonitoringBase">The monitoring base to be set.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<SetMonitoringBaseResponse>

            SetMonitoringBase(this ILocalControllerNode     LocalController,
                              SourceRouting                 Destination,
                              MonitoringBase                MonitoringBase,

                              CustomData?                   CustomData            = null,

                              NetworkPath?                  NetworkPath           = null,

                              IEnumerable<KeyPair>?         SignKeys              = null,
                              IEnumerable<SignInfo>?        SignInfos             = null,
                              IEnumerable<Signature>?       Signatures            = null,

                              Request_Id?                   RequestId             = null,
                              DateTimeOffset?               RequestTimestamp      = null,
                              TimeSpan?                     RequestTimeout        = null,
                              EventTracking_Id?             EventTrackingId       = null,
                              SerializationFormats?         SerializationFormat   = null,
                              CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.SetMonitoringBase(
                       new SetMonitoringBaseRequest(
                           Destination,
                           MonitoringBase,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetMonitoringReport         (Destination, GetMonitoringReportRequestId, MonitoringCriteria, ComponentVariables, ...)

        /// <summary>
        /// Get monitoring report from a charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="GetMonitoringReportRequestId">The local controller identification.</param>
        /// <param name="MonitoringCriteria">An optional enumeration of criteria for components for which a monitoring report is requested.</param>
        /// <param name="ComponentVariables">An optional enumeration of components and variables for which a monitoring report is requested.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<GetMonitoringReportResponse>

            GetMonitoringReport(this ILocalControllerNode         LocalController,
                                SourceRouting                     Destination,
                                Int32                             GetMonitoringReportRequestId,
                                IEnumerable<MonitoringCriterion>  MonitoringCriteria,
                                IEnumerable<ComponentVariable>    ComponentVariables,

                                CustomData?                       CustomData            = null,

                                NetworkPath?                      NetworkPath           = null,

                                IEnumerable<KeyPair>?             SignKeys              = null,
                                IEnumerable<SignInfo>?            SignInfos             = null,
                                IEnumerable<Signature>?           Signatures            = null,

                                Request_Id?                       RequestId             = null,
                                DateTimeOffset?                   RequestTimestamp      = null,
                                TimeSpan?                         RequestTimeout        = null,
                                EventTracking_Id?                 EventTrackingId       = null,
                                SerializationFormats?             SerializationFormat   = null,
                                CancellationToken                 CancellationToken     = default)


                => LocalController.OCPP.OUT.GetMonitoringReport(
                       new GetMonitoringReportRequest(
                           Destination,
                           GetMonitoringReportRequestId,
                           MonitoringCriteria,
                           ComponentVariables,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SetMonitoringLevel          (Destination, Severity, ...)

        /// <summary>
        /// Set the monitoring level on a charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="Severity">The charging station SHALL only report events with a severity number lower than or equal to this severity.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<SetMonitoringLevelResponse>

            SetMonitoringLevel(this ILocalControllerNode     LocalController,
                               SourceRouting                 Destination,
                               Severities                    Severity,

                               CustomData?                   CustomData            = null,

                               NetworkPath?                  NetworkPath           = null,

                               IEnumerable<KeyPair>?         SignKeys              = null,
                               IEnumerable<SignInfo>?        SignInfos             = null,
                               IEnumerable<Signature>?       Signatures            = null,

                               Request_Id?                   RequestId             = null,
                               DateTimeOffset?               RequestTimestamp      = null,
                               TimeSpan?                     RequestTimeout        = null,
                               EventTracking_Id?             EventTrackingId       = null,
                               SerializationFormats?         SerializationFormat   = null,
                               CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.SetMonitoringLevel(
                       new SetMonitoringLevelRequest(
                           Destination,
                           Severity,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SetVariableMonitoring       (Destination, MonitoringData, ...)

        /// <summary>
        /// Set a variable monitoring on a charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="MonitoringData">An enumeration of monitoring data.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<SetVariableMonitoringResponse>

            SetVariableMonitoring(this ILocalControllerNode       LocalController,
                                  SourceRouting                   Destination,
                                  IEnumerable<SetMonitoringData>  MonitoringData,

                                  CustomData?                     CustomData            = null,

                                  NetworkPath?                    NetworkPath           = null,

                                  IEnumerable<KeyPair>?           SignKeys              = null,
                                  IEnumerable<SignInfo>?          SignInfos             = null,
                                  IEnumerable<Signature>?         Signatures            = null,

                                  Request_Id?                     RequestId             = null,
                                  DateTimeOffset?                 RequestTimestamp      = null,
                                  TimeSpan?                       RequestTimeout        = null,
                                  EventTracking_Id?               EventTrackingId       = null,
                                  SerializationFormats?           SerializationFormat   = null,
                                  CancellationToken               CancellationToken     = default)


                => LocalController.OCPP.OUT.SetVariableMonitoring(
                       new SetVariableMonitoringRequest(
                           Destination,
                           MonitoringData,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region ClearVariableMonitoring     (Destination, VariableMonitoringIds, ...)

        /// <summary>
        /// Delete a variable monitoring on a charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="VariableMonitoringIds">An enumeration of variable monitoring identifications to clear.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<ClearVariableMonitoringResponse>

            ClearVariableMonitoring(this ILocalControllerNode           LocalController,
                                    SourceRouting                       Destination,
                                    IEnumerable<VariableMonitoring_Id>  VariableMonitoringIds,

                                    CustomData?                         CustomData            = null,

                                    NetworkPath?                        NetworkPath           = null,

                                    IEnumerable<KeyPair>?               SignKeys              = null,
                                    IEnumerable<SignInfo>?              SignInfos             = null,
                                    IEnumerable<Signature>?             Signatures            = null,

                                    Request_Id?                         RequestId             = null,
                                    DateTimeOffset?                     RequestTimestamp      = null,
                                    TimeSpan?                           RequestTimeout        = null,
                                    EventTracking_Id?                   EventTrackingId       = null,
                                    SerializationFormats?               SerializationFormat   = null,
                                    CancellationToken                   CancellationToken     = default)


                => LocalController.OCPP.OUT.ClearVariableMonitoring(
                       new ClearVariableMonitoringRequest(
                           Destination,
                           VariableMonitoringIds,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SetNetworkProfile           (Destination, ConfigurationSlot, NetworkConnectionProfile, ...)

        /// <summary>
        /// Set the network profile of a charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="ConfigurationSlot">The slot in which the configuration should be stored.</param>
        /// <param name="NetworkConnectionProfile">The network connection configuration.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<SetNetworkProfileResponse>

            SetNetworkProfile(this ILocalControllerNode     LocalController,
                              SourceRouting                 Destination,
                              Int32                         ConfigurationSlot,
                              NetworkConnectionProfile      NetworkConnectionProfile,

                              CustomData?                   CustomData            = null,

                              NetworkPath?                  NetworkPath           = null,

                              IEnumerable<KeyPair>?         SignKeys              = null,
                              IEnumerable<SignInfo>?        SignInfos             = null,
                              IEnumerable<Signature>?       Signatures            = null,

                              Request_Id?                   RequestId             = null,
                              DateTimeOffset?               RequestTimestamp      = null,
                              TimeSpan?                     RequestTimeout        = null,
                              EventTracking_Id?             EventTrackingId       = null,
                              SerializationFormats?         SerializationFormat   = null,
                              CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.SetNetworkProfile(
                       new SetNetworkProfileRequest(
                           Destination,
                           ConfigurationSlot,
                           NetworkConnectionProfile,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region ChangeAvailability          (Destination, OperationalStatus, EVSE = null, ...)

        /// <summary>
        /// Change the availability of the given charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="OperationalStatus">A new operational status of the charging station or EVSE.</param>
        /// 
        /// <param name="EVSE">Optional identification of an EVSE/connector for which the operational status should be changed.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<ChangeAvailabilityResponse>

            ChangeAvailability(this ILocalControllerNode     LocalController,
                               SourceRouting                 Destination,
                               OperationalStatus             OperationalStatus,

                               EVSE?                         EVSE                  = null,

                               CustomData?                   CustomData            = null,

                               NetworkPath?                  NetworkPath           = null,

                               IEnumerable<KeyPair>?         SignKeys              = null,
                               IEnumerable<SignInfo>?        SignInfos             = null,
                               IEnumerable<Signature>?       Signatures            = null,

                               Request_Id?                   RequestId             = null,
                               DateTimeOffset?               RequestTimestamp      = null,
                               TimeSpan?                     RequestTimeout        = null,
                               EventTracking_Id?             EventTrackingId       = null,
                               SerializationFormats?         SerializationFormat   = null,
                               CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.ChangeAvailability(
                       new ChangeAvailabilityRequest(
                           Destination,
                           OperationalStatus,
                           EVSE,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region TriggerMessage              (Destination, RequestedMessage, EVSEId = null, CustomTrigger = null, ...)

        /// <summary>
        /// Create a trigger for the given message at the given charging station connector.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="RequestedMessage">The message to trigger.</param>
        /// <param name="EVSE">An optional EVSE (and connector) identification whenever the message applies to a specific EVSE and/or connector.</param>
        /// <param name="CustomTrigger">An optional custom trigger.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<TriggerMessageResponse>

            TriggerMessage(this ILocalControllerNode     LocalController,
                           SourceRouting                 Destination,
                           MessageTrigger                RequestedMessage,
                           EVSE?                         EVSE                  = null,
                           String?                       CustomTrigger         = null,

                           CustomData?                   CustomData            = null,

                           NetworkPath?                  NetworkPath           = null,

                           IEnumerable<KeyPair>?         SignKeys              = null,
                           IEnumerable<SignInfo>?        SignInfos             = null,
                           IEnumerable<Signature>?       Signatures            = null,

                           Request_Id?                   RequestId             = null,
                           DateTimeOffset?               RequestTimestamp      = null,
                           TimeSpan?                     RequestTimeout        = null,
                           EventTracking_Id?             EventTrackingId       = null,
                           SerializationFormats?         SerializationFormat   = null,
                           CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.TriggerMessage(
                       new TriggerMessageRequest(
                           Destination,
                           RequestedMessage,
                           EVSE,
                           CustomTrigger,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion


        #region SendSignedCertificate       (Destination, CertificateChain, CertificateType = null, ...)

        /// <summary>
        /// Send the signed certificate to the given charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="CertificateChain">The signed PEM encoded X.509 certificates. This can also contain the necessary sub CA certificates.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CertificateSignedResponse>

            SendSignedCertificate(this ILocalControllerNode     LocalController,
                                  SourceRouting                 Destination,
                                  OCPP.CertificateChain         CertificateChain,
                                  CertificateSigningUse?        CertificateType       = null,
                                  Int32?                        SignCertificateRequestId   = null,

                                  CustomData?                   CustomData            = null,

                                  NetworkPath?                  NetworkPath           = null,

                                  IEnumerable<KeyPair>?         SignKeys              = null,
                                  IEnumerable<SignInfo>?        SignInfos             = null,
                                  IEnumerable<Signature>?       Signatures            = null,

                                  Request_Id?                   RequestId             = null,
                                  DateTimeOffset?               RequestTimestamp      = null,
                                  TimeSpan?                     RequestTimeout        = null,
                                  EventTracking_Id?             EventTrackingId       = null,
                                  SerializationFormats?         SerializationFormat   = null,
                                  CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.CertificateSigned(
                       new CertificateSignedRequest(
                           Destination,
                           CertificateChain,
                           CertificateType,
                           SignCertificateRequestId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region InstallCertificate          (Destination, CertificateType, Certificate, CertificateGroup = null, ...)

        /// <summary>
        /// Install the given certificate within the charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="CertificateType">The type of the certificate.</param>
        /// <param name="Certificate">The PEM encoded X.509 certificate.</param>
        /// <param name="CertificateGroup">An optional X.509 certificate group.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<InstallCertificateResponse>

            InstallCertificate(this ILocalControllerNode  LocalController,
                               SourceRouting              Destination,
                               InstallCertificateUse      CertificateType,
                               OCPP.Certificate           Certificate,
                               CertificateGroup?          CertificateGroup      = null,

                               CustomData?                CustomData            = null,

                               NetworkPath?               NetworkPath           = null,

                               IEnumerable<KeyPair>?      SignKeys              = null,
                               IEnumerable<SignInfo>?     SignInfos             = null,
                               IEnumerable<Signature>?    Signatures            = null,

                               Request_Id?                RequestId             = null,
                               DateTimeOffset?            RequestTimestamp      = null,
                               TimeSpan?                  RequestTimeout        = null,
                               EventTracking_Id?          EventTrackingId       = null,
                               SerializationFormats?      SerializationFormat   = null,
                               CancellationToken          CancellationToken     = default)


                => LocalController.OCPP.OUT.InstallCertificate(
                       new InstallCertificateRequest(
                           Destination,
                           CertificateType,
                           Certificate,
                           CertificateGroup,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetInstalledCertificateIds  (Destination, CertificateTypes, ...)

        /// <summary>
        /// Retrieve a list of all installed certificates within the charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="CertificateTypes">An optional enumeration of certificate types requested.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<GetInstalledCertificateIdsResponse>

            GetInstalledCertificateIds(this ILocalControllerNode          LocalController,
                                       SourceRouting                      Destination,
                                       IEnumerable<GetCertificateIdUse>?  CertificateTypes      = null,

                                       CustomData?                        CustomData            = null,

                                       NetworkPath?                       NetworkPath           = null,

                                       IEnumerable<KeyPair>?              SignKeys              = null,
                                       IEnumerable<SignInfo>?             SignInfos             = null,
                                       IEnumerable<Signature>?            Signatures            = null,

                                       Request_Id?                        RequestId             = null,
                                       DateTimeOffset?                    RequestTimestamp      = null,
                                       TimeSpan?                          RequestTimeout        = null,
                                       EventTracking_Id?                  EventTrackingId       = null,
                                       SerializationFormats?              SerializationFormat   = null,
                                       CancellationToken                  CancellationToken     = default)


                => LocalController.OCPP.OUT.GetInstalledCertificateIds(
                       new GetInstalledCertificateIdsRequest(
                           Destination,
                           CertificateTypes,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region DeleteCertificate           (Destination, CertificateHashData, ...)

        /// <summary>
        /// Delete the given certificate on the charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="CertificateHashData">Indicates the certificate which should be deleted.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<DeleteCertificateResponse>

            DeleteCertificate(this ILocalControllerNode     LocalController,
                              SourceRouting                 Destination,
                              CertificateHashData           CertificateHashData,

                              CustomData?                   CustomData            = null,

                              NetworkPath?                  NetworkPath           = null,

                              IEnumerable<KeyPair>?         SignKeys              = null,
                              IEnumerable<SignInfo>?        SignInfos             = null,
                              IEnumerable<Signature>?       Signatures            = null,

                              Request_Id?                   RequestId             = null,
                              DateTimeOffset?               RequestTimestamp      = null,
                              TimeSpan?                     RequestTimeout        = null,
                              EventTracking_Id?             EventTrackingId       = null,
                              SerializationFormats?         SerializationFormat   = null,
                              CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.DeleteCertificate(
                       new DeleteCertificateRequest(
                           Destination,
                           CertificateHashData,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region NotifyCRLAvailability       (Destination, NotifyCRLRequestId, Availability, Location, ...)

        /// <summary>
        /// Delete the given certificate on the charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="NotifyCRLRequestId">An unique identification of this request.</param>
        /// <param name="Availability">An availability status of the certificate revocation list.</param>
        /// <param name="Location">An optional location of the certificate revocation list.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<NotifyCRLResponse>

            NotifyCRLAvailability(this ILocalControllerNode     LocalController,
                                  SourceRouting                 Destination,
                                  Int32                         NotifyCRLRequestId,
                                  NotifyCRLStatus               Availability,
                                  URL?                          Location,

                                  CustomData?                   CustomData            = null,

                                  NetworkPath?                  NetworkPath           = null,

                                  IEnumerable<KeyPair>?         SignKeys              = null,
                                  IEnumerable<SignInfo>?        SignInfos             = null,
                                  IEnumerable<Signature>?       Signatures            = null,

                                  Request_Id?                   RequestId             = null,
                                  DateTimeOffset?               RequestTimestamp      = null,
                                  TimeSpan?                     RequestTimeout        = null,
                                  EventTracking_Id?             EventTrackingId       = null,
                                  SerializationFormats?         SerializationFormat   = null,
                                  CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.NotifyCRL(
                       new NotifyCRLRequest(
                           Destination,
                           NotifyCRLRequestId,
                           Availability,
                           Location,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion


        #region GetLocalListVersion         (Destination, ...)

        /// <summary>
        /// Return the local white list of the given charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<GetLocalListVersionResponse>

            GetLocalListVersion(this ILocalControllerNode     LocalController,
                                SourceRouting                 Destination,

                                CustomData?                   CustomData            = null,

                                NetworkPath?                  NetworkPath           = null,

                                IEnumerable<KeyPair>?         SignKeys              = null,
                                IEnumerable<SignInfo>?        SignInfos             = null,
                                IEnumerable<Signature>?       Signatures            = null,

                                Request_Id?                   RequestId             = null,
                                DateTimeOffset?               RequestTimestamp      = null,
                                TimeSpan?                     RequestTimeout        = null,
                                EventTracking_Id?             EventTrackingId       = null,
                                SerializationFormats?         SerializationFormat   = null,
                                CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.GetLocalListVersion(
                       new GetLocalListVersionRequest(
                           Destination,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SendLocalList               (Destination, ListVersion, UpdateType, LocalAuthorizationList = null, ...)

        /// <summary>
        /// Set the local white liste at the given charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="ListVersion">In case of a full update this is the version number of the full list. In case of a differential update it is the version number of the list after the update has been applied.</param>
        /// <param name="UpdateType">The type of update (full or differential).</param>
        /// <param name="LocalAuthorizationList">In case of a full update this contains the list of values that form the new local authorization list. In case of a differential update it contains the changes to be applied to the local authorization list in the charging station. Maximum number of AuthorizationData elements is available in the configuration key: SendLocalListMaxLength.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<SendLocalListResponse>

            SendLocalList(this ILocalControllerNode        LocalController,
                          SourceRouting                    Destination,
                          UInt64                           ListVersion,
                          UpdateTypes                      UpdateType,
                          IEnumerable<AuthorizationData>?  LocalAuthorizationList   = null,

                          CustomData?                      CustomData               = null,

                          NetworkPath?                     NetworkPath              = null,

                          IEnumerable<KeyPair>?            SignKeys                 = null,
                          IEnumerable<SignInfo>?           SignInfos                = null,
                          IEnumerable<Signature>?          Signatures               = null,

                          Request_Id?                      RequestId                = null,
                          DateTimeOffset?                  RequestTimestamp         = null,
                          TimeSpan?                        RequestTimeout           = null,
                          EventTracking_Id?                EventTrackingId          = null,
                          SerializationFormats?            SerializationFormat      = null,
                          CancellationToken                CancellationToken        = default)


                => LocalController.OCPP.OUT.SendLocalList(
                       new SendLocalListRequest(
                           Destination,
                           ListVersion,
                           UpdateType,
                           LocalAuthorizationList,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region ClearCache                  (Destination, ...)

        /// <summary>
        /// Clear the local white liste cache of the given charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<ClearCacheResponse>

            ClearCache(this ILocalControllerNode     LocalController,
                       SourceRouting                 Destination,

                       CustomData?                   CustomData            = null,

                       NetworkPath?                  NetworkPath           = null,

                       IEnumerable<KeyPair>?         SignKeys              = null,
                       IEnumerable<SignInfo>?        SignInfos             = null,
                       IEnumerable<Signature>?       Signatures            = null,

                       Request_Id?                   RequestId             = null,
                       DateTimeOffset?               RequestTimestamp      = null,
                       TimeSpan?                     RequestTimeout        = null,
                       EventTracking_Id?             EventTrackingId       = null,
                       SerializationFormats?         SerializationFormat   = null,
                       CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.ClearCache(
                       new ClearCacheRequest(
                           Destination,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion


        #region ReserveNow                  (Destination, ConnectorId, ReservationId, ExpiryDate, IdTag, ParentIdTag = null, ...)

        /// <summary>
        /// Create a charging reservation of the given charging station connector.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="ReservationId">The unique identification of this reservation.</param>
        /// <param name="ExpiryDate">The timestamp when the reservation ends.</param>
        /// <param name="IdToken">The identifier for which the charging station has to reserve a connector.</param>
        /// <param name="ConnectorType">An optional connector type to be reserved..</param>
        /// <param name="EVSEId">The identification of the EVSE to be reserved. A value of 0 means that the reservation is not for a specific EVSE.</param>
        /// <param name="GroupIdToken">An optional group identifier for which the reservation is being made.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<ReserveNowResponse>

            ReserveNow(this ILocalControllerNode     LocalController,
                       SourceRouting                 Destination,
                       Reservation_Id                ReservationId,
                       DateTime                      ExpiryDate,
                       IdToken                       IdToken,
                       ConnectorType?                ConnectorType         = null,
                       EVSE_Id?                      EVSEId                = null,
                       IdToken?                      GroupIdToken          = null,

                       CustomData?                   CustomData            = null,

                       NetworkPath?                  NetworkPath           = null,

                       IEnumerable<KeyPair>?         SignKeys              = null,
                       IEnumerable<SignInfo>?        SignInfos             = null,
                       IEnumerable<Signature>?       Signatures            = null,

                       Request_Id?                   RequestId             = null,
                       DateTimeOffset?               RequestTimestamp      = null,
                       TimeSpan?                     RequestTimeout        = null,
                       EventTracking_Id?             EventTrackingId       = null,
                       SerializationFormats?         SerializationFormat   = null,
                       CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.ReserveNow(
                       new ReserveNowRequest(
                           Destination,
                           ReservationId,
                           ExpiryDate,
                           IdToken,
                           ConnectorType,
                           EVSEId,
                           GroupIdToken,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region CancelReservation           (Destination, ReservationId, ...)

        /// <summary>
        /// Cancel the given charging reservation at the given charging station.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="ReservationId">The unique identification of this reservation.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CancelReservationResponse>

            CancelReservation(this ILocalControllerNode     LocalController,
                              SourceRouting                 Destination,
                              Reservation_Id                ReservationId,

                              CustomData?                   CustomData            = null,

                              NetworkPath?                  NetworkPath           = null,

                              IEnumerable<KeyPair>?         SignKeys              = null,
                              IEnumerable<SignInfo>?        SignInfos             = null,
                              IEnumerable<Signature>?       Signatures            = null,

                              Request_Id?                   RequestId             = null,
                              DateTimeOffset?               RequestTimestamp      = null,
                              TimeSpan?                     RequestTimeout        = null,
                              EventTracking_Id?             EventTrackingId       = null,
                              SerializationFormats?         SerializationFormat   = null,
                              CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.CancelReservation(
                       new CancelReservationRequest(
                           Destination,
                           ReservationId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region StartCharging               (Destination, RequestStartTransactionRequestId, IdToken, ...)

        /// <summary>
        /// Set the charging profile of the given charging station connector.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="RequestStartTransactionRequestId">Request identification given by the server to this start request. The charging station might return this in the TransactionEventRequest, letting the server know which transaction was started for this request.</param>
        /// <param name="IdToken">The identification token to start the charging transaction.</param>
        /// <param name="EVSEId">An optional EVSE identification on which the charging transaction should be started (SHALL be > 0).</param>
        /// <param name="ChargingProfile">An optional charging profile to be used by the charging station for the requested charging transaction.</param>
        /// <param name="GroupIdToken">An optional group identifier.</param>
        /// <param name="TransactionLimits">Optional maximum cost, energy, or time allowed for this transaction.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<RequestStartTransactionResponse>

            StartCharging(this ILocalControllerNode     LocalController,
                          SourceRouting                 Destination,
                          RemoteStart_Id                RequestStartTransactionRequestId,
                          IdToken                       IdToken,
                          EVSE_Id?                      EVSEId                = null,
                          ChargingProfile?              ChargingProfile       = null,
                          IdToken?                      GroupIdToken          = null,
                          TransactionLimits?            TransactionLimits     = null,

                          CustomData?                   CustomData            = null,

                          NetworkPath?                  NetworkPath           = null,

                          IEnumerable<KeyPair>?         SignKeys              = null,
                          IEnumerable<SignInfo>?        SignInfos             = null,
                          IEnumerable<Signature>?       Signatures            = null,

                          Request_Id?                   RequestId             = null,
                          DateTimeOffset?               RequestTimestamp      = null,
                          TimeSpan?                     RequestTimeout        = null,
                          EventTracking_Id?             EventTrackingId       = null,
                          SerializationFormats?         SerializationFormat   = null,
                          CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.RequestStartTransaction(
                       new RequestStartTransactionRequest(
                           Destination,
                           RequestStartTransactionRequestId,
                           IdToken,
                           EVSEId,
                           ChargingProfile,
                           GroupIdToken,
                           TransactionLimits,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region StopCharging                (Destination, TransactionId, ...)

        /// <summary>
        /// Set the charging profile of the given charging station connector.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="TransactionId">An optional transaction identification for which its status is requested.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<RequestStopTransactionResponse>

            StopCharging(this ILocalControllerNode     LocalController,
                         SourceRouting                 Destination,
                         Transaction_Id                TransactionId,

                         CustomData?                   CustomData            = null,

                         NetworkPath?                  NetworkPath           = null,

                         IEnumerable<KeyPair>?         SignKeys              = null,
                         IEnumerable<SignInfo>?        SignInfos             = null,
                         IEnumerable<Signature>?       Signatures            = null,

                         Request_Id?                   RequestId             = null,
                         DateTimeOffset?               RequestTimestamp      = null,
                         TimeSpan?                     RequestTimeout        = null,
                         EventTracking_Id?             EventTrackingId       = null,
                         SerializationFormats?         SerializationFormat   = null,
                         CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.RequestStopTransaction(
                       new RequestStopTransactionRequest(
                           Destination,
                           TransactionId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetTransactionStatus        (Destination, ConnectorId, ChargingProfile, ...)

        /// <summary>
        /// Set the charging profile of the given charging station connector.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="TransactionId">An optional transaction identification for which its status is requested.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<GetTransactionStatusResponse>

            GetTransactionStatus(this ILocalControllerNode     LocalController,
                                 SourceRouting                 Destination,
                                 Transaction_Id?               TransactionId         = null,

                                 CustomData?                   CustomData            = null,

                                 NetworkPath?                  NetworkPath           = null,

                                 IEnumerable<KeyPair>?         SignKeys              = null,
                                 IEnumerable<SignInfo>?        SignInfos             = null,
                                 IEnumerable<Signature>?       Signatures            = null,

                                 Request_Id?                   RequestId             = null,
                                 DateTimeOffset?               RequestTimestamp      = null,
                                 TimeSpan?                     RequestTimeout        = null,
                                 EventTracking_Id?             EventTrackingId       = null,
                                 SerializationFormats?         SerializationFormat   = null,
                                 CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.GetTransactionStatus(
                       new GetTransactionStatusRequest(
                           Destination,
                           TransactionId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SetChargingProfile          (Destination, EVSEId, ChargingProfile, ...)

        /// <summary>
        /// Set the charging profile of the given charging station connector.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="EVSEId">The EVSE identification to which the charging profile applies.</param>
        /// <param name="ChargingProfile">The charging profile to be set.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<SetChargingProfileResponse>

            SetChargingProfile(this ILocalControllerNode     LocalController,
                               SourceRouting                 Destination,
                               EVSE_Id                       EVSEId,
                               ChargingProfile               ChargingProfile,

                               CustomData?                   CustomData            = null,

                               NetworkPath?                  NetworkPath           = null,

                               IEnumerable<KeyPair>?         SignKeys              = null,
                               IEnumerable<SignInfo>?        SignInfos             = null,
                               IEnumerable<Signature>?       Signatures            = null,

                               Request_Id?                   RequestId             = null,
                               DateTimeOffset?               RequestTimestamp      = null,
                               TimeSpan?                     RequestTimeout        = null,
                               EventTracking_Id?             EventTrackingId       = null,
                               SerializationFormats?         SerializationFormat   = null,
                               CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.SetChargingProfile(
                       new SetChargingProfileRequest(
                           Destination,
                           EVSEId,
                           ChargingProfile,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetChargingProfiles         (Destination, EVSEId, ChargingProfile, ...)

        /// <summary>
        /// Set the charging profile of the given charging station connector.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="EVSEId">The EVSE identification to which the charging profile applies.</param>
        /// <param name="ChargingProfile">The charging profile to be set.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<GetChargingProfilesResponse>

            GetChargingProfiles(this ILocalControllerNode     LocalController,
                                SourceRouting                 Destination,
                                Int64                         GetChargingProfilesRequestId,
                                ChargingProfileCriterion      ChargingProfile,
                                EVSE_Id?                      EVSEId                = null,

                                CustomData?                   CustomData            = null,

                                NetworkPath?                  NetworkPath           = null,

                                IEnumerable<KeyPair>?         SignKeys              = null,
                                IEnumerable<SignInfo>?        SignInfos             = null,
                                IEnumerable<Signature>?       Signatures            = null,

                                Request_Id?                   RequestId             = null,
                                DateTimeOffset?               RequestTimestamp      = null,
                                TimeSpan?                     RequestTimeout        = null,
                                EventTracking_Id?             EventTrackingId       = null,
                                SerializationFormats?         SerializationFormat   = null,
                                CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.GetChargingProfiles(
                       new GetChargingProfilesRequest(
                           Destination,
                           GetChargingProfilesRequestId,
                           ChargingProfile,
                           EVSEId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region ClearChargingProfile        (Destination, ChargingProfileId, ChargingProfileCriteria, ...)

        /// <summary>
        /// Remove the charging profile at the given charging station connector.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="ChargingProfileId">An optional identification of the charging profile to clear.</param>
        /// <param name="ChargingProfileCriteria">An optional specification of the charging profile to clear.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<ClearChargingProfileResponse>

            ClearChargingProfile(this ILocalControllerNode     LocalController,
                                 SourceRouting                 Destination,
                                 ChargingProfile_Id?           ChargingProfileId         = null,
                                 ClearChargingProfile?         ChargingProfileCriteria   = null,

                                 CustomData?                   CustomData                = null,

                                 NetworkPath?                  NetworkPath               = null,

                                 IEnumerable<KeyPair>?         SignKeys                  = null,
                                 IEnumerable<SignInfo>?        SignInfos                 = null,
                                 IEnumerable<Signature>?       Signatures                = null,

                                 Request_Id?                   RequestId                 = null,
                                 DateTimeOffset?               RequestTimestamp          = null,
                                 TimeSpan?                     RequestTimeout            = null,
                                 EventTracking_Id?             EventTrackingId           = null,
                                 SerializationFormats?         SerializationFormat       = null,
                                 CancellationToken             CancellationToken         = default)


                => LocalController.OCPP.OUT.ClearChargingProfile(
                       new ClearChargingProfileRequest(
                           Destination,
                           ChargingProfileId,
                           ChargingProfileCriteria,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetCompositeSchedule        (Destination, Duration, EVSEId, ChargingRateUnit = null, ...)

        /// <summary>
        /// Return the charging schedule of the given charging station connector.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="Duration">The length of requested schedule.</param>
        /// <param name="EVSEId">The EVSE identification for which the schedule is requested. EVSE identification is 0, the charging station will calculate the expected consumption for the grid connection.</param>
        /// <param name="ChargingRateUnit">Can optionally be used to force a power or current profile.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<GetCompositeScheduleResponse>

            GetCompositeSchedule(this ILocalControllerNode     LocalController,
                                 SourceRouting                 Destination,
                                 TimeSpan                      Duration,
                                 EVSE_Id                       EVSEId,
                                 ChargingRateUnits?            ChargingRateUnit      = null,

                                 CustomData?                   CustomData            = null,

                                 NetworkPath?                  NetworkPath           = null,

                                 IEnumerable<KeyPair>?         SignKeys              = null,
                                 IEnumerable<SignInfo>?        SignInfos             = null,
                                 IEnumerable<Signature>?       Signatures            = null,

                                 Request_Id?                   RequestId             = null,
                                 DateTimeOffset?               RequestTimestamp      = null,
                                 TimeSpan?                     RequestTimeout        = null,
                                 EventTracking_Id?             EventTrackingId       = null,
                                 SerializationFormats?         SerializationFormat   = null,
                                 CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.GetCompositeSchedule(
                       new GetCompositeScheduleRequest(
                           Destination,
                           Duration,
                           EVSEId,
                           ChargingRateUnit,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region UpdateDynamicSchedule       (Destination, ChargingProfileId, ScheduleUpdate, ...)

        /// <summary>
        /// Update the dynamic charging schedule for the given charging profile.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="ChargingProfileId">The identification of the charging profile to update.</param>
        /// <param name="ScheduleUpdate">The charging schedule to update.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<UpdateDynamicScheduleResponse>

            UpdateDynamicSchedule(this ILocalControllerNode  LocalController,
                                  SourceRouting              Destination,
                                  ChargingProfile_Id         ChargingProfileId,
                                  ChargingScheduleUpdate     ScheduleUpdate,

                                  CustomData?                CustomData            = null,

                                  NetworkPath?               NetworkPath           = null,

                                  IEnumerable<KeyPair>?      SignKeys              = null,
                                  IEnumerable<SignInfo>?     SignInfos             = null,
                                  IEnumerable<Signature>?    Signatures            = null,

                                  Request_Id?                RequestId             = null,
                                  DateTimeOffset?            RequestTimestamp      = null,
                                  TimeSpan?                  RequestTimeout        = null,
                                  EventTracking_Id?          EventTrackingId       = null,
                                  SerializationFormats?      SerializationFormat   = null,
                                  CancellationToken          CancellationToken     = default)


                => LocalController.OCPP.OUT.UpdateDynamicSchedule(
                       new UpdateDynamicScheduleRequest(

                           Destination,
                           ChargingProfileId,
                           ScheduleUpdate,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region NotifyAllowedEnergyTransfer (Destination, TransactionId, AllowedEnergyTransferModes, ...)

        /// <summary>
        /// Notify the charging station about the allowed energy transfer modes of a transaction.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="TransactionId">The transaction for which the allowed energy transfer modes apply.</param>
        /// <param name="AllowedEnergyTransferModes">An enumeration of allowed energy transfer modes.</param>
        ///
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        ///
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<NotifyAllowedEnergyTransferResponse>

            NotifyAllowedEnergyTransfer(this ILocalControllerNode        LocalController,
                                        SourceRouting                    Destination,
                                        Transaction_Id                   TransactionId,
                                        IEnumerable<EnergyTransferMode>  AllowedEnergyTransferModes,

                                        CustomData?                      CustomData            = null,

                                        NetworkPath?                     NetworkPath           = null,

                                        IEnumerable<KeyPair>?            SignKeys              = null,
                                        IEnumerable<SignInfo>?           SignInfos             = null,
                                        IEnumerable<Signature>?          Signatures            = null,

                                        Request_Id?                      RequestId             = null,
                                        DateTimeOffset?                  RequestTimestamp      = null,
                                        TimeSpan?                        RequestTimeout        = null,
                                        EventTracking_Id?                EventTrackingId       = null,
                                        SerializationFormats?            SerializationFormat   = null,
                                        CancellationToken                CancellationToken     = default)


                => LocalController.OCPP.OUT.NotifyAllowedEnergyTransfer(
                       new NotifyAllowedEnergyTransferRequest(
                           Destination,
                           TransactionId,
                           AllowedEnergyTransferModes,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region UsePriorityCharging         (Destination, TransactionId, Activate, ...)

        /// <summary>
        /// Switch to the priority charging profile.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="TransactionId">The transaction for which priority charging is requested.</param>
        /// <param name="Activate">True, when priority charging was activated, or false, when it has stopped using the priority charging profile.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<UsePriorityChargingResponse>

            UsePriorityCharging(this ILocalControllerNode     LocalController,
                                SourceRouting                 Destination,
                                Transaction_Id                TransactionId,
                                Boolean                       Activate,

                                CustomData?                   CustomData            = null,

                                NetworkPath?                  NetworkPath           = null,

                                IEnumerable<KeyPair>?         SignKeys              = null,
                                IEnumerable<SignInfo>?        SignInfos             = null,
                                IEnumerable<Signature>?       Signatures            = null,

                                Request_Id?                   RequestId             = null,
                                DateTimeOffset?               RequestTimestamp      = null,
                                TimeSpan?                     RequestTimeout        = null,
                                EventTracking_Id?             EventTrackingId       = null,
                                SerializationFormats?         SerializationFormat   = null,
                                CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.UsePriorityCharging(
                       new UsePriorityChargingRequest(
                           Destination,
                           TransactionId,
                           Activate,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region UnlockConnector             (Destination, EVSEId, ConnectorId, ...)

        /// <summary>
        /// Unlock the given charging station connector.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="ConnectorId">The identifier of the connector to be unlocked.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<UnlockConnectorResponse>

            UnlockConnector(this ILocalControllerNode     LocalController,
                            SourceRouting                 Destination,
                            EVSE_Id                       EVSEId,
                            Connector_Id                  ConnectorId,

                            CustomData?                   CustomData            = null,

                            NetworkPath?                  NetworkPath           = null,

                            IEnumerable<KeyPair>?         SignKeys              = null,
                            IEnumerable<SignInfo>?        SignInfos             = null,
                            IEnumerable<Signature>?       Signatures            = null,

                            Request_Id?                   RequestId             = null,
                            DateTimeOffset?               RequestTimestamp      = null,
                            TimeSpan?                     RequestTimeout        = null,
                            EventTracking_Id?             EventTrackingId       = null,
                            SerializationFormats?         SerializationFormat   = null,
                            CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.UnlockConnector(
                       new UnlockConnectorRequest(
                           Destination,
                           EVSEId,
                           ConnectorId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion


        #region SendAFRRSignal              (Destination, ActivationTimestamp, Signal, ...)

        /// <summary>
        /// Send an aFRR signal to the charging station.
        /// The charging station uses the value of signal to select a matching power value
        /// from the v2xSignalWattCurve in the charging schedule period.
        /// </summary>
        /// <param name="Destination">The local controller identification.</param>
        /// <param name="ActivationTimestamp">The time when the signal becomes active.</param>
        /// <param name="Signal">Ther value of the signal in v2xSignalWattCurve. Usually between -1 and 1.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<AFRRSignalResponse>

            SendAFRRSignal(this ILocalControllerNode     LocalController,
                           SourceRouting                 Destination,
                           DateTime                      ActivationTimestamp,
                           AFRR_Signal                   Signal,

                           CustomData?                   CustomData            = null,

                           NetworkPath?                  NetworkPath           = null,

                           IEnumerable<KeyPair>?         SignKeys              = null,
                           IEnumerable<SignInfo>?        SignInfos             = null,
                           IEnumerable<Signature>?       Signatures            = null,

                           Request_Id?                   RequestId             = null,
                           DateTimeOffset?               RequestTimestamp      = null,
                           TimeSpan?                     RequestTimeout        = null,
                           EventTracking_Id?             EventTrackingId       = null,
                           SerializationFormats?         SerializationFormat   = null,
                           CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.AFRRSignal(
                       new AFRRSignalRequest(
                           Destination,
                           ActivationTimestamp,
                           Signal,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion


        #region SetDisplayMessage           (Destination, Message, ...)

        /// <summary>
        /// Set a display message.
        /// </summary>
        /// <param name="Message">A display message to be shown at the charging station.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<SetDisplayMessageResponse>

            SetDisplayMessage(this ILocalControllerNode     LocalController,
                              SourceRouting                 Destination,
                              MessageInfo                   Message,

                              CustomData?                   CustomData            = null,

                              NetworkPath?                  NetworkPath           = null,

                              IEnumerable<KeyPair>?         SignKeys              = null,
                              IEnumerable<SignInfo>?        SignInfos             = null,
                              IEnumerable<Signature>?       Signatures            = null,

                              Request_Id?                   RequestId             = null,
                              DateTimeOffset?               RequestTimestamp      = null,
                              TimeSpan?                     RequestTimeout        = null,
                              EventTracking_Id?             EventTrackingId       = null,
                              SerializationFormats?         SerializationFormat   = null,
                              CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.SetDisplayMessage(
                       new SetDisplayMessageRequest(
                           Destination,
                           Message,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetDisplayMessages          (Destination, GetDisplayMessagesRequestId, Ids = null, Priority = null, State = null, ...)

        /// <summary>
        /// Get all display messages.
        /// </summary>
        /// <param name="GetDisplayMessagesRequestId">The unique identification of this get display messages request.</param>
        /// <param name="Ids">An optional filter on display message identifications. This field SHALL NOT contain more ids than set in NumberOfDisplayMessages.maxLimit.</param>
        /// <param name="Priority">The optional filter on message priorities.</param>
        /// <param name="State">The optional filter on message states.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<GetDisplayMessagesResponse>

            GetDisplayMessages(this ILocalControllerNode        LocalController,
                               SourceRouting                    Destination,
                               Int32                            GetDisplayMessagesRequestId,
                               IEnumerable<DisplayMessage_Id>?  Ids                   = null,
                               MessagePriority?                 Priority              = null,
                               MessageState?                    State                 = null,

                               CustomData?                      CustomData            = null,

                               NetworkPath?                     NetworkPath           = null,

                               IEnumerable<KeyPair>?            SignKeys              = null,
                               IEnumerable<SignInfo>?           SignInfos             = null,
                               IEnumerable<Signature>?          Signatures            = null,

                               Request_Id?                      RequestId             = null,
                               DateTimeOffset?                  RequestTimestamp      = null,
                               TimeSpan?                        RequestTimeout        = null,
                               EventTracking_Id?                EventTrackingId       = null,
                               SerializationFormats?            SerializationFormat   = null,
                               CancellationToken                CancellationToken     = default)


                => LocalController.OCPP.OUT.GetDisplayMessages(
                       new GetDisplayMessagesRequest(
                           Destination,
                           GetDisplayMessagesRequestId,
                           Ids,
                           Priority,
                           State,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region ClearDisplayMessage         (Destination, DisplayMessageId, ...)

        /// <summary>
        /// Remove a display message.
        /// </summary>
        /// <param name="DisplayMessageId">The identification of the display message to be removed.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<ClearDisplayMessageResponse>

            ClearDisplayMessage(this ILocalControllerNode     LocalController,
                                SourceRouting                 Destination,
                                DisplayMessage_Id             DisplayMessageId,

                                CustomData?                   CustomData            = null,

                                NetworkPath?                  NetworkPath           = null,

                                IEnumerable<KeyPair>?         SignKeys              = null,
                                IEnumerable<SignInfo>?        SignInfos             = null,
                                IEnumerable<Signature>?       Signatures            = null,

                                Request_Id?                   RequestId             = null,
                                DateTimeOffset?               RequestTimestamp      = null,
                                TimeSpan?                     RequestTimeout        = null,
                                EventTracking_Id?             EventTrackingId       = null,
                                SerializationFormats?         SerializationFormat   = null,
                                CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.ClearDisplayMessage(
                       new ClearDisplayMessageRequest(
                           Destination,
                           DisplayMessageId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SendCostUpdated             (Destination, TotalCost, TransactionId, ...)

        /// <summary>
        /// Send updated total costs.
        /// </summary>
        /// <param name="TotalCost">The current total cost, based on the information known by the CSMS, of the transaction including taxes. In the currency configured with the configuration Variable: [Currency]</param>
        /// <param name="TransactionId">The unique transaction identification the costs are asked for.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CostUpdatedResponse>

            SendCostUpdated(this ILocalControllerNode     LocalController,
                            SourceRouting                 Destination,
                            Decimal                       TotalCost,
                            Transaction_Id                TransactionId,

                            CustomData?                   CustomData            = null,

                            NetworkPath?                  NetworkPath           = null,

                            IEnumerable<KeyPair>?         SignKeys              = null,
                            IEnumerable<SignInfo>?        SignInfos             = null,
                            IEnumerable<Signature>?       Signatures            = null,

                            Request_Id?                   RequestId             = null,
                            DateTimeOffset?               RequestTimestamp      = null,
                            TimeSpan?                     RequestTimeout        = null,
                            EventTracking_Id?             EventTrackingId       = null,
                            SerializationFormats?         SerializationFormat   = null,
                            CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.CostUpdated(
                       new CostUpdatedRequest(
                           Destination,
                           TotalCost,
                           TransactionId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region RequestCustomerInformation  (Destination, CustomerInformationRequestId, Report, Clear, CustomerIdentifier = null, IdToken = null, CustomerCertificate = null, ...)

        /// <summary>
        /// Request customer information.
        /// </summary>
        /// <param name="CustomerInformationRequestId">An unique identification of the customer information request.</param>
        /// <param name="Report">Whether the charging station should return NotifyCustomerInformationRequest messages containing information about the customer referred to.</param>
        /// <param name="Clear">Whether the charging station should clear all information about the customer referred to.</param>
        /// <param name="CustomerIdentifier">An optional e.g. vendor specific identifier of the customer this request refers to. This field contains a custom identifier other than IdToken and Certificate.</param>
        /// <param name="IdToken">An optional IdToken of the customer this request refers to.</param>
        /// <param name="CustomerCertificate">An optional certificate of the customer this request refers to.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">The timeout of this request.</param>
        /// <param name="EventTrackingId">An event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CustomerInformationResponse>

            RequestCustomerInformation(this ILocalControllerNode     LocalController,
                                       SourceRouting                 Destination,
                                       Int64                         CustomerInformationRequestId,
                                       Boolean                       Report,
                                       Boolean                       Clear,
                                       CustomerIdentifier?           CustomerIdentifier    = null,
                                       IdToken?                      IdToken               = null,
                                       CertificateHashData?          CustomerCertificate   = null,

                                       CustomData?                   CustomData            = null,

                                       NetworkPath?                  NetworkPath           = null,

                                       IEnumerable<KeyPair>?         SignKeys              = null,
                                       IEnumerable<SignInfo>?        SignInfos             = null,
                                       IEnumerable<Signature>?       Signatures            = null,

                                       Request_Id?                   RequestId             = null,
                                       DateTimeOffset?               RequestTimestamp      = null,
                                       TimeSpan?                     RequestTimeout        = null,
                                       EventTracking_Id?             EventTrackingId       = null,
                                       SerializationFormats?         SerializationFormat   = null,
                                       CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.CustomerInformation(
                       new CustomerInformationRequest(
                           Destination,
                           CustomerInformationRequestId,
                           Report,
                           Clear,
                           CustomerIdentifier,
                           IdToken,
                           CustomerCertificate,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #endregion


        // E2E Charging Tariffs Extensions

        #region SetDefaultE2EChargingTariff    (Destination, ChargingTariff,          EVSEIds = null, ...)

        /// <summary>
        /// Set a default charging tariff for the charging station,
        /// or for a subset of EVSEs of the charging station.
        /// </summary>
        /// <param name="ChargingTariff">A charging tariff.</param>
        /// <param name="EVSEIds">An optional enumeration of EVSEs the default charging tariff applies to.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<SetDefaultE2EChargingTariffResponse>

            SetDefaultE2EChargingTariff(this ILocalControllerNode     LocalController,
                                        SourceRouting                 Destination,
                                        Tariff                        ChargingTariff,
                                        IEnumerable<EVSE_Id>?         EVSEIds               = null,

                                        CustomData?                   CustomData            = null,

                                        NetworkPath?                  NetworkPath           = null,

                                        IEnumerable<KeyPair>?         SignKeys              = null,
                                        IEnumerable<SignInfo>?        SignInfos             = null,
                                        IEnumerable<Signature>?       Signatures            = null,

                                        Request_Id?                   RequestId             = null,
                                        DateTimeOffset?               RequestTimestamp      = null,
                                        TimeSpan?                     RequestTimeout        = null,
                                        EventTracking_Id?             EventTrackingId       = null,
                                        SerializationFormats?         SerializationFormat   = null,
                                        CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.SetDefaultE2EChargingTariff(
                       new SetDefaultE2EChargingTariffRequest(
                           Destination,
                           ChargingTariff,
                           EVSEIds,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetDefaultChargingTariff    (Destination,                          EVSEIds = null, ...)

        /// <summary>
        /// Get the default charging tariff(s) for the charging station and its EVSEs.
        /// </summary>
        /// <param name="EVSEIds">An optional enumeration of EVSEs the default charging tariff should be reported on.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<GetDefaultChargingTariffResponse>

            GetDefaultChargingTariff(this ILocalControllerNode     LocalController,
                                     SourceRouting                 Destination,
                                     IEnumerable<EVSE_Id>?         EVSEIds               = null,

                                     CustomData?                   CustomData            = null,

                                     NetworkPath?                  NetworkPath           = null,

                                     IEnumerable<KeyPair>?         SignKeys              = null,
                                     IEnumerable<SignInfo>?        SignInfos             = null,
                                     IEnumerable<Signature>?       Signatures            = null,

                                     Request_Id?                   RequestId             = null,
                                     DateTimeOffset?               RequestTimestamp      = null,
                                     TimeSpan?                     RequestTimeout        = null,
                                     EventTracking_Id?             EventTrackingId       = null,
                                     SerializationFormats?         SerializationFormat   = null,
                                     CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.GetDefaultChargingTariff(
                       new GetDefaultChargingTariffRequest(
                           Destination,
                           EVSEIds,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region RemoveDefaultChargingTariff (Destination, ChargingTariffId = null, EVSEIds = null, ...)

        /// <summary>
        /// Remove the default charging tariff of the charging station,
        /// or of a subset of EVSEs of the charging station.
        /// </summary>
        /// <param name="ChargingTariffId">The optional unique charging tariff identification of the default charging tariff to be removed.</param>
        /// <param name="EVSEIds">An optional enumeration of EVSEs the default charging tariff applies to.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<RemoveDefaultChargingTariffResponse>

            RemoveDefaultChargingTariff(this ILocalControllerNode     LocalController,
                                        SourceRouting                 Destination,
                                        Tariff_Id?            ChargingTariffId      = null,
                                        IEnumerable<EVSE_Id>?         EVSEIds               = null,

                                        CustomData?                   CustomData            = null,

                                        NetworkPath?                  NetworkPath           = null,

                                        IEnumerable<KeyPair>?         SignKeys              = null,
                                        IEnumerable<SignInfo>?        SignInfos             = null,
                                        IEnumerable<Signature>?       Signatures            = null,

                                        Request_Id?                   RequestId             = null,
                                        DateTimeOffset?               RequestTimestamp      = null,
                                        TimeSpan?                     RequestTimeout        = null,
                                        EventTracking_Id?             EventTrackingId       = null,
                                        SerializationFormats?         SerializationFormat   = null,
                                        CancellationToken             CancellationToken     = default)


                => LocalController.OCPP.OUT.RemoveDefaultChargingTariff(
                       new RemoveDefaultChargingTariffRequest(
                           Destination,
                           ChargingTariffId,
                           EVSEIds,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region OpenPeriodicEventStream       (ConstantStreamData, ...)

        /// <summary>
        /// Open a periodic event stream.
        /// </summary>
        /// <param name="ConstantStreamData">The stream, how often it is sent, and its monitor.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this message.</param>
        /// <param name="SignInfos">An optional enumeration of information to sign this message.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CSMS.OpenPeriodicEventStreamResponse>

            OpenPeriodicEventStream(this ILocalControllerNode  LocalController,

                                    ConstantStreamData         ConstantStreamData,

                                    CustomData?                CustomData            = null,

                                    SourceRouting?             Destination           = null,
                                    NetworkPath?               NetworkPath           = null,

                                    IEnumerable<KeyPair>?      SignKeys              = null,
                                    IEnumerable<SignInfo>?     SignInfos             = null,
                                    IEnumerable<Signature>?    Signatures            = null,

                                    Request_Id?                RequestId             = null,
                                    DateTimeOffset?            RequestTimestamp      = null,
                                    TimeSpan?                  RequestTimeout        = null,
                                    EventTracking_Id?          EventTrackingId       = null,
                                    SerializationFormats?      SerializationFormat   = null,
                                    CancellationToken          CancellationToken     = default)


                => LocalController.OCPP.OUT.OpenPeriodicEventStream(
                       new CS.OpenPeriodicEventStreamRequest(

                           Destination ?? SourceRouting.CSMS,

                           ConstantStreamData,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region ClosePeriodicEventStream      (Id, ...)

        /// <summary>
        /// Close a periodic event stream.
        /// </summary>
        /// <param name="Id">The identification of the stream.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this message.</param>
        /// <param name="SignInfos">An optional enumeration of information to sign this message.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CSMS.ClosePeriodicEventStreamResponse>

            ClosePeriodicEventStream(this ILocalControllerNode  LocalController,

                                     PeriodicEventStream_Id     Id,

                                     CustomData?                CustomData            = null,

                                     SourceRouting?             Destination           = null,
                                     NetworkPath?               NetworkPath           = null,

                                     IEnumerable<KeyPair>?      SignKeys              = null,
                                     IEnumerable<SignInfo>?     SignInfos             = null,
                                     IEnumerable<Signature>?    Signatures            = null,

                                     Request_Id?                RequestId             = null,
                                     DateTimeOffset?            RequestTimestamp      = null,
                                     TimeSpan?                  RequestTimeout        = null,
                                     EventTracking_Id?          EventTrackingId       = null,
                                     SerializationFormats?      SerializationFormat   = null,
                                     CancellationToken          CancellationToken     = default)


                => LocalController.OCPP.OUT.ClosePeriodicEventStream(
                       new CS.ClosePeriodicEventStreamRequest(

                           Destination ?? SourceRouting.CSMS,

                           Id,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region NotifyPeriodicEventStream     (Id, Pending, BaseTime, StreamDataElements, ...)

        /// <summary>
        /// Send values of a periodic event stream. Nobody confirms them.
        /// </summary>
        /// <param name="Id">The identification of the stream.</param>
        /// <param name="Pending">The number of values that wait, but are not in this message.</param>
        /// <param name="BaseTime">The time of the first value.</param>
        /// <param name="StreamDataElements">The values, and when after the base time each of them was read.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this message.</param>
        /// <param name="SignInfos">An optional enumeration of information to sign this message.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="MessageId">An optional message identification.</param>
        /// <param name="MessageTimestamp">An optional message timestamp.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this message with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this message.</param>
        public static Task<SentMessageResult>

            NotifyPeriodicEventStream(this ILocalControllerNode       LocalController,

                                      PeriodicEventStream_Id          Id,
                                      UInt32                          Pending,
                                      DateTimeOffset                  BaseTime,
                                      IEnumerable<StreamDataElement>  StreamDataElements,

                                      CustomData?                     CustomData            = null,

                                      SourceRouting?                  Destination           = null,
                                      NetworkPath?                    NetworkPath           = null,

                                      IEnumerable<KeyPair>?           SignKeys              = null,
                                      IEnumerable<SignInfo>?          SignInfos             = null,
                                      IEnumerable<Signature>?         Signatures            = null,

                                      Request_Id?                     MessageId             = null,
                                      DateTimeOffset?                 MessageTimestamp      = null,
                                      EventTracking_Id?               EventTrackingId       = null,
                                      SerializationFormats?           SerializationFormat   = null,
                                      CancellationToken               CancellationToken     = default)


                => LocalController.OCPP.OUT.NotifyPeriodicEventStream(
                       new CS.NotifyPeriodicEventStreamMessage(

                           Destination ?? SourceRouting.CSMS,

                           Id,
                           Pending,
                           BaseTime,
                           StreamDataElements,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           MessageId        ?? LocalController.OCPP.NextRequestId,
                           MessageTimestamp ?? LocalController.Now,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region ReportDERControl              (GetDERControlRequestId, Curves = null, EnterServices = null, FixedPowerFactorsAbsorbing = null, FixedPowerFactorsInjecting = null, FixedVARs = null, FrequencyDroops = null, Gradients = null, LimitMaxDischarges = null, ToBeContinued = null, ...)

        /// <summary>
        /// Report the DER controls the CSMS asked for.
        /// </summary>
        /// <param name="GetDERControlRequestId">The identification of the GetDERControl request.</param>
        /// <param name="Curves">The optional curves.</param>
        /// <param name="EnterServices">The optional enter service parameters.</param>
        /// <param name="FixedPowerFactorsAbsorbing">The optional fixed power factors when absorbing.</param>
        /// <param name="FixedPowerFactorsInjecting">The optional fixed power factors when injecting.</param>
        /// <param name="FixedVARs">The optional fixed VARs.</param>
        /// <param name="FrequencyDroops">The optional frequency droops.</param>
        /// <param name="Gradients">The optional gradients.</param>
        /// <param name="LimitMaxDischarges">The optional limits of the discharge power.</param>
        /// <param name="ToBeContinued">Whether another part of this report follows.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this message.</param>
        /// <param name="SignInfos">An optional enumeration of information to sign this message.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.ReportDERControlResponse>

            ReportDERControl(this ILocalControllerNode                             LocalController,

                             Int32                                                 GetDERControlRequestId,
                             IEnumerable<DERControlReport<DERCurve>>?              Curves                       = null,
                             IEnumerable<DERControlReport<DEREnterService>>?       EnterServices                = null,
                             IEnumerable<DERControlReport<DERFixedPowerFactor>>?   FixedPowerFactorsAbsorbing   = null,
                             IEnumerable<DERControlReport<DERFixedPowerFactor>>?   FixedPowerFactorsInjecting   = null,
                             IEnumerable<DERControlReport<DERFixedVAR>>?           FixedVARs                    = null,
                             IEnumerable<DERControlReport<DERFrequencyDroop>>?     FrequencyDroops              = null,
                             IEnumerable<DERControlReport<DERGradient>>?           Gradients                    = null,
                             IEnumerable<DERControlReport<DERLimitMaxDischarge>>?  LimitMaxDischarges           = null,
                             Boolean?                                              ToBeContinued                = null,

                             CustomData?                                           CustomData                   = null,

                             SourceRouting?                                        Destination                  = null,
                             NetworkPath?                                          NetworkPath                  = null,

                             IEnumerable<KeyPair>?                                 SignKeys                     = null,
                             IEnumerable<SignInfo>?                                SignInfos                    = null,
                             IEnumerable<Signature>?                               Signatures                   = null,

                             Request_Id?                                           RequestId                    = null,
                             DateTimeOffset?                                       RequestTimestamp             = null,
                             TimeSpan?                                             RequestTimeout               = null,
                             EventTracking_Id?                                     EventTrackingId              = null,
                             SerializationFormats?                                 SerializationFormat          = null,
                             CancellationToken                                     CancellationToken            = default)


                => LocalController.OCPP.OUT.ReportDERControl(
                       new CS.ReportDERControlRequest(

                           Destination ?? SourceRouting.CSMS,

                           GetDERControlRequestId,
                           Curves,
                           EnterServices,
                           FixedPowerFactorsAbsorbing,
                           FixedPowerFactorsInjecting,
                           FixedVARs,
                           FrequencyDroops,
                           Gradients,
                           LimitMaxDischarges,
                           ToBeContinued,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region NotifyDERAlarm                (ControlType, Timestamp, GridEventFaultType = null, AlarmEnded = null, ExtraInfo = null, ...)

        /// <summary>
        /// Notify about the beginning or the end of a grid event that a DER control has reacted to.
        /// </summary>
        /// <param name="ControlType">The type of the DER control.</param>
        /// <param name="Timestamp">When this happened.</param>
        /// <param name="GridEventFaultType">What was wrong with the grid.</param>
        /// <param name="AlarmEnded">Whether the alarm has ended.</param>
        /// <param name="ExtraInfo">Optional information about the alarm.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this message.</param>
        /// <param name="SignInfos">An optional enumeration of information to sign this message.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.NotifyDERAlarmResponse>

            NotifyDERAlarm(this ILocalControllerNode  LocalController,

                           DERControlType             ControlType,
                           DateTimeOffset             Timestamp,
                           GridEventFaultType?        GridEventFaultType    = null,
                           Boolean?                   AlarmEnded            = null,
                           String?                    ExtraInfo             = null,

                           CustomData?                CustomData            = null,

                           SourceRouting?             Destination           = null,
                           NetworkPath?               NetworkPath           = null,

                           IEnumerable<KeyPair>?      SignKeys              = null,
                           IEnumerable<SignInfo>?     SignInfos             = null,
                           IEnumerable<Signature>?    Signatures            = null,

                           Request_Id?                RequestId             = null,
                           DateTimeOffset?            RequestTimestamp      = null,
                           TimeSpan?                  RequestTimeout        = null,
                           EventTracking_Id?          EventTrackingId       = null,
                           SerializationFormats?      SerializationFormat   = null,
                           CancellationToken          CancellationToken     = default)


                => LocalController.OCPP.OUT.NotifyDERAlarm(
                       new CSMS.NotifyDERAlarmRequest(

                           Destination ?? SourceRouting.CSMS,

                           ControlType,
                           Timestamp,
                           GridEventFaultType,
                           AlarmEnded,
                           ExtraInfo,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region NotifyDERStartStop            (ControlId, Timestamp, Started, SupersededIds = null, ...)

        /// <summary>
        /// Notify about the start or the end of a scheduled DER control.
        /// </summary>
        /// <param name="ControlId">The identification of the DER control.</param>
        /// <param name="Timestamp">When this happened.</param>
        /// <param name="Started">Whether the control has started, or ended.</param>
        /// <param name="SupersededIds">The DER controls that are superseded by this one.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this message.</param>
        /// <param name="SignInfos">An optional enumeration of information to sign this message.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.NotifyDERStartStopResponse>

            NotifyDERStartStop(this ILocalControllerNode    LocalController,

                               DERControl_Id                ControlId,
                               DateTimeOffset               Timestamp,
                               Boolean                      Started,
                               IEnumerable<DERControl_Id>?  SupersededIds         = null,

                               CustomData?                  CustomData            = null,

                               SourceRouting?               Destination           = null,
                               NetworkPath?                 NetworkPath           = null,

                               IEnumerable<KeyPair>?        SignKeys              = null,
                               IEnumerable<SignInfo>?       SignInfos             = null,
                               IEnumerable<Signature>?      Signatures            = null,

                               Request_Id?                  RequestId             = null,
                               DateTimeOffset?              RequestTimestamp      = null,
                               TimeSpan?                    RequestTimeout        = null,
                               EventTracking_Id?            EventTrackingId       = null,
                               SerializationFormats?        SerializationFormat   = null,
                               CancellationToken            CancellationToken     = default)


                => LocalController.OCPP.OUT.NotifyDERStartStop(
                       new CSMS.NotifyDERStartStopRequest(

                           Destination ?? SourceRouting.CSMS,

                           ControlId,
                           Timestamp,
                           Started,
                           SupersededIds,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region SendBatterySwap               (BatterySwapRequestId, EventType, IdToken, BatteryData, ...)

        /// <summary>
        /// Notify about batteries that were put in or taken out, or not taken out in time.
        /// </summary>
        /// <param name="BatterySwapRequestId">The identification of this swap.</param>
        /// <param name="EventType">What happened to the batteries.</param>
        /// <param name="IdToken">Who swaps the batteries.</param>
        /// <param name="BatteryData">The batteries.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this message.</param>
        /// <param name="SignInfos">An optional enumeration of information to sign this message.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.BatterySwapResponse>

            SendBatterySwap(this ILocalControllerNode  LocalController,

                            Int32                      BatterySwapRequestId,
                            BatterySwapEvent           EventType,
                            IdToken                    IdToken,
                            IEnumerable<BatteryData>   BatteryData,

                            CustomData?                CustomData            = null,

                            SourceRouting?             Destination           = null,
                            NetworkPath?               NetworkPath           = null,

                            IEnumerable<KeyPair>?      SignKeys              = null,
                            IEnumerable<SignInfo>?     SignInfos             = null,
                            IEnumerable<Signature>?    Signatures            = null,

                            Request_Id?                RequestId             = null,
                            DateTimeOffset?            RequestTimestamp      = null,
                            TimeSpan?                  RequestTimeout        = null,
                            EventTracking_Id?          EventTrackingId       = null,
                            SerializationFormats?      SerializationFormat   = null,
                            CancellationToken          CancellationToken     = default)


                => LocalController.OCPP.OUT.BatterySwap(
                       new CSMS.BatterySwapRequest(

                           Destination ?? SourceRouting.CSMS,

                           BatterySwapRequestId,
                           EventType,
                           IdToken,
                           BatteryData,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region GetCertificateChainStatus     (CertificateStatusRequests, ...)

        /// <summary>
        /// Ask for the status of the certificates of a chain.
        /// </summary>
        /// <param name="CertificateStatusRequests">The certificates, and where to ask for their status.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this message.</param>
        /// <param name="SignInfos">An optional enumeration of information to sign this message.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CSMS.GetCertificateChainStatusResponse>

            GetCertificateChainStatus(this ILocalControllerNode                  LocalController,

                                      IEnumerable<CertificateStatusRequestInfo>  CertificateStatusRequests,

                                      CustomData?                                CustomData            = null,

                                      SourceRouting?                             Destination           = null,
                                      NetworkPath?                               NetworkPath           = null,

                                      IEnumerable<KeyPair>?                      SignKeys              = null,
                                      IEnumerable<SignInfo>?                     SignInfos             = null,
                                      IEnumerable<Signature>?                    Signatures            = null,

                                      Request_Id?                                RequestId             = null,
                                      DateTimeOffset?                            RequestTimestamp      = null,
                                      TimeSpan?                                  RequestTimeout        = null,
                                      EventTracking_Id?                          EventTrackingId       = null,
                                      SerializationFormats?                      SerializationFormat   = null,
                                      CancellationToken                          CancellationToken     = default)


                => LocalController.OCPP.OUT.GetCertificateChainStatus(
                       new CS.GetCertificateChainStatusRequest(

                           Destination ?? SourceRouting.CSMS,

                           CertificateStatusRequests,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region ValidateVATNumber             (VATNumber, EVSEId = null, ...)

        /// <summary>
        /// Ask whether a VAT number is valid.
        /// </summary>
        /// <param name="VATNumber">The VAT number.</param>
        /// <param name="EVSEId">The EVSE the driver is at.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this message.</param>
        /// <param name="SignInfos">An optional enumeration of information to sign this message.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.VATNumberValidationResponse>

            ValidateVATNumber(this ILocalControllerNode  LocalController,

                              String                     VATNumber,
                              EVSE_Id?                   EVSEId                = null,

                              CustomData?                CustomData            = null,

                              SourceRouting?             Destination           = null,
                              NetworkPath?               NetworkPath           = null,

                              IEnumerable<KeyPair>?      SignKeys              = null,
                              IEnumerable<SignInfo>?     SignInfos             = null,
                              IEnumerable<Signature>?    Signatures            = null,

                              Request_Id?                RequestId             = null,
                              DateTimeOffset?            RequestTimestamp      = null,
                              TimeSpan?                  RequestTimeout        = null,
                              EventTracking_Id?          EventTrackingId       = null,
                              SerializationFormats?      SerializationFormat   = null,
                              CancellationToken          CancellationToken     = default)


                => LocalController.OCPP.OUT.VATNumberValidation(
                       new CSMS.VATNumberValidationRequest(

                           Destination ?? SourceRouting.CSMS,

                           VATNumber,
                           EVSEId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region SetDERControl                 (Destination, IsDefault, ControlId, ControlType, Curve = null, EnterService = null, FixedPowerFactorAbsorbing = null, FixedPowerFactorInjecting = null, FixedVAR = null, FrequencyDroop = null, Gradient = null, LimitMaxDischarge = null, ...)

        /// <summary>
        /// Set a DER control.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
        /// <param name="IsDefault">Whether this is about default controls, or about scheduled ones.</param>
        /// <param name="ControlId">The identification of the DER control.</param>
        /// <param name="ControlType">The type of the DER control.</param>
        /// <param name="Curve">The optional curve.</param>
        /// <param name="EnterService">The optional enter service parameters.</param>
        /// <param name="FixedPowerFactorAbsorbing">The optional fixed power factor when absorbing.</param>
        /// <param name="FixedPowerFactorInjecting">The optional fixed power factor when injecting.</param>
        /// <param name="FixedVAR">The optional fixed VAR.</param>
        /// <param name="FrequencyDroop">The optional frequency droop.</param>
        /// <param name="Gradient">The optional gradient.</param>
        /// <param name="LimitMaxDischarge">The optional limit of the discharge power.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this message.</param>
        /// <param name="SignInfos">An optional enumeration of information to sign this message.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.SetDERControlResponse>

            SetDERControl(this ILocalControllerNode  LocalController,

                          SourceRouting              Destination,
                          Boolean                    IsDefault,
                          DERControl_Id              ControlId,
                          DERControlType             ControlType,
                          DERCurve?                  Curve                       = null,
                          DEREnterService?           EnterService                = null,
                          DERFixedPowerFactor?       FixedPowerFactorAbsorbing   = null,
                          DERFixedPowerFactor?       FixedPowerFactorInjecting   = null,
                          DERFixedVAR?               FixedVAR                    = null,
                          DERFrequencyDroop?         FrequencyDroop              = null,
                          DERGradient?               Gradient                    = null,
                          DERLimitMaxDischarge?      LimitMaxDischarge           = null,

                          CustomData?                CustomData                  = null,

                          NetworkPath?               NetworkPath                 = null,

                          IEnumerable<KeyPair>?      SignKeys                    = null,
                          IEnumerable<SignInfo>?     SignInfos                   = null,
                          IEnumerable<Signature>?    Signatures                  = null,

                          Request_Id?                RequestId                   = null,
                          DateTimeOffset?            RequestTimestamp            = null,
                          TimeSpan?                  RequestTimeout              = null,
                          EventTracking_Id?          EventTrackingId             = null,
                          SerializationFormats?      SerializationFormat         = null,
                          CancellationToken          CancellationToken           = default)


                => LocalController.OCPP.OUT.SetDERControl(
                       new CSMS.SetDERControlRequest(

                           Destination,

                           IsDefault,
                           ControlId,
                           ControlType,
                           Curve,
                           EnterService,
                           FixedPowerFactorAbsorbing,
                           FixedPowerFactorInjecting,
                           FixedVAR,
                           FrequencyDroop,
                           Gradient,
                           LimitMaxDischarge,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region GetDERControl                 (Destination, GetDERControlRequestId, IsDefault = null, ControlType = null, ControlId = null, ...)

        /// <summary>
        /// Ask for a report of DER controls.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
        /// <param name="GetDERControlRequestId">The identification of the GetDERControl request.</param>
        /// <param name="IsDefault">Whether this is about default controls, or about scheduled ones.</param>
        /// <param name="ControlType">The type of the DER control.</param>
        /// <param name="ControlId">The identification of the DER control.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this message.</param>
        /// <param name="SignInfos">An optional enumeration of information to sign this message.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.GetDERControlResponse>

            GetDERControl(this ILocalControllerNode  LocalController,

                          SourceRouting              Destination,
                          Int32                      GetDERControlRequestId,
                          Boolean?                   IsDefault             = null,
                          DERControlType?            ControlType           = null,
                          DERControl_Id?             ControlId             = null,

                          CustomData?                CustomData            = null,

                          NetworkPath?               NetworkPath           = null,

                          IEnumerable<KeyPair>?      SignKeys              = null,
                          IEnumerable<SignInfo>?     SignInfos             = null,
                          IEnumerable<Signature>?    Signatures            = null,

                          Request_Id?                RequestId             = null,
                          DateTimeOffset?            RequestTimestamp      = null,
                          TimeSpan?                  RequestTimeout        = null,
                          EventTracking_Id?          EventTrackingId       = null,
                          SerializationFormats?      SerializationFormat   = null,
                          CancellationToken          CancellationToken     = default)


                => LocalController.OCPP.OUT.GetDERControl(
                       new CSMS.GetDERControlRequest(

                           Destination,

                           GetDERControlRequestId,
                           IsDefault,
                           ControlType,
                           ControlId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region ClearDERControl               (Destination, IsDefault, ControlType = null, ControlId = null, ...)

        /// <summary>
        /// Clear DER controls.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
        /// <param name="IsDefault">Whether this is about default controls, or about scheduled ones.</param>
        /// <param name="ControlType">The type of the DER control.</param>
        /// <param name="ControlId">The identification of the DER control.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this message.</param>
        /// <param name="SignInfos">An optional enumeration of information to sign this message.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.ClearDERControlResponse>

            ClearDERControl(this ILocalControllerNode  LocalController,

                            SourceRouting              Destination,
                            Boolean                    IsDefault,
                            DERControlType?            ControlType           = null,
                            DERControl_Id?             ControlId             = null,

                            CustomData?                CustomData            = null,

                            NetworkPath?               NetworkPath           = null,

                            IEnumerable<KeyPair>?      SignKeys              = null,
                            IEnumerable<SignInfo>?     SignInfos             = null,
                            IEnumerable<Signature>?    Signatures            = null,

                            Request_Id?                RequestId             = null,
                            DateTimeOffset?            RequestTimestamp      = null,
                            TimeSpan?                  RequestTimeout        = null,
                            EventTracking_Id?          EventTrackingId       = null,
                            SerializationFormats?      SerializationFormat   = null,
                            CancellationToken          CancellationToken     = default)


                => LocalController.OCPP.OUT.ClearDERControl(
                       new CSMS.ClearDERControlRequest(

                           Destination,

                           IsDefault,
                           ControlType,
                           ControlId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region AdjustPeriodicEventStream     (Destination, StreamId, Parameters, ...)

        /// <summary>
        /// Change how often a periodic event stream is sent.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
        /// <param name="StreamId">The identification of the stream.</param>
        /// <param name="Parameters">How often to send the stream.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this message.</param>
        /// <param name="SignInfos">An optional enumeration of information to sign this message.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.AdjustPeriodicEventStreamResponse>

            AdjustPeriodicEventStream(this ILocalControllerNode      LocalController,

                                      SourceRouting                  Destination,
                                      PeriodicEventStream_Id         StreamId,
                                      PeriodicEventStreamParameters  Parameters,

                                      CustomData?                    CustomData            = null,

                                      NetworkPath?                   NetworkPath           = null,

                                      IEnumerable<KeyPair>?          SignKeys              = null,
                                      IEnumerable<SignInfo>?         SignInfos             = null,
                                      IEnumerable<Signature>?        Signatures            = null,

                                      Request_Id?                    RequestId             = null,
                                      DateTimeOffset?                RequestTimestamp      = null,
                                      TimeSpan?                      RequestTimeout        = null,
                                      EventTracking_Id?              EventTrackingId       = null,
                                      SerializationFormats?          SerializationFormat   = null,
                                      CancellationToken              CancellationToken     = default)


                => LocalController.OCPP.OUT.AdjustPeriodicEventStream(
                       new CSMS.AdjustPeriodicEventStreamRequest(

                           Destination,

                           StreamId,
                           Parameters,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region GetPeriodicEventStreams       (Destination, ...)

        /// <summary>
        /// Ask for all open periodic event streams.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this message.</param>
        /// <param name="SignInfos">An optional enumeration of information to sign this message.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.GetPeriodicEventStreamsResponse>

            GetPeriodicEventStreams(this ILocalControllerNode  LocalController,

                                    SourceRouting              Destination,

                                    CustomData?                CustomData            = null,

                                    NetworkPath?               NetworkPath           = null,

                                    IEnumerable<KeyPair>?      SignKeys              = null,
                                    IEnumerable<SignInfo>?     SignInfos             = null,
                                    IEnumerable<Signature>?    Signatures            = null,

                                    Request_Id?                RequestId             = null,
                                    DateTimeOffset?            RequestTimestamp      = null,
                                    TimeSpan?                  RequestTimeout        = null,
                                    EventTracking_Id?          EventTrackingId       = null,
                                    SerializationFormats?      SerializationFormat   = null,
                                    CancellationToken          CancellationToken     = default)


                => LocalController.OCPP.OUT.GetPeriodicEventStreams(
                       new CSMS.GetPeriodicEventStreamsRequest(

                           Destination,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region RequestBatterySwap            (Destination, RequestBatterySwapRequestId, IdToken, ...)

        /// <summary>
        /// Request a battery swap for the given identification token.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
        /// <param name="RequestBatterySwapRequestId">The identification of this swap.</param>
        /// <param name="IdToken">Who swaps the batteries.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this message.</param>
        /// <param name="SignInfos">An optional enumeration of information to sign this message.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.RequestBatterySwapResponse>

            RequestBatterySwap(this ILocalControllerNode  LocalController,

                               SourceRouting              Destination,
                               Int32                      RequestBatterySwapRequestId,
                               IdToken                    IdToken,

                               CustomData?                CustomData            = null,

                               NetworkPath?               NetworkPath           = null,

                               IEnumerable<KeyPair>?      SignKeys              = null,
                               IEnumerable<SignInfo>?     SignInfos             = null,
                               IEnumerable<Signature>?    Signatures            = null,

                               Request_Id?                RequestId             = null,
                               DateTimeOffset?            RequestTimestamp      = null,
                               TimeSpan?                  RequestTimeout        = null,
                               EventTracking_Id?          EventTrackingId       = null,
                               SerializationFormats?      SerializationFormat   = null,
                               CancellationToken          CancellationToken     = default)


                => LocalController.OCPP.OUT.RequestBatterySwap(
                       new CSMS.RequestBatterySwapRequest(

                           Destination,

                           RequestBatterySwapRequestId,
                           IdToken,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? LocalController.OCPP.NextRequestId,
                           RequestTimestamp ?? LocalController.Now,
                           RequestTimeout   ?? LocalController.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath      ?? NetworkPath.From(LocalController.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion


    }

}
