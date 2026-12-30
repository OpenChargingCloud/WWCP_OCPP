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

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// Extension methods for all Charging Station Management System nodes.
    /// </summary>
    public static class ICSMSNodeExtensions
    {

        #region Reset                       (Destination, ResetType, EVSEId = null, ...)

        /// <summary>
        /// Reset the given charging station/networking node.
        /// </summary>
        /// <param name="Destination">The charging station/networking node identification.</param>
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
        public static Task<CS.ResetResponse>

            Reset(this ICSMSNode           CSMS,
                  SourceRouting            Destination,
                  ResetType                ResetType,
                  EVSE_Id?                 EVSEId                = null,

                  IEnumerable<KeyPair>?    SignKeys              = null,
                  IEnumerable<SignInfo>?   SignInfos             = null,
                  IEnumerable<Signature>?  Signatures            = null,

                  CustomData?              CustomData            = null,

                  Request_Id?              RequestId             = null,
                  DateTimeOffset?          RequestTimestamp      = null,
                  TimeSpan?                RequestTimeout        = null,
                  EventTracking_Id?        EventTrackingId       = null,
                  SerializationFormats?    SerializationFormat   = null,
                  CancellationToken        CancellationToken     = default)

                => CSMS.OCPP.OUT.Reset(
                       new ResetRequest(
                           Destination,
                           ResetType,
                           EVSEId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region UpdateFirmware              (Destination, Firmware, UpdateFirmwareRequestId, ...)

        /// <summary>
        /// Initiate a firmware update of the given charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.UpdateFirmwareResponse>

            UpdateFirmware(this ICSMSNode           CSMS,
                           SourceRouting            Destination,
                           Firmware                 Firmware,
                           Int32                    UpdateFirmwareRequestId,
                           Byte?                    Retries               = null,
                           TimeSpan?                RetryInterval         = null,

                           IEnumerable<KeyPair>?    SignKeys              = null,
                           IEnumerable<SignInfo>?   SignInfos             = null,
                           IEnumerable<Signature>?  Signatures            = null,

                           CustomData?              CustomData            = null,

                           Request_Id?              RequestId             = null,
                           DateTimeOffset?          RequestTimestamp      = null,
                           TimeSpan?                RequestTimeout        = null,
                           EventTracking_Id?        EventTrackingId       = null,
                           SerializationFormats?    SerializationFormat   = null,
                           CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.UpdateFirmware(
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

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region PublishFirmware             (Destination, PublishFirmwareRequestId, DownloadLocation, MD5Checksum, Retries = null, RetryInterval = null, ...)

        /// <summary>
        /// Publish a firmware onto a local controller.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.PublishFirmwareResponse>

            PublishFirmware(this ICSMSNode           CSMS,
                            SourceRouting            Destination,
                            Int32                    PublishFirmwareRequestId,
                            URL                      DownloadLocation,
                            String                   MD5Checksum,
                            Byte?                    Retries               = null,
                            TimeSpan?                RetryInterval         = null,

                            IEnumerable<KeyPair>?    SignKeys              = null,
                            IEnumerable<SignInfo>?   SignInfos             = null,
                            IEnumerable<Signature>?  Signatures            = null,

                            CustomData?              CustomData            = null,

                            Request_Id?              RequestId             = null,
                            DateTimeOffset?          RequestTimestamp      = null,
                            TimeSpan?                RequestTimeout        = null,
                            EventTracking_Id?        EventTrackingId       = null,
                            SerializationFormats?    SerializationFormat   = null,
                            CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.PublishFirmware(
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

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region UnpublishFirmware           (Destination, MD5Checksum, ...)

        /// <summary>
        /// Unpublish a firmware from a local controller.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.UnpublishFirmwareResponse>

            UnpublishFirmware(this ICSMSNode           CSMS,
                              SourceRouting            Destination,
                              String                   MD5Checksum,

                              IEnumerable<KeyPair>?    SignKeys              = null,
                              IEnumerable<SignInfo>?   SignInfos             = null,
                              IEnumerable<Signature>?  Signatures            = null,

                              CustomData?              CustomData            = null,

                              Request_Id?              RequestId             = null,
                              DateTimeOffset?          RequestTimestamp      = null,
                              TimeSpan?                RequestTimeout        = null,
                              EventTracking_Id?        EventTrackingId       = null,
                              SerializationFormats?    SerializationFormat   = null,
                              CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.UnpublishFirmware(
                       new UnpublishFirmwareRequest(
                           Destination,
                           MD5Checksum,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetBaseReport               (Destination, GetBaseReportRequestId, ReportBase, ...)

        /// <summary>
        /// Retrieve the base report from the charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.GetBaseReportResponse>

            GetBaseReport(this ICSMSNode           CSMS,
                          SourceRouting            Destination,
                          Int64                    GetBaseReportRequestId,
                          ReportBase               ReportBase,

                          IEnumerable<KeyPair>?    SignKeys              = null,
                          IEnumerable<SignInfo>?   SignInfos             = null,
                          IEnumerable<Signature>?  Signatures            = null,

                          CustomData?              CustomData            = null,

                          Request_Id?              RequestId             = null,
                          DateTimeOffset?          RequestTimestamp      = null,
                          TimeSpan?                RequestTimeout        = null,
                          EventTracking_Id?        EventTrackingId       = null,
                          SerializationFormats?    SerializationFormat   = null,
                          CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.GetBaseReport(
                       new GetBaseReportRequest(
                           Destination,
                           GetBaseReportRequestId,
                           ReportBase,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetReport                   (Destination, GetReportRequestId, ComponentCriteria, ComponentVariables, ...)

        /// <summary>
        /// Retrieve reports from the charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
        /// <param name="GetReportRequestId">The networking node identification.</param>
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
        public static Task<CS.GetReportResponse>

            GetReport(this ICSMSNode                  CSMS,
                      SourceRouting                   Destination,
                      Int32                           GetReportRequestId,
                      IEnumerable<ComponentCriteria>  ComponentCriteria,
                      IEnumerable<ComponentVariable>  ComponentVariables,

                      IEnumerable<KeyPair>?           SignKeys              = null,
                      IEnumerable<SignInfo>?          SignInfos             = null,
                      IEnumerable<Signature>?         Signatures            = null,

                      CustomData?                     CustomData            = null,

                      Request_Id?                     RequestId             = null,
                      DateTimeOffset?                 RequestTimestamp      = null,
                      TimeSpan?                       RequestTimeout        = null,
                      EventTracking_Id?               EventTrackingId       = null,
                      SerializationFormats?           SerializationFormat   = null,
                      CancellationToken               CancellationToken     = default)


                => CSMS.OCPP.OUT.GetReport(
                       new GetReportRequest(
                           Destination,
                           GetReportRequestId,
                           ComponentCriteria,
                           ComponentVariables,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetLog                      (Destination, LogRequestId, LogType, Log, Retries = null, RetryInterval = null, ...)

        /// <summary>
        /// Retrieve log files from the charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.GetLogResponse>

            GetLog(this ICSMSNode           CSMS,
                   SourceRouting            Destination,
                   Int32                    LogRequestId,
                   LogType                  LogType,
                   LogParameters            Log,
                   Byte?                    Retries               = null,
                   TimeSpan?                RetryInterval         = null,

                   IEnumerable<KeyPair>?    SignKeys              = null,
                   IEnumerable<SignInfo>?   SignInfos             = null,
                   IEnumerable<Signature>?  Signatures            = null,

                   CustomData?              CustomData            = null,

                   Request_Id?              RequestId             = null,
                   DateTimeOffset?          RequestTimestamp      = null,
                   TimeSpan?                RequestTimeout        = null,
                   EventTracking_Id?        EventTrackingId       = null,
                   SerializationFormats?    SerializationFormat   = null,
                   CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.GetLog(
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

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion


        #region SetVariables                (Destination, VariableData, DataConsistencyModel = null, ...)

        /// <summary>
        /// Set variable data on a charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.SetVariablesResponse>

            SetVariables(this ICSMSNode                CSMS,
                         SourceRouting                 Destination,
                         IEnumerable<SetVariableData>  VariableData,
                         DataConsistencyModel?         DataConsistencyModel   = null,

                         IEnumerable<KeyPair>?         SignKeys               = null,
                         IEnumerable<SignInfo>?        SignInfos              = null,
                         IEnumerable<Signature>?       Signatures             = null,

                         CustomData?                   CustomData             = null,

                         Request_Id?                   RequestId              = null,
                         DateTimeOffset?               RequestTimestamp       = null,
                         TimeSpan?                     RequestTimeout         = null,
                         EventTracking_Id?             EventTrackingId        = null,
                         SerializationFormats?         SerializationFormat    = null,
                         CancellationToken             CancellationToken      = default)


                => CSMS.OCPP.OUT.SetVariables(
                       new SetVariablesRequest(
                           Destination,
                           VariableData,
                           DataConsistencyModel,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetVariables                (Destination, VariableData, ...)

        /// <summary>
        /// Get variable data from a charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.GetVariablesResponse>

            GetVariables(this ICSMSNode                CSMS,
                         SourceRouting                 Destination,
                         IEnumerable<GetVariableData>  VariableData,

                         IEnumerable<KeyPair>?         SignKeys              = null,
                         IEnumerable<SignInfo>?        SignInfos             = null,
                         IEnumerable<Signature>?       Signatures            = null,

                         CustomData?                   CustomData            = null,

                         Request_Id?                   RequestId             = null,
                         DateTimeOffset?               RequestTimestamp      = null,
                         TimeSpan?                     RequestTimeout        = null,
                         EventTracking_Id?             EventTrackingId       = null,
                         SerializationFormats?         SerializationFormat   = null,
                         CancellationToken             CancellationToken     = default)


                => CSMS.OCPP.OUT.GetVariables(
                       new GetVariablesRequest(
                           Destination,
                           VariableData,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SetMonitoringBase           (Destination, MonitoringBase, ...)

        /// <summary>
        /// Set the monitoring base of a charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.SetMonitoringBaseResponse>

            SetMonitoringBase(this ICSMSNode           CSMS,
                              SourceRouting            Destination,
                              MonitoringBase           MonitoringBase,

                              IEnumerable<KeyPair>?    SignKeys              = null,
                              IEnumerable<SignInfo>?   SignInfos             = null,
                              IEnumerable<Signature>?  Signatures            = null,

                              CustomData?              CustomData            = null,

                              Request_Id?              RequestId             = null,
                              DateTimeOffset?          RequestTimestamp      = null,
                              TimeSpan?                RequestTimeout        = null,
                              EventTracking_Id?        EventTrackingId       = null,
                              SerializationFormats?    SerializationFormat   = null,
                              CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.SetMonitoringBase(
                       new SetMonitoringBaseRequest(
                           Destination,
                           MonitoringBase,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetMonitoringReport         (Destination, GetMonitoringReportRequestId, MonitoringCriteria, ComponentVariables, ...)

        /// <summary>
        /// Get monitoring report from a charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
        /// <param name="GetMonitoringReportRequestId">The networking node identification.</param>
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
        public static Task<CS.GetMonitoringReportResponse>

            GetMonitoringReport(this ICSMSNode                    CSMS,
                                SourceRouting                     Destination,
                                Int32                             GetMonitoringReportRequestId,
                                IEnumerable<MonitoringCriterion>  MonitoringCriteria,
                                IEnumerable<ComponentVariable>    ComponentVariables,

                                IEnumerable<KeyPair>?             SignKeys              = null,
                                IEnumerable<SignInfo>?            SignInfos             = null,
                                IEnumerable<Signature>?           Signatures            = null,

                                CustomData?                       CustomData            = null,

                                Request_Id?                       RequestId             = null,
                                DateTimeOffset?                   RequestTimestamp      = null,
                                TimeSpan?                         RequestTimeout        = null,
                                EventTracking_Id?                 EventTrackingId       = null,
                                SerializationFormats?             SerializationFormat   = null,
                                CancellationToken                 CancellationToken     = default)


                => CSMS.OCPP.OUT.GetMonitoringReport(
                       new GetMonitoringReportRequest(
                           Destination,
                           GetMonitoringReportRequestId,
                           MonitoringCriteria,
                           ComponentVariables,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SetMonitoringLevel          (Destination, Severity, ...)

        /// <summary>
        /// Set the monitoring level on a charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.SetMonitoringLevelResponse>

            SetMonitoringLevel(this ICSMSNode           CSMS,
                               SourceRouting            Destination,
                               Severities               Severity,

                               IEnumerable<KeyPair>?    SignKeys              = null,
                               IEnumerable<SignInfo>?   SignInfos             = null,
                               IEnumerable<Signature>?  Signatures            = null,

                               CustomData?              CustomData            = null,

                               Request_Id?              RequestId             = null,
                               DateTimeOffset?          RequestTimestamp      = null,
                               TimeSpan?                RequestTimeout        = null,
                               EventTracking_Id?        EventTrackingId       = null,
                               SerializationFormats?    SerializationFormat   = null,
                               CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.SetMonitoringLevel(
                       new SetMonitoringLevelRequest(
                           Destination,
                           Severity,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SetVariableMonitoring       (Destination, MonitoringData, ...)

        /// <summary>
        /// Set a variable monitoring on a charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.SetVariableMonitoringResponse>

            SetVariableMonitoring(this ICSMSNode                  CSMS,
                                  SourceRouting                   Destination,
                                  IEnumerable<SetMonitoringData>  MonitoringData,

                                  IEnumerable<KeyPair>?           SignKeys              = null,
                                  IEnumerable<SignInfo>?          SignInfos             = null,
                                  IEnumerable<Signature>?         Signatures            = null,

                                  CustomData?                     CustomData            = null,

                                  Request_Id?                     RequestId             = null,
                                  DateTimeOffset?                 RequestTimestamp      = null,
                                  TimeSpan?                       RequestTimeout        = null,
                                  EventTracking_Id?               EventTrackingId       = null,
                                  SerializationFormats?           SerializationFormat   = null,
                                  CancellationToken               CancellationToken     = default)


                => CSMS.OCPP.OUT.SetVariableMonitoring(
                       new SetVariableMonitoringRequest(
                           Destination,
                           MonitoringData,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region ClearVariableMonitoring     (Destination, VariableMonitoringIds, ...)

        /// <summary>
        /// Delete a variable monitoring on a charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.ClearVariableMonitoringResponse>

            ClearVariableMonitoring(this ICSMSNode                      CSMS,
                                    SourceRouting                       Destination,
                                    IEnumerable<VariableMonitoring_Id>  VariableMonitoringIds,

                                    IEnumerable<KeyPair>?               SignKeys              = null,
                                    IEnumerable<SignInfo>?              SignInfos             = null,
                                    IEnumerable<Signature>?             Signatures            = null,

                                    CustomData?                         CustomData            = null,

                                    Request_Id?                         RequestId             = null,
                                    DateTimeOffset?                     RequestTimestamp      = null,
                                    TimeSpan?                           RequestTimeout        = null,
                                    EventTracking_Id?                   EventTrackingId       = null,
                                    SerializationFormats?               SerializationFormat   = null,
                                    CancellationToken                   CancellationToken     = default)


                => CSMS.OCPP.OUT.ClearVariableMonitoring(
                       new ClearVariableMonitoringRequest(
                           Destination,
                           VariableMonitoringIds,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SetNetworkProfile           (Destination, ConfigurationSlot, NetworkConnectionProfile, ...)

        /// <summary>
        /// Set the network profile of a charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.SetNetworkProfileResponse>

            SetNetworkProfile(this ICSMSNode            CSMS,
                              SourceRouting             Destination,
                              Int32                     ConfigurationSlot,
                              NetworkConnectionProfile  NetworkConnectionProfile,

                              IEnumerable<KeyPair>?     SignKeys              = null,
                              IEnumerable<SignInfo>?    SignInfos             = null,
                              IEnumerable<Signature>?   Signatures            = null,

                              CustomData?               CustomData            = null,

                              Request_Id?               RequestId             = null,
                              DateTimeOffset?           RequestTimestamp      = null,
                              TimeSpan?                 RequestTimeout        = null,
                              EventTracking_Id?         EventTrackingId       = null,
                              SerializationFormats?     SerializationFormat   = null,
                              CancellationToken         CancellationToken     = default)


                => CSMS.OCPP.OUT.SetNetworkProfile(
                       new SetNetworkProfileRequest(
                           Destination,
                           ConfigurationSlot,
                           NetworkConnectionProfile,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region ChangeAvailability          (Destination, OperationalStatus, EVSE = null, ...)

        /// <summary>
        /// Change the availability of the given charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.ChangeAvailabilityResponse>

            ChangeAvailability(this ICSMSNode           CSMS,
                               SourceRouting            Destination,
                               OperationalStatus        OperationalStatus,

                               EVSE?                    EVSE                  = null,

                               IEnumerable<KeyPair>?    SignKeys              = null,
                               IEnumerable<SignInfo>?   SignInfos             = null,
                               IEnumerable<Signature>?  Signatures            = null,

                               CustomData?              CustomData            = null,

                               Request_Id?              RequestId             = null,
                               DateTimeOffset?          RequestTimestamp      = null,
                               TimeSpan?                RequestTimeout        = null,
                               EventTracking_Id?        EventTrackingId       = null,
                               SerializationFormats?    SerializationFormat   = null,
                               CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.ChangeAvailability(
                       new ChangeAvailabilityRequest(
                           Destination,
                           OperationalStatus,
                           EVSE,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region TriggerMessage              (Destination, RequestedMessage, EVSEId = null, CustomTrigger = null, ...)

        /// <summary>
        /// Create a trigger for the given message at the given charging station connector.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.TriggerMessageResponse>

            TriggerMessage(this ICSMSNode           CSMS,
                           SourceRouting            Destination,
                           MessageTrigger           RequestedMessage,
                           EVSE?                    EVSE                  = null,
                           String?                  CustomTrigger         = null,

                           IEnumerable<KeyPair>?    SignKeys              = null,
                           IEnumerable<SignInfo>?   SignInfos             = null,
                           IEnumerable<Signature>?  Signatures            = null,

                           CustomData?              CustomData            = null,

                           Request_Id?              RequestId             = null,
                           DateTimeOffset?          RequestTimestamp      = null,
                           TimeSpan?                RequestTimeout        = null,
                           EventTracking_Id?        EventTrackingId       = null,
                           SerializationFormats?    SerializationFormat   = null,
                           CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.TriggerMessage(
                       new TriggerMessageRequest(
                           Destination,
                           RequestedMessage,
                           EVSE,
                           CustomTrigger,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region TransferData                (Destination, VendorId, MessageId = null, Data = null, ...)

        /// <summary>
        /// Transfer the given data to the given charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
        /// <param name="VendorId">The vendor identification or namespace of the given message.</param>
        /// <param name="MessageId">An optional message identification field.</param>
        /// <param name="Data">Optional message data as text without specified length or format.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<DataTransferResponse>

            TransferData(this ICSMSNode           CSMS,
                         SourceRouting            Destination,
                         Vendor_Id                VendorId,
                         Message_Id?              MessageId             = null,
                         JToken?                  Data                  = null,

                         IEnumerable<KeyPair>?    SignKeys              = null,
                         IEnumerable<SignInfo>?   SignInfos             = null,
                         IEnumerable<Signature>?  Signatures            = null,

                         Request_Id?              RequestId             = null,
                         DateTimeOffset?          RequestTimestamp      = null,
                         TimeSpan?                RequestTimeout        = null,
                         EventTracking_Id?        EventTrackingId       = null,
                         SerializationFormats?    SerializationFormat   = null,
                         CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.DataTransfer(
                       new DataTransferRequest(
                           Destination,
                           VendorId,
                           MessageId,
                           Data,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion


        #region SendSignedCertificate       (Destination, CertificateChain, CertificateType = null, ...)

        /// <summary>
        /// Send the signed certificate to the given charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.CertificateSignedResponse>

            SendSignedCertificate(this ICSMSNode           CSMS,
                                  SourceRouting            Destination,
                                  OCPP.CertificateChain    CertificateChain,
                                  CertificateSigningUse?   CertificateType       = null,
                                  Int32?                   SignCertificateRequestId   = null,

                                  IEnumerable<KeyPair>?    SignKeys              = null,
                                  IEnumerable<SignInfo>?   SignInfos             = null,
                                  IEnumerable<Signature>?  Signatures            = null,

                                  CustomData?              CustomData            = null,

                                  Request_Id?              RequestId             = null,
                                  DateTimeOffset?          RequestTimestamp      = null,
                                  TimeSpan?                RequestTimeout        = null,
                                  EventTracking_Id?        EventTrackingId       = null,
                                  SerializationFormats?    SerializationFormat   = null,
                                  CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.CertificateSigned(
                       new CertificateSignedRequest(
                           Destination,
                           CertificateChain,
                           CertificateType,
                           SignCertificateRequestId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region InstallCertificate          (Destination, CertificateType, Certificate, CertificateGroup = null, ...)

        /// <summary>
        /// Install the given certificate within the charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.InstallCertificateResponse>

            InstallCertificate(this ICSMSNode           CSMS,
                               SourceRouting            Destination,
                               InstallCertificateUse    CertificateType,
                               OCPP.Certificate         Certificate,
                               CertificateGroup?        CertificateGroup      = null,

                               IEnumerable<KeyPair>?    SignKeys              = null,
                               IEnumerable<SignInfo>?   SignInfos             = null,
                               IEnumerable<Signature>?  Signatures            = null,

                               CustomData?              CustomData            = null,

                               Request_Id?              RequestId             = null,
                               DateTimeOffset?          RequestTimestamp      = null,
                               TimeSpan?                RequestTimeout        = null,
                               EventTracking_Id?        EventTrackingId       = null,
                               SerializationFormats?    SerializationFormat   = null,
                               CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.InstallCertificate(
                       new InstallCertificateRequest(
                           Destination,
                           CertificateType,
                           Certificate,
                           CertificateGroup,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetInstalledCertificateIds  (Destination, CertificateTypes, ...)

        /// <summary>
        /// Retrieve a list of all installed certificates within the charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.GetInstalledCertificateIdsResponse>

            GetInstalledCertificateIds(this ICSMSNode                     CSMS,
                                       SourceRouting                      Destination,
                                       IEnumerable<GetCertificateIdUse>?  CertificateTypes      = null,

                                       IEnumerable<KeyPair>?              SignKeys              = null,
                                       IEnumerable<SignInfo>?             SignInfos             = null,
                                       IEnumerable<Signature>?            Signatures            = null,

                                       CustomData?                        CustomData            = null,

                                       Request_Id?                        RequestId             = null,
                                       DateTimeOffset?                    RequestTimestamp      = null,
                                       TimeSpan?                          RequestTimeout        = null,
                                       EventTracking_Id?                  EventTrackingId       = null,
                                       SerializationFormats?              SerializationFormat   = null,
                                       CancellationToken                  CancellationToken     = default)


                => CSMS.OCPP.OUT.GetInstalledCertificateIds(
                       new GetInstalledCertificateIdsRequest(
                           Destination,
                           CertificateTypes,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region DeleteCertificate           (Destination, CertificateHashData, ...)

        /// <summary>
        /// Delete the given certificate on the charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.DeleteCertificateResponse>

            DeleteCertificate(this ICSMSNode           CSMS,
                              SourceRouting            Destination,
                              CertificateHashData      CertificateHashData,

                              IEnumerable<KeyPair>?    SignKeys              = null,
                              IEnumerable<SignInfo>?   SignInfos             = null,
                              IEnumerable<Signature>?  Signatures            = null,

                              CustomData?              CustomData            = null,

                              Request_Id?              RequestId             = null,
                              DateTimeOffset?          RequestTimestamp      = null,
                              TimeSpan?                RequestTimeout        = null,
                              EventTracking_Id?        EventTrackingId       = null,
                              SerializationFormats?    SerializationFormat   = null,
                              CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.DeleteCertificate(
                       new DeleteCertificateRequest(
                           Destination,
                           CertificateHashData,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region NotifyCRLAvailability       (Destination, NotifyCRLRequestId, Availability, Location, ...)

        /// <summary>
        /// Delete the given certificate on the charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.NotifyCRLResponse>

            NotifyCRLAvailability(this ICSMSNode           CSMS,
                                  SourceRouting            Destination,
                                  Int32                    NotifyCRLRequestId,
                                  NotifyCRLStatus          Availability,
                                  URL?                     Location,

                                  IEnumerable<KeyPair>?    SignKeys              = null,
                                  IEnumerable<SignInfo>?   SignInfos             = null,
                                  IEnumerable<Signature>?  Signatures            = null,

                                  CustomData?              CustomData            = null,

                                  Request_Id?              RequestId             = null,
                                  DateTimeOffset?          RequestTimestamp      = null,
                                  TimeSpan?                RequestTimeout        = null,
                                  EventTracking_Id?        EventTrackingId       = null,
                                  SerializationFormats?    SerializationFormat   = null,
                                  CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.NotifyCRL(
                       new NotifyCRLRequest(
                           Destination,
                           NotifyCRLRequestId,
                           Availability,
                           Location,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion


        #region GetLocalListVersion         (Destination, ...)

        /// <summary>
        /// Return the local white list of the given charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.GetLocalListVersionResponse>

            GetLocalListVersion(this ICSMSNode           CSMS,
                                SourceRouting            Destination,

                                IEnumerable<KeyPair>?    SignKeys              = null,
                                IEnumerable<SignInfo>?   SignInfos             = null,
                                IEnumerable<Signature>?  Signatures            = null,

                                CustomData?              CustomData            = null,

                                Request_Id?              RequestId             = null,
                                DateTimeOffset?          RequestTimestamp      = null,
                                TimeSpan?                RequestTimeout        = null,
                                EventTracking_Id?        EventTrackingId       = null,
                                SerializationFormats?    SerializationFormat   = null,
                                CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.GetLocalListVersion(
                       new GetLocalListVersionRequest(
                           Destination,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SendLocalList               (Destination, ListVersion, UpdateType, LocalAuthorizationList = null, ...)

        /// <summary>
        /// Set the local white liste at the given charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.SendLocalListResponse>

            SendLocalList(this ICSMSNode                   CSMS,
                          SourceRouting                    Destination,
                          UInt64                           ListVersion,
                          UpdateTypes                      UpdateType,
                          IEnumerable<AuthorizationData>?  LocalAuthorizationList   = null,

                          IEnumerable<KeyPair>?            SignKeys                 = null,
                          IEnumerable<SignInfo>?           SignInfos                = null,
                          IEnumerable<Signature>?          Signatures               = null,

                          CustomData?                      CustomData               = null,

                          Request_Id?                      RequestId                = null,
                          DateTimeOffset?                  RequestTimestamp         = null,
                          TimeSpan?                        RequestTimeout           = null,
                          EventTracking_Id?                EventTrackingId          = null,
                          SerializationFormats?            SerializationFormat      = null,
                          CancellationToken                CancellationToken        = default)


                => CSMS.OCPP.OUT.SendLocalList(
                       new SendLocalListRequest(
                           Destination,
                           ListVersion,
                           UpdateType,
                           LocalAuthorizationList,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region ClearCache                  (Destination, ...)

        /// <summary>
        /// Clear the local white liste cache of the given charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.ClearCacheResponse>

            ClearCache(this ICSMSNode           CSMS,
                       SourceRouting            Destination,

                       IEnumerable<KeyPair>?    SignKeys              = null,
                       IEnumerable<SignInfo>?   SignInfos             = null,
                       IEnumerable<Signature>?  Signatures            = null,

                       CustomData?              CustomData            = null,

                       Request_Id?              RequestId             = null,
                       DateTimeOffset?          RequestTimestamp      = null,
                       TimeSpan?                RequestTimeout        = null,
                       EventTracking_Id?        EventTrackingId       = null,
                       SerializationFormats?    SerializationFormat   = null,
                       CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.ClearCache(
                       new ClearCacheRequest(
                           Destination,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion


        #region NotifyWebPaymentStarted     (Destination, EVSEId, Timeout, ...)

        /// <summary>
        /// Send a WebPaymentStarted notification.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
        /// <param name="EVSEId">The identification of the EVSE to be reserved. A value of 0 means that the reservation is not for a specific EVSE.</param>
        /// <param name="Timeout">The timeout of this information.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.NotifyWebPaymentStartedResponse>

            NotifyWebPaymentStarted(this ICSMSNode           CSMS,
                                    SourceRouting            Destination,
                                    EVSE_Id                  EVSEId,
                                    TimeSpan                 Timeout,

                                    IEnumerable<KeyPair>?    SignKeys              = null,
                                    IEnumerable<SignInfo>?   SignInfos             = null,
                                    IEnumerable<Signature>?  Signatures            = null,

                                    CustomData?              CustomData            = null,

                                    Request_Id?              RequestId             = null,
                                    DateTimeOffset?          RequestTimestamp      = null,
                                    TimeSpan?                RequestTimeout        = null,
                                    EventTracking_Id?        EventTrackingId       = null,
                                    SerializationFormats?    SerializationFormat   = null,
                                    CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.NotifyWebPaymentStarted(
                       new NotifyWebPaymentStartedRequest(
                           Destination,
                           EVSEId,
                           Timeout,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region ReserveNow                  (Destination, ConnectorId, ReservationId, ExpiryDate, IdTag, ParentIdTag = null, ...)

        /// <summary>
        /// Create a charging reservation of the given charging station connector.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.ReserveNowResponse>

            ReserveNow(this ICSMSNode           CSMS,
                       SourceRouting            Destination,
                       Reservation_Id           ReservationId,
                       DateTimeOffset           ExpiryDate,
                       IdToken                  IdToken,
                       ConnectorType?           ConnectorType         = null,
                       EVSE_Id?                 EVSEId                = null,
                       IdToken?                 GroupIdToken          = null,

                       IEnumerable<KeyPair>?    SignKeys              = null,
                       IEnumerable<SignInfo>?   SignInfos             = null,
                       IEnumerable<Signature>?  Signatures            = null,

                       CustomData?              CustomData            = null,

                       Request_Id?              RequestId             = null,
                       DateTimeOffset?          RequestTimestamp      = null,
                       TimeSpan?                RequestTimeout        = null,
                       EventTracking_Id?        EventTrackingId       = null,
                       SerializationFormats?    SerializationFormat   = null,
                       CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.ReserveNow(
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

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region CancelReservation           (Destination, ReservationId, ...)

        /// <summary>
        /// Cancel the given charging reservation at the given charging station.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.CancelReservationResponse>

            CancelReservation(this ICSMSNode           CSMS,
                              SourceRouting            Destination,
                              Reservation_Id           ReservationId,

                              IEnumerable<KeyPair>?    SignKeys              = null,
                              IEnumerable<SignInfo>?   SignInfos             = null,
                              IEnumerable<Signature>?  Signatures            = null,

                              CustomData?              CustomData            = null,

                              Request_Id?              RequestId             = null,
                              DateTimeOffset?          RequestTimestamp      = null,
                              TimeSpan?                RequestTimeout        = null,
                              EventTracking_Id?        EventTrackingId       = null,
                              SerializationFormats?    SerializationFormat   = null,
                              CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.CancelReservation(
                       new CancelReservationRequest(
                           Destination,
                           ReservationId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region StartCharging               (Destination, RequestStartTransactionRequestId, IdToken, ...)

        /// <summary>
        /// Set the charging profile of the given charging station connector.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.RequestStartTransactionResponse>

            StartCharging(this ICSMSNode           CSMS,
                          SourceRouting            Destination,
                          RemoteStart_Id           RequestStartTransactionRequestId,
                          IdToken                  IdToken,
                          EVSE_Id?                 EVSEId                = null,
                          ChargingProfile?         ChargingProfile       = null,
                          IdToken?                 GroupIdToken          = null,
                          TransactionLimits?       TransactionLimits     = null,

                          IEnumerable<KeyPair>?    SignKeys              = null,
                          IEnumerable<SignInfo>?   SignInfos             = null,
                          IEnumerable<Signature>?  Signatures            = null,

                          CustomData?              CustomData            = null,

                          Request_Id?              RequestId             = null,
                          DateTimeOffset?          RequestTimestamp      = null,
                          TimeSpan?                RequestTimeout        = null,
                          EventTracking_Id?        EventTrackingId       = null,
                          SerializationFormats?    SerializationFormat   = null,
                          CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.RequestStartTransaction(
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

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region StopCharging                (Destination, TransactionId, ...)

        /// <summary>
        /// Set the charging profile of the given charging station connector.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.RequestStopTransactionResponse>

            StopCharging(this ICSMSNode           CSMS,
                         SourceRouting            Destination,
                         Transaction_Id           TransactionId,

                         IEnumerable<KeyPair>?    SignKeys              = null,
                         IEnumerable<SignInfo>?   SignInfos             = null,
                         IEnumerable<Signature>?  Signatures            = null,

                         CustomData?              CustomData            = null,

                         Request_Id?              RequestId             = null,
                         DateTimeOffset?          RequestTimestamp      = null,
                         TimeSpan?                RequestTimeout        = null,
                         EventTracking_Id?        EventTrackingId       = null,
                         SerializationFormats?    SerializationFormat   = null,
                         CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.RequestStopTransaction(
                       new RequestStopTransactionRequest(
                           Destination,
                           TransactionId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetTransactionStatus        (Destination, ConnectorId, ChargingProfile, ...)

        /// <summary>
        /// Set the charging profile of the given charging station connector.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.GetTransactionStatusResponse>

            GetTransactionStatus(this ICSMSNode           CSMS,
                                 SourceRouting            Destination,
                                 Transaction_Id?          TransactionId         = null,

                                 IEnumerable<KeyPair>?    SignKeys              = null,
                                 IEnumerable<SignInfo>?   SignInfos             = null,
                                 IEnumerable<Signature>?  Signatures            = null,

                                 CustomData?              CustomData            = null,

                                 Request_Id?              RequestId             = null,
                                 DateTimeOffset?          RequestTimestamp      = null,
                                 TimeSpan?                RequestTimeout        = null,
                                 EventTracking_Id?        EventTrackingId       = null,
                                 SerializationFormats?    SerializationFormat   = null,
                                 CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.GetTransactionStatus(
                       new GetTransactionStatusRequest(
                           Destination,
                           TransactionId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SetChargingProfile          (Destination, EVSEId, ChargingProfile, ...)

        /// <summary>
        /// Set the charging profile of the given charging station connector.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.SetChargingProfileResponse>

            SetChargingProfile(this ICSMSNode           CSMS,
                               SourceRouting            Destination,
                               EVSE_Id                  EVSEId,
                               ChargingProfile          ChargingProfile,

                               IEnumerable<KeyPair>?    SignKeys              = null,
                               IEnumerable<SignInfo>?   SignInfos             = null,
                               IEnumerable<Signature>?  Signatures            = null,

                               CustomData?              CustomData            = null,

                               Request_Id?              RequestId             = null,
                               DateTimeOffset?          RequestTimestamp      = null,
                               TimeSpan?                RequestTimeout        = null,
                               EventTracking_Id?        EventTrackingId       = null,
                               SerializationFormats?    SerializationFormat   = null,
                               CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.SetChargingProfile(
                       new SetChargingProfileRequest(
                           Destination,
                           EVSEId,
                           ChargingProfile,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetChargingProfiles         (Destination, EVSEId, ChargingProfile, ...)

        /// <summary>
        /// Set the charging profile of the given charging station connector.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.GetChargingProfilesResponse>

            GetChargingProfiles(this ICSMSNode            CSMS,
                                SourceRouting             Destination,
                                Int64                     GetChargingProfilesRequestId,
                                ChargingProfileCriterion  ChargingProfile,
                                EVSE_Id?                  EVSEId                = null,

                                IEnumerable<KeyPair>?     SignKeys              = null,
                                IEnumerable<SignInfo>?    SignInfos             = null,
                                IEnumerable<Signature>?   Signatures            = null,

                                CustomData?               CustomData            = null,

                                Request_Id?               RequestId             = null,
                                DateTimeOffset?           RequestTimestamp      = null,
                                TimeSpan?                 RequestTimeout        = null,
                                EventTracking_Id?         EventTrackingId       = null,
                                SerializationFormats?     SerializationFormat   = null,
                                CancellationToken         CancellationToken     = default)


                => CSMS.OCPP.OUT.GetChargingProfiles(
                       new GetChargingProfilesRequest(
                           Destination,
                           GetChargingProfilesRequestId,
                           ChargingProfile,
                           EVSEId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region ClearChargingProfile        (Destination, ChargingProfileId, ChargingProfileCriteria, ...)

        /// <summary>
        /// Remove the charging profile at the given charging station connector.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.ClearChargingProfileResponse>

            ClearChargingProfile(this ICSMSNode           CSMS,
                                 SourceRouting            Destination,
                                 ChargingProfile_Id?      ChargingProfileId         = null,
                                 ClearChargingProfile?    ChargingProfileCriteria   = null,

                                 IEnumerable<KeyPair>?    SignKeys                  = null,
                                 IEnumerable<SignInfo>?   SignInfos                 = null,
                                 IEnumerable<Signature>?  Signatures                = null,

                                 CustomData?              CustomData                = null,

                                 Request_Id?              RequestId                 = null,
                                 DateTimeOffset?          RequestTimestamp          = null,
                                 TimeSpan?                RequestTimeout            = null,
                                 EventTracking_Id?        EventTrackingId           = null,
                                 SerializationFormats?    SerializationFormat       = null,
                                 CancellationToken        CancellationToken         = default)


                => CSMS.OCPP.OUT.ClearChargingProfile(
                       new ClearChargingProfileRequest(
                           Destination,
                           ChargingProfileId,
                           ChargingProfileCriteria,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetCompositeSchedule        (Destination, Duration, EVSEId, ChargingRateUnit = null, ...)

        /// <summary>
        /// Return the charging schedule of the given charging station connector.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.GetCompositeScheduleResponse>

            GetCompositeSchedule(this ICSMSNode           CSMS,
                                 SourceRouting            Destination,
                                 TimeSpan                 Duration,
                                 EVSE_Id                  EVSEId,
                                 ChargingRateUnits?       ChargingRateUnit      = null,

                                 IEnumerable<KeyPair>?    SignKeys              = null,
                                 IEnumerable<SignInfo>?   SignInfos             = null,
                                 IEnumerable<Signature>?  Signatures            = null,

                                 CustomData?              CustomData            = null,

                                 Request_Id?              RequestId             = null,
                                 DateTimeOffset?          RequestTimestamp      = null,
                                 TimeSpan?                RequestTimeout        = null,
                                 EventTracking_Id?        EventTrackingId       = null,
                                 SerializationFormats?    SerializationFormat   = null,
                                 CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.GetCompositeSchedule(
                       new GetCompositeScheduleRequest(
                           Destination,
                           Duration,
                           EVSEId,
                           ChargingRateUnit,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region UpdateDynamicSchedule       (Destination, ChargingProfileId, ScheduleUpdate, ...)

        /// <summary>
        /// Update the dynamic charging schedule for the given charging profile.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.UpdateDynamicScheduleResponse>

            UpdateDynamicSchedule(this ICSMSNode           CSMS,
                                  SourceRouting            Destination,
                                  ChargingProfile_Id       ChargingProfileId,
                                  ChargingScheduleUpdate   ScheduleUpdate,

                                  IEnumerable<KeyPair>?    SignKeys              = null,
                                  IEnumerable<SignInfo>?   SignInfos             = null,
                                  IEnumerable<Signature>?  Signatures            = null,

                                  CustomData?              CustomData            = null,

                                  Request_Id?              RequestId             = null,
                                  DateTimeOffset?          RequestTimestamp      = null,
                                  TimeSpan?                RequestTimeout        = null,
                                  EventTracking_Id?        EventTrackingId       = null,
                                  SerializationFormats?    SerializationFormat   = null,
                                  CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.UpdateDynamicSchedule(
                       new UpdateDynamicScheduleRequest(

                           Destination,
                           ChargingProfileId,
                           ScheduleUpdate,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion

        #region NotifyAllowedEnergyTransfer (Destination, TransactionId, AllowedEnergyTransferModes, ...)

        /// <summary>
        /// Notify the charging station about the allowed energy transfer modes of a transaction.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.NotifyAllowedEnergyTransferResponse>

            NotifyAllowedEnergyTransfer(this ICSMSNode                   CSMS,
                                        SourceRouting                    Destination,
                                        Transaction_Id                   TransactionId,
                                        IEnumerable<EnergyTransferMode>  AllowedEnergyTransferModes,

                                        IEnumerable<KeyPair>?            SignKeys              = null,
                                        IEnumerable<SignInfo>?           SignInfos             = null,
                                        IEnumerable<Signature>?          Signatures            = null,

                                        CustomData?                      CustomData            = null,

                                        Request_Id?                      RequestId             = null,
                                        DateTimeOffset?                  RequestTimestamp      = null,
                                        TimeSpan?                        RequestTimeout        = null,
                                        EventTracking_Id?                EventTrackingId       = null,
                                        SerializationFormats?            SerializationFormat   = null,
                                        CancellationToken                CancellationToken     = default)


                => CSMS.OCPP.OUT.NotifyAllowedEnergyTransfer(
                       new NotifyAllowedEnergyTransferRequest(
                           Destination,
                           TransactionId,
                           AllowedEnergyTransferModes,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region UsePriorityCharging         (Destination, TransactionId, Activate, ...)

        /// <summary>
        /// Switch to the priority charging profile.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.UsePriorityChargingResponse>

            UsePriorityCharging(this ICSMSNode           CSMS,
                                SourceRouting            Destination,
                                Transaction_Id           TransactionId,
                                Boolean                  Activate,

                                IEnumerable<KeyPair>?    SignKeys              = null,
                                IEnumerable<SignInfo>?   SignInfos             = null,
                                IEnumerable<Signature>?  Signatures            = null,

                                CustomData?              CustomData            = null,

                                Request_Id?              RequestId             = null,
                                DateTimeOffset?          RequestTimestamp      = null,
                                TimeSpan?                RequestTimeout        = null,
                                EventTracking_Id?        EventTrackingId       = null,
                                SerializationFormats?    SerializationFormat   = null,
                                CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.UsePriorityCharging(
                       new UsePriorityChargingRequest(
                           Destination,
                           TransactionId,
                           Activate,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region UnlockConnector             (Destination, EVSEId, ConnectorId, ...)

        /// <summary>
        /// Unlock the given charging station connector.
        /// </summary>
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.UnlockConnectorResponse>

            UnlockConnector(this ICSMSNode           CSMS,
                            SourceRouting            Destination,
                            EVSE_Id                  EVSEId,
                            Connector_Id             ConnectorId,

                            IEnumerable<KeyPair>?    SignKeys              = null,
                            IEnumerable<SignInfo>?   SignInfos             = null,
                            IEnumerable<Signature>?  Signatures            = null,

                            CustomData?              CustomData            = null,

                            Request_Id?              RequestId             = null,
                            DateTimeOffset?          RequestTimestamp      = null,
                            TimeSpan?                RequestTimeout        = null,
                            EventTracking_Id?        EventTrackingId       = null,
                            SerializationFormats?    SerializationFormat   = null,
                            CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.UnlockConnector(
                       new UnlockConnectorRequest(
                           Destination,
                           EVSEId,
                           ConnectorId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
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
        /// <param name="Destination">The networking node identification.</param>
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
        public static Task<CS.AFRRSignalResponse>

            SendAFRRSignal(this ICSMSNode           CSMS,
                           SourceRouting            Destination,
                           DateTimeOffset           ActivationTimestamp,
                           AFRR_Signal              Signal,

                           IEnumerable<KeyPair>?    SignKeys              = null,
                           IEnumerable<SignInfo>?   SignInfos             = null,
                           IEnumerable<Signature>?  Signatures            = null,

                           CustomData?              CustomData            = null,

                           Request_Id?              RequestId             = null,
                           DateTimeOffset?          RequestTimestamp      = null,
                           TimeSpan?                RequestTimeout        = null,
                           EventTracking_Id?        EventTrackingId       = null,
                           SerializationFormats?    SerializationFormat   = null,
                           CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.AFRRSignal(
                       new AFRRSignalRequest(
                           Destination,
                           ActivationTimestamp,
                           Signal,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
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
        public static Task<CS.SetDisplayMessageResponse>

            SetDisplayMessage(this ICSMSNode           CSMS,
                              SourceRouting            Destination,
                              MessageInfo              Message,

                              IEnumerable<KeyPair>?    SignKeys              = null,
                              IEnumerable<SignInfo>?   SignInfos             = null,
                              IEnumerable<Signature>?  Signatures            = null,

                              CustomData?              CustomData            = null,

                              Request_Id?              RequestId             = null,
                              DateTimeOffset?          RequestTimestamp      = null,
                              TimeSpan?                RequestTimeout        = null,
                              EventTracking_Id?        EventTrackingId       = null,
                              SerializationFormats?    SerializationFormat   = null,
                              CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.SetDisplayMessage(
                       new SetDisplayMessageRequest(
                           Destination,
                           Message,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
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
        public static Task<CS.GetDisplayMessagesResponse>

            GetDisplayMessages(this ICSMSNode                   CSMS,
                               SourceRouting                    Destination,
                               Int32                            GetDisplayMessagesRequestId,
                               IEnumerable<DisplayMessage_Id>?  Ids                   = null,
                               MessagePriority?                 Priority              = null,
                               MessageState?                    State                 = null,

                               IEnumerable<KeyPair>?            SignKeys              = null,
                               IEnumerable<SignInfo>?           SignInfos             = null,
                               IEnumerable<Signature>?          Signatures            = null,

                               CustomData?                      CustomData            = null,

                               Request_Id?                      RequestId             = null,
                               DateTimeOffset?                  RequestTimestamp      = null,
                               TimeSpan?                        RequestTimeout        = null,
                               EventTracking_Id?                EventTrackingId       = null,
                               SerializationFormats?            SerializationFormat   = null,
                               CancellationToken                CancellationToken     = default)


                => CSMS.OCPP.OUT.GetDisplayMessages(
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

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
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
        public static Task<CS.ClearDisplayMessageResponse>

            ClearDisplayMessage(this ICSMSNode           CSMS,
                                SourceRouting            Destination,
                                DisplayMessage_Id        DisplayMessageId,

                                IEnumerable<KeyPair>?    SignKeys              = null,
                                IEnumerable<SignInfo>?   SignInfos             = null,
                                IEnumerable<Signature>?  Signatures            = null,

                                CustomData?              CustomData            = null,

                                Request_Id?              RequestId             = null,
                                DateTimeOffset?          RequestTimestamp      = null,
                                TimeSpan?                RequestTimeout        = null,
                                EventTracking_Id?        EventTrackingId       = null,
                                SerializationFormats?    SerializationFormat   = null,
                                CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.ClearDisplayMessage(
                       new ClearDisplayMessageRequest(
                           Destination,
                           DisplayMessageId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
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
        public static Task<CS.CostUpdatedResponse>

            SendCostUpdated(this ICSMSNode           CSMS,
                            SourceRouting            Destination,
                            Decimal                  TotalCost,
                            Transaction_Id           TransactionId,

                            IEnumerable<KeyPair>?    SignKeys              = null,
                            IEnumerable<SignInfo>?   SignInfos             = null,
                            IEnumerable<Signature>?  Signatures            = null,

                            CustomData?              CustomData            = null,

                            Request_Id?              RequestId             = null,
                            DateTimeOffset?          RequestTimestamp      = null,
                            TimeSpan?                RequestTimeout        = null,
                            EventTracking_Id?        EventTrackingId       = null,
                            SerializationFormats?    SerializationFormat   = null,
                            CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.CostUpdated(
                       new CostUpdatedRequest(
                           Destination,
                           TotalCost,
                           TransactionId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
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
        public static Task<CS.CustomerInformationResponse>

            RequestCustomerInformation(this ICSMSNode           CSMS,
                                       SourceRouting            Destination,
                                       Int64                    CustomerInformationRequestId,
                                       Boolean                  Report,
                                       Boolean                  Clear,
                                       CustomerIdentifier?      CustomerIdentifier    = null,
                                       IdToken?                 IdToken               = null,
                                       CertificateHashData?     CustomerCertificate   = null,

                                       IEnumerable<KeyPair>?    SignKeys              = null,
                                       IEnumerable<SignInfo>?   SignInfos             = null,
                                       IEnumerable<Signature>?  Signatures            = null,

                                       CustomData?              CustomData            = null,

                                       Request_Id?              RequestId             = null,
                                       DateTimeOffset?          RequestTimestamp      = null,
                                       TimeSpan?                RequestTimeout        = null,
                                       EventTracking_Id?        EventTrackingId       = null,
                                       SerializationFormats?    SerializationFormat   = null,
                                       CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.CustomerInformation(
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

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion


        #region ChangeTransactionTariff     (Destination, TransactionId, Tariff, ...)

        /// <summary>
        /// Change the tariff of the given transaction.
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
        public static Task<CS.ChangeTransactionTariffResponse>

            ChangeTransactionTariff(this ICSMSNode           CSMS,
                                    SourceRouting            Destination,
                                    Transaction_Id           TransactionId,
                                    Tariff                   Tariff,

                                    IEnumerable<KeyPair>?    SignKeys              = null,
                                    IEnumerable<SignInfo>?   SignInfos             = null,
                                    IEnumerable<Signature>?  Signatures            = null,

                                    CustomData?              CustomData            = null,

                                    Request_Id?              RequestId             = null,
                                    DateTimeOffset?          RequestTimestamp      = null,
                                    TimeSpan?                RequestTimeout        = null,
                                    EventTracking_Id?        EventTrackingId       = null,
                                    SerializationFormats?    SerializationFormat   = null,
                                    CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.ChangeTransactionTariff(
                       new ChangeTransactionTariffRequest(
                           Destination,
                           TransactionId,
                           Tariff,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region ClearTariffs                (Destination, TariffIds = null, ...)

        /// <summary>
        /// Clear the specified tariffs.
        /// </summary>
        /// <param name="TariffIds">An optional enumeration of tariff identifications to be cleared. When empty, clear all tariffs.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        /// <param name="EVSEId">The EVSE whose default tariffs shall be cleared, or null for all of them.</param>
        public static Task<CS.ClearTariffsResponse>

            ClearTariffs(this ICSMSNode           CSMS,
                         SourceRouting            Destination,
                         IEnumerable<Tariff_Id>?  TariffIds             = null,

                         IEnumerable<KeyPair>?    SignKeys              = null,
                         IEnumerable<SignInfo>?   SignInfos             = null,
                         IEnumerable<Signature>?  Signatures            = null,

                         CustomData?              CustomData            = null,

                         Request_Id?              RequestId             = null,
                         DateTimeOffset?          RequestTimestamp      = null,
                         TimeSpan?                RequestTimeout        = null,
                         EventTracking_Id?        EventTrackingId       = null,
                         SerializationFormats?    SerializationFormat   = null,
                         CancellationToken        CancellationToken     = default,
                         EVSE_Id?                 EVSEId                = null)


                => CSMS.OCPP.OUT.ClearTariffs(
                       new ClearTariffsRequest(
                           Destination,
                           TariffIds,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken,
                           EVSEId: EVSEId
                       )
                   );

        #endregion

        #region GetTariffs                  (Destination, EVSEId = null, ...)

        /// <summary>
        /// Get all default tariffs, or the default tariff for the given EVSE Id.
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
        public static Task<CS.GetTariffsResponse>

            GetTariffs(this ICSMSNode           CSMS,
                       SourceRouting            Destination,
                       EVSE_Id?                 EVSEId                = null,

                       IEnumerable<KeyPair>?    SignKeys              = null,
                       IEnumerable<SignInfo>?   SignInfos             = null,
                       IEnumerable<Signature>?  Signatures            = null,

                       CustomData?              CustomData            = null,

                       Request_Id?              RequestId             = null,
                       DateTimeOffset?          RequestTimestamp      = null,
                       TimeSpan?                RequestTimeout        = null,
                       EventTracking_Id?        EventTrackingId       = null,
                       SerializationFormats?    SerializationFormat   = null,
                       CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.GetTariffs(
                       new GetTariffsRequest(
                           Destination,
                           EVSEId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SetDefaultTariff            (Destination, EVSEId, Tariff, ...)

        /// <summary>
        /// Set a default tariff for the given EVSE.
        /// </summary>
        /// <param name="Tariff">A charging tariff.</param>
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
        public static Task<CS.SetDefaultTariffResponse>

            SetDefaultTariff(this ICSMSNode           CSMS,
                             SourceRouting            Destination,
                             EVSE_Id                  EVSEId,
                             Tariff                   Tariff,

                             IEnumerable<KeyPair>?    SignKeys              = null,
                             IEnumerable<SignInfo>?   SignInfos             = null,
                             IEnumerable<Signature>?  Signatures            = null,

                             CustomData?              CustomData            = null,

                             Request_Id?              RequestId             = null,
                             DateTimeOffset?          RequestTimestamp      = null,
                             TimeSpan?                RequestTimeout        = null,
                             EventTracking_Id?        EventTrackingId       = null,
                             SerializationFormats?    SerializationFormat   = null,
                             CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.SetDefaultTariff(
                       new SetDefaultTariffRequest(
                           Destination,
                           EVSEId,
                           Tariff,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion



        // E2E Charging Tariffs Extensions

        #region SetDefaultE2EChargingTariff (Destination, ChargingTariff,          EVSEIds = null, ...)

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
        public static Task<CS.SetDefaultE2EChargingTariffResponse>

            SetDefaultE2EChargingTariff(this ICSMSNode           CSMS,
                                        SourceRouting            Destination,
                                        Tariff                   ChargingTariff,
                                        IEnumerable<EVSE_Id>?    EVSEIds               = null,

                                        IEnumerable<KeyPair>?    SignKeys              = null,
                                        IEnumerable<SignInfo>?   SignInfos             = null,
                                        IEnumerable<Signature>?  Signatures            = null,

                                        CustomData?              CustomData            = null,

                                        Request_Id?              RequestId             = null,
                                        DateTimeOffset?          RequestTimestamp      = null,
                                        TimeSpan?                RequestTimeout        = null,
                                        EventTracking_Id?        EventTrackingId       = null,
                                        SerializationFormats?    SerializationFormat   = null,
                                        CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.SetDefaultE2EChargingTariff(
                       new SetDefaultE2EChargingTariffRequest(
                           Destination,
                           ChargingTariff,
                           EVSEIds,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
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
        public static Task<CS.GetDefaultChargingTariffResponse>

            GetDefaultChargingTariff(this ICSMSNode           CSMS,
                                     SourceRouting            Destination,
                                     IEnumerable<EVSE_Id>?    EVSEIds               = null,

                                     IEnumerable<KeyPair>?    SignKeys              = null,
                                     IEnumerable<SignInfo>?   SignInfos             = null,
                                     IEnumerable<Signature>?  Signatures            = null,

                                     CustomData?              CustomData            = null,

                                     Request_Id?              RequestId             = null,
                                     DateTimeOffset?          RequestTimestamp      = null,
                                     TimeSpan?                RequestTimeout        = null,
                                     EventTracking_Id?        EventTrackingId       = null,
                                     SerializationFormats?    SerializationFormat   = null,
                                     CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.GetDefaultChargingTariff(
                       new GetDefaultChargingTariffRequest(
                           Destination,
                           EVSEIds,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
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
        public static Task<CS.RemoveDefaultChargingTariffResponse>

            RemoveDefaultChargingTariff(this ICSMSNode           CSMS,
                                        SourceRouting            Destination,
                                        Tariff_Id?               ChargingTariffId      = null,
                                        IEnumerable<EVSE_Id>?    EVSEIds               = null,

                                        IEnumerable<KeyPair>?    SignKeys              = null,
                                        IEnumerable<SignInfo>?   SignInfos             = null,
                                        IEnumerable<Signature>?  Signatures            = null,

                                        CustomData?              CustomData            = null,

                                        Request_Id?              RequestId             = null,
                                        DateTimeOffset?          RequestTimestamp      = null,
                                        TimeSpan?                RequestTimeout        = null,
                                        EventTracking_Id?        EventTrackingId       = null,
                                        SerializationFormats?    SerializationFormat   = null,
                                        CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.RemoveDefaultChargingTariff(
                       new RemoveDefaultChargingTariffRequest(
                           Destination,
                           ChargingTariffId,
                           EVSEIds,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion


        // DiagnosticControlExtensions

        #region AdjustTimeScale             (Destination, Scale, ...)

        /// <summary>
        /// Adjust the time scale of the charging station.
        /// </summary>
        /// <param name="Scale">A time scale.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.AdjustTimeScaleResponse>

            AdjustTimeScale(this ICSMSNode           CSMS,
                            SourceRouting            Destination,
                            Double                   Scale,

                            IEnumerable<KeyPair>?    SignKeys              = null,
                            IEnumerable<SignInfo>?   SignInfos             = null,
                            IEnumerable<Signature>?  Signatures            = null,

                            Request_Id?              RequestId             = null,
                            DateTimeOffset?          RequestTimestamp      = null,
                            TimeSpan?                RequestTimeout        = null,
                            EventTracking_Id?        EventTrackingId       = null,
                            SerializationFormats?    SerializationFormat   = null,
                            CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.AdjustTimeScale(
                       new AdjustTimeScaleRequest(
                           Destination,
                           Scale,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region OpenSSHTunnel               (Destination, TunnelId, URL, ValidUntil, ...)

        /// <summary>
        /// Ask the charging station to connect, before the given time, to the given URL with
        /// "SSH over WebSocket" and to serve SSH on that connection.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="TunnelId">The name of this one tunnel, which is also part of its URL: 1 to 64 characters of A-Z, a-z, 0-9, '_' and '-'.</param>
        /// <param name="URL">Where the station connects to, with the scheme ws or wss.</param>
        /// <param name="ValidUntil">The time before which the station connects.</param>
        ///
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        ///
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.OpenSSHTunnelResponse>

            OpenSSHTunnel(this ICSMSNode           CSMS,
                          SourceRouting            Destination,
                          String                   TunnelId,
                          URL                      URL,
                          DateTimeOffset           ValidUntil,

                          IEnumerable<KeyPair>?    SignKeys              = null,
                          IEnumerable<SignInfo>?   SignInfos             = null,
                          IEnumerable<Signature>?  Signatures            = null,

                          Request_Id?              RequestId             = null,
                          DateTimeOffset?          RequestTimestamp      = null,
                          TimeSpan?                RequestTimeout        = null,
                          EventTracking_Id?        EventTrackingId       = null,
                          SerializationFormats?    SerializationFormat   = null,
                          CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.OpenSSHTunnel(
                       new OpenSSHTunnelRequest(
                           Destination,
                           TunnelId,
                           URL,
                           ValidUntil,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region EnrollCertificate           (Destination, EnrollCertificateRequestId, CertificateType, ...)

        /// <summary>
        /// Have the node make a key that never leaves it and ask for its certificate
        /// in SignCertificate - or show an SSH key in SignSSHKey - with the given
        /// request id (white paper "Certificate Enrollment over OCPP").
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="EnrollCertificateRequestId">Copied into SignCertificate or SignSSHKey and expected in CertificateSigned or SSHKeySigned.</param>
        /// <param name="CertificateType">Which kind of certificate, e.g. ModbusTLSClientCertificate.</param>
        /// <param name="KeyAlgorithm">The kind of key, e.g. "ecdsa-p256"; null for the node's choice.</param>
        /// <param name="Subject">Attributes of the subject.</param>
        /// <param name="SubjectAltNames">The names and addresses the certificate is to cover.</param>
        /// <param name="Replaces">The certificate the new one replaces.</param>
        /// <param name="HashRootCertificate">The root the certificate is to chain up to.</param>
        /// <param name="Extensions">One object per use case, named by its JSON-LD context.</param>
        ///
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        ///
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.EnrollCertificateResponse>

            EnrollCertificate(this ICSMSNode                         CSMS,
                              SourceRouting                      Destination,
                              Int32                              EnrollCertificateRequestId,
                              CertificateSigningUse              CertificateType,
                              String?                            KeyAlgorithm          = null,
                              CertificateSubject?                Subject               = null,
                              SubjectAltNames?                   SubjectAltNames       = null,
                              CertificateHashData?               Replaces              = null,
                              CertificateHashData?               HashRootCertificate   = null,
                              IEnumerable<EnrollmentExtension>?  Extensions            = null,

                              IEnumerable<KeyPair>?              SignKeys              = null,
                              IEnumerable<SignInfo>?             SignInfos             = null,
                              IEnumerable<Signature>?            Signatures            = null,

                              Request_Id?                        RequestId             = null,
                              DateTimeOffset?                    RequestTimestamp      = null,
                              TimeSpan?                          RequestTimeout        = null,
                              EventTracking_Id?                  EventTrackingId       = null,
                              SerializationFormats?              SerializationFormat   = null,
                              CancellationToken                  CancellationToken     = default)


                => CSMS.OCPP.OUT.EnrollCertificate(
                       new EnrollCertificateRequest(
                           Destination,
                           EnrollCertificateRequestId,
                           CertificateType,
                           KeyAlgorithm,
                           Subject,
                           SubjectAltNames,
                           Replaces,
                           HashRootCertificate,
                           Extensions,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetExecutingEnvironment     (Destination, ...)

        /// <summary>
        /// Get the executing environment of the charging station.
        /// </summary>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.GetExecutingEnvironmentResponse>

            GetExecutingEnvironment(this ICSMSNode           CSMS,
                                    SourceRouting            Destination,

                                    IEnumerable<KeyPair>?    SignKeys              = null,
                                    IEnumerable<SignInfo>?   SignInfos             = null,
                                    IEnumerable<Signature>?  Signatures            = null,

                                    Request_Id?              RequestId             = null,
                                    DateTimeOffset?          RequestTimestamp      = null,
                                    TimeSpan?                RequestTimeout        = null,
                                    EventTracking_Id?        EventTrackingId       = null,
                                    SerializationFormats?    SerializationFormat   = null,
                                    CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.GetExecutingEnvironment(
                       new GetExecutingEnvironmentRequest(
                           Destination,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region QueryDNS                    (Destination, Name, RecordTypes = null, ServerId = null, ...)

        /// <summary>
        /// Have the charging station look a name up, the way it looks up names,
        /// or ask one of its name servers alone.
        /// </summary>
        /// <param name="Destination">The charging station.</param>
        /// <param name="Name">The domain name or IP address to look up.</param>
        /// <param name="RecordTypes">The record types to ask for; none for A and AAAA, or PTR for an IP address.</param>
        /// <param name="ServerId">The one name server to ask, as the instance of its DNSServerController.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request: at least the station's query timeout times its tries.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.QueryDNSResponse>

            QueryDNS(this ICSMSNode           CSMS,
                     SourceRouting            Destination,
                     String                   Name,
                     IEnumerable<String>?     RecordTypes           = null,
                     String?                  ServerId              = null,

                     IEnumerable<KeyPair>?    SignKeys              = null,
                     IEnumerable<SignInfo>?   SignInfos             = null,
                     IEnumerable<Signature>?  Signatures            = null,

                     Request_Id?              RequestId             = null,
                     DateTimeOffset?          RequestTimestamp      = null,
                     TimeSpan?                RequestTimeout        = null,
                     EventTracking_Id?        EventTrackingId       = null,
                     SerializationFormats?    SerializationFormat   = null,
                     CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.QueryDNS(
                       new QueryDNSRequest(
                           Destination,
                           Name,
                           RecordTypes,
                           ServerId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetDNSSubscriptions         (Destination, ServerId = null, Name = null, IncludeRecords = null, ...)

        /// <summary>
        /// Ask the charging station what it holds at its name servers, which of its connections
        /// follow DNS changes and, of a Local Controller, what it holds upstream for its
        /// stations - the white paper "DNS Push in Operation", section 5.2.
        /// </summary>
        /// <param name="Destination">The charging station.</param>
        /// <param name="ServerId">Only the subscriptions at this name server, as the instance of its DNSServerController.</param>
        /// <param name="Name">Only the subscriptions of this name.</param>
        /// <param name="IncludeRecords">Whether the records currently held are included.</param>
        ///
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        ///
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.GetDNSSubscriptionsResponse>

            GetDNSSubscriptions(this ICSMSNode           CSMS,
                                SourceRouting            Destination,
                                String?                  ServerId              = null,
                                String?                  Name                  = null,
                                Boolean?                 IncludeRecords        = null,

                                IEnumerable<KeyPair>?    SignKeys              = null,
                                IEnumerable<SignInfo>?   SignInfos             = null,
                                IEnumerable<Signature>?  Signatures            = null,

                                Request_Id?              RequestId             = null,
                                DateTimeOffset?          RequestTimestamp      = null,
                                TimeSpan?                RequestTimeout        = null,
                                EventTracking_Id?        EventTrackingId       = null,
                                SerializationFormats?    SerializationFormat   = null,
                                CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.GetDNSSubscriptions(
                       new GetDNSSubscriptionsRequest(
                           Destination,
                           ServerId,
                           Name,
                           IncludeRecords,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region TestDNSPush                 (Destination, TestRequestId, Name, Expect, Type = null, ServerId = null, Timeout = null, ...)

        /// <summary>
        /// Have the charging station subscribe to a probe name and tell when the expected record
        /// arrives - the white paper "DNS Push in Operation", section 5.3. Answered at once;
        /// how the test stands follows in NotifyDNSPushTestResult requests with the same
        /// requestId.
        /// </summary>
        /// <param name="Destination">The charging station.</param>
        /// <param name="TestRequestId">The requestId the NotifyDNSPushTestResult requests will carry.</param>
        /// <param name="Name">The probe name.</param>
        /// <param name="Expect">The record, in presentation format, whose arrival completes the test.</param>
        /// <param name="Type">The record type; TXT when none.</param>
        /// <param name="ServerId">Subscribe at this name server only, as the instance of its DNSServerController.</param>
        /// <param name="Timeout">How long to wait for the expected record after subscribing, 1 to 600 s; 60 s when none.</param>
        ///
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        ///
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.TestDNSPushResponse>

            TestDNSPush(this ICSMSNode           CSMS,
                        SourceRouting            Destination,
                        Int32                    TestRequestId,
                        String                   Name,
                        String                   Expect,
                        String?                  Type                  = null,
                        String?                  ServerId              = null,
                        TimeSpan?                Timeout               = null,

                        IEnumerable<KeyPair>?    SignKeys              = null,
                        IEnumerable<SignInfo>?   SignInfos             = null,
                        IEnumerable<Signature>?  Signatures            = null,

                        Request_Id?              RequestId             = null,
                        DateTimeOffset?          RequestTimestamp      = null,
                        TimeSpan?                RequestTimeout        = null,
                        EventTracking_Id?        EventTrackingId       = null,
                        SerializationFormats?    SerializationFormat   = null,
                        CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.TestDNSPush(
                       new TestDNSPushRequest(
                           Destination,
                           TestRequestId,
                           Name,
                           Expect,
                           Type,
                           ServerId,
                           Timeout,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region QueryModbus                 (Destination, EVSE, Function, Address, Count = null, Values = null, ...)

        /// <summary>
        /// Have the charging station send one Modbus request to the meter of an EVSE,
        /// as it talks to it, or signed in as somebody else - the white paper
        /// "QueryModbus".
        /// </summary>
        /// <param name="Destination">The charging station.</param>
        /// <param name="EVSE">The EVSE whose meter is asked: the instance of its ModbusTLSClientController.</param>
        /// <param name="Function">The Modbus function: 3, 4, 6 or 16.</param>
        /// <param name="Address">The first register, as on the wire.</param>
        /// <param name="Count">For a read: how many registers.</param>
        /// <param name="Values">For a write: the values.</param>
        /// <param name="Unit">The Modbus unit address; null for the meter's own.</param>
        /// <param name="Identity">The id of the TLS identity to show instead of the configured one.</param>
        /// <param name="Credentials">Configured (null), Ephemeral or None.</param>
        /// <param name="NewConnection">Over a WebSocket or SSH: a connection of its own.</param>
        /// <param name="QueryTimeout">For opening the connection and for the exchange, each; null for the charging station's own, 5 seconds.</param>
        /// <param name="Meter">The meter asked, by its id, instead of the meter of an EVSE - then EVSE is null.</param>
        ///
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        ///
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request; by default twice the query timeout and 5 seconds more, at least the default request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.QueryModbusResponse>

            QueryModbus(this ICSMSNode           CSMS,
                        SourceRouting            Destination,
                        UInt32?                  EVSE,
                        Int64                    Function,
                        Int64                    Address,
                        Int64?                   Count                 = null,
                        IEnumerable<Int64>?      Values                = null,
                        Int64?                   Unit                  = null,
                        String?                  Identity              = null,
                        String?                  Credentials           = null,
                        Boolean?                 NewConnection         = null,
                        TimeSpan?                QueryTimeout          = null,
                        String?                  Meter                 = null,

                        IEnumerable<KeyPair>?    SignKeys              = null,
                        IEnumerable<SignInfo>?   SignInfos             = null,
                        IEnumerable<Signature>?  Signatures            = null,

                        Request_Id?              RequestId             = null,
                        DateTimeOffset?          RequestTimestamp      = null,
                        TimeSpan?                RequestTimeout        = null,
                        EventTracking_Id?        EventTrackingId       = null,
                        SerializationFormats?    SerializationFormat   = null,
                        CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.QueryModbus(
                       new QueryModbusRequest(
                           Destination,
                           EVSE,
                           Function,
                           Address,
                           Count,
                           Values,
                           Unit,
                           Identity,
                           Credentials,
                           NewConnection,
                           QueryTimeout,
                           Meter,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? TimeSpan.FromTicks(Math.Max(CSMS.OCPP.DefaultRequestTimeout.Ticks,
                                                                           (2 * (QueryTimeout ?? TimeSpan.FromSeconds(5)) + TimeSpan.FromSeconds(5)).Ticks)),
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SyncNetworkTime             (Destination, NetworkTimeRequestId, Group = null, ...)

        /// <summary>
        /// Have the charging station ask a group of its time servers now, in a
        /// round like any other - the white paper "Synchronization and Time
        /// Server Tests on Demand". The outcome follows in a
        /// NotifyNetworkTimeResult request with the same requestId.
        /// </summary>
        /// <param name="Destination">The charging station.</param>
        /// <param name="NetworkTimeRequestId">The requestId the NotifyNetworkTimeResult request will carry.</param>
        /// <param name="Group">The group to ask; the legal one when none.</param>
        ///
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        ///
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.SyncNetworkTimeResponse>

            SyncNetworkTime(this ICSMSNode           CSMS,
                            SourceRouting            Destination,
                            Int32                    NetworkTimeRequestId,
                            String?                  Group                 = null,

                            IEnumerable<KeyPair>?    SignKeys              = null,
                            IEnumerable<SignInfo>?   SignInfos             = null,
                            IEnumerable<Signature>?  Signatures            = null,

                            Request_Id?              RequestId             = null,
                            DateTimeOffset?          RequestTimestamp      = null,
                            TimeSpan?                RequestTimeout        = null,
                            EventTracking_Id?        EventTrackingId       = null,
                            SerializationFormats?    SerializationFormat   = null,
                            CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.SyncNetworkTime(
                       new SyncNetworkTimeRequest(
                           Destination,
                           NetworkTimeRequestId,
                           Group,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region TestTimeServer              (Destination, NetworkTimeRequestId, Client, ...)

        /// <summary>
        /// Have the charging station ask one of its time servers what a round
        /// would ask it, step by step - the white paper "Synchronization and
        /// Time Server Tests on Demand". The outcome follows in a
        /// NotifyNetworkTimeResult request with the same requestId.
        /// </summary>
        /// <param name="Destination">The charging station.</param>
        /// <param name="NetworkTimeRequestId">The requestId the NotifyNetworkTimeResult request will carry.</param>
        /// <param name="Client">The client to test: an instance of NTPClientController.</param>
        ///
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        ///
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.TestTimeServerResponse>

            TestTimeServer(this ICSMSNode           CSMS,
                           SourceRouting            Destination,
                           Int32                    NetworkTimeRequestId,
                           String                   Client,

                           IEnumerable<KeyPair>?    SignKeys              = null,
                           IEnumerable<SignInfo>?   SignInfos             = null,
                           IEnumerable<Signature>?  Signatures            = null,

                           Request_Id?              RequestId             = null,
                           DateTimeOffset?          RequestTimestamp      = null,
                           TimeSpan?                RequestTimeout        = null,
                           EventTracking_Id?        EventTrackingId       = null,
                           SerializationFormats?    SerializationFormat   = null,
                           CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.TestTimeServer(
                       new TestTimeServerRequest(
                           Destination,
                           NetworkTimeRequestId,
                           Client,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region TestConnection              (Destination, ConnectionTestRequestId, Peer, ConnectionId = null, ...)

        /// <summary>
        /// Have the charging station connect to one endpoint of one of its peers
        /// with exactly the configuration it would use, ask a Heartbeat and close
        /// again, step by step - section 5.1 of the white paper "CSMS Migration".
        /// The outcome follows in a NotifyConnectionTestResult request with the
        /// same requestId.
        /// </summary>
        /// <param name="Destination">The charging station.</param>
        /// <param name="ConnectionTestRequestId">The requestId the NotifyConnectionTestResult request will carry.</param>
        /// <param name="Peer">The peer to test: an instance of OCPPPeerController.</param>
        /// <param name="ConnectionId">The endpoint of the peer to test; its first when none.</param>
        ///
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        ///
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.TestConnectionResponse>

            TestConnection(this ICSMSNode           CSMS,
                           SourceRouting            Destination,
                           Int32                    ConnectionTestRequestId,
                           String                   Peer,
                           String?                  ConnectionId          = null,

                           IEnumerable<KeyPair>?    SignKeys              = null,
                           IEnumerable<SignInfo>?   SignInfos             = null,
                           IEnumerable<Signature>?  Signatures            = null,

                           Request_Id?              RequestId             = null,
                           DateTimeOffset?          RequestTimestamp      = null,
                           TimeSpan?                RequestTimeout        = null,
                           EventTracking_Id?        EventTrackingId       = null,
                           SerializationFormats?    SerializationFormat   = null,
                           CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.TestConnection(
                       new TestConnectionRequest(
                           Destination,
                           ConnectionTestRequestId,
                           Peer,
                           ConnectionId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetConnections              (Destination, IncludeInactive = null, ...)

        /// <summary>
        /// Ask the charging station for its connections, the primary's first -
        /// section 5.2 of the white paper "CSMS Migration".
        /// </summary>
        /// <param name="Destination">The charging station.</param>
        /// <param name="IncludeInactive">Also the endpoints that are not connected now; default false.</param>
        ///
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        ///
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.GetConnectionsResponse>

            GetConnections(this ICSMSNode           CSMS,
                           SourceRouting            Destination,
                           Boolean?                 IncludeInactive       = null,

                           IEnumerable<KeyPair>?    SignKeys              = null,
                           IEnumerable<SignInfo>?   SignInfos             = null,
                           IEnumerable<Signature>?  Signatures            = null,

                           Request_Id?              RequestId             = null,
                           DateTimeOffset?          RequestTimestamp      = null,
                           TimeSpan?                RequestTimeout        = null,
                           EventTracking_Id?        EventTrackingId       = null,
                           SerializationFormats?    SerializationFormat   = null,
                           CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.GetConnections(
                       new GetConnectionsRequest(
                           Destination,
                           IncludeInactive,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region CloseConnection             (Destination, ConnectionId, Reason = null, ...)

        /// <summary>
        /// Have the charging station close one of its connections, after it has
        /// sent its response - section 5.3 of the white paper "CSMS Migration".
        /// </summary>
        /// <param name="Destination">The charging station.</param>
        /// <param name="ConnectionId">The connection to close.</param>
        /// <param name="Reason">Why: for the security log and the close frame.</param>
        ///
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        ///
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.CloseConnectionResponse>

            CloseConnection(this ICSMSNode           CSMS,
                            SourceRouting            Destination,
                            String                   ConnectionId,
                            String?                  Reason                = null,

                            IEnumerable<KeyPair>?    SignKeys              = null,
                            IEnumerable<SignInfo>?   SignInfos             = null,
                            IEnumerable<Signature>?  Signatures            = null,

                            Request_Id?              RequestId             = null,
                            DateTimeOffset?          RequestTimestamp      = null,
                            TimeSpan?                RequestTimeout        = null,
                            EventTracking_Id?        EventTrackingId       = null,
                            SerializationFormats?    SerializationFormat   = null,
                            CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.CloseConnection(
                       new CloseConnectionRequest(
                           Destination,
                           ConnectionId,
                           Reason,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region TimeTravel                  (Destination, Timestamp, ...)

        /// <summary>
        /// Travel to a specific point in time in the past or future.
        /// </summary>
        /// <param name="Timestamp">A time stamp to travel to.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.TimeTravelResponse>

            TimeTravel(this ICSMSNode           CSMS,
                       SourceRouting            Destination,
                       DateTimeOffset           Timestamp,

                       IEnumerable<KeyPair>?    SignKeys              = null,
                       IEnumerable<SignInfo>?   SignInfos             = null,
                       IEnumerable<Signature>?  Signatures            = null,

                       Request_Id?              RequestId             = null,
                       DateTimeOffset?          RequestTimestamp      = null,
                       TimeSpan?                RequestTimeout        = null,
                       EventTracking_Id?        EventTrackingId       = null,
                       SerializationFormats?    SerializationFormat   = null,
                       CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.TimeTravel(
                       new TimeTravelRequest(
                           Destination,
                           Timestamp,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        //  CCS

        #region AttachCable                 (Destination, EVSEId, ResistorValue, ConnectorId = null, ...)

        /// <summary>
        /// Attach a cable to the given EVSE and optionally connector.
        /// </summary>
        /// <param name="EVSEId">The EVSE identification, when the charging station has more than one EVSE (0 > EVSEId ≤ MaxEVSEId).</param>
        /// <param name="ConnectorId">The optional connector identification, when the charging station has more than one connector on the given EVSE (0 > ConnectorId ≤ MaxConnectorId(EVSEId)). Default: 1</param>
        /// <param name="ResistorValue">The resistor value to indicate the cable's maximum permissible current.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.AttachCableResponse>

            AttachCable(this ICSMSNode           CSMS,
                        SourceRouting            Destination,
                        EVSE_Id                  EVSEId,
                        Ohm                      ResistorValue,
                        Connector_Id?            ConnectorId           = null,

                        IEnumerable<KeyPair>?    SignKeys              = null,
                        IEnumerable<SignInfo>?   SignInfos             = null,
                        IEnumerable<Signature>?  Signatures            = null,

                        Request_Id?              RequestId             = null,
                        DateTimeOffset?          RequestTimestamp      = null,
                        TimeSpan?                RequestTimeout        = null,
                        EventTracking_Id?        EventTrackingId       = null,
                        SerializationFormats?    SerializationFormat   = null,
                        CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.AttachCable(
                       new AttachCableRequest(
                           Destination,
                           EVSEId,
                           ResistorValue,
                           ConnectorId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetPWMValue                 (Destination, EVSEId, ...)

        /// <summary>
        /// Get the executing environment of the charging station.
        /// </summary>
        /// <param name="EVSEId">The EVSE identification, when the charging station has more than one EVSE (0 > EVSEId ≤ MaxEVSEId).</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.GetPWMValueResponse>

            GetPWMValue(this ICSMSNode           CSMS,
                        SourceRouting            Destination,
                        EVSE_Id                  EVSEId,

                        IEnumerable<KeyPair>?    SignKeys              = null,
                        IEnumerable<SignInfo>?   SignInfos             = null,
                        IEnumerable<Signature>?  Signatures            = null,

                        Request_Id?              RequestId             = null,
                        DateTimeOffset?          RequestTimestamp      = null,
                        TimeSpan?                RequestTimeout        = null,
                        EventTracking_Id?        EventTrackingId       = null,
                        SerializationFormats?    SerializationFormat   = null,
                        CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.GetPWMValue(
                       new GetPWMValueRequest(
                           Destination,
                           EVSEId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SetCPVoltage                (Destination, Voltage, VoltageError = null, ProcessingDelay = null, TransitionTime = null, ...)

        /// <summary>
        /// Set the voltage on the Charge Pilot of the given EVSE.
        /// </summary>
        /// <param name="Voltage">The voltage on the Charge Pilot.</param>
        /// <param name="VoltageError">An optional random variation within ±n% to simulate real-world analog behavior.</param>
        /// <param name="ProcessingDelay">An optional processing delay before the request is processed by the charging station.</param>
        /// <param name="TransitionTime">An optional gradual voltage change over the given time span avoiding instantaneous jumps to simulate real-world analog behavior.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.SetCPVoltageResponse>

            SetCPVoltage(this ICSMSNode           CSMS,
                         SourceRouting            Destination,
                         Volt                     Voltage,
                         Percentage?              VoltageError          = null,
                         TimeSpan?                ProcessingDelay       = null,
                         TimeSpan?                TransitionTime        = null,

                         IEnumerable<KeyPair>?    SignKeys              = null,
                         IEnumerable<SignInfo>?   SignInfos             = null,
                         IEnumerable<Signature>?  Signatures            = null,

                         Request_Id?              RequestId             = null,
                         DateTimeOffset?          RequestTimestamp      = null,
                         TimeSpan?                RequestTimeout        = null,
                         EventTracking_Id?        EventTrackingId       = null,
                         SerializationFormats?    SerializationFormat   = null,
                         CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.SetCPVoltage(
                       new SetCPVoltageRequest(
                           Destination,
                           Voltage,
                           VoltageError,
                           ProcessingDelay,
                           TransitionTime,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        //  MCS

        #region SetCEVoltage                (Destination, Voltage, VoltageError = null, ProcessingDelay = null, TransitionTime = null, ...)

        /// <summary>
        /// Set the voltage on the Charge Enable of the given EVSE.
        /// </summary>
        /// <param name="Voltage">The voltage on the Charge Enable.</param>
        /// <param name="VoltageError">An optional random variation within ±n% to simulate real-world analog behavior.</param>
        /// <param name="ProcessingDelay">An optional processing delay before the request is processed by the charging station.</param>
        /// <param name="TransitionTime">An optional gradual voltage change over the given time span avoiding instantaneous jumps to simulate real-world analog behavior.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.SetCEVoltageResponse>

            SetCEVoltage(this ICSMSNode           CSMS,
                         SourceRouting            Destination,
                         Volt                     Voltage,
                         Percentage?              VoltageError          = null,
                         TimeSpan?                ProcessingDelay       = null,
                         TimeSpan?                TransitionTime        = null,

                         IEnumerable<KeyPair>?    SignKeys              = null,
                         IEnumerable<SignInfo>?   SignInfos             = null,
                         IEnumerable<Signature>?  Signatures            = null,

                         Request_Id?              RequestId             = null,
                         DateTimeOffset?          RequestTimestamp      = null,
                         TimeSpan?                RequestTimeout        = null,
                         EventTracking_Id?        EventTrackingId       = null,
                         SerializationFormats?    SerializationFormat   = null,
                         CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.SetCEVoltage(
                       new SetCEVoltageRequest(
                           Destination,
                           Voltage,
                           VoltageError,
                           ProcessingDelay,
                           TransitionTime,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SetIDVoltage                (Destination, Voltage, VoltageError = null, ProcessingDelay = null, TransitionTime = null, ...)

        /// <summary>
        /// Set the voltage on the Insertion Detection of the given EVSE.
        /// </summary>
        /// <param name="Voltage">The voltage on the Insertion Detection.</param>
        /// <param name="VoltageError">An optional random variation within ±n% to simulate real-world analog behavior.</param>
        /// <param name="ProcessingDelay">An optional processing delay before the request is processed by the charging station.</param>
        /// <param name="TransitionTime">An optional gradual voltage change over the given time span avoiding instantaneous jumps to simulate real-world analog behavior.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.SetIDVoltageResponse>

            SetIDVoltage(this ICSMSNode           CSMS,
                         SourceRouting            Destination,
                         Volt                     Voltage,
                         Percentage?              VoltageError          = null,
                         TimeSpan?                ProcessingDelay       = null,
                         TimeSpan?                TransitionTime        = null,

                         IEnumerable<KeyPair>?    SignKeys              = null,
                         IEnumerable<SignInfo>?   SignInfos             = null,
                         IEnumerable<Signature>?  Signatures            = null,

                         Request_Id?              RequestId             = null,
                         DateTimeOffset?          RequestTimestamp      = null,
                         TimeSpan?                RequestTimeout        = null,
                         EventTracking_Id?        EventTrackingId       = null,
                         SerializationFormats?    SerializationFormat   = null,
                         CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.SetIDVoltage(
                       new SetIDVoltageRequest(
                           Destination,
                           Voltage,
                           VoltageError,
                           ProcessingDelay,
                           TransitionTime,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        //  Charging Station

        #region SetErrorState               (Destination, EVSEId, ...)

        /// <summary>
        /// Set an error state on the given EVSE and optionally connector.
        /// </summary>
        /// <param name="FaultType">The fault type.</param>
        /// <param name="ConnectorId">An optional connector identification, when the charging station has more than one connector (0 > ConnectorId ≤ MaxConnectorId).</param>
        /// <param name="ProcessingDelay">An optional processing delay before the request is processed by the charging station.</param>
        /// <param name="Duration">An optional duration of the error state for short transient errors.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.SetErrorStateResponse>

            SetErrorState(this ICSMSNode           CSMS,
                          SourceRouting            Destination,
                          FaultType                FaultType,
                          EVSE?                    EVSE                  = null,
                          TimeSpan?                ProcessingDelay       = null,
                          TimeSpan?                Duration              = null,

                          IEnumerable<KeyPair>?    SignKeys              = null,
                          IEnumerable<SignInfo>?   SignInfos             = null,
                          IEnumerable<Signature>?  Signatures            = null,

                          Request_Id?              RequestId             = null,
                          DateTimeOffset?          RequestTimestamp      = null,
                          TimeSpan?                RequestTimeout        = null,
                          EventTracking_Id?        EventTrackingId       = null,
                          SerializationFormats?    SerializationFormat   = null,
                          CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.SetErrorState(
                       new SetErrorStateRequest(
                           Destination,
                           FaultType,
                           EVSE,
                           ProcessingDelay,
                           Duration,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SwipeRFIDCard               (Destination, IdToken, ReaderId = null, SimulationMode = null, ProcessingDelay = null, ...)

        /// <summary>
        /// Swipe an RFID card on the given connector to start an authorization and maybe a charging session.
        /// </summary>
        /// <param name="IdToken">The identification token, e.g. of the RFID card to be swiped.</param>
        /// <param name="ReaderId">An optional RFID reader identification, when the charging station has more than one connector and therefore more than one RFID reader or an additional user interface process to select a specific connector before or after swiping the RFID card (0 > ReaderId ≤ MaxConnectorId).
        /// <param name="SimulationMode">An optional simulation mode: Software | Hardware | ...</param>
        /// <param name="ProcessingDelay">An optional processing delay before the request is processed by the charging station.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CS.SwipeRFIDCardResponse>

            SwipeRFIDCard(this ICSMSNode           CSMS,
                          SourceRouting            Destination,
                          IdToken                  IdToken,
                          EVSE_Id?                 ReaderId              = null,
                          IdTokenSimulationMode?   SimulationMode        = null,
                          TimeSpan?                ProcessingDelay       = null,

                          IEnumerable<KeyPair>?    SignKeys              = null,
                          IEnumerable<SignInfo>?   SignInfos             = null,
                          IEnumerable<Signature>?  Signatures            = null,

                          Request_Id?              RequestId             = null,
                          DateTimeOffset?          RequestTimestamp      = null,
                          TimeSpan?                RequestTimeout        = null,
                          EventTracking_Id?        EventTrackingId       = null,
                          SerializationFormats?    SerializationFormat   = null,
                          CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.SwipeRFIDCard(
                       new SwipeRFIDCardRequest(
                           Destination,
                           IdToken,
                           ReaderId,
                           SimulationMode,
                           ProcessingDelay,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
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

            SetDERControl(this ICSMSNode           CSMS,

                          SourceRouting            Destination,
                          Boolean                  IsDefault,
                          DERControl_Id            ControlId,
                          DERControlType           ControlType,
                          DERCurve?                Curve                       = null,
                          DEREnterService?         EnterService                = null,
                          DERFixedPowerFactor?     FixedPowerFactorAbsorbing   = null,
                          DERFixedPowerFactor?     FixedPowerFactorInjecting   = null,
                          DERFixedVAR?             FixedVAR                    = null,
                          DERFrequencyDroop?       FrequencyDroop              = null,
                          DERGradient?             Gradient                    = null,
                          DERLimitMaxDischarge?    LimitMaxDischarge           = null,

                          CustomData?              CustomData                  = null,

                          IEnumerable<KeyPair>?    SignKeys                    = null,
                          IEnumerable<SignInfo>?   SignInfos                   = null,
                          IEnumerable<Signature>?  Signatures                  = null,

                          Request_Id?              RequestId                   = null,
                          DateTimeOffset?          RequestTimestamp            = null,
                          TimeSpan?                RequestTimeout              = null,
                          EventTracking_Id?        EventTrackingId             = null,
                          SerializationFormats?    SerializationFormat         = null,
                          CancellationToken        CancellationToken           = default)


                => CSMS.OCPP.OUT.SetDERControl(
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

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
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

            GetDERControl(this ICSMSNode           CSMS,

                          SourceRouting            Destination,
                          Int32                    GetDERControlRequestId,
                          Boolean?                 IsDefault             = null,
                          DERControlType?          ControlType           = null,
                          DERControl_Id?           ControlId             = null,

                          CustomData?              CustomData            = null,

                          IEnumerable<KeyPair>?    SignKeys              = null,
                          IEnumerable<SignInfo>?   SignInfos             = null,
                          IEnumerable<Signature>?  Signatures            = null,

                          Request_Id?              RequestId             = null,
                          DateTimeOffset?          RequestTimestamp      = null,
                          TimeSpan?                RequestTimeout        = null,
                          EventTracking_Id?        EventTrackingId       = null,
                          SerializationFormats?    SerializationFormat   = null,
                          CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.GetDERControl(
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

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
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

            ClearDERControl(this ICSMSNode           CSMS,

                            SourceRouting            Destination,
                            Boolean                  IsDefault,
                            DERControlType?          ControlType           = null,
                            DERControl_Id?           ControlId             = null,

                            CustomData?              CustomData            = null,

                            IEnumerable<KeyPair>?    SignKeys              = null,
                            IEnumerable<SignInfo>?   SignInfos             = null,
                            IEnumerable<Signature>?  Signatures            = null,

                            Request_Id?              RequestId             = null,
                            DateTimeOffset?          RequestTimestamp      = null,
                            TimeSpan?                RequestTimeout        = null,
                            EventTracking_Id?        EventTrackingId       = null,
                            SerializationFormats?    SerializationFormat   = null,
                            CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.ClearDERControl(
                       new CSMS.ClearDERControlRequest(

                           Destination,

                           IsDefault,
                           ControlType,
                           ControlId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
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

            AdjustPeriodicEventStream(this ICSMSNode                 CSMS,

                                      SourceRouting                  Destination,
                                      PeriodicEventStream_Id         StreamId,
                                      PeriodicEventStreamParameters  Parameters,

                                      CustomData?                    CustomData            = null,

                                      IEnumerable<KeyPair>?          SignKeys              = null,
                                      IEnumerable<SignInfo>?         SignInfos             = null,
                                      IEnumerable<Signature>?        Signatures            = null,

                                      Request_Id?                    RequestId             = null,
                                      DateTimeOffset?                RequestTimestamp      = null,
                                      TimeSpan?                      RequestTimeout        = null,
                                      EventTracking_Id?              EventTrackingId       = null,
                                      SerializationFormats?          SerializationFormat   = null,
                                      CancellationToken              CancellationToken     = default)


                => CSMS.OCPP.OUT.AdjustPeriodicEventStream(
                       new CSMS.AdjustPeriodicEventStreamRequest(

                           Destination,

                           StreamId,
                           Parameters,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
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

            GetPeriodicEventStreams(this ICSMSNode           CSMS,

                                    SourceRouting            Destination,

                                    CustomData?              CustomData            = null,

                                    IEnumerable<KeyPair>?    SignKeys              = null,
                                    IEnumerable<SignInfo>?   SignInfos             = null,
                                    IEnumerable<Signature>?  Signatures            = null,

                                    Request_Id?              RequestId             = null,
                                    DateTimeOffset?          RequestTimestamp      = null,
                                    TimeSpan?                RequestTimeout        = null,
                                    EventTracking_Id?        EventTrackingId       = null,
                                    SerializationFormats?    SerializationFormat   = null,
                                    CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.GetPeriodicEventStreams(
                       new CSMS.GetPeriodicEventStreamsRequest(

                           Destination,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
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

            RequestBatterySwap(this ICSMSNode           CSMS,

                               SourceRouting            Destination,
                               Int32                    RequestBatterySwapRequestId,
                               IdToken                  IdToken,

                               CustomData?              CustomData            = null,

                               IEnumerable<KeyPair>?    SignKeys              = null,
                               IEnumerable<SignInfo>?   SignInfos             = null,
                               IEnumerable<Signature>?  Signatures            = null,

                               Request_Id?              RequestId             = null,
                               DateTimeOffset?          RequestTimestamp      = null,
                               TimeSpan?                RequestTimeout        = null,
                               EventTracking_Id?        EventTrackingId       = null,
                               SerializationFormats?    SerializationFormat   = null,
                               CancellationToken        CancellationToken     = default)


                => CSMS.OCPP.OUT.RequestBatterySwap(
                       new CSMS.RequestBatterySwapRequest(

                           Destination,

                           RequestBatterySwapRequestId,
                           IdToken,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CSMS.NextRequestId,
                           RequestTimestamp ?? CSMS.Now,
                           RequestTimeout   ?? CSMS.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CSMS.Id),
                           SerializationFormat,
                           CancellationToken

                       )
                   );

        #endregion


    }

}
