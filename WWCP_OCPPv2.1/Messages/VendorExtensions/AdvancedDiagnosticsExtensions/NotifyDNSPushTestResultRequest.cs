/*
 * Copyright (c) 2014-2027 GraphDefined GmbH <achim.friedland@graphdefined.com>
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

using System.Diagnostics.CodeAnalysis;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The NotifyDNSPushTestResult request: how a TestDNSPush stands - subscribed, or
    /// completed with its outcome (the white paper "DNS Push in Operation", section 5.3).
    /// </summary>
    public class NotifyDNSPushTestResultRequest : ARequest<NotifyDNSPushTestResultRequest>,
                                                IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/cs/notifyDNSPushTestResultRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The requestId of the TestDNSPush request.
        /// </summary>
        public Int32                    TestRequestId { get; }

        /// <summary>
        /// Subscribed (the CSMS may change the record now) or Completed.
        /// </summary>
        public String                   Stage { get; }

        /// <summary>
        /// With Completed: Received, NoPush, Refused, NotSupported, NotConnected or Bogus.
        /// </summary>
        public String?                  Outcome { get; }

        /// <summary>
        /// The name server it subscribed at.
        /// An instance of DNSServerController.
        /// </summary>
        public String?                  ServerId { get; }

        /// <summary>
        /// Its transport: TLS, SSH or OCPP.
        /// </summary>
        public String?                  Transport { get; }

        /// <summary>
        /// When the subscription was accepted.
        /// </summary>
        public DateTimeOffset?          SubscribedAt { get; }

        /// <summary>
        /// When the expected record arrived.
        /// </summary>
        public DateTimeOffset?          ReceivedAt { get; }

        /// <summary>
        /// The records of the first PUSH (with Subscribed) or of the last (with Completed).
        /// </summary>
        public IEnumerable<DNSAnswer>   Records { get; }

        /// <summary>
        /// The validation status of the records, where the zone is validated.
        /// </summary>
        public String?                  DNSSEC { get; }

        /// <summary>
        /// In words, where something failed.
        /// </summary>
        public String?                  Error { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new NotifyDNSPushTestResult request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="TestRequestId">The requestId of the TestDNSPush request.</param>
        /// <param name="Stage">Subscribed (the CSMS may change the record now) or Completed.</param>
        /// <param name="Outcome">With Completed: Received, NoPush, Refused, NotSupported, NotConnected or Bogus.</param>
        /// <param name="ServerId">The name server it subscribed at. An instance of DNSServerController.</param>
        /// <param name="Transport">Its transport: TLS, SSH or OCPP.</param>
        /// <param name="SubscribedAt">When the subscription was accepted.</param>
        /// <param name="ReceivedAt">When the expected record arrived.</param>
        /// <param name="Records">The records of the first PUSH (with Subscribed) or of the last (with Completed).</param>
        /// <param name="DNSSEC">The validation status of the records, where the zone is validated.</param>
        /// <param name="Error">In words, where something failed.</param>
        ///
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        ///
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        ///
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">The timeout of this request.</param>
        /// <param name="EventTrackingId">An event tracking identification for correlating this request with other events.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public NotifyDNSPushTestResultRequest(SourceRouting            Destination,
                                             Int32                    TestRequestId,
                                             String                   Stage,
                                             String?                  Outcome = null,
                                             String?                  ServerId = null,
                                             String?                  Transport = null,
                                             DateTimeOffset?          SubscribedAt = null,
                                             DateTimeOffset?          ReceivedAt = null,
                                             IEnumerable<DNSAnswer>?  Records = null,
                                             String?                  DNSSEC = null,
                                             String?                  Error = null,

                                             IEnumerable<KeyPair>?    SignKeys = null,
                                             IEnumerable<SignInfo>?   SignInfos = null,
                                             IEnumerable<Signature>?  Signatures = null,

                                             CustomData?              CustomData = null,

                                             Request_Id?              RequestId = null,
                                             DateTimeOffset?          RequestTimestamp = null,
                                             TimeSpan?                RequestTimeout = null,
                                             EventTracking_Id?        EventTrackingId = null,
                                             NetworkPath?             NetworkPath = null,
                                             SerializationFormats?    SerializationFormat = null,
                                             CancellationToken        CancellationToken = default)

            : base(Destination,
                   nameof(NotifyDNSPushTestResultRequest)[..^7],

                   SignKeys,
                   SignInfos,
                   Signatures,

                   CustomData,

                   RequestId,
                   RequestTimestamp,
                   RequestTimeout,
                   EventTrackingId,
                   NetworkPath,
                   SerializationFormat ?? SerializationFormats.JSON,
                   CancellationToken)

        {

            if (String.IsNullOrWhiteSpace(Stage))
                throw new ArgumentNullException(nameof(Stage), "The given stage must not be null or empty!");

            this.TestRequestId = TestRequestId;
            this.Stage = Stage.Trim();
            this.Outcome = Outcome?.Trim();
            this.ServerId = ServerId?.Trim();
            this.Transport = Transport?.Trim();
            this.SubscribedAt = SubscribedAt;
            this.ReceivedAt = ReceivedAt;
            this.Records = Records?.ToArray() ?? [];
            this.DNSSEC = DNSSEC?.Trim();
            this.Error = Error?.Trim();

            unchecked
            {
                hashCode = this.TestRequestId.GetHashCode() * 31 ^
                           this.Stage.GetHashCode() * 31 ^
                           (this.Outcome?.GetHashCode() ?? 0) * 31 ^
                           (this.ServerId?.GetHashCode() ?? 0) * 31 ^
                           (this.Transport?.GetHashCode() ?? 0) * 31 ^
                           this.SubscribedAt.GetHashCode() * 31 ^
                           this.ReceivedAt.GetHashCode() * 31 ^
                           this.Records.Aggregate(0, (hash, entry) => hash * 31 ^ entry.GetHashCode()) * 31 ^
                           (this.DNSSEC?.GetHashCode() ?? 0) * 31 ^
                           (this.Error?.GetHashCode() ?? 0) * 31 ^
                           base.GetHashCode();
            }

        }

        #endregion


        #region Documentation

        // See the white paper "DNS Push in Operation", section 5.3.

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a NotifyDNSPushTestResult request.
        /// </summary>
        public static NotifyDNSPushTestResultRequest Parse(JObject                                   JSON,
                                 Request_Id                                RequestId,
                                 SourceRouting                             Destination,
                                 NetworkPath                               NetworkPath,
                                 DateTimeOffset?                           RequestTimestamp   = null,
                                 TimeSpan?                                 RequestTimeout     = null,
                                 EventTracking_Id?                         EventTrackingId    = null,
                                 CustomJObjectParserDelegate<NotifyDNSPushTestResultRequest>?  CustomNotifyDNSPushTestResultRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var request,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomNotifyDNSPushTestResultRequestParser))
            {
                return request;
            }

            throw new ArgumentException("The given JSON representation of a NotifyDNSPushTestResult request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out NotifyDNSPushTestResultRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a NotifyDNSPushTestResult request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="NotifyDNSPushTestResultRequest">The parsed NotifyDNSPushTestResult request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomNotifyDNSPushTestResultRequestParser">An optional delegate to parse custom NotifyDNSPushTestResult requests.</param>
        /// <param name="CustomSignatureParser">An optional delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">An optional delegate to parse custom data.</param>
        public static Boolean TryParse(JObject                                   JSON,
                                       Request_Id                                RequestId,
                                       SourceRouting                             Destination,
                                       NetworkPath                               NetworkPath,
                                       [NotNullWhen(true)]  out NotifyDNSPushTestResultRequest?  NotifyDNSPushTestResultRequest,
                                       [NotNullWhen(false)] out String?          ErrorResponse,
                                       DateTimeOffset?                           RequestTimestamp         = null,
                                       TimeSpan?                                 RequestTimeout           = null,
                                       EventTracking_Id?                         EventTrackingId          = null,
                                       CustomJObjectParserDelegate<NotifyDNSPushTestResultRequest>?  CustomNotifyDNSPushTestResultRequestParser   = null,
                                       CustomJObjectParserDelegate<Signature>?   CustomSignatureParser    = null,
                                       CustomJObjectParserDelegate<CustomData>?  CustomCustomDataParser   = null)
        {

            try
            {

                NotifyDNSPushTestResultRequest = null;

                if (!JSON.ParseMandatory("requestId",
                                         "request identification",
                                         out Int32 _testRequestId,
                                         out ErrorResponse))
                {
                    return false;
                }

                if (!JSON.ParseMandatoryText("stage",
                                             "stage",
                                             out var _stage,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!DNSPushTests.IsOneOf(_stage, [ "Subscribed", "Completed" ]))
                {
                    ErrorResponse = $"'stage' must be one of Subscribed, Completed, not '{_stage}'!";
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_stage))
                {
                    ErrorResponse = "'stage' must not be empty!";
                    return false;
                }

                if (!DNSPushTests.TryText(JSON, "outcome", out var _outcome, out ErrorResponse))
                    return false;

                if (_outcome is not null && !DNSPushTests.IsOneOf(_outcome, [ "Received", "NoPush", "Refused", "NotSupported", "NotConnected", "Bogus" ]))
                {
                    ErrorResponse = $"'outcome' must be one of Received, NoPush, Refused, NotSupported, NotConnected, Bogus, not '{_outcome}'!";
                    return false;
                }

                if (!DNSPushTests.TryText(JSON, "serverId", out var _serverId, out ErrorResponse))
                    return false;

                if (_serverId is not null && _serverId.Length > 50)
                {
                    ErrorResponse = "'serverId' must be at most 50 characters long!";
                    return false;
                }

                if (!DNSPushTests.TryText(JSON, "transport", out var _transport, out ErrorResponse))
                    return false;

                if (_transport is not null && !DNSPushTests.IsOneOf(_transport, [ "TLS", "SSH", "OCPP" ]))
                {
                    ErrorResponse = $"'transport' must be one of TLS, SSH, OCPP, not '{_transport}'!";
                    return false;
                }

                if (JSON.ParseOptional("subscribedAt",
                                       "subscribed at",
                                       out DateTimeOffset? _subscribedAt,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                if (JSON.ParseOptional("receivedAt",
                                       "received at",
                                       out DateTimeOffset? _receivedAt,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                if (!DNSPushTests.TryObjects<DNSAnswer>(JSON, "records", DNSAnswer.TryParse, out var _records, out ErrorResponse))
                    return false;

                if (!DNSPushTests.TryText(JSON, "dnssec", out var _dNSSEC, out ErrorResponse))
                    return false;

                if (_dNSSEC is not null && !DNSPushTests.IsOneOf(_dNSSEC, [ "Secure", "Insecure", "Bogus", "Indeterminate" ]))
                {
                    ErrorResponse = $"'dnssec' must be one of Secure, Insecure, Bogus, Indeterminate, not '{_dNSSEC}'!";
                    return false;
                }

                if (!DNSPushTests.TryText(JSON, "error", out var _error, out ErrorResponse))
                    return false;

                #region Signatures    [optional, OCPP_CSE]

                if (JSON.ParseOptionalHashSet("signatures",
                                              "cryptographic signatures",
                                              Signature.TryParse,
                                              out HashSet<Signature> signatures,
                                              out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region CustomData    [optional]

                if (JSON.ParseOptionalJSON("customData",
                                           "custom data",
                                           WWCP.CustomData.TryParse,
                                           out CustomData? customData,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                NotifyDNSPushTestResultRequest = new NotifyDNSPushTestResultRequest(

                           Destination,
                           _testRequestId,
                           _stage,
                           _outcome,
                           _serverId,
                           _transport,
                           _subscribedAt,
                           _receivedAt,
                           _records,
                           _dNSSEC,
                           _error,

                           null,
                           null,
                           signatures,

                           customData,

                           RequestId,
                           RequestTimestamp,
                           RequestTimeout,
                           EventTrackingId,
                           NetworkPath

                       );

                if (CustomNotifyDNSPushTestResultRequestParser is not null)
                    NotifyDNSPushTestResultRequest = CustomNotifyDNSPushTestResultRequestParser(JSON, NotifyDNSPushTestResultRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                NotifyDNSPushTestResultRequest  = null;
                ErrorResponse = "The given JSON representation of a NotifyDNSPushTestResult request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(IncludeJSONLDContext = false, CustomNotifyDNSPushTestResultRequestSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="IncludeJSONLDContext">Whether to include the JSON-LD context or not.</param>
        /// <param name="CustomNotifyDNSPushTestResultRequestSerializer">A delegate to serialize custom NotifyDNSPushTestResult requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                       IncludeJSONLDContext                    = false,
                              CustomJObjectSerializerDelegate<NotifyDNSPushTestResultRequest>?  CustomNotifyDNSPushTestResultRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?   CustomSignatureSerializer    = null,
                              CustomJObjectSerializerDelegate<CustomData>?  CustomCustomDataSerializer   = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context", DefaultJSONLDContext.ToString())
                               : null,

                           new JProperty("requestId", TestRequestId),
                           new JProperty("stage", Stage),
                           Outcome is not null ? new JProperty("outcome", Outcome) : null,
                           ServerId is not null ? new JProperty("serverId", ServerId) : null,
                           Transport is not null ? new JProperty("transport", Transport) : null,
                           SubscribedAt.HasValue ? new JProperty("subscribedAt", SubscribedAt.Value.ToISO8601()) : null,
                           ReceivedAt.HasValue ? new JProperty("receivedAt", ReceivedAt.Value.ToISO8601()) : null,
                           Records.Any() ? new JProperty("records", new JArray(Records.Select(entry => entry.ToJSON()))) : null,
                           DNSSEC is not null ? new JProperty("dnssec", DNSSEC) : null,
                           Error is not null ? new JProperty("error", Error) : null,

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomNotifyDNSPushTestResultRequestSerializer is not null
                       ? CustomNotifyDNSPushTestResultRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out NotifyDNSPushTestResultRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a NotifyDNSPushTestResult request - the keys
        /// of its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="NotifyDNSPushTestResultRequest">The NotifyDNSPushTestResult request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomNotifyDNSPushTestResultRequestParser">A delegate to read custom NotifyDNSPushTestResult requests.</param>
        public static Boolean TryParseCBOR(CBORValue                              CBOR,
                                           Request_Id                             RequestId,
                                           SourceRouting                          Destination,
                                           NetworkPath                            NetworkPath,
                                           [NotNullWhen(true)]  out NotifyDNSPushTestResultRequest?  NotifyDNSPushTestResultRequest,
                                           [NotNullWhen(false)] out String?       ErrorResponse,
                                           DateTimeOffset?                        RequestTimestamp         = null,
                                           TimeSpan?                              RequestTimeout           = null,
                                           EventTracking_Id?                      EventTrackingId          = null,
                                           CustomCBORParserDelegate<NotifyDNSPushTestResultRequest>?  CustomNotifyDNSPushTestResultRequestParser   = null)
        {

            try
            {

                NotifyDNSPushTestResultRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a NotifyDNSPushTestResult request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryInt64("requestId",
                                              "request identification",
                                              out var _testRequestIdNumber,
                                              out ErrorResponse))
                {
                    return false;
                }

                if (_testRequestIdNumber < Int32.MinValue || _testRequestIdNumber > Int32.MaxValue)
                {
                    ErrorResponse = $"Invalid request identification '{_testRequestIdNumber}'!";
                    return false;
                }

                var _testRequestId = (Int32) _testRequestIdNumber;

                if (!CBOR.ParseMandatoryText("stage",
                                             "stage",
                                             out var _stage,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!DNSPushTests.IsOneOf(_stage, [ "Subscribed", "Completed" ]))
                {
                    ErrorResponse = $"'stage' must be one of Subscribed, Completed, not '{_stage}'!";
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_stage))
                {
                    ErrorResponse = "'stage' must not be empty!";
                    return false;
                }

                CBOR.ParseOptionalText("outcome", "outcome", out var _outcome, out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                if (_outcome is not null && !DNSPushTests.IsOneOf(_outcome, [ "Received", "NoPush", "Refused", "NotSupported", "NotConnected", "Bogus" ]))
                {
                    ErrorResponse = $"'outcome' must be one of Received, NoPush, Refused, NotSupported, NotConnected, Bogus, not '{_outcome}'!";
                    return false;
                }

                CBOR.ParseOptionalText("serverId", "name server", out var _serverId, out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                if (_serverId is not null && _serverId.Length > 50)
                {
                    ErrorResponse = "'serverId' must be at most 50 characters long!";
                    return false;
                }

                CBOR.ParseOptionalText("transport", "transport", out var _transport, out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                if (_transport is not null && !DNSPushTests.IsOneOf(_transport, [ "TLS", "SSH", "OCPP" ]))
                {
                    ErrorResponse = $"'transport' must be one of TLS, SSH, OCPP, not '{_transport}'!";
                    return false;
                }

                CBOR.ParseOptionalValue("subscribedAt",
                                        "subscribed at",
                                        OCPPCBORExtensions.TryParseTimestamp,
                                        out DateTimeOffset? _subscribedAt,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalValue("receivedAt",
                                        "received at",
                                        OCPPCBORExtensions.TryParseTimestamp,
                                        out DateTimeOffset? _receivedAt,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalList<DNSAnswer>("records",
                                     "records",
                                     DNSAnswer.TryParseCBOR,
                                     out var _records,
                                     out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalText("dnssec", "DNSSEC status", out var _dNSSEC, out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                if (_dNSSEC is not null && !DNSPushTests.IsOneOf(_dNSSEC, [ "Secure", "Insecure", "Bogus", "Indeterminate" ]))
                {
                    ErrorResponse = $"'dnssec' must be one of Secure, Insecure, Bogus, Indeterminate, not '{_dNSSEC}'!";
                    return false;
                }

                CBOR.ParseOptionalText("error", "error", out var _error, out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalList<Signature>("signatures",
                                                  "cryptographic signatures",
                                                  OCPPCBORExtensions.TryParseSignature,
                                                  out var signatures,
                                                  out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("customData",
                                   "custom data",
                                   OCPPCBORExtensions.TryParseCustomData,
                                   out CustomData? customData,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;


                NotifyDNSPushTestResultRequest = new NotifyDNSPushTestResultRequest(

                           Destination,
                           _testRequestId,
                           _stage,
                           _outcome,
                           _serverId,
                           _transport,
                           _subscribedAt,
                           _receivedAt,
                           _records,
                           _dNSSEC,
                           _error,

                           null,
                           null,
                           signatures,

                           customData,

                           RequestId,
                           RequestTimestamp,
                           RequestTimeout,
                           EventTrackingId,
                           NetworkPath

                       );

                if (CustomNotifyDNSPushTestResultRequestParser is not null)
                    NotifyDNSPushTestResultRequest = CustomNotifyDNSPushTestResultRequestParser(CBOR, NotifyDNSPushTestResultRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                NotifyDNSPushTestResultRequest  = null;
                ErrorResponse = "The given CBOR representation of a NotifyDNSPushTestResult request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomNotifyDNSPushTestResultRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this NotifyDNSPushTestResult request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomNotifyDNSPushTestResultRequestSerializer">A delegate to serialize custom NotifyDNSPushTestResult requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<NotifyDNSPushTestResultRequest>? CustomNotifyDNSPushTestResultRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("requestId", CBORValue.FromInt64(TestRequestId)),
                           ("stage", CBORValue.FromText(Stage)),
                           ("outcome", OCPPCBORExtensions.Text(Outcome)),
                           ("serverId", OCPPCBORExtensions.Text(ServerId)),
                           ("transport", OCPPCBORExtensions.Text(Transport)),
                           ("subscribedAt", SubscribedAt?.ToCBOR()),
                           ("receivedAt", ReceivedAt?.ToCBOR()),
                           ("records", OCPPCBORExtensions.Array(Records, entry => entry.ToCBOR())),
                           ("dnssec", OCPPCBORExtensions.Text(DNSSEC)),
                           ("error", OCPPCBORExtensions.Text(Error)),
                           ("signatures", OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData", CustomData?.ToCBOR())
                       );

            return CustomNotifyDNSPushTestResultRequestSerializer is not null
                       ? CustomNotifyDNSPushTestResultRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        /// <summary>
        /// Compares two NotifyDNSPushTestResult requests for equality.
        /// </summary>
        public static Boolean operator == (NotifyDNSPushTestResultRequest? NotifyDNSPushTestResultRequest1,
                                           NotifyDNSPushTestResultRequest? NotifyDNSPushTestResultRequest2)

            => ReferenceEquals(NotifyDNSPushTestResultRequest1, NotifyDNSPushTestResultRequest2) ||
               (NotifyDNSPushTestResultRequest1 is not null && NotifyDNSPushTestResultRequest1.Equals(NotifyDNSPushTestResultRequest2));

        /// <summary>
        /// Compares two NotifyDNSPushTestResult requests for inequality.
        /// </summary>
        public static Boolean operator != (NotifyDNSPushTestResultRequest? NotifyDNSPushTestResultRequest1,
                                           NotifyDNSPushTestResultRequest? NotifyDNSPushTestResultRequest2)

            => !(NotifyDNSPushTestResultRequest1 == NotifyDNSPushTestResultRequest2);

        #endregion

        #region IEquatable<NotifyDNSPushTestResultRequest> Members

        /// <summary>
        /// Compares two NotifyDNSPushTestResult requests for equality.
        /// </summary>
        /// <param name="Object">A NotifyDNSPushTestResult request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is NotifyDNSPushTestResultRequest other &&
                   Equals(other);

        /// <summary>
        /// Compares two NotifyDNSPushTestResult requests for equality.
        /// </summary>
        /// <param name="NotifyDNSPushTestResultRequest">A NotifyDNSPushTestResult request to compare with.</param>
        public override Boolean Equals(NotifyDNSPushTestResultRequest? NotifyDNSPushTestResultRequest)

            => NotifyDNSPushTestResultRequest is not null &&

               Equals(TestRequestId, NotifyDNSPushTestResultRequest.TestRequestId) &&
               String.Equals(Stage, NotifyDNSPushTestResultRequest.Stage, StringComparison.Ordinal) &&
               String.Equals(Outcome, NotifyDNSPushTestResultRequest.Outcome, StringComparison.Ordinal) &&
               String.Equals(ServerId, NotifyDNSPushTestResultRequest.ServerId, StringComparison.Ordinal) &&
               String.Equals(Transport, NotifyDNSPushTestResultRequest.Transport, StringComparison.Ordinal) &&
               Equals(SubscribedAt, NotifyDNSPushTestResultRequest.SubscribedAt) &&
               Equals(ReceivedAt, NotifyDNSPushTestResultRequest.ReceivedAt) &&
               Records.SequenceEqual(NotifyDNSPushTestResultRequest.Records) &&
               String.Equals(DNSSEC, NotifyDNSPushTestResultRequest.DNSSEC, StringComparison.Ordinal) &&
               String.Equals(Error, NotifyDNSPushTestResultRequest.Error, StringComparison.Ordinal) &&

               base.GenericEquals(NotifyDNSPushTestResultRequest);

        #endregion

        #region (override) GetHashCode()

        private readonly Int32 hashCode;

        /// <summary>
        /// Return the hash code of this object.
        /// </summary>
        public override Int32 GetHashCode()
            => hashCode;

        #endregion

        #region (override) ToString()

        /// <summary>
        /// Return a text representation of this object.
        /// </summary>
        public override String ToString()

            => $"{TestRequestId}: {Stage}{(Outcome is not null ? $" {Outcome}" : "")}";

        #endregion

    }

}
