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

using System.Security.Cryptography;

using Newtonsoft.Json.Linq;

using BCx509 = Org.BouncyCastle.X509;
using Org.BouncyCastle.X509;
using Org.BouncyCastle.Math;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Pkcs;
using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.Crypto.Operators;
using Org.BouncyCastle.OpenSsl;
using Org.BouncyCastle.Utilities;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.DNS;
using org.GraphDefined.Vanaheimr.Hermod.Mail;
using org.GraphDefined.Vanaheimr.Hermod.SMTP;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.Messaging;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;
using org.GraphDefined.Vanaheimr.Norn.NTS;

using cloud.charging.open.protocols.OCPPv2_1.NetworkingNode;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPP.NetworkingNode;
using org.GraphDefined.Vanaheimr.Norn.NTP;
using cloud.charging.open.protocols.OCPPv2_1.CS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// A Charging Station Management System for testing
    /// </summary>
    public partial class TestCSMSNode : ACSMSNode,
                                        ICSMSNode
    {

        #region Properties

        /// <summary>
        /// What answers a charging station's SignCertificate request in place
        /// of the test CA of this node: a PKI the request is sent on to, say.
        /// Null for the test CA.
        /// </summary>
        /// <remarks>
        /// A property rather than one more handler of OnSignCertificate: only
        /// the first handler of a request is asked, and that is the one this
        /// node adds for itself.
        /// </remarks>
        public OnSignCertificateDelegate?  SignCertificateProcessor    { get; set; }

        /// <summary>
        /// What answers a charging station's GetCertificateStatus request in
        /// place of this node's stand-in answer: the OCSP responder of a PKI
        /// the request is sent on to, say. Null for the stand-in.
        /// </summary>
        /// <remarks>
        /// A property for the reason SignCertificateProcessor is one.
        /// </remarks>
        public OnGetCertificateStatusDelegate?  GetCertificateStatusProcessor    { get; set; }

        /// <summary>
        /// What answers a charging station's Authorize request in place of
        /// this node's own list of tokens and the three tokens it accepts for
        /// testing: the tokens an operator really knows, say. Null for the
        /// node's own.
        /// </summary>
        /// <remarks>
        /// A property for the reason SignCertificateProcessor is one.
        /// </remarks>
        public OnAuthorizeDelegate?  AuthorizeProcessor    { get; set; }

        /// <summary>
        /// What a charging station is told of the identification token its
        /// TransactionEvent names, in place of what this node says itself: the
        /// answer an Authorize of that token gets, or "Accepted" where this CSMS
        /// started the transaction remotely. Asked only of an event that names
        /// one. Null for the node's own answer.
        /// </summary>
        /// <remarks>
        /// Only the token: the rest of the answer stays the node's own. A
        /// property for the reason SignCertificateProcessor is one.
        /// </remarks>
        public Func<TransactionEventRequest, IdToken, CancellationToken, Task<IdTokenInfo>>?  TransactionEventIdTokenInfo    { get; set; }

        /// <summary>
        /// The limit a charging station is to keep to from now on, given in
        /// the answer to its TransactionEvent: a limit raised while the
        /// transaction runs, as OCPP 2.1 lets the CSMS raise it there. Null,
        /// or null returned, for no limit in the answer.
        /// </summary>
        /// <remarks>
        /// Only the limit: the rest of the answer stays the node's own.
        /// </remarks>
        public Func<TransactionEventRequest, TransactionLimits?>?  TransactionEventLimits    { get; set; }

        /// <summary>
        /// What a transaction costs, or has cost so far, given in the answer to its
        /// TransactionEvent. Null, or null returned, for no costs in the answer, which
        /// does not mean that the transaction is free: that would be 0 (I03.FR.04).
        /// </summary>
        /// <remarks>
        /// Only the costs: the rest of the answer stays the node's own.
        /// </remarks>
        public Func<TransactionEventRequest, CSMSTransaction, Decimal?>?  TransactionEventTotalCost    { get; set; }

        /// <summary>
        /// The transactions this CSMS was told of.
        /// </summary>
        public CSMSTransactions  Transactions    { get; } = new();

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new charging station management system for testing.
        /// </summary>
        /// <param name="Id">The unique identification of this charging station management system.</param>
        public TestCSMSNode(NetworkingNode_Id                 Id,
                            String                            VendorName,
                            String                            Model,
                            String?                           SerialNumber                            = null,
                            String?                           SoftwareVersion                         = null,
                            I18NString?                       Description                             = null,
                            CustomData?                       CustomData                              = null,

                            AsymmetricCipherKeyPair?          ClientCAKeyPair                         = null,
                            BCx509.X509Certificate?           ClientCACertificate                     = null,

                            SignaturePolicy?                  SignaturePolicy                         = null,
                            SignaturePolicy?                  ForwardingSignaturePolicy               = null,

                            Func<ACSMSNode, HTTPAPI>?         HTTPAPI                                 = null,
                            Boolean                           HTTPAPI_Disabled                        = false,
                            IPPort?                           HTTPAPI_Port                            = null,
                            String?                           HTTPAPI_ServerName                      = null,
                            String?                           HTTPAPI_ServiceName                     = null,
                            EMailAddress?                     HTTPAPI_RobotEMailAddress               = null,
                            String?                           HTTPAPI_RobotGPGPassphrase              = null,
                            Boolean                           HTTPAPI_EventLoggingDisabled            = false,

                            Func<ACSMSNode, DownloadAPI>?     HTTPDownloadAPI                         = null,
                            Boolean                           HTTPDownloadAPI_Disabled                = false,
                            HTTPPath?                         HTTPDownloadAPI_Path                    = null,
                            String?                           HTTPDownloadAPI_FileSystemPath          = null,

                            Func<ACSMSNode, UploadAPI>?       HTTPUploadAPI                           = null,
                            Boolean                           HTTPUploadAPI_Disabled                  = false,
                            HTTPPath?                         HTTPUploadAPI_Path                      = null,
                            String?                           HTTPUploadAPI_FileSystemPath            = null,

                            Func<ACSMSNode, WebPaymentsAPI>?  WebPaymentsAPI                          = null,
                            Boolean                           WebPaymentsAPI_Disabled                 = false,
                            HTTPPath?                         WebPaymentsAPI_Path                     = null,

                            Func<ACSMSNode, WebAPI>?          WebAPI                                  = null,
                            Boolean                           WebAPI_Disabled                         = false,
                            HTTPPath?                         WebAPI_Path                             = null,

                            Func<ACSMSNode, NTSServer>?       NTSServer                               = null,
                            Boolean                           NTSServer_Disabled                      = true,

                            WebSocketServer?                  ControlWebSocketServer                  = null,

                            ChargingStationAccessTypes?       AutoCreatedChargingStationsAccessType   = null,

                            TimeSpan?                         DefaultRequestTimeout                   = null,

                            Boolean                           DisableSendHeartbeats                   = false,
                            TimeSpan?                         SendHeartbeatsEvery                     = null,

                            Boolean                           DisableMaintenanceTasks                 = false,
                            TimeSpan?                         MaintenanceEvery                        = null,

                            ISMTPSubmissionClient?            SMTPSubmissionClient                    = null,
                            IDNSClient?                       DNSClient                               = null,

                            TimeProvider?                     Clock                                   = null)

            : base(Id,
                   VendorName,
                   Model,
                   SerialNumber,
                   SoftwareVersion,
                   Description,
                   CustomData,

                   ClientCAKeyPair,
                   ClientCACertificate,

                   SignaturePolicy,
                   ForwardingSignaturePolicy,

                   HTTPAPI,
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

                   WebPaymentsAPI,
                   WebPaymentsAPI_Disabled,
                   WebPaymentsAPI_Path,

                   WebAPI,
                   WebAPI_Disabled,
                   WebAPI_Path,

                   NTSServer,
                   NTSServer_Disabled,

                   ControlWebSocketServer,

                   AutoCreatedChargingStationsAccessType,

                   DefaultRequestTimeout,

                   DisableSendHeartbeats,
                   SendHeartbeatsEvery,

                   DisableMaintenanceTasks,
                   MaintenanceEvery,

                   SMTPSubmissionClient,
                   DNSClient,
                   Clock)

        {

            //Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "HTTPSSEs"));


            // CSMS -> CS


            #region CS -> CSMS Message Processing

            #region Certificates

            #region OnGet15118EVCertificate

            OCPP.IN.OnGet15118EVCertificate += (timestamp,
                                                sender,
                                                connection,
                                                request,
                                                cancellationToken) => {

                DebugX.Log("OnGet15118EVCertificate: " + request.DestinationId);

                // ISO15118SchemaVersion
                // CertificateAction
                // EXIRequest
                // MaximumContractCertificateChains
                // PrioritizedEMAIds

                return Task.FromResult(
                           new Get15118EVCertificateResponse(
                               Request:              request,
                               Status:               ISO15118EVCertificateStatus.Accepted,
                               EXIResponse:          EXIData.Parse("0x1234"),
                               RemainingContracts:   null,
                               StatusInfo:           null,
                               CustomData:           null
                           )
                       );

            };

            #endregion

            #region OnGetCertificateStatus

            OCPP.IN.OnGetCertificateStatus += (timestamp,
                                               sender,
                                               connection,
                                               request,
                                               cancellationToken) => {

                DebugX.Log("OnGetCertificateStatus: " + request.DestinationId);

                if (GetCertificateStatusProcessor is OnGetCertificateStatusDelegate processor)
                    return processor(timestamp, sender, connection, request, cancellationToken);

                // OCSPRequestData

                return Task.FromResult(
                           new GetCertificateStatusResponse(
                               Request:      request,
                               Status:       GetCertificateStatus.Accepted,
                               OCSPResult:   OCSPResult.Parse("ok!"),
                               StatusInfo:   null,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #region OnGetCRL

            //OCPP.IN.OnGetCRL += (timestamp,
            //                     sender,
            //                     connection,
            //                     request,
            //                     cancellationToken) => {

            //    DebugX.Log("OnGetCRL: " + request.DestinationId);

            //    // GetCRLRequestId
            //    // CertificateHashData

            //    return Task.FromResult(
            //               new GetCRLResponse(
            //                   Request:           request,
            //                   GetCRLRequestId:   request.GetCRLRequestId,
            //                   Status:            GenericStatus.Accepted,
            //                   StatusInfo:        null,
            //                   CustomData:        null
            //               )
            //           );

            //};

            #endregion

            #region OnSignCertificate

            OCPP.IN.OnSignCertificate += async (timestamp,
                                                sender,
                                                connection,
                                                request,
                                                cancellationToken) => {

                DebugX.Log("OnSignCertificate: " + request.DestinationId);

                if (SignCertificateProcessor is OnSignCertificateDelegate processor)
                    return await processor(timestamp, sender, connection, request, cancellationToken);

                // CSR
                // CertificateType

                Pkcs10CertificationRequest?  parsedCSR       = null;
                String?                      errorResponse   = null;

                if (!request.CertificateType.HasValue ||
                     request.CertificateType.Value == CertificateSigningUse.ChargingStationCertificate)
                {

                    try
                    {

                        using (var reader = new StringReader(request.CSR))
                        {
                            var pemReader = new PemReader(reader);
                            parsedCSR     = (Pkcs10CertificationRequest) pemReader.ReadObject();
                        }

                    } catch (Exception e)
                    {
                        errorResponse = "The certificate signing request could not be parsed: " + e.Message;
                    }

                    if (parsedCSR is null)
                        errorResponse = "The certificate signing request could not be parsed!";

                    else
                    {

                        if (!parsedCSR.Verify())
                            errorResponse = "The certificate signing request could not be verified!";

                        else if (ClientCAKeyPair     is null)
                            errorResponse = "No ClientCA key pair available!";

                        else if (ClientCACertificate is null)
                            errorResponse = "No ClientCA certificate available!";

                        else
                        {

                            #region Sign the client certificate (background process!)

                            //ToDo: Find better ways to do this!
                            var delayedResponse = Task.Run(async () => {

                                try
                                {

                                    await Task.Delay(100);

                                    var secureRandom  = new SecureRandom();
                                    var now           = Now;

                                    var certificateGenerator = new X509V3CertificateGenerator();
                                    certificateGenerator.SetIssuerDN    (ClientCACertificate.SubjectDN);
                                    certificateGenerator.SetSubjectDN   (parsedCSR.GetCertificationRequestInfo().Subject);
                                    certificateGenerator.SetPublicKey   (parsedCSR.GetPublicKey());
                                    certificateGenerator.SetSerialNumber(BigIntegers.CreateRandomInRange(BigInteger.One, BigInteger.ValueOf(Int64.MaxValue), secureRandom));
                                    certificateGenerator.SetNotBefore   (now.AddDays(-1). DateTime);
                                    certificateGenerator.SetNotAfter    (now.AddMonths(3).DateTime);

                                    certificateGenerator.AddExtension   (X509Extensions.KeyUsage,
                                                                         critical: true,
                                                                         new KeyUsage(
                                                                             KeyUsage.NonRepudiation |
                                                                             KeyUsage.DigitalSignature |
                                                                             KeyUsage.KeyEncipherment
                                                                         ));

                                    certificateGenerator.AddExtension   (X509Extensions.ExtendedKeyUsage,
                                                                         critical: true,
                                                                         new ExtendedKeyUsage(KeyPurposeID.id_kp_clientAuth));

                                    var newClientCertificate = certificateGenerator.Generate(
                                                                   new Asn1SignatureFactory(
                                                                       "SHA256WithRSAEncryption",
                                                                       ClientCAKeyPair.Private,
                                                                       secureRandom
                                                                   )
                                                               );


                                    await Task.Delay(3000);


                                    await OCPP.OUT.CertificateSigned(
                                              new CertificateSignedRequest(
                                                  SourceRouting.To(request.NetworkPath.Source),
                                                  protocols.OCPP.CertificateChain.From(ClientCACertificate, newClientCertificate),
                                                  request.CertificateType ?? CertificateSigningUse.ChargingStationCertificate
                                              )
                                          );

                                } catch (Exception e)
                                {
                                    DebugX.LogException(e, "The client certificate could not be signed!");
                                }

                            },
                            cancellationToken);

                            #endregion

                        }

                    }

                }
                else
                    errorResponse = $"Invalid CertificateSigningUse: '{request.CertificateType?.ToString() ?? "-"}'!";

                return errorResponse is not null

                           ? new SignCertificateResponse(
                                 Request:      request,
                                 Status:       GenericStatus.Rejected,
                                 Result:       Result.GenericError(errorResponse),
                                 StatusInfo:   null,
                                 CustomData:   null
                             )

                           : new SignCertificateResponse(
                                 Request:      request,
                                 Status:       GenericStatus.Accepted,
                                 StatusInfo:   null,
                                 CustomData:   null
                             );

            };

            #endregion

            #endregion

            #region Charging

            #region Authorize(...)

            // What this CSMS says of a card, whether it is asked with an
            // Authorize or with the TransactionEvent of a transaction.
            Task<AuthorizeResponse> Authorize(DateTimeOffset      timestamp,
                                              IEventSender        sender,
                                              IMessageConnection  connection,
                                              AuthorizeRequest    request,
                                              CancellationToken   cancellationToken)
            {

                if (AuthorizeProcessor is OnAuthorizeDelegate processor)
                    return processor(timestamp, sender, connection, request, cancellationToken);

                // IdToken
                // Certificate
                // ISO15118CertificateHashData

                if (request.IdToken.Value.ToString() == "3bac1b20")
                     return Task.FromResult(
                                new AuthorizeResponse(
                                    Request:            request,
                                    IdTokenInfo:        new IdTokenInfo(
                                                            Status:   AuthorizationStatus.Accepted
                                                        ),
                                    CertificateStatus:  null,
                                    CustomData:         null
                                )
                            );

                if (request.IdToken.Value.ToString() == "04E77E7318DE")
                     return Task.FromResult(
                                new AuthorizeResponse(
                                    Request:            request,
                                    IdTokenInfo:        new IdTokenInfo(
                                                            Status:   AuthorizationStatus.Accepted
                                                        ),
                                    CertificateStatus:  null,
                                    CustomData:         null
                                )
                            );


                if (request.IdToken.Value.ToString() == "aabbccdd")
                     return Task.FromResult(
                                new AuthorizeResponse(
                                    Request:            request,
                                    IdTokenInfo:        new IdTokenInfo(
                                                            Status:   AuthorizationStatus.Accepted
                                                        ),
                                    CertificateStatus:  null,
                                    CustomData:         null
                                )
                            );


                return Task.FromResult(
                           idTokens.TryGetValue(request.IdToken, out var idTokenInfo)

                               ? new AuthorizeResponse(
                                     Request:             request,
                                     IdTokenInfo:         idTokenInfo,
                                     CertificateStatus:   null,
                                     CustomData:          null
                                 )

                               : new AuthorizeResponse(
                                     Request:             request,
                                     IdTokenInfo:         new IdTokenInfo(
                                                              Status:               AuthorizationStatus.Invalid,
                                                              CacheExpiryDateTime:  Now.AddMinutes(15)
                                                          ),
                                     CustomData:          null
                                 )

                       );

            }

            #endregion

            #region OnAuthorize

            OCPP.IN.OnAuthorize += (timestamp,
                                    sender,
                                    connection,
                                    request,
                                    cancellationToken) => {

                return Authorize(timestamp, sender, connection, request, cancellationToken);

            };

            #endregion

            #region OnClearedChargingLimit

            OCPP.IN.OnClearedChargingLimit += (timestamp,
                                               sender,
                                               connection,
                                               request,
                                               cancellationToken) => {

                DebugX.Log("OnClearedChargingLimit: " + request.DestinationId);

                // ChargingLimitSource
                // EVSEId

                return Task.FromResult(
                           new ClearedChargingLimitResponse(
                               Request:      request,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #region OnMeterValues

            OCPP.IN.OnMeterValues += (timestamp,
                                      sender,
                                      connection,
                                      request,
                                      cancellationToken) => {

                DebugX.Log("OnMeterValues: " + request.EVSEId);

                DebugX.Log(request.MeterValues.SafeSelect(meterValue => meterValue.Timestamp.ToISO8601() +
                                                                        meterValue.SampledValues.SafeSelect(sampledValue => sampledValue.Context + ", " + sampledValue.Value + ", " + sampledValue.Value).AggregateWith("; ")).AggregateWith(Environment.NewLine));

                // EVSEId
                // MeterValues

                return Task.FromResult(
                           new MeterValuesResponse(
                               Request:      request,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #region OnNotifyChargingLimit

            OCPP.IN.OnNotifyChargingLimit += (timestamp,
                                              sender,
                                              connection,
                                              request,
                                              cancellationToken) => {

                DebugX.Log("OnNotifyChargingLimit: " + request.DestinationId);

                // ChargingLimit
                // ChargingSchedules
                // EVSEId

                return Task.FromResult(
                           new NotifyChargingLimitResponse(
                               Request:      request,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #region OnNotifyEVChargingNeeds

            OCPP.IN.OnNotifyEVChargingNeeds += (timestamp,
                                                sender,
                                                connection,
                                                request,
                                                cancellationToken) => {

                DebugX.Log("OnNotifyEVChargingNeeds: " + request.DestinationId);

                // EVSEId
                // ChargingNeeds
                // MaxScheduleTuples

                return Task.FromResult(
                           new NotifyEVChargingNeedsResponse(
                               Request:      request,
                               Status:       NotifyEVChargingNeedsStatus.Accepted,
                               StatusInfo:   null,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #region OnNotifyEVChargingSchedule

            OCPP.IN.OnNotifyEVChargingSchedule += (timestamp,
                                                   sender,
                                                   connection,
                                                   request,
                                                   cancellationToken) => {

                DebugX.Log("OnNotifyEVChargingSchedule: " + request.DestinationId);

                // TimeBase
                // EVSEId
                // ChargingSchedule
                // SelectedScheduleTupleId
                // PowerToleranceAcceptance

                return Task.FromResult(
                           new NotifyEVChargingScheduleResponse(
                               Request:      request,
                               Status:       GenericStatus.Accepted,
                               StatusInfo:   null,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #region OnNotifyPriorityCharging

            OCPP.IN.OnNotifyPriorityCharging += (timestamp,
                                                 sender,
                                                 connection,
                                                 request,
                                                 cancellationToken) => {

                DebugX.Log("OnNotifyPriorityCharging: " + request.DestinationId);

                // TransactionId
                // Activated

                return Task.FromResult(
                           new NotifyPriorityChargingResponse(
                               Request:      request,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            // NotifySettlement

            #region OnPullDynamicScheduleUpdate

            OCPP.IN.OnPullDynamicScheduleUpdate += (timestamp,
                                                    sender,
                                                    connection,
                                                    request,
                                                    cancellationToken) => {

                DebugX.Log("OnPullDynamicScheduleUpdate: " + request.DestinationId);

                // ChargingProfileId

                return Task.FromResult(
                           new PullDynamicScheduleUpdateResponse(

                               Request:                  request,

                               Status:                   ChargingProfileStatus.Accepted,
                               ChargingScheduleUpdate:   new ChargingScheduleUpdate(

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
                                                             SetpointReactive_L3:   ChargingRateValue.ParseWatts(12),

                                                             CustomData:            null

                                                         ),

                               CustomData:               null

                           )
                       );

            };

            #endregion

            #region OnReportChargingProfiles

            OCPP.IN.OnReportChargingProfiles += (timestamp,
                                                 sender,
                                                 connection,
                                                 request,
                                                 cancellationToken) => {

                DebugX.Log("OnReportChargingProfiles: " + request.DestinationId);

                // ReportChargingProfilesRequestId
                // ChargingLimitSource
                // EVSEId
                // ChargingProfiles
                // ToBeContinued

                return Task.FromResult(
                           new ReportChargingProfilesResponse(
                               Request:      request,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #region OnReservationStatusUpdate

            OCPP.IN.OnReservationStatusUpdate += (timestamp,
                                                  sender,
                                                  connection,
                                                  request,
                                                  cancellationToken) => {

                DebugX.Log("OnReservationStatusUpdate: " + request.DestinationId);

                // ReservationId
                // ReservationUpdateStatus

                return Task.FromResult(
                           new ReservationStatusUpdateResponse(
                               Request:      request,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #region OnStatusNotification

            OCPP.IN.OnStatusNotification += (timestamp,
                                             sender,
                                             connection,
                                             request,
                                             cancellationToken) => {

                DebugX.Log($"OnStatusNotification: {request.EVSEId}/{request.ConnectorId} => {request.ConnectorStatus}");

                // Timestamp
                // ConnectorStatus
                // EVSEId
                // ConnectorId

                return Task.FromResult(
                           new StatusNotificationResponse(
                               Request:      request,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #region OnTransactionEvent

            OCPP.IN.OnTransactionEvent += async (timestamp,
                                                 sender,
                                                 connection,
                                                 request,
                                                 cancellationToken) => {

                DebugX.Log("OnTransactionEvent: " + request.DestinationId + ", " +
                                                    request.IdToken);

                // ChargingStationId
                // EventType
                // Timestamp
                // TriggerReason
                // SequenceNumber
                // TransactionInfo
                // 
                // Offline
                // NumberOfPhasesUsed
                // CableMaxCurrent
                // ReservationId
                // IdToken
                // EVSE
                // MeterValues
                // PreconditioningStatus

                var transaction  = Transactions.Add(request);
                var limits       = TransactionEventLimits?.   Invoke(request);
                var totalCost    = TransactionEventTotalCost?.Invoke(request, transaction);

                // The CSMS verifies the card of a transaction (E01.FR.11, E02.FR.04)
                // and says what it thinks of it. A transaction it asked for itself
                // is the exception: that card it has decided on already. Where the operator
                // answers for the cards of transactions, it is asked, and nobody else.
                IdTokenInfo? idTokenInfo = null;

                if (request.IdToken is not null && TransactionEventIdTokenInfo is { } idTokenInfoOf)
                    idTokenInfo = await idTokenInfoOf(request, request.IdToken, cancellationToken);

                else if (request.IdToken is not null)
                    idTokenInfo = request.TriggerReason == TriggerReason.RemoteStart ||
                                  request.TransactionInfo.RemoteStartId.HasValue
                                      ? new IdTokenInfo(
                                            Status:                AuthorizationStatus.Accepted,
                                            CacheExpiryDateTime:   Now + TimeSpan.FromDays(1)
                                        )
                                      : (await Authorize(
                                                   timestamp,
                                                   sender,
                                                   connection,
                                                   new AuthorizeRequest(
                                                       Destination:        request.Destination,
                                                       IdToken:            request.IdToken,
                                                       RequestId:          request.RequestId,
                                                       RequestTimestamp:   request.RequestTimestamp,
                                                       RequestTimeout:     request.RequestTimeout,
                                                       EventTrackingId:    request.EventTrackingId,
                                                       NetworkPath:        request.NetworkPath
                                                   ),
                                                   cancellationToken
                                               )).IdTokenInfo;

                return new TransactionEventResponse(
                           Request:                  request,
                           TotalCost:                totalCost,
                           ChargingPriority:         null,
                           IdTokenInfo:              idTokenInfo,
                           UpdatedPersonalMessage:   null,
                           TransactionLimits:        limits,
                           CustomData:               null
                       );

            };

            #endregion

            #endregion

            #region Customer

            #region OnNotifyCustomerInformation

            OCPP.IN.OnNotifyCustomerInformation += (timestamp,
                                                    sender,
                                                    connection,
                                                    request,
                                                    cancellationToken) => {

                DebugX.Log("OnNotifyCustomerInformation: " + request.DestinationId);

                // NotifyCustomerInformationRequestId
                // Data
                // SequenceNumber
                // GeneratedAt
                // ToBeContinued

                return Task.FromResult(
                           new NotifyCustomerInformationResponse(
                               Request:      request,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #region OnNotifyDisplayMessages

            OCPP.IN.OnNotifyDisplayMessages += (timestamp,
                                                sender,
                                                connection,
                                                request,
                                                cancellationToken) => {

                //DebugX.Log("OnNotifyDisplayMessages: " + Request.EVSEId);

                //DebugX.Log(Request.NotifyDisplayMessages.SafeSelect(meterValue => meterValue.Timestamp.ToISO8601() +
                //                          meterValue.SampledValues.SafeSelect(sampledValue => sampledValue.Context + ", " + sampledValue.Value + ", " + sampledValue.Value).AggregateWith("; ")).AggregateWith(Environment.NewLine));

                // NotifyDisplayMessagesRequestId
                // MessageInfos
                // ToBeContinued

                return Task.FromResult(
                           new NotifyDisplayMessagesResponse(
                               Request:      request,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #endregion

            #region Firmware

            #region OnBootNotification

            WireRegistration();
            WireEventStreams();
            WireDERControls();
            WireBatterySwaps();
            WireValidations();

            OCPP.IN.OnBootNotification += async (timestamp,
                                                 sender,
                                                 connection,
                                                 request,
                                                 cancellationToken) => {

                DebugX.Log($"'{Id}': Incoming BootNotification request: {request.ChargingStation.SerialNumber}, {request.Reason}");

                // ChargingStation
                // Reason

                if (!Routing.LookupNetworkingNode(request.NetworkPath.Source, out _))
                {
                    Routing.AddOrUpdateStaticRouting(
                        request.NetworkPath.Source,
                        request.NetworkPath.Last
                    );
                }

                var status = await RegistrationOf(request);

                return new BootNotificationResponse(
                           Request:               request,
                           NetworkPath:           NetworkPath.From(Id),
                           Status:                status,
                           CurrentTime:           Now,

                           // Somebody works on a charging station that is Pending.
                           Interval:              status == RegistrationStatus.Pending
                                                      ? TimeSpan.FromSeconds(30)
                                                      : TimeSpan.FromMinutes(5),

                           SerializationFormat:   request.SerializationFormat
                       );

            };

            #endregion

            #region OnFirmwareStatusNotification

            OCPP.IN.OnFirmwareStatusNotification += (timestamp,
                                                     sender,
                                                     connection,
                                                     request,
                                                     cancellationToken) => {

                DebugX.Log("OnFirmwareStatus: " + request.Status);

                // Status
                // UpdateFirmwareRequestId

                return Task.FromResult(
                           new FirmwareStatusNotificationResponse(
                               Request:      request,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #region OnHeartbeat

            OCPP.IN.OnHeartbeat += (timestamp,
                                    sender,
                                    connection,
                                    request,
                                    cancellationToken) => {

                DebugX.Log("OnHeartbeat: " + request.DestinationId);

                return Task.FromResult(
                           new HeartbeatResponse(
                               Request:       request,
                               CurrentTime:   Now,
                               CustomData:    null
                           )
                       );

            };

            #endregion

            #region OnPublishFirmwareStatusNotification

            OCPP.IN.OnPublishFirmwareStatusNotification += (timestamp,
                                                            sender,
                                                            connection,
                                                            request,
                                                            cancellationToken) => {

                DebugX.Log("OnPublishFirmwareStatusNotification: " + request.DestinationId);

                // Status
                // PublishFirmwareStatusNotificationRequestId
                // DownloadLocations

                return Task.FromResult(
                           new PublishFirmwareStatusNotificationResponse(
                               Request:      request,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #endregion

            #region Monitoring

            #region OnLogStatusNotification

            OCPP.IN.OnLogStatusNotification += (timestamp,
                                                sender,
                                                connection,
                                                request,
                                                cancellationToken) => {

                DebugX.Log("OnLogStatusNotification: " + request.DestinationId);

                // Status
                // LogRquestId

                return Task.FromResult(
                           new LogStatusNotificationResponse(
                               Request:      request,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #region OnNotifyEvent

            OCPP.IN.OnNotifyEvent += (timestamp,
                                      sender,
                                      connection,
                                      request,
                                      cancellationToken) => {

                DebugX.Log("OnNotifyEvent: " + request.DestinationId);

                // GeneratedAt
                // SequenceNumber
                // EventData
                // ToBeContinued

                return Task.FromResult(
                           new NotifyEventResponse(
                               Request:      request,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #region OnNotifyMonitoringReport

            OCPP.IN.OnNotifyMonitoringReport += (timestamp,
                                                 sender,
                                                 connection,
                                                 request,
                                                 cancellationToken) => {

                DebugX.Log("OnNotifyMonitoringReport: " + request.DestinationId);

                // NotifyMonitoringReportRequestId
                // SequenceNumber
                // GeneratedAt
                // MonitoringData
                // ToBeContinued

                EventStreams.Know(request.NetworkPath.Source, request.MonitoringData);

                return Task.FromResult(
                           new NotifyMonitoringReportResponse(
                               Request:      request,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #region OnNotifyReport

            OCPP.IN.OnNotifyReport += (timestamp,
                                       sender,
                                       connection,
                                       request,
                                       cancellationToken) => {

                DebugX.Log("OnNotifyReport: " + request.DestinationId);

                // NotifyReportRequestId
                // SequenceNumber
                // GeneratedAt
                // ReportData

                return Task.FromResult(
                           new NotifyReportResponse(
                               Request:      request,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #region OnSecurityEventNotification

            OCPP.IN.OnSecurityEventNotification += (timestamp,
                                                    sender,
                                                    connection,
                                                    request,
                                                    cancellationToken) => {

                DebugX.Log("OnSecurityEventNotification: " + request.DestinationId);

                // Type
                // Timestamp
                // TechInfo

                return Task.FromResult(
                           new SecurityEventNotificationResponse(
                               Request:      request,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #endregion


            #region BinaryDataStreams Extensions

            #region Files

            #region OnDeleteFile

            OCPP.IN.OnDeleteFile += (timestamp,
                                     sender,
                                     connection,
                                     request,
                                     cancellationToken) => {

                return Task.FromResult(
                           new DeleteFileResponse(
                               Request:       request,
                               NetworkPath:   NetworkPath.From(Id),
                               FileName:      request.FileName,
                               Status:        DeleteFileStatus.Success
                           )
                       );

            };

            #endregion

            #region OnGetFile

            OCPP.IN.OnGetFile += (timestamp,
                                  sender,
                                  connection,
                                  request,
                                  cancellationToken) => {

                var fileContent = "Hello world!".ToUTF8Bytes();

                return Task.FromResult(
                           new GetFileResponse(
                               Request:           request,
                               NetworkPath:       NetworkPath.From(Id),
                               FileName:          request.FileName,
                               Status:            GetFileStatus.Success,
                               FileContent:       fileContent,
                               FileContentType:   ContentType.Text.Plain,
                               FileSHA256:        SHA256.HashData(fileContent),
                               FileSHA512:        SHA512.HashData(fileContent)
                           )
                       );

            };

            #endregion

            #region OnListDirectory

            OCPP.IN.OnListDirectory += (timestamp,
                                        sender,
                                        connection,
                                        request,
                                        cancellationToken) => {

                return Task.FromResult(
                           new ListDirectoryResponse(
                               Request:            request,
                               NetworkPath:        NetworkPath.From(Id),
                               DirectoryPath:      request.DirectoryPath,
                               Status:             ListDirectoryStatus.Success,
                               DirectoryListing:   new DirectoryListing()
                           )
                       );

            };

            #endregion

            #region OnSendFile

            OCPP.IN.OnSendFile += (timestamp,
                                   sender,
                                   connection,
                                   request,
                                   cancellationToken) => {

                return Task.FromResult(
                           new SendFileResponse(
                               Request:       request,
                               NetworkPath:   NetworkPath.From(Id),
                               FileName:      request.FileName,
                               Status:        SendFileStatus.Success
                           )
                       );

            };

            #endregion

            #endregion

            #region OnBinaryDataTransfer

            OCPP.IN.OnBinaryDataTransfer += (timestamp,
                                             sender,
                                             connection,
                                             request,
                                             cancellationToken) => {

                DebugX.Log($"CSMS '{Id}': Incoming BinaryDataTransfer: {request.VendorId}.{request.MessageId?.ToString() ?? "-"}: {request.Data?.ToHexString() ?? "-"}!");

                // VendorId
                // MessageId
                // BinaryData

                var responseBinaryData = Array.Empty<Byte>();

                if (request.Data is not null)
                    responseBinaryData = ((Byte[]) request.Data.Clone()).Reverse();

                return Task.FromResult(

                           request.VendorId == Vendor_Id.GraphDefined

                               ? new BinaryDataTransferResponse(
                                     Request:                request,
                                     Status:                 BinaryDataTransferStatus.Accepted,
                                     AdditionalStatusInfo:   null,
                                     Data:                   responseBinaryData
                                 )

                               : new BinaryDataTransferResponse(
                                     Request:                request,
                                     Status:                 BinaryDataTransferStatus.Rejected,
                                     AdditionalStatusInfo:   null,
                                     Data:                   responseBinaryData
                                 )

                       );

            };

            #endregion

            #endregion

            #region E2E Security Extensions

            #region OnSecureDataTransfer

            OCPP.IN.OnSecureDataTransfer += (timestamp,
                                             sender,
                                             connection,
                                             request,
                                             cancellationToken) => {

                DebugX.Log($"CSMS '{Id}': Incoming SecureDataTransfer request!");

                // VendorId
                // MessageId
                // Data

                // Null for a method this node does not know, or an AES-GCM tag that does not verify.
                var plaintext           = request.TryDecrypt(GetDecryptionKey(request.NetworkPath.Source, request.KeyId));
                var secureData          = plaintext?.ToUTF8String();
                var responseSecureData  = secureData?.Reverse();
                var keyId               = (UInt16) 1;

                return Task.FromResult(
                           plaintext is not null

                               ? SecureDataTransferResponse.Encrypt(
                                     Request:                request,
                                     Status:                 SecureDataTransferStatus.Accepted,
                                     Destination:            SourceRouting.To(request.NetworkPath.Source),
                                     Parameter:              request.Parameter,
                                     KeyId:                  keyId,
                                     Key:                    GetEncryptionKey    (request.NetworkPath.Source, keyId),
                                     Nonce:                  GetEncryptionNonce  (request.NetworkPath.Source, keyId),
                                     Counter:                GetEncryptionCounter(request.NetworkPath.Source, keyId),
                                     Payload:                responseSecureData?.ToUTF8Bytes() ?? [],
                                     AdditionalStatusInfo:   null,

                                     SignKeys:               null,
                                     SignInfos:              null,
                                     Signatures:             null,

                                     EventTrackingId:        request.EventTrackingId,
                                     NetworkPath:            NetworkPath.From(Id)

                                 )

                               : new SecureDataTransferResponse(
                                     Request:                request,
                                     NetworkPath:            NetworkPath.From(Id),
                                     Status:                 SecureDataTransferStatus.Rejected,
                                     AdditionalStatusInfo:   null,
                                     Ciphertext:             responseSecureData?.ToUTF8Bytes()
                                 )
                       );

            };

            #endregion

            #endregion

            #region NTSExtensions

            #region OnNTSKE

            OCPP.IN.OnNTSKE += (timestamp,
                                sender,
                                connection,
                                request,
                                cancellationToken) => {

                DebugX.Log($"CSMS '{Id}': Incoming NTS-KE request!");

                // VendorId
                // MessageId
                // Data

                if (this.NTSServer is not null)
                {

                    var aa = this.NTSServer.GetServerInfos();


                }

                return Task.FromResult(
                           this.NTSServer is not null//request.AEADAlgorithm == AEADAlgorithms.AES_SIV_CMAC_256

                               ? new NTSKEResponse(
                                     Request:                request,
                                     Status:                 GenericStatus.Accepted,
                                     Destination:            SourceRouting.To(request.NetworkPath.Source),
                                     NTSKEServerInfos:       this.NTSServer.GetServerInfos(),

                                     SignKeys:               null,
                                     SignInfos:              null,
                                     Signatures:             null,

                                     NetworkPath:            NetworkPath.From(Id)
                                 )

                               : new NTSKEResponse(
                                     Request:                request,
                                     NetworkPath:            NetworkPath.From(Id),
                                     NTSKEServerInfos:       [],
                                     Status:                 GenericStatus.Rejected
                                 )

                       );

            };

            #endregion

            #region OnNotifyNetworkTimeResult

            // The outcome of a SyncNetworkTime or TestTimeServer this CSMS sent:
            // taken, and nothing else. Whoever wants it listens to
            // OCPP.IN.OnNotifyNetworkTimeResultRequestReceived.
            OCPP.IN.OnNotifyNetworkTimeResult += (timestamp,
                                                  sender,
                                                  connection,
                                                  request,
                                                  cancellationToken) => {

                DebugX.Log($"CSMS '{Id}': Incoming NotifyNetworkTimeResult for request {request.NetworkTimeRequestId}!");

                return Task.FromResult(
                           new NotifyNetworkTimeResultResponse(
                               Request:      request,
                               Destination:  SourceRouting.To(request.NetworkPath.Source),
                               NetworkPath:  NetworkPath.From(Id)
                           )
                       );

            };

            #endregion

            #region OnNotifyDNSPushTestResult

            // How a TestDNSPush this CSMS sent stands: taken, and nothing else.
            // Whoever wants it listens to
            // OCPP.IN.OnNotifyDNSPushTestResultRequestReceived.
            OCPP.IN.OnNotifyDNSPushTestResult += (timestamp,
                                                  sender,
                                                  connection,
                                                  request,
                                                  cancellationToken) => {

                DebugX.Log($"CSMS '{Id}': Incoming NotifyDNSPushTestResult for request {request.TestRequestId}: {request.Stage}{(request.Outcome is not null ? " " + request.Outcome : "")}!");

                return Task.FromResult(
                           new NotifyDNSPushTestResultResponse(
                               Request:      request,
                               Destination:  SourceRouting.To(request.NetworkPath.Source),
                               NetworkPath:  NetworkPath.From(Id)
                           )
                       );

            };

            #endregion

            #region OnNotifyConnectionTestResult

            // The outcome of a TestConnection this CSMS sent: taken, and nothing
            // else. Whoever wants it listens to
            // OCPP.IN.OnNotifyConnectionTestResultRequestReceived.
            OCPP.IN.OnNotifyConnectionTestResult += (timestamp,
                                                     sender,
                                                     connection,
                                                     request,
                                                     cancellationToken) => {

                DebugX.Log($"CSMS '{Id}': Incoming NotifyConnectionTestResult for request {request.ConnectionTestRequestId}!");

                return Task.FromResult(
                           new NotifyConnectionTestResultResponse(
                               Request:      request,
                               Destination:  SourceRouting.To(request.NetworkPath.Source),
                               NetworkPath:  NetworkPath.From(Id)
                           )
                       );

            };

            #endregion

            #endregion

            #region OnDataTransfer

            OCPP.IN.OnDataTransfer += (timestamp,
                                       sender,
                                       connection,
                                       request,
                                       cancellationToken) => {

                DebugX.Log($"CSMS '{Id}': Incoming DataTransfer: {request.VendorId}.{request.MessageId?.ToString() ?? "-"}: {request.Data?.ToString() ?? "-"}!");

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


                var response =  request.VendorId == Vendor_Id.GraphDefined

                                    ? new DataTransferResponse(
                                          Request:       request,
                                          NetworkPath:   NetworkPath.From(Id),
                                          Status:        DataTransferStatus.Accepted,
                                          Data:          responseData,
                                          StatusInfo:    null,
                                          CustomData:    null
                                      )

                                    : new DataTransferResponse(
                                          Request:       request,
                                          NetworkPath:   NetworkPath.From(Id),
                                          Status:        DataTransferStatus.UnknownVendorId,
                                          Data:          null,
                                          StatusInfo:    null,
                                          CustomData:    null
                                      );


                return Task.FromResult(response);

            };

            #endregion

            #region OnMessageTransfer

            OCPP.IN.OnMessageTransferMessageReceived += (timestamp,
                                                         sender,
                                                         connection,
                                                         request,
                                                         cancellationToken) => {

                DebugX.Log($"CSMS '{Id}': Incoming MessageTransfer: {request.VendorId}.{request.MessageId?.ToString() ?? "-"}: {request.Data?.ToString() ?? "-"}!");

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

                return Task.CompletedTask;

            };


            OCPP.FORWARD.OnMessageTransferMessageFilter += (timestamp,
                                                            sender,
                                                            connection,
                                                            request,
                                                            cancellationToken) => {

                if (request.Data?.ToString() == "Please REJECT!")
                {

                    //var response = new DataTransferResponse(
                    //                   request,
                    //                   DataTransferStatus.Rejected,
                    //                   Result: Result.Filtered("This message is not allowed!")
                    //               );

                    return Task.FromResult(
                               new MessageForwardingDecision<MessageTransferMessage>(
                                   request,
                                   ForwardingDecisions.REJECT,
                                   //response,
                                   //response.ToJSON(
                                   //    OCPP.CustomDataTransferResponseSerializer,
                                   //    OCPP.CustomStatusInfoSerializer,
                                   //    OCPP.CustomSignatureSerializer,
                                   //    OCPP.CustomCustomDataSerializer
                                   //),
                                   RejectMessage: "The message was REJECTED!"
                               )
                           );

                }

                else
                    return Task.FromResult(
                               MessageForwardingDecision<MessageTransferMessage>.FORWARD(request)
                           );

            };

            #endregion


            #region Overlay Networking Extensions

            #region OnIncomingNotifyNetworkTopology

            OCPP.IN.OnNotifyNetworkTopologyMessageReceived += (timestamp,
                                                               sender,
                                                               connection,
                                                               request,
                                                               cancellationToken) => {

                DebugX.Log("OnIncomingNotifyNetworkTopology: " + request.NetworkTopologyInformation);

                // NetworkTopologyInformation

                return Task.CompletedTask;

            };

            #endregion

            #endregion

            #endregion

            // Firmware API download messages
            // Logdata API upload messages
            // Diagnostics API upload messages
            // QR-Code API messages

        }

        #endregion


        public void EnableLogging()
        {

            #region OnAuthorizeResponseSent

            this.OCPP.OUT.OnAuthorizeResponseSent += static (timestamp,
                                                             sender,
                                                             connection,
                                                             request,
                                                             response,
                                                             runtime,
                                                             sentMessageResult,
                                                             cancellationToken) => {

                                                                 if (request is not null)
                                                                     DebugX.Log($"OnAuthorize: {request.DestinationId}, {request.IdToken} => {response.IdTokenInfo.Status}");

                                                                 return Task.CompletedTask;

                                                             };

            #endregion

        }

    }

}
