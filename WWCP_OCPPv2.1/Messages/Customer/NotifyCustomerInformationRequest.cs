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
    /// The NotifyCustomerInformation request.
    /// </summary>
    public class NotifyCustomerInformationRequest : ARequest<NotifyCustomerInformationRequest>,
                                                    IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/cs/notifyCustomerInformationRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext   Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The unique identification of the NotifyCustomerInformation request.
        /// </summary>
        [Mandatory]
        public Int64           NotifyCustomerInformationRequestId    { get; }

        /// <summary>
        /// The requested data or a part of the requested data.
        /// No format specified in which the data is returned.
        /// </summary>
        [Mandatory]
        public String          Data                                  { get; }

        /// <summary>
        /// The sequence number of this message.
        /// First message starts at 0.
        /// </summary>
        [Mandatory]
        public UInt32          SequenceNumber                        { get; }

        /// <summary>
        /// The timestamp of the moment this message was generated at the charging station.
        /// </summary>
        [Mandatory]
        public DateTimeOffset  GeneratedAt                           { get; }

        /// <summary>
        /// The optional "to be continued" indicator whether another part of the monitoring
        /// data follows in an upcoming NotifyCustomerInformationRequest message.
        /// Default value when omitted is false.
        /// </summary>
        [Optional]
        public Boolean?        ToBeContinued                         { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a NotifyCustomerInformation request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NotifyCustomerInformationRequestId">The unique identification of the NotifyCustomerInformation request.</param>
        /// <param name="Data">The requested data or a part of the requested data. No format specified in which the data is returned.</param>
        /// <param name="SequenceNumber">The sequence number of this message. First message starts at 0.</param>
        /// <param name="GeneratedAt">The timestamp of the moment this message was generated at the charging station.</param>
        /// <param name="ToBeContinued">The optional "to be continued" indicator whether another part of the monitoring data follows in an upcoming NotifyCustomerInformationRequest message. Default value when omitted is false.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">The timeout of this request.</param>
        /// <param name="EventTrackingId">An event tracking identification for correlating this request with other events.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public NotifyCustomerInformationRequest(SourceRouting            Destination,
                                                Int64                    NotifyCustomerInformationRequestId,
                                                String                   Data,
                                                UInt32                   SequenceNumber,
                                                DateTimeOffset           GeneratedAt,
                                                Boolean?                 ToBeContinued         = null,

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
                   nameof(NotifyCustomerInformationRequest)[..^7],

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

            this.NotifyCustomerInformationRequestId  = NotifyCustomerInformationRequestId;
            this.Data                                = Data;
            this.SequenceNumber                      = SequenceNumber;
            this.GeneratedAt                         = GeneratedAt;
            this.ToBeContinued                       = ToBeContinued;


            unchecked
            {

                hashCode = this.NotifyCustomerInformationRequestId.GetHashCode()       * 13 ^
                           this.Data.                              GetHashCode()       * 11 ^
                           this.SequenceNumber.                    GetHashCode()       *  7 ^
                           this.GeneratedAt.                       GetHashCode()       *  5 ^
                          (this.ToBeContinued?.                    GetHashCode() ?? 0) *  3 ^
                           base.                                   GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "$schema": "http://json-schema.org/draft-06/schema#",
        //     "$id": "urn:OCPP:Cp:2:2025:1:NotifyCustomerInformationRequest",
        //     "comment": "OCPP 2.1 Edition 1 (c) OCA, Creative Commons Attribution-NoDerivatives 4.0 International Public License",
        //     "definitions": {
        //         "CustomDataType": {
        //             "description": "This class does not get 'AdditionalProperties = false' in the schema generation, so it can be extended with arbitrary JSON properties to allow adding custom data.",
        //             "javaType": "CustomData",
        //             "type": "object",
        //             "properties": {
        //                 "vendorId": {
        //                     "type": "string",
        //                     "maxLength": 255
        //                 }
        //             },
        //             "required": [
        //                 "vendorId"
        //             ]
        //         }
        //     },
        //     "type": "object",
        //     "additionalProperties": false,
        //     "properties": {
        //         "data": {
        //             "description": "(Part of) the requested data. No format specified in which the data is returned. Should be human readable.",
        //             "type": "string",
        //             "maxLength": 512
        //         },
        //         "tbc": {
        //             "description": "\u201cto be continued\u201d indicator. Indicates whether another part of the monitoringData follows in an upcoming notifyMonitoringReportRequest message. Default value when omitted is false.",
        //             "type": "boolean",
        //             "default": false
        //         },
        //         "seqNo": {
        //             "description": "Sequence number of this message. First message starts at 0.",
        //             "type": "integer",
        //             "minimum": 0.0
        //         },
        //         "generatedAt": {
        //             "description": " Timestamp of the moment this message was generated at the Charging Station.",
        //             "type": "string",
        //             "format": "date-time"
        //         },
        //         "requestId": {
        //             "description": "The Id of the request.",
        //             "type": "integer",
        //             "minimum": 0.0
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "data",
        //         "seqNo",
        //         "generatedAt",
        //         "requestId"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a NotifyCustomerInformation request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomNotifyCustomerInformationRequestParser">A delegate to parse custom NotifyCustomerInformation requests.</param>
        public static NotifyCustomerInformationRequest Parse(JObject                                                         JSON,
                                                             Request_Id                                                      RequestId,
                                                             SourceRouting                                                   Destination,
                                                             NetworkPath                                                     NetworkPath,
                                                             DateTimeOffset?                                                 RequestTimestamp                               = null,
                                                             TimeSpan?                                                       RequestTimeout                                 = null,
                                                             EventTracking_Id?                                               EventTrackingId                                = null,
                                                             CustomJObjectParserDelegate<NotifyCustomerInformationRequest>?  CustomNotifyCustomerInformationRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var notifyCustomerInformationRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomNotifyCustomerInformationRequestParser))
            {
                return notifyCustomerInformationRequest;
            }

            throw new ArgumentException("The given JSON representation of a NotifyCustomerInformation request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out NotifyCustomerInformationRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a NotifyCustomerInformation request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="NotifyCustomerInformationRequest">The parsed NotifyCustomerInformation request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomNotifyCustomerInformationRequestParser">A delegate to parse custom NotifyCustomerInformation requests.</param>
        public static Boolean TryParse(JObject                                                         JSON,
                                       Request_Id                                                      RequestId,
                                       SourceRouting                                                   Destination,
                                       NetworkPath                                                     NetworkPath,
                                       [NotNullWhen(true)]  out NotifyCustomerInformationRequest?      NotifyCustomerInformationRequest,
                                       [NotNullWhen(false)] out String?                                ErrorResponse,
                                       DateTimeOffset?                                                 RequestTimestamp                               = null,
                                       TimeSpan?                                                       RequestTimeout                                 = null,
                                       EventTracking_Id?                                               EventTrackingId                                = null,
                                       CustomJObjectParserDelegate<NotifyCustomerInformationRequest>?  CustomNotifyCustomerInformationRequestParser   = null)
        {

            try
            {

                NotifyCustomerInformationRequest = null;

                #region NotifyCustomerInformationRequestId    [mandatory]

                if (!JSON.ParseMandatory("requestId",
                                         "NotifyCustomerInformation request identification",
                                         out Int32 NotifyCustomerInformationRequestId,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Data                                  [mandatory]

                if (!JSON.ParseMandatoryText("data",
                                             "customer data",
                                             out String? Data,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region SequenceNumber                        [mandatory]

                if (!JSON.ParseMandatory("seqNo",
                                         "sequence number",
                                         out UInt32 SequenceNumber,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region GeneratedAt                           [mandatory]

                if (!JSON.ParseMandatory("generatedAt",
                                         "generated at",
                                         out DateTime GeneratedAt,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region ToBeContinued                         [optional]

                if (JSON.ParseOptional("tbc",
                                       "to be continued",
                                       out Boolean? ToBeContinued,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Signatures                            [optional, OCPP_CSE]

                if (JSON.ParseOptionalHashSet("signatures",
                                              "cryptographic signatures",
                                              Signature.TryParse,
                                              out HashSet<Signature> Signatures,
                                              out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region CustomData                            [optional]

                if (JSON.ParseOptionalJSON("customData",
                                           "custom data",
                                           WWCP.CustomData.TryParse,
                                           out CustomData? CustomData,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                NotifyCustomerInformationRequest = new NotifyCustomerInformationRequest(

                                                       Destination,
                                                       NotifyCustomerInformationRequestId,
                                                       Data,
                                                       SequenceNumber,
                                                       GeneratedAt,
                                                       ToBeContinued,

                                                       null,
                                                       null,
                                                       Signatures,

                                                       CustomData,

                                                       RequestId,
                                                       RequestTimestamp,
                                                       RequestTimeout,
                                                       EventTrackingId,
                                                       NetworkPath

                                                   );

                if (CustomNotifyCustomerInformationRequestParser is not null)
                    NotifyCustomerInformationRequest = CustomNotifyCustomerInformationRequestParser(JSON,
                                                                                                    NotifyCustomerInformationRequest);

                return true;

            }
            catch (Exception e)
            {
                NotifyCustomerInformationRequest  = null;
                ErrorResponse                     = "The given JSON representation of a NotifyCustomerInformation request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomNotifyCustomerInformationRequestSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomNotifyCustomerInformationRequestSerializer">A delegate to serialize custom NotifyCustomerInformation requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                             IncludeJSONLDContext                               = false,
                              CustomJObjectSerializerDelegate<NotifyCustomerInformationRequest>?  CustomNotifyCustomerInformationRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?                         CustomSignatureSerializer                          = null,
                              CustomJObjectSerializerDelegate<CustomData>?                        CustomCustomDataSerializer                         = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",      DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("requestId",     NotifyCustomerInformationRequestId),
                                 new JProperty("data",          Data),
                                 new JProperty("seqNo",         SequenceNumber),
                                 new JProperty("generatedAt",   GeneratedAt.         ToISO8601()),

                           ToBeContinued.HasValue
                               ? new JProperty("tbc",           ToBeContinued)
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",    new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                           CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",    CustomData.          ToJSON(CustomCustomDataSerializer))
                               : null);

            return CustomNotifyCustomerInformationRequestSerializer is not null
                       ? CustomNotifyCustomerInformationRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out NotifyCustomerInformationRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a NotifyCustomerInformation request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="NotifyCustomerInformationRequest">The NotifyCustomerInformation request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomNotifyCustomerInformationRequestParser">A delegate to read custom NotifyCustomerInformation requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                                    CBOR,
                                           Request_Id                                                   RequestId,
                                           SourceRouting                                                Destination,
                                           NetworkPath                                                  NetworkPath,
                                           [NotNullWhen(true)]  out NotifyCustomerInformationRequest?   NotifyCustomerInformationRequest,
                                           [NotNullWhen(false)] out String?                             ErrorResponse,
                                           DateTimeOffset?                                              RequestTimestamp                               = null,
                                           TimeSpan?                                                    RequestTimeout                                 = null,
                                           EventTracking_Id?                                            EventTrackingId                                = null,
                                           CustomCBORParserDelegate<NotifyCustomerInformationRequest>?  CustomNotifyCustomerInformationRequestParser   = null)
        {

            try
            {

                NotifyCustomerInformationRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a NotifyCustomerInformation request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryInt64("requestId",
                                               "NotifyCustomerInformation request identification",
                                               out var NotifyCustomerInformationRequestIdNumber,
                                               out ErrorResponse))
                {
                    return false;
                }

                if (NotifyCustomerInformationRequestIdNumber < Int32.MinValue || NotifyCustomerInformationRequestIdNumber > Int32.MaxValue)
                {
                    ErrorResponse = $"Invalid NotifyCustomerInformation request identification '{NotifyCustomerInformationRequestIdNumber}'!";
                    return false;
                }

                var NotifyCustomerInformationRequestId = (Int32) NotifyCustomerInformationRequestIdNumber;

                if (!CBOR.ParseMandatoryText("data",
                                       "customer data",
                                       out var Data,
                                       out ErrorResponse))
                {
                    return false;
                }

                if (!CBOR.ParseMandatoryUInt64("seqNo",
                                               "sequence number",
                                               out var SequenceNumberNumber,
                                               out ErrorResponse))
                {
                    return false;
                }

                if (SequenceNumberNumber < UInt32.MinValue || SequenceNumberNumber > UInt32.MaxValue)
                {
                    ErrorResponse = $"Invalid sequence number '{SequenceNumberNumber}'!";
                    return false;
                }

                var SequenceNumber = (UInt32) SequenceNumberNumber;

                if (!CBOR.ParseMandatoryValue("generatedAt",
                                              "generated at",
                                              OCPPCBORExtensions.TryParseTimestamp,
                                              out DateTimeOffset GeneratedAt,
                                              out ErrorResponse))
                {
                    return false;
                }

                CBOR.ParseOptionalBoolean("tbc",
                                       "to be continued",
                                       out var ToBeContinued,
                                       out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalList<Signature>("signatures",
                                               "cryptographic signatures",
                                               OCPPCBORExtensions.TryParseSignature,
                                               out var Signatures,
                                               out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("customData",
                                   "custom data",
                                   OCPPCBORExtensions.TryParseCustomData,
                                   out CustomData? CustomData,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;


                NotifyCustomerInformationRequest = new NotifyCustomerInformationRequest(

                                                       Destination,
                                                       NotifyCustomerInformationRequestId,
                                                       Data,
                                                       SequenceNumber,
                                                       GeneratedAt,
                                                       ToBeContinued,

                                                       null,
                                                       null,
                                                       Signatures,

                                                       CustomData,

                                                       RequestId,
                                                       RequestTimestamp,
                                                       RequestTimeout,
                                                       EventTrackingId,
                                                       NetworkPath

                                                   );

                if (CustomNotifyCustomerInformationRequestParser is not null)
                    NotifyCustomerInformationRequest = CustomNotifyCustomerInformationRequestParser(CBOR,
                                                                                                   NotifyCustomerInformationRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                NotifyCustomerInformationRequest = null;
                ErrorResponse = "The given CBOR representation of a NotifyCustomerInformation request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomNotifyCustomerInformationRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this NotifyCustomerInformation request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomNotifyCustomerInformationRequestSerializer">A delegate to serialize custom NotifyCustomerInformation requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<NotifyCustomerInformationRequest>? CustomNotifyCustomerInformationRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("requestId",                 CBORValue.FromInt64(NotifyCustomerInformationRequestId)),
                           ("data",                      CBORValue.FromText(Data)),
                           ("seqNo",                     CBORValue.FromUInt64(SequenceNumber)),
                           ("generatedAt",               GeneratedAt.ToCBOR()),
                           ("tbc",                       OCPPCBORExtensions.Flag(ToBeContinued)),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomNotifyCustomerInformationRequestSerializer is not null
                       ? CustomNotifyCustomerInformationRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (NotifyCustomerInformationRequest1, NotifyCustomerInformationRequest2)

        /// <summary>
        /// Compares two NotifyCustomerInformation requests for equality.
        /// </summary>
        /// <param name="NotifyCustomerInformationRequest1">A NotifyCustomerInformation request.</param>
        /// <param name="NotifyCustomerInformationRequest2">Another NotifyCustomerInformation request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (NotifyCustomerInformationRequest? NotifyCustomerInformationRequest1,
                                           NotifyCustomerInformationRequest? NotifyCustomerInformationRequest2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(NotifyCustomerInformationRequest1, NotifyCustomerInformationRequest2))
                return true;

            // If one is null, but not both, return false.
            if (NotifyCustomerInformationRequest1 is null || NotifyCustomerInformationRequest2 is null)
                return false;

            return NotifyCustomerInformationRequest1.Equals(NotifyCustomerInformationRequest2);

        }

        #endregion

        #region Operator != (NotifyCustomerInformationRequest1, NotifyCustomerInformationRequest2)

        /// <summary>
        /// Compares two NotifyCustomerInformation requests for inequality.
        /// </summary>
        /// <param name="NotifyCustomerInformationRequest1">A NotifyCustomerInformation request.</param>
        /// <param name="NotifyCustomerInformationRequest2">Another NotifyCustomerInformation request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (NotifyCustomerInformationRequest? NotifyCustomerInformationRequest1,
                                           NotifyCustomerInformationRequest? NotifyCustomerInformationRequest2)

            => !(NotifyCustomerInformationRequest1 == NotifyCustomerInformationRequest2);

        #endregion

        #endregion

        #region IEquatable<NotifyCustomerInformationRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two NotifyCustomerInformation requests for equality.
        /// </summary>
        /// <param name="Object">A NotifyCustomerInformation request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is NotifyCustomerInformationRequest notifyCustomerInformationRequest &&
                   Equals(notifyCustomerInformationRequest);

        #endregion

        #region Equals(NotifyCustomerInformationRequest)

        /// <summary>
        /// Compares two NotifyCustomerInformation requests for equality.
        /// </summary>
        /// <param name="NotifyCustomerInformationRequest">A NotifyCustomerInformation request to compare with.</param>
        public override Boolean Equals(NotifyCustomerInformationRequest? NotifyCustomerInformationRequest)

            => NotifyCustomerInformationRequest is not null &&

               NotifyCustomerInformationRequestId.Equals(NotifyCustomerInformationRequest.NotifyCustomerInformationRequestId) &&
               Data.                              Equals(NotifyCustomerInformationRequest.Data)                               &&
               SequenceNumber.                    Equals(NotifyCustomerInformationRequest.SequenceNumber)                     &&
               GeneratedAt.                       Equals(NotifyCustomerInformationRequest.GeneratedAt)                        &&

            ((!ToBeContinued.HasValue && !NotifyCustomerInformationRequest.ToBeContinued.HasValue) ||
               ToBeContinued.HasValue &&  NotifyCustomerInformationRequest.ToBeContinued.HasValue && ToBeContinued.Value.Equals(NotifyCustomerInformationRequest.ToBeContinued.Value)) &&

               base.GenericEquals(NotifyCustomerInformationRequest);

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

            => String.Concat(

                   NotifyCustomerInformationRequestId, ", ",
                   Data.SubstringMax(20),              ", ",
                   SequenceNumber,
                   ToBeContinued.HasValue == true
                       ? ", to be continued, "
                       : ", ",
                   GeneratedAt.ToISO8601()

               );

        #endregion

    }

}
