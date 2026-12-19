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
using cloud.charging.open.protocols.OCPPv1_6.CP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;
using Certificate = cloud.charging.open.protocols.OCPP.Certificate;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.CS
{

    /// <summary>
    /// Extension methods for all Central System nodes.
    /// </summary>
    public static class ICentralSystemNodeExtensions
    {

        #region Certificates

        #region DeleteCertificate          (Destination, CertificateHashData, ...)

        /// <summary>
        /// Delete the given certificate from the given charge point/networking node.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The charge point/networking node identification.</param>
        /// <param name="CertificateHashData">Indicates the certificate which should be deleted.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<DeleteCertificateResponse>

            DeleteCertificate(this ICentralSystemNode  CentralSystem,
                              SourceRouting            Destination,
                              CertificateHashData      CertificateHashData,

                              IEnumerable<KeyPair>?    SignKeys              = null,
                              IEnumerable<SignInfo>?   SignInfos             = null,
                              IEnumerable<Signature>?  Signatures            = null,

                              CustomData?              CustomData            = null,

                              Request_Id?              RequestId             = null,
                              DateTime?                RequestTimestamp      = null,
                              TimeSpan?                RequestTimeout        = null,
                              EventTracking_Id?        EventTrackingId       = null,
                              SerializationFormats?    SerializationFormat   = null,
                              CancellationToken        CancellationToken     = default)

                => CentralSystem.OCPP.OUT.DeleteCertificate(
                       new DeleteCertificateRequest(
                           Destination,
                           CertificateHashData,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetInstalledCertificateIds (Destination, CertificateType, ...)

        /// <summary>
        /// Get the specified installed certificates from the given charge point/networking node.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The charge point/networking node identification.</param>
        /// <param name="CertificateType">The type of the certificates requested.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<GetInstalledCertificateIdsResponse>

            GetInstalledCertificateIds(this ICentralSystemNode  CentralSystem,
                                       SourceRouting            Destination,
                                       CertificateUse           CertificateType,

                                       IEnumerable<KeyPair>?    SignKeys              = null,
                                       IEnumerable<SignInfo>?   SignInfos             = null,
                                       IEnumerable<Signature>?  Signatures            = null,

                                       CustomData?              CustomData            = null,

                                       Request_Id?              RequestId             = null,
                                       DateTime?                RequestTimestamp      = null,
                                       TimeSpan?                RequestTimeout        = null,
                                       EventTracking_Id?        EventTrackingId       = null,
                                       SerializationFormats?    SerializationFormat   = null,
                                       CancellationToken        CancellationToken     = default)

                => CentralSystem.OCPP.OUT.GetInstalledCertificateIds(
                       new GetInstalledCertificateIdsRequest(
                           Destination,
                           CertificateType,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region InstallCertificate         (Destination, CertificateType, Certificate, CertificateGroup = null, ...)

        /// <summary>
        /// Install the given certificate at the given charge point/networking node.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The charge point/networking node identification.</param>
        /// <param name="CertificateType">The type of the certificate.</param>
        /// <param name="Certificate">The PEM encoded X.509 certificate.</param>
        /// <param name="CertificateGroup">An optional X.509 certificate group.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<InstallCertificateResponse>

            InstallCertificate(this ICentralSystemNode  CentralSystem,
                               SourceRouting            Destination,
                               CertificateUse           CertificateType,
                               Certificate              Certificate,
                               CertificateGroup?        CertificateGroup      = null,

                               IEnumerable<KeyPair>?    SignKeys              = null,
                               IEnumerable<SignInfo>?   SignInfos             = null,
                               IEnumerable<Signature>?  Signatures            = null,

                               CustomData?              CustomData            = null,

                               Request_Id?              RequestId             = null,
                               DateTime?                RequestTimestamp      = null,
                               TimeSpan?                RequestTimeout        = null,
                               EventTracking_Id?        EventTrackingId       = null,
                               SerializationFormats?    SerializationFormat   = null,
                               CancellationToken        CancellationToken     = default)

                => CentralSystem.OCPP.OUT.InstallCertificate(
                       new InstallCertificateRequest(
                           Destination,
                           CertificateType,
                           Certificate,
                           CertificateGroup,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SendSignedCertificate      (Destination, CertificateChain, ...)

        /// <summary>
        /// Send a signed certificate to the given charge point/networking node.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The charge point/networking node identification.</param>
        /// <param name="CertificateChain">The signed PEM encoded X.509 certificates. This can also contain the necessary sub CA certificates.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CertificateSignedResponse>

            SendSignedCertificate(this ICentralSystemNode  CentralSystem,
                                  SourceRouting            Destination,
                                  CertificateChain         CertificateChain,

                                  IEnumerable<KeyPair>?    SignKeys              = null,
                                  IEnumerable<SignInfo>?   SignInfos             = null,
                                  IEnumerable<Signature>?  Signatures            = null,

                                  CustomData?              CustomData            = null,

                                  Request_Id?              RequestId             = null,
                                  DateTime?                RequestTimestamp      = null,
                                  TimeSpan?                RequestTimeout        = null,
                                  EventTracking_Id?        EventTrackingId       = null,
                                  SerializationFormats?    SerializationFormat   = null,
                                  CancellationToken        CancellationToken     = default)

                => CentralSystem.OCPP.OUT.CertificateSigned(
                       new CertificateSignedRequest(
                           Destination,
                           CertificateChain,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #endregion

        #region Charging

        #region CancelReservation          (Destination, ReservationId, ...)

        /// <summary>
        /// Cancel the given reservation at the given charge point/networking node.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The charge point/networking node identification.</param>
        /// <param name="ReservationId">The unique identification of this reservation.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CancelReservationResponse>

            CancelReservation(this ICentralSystemNode  CentralSystem,
                              SourceRouting            Destination,
                              Reservation_Id           ReservationId,

                              IEnumerable<KeyPair>?    SignKeys              = null,
                              IEnumerable<SignInfo>?   SignInfos             = null,
                              IEnumerable<Signature>?  Signatures            = null,

                              CustomData?              CustomData            = null,

                              Request_Id?              RequestId             = null,
                              DateTime?                RequestTimestamp      = null,
                              TimeSpan?                RequestTimeout        = null,
                              EventTracking_Id?        EventTrackingId       = null,
                              SerializationFormats?    SerializationFormat   = null,
                              CancellationToken        CancellationToken     = default)

                => CentralSystem.OCPP.OUT.CancelReservation(
                       new CancelReservationRequest(
                           Destination,
                           ReservationId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region ClearChargingProfile       (Destination, ChargingProfileId = null, ConnectorId = null, ChargingProfilePurpose = null, StackLevel = null, ...)

        /// <summary>
        /// Clear the given charging profile at the given charge point/networking node.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The charge point/networking node identification.</param>
        /// <param name="ChargingProfileId">The optional identification of the charging profile to clear.</param>
        /// <param name="ConnectorId">The optional connector for which to clear the charging profiles. Connector identification 0 specifies the charging profile for the overall charge point. Absence of this parameter means the clearing applies to all charging profiles that match the other criteria in the request.</param>
        /// <param name="ChargingProfilePurpose">The optional purpose of the charging profiles that will be cleared, if they meet the other criteria in the request.</param>
        /// <param name="StackLevel">The optional stack level for which charging profiles will be cleared, if they meet the other criteria in the request.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<ClearChargingProfileResponse>

            ClearChargingProfile(this ICentralSystemNode   CentralSystem,
                                 SourceRouting             Destination,
                                 ChargingProfile_Id?       ChargingProfileId        = null,
                                 Connector_Id?             ConnectorId              = null,
                                 ChargingProfilePurposes?  ChargingProfilePurpose   = null,
                                 UInt32?                   StackLevel               = null,

                                 IEnumerable<KeyPair>?     SignKeys                 = null,
                                 IEnumerable<SignInfo>?    SignInfos                = null,
                                 IEnumerable<Signature>?   Signatures               = null,

                                 CustomData?               CustomData               = null,

                                 Request_Id?               RequestId                = null,
                                 DateTime?                 RequestTimestamp         = null,
                                 TimeSpan?                 RequestTimeout           = null,
                                 EventTracking_Id?         EventTrackingId          = null,
                                 SerializationFormats?     SerializationFormat      = null,
                                 CancellationToken         CancellationToken        = default)

                => CentralSystem.OCPP.OUT.ClearChargingProfile(
                       new ClearChargingProfileRequest(
                           Destination,
                           ChargingProfileId,
                           ConnectorId,
                           ChargingProfilePurpose,
                           StackLevel,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetCompositeSchedule       (Destination, ConnectorId, Duration, ChargingRateUnit = null, ...)

        /// <summary>
        /// Get the composite schedule of the given charge point/networking node.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The charge point/networking node identification.</param>
        /// <param name="ConnectorId">The connector identification for which the schedule is requested. Connector identification 0 will calculate the expected consumption for the grid connection.</param>
        /// <param name="Duration">The length of requested schedule.</param>
        /// <param name="ChargingRateUnit">Can optionally be used to force a power or current profile.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<GetCompositeScheduleResponse>

            GetCompositeSchedule(this ICentralSystemNode  CentralSystem,
                                 SourceRouting            Destination,
                                 Connector_Id             ConnectorId,
                                 TimeSpan                 Duration,
                                 ChargingRateUnits?       ChargingRateUnit      = null,

                                 IEnumerable<KeyPair>?    SignKeys              = null,
                                 IEnumerable<SignInfo>?   SignInfos             = null,
                                 IEnumerable<Signature>?  Signatures            = null,

                                 CustomData?              CustomData            = null,

                                 Request_Id?              RequestId             = null,
                                 DateTime?                RequestTimestamp      = null,
                                 TimeSpan?                RequestTimeout        = null,
                                 EventTracking_Id?        EventTrackingId       = null,
                                 SerializationFormats?    SerializationFormat   = null,
                                 CancellationToken        CancellationToken     = default)

                => CentralSystem.OCPP.OUT.GetCompositeSchedule(
                       new GetCompositeScheduleRequest(
                           Destination,
                           ConnectorId,
                           Duration,
                           ChargingRateUnit,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region RemoteStart                (Destination, IdTag, ConnectorId = null, ChargingProfile = null, ...)

        /// <summary>
        /// Start a charging session at the given charge point/networking node using the given identification tag.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The charge point/networking node identification.</param>
        /// <param name="IdTag">The identification tag to start the charging transaction.</param>
        /// <param name="ConnectorId">An optional connector identification on which the charging transaction should be started (SHALL be > 0).</param>
        /// <param name="ChargingProfile">An optional charging profile to be used by the charge point for the requested charging transaction.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<RemoteStartTransactionResponse>

            RemoteStart(this ICentralSystemNode  CentralSystem,
                        SourceRouting            Destination,
                        IdToken                  IdTag,
                        Connector_Id?            ConnectorId           = null,
                        ChargingProfile?         ChargingProfile       = null,

                        IEnumerable<KeyPair>?    SignKeys              = null,
                        IEnumerable<SignInfo>?   SignInfos             = null,
                        IEnumerable<Signature>?  Signatures            = null,

                        CustomData?              CustomData            = null,

                        Request_Id?              RequestId             = null,
                        DateTime?                RequestTimestamp      = null,
                        TimeSpan?                RequestTimeout        = null,
                        EventTracking_Id?        EventTrackingId       = null,
                        SerializationFormats?    SerializationFormat   = null,
                        CancellationToken        CancellationToken     = default)

                => CentralSystem.OCPP.OUT.RemoteStartTransaction(
                       new RemoteStartTransactionRequest(
                           Destination,
                           IdTag,
                           ConnectorId,
                           ChargingProfile,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region RemoteStop                 (Destination, TransactionId, ...)

        /// <summary>
        /// Stop the given charging session at the given charge point/networking node using the given transaction identification.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The charge point/networking node identification.</param>
        /// <param name="TransactionId">The identification of the transaction which the charge point is requested to stop.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<RemoteStopTransactionResponse>

            RemoteStopTransaction(this ICentralSystemNode  CentralSystem,
                        SourceRouting            Destination,
                        Transaction_Id           TransactionId,

                        IEnumerable<KeyPair>?    SignKeys              = null,
                        IEnumerable<SignInfo>?   SignInfos             = null,
                        IEnumerable<Signature>?  Signatures            = null,

                        CustomData?              CustomData            = null,

                        Request_Id?              RequestId             = null,
                        DateTime?                RequestTimestamp      = null,
                        TimeSpan?                RequestTimeout        = null,
                        EventTracking_Id?        EventTrackingId       = null,
                        SerializationFormats?    SerializationFormat   = null,
                        CancellationToken        CancellationToken     = default)

                => CentralSystem.OCPP.OUT.RemoteStopTransaction(
                       new RemoteStopTransactionRequest(
                           Destination,
                           TransactionId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region ChangeTransactionTariff    (Destination, TransactionId, Tariff, ...)

        /// <summary>
        /// Give the given running transaction at the given charge point/networking node another
        /// tariff - the ChangeTransactionTariff of OCPP 2.1, as a message of its own of OCPP 1.6.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The charge point/networking node identification.</param>
        /// <param name="TransactionId">The identification of the transaction whose tariff is to be changed.</param>
        /// <param name="Tariff">The tariff to be applied to the transaction from now on.</param>
        ///
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        ///
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        ///
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<ChangeTransactionTariffResponse>

            ChangeTransactionTariff(this ICentralSystemNode  CentralSystem,
                                    SourceRouting            Destination,
                                    Transaction_Id           TransactionId,
                                    Tariff                   Tariff,

                                    IEnumerable<KeyPair>?    SignKeys              = null,
                                    IEnumerable<SignInfo>?   SignInfos             = null,
                                    IEnumerable<Signature>?  Signatures            = null,

                                    CustomData?              CustomData            = null,

                                    Request_Id?              RequestId             = null,
                                    DateTime?                RequestTimestamp      = null,
                                    TimeSpan?                RequestTimeout        = null,
                                    EventTracking_Id?        EventTrackingId       = null,
                                    SerializationFormats?    SerializationFormat   = null,
                                    CancellationToken        CancellationToken     = default)

                => CentralSystem.OCPP.OUT.ChangeTransactionTariff(
                       new ChangeTransactionTariffRequest(
                           Destination,
                           TransactionId,
                           Tariff,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SetDefaultTariff           (Destination, ConnectorId, Tariff, ...)

        /// <summary>
        /// Give the given connector of the given charge point/networking node, or all of its
        /// connectors (connector 0), a default tariff - the SetDefaultTariff of OCPP 2.1, as a
        /// message of its own of OCPP 1.6.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The charge point/networking node identification.</param>
        /// <param name="ConnectorId">The identification of the connector the default tariff applies to. A value of 0 means "all connectors".</param>
        /// <param name="Tariff">The default tariff.</param>
        ///
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        ///
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        ///
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<SetDefaultTariffResponse>

            SetDefaultTariff(this ICentralSystemNode  CentralSystem,
                             SourceRouting            Destination,
                             Connector_Id             ConnectorId,
                             Tariff                   Tariff,

                             IEnumerable<KeyPair>?    SignKeys              = null,
                             IEnumerable<SignInfo>?   SignInfos             = null,
                             IEnumerable<Signature>?  Signatures            = null,

                             CustomData?              CustomData            = null,

                             Request_Id?              RequestId             = null,
                             DateTime?                RequestTimestamp      = null,
                             TimeSpan?                RequestTimeout        = null,
                             EventTracking_Id?        EventTrackingId       = null,
                             SerializationFormats?    SerializationFormat   = null,
                             CancellationToken        CancellationToken     = default)

                => CentralSystem.OCPP.OUT.SetDefaultTariff(
                       new SetDefaultTariffRequest(
                           Destination,
                           ConnectorId,
                           Tariff,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region ReserveNow                 (Destination, ConnectorId, ReservationId, ExpiryDate, IdTag, ParentIdTag = null, ...)

        /// <summary>
        /// Reserve the given connector at the given charge point/networking node using the given identification tag.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The charge point/networking node identification.</param>
        /// <param name="ConnectorId">The identification of the connector to be reserved. A value of 0 means that the reservation is not for a specific connector.</param>
        /// <param name="ReservationId">The unique identification of this reservation.</param>
        /// <param name="ExpiryDate">The timestamp when the reservation ends.</param>
        /// <param name="IdTag">The unique token identification for which the reservation is being made.</param>
        /// <param name="ParentIdTag">An optional ParentIdTag.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<ReserveNowResponse>

            ReserveNow(this ICentralSystemNode  CentralSystem,
                       SourceRouting            Destination,
                       Connector_Id             ConnectorId,
                       Reservation_Id           ReservationId,
                       DateTime                 ExpiryDate,
                       IdToken                  IdTag,
                       IdToken?                 ParentIdTag           = null,

                       IEnumerable<KeyPair>?    SignKeys              = null,
                       IEnumerable<SignInfo>?   SignInfos             = null,
                       IEnumerable<Signature>?  Signatures            = null,

                       CustomData?              CustomData            = null,

                       Request_Id?              RequestId             = null,
                       DateTime?                RequestTimestamp      = null,
                       TimeSpan?                RequestTimeout        = null,
                       EventTracking_Id?        EventTrackingId       = null,
                       SerializationFormats?    SerializationFormat   = null,
                       CancellationToken        CancellationToken     = default)

                => CentralSystem.OCPP.OUT.ReserveNow(
                       new ReserveNowRequest(
                           Destination,
                           ConnectorId,
                           ReservationId,
                           ExpiryDate,
                           IdTag,
                           ParentIdTag,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SetChargingProfile         (Destination, ConnectorId, ChargingProfile, ...)

        /// <summary>
        /// Set the charging profile for the given connector at the given charge point/networking node.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The charge point/networking node identification.</param>
        /// <param name="ConnectorId">The connector to which the charging profile applies. If connectorId = 0, the message contains an overall limit for the charge point.</param>
        /// <param name="ChargingProfile">The charging profile to be set.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<SetChargingProfileResponse>

            SetChargingProfile(this ICentralSystemNode  CentralSystem,
                               SourceRouting            Destination,
                               Connector_Id             ConnectorId,
                               ChargingProfile          ChargingProfile,

                               IEnumerable<KeyPair>?    SignKeys              = null,
                               IEnumerable<SignInfo>?   SignInfos             = null,
                               IEnumerable<Signature>?  Signatures            = null,

                               CustomData?              CustomData            = null,

                               Request_Id?              RequestId             = null,
                               DateTime?                RequestTimestamp      = null,
                               TimeSpan?                RequestTimeout        = null,
                               EventTracking_Id?        EventTrackingId       = null,
                               SerializationFormats?    SerializationFormat   = null,
                               CancellationToken        CancellationToken     = default)

                => CentralSystem.OCPP.OUT.SetChargingProfile(
                       new SetChargingProfileRequest(
                           Destination,
                           ConnectorId,
                           ChargingProfile,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region UnlockConnector            (Destination, ConnectorId, ...)

        /// <summary>
        /// Unlock the given connector at the given charge point/networking node.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The charge point/networking node identification.</param>
        /// <param name="ConnectorId">The connector to which the charging profile applies. If connectorId = 0, the message contains an overall limit for the charge point.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<UnlockConnectorResponse>

            UnlockConnector(this ICentralSystemNode  CentralSystem,
                            SourceRouting            Destination,
                            Connector_Id             ConnectorId,

                            IEnumerable<KeyPair>?    SignKeys              = null,
                            IEnumerable<SignInfo>?   SignInfos             = null,
                            IEnumerable<Signature>?  Signatures            = null,

                            CustomData?              CustomData            = null,

                            Request_Id?              RequestId             = null,
                            DateTime?                RequestTimestamp      = null,
                            TimeSpan?                RequestTimeout        = null,
                            EventTracking_Id?        EventTrackingId       = null,
                            SerializationFormats?    SerializationFormat   = null,
                            CancellationToken        CancellationToken     = default)

                => CentralSystem.OCPP.OUT.UnlockConnector(
                       new UnlockConnectorRequest(
                           Destination,
                           ConnectorId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #endregion

        #region Common

        #region TransferData                (Destination, VendorId, MessageId = null, Data = null, ...)

        /// <summary>
        /// Transfer the given data to the given charge point.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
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

            TransferData(this ICentralSystemNode  CentralSystem,
                         SourceRouting            Destination,
                         Vendor_Id                VendorId,
                         Message_Id?              MessageId             = null,
                         JToken?                  Data                  = null,

                         IEnumerable<KeyPair>?    SignKeys              = null,
                         IEnumerable<SignInfo>?   SignInfos             = null,
                         IEnumerable<Signature>?  Signatures            = null,

                         Request_Id?              RequestId             = null,
                         DateTime?                RequestTimestamp      = null,
                         TimeSpan?                RequestTimeout        = null,
                         EventTracking_Id?        EventTrackingId       = null,
                         SerializationFormats?    SerializationFormat   = null,
                         CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.DataTransfer(
                       new DataTransferRequest(
                           Destination,
                           VendorId,
                           MessageId,
                           Data,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #endregion

        #region Firmware

        #region Reset                      (Destination, ResetType, ...)

        /// <summary>
        /// Reset the given charge point/networking node.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The charge point/networking node identification.</param>
        /// <param name="ResetType">The type of reset that the charge point should perform.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<ResetResponse>

            Reset(this ICentralSystemNode  CentralSystem,
                  SourceRouting            Destination,
                  ResetType                ResetType,

                  IEnumerable<KeyPair>?    SignKeys              = null,
                  IEnumerable<SignInfo>?   SignInfos             = null,
                  IEnumerable<Signature>?  Signatures            = null,

                  CustomData?              CustomData            = null,

                  Request_Id?              RequestId             = null,
                  DateTime?                RequestTimestamp      = null,
                  TimeSpan?                RequestTimeout        = null,
                  EventTracking_Id?        EventTrackingId       = null,
                  SerializationFormats?    SerializationFormat   = null,
                  CancellationToken        CancellationToken     = default)

                => CentralSystem.OCPP.OUT.Reset(
                       new ResetRequest(
                           Destination,
                           ResetType,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region UpdateSignedFirmware       (Destination, Firmware, UpdateRequestId, Retries = null, RetryInterval = null, ...)

        /// <summary>
        /// Send a signed update firmware request to the given charge point/networking node.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The charge point/networking node identification.</param>
        /// <param name="Firmware">The firmware image to be installed on the Charge Point.</param>
        /// <param name="UpdateRequestId">The unique identification of this SignedUpdateFirmware request</param>
        /// <param name="Retries">The optional number of retries of a charge point for trying to download the firmware before giving up. If this field is not present, it is left to the charge point to decide how many times it wants to retry.</param>
        /// <param name="RetryInterval">The interval after which a retry may be attempted. If this field is not present, it is left to charge point to decide how long to wait between attempts.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<SignedUpdateFirmwareResponse>

            UpdateSignedFirmware(this ICentralSystemNode  CentralSystem,
                                 SourceRouting            Destination,
                                 FirmwareImage            Firmware,
                                 Int32                    UpdateRequestId,
                                 Byte?                    Retries               = null,
                                 TimeSpan?                RetryInterval         = null,

                                 IEnumerable<KeyPair>?    SignKeys              = null,
                                 IEnumerable<SignInfo>?   SignInfos             = null,
                                 IEnumerable<Signature>?  Signatures            = null,

                                 CustomData?              CustomData            = null,

                                 Request_Id?              RequestId             = null,
                                 DateTime?                RequestTimestamp      = null,
                                 TimeSpan?                RequestTimeout        = null,
                                 EventTracking_Id?        EventTrackingId       = null,
                                 SerializationFormats?    SerializationFormat   = null,
                                 CancellationToken        CancellationToken     = default)

                => CentralSystem.OCPP.OUT.SignedUpdateFirmware(
                       new SignedUpdateFirmwareRequest(
                           Destination,
                           Firmware,
                           UpdateRequestId,
                           Retries,
                           RetryInterval,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region UpdateFirmware             (Destination, Firmware, UpdateRequestId, Retries = null, RetryInterval = null, ...)

        /// <summary>
        /// Send an update firmware request to the given charge point/networking node.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The charge point/networking node identification.</param>
        /// <param name="FirmwareURL">The URL where to download the firmware.</param>
        /// <param name="RetrieveTimestamp">The timestamp when the charge point shall retrieve the firmware.</param>
        /// <param name="Retries">The optional number of retries of a charge point for trying to download the firmware before giving up. If this field is not present, it is left to the charge point to decide how many times it wants to retry.</param>
        /// <param name="RetryInterval">The interval after which a retry may be attempted. If this field is not present, it is left to charge point to decide how long to wait between attempts.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<UpdateFirmwareResponse>

            UpdateFirmware(this ICentralSystemNode  CentralSystem,
                           SourceRouting            Destination,
                           URL                      FirmwareURL,
                           DateTime                 RetrieveTimestamp,
                           Byte?                    Retries               = null,
                           TimeSpan?                RetryInterval         = null,

                           IEnumerable<KeyPair>?    SignKeys              = null,
                           IEnumerable<SignInfo>?   SignInfos             = null,
                           IEnumerable<Signature>?  Signatures            = null,

                           CustomData?              CustomData            = null,

                           Request_Id?              RequestId             = null,
                           DateTime?                RequestTimestamp      = null,
                           TimeSpan?                RequestTimeout        = null,
                           EventTracking_Id?        EventTrackingId       = null,
                           SerializationFormats?    SerializationFormat   = null,
                           CancellationToken        CancellationToken     = default)

                => CentralSystem.OCPP.OUT.UpdateFirmware(
                       new UpdateFirmwareRequest(
                           Destination,
                           FirmwareURL,
                           RetrieveTimestamp,
                           Retries,
                           RetryInterval,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #endregion

        #region LocalList

        #region ClearCache                 (Destination, ...)

        /// <summary>
        /// Clear the cache of the given charge point/networking node.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The networking node identification.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<ClearCacheResponse>

            ClearCache(this ICentralSystemNode  CentralSystem,
                       SourceRouting            Destination,

                       IEnumerable<KeyPair>?    SignKeys              = null,
                       IEnumerable<SignInfo>?   SignInfos             = null,
                       IEnumerable<Signature>?  Signatures            = null,

                       CustomData?              CustomData            = null,

                       Request_Id?              RequestId             = null,
                       DateTime?                RequestTimestamp      = null,
                       TimeSpan?                RequestTimeout        = null,
                       EventTracking_Id?        EventTrackingId       = null,
                       SerializationFormats?    SerializationFormat   = null,
                       CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.ClearCache(
                       new ClearCacheRequest(
                           Destination,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetLocalListVersion        (Destination, ...)

        /// <summary>
        /// Get the local list version of the given charge point/networking node.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The networking node identification.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<GetLocalListVersionResponse>

            GetLocalListVersion(this ICentralSystemNode  CentralSystem,
                                SourceRouting            Destination,

                                IEnumerable<KeyPair>?    SignKeys              = null,
                                IEnumerable<SignInfo>?   SignInfos             = null,
                                IEnumerable<Signature>?  Signatures            = null,

                                CustomData?              CustomData            = null,

                                Request_Id?              RequestId             = null,
                                DateTime?                RequestTimestamp      = null,
                                TimeSpan?                RequestTimeout        = null,
                                EventTracking_Id?        EventTrackingId       = null,
                                SerializationFormats?    SerializationFormat   = null,
                                CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.GetLocalListVersion(
                       new GetLocalListVersionRequest(
                           Destination,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SendLocalList              (Destination, ListVersion, UpdateType, LocalAuthorizationList = null, ...)

        /// <summary>
        /// Send a local list to the given charge point/networking node.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The networking node identification.</param>
        /// <param name="ListVersion">In case of a full update this is the version number of the full list. In case of a differential update it is the version number of the list after the update has been applied.</param>
        /// <param name="UpdateType">The type of update (full or differential).</param>
        /// <param name="LocalAuthorizationList">In case of a full update this contains the list of values that form the new local authorization list. In case of a differential update it contains the changes to be applied to the local authorization list in the charge point. Maximum number of AuthorizationData elements is available in the configuration key: SendLocalListMaxLength.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<SendLocalListResponse>

            SendLocalList(this ICentralSystemNode          CentralSystem,
                          SourceRouting                    Destination,
                          UInt64                           ListVersion,
                          UpdateTypes                      UpdateType,
                          IEnumerable<AuthorizationData>?  LocalAuthorizationList   = null,

                          IEnumerable<KeyPair>?            SignKeys                 = null,
                          IEnumerable<SignInfo>?           SignInfos                = null,
                          IEnumerable<Signature>?          Signatures               = null,

                          CustomData?                      CustomData               = null,

                          Request_Id?                      RequestId                = null,
                          DateTime?                        RequestTimestamp         = null,
                          TimeSpan?                        RequestTimeout           = null,
                          EventTracking_Id?                EventTrackingId          = null,
                          SerializationFormats?            SerializationFormat      = null,
                          CancellationToken                CancellationToken        = default)


                => CentralSystem.OCPP.OUT.SendLocalList(
                       new SendLocalListRequest(
                           Destination,
                           ListVersion,
                           UpdateType,
                           LocalAuthorizationList,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #endregion

        #region Monitoring

        #region ChangeAvailability         (Destination, ConnectorId, Availability, ...)

        /// <summary>
        /// Change the availability of the given charge point.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The networking node identification.</param>
        /// <param name="ConnectorId">The identification of the connector for which its availability should be changed. Id '0' (zero) is used if the availability of the entire charge point and all its connectors should be changed.</param>
        /// <param name="Availability">The new availability of the charge point or charge point connector.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<ChangeAvailabilityResponse>

            ChangeAvailability(this ICentralSystemNode  CentralSystem,
                               SourceRouting            Destination,
                               Connector_Id             ConnectorId,
                               Availabilities           Availability,

                               IEnumerable<KeyPair>?    SignKeys              = null,
                               IEnumerable<SignInfo>?   SignInfos             = null,
                               IEnumerable<Signature>?  Signatures            = null,

                               CustomData?              CustomData            = null,

                               Request_Id?              RequestId             = null,
                               DateTime?                RequestTimestamp      = null,
                               TimeSpan?                RequestTimeout        = null,
                               EventTracking_Id?        EventTrackingId       = null,
                               SerializationFormats?    SerializationFormat   = null,
                               CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.ChangeAvailability(
                       new ChangeAvailabilityRequest(
                           Destination,
                           ConnectorId,
                           Availability,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region ChangeConfiguration        (Destination, Key, Value, ...)

        /// <summary>
        /// Change the configuration of the given charge point/networking node.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The networking node identification.</param>
        /// <param name="Key">The name of the configuration setting to change.</param>
        /// <param name="Value">The new value as string for the setting.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<ChangeConfigurationResponse>

            ChangeConfiguration(this ICentralSystemNode  CentralSystem,
                                SourceRouting            Destination,
                                String                   Key,
                                String                   Value,

                                IEnumerable<KeyPair>?    SignKeys              = null,
                                IEnumerable<SignInfo>?   SignInfos             = null,
                                IEnumerable<Signature>?  Signatures            = null,

                                CustomData?              CustomData            = null,

                                Request_Id?              RequestId             = null,
                                DateTime?                RequestTimestamp      = null,
                                TimeSpan?                RequestTimeout        = null,
                                EventTracking_Id?        EventTrackingId       = null,
                                SerializationFormats?    SerializationFormat   = null,
                                CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.ChangeConfiguration(
                       new ChangeConfigurationRequest(
                           Destination,
                           Key,
                           Value,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region ExtendedTrigger            (Destination, RequestedMessage, ConnectorId = null, ...)

        /// <summary>
        /// Send an extended trigger message to the given charge point/networking node.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The networking node identification.</param>
        /// <param name="RequestedMessage">The message to trigger.</param>
        /// <param name="ConnectorId">Optional connector identification whenever the message applies to a specific connector.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<ExtendedTriggerMessageResponse>

            ExtendedTrigger(this ICentralSystemNode  CentralSystem,
                            SourceRouting            Destination,
                            MessageTrigger           RequestedMessage,
                            Connector_Id?            ConnectorId           = null,

                            IEnumerable<KeyPair>?    SignKeys              = null,
                            IEnumerable<SignInfo>?   SignInfos             = null,
                            IEnumerable<Signature>?  Signatures            = null,

                            CustomData?              CustomData            = null,

                            Request_Id?              RequestId             = null,
                            DateTime?                RequestTimestamp      = null,
                            TimeSpan?                RequestTimeout        = null,
                            EventTracking_Id?        EventTrackingId       = null,
                            SerializationFormats?    SerializationFormat   = null,
                            CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.ExtendedTriggerMessage(
                       new ExtendedTriggerMessageRequest(
                           Destination,
                           RequestedMessage,
                           ConnectorId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetConfiguration           (Destination, Keys = null, ...)

        /// <summary>
        /// Get the configuration of the given charge point/networking node.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The networking node identification.</param>
        /// <param name="Keys">An optional enumeration of keys for which the configuration is requested. Return all keys if empty.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<GetConfigurationResponse>

            GetConfiguration(this ICentralSystemNode  CentralSystem,
                             SourceRouting            Destination,
                             IEnumerable<String>?     Keys                  = null,

                             IEnumerable<KeyPair>?    SignKeys              = null,
                             IEnumerable<SignInfo>?   SignInfos             = null,
                             IEnumerable<Signature>?  Signatures            = null,

                             CustomData?              CustomData            = null,

                             Request_Id?              RequestId             = null,
                             DateTime?                RequestTimestamp      = null,
                             TimeSpan?                RequestTimeout        = null,
                             EventTracking_Id?        EventTrackingId       = null,
                             SerializationFormats?    SerializationFormat   = null,
                             CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.GetConfiguration(
                       new GetConfigurationRequest(
                           Destination,
                           Keys,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetDiagnostics             (Destination, Location, StartTime = null, StopTime = null, Retries = null, RetryInterval = null, ...)

        /// <summary>
        /// Get diagnostic data of the given charge point/networking node.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The networking node identification.</param>
        /// <param name="StartTime">The timestamp of the oldest logging information to include in the diagnostics.</param>
        /// <param name="StopTime">The timestamp of the latest logging information to include in the diagnostics.</param>
        /// <param name="Retries">The optional number of retries of a charge point for trying to upload the diagnostics before giving up. If this field is not present, it is left to the charge point to decide how many times it wants to retry.</param>
        /// <param name="RetryInterval">The interval after which a retry may be attempted. If this field is not present, it is left to charge point to decide how long to wait between attempts.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<GetDiagnosticsResponse>

            GetDiagnostics(this ICentralSystemNode  CentralSystem,
                           SourceRouting            Destination,
                           String                   Location,
                           DateTime?                StartTime             = null,
                           DateTime?                StopTime              = null,
                           Byte?                    Retries               = null,
                           TimeSpan?                RetryInterval         = null,

                           IEnumerable<KeyPair>?    SignKeys              = null,
                           IEnumerable<SignInfo>?   SignInfos             = null,
                           IEnumerable<Signature>?  Signatures            = null,

                           CustomData?              CustomData            = null,

                           Request_Id?              RequestId             = null,
                           DateTime?                RequestTimestamp      = null,
                           TimeSpan?                RequestTimeout        = null,
                           EventTracking_Id?        EventTrackingId       = null,
                           SerializationFormats?    SerializationFormat   = null,
                           CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.GetDiagnostics(
                       new GetDiagnosticsRequest(
                           Destination,
                           Location,
                           StartTime,
                           StopTime,
                           Retries,
                           RetryInterval,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetLog                     (Destination, LogType, LogRequestId, Log, Retries = null, RetryInterval = null, ...)

        /// <summary>
        /// Get log data of the given charge point/networking node.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The networking node identification.</param>
        /// <param name="LogType">The type of the certificates requested.</param>
        /// <param name="LogRequestId">The unique identification of this request.</param>
        /// <param name="Log">This field specifies the requested log and the location to which the log should be sent.</param>
        /// <param name="Retries">This specifies how many times the Charge Point must try to upload the log before giving up. If this field is not present, it is left to Charge Point to decide how many times it wants to retry.</param>
        /// <param name="RetryInterval">The interval after which a retry may be attempted. If this field is not present, it is left to Charge Point to decide how long to wait between attempts.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<GetLogResponse>

            GetLog(this ICentralSystemNode  CentralSystem,
                   SourceRouting            Destination,
                   LogTypes                 LogType,
                   Int32                    LogRequestId,
                   LogParameters            Log,
                   Byte?                    Retries               = null,
                   TimeSpan?                RetryInterval         = null,

                   IEnumerable<KeyPair>?    SignKeys              = null,
                   IEnumerable<SignInfo>?   SignInfos             = null,
                   IEnumerable<Signature>?  Signatures            = null,

                   CustomData?              CustomData            = null,

                   Request_Id?              RequestId             = null,
                   DateTime?                RequestTimestamp      = null,
                   TimeSpan?                RequestTimeout        = null,
                   EventTracking_Id?        EventTrackingId       = null,
                   SerializationFormats?    SerializationFormat   = null,
                   CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.GetLog(
                       new GetLogRequest(
                           Destination,
                           LogType,
                           LogRequestId,
                           Log,
                           Retries,
                           RetryInterval,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region Trigger                    (Destination, RequestedMessage, ConnectorId = null, ...)

        /// <summary>
        /// Send a message to the given charge point/networking node.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The networking node identification.</param>
        /// <param name="RequestedMessage">The message to trigger.</param>
        /// <param name="ConnectorId">Optional connector identification whenever the message applies to a specific connector.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<TriggerMessageResponse>

            Trigger(this ICentralSystemNode  CentralSystem,
                    SourceRouting            Destination,
                    MessageTrigger           RequestedMessage,
                    Connector_Id?            ConnectorId           = null,

                    IEnumerable<KeyPair>?    SignKeys              = null,
                    IEnumerable<SignInfo>?   SignInfos             = null,
                    IEnumerable<Signature>?  Signatures            = null,

                    CustomData?              CustomData            = null,

                    Request_Id?              RequestId             = null,
                    DateTime?                RequestTimestamp      = null,
                    TimeSpan?                RequestTimeout        = null,
                    EventTracking_Id?        EventTrackingId       = null,
                    SerializationFormats?    SerializationFormat   = null,
                    CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.TriggerMessage(
                       new TriggerMessageRequest(
                           Destination,
                           RequestedMessage,
                           ConnectorId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           CustomData,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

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
        public static Task<AdjustTimeScaleResponse>

            AdjustTimeScale(this ICentralSystemNode  CentralSystem,
                            SourceRouting            Destination,
                            Double                   Scale,

                            IEnumerable<KeyPair>?    SignKeys              = null,
                            IEnumerable<SignInfo>?   SignInfos             = null,
                            IEnumerable<Signature>?  Signatures            = null,

                            Request_Id?              RequestId             = null,
                            DateTime?                RequestTimestamp      = null,
                            TimeSpan?                RequestTimeout        = null,
                            EventTracking_Id?        EventTrackingId       = null,
                            SerializationFormats?    SerializationFormat   = null,
                            CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.AdjustTimeScale(
                       new AdjustTimeScaleRequest(
                           Destination,
                           Scale,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region OpenSSHTunnel               (Destination, TunnelId, URL, ValidUntil, ...)

        /// <summary>
        /// Ask the charge point to connect, before the given time, to the given URL with
        /// "SSH over WebSocket" and to serve SSH on that connection.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="TunnelId">The name of this one tunnel, which is also part of its URL: 1 to 64 characters of A-Z, a-z, 0-9, '_' and '-'.</param>
        /// <param name="URL">Where the charge point connects to, with the scheme ws or wss.</param>
        /// <param name="ValidUntil">The time before which the charge point connects.</param>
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
        public static Task<OpenSSHTunnelResponse>

            OpenSSHTunnel(this ICentralSystemNode  CentralSystem,
                          SourceRouting            Destination,
                          String                   TunnelId,
                          URL                      URL,
                          DateTimeOffset           ValidUntil,

                          IEnumerable<KeyPair>?    SignKeys              = null,
                          IEnumerable<SignInfo>?   SignInfos             = null,
                          IEnumerable<Signature>?  Signatures            = null,

                          Request_Id?              RequestId             = null,
                          DateTime?                RequestTimestamp      = null,
                          TimeSpan?                RequestTimeout        = null,
                          EventTracking_Id?        EventTrackingId       = null,
                          SerializationFormats?    SerializationFormat   = null,
                          CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.OpenSSHTunnel(
                       new OpenSSHTunnelRequest(
                           Destination,
                           TunnelId,
                           URL,
                           ValidUntil,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region EnrollCertificate           (Destination, EnrollCertificateRequestId, CertificateType, ...)

        /// <summary>
        /// Have the charge point make a key that never leaves it and ask for its certificate
        /// in SignCertificate - or show an SSH key in SignSSHKey - with the given
        /// request id (white paper "Certificate Enrollment over OCPP").
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="EnrollCertificateRequestId">Copied into SignCertificate or SignSSHKey and expected in CertificateSigned or SSHKeySigned.</param>
        /// <param name="CertificateType">Which kind of certificate, e.g. ModbusTLSClientCertificate.</param>
        /// <param name="KeyAlgorithm">The kind of key, e.g. "ecdsa-p256"; null for the charge point's choice.</param>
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
        public static Task<EnrollCertificateResponse>

            EnrollCertificate(this ICentralSystemNode                CentralSystem,
                              SourceRouting                      Destination,
                              Int32                              EnrollCertificateRequestId,
                              String                             CertificateType,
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
                              DateTime?                          RequestTimestamp      = null,
                              TimeSpan?                          RequestTimeout        = null,
                              EventTracking_Id?                  EventTrackingId       = null,
                              SerializationFormats?              SerializationFormat   = null,
                              CancellationToken                  CancellationToken     = default)


                => CentralSystem.OCPP.OUT.EnrollCertificate(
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

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region AttachCable                 (Destination, ConnectorId, ResistorValue, ...)

        /// <summary>
        /// Attach a cable to the given EVSE and optionally connector.
        /// </summary>
        /// <param name="ConnectorId">The connector identification, when the charging station has more than one connector (0 > ConnectorId ≤ MaxConnectorId).</param>
        /// <param name="ResistorValue">The resistor value to indicate the cable's maximum permissible current.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<AttachCableResponse>

            AttachCable(this ICentralSystemNode  CentralSystem,
                        SourceRouting            Destination,
                        Connector_Id             ConnectorId,
                        Ohm                      ResistorValue,

                        IEnumerable<KeyPair>?    SignKeys              = null,
                        IEnumerable<SignInfo>?   SignInfos             = null,
                        IEnumerable<Signature>?  Signatures            = null,

                        Request_Id?              RequestId             = null,
                        DateTime?                RequestTimestamp      = null,
                        TimeSpan?                RequestTimeout        = null,
                        EventTracking_Id?        EventTrackingId       = null,
                        SerializationFormats?    SerializationFormat   = null,
                        CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.AttachCable(
                       new AttachCableRequest(
                           Destination,
                           ConnectorId,
                           ResistorValue,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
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
        public static Task<GetExecutingEnvironmentResponse>

            GetExecutingEnvironment(this ICentralSystemNode  CentralSystem,
                                    SourceRouting            Destination,

                                    IEnumerable<KeyPair>?    SignKeys              = null,
                                    IEnumerable<SignInfo>?   SignInfos             = null,
                                    IEnumerable<Signature>?  Signatures            = null,

                                    Request_Id?              RequestId             = null,
                                    DateTime?                RequestTimestamp      = null,
                                    TimeSpan?                RequestTimeout        = null,
                                    EventTracking_Id?        EventTrackingId       = null,
                                    SerializationFormats?    SerializationFormat   = null,
                                    CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.GetExecutingEnvironment(
                       new GetExecutingEnvironmentRequest(
                           Destination,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetPWMValue                 (Destination, ConnectorId, ...)

        /// <summary>
        /// Get the executing environment of the charging station.
        /// </summary>
        /// <param name="ConnectorId">The connector identification, when the charging station has more than one connector (0 > ConnectorId ≤ MaxConnectorId).</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<GetPWMValueResponse>

            GetPWMValue(this ICentralSystemNode  CentralSystem,
                        SourceRouting            Destination,
                        Connector_Id             ConnectorId,

                        IEnumerable<KeyPair>?    SignKeys              = null,
                        IEnumerable<SignInfo>?   SignInfos             = null,
                        IEnumerable<Signature>?  Signatures            = null,

                        Request_Id?              RequestId             = null,
                        DateTime?                RequestTimestamp      = null,
                        TimeSpan?                RequestTimeout        = null,
                        EventTracking_Id?        EventTrackingId       = null,
                        SerializationFormats?    SerializationFormat   = null,
                        CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.GetPWMValue(
                       new GetPWMValueRequest(
                           Destination,
                           ConnectorId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region QueryDNS                    (Destination, Name, RecordTypes = null, Server = null, ...)

        /// <summary>
        /// Have the charge point look a name up, the way it looks up names,
        /// or ask one of its name servers alone.
        /// </summary>
        /// <param name="Destination">The charge point.</param>
        /// <param name="Name">The domain name or IP address to look up.</param>
        /// <param name="RecordTypes">The record types to ask for; none for A and AAAA, or PTR for an IP address.</param>
        /// <param name="Server">The one name server to ask, as the n-th server of the configuration key dns.servers, counted from 1.</param>
        ///
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        ///
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request: at least the charge point's query timeout times its tries.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<QueryDNSResponse>

            QueryDNS(this ICentralSystemNode  CentralSystem,
                     SourceRouting            Destination,
                     String                   Name,
                     IEnumerable<String>?     RecordTypes           = null,
                     UInt16?                  Server                = null,

                     IEnumerable<KeyPair>?    SignKeys              = null,
                     IEnumerable<SignInfo>?   SignInfos             = null,
                     IEnumerable<Signature>?  Signatures            = null,

                     Request_Id?              RequestId             = null,
                     DateTime?                RequestTimestamp      = null,
                     TimeSpan?                RequestTimeout        = null,
                     EventTracking_Id?        EventTrackingId       = null,
                     SerializationFormats?    SerializationFormat   = null,
                     CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.QueryDNS(
                       new QueryDNSRequest(
                           Destination,
                           Name,
                           RecordTypes,
                           Server,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetDNSSubscriptions         (Destination, Server = null, Name = null, IncludeRecords = null, ...)

        /// <summary>
        /// Ask the charge point what it holds at its name servers, which of its connections
        /// follow DNS changes and, of a Local Controller, what it holds upstream for its
        /// stations - the white paper "DNS Push in Operation", section 5.2.
        /// </summary>
        /// <param name="Destination">The charge point.</param>
        /// <param name="Server">Only the subscriptions at this name server, as the n-th server of the configuration key dns.servers, counted from 1.</param>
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
        public static Task<GetDNSSubscriptionsResponse>

            GetDNSSubscriptions(this ICentralSystemNode  CentralSystem,
                                SourceRouting            Destination,
                                UInt32?                  Server                = null,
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


                => CentralSystem.OCPP.OUT.GetDNSSubscriptions(
                       new GetDNSSubscriptionsRequest(
                           Destination,
                           Server,
                           Name,
                           IncludeRecords,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region TestDNSPush                 (Destination, TestRequestId, Name, Expect, Type = null, Server = null, Timeout = null, ...)

        /// <summary>
        /// Have the charge point subscribe to a probe name and tell when the expected record
        /// arrives - the white paper "DNS Push in Operation", section 5.3. Answered at once;
        /// how the test stands follows in NotifyDNSPushTestResult requests with the same
        /// requestId.
        /// </summary>
        /// <param name="Destination">The charge point.</param>
        /// <param name="TestRequestId">The requestId the NotifyDNSPushTestResult requests will carry.</param>
        /// <param name="Name">The probe name.</param>
        /// <param name="Expect">The record, in presentation format, whose arrival completes the test.</param>
        /// <param name="Type">The record type; TXT when none.</param>
        /// <param name="Server">Subscribe at this name server only, as the n-th server of the configuration key dns.servers, counted from 1.</param>
        /// <param name="Timeout">How long to wait for the expected record after subscribing, 1 to 600 s; 60 s when none.</param>
        ///
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        ///
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<TestDNSPushResponse>

            TestDNSPush(this ICentralSystemNode  CentralSystem,
                        SourceRouting            Destination,
                        Int32                    TestRequestId,
                        String                   Name,
                        String                   Expect,
                        String?                  Type                  = null,
                        UInt32?                  Server                = null,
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


                => CentralSystem.OCPP.OUT.TestDNSPush(
                       new TestDNSPushRequest(
                           Destination,
                           TestRequestId,
                           Name,
                           Expect,
                           Type,
                           Server,
                           Timeout,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region QueryModbus                 (Destination, EVSE, Function, Address, Count = null, Values = null, ...)

        /// <summary>
        /// Have the charge point send one Modbus request to the meter of an EVSE,
        /// as it talks to it, or signed in as somebody else - the white paper
        /// "QueryModbus".
        /// </summary>
        /// <param name="Destination">The charge point.</param>
        /// <param name="EVSE">The EVSE whose meter is asked: n of the configuration keys meters.&lt;n&gt;.</param>
        /// <param name="Function">The Modbus function: 3, 4, 6 or 16.</param>
        /// <param name="Address">The first register, as on the wire.</param>
        /// <param name="Count">For a read: how many registers.</param>
        /// <param name="Values">For a write: the values.</param>
        /// <param name="Unit">The Modbus unit address; null for the meter's own.</param>
        /// <param name="Identity">The id of the TLS identity to show instead of the configured one.</param>
        /// <param name="Credentials">Configured (null), Ephemeral or None.</param>
        /// <param name="NewConnection">Over a WebSocket or SSH: a connection of its own.</param>
        /// <param name="QueryTimeout">For opening the connection and for the exchange, each; null for the charge point's own, 5 seconds.</param>
        /// <param name="Meter">The meter asked, by its id, instead of the meter of an EVSE - then EVSE is null.</param>
        ///
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        ///
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request; by default twice the query timeout and 5 seconds more, at least the default request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<QueryModbusResponse>

            QueryModbus(this ICentralSystemNode  CentralSystem,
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
                        DateTime?                RequestTimestamp      = null,
                        TimeSpan?                RequestTimeout        = null,
                        EventTracking_Id?        EventTrackingId       = null,
                        SerializationFormats?    SerializationFormat   = null,
                        CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.QueryModbus(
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

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? TimeSpan.FromTicks(Math.Max(CentralSystem.OCPP.DefaultRequestTimeout.Ticks,
                                                                           (2 * (QueryTimeout ?? TimeSpan.FromSeconds(5)) + TimeSpan.FromSeconds(5)).Ticks)),
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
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
        public static Task<SetCPVoltageResponse>

            SetCPVoltage(this ICentralSystemNode  CentralSystem,
                         SourceRouting            Destination,
                         Volt                     Voltage,
                         Percentage?              VoltageError          = null,
                         TimeSpan?                ProcessingDelay       = null,
                         TimeSpan?                TransitionTime        = null,

                         IEnumerable<KeyPair>?    SignKeys              = null,
                         IEnumerable<SignInfo>?   SignInfos             = null,
                         IEnumerable<Signature>?  Signatures            = null,

                         Request_Id?              RequestId             = null,
                         DateTime?                RequestTimestamp      = null,
                         TimeSpan?                RequestTimeout        = null,
                         EventTracking_Id?        EventTrackingId       = null,
                         SerializationFormats?    SerializationFormat   = null,
                         CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.SetCPVoltage(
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

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SetErrorState               (Destination, FaultType, ConnectorId = null, ProcessingDelay = null, Duration = null, ...)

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
        public static Task<SetErrorStateResponse>

            SetErrorState(this ICentralSystemNode  CentralSystem,
                          SourceRouting            Destination,
                          FaultType                FaultType,
                          Connector_Id?            ConnectorId           = null,
                          TimeSpan?                ProcessingDelay       = null,
                          TimeSpan?                Duration              = null,

                          IEnumerable<KeyPair>?    SignKeys              = null,
                          IEnumerable<SignInfo>?   SignInfos             = null,
                          IEnumerable<Signature>?  Signatures            = null,

                          Request_Id?              RequestId             = null,
                          DateTime?                RequestTimestamp      = null,
                          TimeSpan?                RequestTimeout        = null,
                          EventTracking_Id?        EventTrackingId       = null,
                          SerializationFormats?    SerializationFormat   = null,
                          CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.SetErrorState(
                       new SetErrorStateRequest(
                           Destination,
                           FaultType,
                           ConnectorId,
                           ProcessingDelay,
                           Duration,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SwipeRFIDCard               (Destination, IdTag, ReaderId = null, SimulationMode = null, ProcessingDelay = null, ...)

        /// <summary>
        /// Swipe an RFID card on the given connector to start an authorization and maybe a charging session.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The networking node identification.</param>
        /// <param name="IdTag">The identification tag of the RFID card to be swiped.</param>
        /// <param name="ReaderId">The optional RFID reader identification, when the charging station has more than one connector
        /// and therefore more than one RFID reader or an additional user interface process to select a
        /// specific connector before or after swiping the RFID card (0 > ReaderId ≤ MaxConnectorId).</param>
        /// <param name="ProcessingDelay">An optional processing delay before the request is processed by the charging station.</param>
        /// <param name="SimulationMode">An optional simulation mode: Software | Hardware | ...</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<SwipeRFIDCardResponse>

            SwipeRFIDCard(this ICentralSystemNode  CentralSystem,
                          SourceRouting            Destination,
                          IdToken                  IdTag,
                          Connector_Id?            ReaderId              = null,
                          IdTagSimulationMode?     SimulationMode        = null,
                          TimeSpan?                ProcessingDelay       = null,

                          IEnumerable<KeyPair>?    SignKeys              = null,
                          IEnumerable<SignInfo>?   SignInfos             = null,
                          IEnumerable<Signature>?  Signatures            = null,

                          Request_Id?              RequestId             = null,
                          DateTime?                RequestTimestamp      = null,
                          TimeSpan?                RequestTimeout        = null,
                          EventTracking_Id?        EventTrackingId       = null,
                          SerializationFormats?    SerializationFormat   = null,
                          CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.SwipeRFIDCard(
                       new SwipeRFIDCardRequest(
                           Destination,
                           IdTag,
                           ReaderId,
                           SimulationMode,
                           ProcessingDelay,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region SyncNetworkTime             (Destination, NetworkTimeRequestId, Group = null, ...)

        /// <summary>
        /// Have the charge point ask a group of its time servers now, in a
        /// round like any other - the white paper "Synchronization and Time
        /// Server Tests on Demand". The outcome follows in a
        /// NotifyNetworkTimeResult request with the same requestId.
        /// </summary>
        /// <param name="Destination">The charge point.</param>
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
        public static Task<CP.SyncNetworkTimeResponse>

            SyncNetworkTime(this ICentralSystemNode  CentralSystem,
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


                => CentralSystem.OCPP.OUT.SyncNetworkTime(
                       new SyncNetworkTimeRequest(
                           Destination,
                           NetworkTimeRequestId,
                           Group,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region TestTimeServer              (Destination, NetworkTimeRequestId, Server, Group = null, ...)

        /// <summary>
        /// Have the charge point ask one of its time servers what a round
        /// would ask it, step by step - the white paper "Synchronization and
        /// Time Server Tests on Demand". The outcome follows in a
        /// NotifyNetworkTimeResult request with the same requestId.
        /// </summary>
        /// <param name="Destination">The charge point.</param>
        /// <param name="NetworkTimeRequestId">The requestId the NotifyNetworkTimeResult request will carry.</param>
        /// <param name="Server">The server to test: its name as ntp.&lt;group&gt;.servers lists it.</param>
        /// <param name="Group">The group of the server; the legal one when none.</param>
        ///
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        ///
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CP.TestTimeServerResponse>

            TestTimeServer(this ICentralSystemNode  CentralSystem,
                           SourceRouting            Destination,
                           Int32                    NetworkTimeRequestId,
                           String                   Server,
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


                => CentralSystem.OCPP.OUT.TestTimeServer(
                       new TestTimeServerRequest(
                           Destination,
                           NetworkTimeRequestId,
                           Server,
                           Group,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region TestConnection              (Destination, ConnectionTestRequestId, Peer, ConnectionId = null, ...)

        /// <summary>
        /// Have the charge point connect to one endpoint of one of its peers
        /// with exactly the configuration it would use, ask a Heartbeat and close
        /// again, step by step - section 5.1 of the white paper "CSMS Migration".
        /// The outcome follows in a NotifyConnectionTestResult request with the
        /// same requestId.
        /// </summary>
        /// <param name="Destination">The charge point.</param>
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
        public static Task<CP.TestConnectionResponse>

            TestConnection(this ICentralSystemNode  CentralSystem,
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


                => CentralSystem.OCPP.OUT.TestConnection(
                       new TestConnectionRequest(
                           Destination,
                           ConnectionTestRequestId,
                           Peer,
                           ConnectionId,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region GetConnections              (Destination, IncludeInactive = null, ...)

        /// <summary>
        /// Ask the charge point for its connections, the primary's first -
        /// section 5.2 of the white paper "CSMS Migration".
        /// </summary>
        /// <param name="Destination">The charge point.</param>
        /// <param name="IncludeInactive">Also the endpoints that are not connected now; default false.</param>
        ///
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        ///
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<CP.GetConnectionsResponse>

            GetConnections(this ICentralSystemNode  CentralSystem,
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


                => CentralSystem.OCPP.OUT.GetConnections(
                       new GetConnectionsRequest(
                           Destination,
                           IncludeInactive,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region CloseConnection             (Destination, ConnectionId, Reason = null, ...)

        /// <summary>
        /// Have the charge point close one of its connections, after it has
        /// sent its response - section 5.3 of the white paper "CSMS Migration".
        /// </summary>
        /// <param name="Destination">The charge point.</param>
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
        public static Task<CP.CloseConnectionResponse>

            CloseConnection(this ICentralSystemNode  CentralSystem,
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


                => CentralSystem.OCPP.OUT.CloseConnection(
                       new CloseConnectionRequest(
                           Destination,
                           ConnectionId,
                           Reason,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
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
        public static Task<TimeTravelResponse>

            TimeTravel(this ICentralSystemNode  CentralSystem,
                       SourceRouting            Destination,
                       DateTimeOffset           Timestamp,

                       IEnumerable<KeyPair>?    SignKeys              = null,
                       IEnumerable<SignInfo>?   SignInfos             = null,
                       IEnumerable<Signature>?  Signatures            = null,

                       Request_Id?              RequestId             = null,
                       DateTime?                RequestTimestamp      = null,
                       TimeSpan?                RequestTimeout        = null,
                       EventTracking_Id?        EventTrackingId       = null,
                       SerializationFormats?    SerializationFormat   = null,
                       CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.TimeTravel(
                       new TimeTravelRequest(
                           Destination,
                           Timestamp,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion



        // VendorExtensions

        #region NotifyWebPaymentStarted     (Destination, ConnectorId, Timeout, ...)

        /// <summary>
        /// Notify the charge point that a web payment has started on the given connector.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The networking node identification.</param>
        /// <param name="ConnectorId">A connector identification.</param>
        /// <param name="Timeout">A timeout for the web payment process.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<DataTransferResponse>

            NotifyWebPaymentStarted(this ICentralSystemNode  CentralSystem,
                                    SourceRouting            Destination,
                                    Connector_Id             ConnectorId,
                                    TimeSpan                 Timeout,

                                    IEnumerable<KeyPair>?    SignKeys              = null,
                                    IEnumerable<SignInfo>?   SignInfos             = null,
                                    IEnumerable<Signature>?  Signatures            = null,

                                    Request_Id?              RequestId             = null,
                                    DateTime?                RequestTimestamp      = null,
                                    TimeSpan?                RequestTimeout        = null,
                                    EventTracking_Id?        EventTrackingId       = null,
                                    SerializationFormats?    SerializationFormat   = null,
                                    CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.DataTransfer(
                       new NotifyWebPaymentStartedRequest(
                           Destination,
                           ConnectorId,
                           Timeout,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion

        #region NotifyWebPaymentFailed      (Destination, ConnectorId, ErrorMessage, ...)

        /// <summary>
        /// Notify the charge point that a web payment was cancelled or failed on the given connector.
        /// </summary>
        /// <param name="CentralSystem">The central system.</param>
        /// <param name="Destination">The networking node identification.</param>
        /// <param name="ConnectorId">A connector identification.</param>
        /// <param name="ErrorMessage">An optional error message.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional timeout for this request.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public static Task<DataTransferResponse>

            NotifyWebPaymentFailed(this ICentralSystemNode  CentralSystem,
                                   SourceRouting            Destination,
                                   Connector_Id             ConnectorId,
                                   I18NString               ErrorMessage,

                                   IEnumerable<KeyPair>?    SignKeys              = null,
                                   IEnumerable<SignInfo>?   SignInfos             = null,
                                   IEnumerable<Signature>?  Signatures            = null,

                                   Request_Id?              RequestId             = null,
                                   DateTime?                RequestTimestamp      = null,
                                   TimeSpan?                RequestTimeout        = null,
                                   EventTracking_Id?        EventTrackingId       = null,
                                   SerializationFormats?    SerializationFormat   = null,
                                   CancellationToken        CancellationToken     = default)


                => CentralSystem.OCPP.OUT.DataTransfer(
                       new NotifyWebPaymentFailedRequest(
                           Destination,
                           ConnectorId,
                           ErrorMessage,

                           SignKeys,
                           SignInfos,
                           Signatures,

                           null,

                           RequestId        ?? CentralSystem.NextRequestId,
                           RequestTimestamp ?? CentralSystem.Now,
                           RequestTimeout   ?? CentralSystem.OCPP.DefaultRequestTimeout,
                           EventTrackingId  ?? EventTracking_Id.New,
                           NetworkPath.From(CentralSystem.Id),
                           SerializationFormat,
                           CancellationToken
                       )
                   );

        #endregion


    }

}
