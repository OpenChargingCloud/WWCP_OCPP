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

namespace cloud.charging.open.protocols.OCPPv1_6.CP
{

    /// <summary>
    /// The NotifyConnectionTestResult request: the outcome of a test of a
    /// connection that a central system asked for with TestConnection - section 5.1 of
    /// the white paper "CSMS Migration".
    /// </summary>
    /// <remarks>
    /// Sent once, to the peer that asked, when the test is over, with the
    /// requestId of the request it answers. It is not queued: a test is cheap
    /// to repeat.
    /// </remarks>
    public class NotifyConnectionTestResultRequest : ARequest<NotifyConnectionTestResultRequest>,
                                                  IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v1.6/cp/notifyConnectionTestResultRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext      Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The requestId of the TestConnection request this is the outcome of.
        /// </summary>
        [Mandatory]
        public Int32              ConnectionTestRequestId    { get; }

        /// <summary>
        /// When the test ended.
        /// </summary>
        [Mandatory]
        public DateTimeOffset     GeneratedAt                { get; }

        /// <summary>
        /// What came of the test.
        /// </summary>
        [Mandatory]
        public ConnectionTest     Test                       { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new NotifyConnectionTestResult request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="ConnectionTestRequestId">The requestId of the request this is the outcome of.</param>
        /// <param name="GeneratedAt">When the test ended.</param>
        /// <param name="Test">What came of the test.</param>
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
        public NotifyConnectionTestResultRequest(SourceRouting            Destination,
                                              Int32                    ConnectionTestRequestId,
                                              DateTimeOffset           GeneratedAt,
                                              ConnectionTest           Test,

                                              IEnumerable<KeyPair>?    SignKeys              = null,
                                              IEnumerable<SignInfo>?   SignInfos             = null,
                                              IEnumerable<Signature>?  Signatures            = null,

                                              CustomData?              CustomData            = null,

                                              Request_Id?              RequestId             = null,
                                              DateTimeOffset?          RequestTimestamp      = null,
                                              TimeSpan?                RequestTimeout        = null,
                                              EventTracking_Id?        EventTrackingId       = null,
                                              NetworkPath?             NetworkPath           = null,
                                              SerializationFormats?    SerializationFormat   = null,
                                              CancellationToken        CancellationToken     = default)

            : base(Destination,
                   nameof(NotifyConnectionTestResultRequest)[..^7],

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

            this.ConnectionTestRequestId  = ConnectionTestRequestId;
            this.GeneratedAt           = GeneratedAt;
            this.Test                  = Test;

            unchecked
            {

                hashCode = this.ConnectionTestRequestId.GetHashCode() * 7 ^
                           this.GeneratedAt.            GetHashCode() * 5 ^
                           this.Test.                   GetHashCode() * 3 ^
                           base.                        GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "requestId":    4711,
        //     "generatedAt":  "2026-11-10T14:03:12Z",
        //     "test":         { ConnectionTestType },
        //     "customData":   { ... }
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a NotifyConnectionTestResult request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomNotifyConnectionTestResultRequestParser">A delegate to parse custom NotifyConnectionTestResult requests.</param>
        public static NotifyConnectionTestResultRequest Parse(JObject                                                       JSON,
                                                           Request_Id                                                    RequestId,
                                                           SourceRouting                                                 Destination,
                                                           NetworkPath                                                   NetworkPath,
                                                           DateTimeOffset?                                               RequestTimestamp                             = null,
                                                           TimeSpan?                                                     RequestTimeout                               = null,
                                                           EventTracking_Id?                                             EventTrackingId                              = null,
                                                           CustomJObjectParserDelegate<NotifyConnectionTestResultRequest>?  CustomNotifyConnectionTestResultRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var notifyConnectionTestResultRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomNotifyConnectionTestResultRequestParser))
            {
                return notifyConnectionTestResultRequest;
            }

            throw new ArgumentException("The given JSON representation of a NotifyConnectionTestResult request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out NotifyConnectionTestResultRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a NotifyConnectionTestResult request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="NotifyConnectionTestResultRequest">The parsed NotifyConnectionTestResult request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomNotifyConnectionTestResultRequestParser">A delegate to parse custom NotifyConnectionTestResult requests.</param>
        public static Boolean TryParse(JObject                                                       JSON,
                                       Request_Id                                                    RequestId,
                                       SourceRouting                                                 Destination,
                                       NetworkPath                                                   NetworkPath,
                                       [NotNullWhen(true)]  out NotifyConnectionTestResultRequest?      NotifyConnectionTestResultRequest,
                                       [NotNullWhen(false)] out String?                              ErrorResponse,
                                       DateTimeOffset?                                               RequestTimestamp                             = null,
                                       TimeSpan?                                                     RequestTimeout                               = null,
                                       EventTracking_Id?                                             EventTrackingId                              = null,
                                       CustomJObjectParserDelegate<NotifyConnectionTestResultRequest>?  CustomNotifyConnectionTestResultRequestParser   = null)
        {

            try
            {

                NotifyConnectionTestResultRequest = null;

                #region ConnectionTestRequestId    [mandatory]

                if (!JSON.ParseMandatory("requestId",
                                         "request identification",
                                         out Int32 connectionTestRequestId,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region GeneratedAt             [mandatory]

                if (!JSON.ParseMandatory("generatedAt",
                                         "generated at",
                                         out DateTimeOffset generatedAt,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Test                    [mandatory]

                if (!JSON.ParseMandatoryJSON("test",
                                             "outcome of the test",
                                             ConnectionTest.TryParse,
                                             out ConnectionTest? test,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Signatures              [optional, OCPP_CSE]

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

                #region CustomData              [optional]

                if (JSON.ParseOptionalJSONMayBeNull("customData",
                                                    "custom data",
                                                    WWCP.CustomData.TryParse,
                                                    out CustomData? customData,
                                                    out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                NotifyConnectionTestResultRequest = new NotifyConnectionTestResultRequest(

                                                     Destination,
                                                     connectionTestRequestId,
                                                     generatedAt,
                                                     test,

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

                if (CustomNotifyConnectionTestResultRequestParser is not null)
                    NotifyConnectionTestResultRequest = CustomNotifyConnectionTestResultRequestParser(JSON,
                                                                                                NotifyConnectionTestResultRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                NotifyConnectionTestResultRequest  = null;
                ErrorResponse                   = "The given JSON representation of a NotifyConnectionTestResult request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(IncludeJSONLDContext = false, CustomNotifyConnectionTestResultRequestSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="IncludeJSONLDContext">Whether to include the JSON-LD context or not.</param>
        /// <param name="CustomNotifyConnectionTestResultRequestSerializer">A delegate to serialize custom NotifyConnectionTestResult requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                           IncludeJSONLDContext                             = false,
                              CustomJObjectSerializerDelegate<NotifyConnectionTestResultRequest>?  CustomNotifyConnectionTestResultRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?                       CustomSignatureSerializer                        = null,
                              CustomJObjectSerializerDelegate<CustomData>?                      CustomCustomDataSerializer                       = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",      DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("requestId",     ConnectionTestRequestId),
                                 new JProperty("generatedAt",   GeneratedAt.ToISO8601()),

                                 new JProperty("test",          Test.ToJSON()),

                           Signatures.Any()
                               ? new JProperty("signatures",    new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                           CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",    CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomNotifyConnectionTestResultRequestSerializer is not null
                       ? CustomNotifyConnectionTestResultRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out NotifyConnectionTestResultRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a NotifyConnectionTestResult request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="NotifyConnectionTestResultRequest">The NotifyConnectionTestResult request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomNotifyConnectionTestResultRequestParser">A delegate to read custom NotifyConnectionTestResult requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                                  CBOR,
                                           Request_Id                                                 RequestId,
                                           SourceRouting                                              Destination,
                                           NetworkPath                                                NetworkPath,
                                           [NotNullWhen(true)]  out NotifyConnectionTestResultRequest?   NotifyConnectionTestResultRequest,
                                           [NotNullWhen(false)] out String?                           ErrorResponse,
                                           DateTimeOffset?                                            RequestTimestamp                             = null,
                                           TimeSpan?                                                  RequestTimeout                               = null,
                                           EventTracking_Id?                                          EventTrackingId                              = null,
                                           CustomCBORParserDelegate<NotifyConnectionTestResultRequest>?  CustomNotifyConnectionTestResultRequestParser   = null)
        {

            try
            {

                NotifyConnectionTestResultRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a NotifyConnectionTestResult request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryInt64("requestId",
                                              "request identification",
                                              out var requestIdNumber,
                                              out ErrorResponse))
                {
                    return false;
                }

                if (requestIdNumber < Int32.MinValue || requestIdNumber > Int32.MaxValue)
                {
                    ErrorResponse = $"Invalid request identification '{requestIdNumber}'!";
                    return false;
                }

                if (!CBOR.ParseMandatoryValue("generatedAt",
                                              "generated at",
                                              OCPPCBORExtensions.TryParseTimestamp,
                                              out DateTimeOffset generatedAt,
                                              out ErrorResponse))
                {
                    return false;
                }

                if (!CBOR.ParseMandatory("test",
                                         "outcome of the test",
                                         ConnectionTest.TryParseCBOR,
                                         out ConnectionTest? test,
                                         out ErrorResponse))
                {
                    return false;
                }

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


                NotifyConnectionTestResultRequest = new NotifyConnectionTestResultRequest(

                                                     Destination,
                                                     (Int32) requestIdNumber,
                                                     generatedAt,
                                                     test,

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

                if (CustomNotifyConnectionTestResultRequestParser is not null)
                    NotifyConnectionTestResultRequest = CustomNotifyConnectionTestResultRequestParser(CBOR,
                                                                                                NotifyConnectionTestResultRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                NotifyConnectionTestResultRequest  = null;
                ErrorResponse                   = "The given CBOR representation of a NotifyConnectionTestResult request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomNotifyConnectionTestResultRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this NotifyConnectionTestResult request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomNotifyConnectionTestResultRequestSerializer">A delegate to serialize custom NotifyConnectionTestResult requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<NotifyConnectionTestResultRequest>? CustomNotifyConnectionTestResultRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("requestId",    CBORValue.FromInt64(ConnectionTestRequestId)),
                           ("generatedAt",  GeneratedAt.ToCBOR()),
                           ("test",         Test.ToCBOR()),
                           ("signatures",   OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",   CustomData?.ToCBOR())
                       );

            return CustomNotifyConnectionTestResultRequestSerializer is not null
                       ? CustomNotifyConnectionTestResultRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (NotifyConnectionTestResultRequest1, NotifyConnectionTestResultRequest2)

        /// <summary>
        /// Compares two NotifyConnectionTestResult requests for equality.
        /// </summary>
        /// <param name="NotifyConnectionTestResultRequest1">A NotifyConnectionTestResult request.</param>
        /// <param name="NotifyConnectionTestResultRequest2">Another NotifyConnectionTestResult request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (NotifyConnectionTestResultRequest? NotifyConnectionTestResultRequest1,
                                           NotifyConnectionTestResultRequest? NotifyConnectionTestResultRequest2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(NotifyConnectionTestResultRequest1, NotifyConnectionTestResultRequest2))
                return true;

            // If one is null, but not both, return false.
            if (NotifyConnectionTestResultRequest1 is null || NotifyConnectionTestResultRequest2 is null)
                return false;

            return NotifyConnectionTestResultRequest1.Equals(NotifyConnectionTestResultRequest2);

        }

        #endregion

        #region Operator != (NotifyConnectionTestResultRequest1, NotifyConnectionTestResultRequest2)

        /// <summary>
        /// Compares two NotifyConnectionTestResult requests for inequality.
        /// </summary>
        /// <param name="NotifyConnectionTestResultRequest1">A NotifyConnectionTestResult request.</param>
        /// <param name="NotifyConnectionTestResultRequest2">Another NotifyConnectionTestResult request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (NotifyConnectionTestResultRequest? NotifyConnectionTestResultRequest1,
                                           NotifyConnectionTestResultRequest? NotifyConnectionTestResultRequest2)

            => !(NotifyConnectionTestResultRequest1 == NotifyConnectionTestResultRequest2);

        #endregion

        #endregion

        #region IEquatable<NotifyConnectionTestResultRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two NotifyConnectionTestResult requests for equality.
        /// </summary>
        /// <param name="Object">A NotifyConnectionTestResult request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is NotifyConnectionTestResultRequest notifyConnectionTestResultRequest &&
                   Equals(notifyConnectionTestResultRequest);

        #endregion

        #region Equals(NotifyConnectionTestResultRequest)

        /// <summary>
        /// Compares two NotifyConnectionTestResult requests for equality.
        /// </summary>
        /// <param name="NotifyConnectionTestResultRequest">A NotifyConnectionTestResult request to compare with.</param>
        public override Boolean Equals(NotifyConnectionTestResultRequest? NotifyConnectionTestResultRequest)

            => NotifyConnectionTestResultRequest is not null &&

               ConnectionTestRequestId.Equals(NotifyConnectionTestResultRequest.ConnectionTestRequestId) &&
               GeneratedAt.         Equals(NotifyConnectionTestResultRequest.GeneratedAt)          &&

               Test.                   Equals(NotifyConnectionTestResultRequest.Test)                    &&

               base.GenericEquals(NotifyConnectionTestResultRequest);

        #endregion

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

            => $"Id: {ConnectionTestRequestId}: {Test}";

        #endregion

    }

}
