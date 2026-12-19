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
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The RequestStopTransaction response.
    /// </summary>
    public class RequestStopTransactionResponse : AResponse<RequestStopTransactionRequest,
                                                            RequestStopTransactionResponse>,
                                                  IResponse<Result>
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/cs/requestStopTransactionResponse");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext           Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The status indicating whether the charging station accepts the request to stop the charging transaction.
        /// </summary>
        [Mandatory]
        public RequestStartStopStatus  Status        { get; }

        /// <summary>
        /// Optional detailed status information.
        /// </summary>
        [Optional]
        public StatusInfo?             StatusInfo    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new RequestStopTransaction response.
        /// </summary>
        /// <param name="Request">The RequestStopTransaction request leading to this response.</param>
        /// <param name="Status">The status indicating whether the charging station accepts the request to stop the charging transaction.</param>
        /// <param name="StatusInfo">Optional detailed status information.</param>
        /// 
        /// <param name="Result">The machine-readable result code.</param>
        /// <param name="ResponseTimestamp">The timestamp of the response message.</param>
        /// 
        /// <param name="Destination">The destination identification of the message within the overlay network.</param>
        /// <param name="NetworkPath">The networking path of the message through the overlay network.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to be used for signing this message.</param>
        /// <param name="SignInfos">An optional enumeration of information to be used for signing this message.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures of this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        public RequestStopTransactionResponse(RequestStopTransactionRequest  Request,
                                              RequestStartStopStatus         Status,
                                              StatusInfo?                    StatusInfo            = null,

                                              Result?                        Result                = null,
                                              DateTimeOffset?                ResponseTimestamp     = null,

                                              SourceRouting?                 Destination           = null,
                                              NetworkPath?                   NetworkPath           = null,

                                              IEnumerable<KeyPair>?          SignKeys              = null,
                                              IEnumerable<SignInfo>?         SignInfos             = null,
                                              IEnumerable<Signature>?        Signatures            = null,

                                              CustomData?                    CustomData            = null,

                                              SerializationFormats?          SerializationFormat   = null,
                                              CancellationToken              CancellationToken     = default)

            : base(Request,
                   Result ?? Result.OK(),
                   ResponseTimestamp,

                   Destination,
                   NetworkPath,

                   SignKeys,
                   SignInfos,
                   Signatures,

                   CustomData,

                   SerializationFormat ?? SerializationFormats.JSON,
                   CancellationToken)

        {

            this.Status      = Status;
            this.StatusInfo  = StatusInfo;

            unchecked
            {

                hashCode = this.Status.     GetHashCode()       * 5 ^
                          (this.StatusInfo?.GetHashCode() ?? 0) * 3 ^
                           base.            GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "$schema": "http://json-schema.org/draft-06/schema#",
        //     "$id": "urn:OCPP:Cp:2:2025:1:RequestStopTransactionResponse",
        //     "comment": "OCPP 2.1 Edition 1 (c) OCA, Creative Commons Attribution-NoDerivatives 4.0 International Public License",
        //     "definitions": {
        //         "RequestStartStopStatusEnumType": {
        //             "description": "Status indicating whether Charging Station accepts the request to stop a transaction.",
        //             "javaType": "RequestStartStopStatusEnum",
        //             "type": "string",
        //             "additionalProperties": false,
        //             "enum": [
        //                 "Accepted",
        //                 "Rejected"
        //             ]
        //         },
        //         "StatusInfoType": {
        //             "description": "Element providing more information about the status.",
        //             "javaType": "StatusInfo",
        //             "type": "object",
        //             "additionalProperties": false,
        //             "properties": {
        //                 "reasonCode": {
        //                     "description": "A predefined code for the reason why the status is returned in this response. The string is case-insensitive.",
        //                     "type": "string",
        //                     "maxLength": 20
        //                 },
        //                 "additionalInfo": {
        //                     "description": "Additional text to provide detailed information.",
        //                     "type": "string",
        //                     "maxLength": 1024
        //                 },
        //                 "customData": {
        //                     "$ref": "#/definitions/CustomDataType"
        //                 }
        //             },
        //             "required": [
        //                 "reasonCode"
        //             ]
        //         },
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
        //         "status": {
        //             "$ref": "#/definitions/RequestStartStopStatusEnumType"
        //         },
        //         "statusInfo": {
        //             "$ref": "#/definitions/StatusInfoType"
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "status"
        //     ]
        // }

        #endregion

        #region (static) Parse   (Request, JSON, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a RequestStopTransaction response.
        /// </summary>
        /// <param name="Request">The RequestStopTransaction request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="CustomRequestStopTransactionResponseParser">A delegate to parse custom RequestStopTransaction responses.</param>
        public static RequestStopTransactionResponse Parse(RequestStopTransactionRequest                                 Request,
                                                           JObject                                                       JSON,
                                                           SourceRouting                                                 Destination,
                                                           NetworkPath                                                   NetworkPath,
                                                           DateTimeOffset?                                               ResponseTimestamp                            = null,
                                                           CustomJObjectParserDelegate<RequestStopTransactionResponse>?  CustomRequestStopTransactionResponseParser   = null,
                                                           CustomJObjectParserDelegate<StatusInfo>?                      CustomStatusInfoParser                       = null,
                                                           CustomJObjectParserDelegate<Signature>?                       CustomSignatureParser                        = null,
                                                           CustomJObjectParserDelegate<CustomData>?                      CustomCustomDataParser                       = null)
        {

            if (TryParse(Request,
                         JSON,
                         Destination,
                         NetworkPath,
                         out var requestStopTransactionResponse,
                         out var errorResponse,
                         ResponseTimestamp,
                         CustomRequestStopTransactionResponseParser,
                         CustomStatusInfoParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
            {
                return requestStopTransactionResponse;
            }

            throw new ArgumentException("The given JSON representation of a RequestStopTransaction response is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(Request, JSON, Destination, NetworkPath, out RequestStopTransactionResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a RequestStopTransaction response.
        /// </summary>
        /// <param name="Request">The RequestStopTransaction request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestStopTransactionResponse">The parsed RequestStopTransaction response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomRequestStopTransactionResponseParser">A delegate to parse custom RequestStopTransaction responses.</param>
        public static Boolean TryParse(RequestStopTransactionRequest                                 Request,
                                       JObject                                                       JSON,
                                       SourceRouting                                                 Destination,
                                       NetworkPath                                                   NetworkPath,
                                       [NotNullWhen(true)]  out RequestStopTransactionResponse?      RequestStopTransactionResponse,
                                       [NotNullWhen(false)] out String?                              ErrorResponse,
                                       DateTimeOffset?                                               ResponseTimestamp                            = null,
                                       CustomJObjectParserDelegate<RequestStopTransactionResponse>?  CustomRequestStopTransactionResponseParser   = null,
                                       CustomJObjectParserDelegate<StatusInfo>?                      CustomStatusInfoParser                       = null,
                                       CustomJObjectParserDelegate<Signature>?                       CustomSignatureParser                        = null,
                                       CustomJObjectParserDelegate<CustomData>?                      CustomCustomDataParser                       = null)
        {

            try
            {

                RequestStopTransactionResponse = null;

                #region RequestStartStopStatus    [mandatory]

                if (!JSON.ParseMandatory("status",
                                         "request start stop status",
                                         OCPPv2_1.RequestStartStopStatus.TryParse,
                                         out RequestStartStopStatus RequestStartStopStatus,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region StatusInfo                [optional]

                if (JSON.ParseOptionalJSON("statusInfo",
                                           "detailed status info",
                                           OCPPv2_1.StatusInfo.TryParse,
                                           out StatusInfo? StatusInfo,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Signatures                [optional, OCPP_CSE]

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

                #region CustomData                [optional]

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


                RequestStopTransactionResponse = new RequestStopTransactionResponse(

                                                     Request,
                                                     RequestStartStopStatus,
                                                     StatusInfo,

                                                     null,
                                                     ResponseTimestamp,

                                                     Destination,
                                                     NetworkPath,

                                                     null,
                                                     null,
                                                     Signatures,

                                                     CustomData

                                                 );

                if (CustomRequestStopTransactionResponseParser is not null)
                    RequestStopTransactionResponse = CustomRequestStopTransactionResponseParser(JSON,
                                                                                                RequestStopTransactionResponse);

                return true;

            }
            catch (Exception e)
            {
                RequestStopTransactionResponse  = null;
                ErrorResponse                   = "The given JSON representation of a RequestStopTransaction response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomRequestStopTransactionResponseSerializer = null, CustomStatusInfoSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomRequestStopTransactionResponseSerializer">A delegate to serialize custom RequestStopTransaction responses.</param>
        /// <param name="CustomStatusInfoSerializer">A delegate to serialize a custom status infos.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                           IncludeJSONLDContext                             = false,
                              CustomJObjectSerializerDelegate<RequestStopTransactionResponse>?  CustomRequestStopTransactionResponseSerializer   = null,
                              CustomJObjectSerializerDelegate<StatusInfo>?                      CustomStatusInfoSerializer                       = null,
                              CustomJObjectSerializerDelegate<Signature>?                       CustomSignatureSerializer                        = null,
                              CustomJObjectSerializerDelegate<CustomData>?                      CustomCustomDataSerializer                       = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",     DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("status",       Status.              ToString()),

                           StatusInfo is not null
                               ? new JProperty("statusInfo",   StatusInfo.          ToJSON(CustomStatusInfoSerializer,
                                                                                           CustomCustomDataSerializer))
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.          ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomRequestStopTransactionResponseSerializer is not null
                       ? CustomRequestStopTransactionResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ..., out RequestStopTransactionResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a RequestStopTransaction response - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="RequestStopTransactionResponse">The RequestStopTransaction response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomRequestStopTransactionResponseParser">A delegate to read custom RequestStopTransaction responses.</param>
        public static Boolean TryParseCBOR(RequestStopTransactionRequest                              Request,
                                           CBORValue                                                  CBOR,
                                           SourceRouting                                              Destination,
                                           NetworkPath                                                NetworkPath,
                                           [NotNullWhen(true)]  out RequestStopTransactionResponse?   RequestStopTransactionResponse,
                                           [NotNullWhen(false)] out String?                           ErrorResponse,
                                           DateTimeOffset?                                            ResponseTimestamp                            = null,
                                           CustomCBORParserDelegate<RequestStopTransactionResponse>?  CustomRequestStopTransactionResponseParser   = null)
        {

            try
            {

                RequestStopTransactionResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a RequestStopTransaction response is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("status",
                                             "request start stop status",
                                             out var RequestStartStopStatusText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!global::cloud.charging.open.protocols.OCPPv2_1.RequestStartStopStatus.TryParse(RequestStartStopStatusText, out var RequestStartStopStatus))
                {
                    ErrorResponse = $"Invalid request start stop status '{RequestStartStopStatusText}'!";
                    return false;
                }

                CBOR.ParseOptional("statusInfo",
                                   "detailed status info",
                                   OCPPv2_1.StatusInfo.TryParseCBOR,
                                   out StatusInfo? StatusInfo,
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


                RequestStopTransactionResponse = new RequestStopTransactionResponse(

                                                     Request,
                                                     RequestStartStopStatus,
                                                     StatusInfo,

                                                     null,
                                                     ResponseTimestamp,

                                                     Destination,
                                                     NetworkPath,

                                                     null,
                                                     null,
                                                     Signatures,

                                                     CustomData

                                                 );

                if (CustomRequestStopTransactionResponseParser is not null)
                    RequestStopTransactionResponse = CustomRequestStopTransactionResponseParser(CBOR,
                                                                                               RequestStopTransactionResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                RequestStopTransactionResponse = null;
                ErrorResponse = "The given CBOR representation of a RequestStopTransaction response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomRequestStopTransactionResponseSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this RequestStopTransaction response: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomRequestStopTransactionResponseSerializer">A delegate to serialize custom RequestStopTransaction responses.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<RequestStopTransactionResponse>? CustomRequestStopTransactionResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("status",                    CBORValue.FromText(Status.ToString())),
                           ("statusInfo",                StatusInfo?.ToCBOR()),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomRequestStopTransactionResponseSerializer is not null
                       ? CustomRequestStopTransactionResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Static methods

        /// <summary>
        /// The RequestStopTransaction failed because of a request error.
        /// </summary>
        /// <param name="Request">The RequestStopTransaction request.</param>
        public static RequestStopTransactionResponse RequestError(RequestStopTransactionRequest  Request,
                                                                  EventTracking_Id               EventTrackingId,
                                                                  ResultCode                     ErrorCode,
                                                                  String?                        ErrorDescription    = null,
                                                                  JObject?                       ErrorDetails        = null,
                                                                  DateTimeOffset?                ResponseTimestamp   = null,

                                                                  SourceRouting?                 Destination         = null,
                                                                  NetworkPath?                   NetworkPath         = null,

                                                                  IEnumerable<KeyPair>?          SignKeys            = null,
                                                                  IEnumerable<SignInfo>?         SignInfos           = null,
                                                                  IEnumerable<Signature>?        Signatures          = null,

                                                                  CustomData?                    CustomData          = null)

            => new (

                   Request,
                   RequestStartStopStatus.Rejected,
                   null,
                   Result.FromErrorResponse(
                       ErrorCode,
                       ErrorDescription,
                       ErrorDetails
                   ),
                   ResponseTimestamp,

                   Destination,
                   NetworkPath,

                   SignKeys,
                   SignInfos,
                   Signatures,

                   CustomData

               );


        /// <summary>
        /// The RequestStopTransaction failed.
        /// </summary>
        /// <param name="Request">The RequestStopTransaction request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static RequestStopTransactionResponse FormationViolation(RequestStopTransactionRequest  Request,
                                                                        String                              ErrorDescription)

            => new (Request,
                    RequestStartStopStatus.Rejected,
                    Result:  Result.FormationViolation(
                                 $"Invalid data format: {ErrorDescription}"
                             ));


        /// <summary>
        /// The RequestStopTransaction failed.
        /// </summary>
        /// <param name="Request">The RequestStopTransaction request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static RequestStopTransactionResponse SignatureError(RequestStopTransactionRequest  Request,
                                                                    String                              ErrorDescription)

            => new (Request,
                    RequestStartStopStatus.Rejected,
                    Result:  Result.SignatureError(
                                 $"Invalid signature(s): {ErrorDescription}"
                             ));


        /// <summary>
        /// The RequestStopTransaction failed.
        /// </summary>
        /// <param name="Request">The RequestStopTransaction request.</param>
        /// <param name="Description">An optional error description.</param>
        public static RequestStopTransactionResponse Failed(RequestStopTransactionRequest  Request,
                                                            String?                             Description   = null)

            => new (Request,
                    RequestStartStopStatus.Rejected,
                    Result:  Result.Server(Description));


        /// <summary>
        /// The RequestStopTransaction failed because of an exception.
        /// </summary>
        /// <param name="Request">The RequestStopTransaction request.</param>
        /// <param name="Exception">The exception.</param>
        public static RequestStopTransactionResponse ExceptionOccurred(RequestStopTransactionRequest  Request,
                                                                      Exception                           Exception)

            => new (Request,
                    RequestStartStopStatus.Rejected,
                    Result:  Result.FromException(Exception));

        #endregion


        #region Operator overloading

        #region Operator == (RequestStopTransactionResponse1, RequestStopTransactionResponse2)

        /// <summary>
        /// Compares two RequestStopTransaction responses for equality.
        /// </summary>
        /// <param name="RequestStopTransactionResponse1">A RequestStopTransaction response.</param>
        /// <param name="RequestStopTransactionResponse2">Another RequestStopTransaction response.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (RequestStopTransactionResponse? RequestStopTransactionResponse1,
                                           RequestStopTransactionResponse? RequestStopTransactionResponse2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(RequestStopTransactionResponse1, RequestStopTransactionResponse2))
                return true;

            // If one is null, but not both, return false.
            if (RequestStopTransactionResponse1 is null || RequestStopTransactionResponse2 is null)
                return false;

            return RequestStopTransactionResponse1.Equals(RequestStopTransactionResponse2);

        }

        #endregion

        #region Operator != (RequestStopTransactionResponse1, RequestStopTransactionResponse2)

        /// <summary>
        /// Compares two RequestStopTransaction responses for inequality.
        /// </summary>
        /// <param name="RequestStopTransactionResponse1">A RequestStopTransaction response.</param>
        /// <param name="RequestStopTransactionResponse2">Another RequestStopTransaction response.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (RequestStopTransactionResponse? RequestStopTransactionResponse1,
                                           RequestStopTransactionResponse? RequestStopTransactionResponse2)

            => !(RequestStopTransactionResponse1 == RequestStopTransactionResponse2);

        #endregion

        #endregion

        #region IEquatable<RequestStopTransactionResponse> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two RequestStopTransaction responses for equality.
        /// </summary>
        /// <param name="Object">A RequestStopTransaction response to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is RequestStopTransactionResponse requestStopTransactionResponse &&
                   Equals(requestStopTransactionResponse);

        #endregion

        #region Equals(RequestStopTransactionResponse)

        /// <summary>
        /// Compares two RequestStopTransaction responses for equality.
        /// </summary>
        /// <param name="RequestStopTransactionResponse">A RequestStopTransaction response to compare with.</param>
        public override Boolean Equals(RequestStopTransactionResponse? RequestStopTransactionResponse)

            => RequestStopTransactionResponse is not null &&

               Status.     Equals(RequestStopTransactionResponse.Status) &&

             ((StatusInfo is     null && RequestStopTransactionResponse.StatusInfo is     null) ||
               StatusInfo is not null && RequestStopTransactionResponse.StatusInfo is not null && StatusInfo.Equals(RequestStopTransactionResponse.StatusInfo)) &&

               base.GenericEquals(RequestStopTransactionResponse);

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

            => Status.ToString();

        #endregion

    }

}
