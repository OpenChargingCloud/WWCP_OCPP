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
    /// The GetLog response.
    /// </summary>
    public class GetLogResponse : AResponse<GetLogRequest,
                                            GetLogResponse>,
                                  IResponse<Result>
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/cs/getLogResponse");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext  Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The success or failure of the GetLog command.
        /// </summary>
        [Mandatory]
        public LogStatus      Status        { get; }

        /// <summary>
        /// The name of the log file that will be uploaded.
        /// This field is not present when no logging information is available.
        /// </summary>
        [Optional]
        public String?        Filename      { get; }

        /// <summary>
        /// Optional detailed status information.
        /// </summary>
        [Optional]
        public StatusInfo?    StatusInfo    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new GetLog response.
        /// </summary>
        /// <param name="Request">The reset request leading to this response.</param>
        /// <param name="Status">The success or failure of the GetLog command.</param>
        /// <param name="Filename">The name of the log file that will be uploaded. This field is not present when no logging information is available.</param>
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
        public GetLogResponse(GetLogRequest            Request,
                              LogStatus                Status,
                              String?                  Filename              = null,
                              StatusInfo?              StatusInfo            = null,

                              Result?                  Result                = null,
                              DateTimeOffset?          ResponseTimestamp     = null,

                              SourceRouting?           Destination           = null,
                              NetworkPath?             NetworkPath           = null,

                              IEnumerable<KeyPair>?    SignKeys              = null,
                              IEnumerable<SignInfo>?   SignInfos             = null,
                              IEnumerable<Signature>?  Signatures            = null,

                              CustomData?              CustomData            = null,

                              SerializationFormats?    SerializationFormat   = null,
                              CancellationToken        CancellationToken     = default)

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
            this.Filename    = Filename;
            this.StatusInfo  = StatusInfo;

            unchecked
            {

                hashCode = this.Status.     GetHashCode()       * 7 ^
                          (this.Filename?.  GetHashCode() ?? 0) * 5 ^
                          (this.StatusInfo?.GetHashCode() ?? 0) * 3 ^
                           base.            GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "$schema": "http://json-schema.org/draft-06/schema#",
        //     "$id": "urn:OCPP:Cp:2:2025:1:GetLogResponse",
        //     "comment": "OCPP 2.1 Edition 1 (c) OCA, Creative Commons Attribution-NoDerivatives 4.0 International Public License",
        //     "definitions": {
        //         "LogStatusEnumType": {
        //             "description": "This field indicates whether the Charging Station was able to accept the request.",
        //             "javaType": "LogStatusEnum",
        //             "type": "string",
        //             "additionalProperties": false,
        //             "enum": [
        //                 "Accepted",
        //                 "Rejected",
        //                 "AcceptedCanceled"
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
        //             "$ref": "#/definitions/LogStatusEnumType"
        //         },
        //         "statusInfo": {
        //             "$ref": "#/definitions/StatusInfoType"
        //         },
        //         "filename": {
        //             "description": "This contains the name of the log file that will be uploaded. This field is not present when no logging information is available.",
        //             "type": "string",
        //             "maxLength": 255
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
        /// Parse the given JSON representation of a GetLog response.
        /// </summary>
        /// <param name="Request">The reset request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="CustomGetLogResponseParser">A delegate to parse custom GetLog responses.</param>
        public static GetLogResponse Parse(GetLogRequest                                 Request,
                                           JObject                                       JSON,
                                           SourceRouting                                 Destination,
                                           NetworkPath                                   NetworkPath,
                                           DateTimeOffset?                               ResponseTimestamp            = null,
                                           CustomJObjectParserDelegate<GetLogResponse>?  CustomGetLogResponseParser   = null,
                                           CustomJObjectParserDelegate<StatusInfo>?      CustomStatusInfoParser       = null,
                                           CustomJObjectParserDelegate<Signature>?       CustomSignatureParser        = null,
                                           CustomJObjectParserDelegate<CustomData>?      CustomCustomDataParser       = null)
        {

            if (TryParse(Request,
                         JSON,
                         Destination,
                         NetworkPath,
                         out var getLogResponse,
                         out var errorResponse,
                         ResponseTimestamp,
                         CustomGetLogResponseParser,
                         CustomStatusInfoParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
            {
                return getLogResponse;
            }

            throw new ArgumentException("The given JSON representation of a GetLog response is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(Request, JSON, Destination, NetworkPath, out GetLogResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a GetLog response.
        /// </summary>
        /// <param name="Request">The reset request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="GetLogResponse">The parsed GetLog response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomGetLogResponseParser">A delegate to parse custom GetLog responses.</param>
        public static Boolean TryParse(GetLogRequest                                 Request,
                                       JObject                                       JSON,
                                       SourceRouting                                 Destination,
                                       NetworkPath                                   NetworkPath,
                                       [NotNullWhen(true)]  out GetLogResponse?      GetLogResponse,
                                       [NotNullWhen(false)] out String?              ErrorResponse,
                                       DateTimeOffset?                               ResponseTimestamp            = null,
                                       CustomJObjectParserDelegate<GetLogResponse>?  CustomGetLogResponseParser   = null,
                                       CustomJObjectParserDelegate<StatusInfo>?      CustomStatusInfoParser       = null,
                                       CustomJObjectParserDelegate<Signature>?       CustomSignatureParser        = null,
                                       CustomJObjectParserDelegate<CustomData>?      CustomCustomDataParser       = null)
        {

            try
            {

                GetLogResponse = null;

                #region Status        [mandatory]

                if (!JSON.ParseMandatory("status",
                                         "GetLog status",
                                         LogStatusExtensions.TryParse,
                                         out LogStatus Status,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Filename      [optional]

                var Filename = JSON.GetOptional("filename");

                #endregion

                #region StatusInfo    [optional]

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

                #region Signatures    [optional, OCPP_CSE]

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

                #region CustomData    [optional]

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


                GetLogResponse = new GetLogResponse(

                                     Request,
                                     Status,
                                     Filename,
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

                if (CustomGetLogResponseParser is not null)
                    GetLogResponse = CustomGetLogResponseParser(JSON,
                                                                GetLogResponse);

                return true;

            }
            catch (Exception e)
            {
                GetLogResponse  = null;
                ErrorResponse   = "The given JSON representation of a GetLog response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomGetLogResponseSerializer = null, CustomStatusInfoSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomGetLogResponseSerializer">A delegate to serialize custom GetLog responses.</param>
        /// <param name="CustomStatusInfoSerializer">A delegate to serialize a custom status infos.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                           IncludeJSONLDContext             = false,
                              CustomJObjectSerializerDelegate<GetLogResponse>?  CustomGetLogResponseSerializer   = null,
                              CustomJObjectSerializerDelegate<StatusInfo>?      CustomStatusInfoSerializer       = null,
                              CustomJObjectSerializerDelegate<Signature>?       CustomSignatureSerializer        = null,
                              CustomJObjectSerializerDelegate<CustomData>?      CustomCustomDataSerializer       = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",     DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("status",       Status.              AsText()),

                           Filename.IsNotNullOrEmpty()
                               ? new JProperty("filename",     Filename)
                               : null,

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

            return CustomGetLogResponseSerializer is not null
                       ? CustomGetLogResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ..., out GetLogResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a GetLog response - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="GetLogResponse">The GetLog response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomGetLogResponseParser">A delegate to read custom GetLog responses.</param>
        public static Boolean TryParseCBOR(GetLogRequest                              Request,
                                           CBORValue                                  CBOR,
                                           SourceRouting                              Destination,
                                           NetworkPath                                NetworkPath,
                                           [NotNullWhen(true)]  out GetLogResponse?   GetLogResponse,
                                           [NotNullWhen(false)] out String?           ErrorResponse,
                                           DateTimeOffset?                            ResponseTimestamp            = null,
                                           CustomCBORParserDelegate<GetLogResponse>?  CustomGetLogResponseParser   = null)
        {

            try
            {

                GetLogResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a GetLog response is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("status",
                                             "GetLog status",
                                             out var StatusText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!LogStatusExtensions.TryParse(StatusText, out var Status))
                {
                    ErrorResponse = $"Invalid GetLog status '{StatusText}'!";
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

                CBOR.ParseOptionalText("filename",
                                       "filename",
                                       out var Filename,
                                       out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;


                GetLogResponse = new GetLogResponse(

                                     Request,
                                     Status,
                                     Filename,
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

                if (CustomGetLogResponseParser is not null)
                    GetLogResponse = CustomGetLogResponseParser(CBOR,
                                                               GetLogResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                GetLogResponse = null;
                ErrorResponse = "The given CBOR representation of a GetLog response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomGetLogResponseSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this GetLog response: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomGetLogResponseSerializer">A delegate to serialize custom GetLog responses.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<GetLogResponse>? CustomGetLogResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("status",                    CBORValue.FromText(Status.AsText())),
                           ("statusInfo",                StatusInfo?.ToCBOR()),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR()),
                           ("filename",                  OCPPCBORExtensions.Text(Filename))
                       );

            return CustomGetLogResponseSerializer is not null
                       ? CustomGetLogResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Static methods

        /// <summary>
        /// The GetLog failed because of a request error.
        /// </summary>
        /// <param name="Request">The GetLog request.</param>
        public static GetLogResponse RequestError(GetLogRequest            Request,
                                                  EventTracking_Id         EventTrackingId,
                                                  ResultCode               ErrorCode,
                                                  String?                  ErrorDescription    = null,
                                                  JObject?                 ErrorDetails        = null,
                                                  DateTimeOffset?          ResponseTimestamp   = null,

                                                  SourceRouting?           Destination         = null,
                                                  NetworkPath?             NetworkPath         = null,

                                                  IEnumerable<KeyPair>?    SignKeys            = null,
                                                  IEnumerable<SignInfo>?   SignInfos           = null,
                                                  IEnumerable<Signature>?  Signatures          = null,

                                                  CustomData?              CustomData          = null)

            => new (

                   Request,
                   LogStatus.Rejected,
                   null,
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
        /// The GetLog failed.
        /// </summary>
        /// <param name="Request">The GetLog request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static GetLogResponse FormationViolation(GetLogRequest  Request,
                                                        String         ErrorDescription)

            => new (Request,
                    LogStatus.Rejected,
                    Result:  Result.FormationViolation(
                                 $"Invalid data format: {ErrorDescription}"
                             ));


        /// <summary>
        /// The GetLog failed.
        /// </summary>
        /// <param name="Request">The GetLog request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static GetLogResponse SignatureError(GetLogRequest  Request,
                                                    String         ErrorDescription)

            => new (Request,
                    LogStatus.Rejected,
                    Result:  Result.SignatureError(
                                 $"Invalid signature(s): {ErrorDescription}"
                             ));


        /// <summary>
        /// The GetLog failed.
        /// </summary>
        /// <param name="Request">The GetLog request.</param>
        /// <param name="Description">An optional error description.</param>
        public static GetLogResponse Failed(GetLogRequest  Request,
                                            String?        Description   = null)

            => new (Request,
                    LogStatus.Rejected,
                    Result:  Result.Server(Description));


        /// <summary>
        /// The GetLog failed because of an exception.
        /// </summary>
        /// <param name="Request">The GetLog request.</param>
        /// <param name="Exception">The exception.</param>
        public static GetLogResponse ExceptionOccurred(GetLogRequest  Request,
                                                      Exception      Exception)

            => new (Request,
                    LogStatus.Rejected,
                    Result:  Result.FromException(Exception));

        #endregion


        #region Operator overloading

        #region Operator == (GetLogResponse1, GetLogResponse2)

        /// <summary>
        /// Compares two GetLog responses for equality.
        /// </summary>
        /// <param name="GetLogResponse1">A GetLog response.</param>
        /// <param name="GetLogResponse2">Another GetLog response.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (GetLogResponse? GetLogResponse1,
                                           GetLogResponse? GetLogResponse2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(GetLogResponse1, GetLogResponse2))
                return true;

            // If one is null, but not both, return false.
            if (GetLogResponse1 is null || GetLogResponse2 is null)
                return false;

            return GetLogResponse1.Equals(GetLogResponse2);

        }

        #endregion

        #region Operator != (GetLogResponse1, GetLogResponse2)

        /// <summary>
        /// Compares two GetLog responses for inequality.
        /// </summary>
        /// <param name="GetLogResponse1">A GetLog response.</param>
        /// <param name="GetLogResponse2">Another GetLog response.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (GetLogResponse? GetLogResponse1,
                                           GetLogResponse? GetLogResponse2)

            => !(GetLogResponse1 == GetLogResponse2);

        #endregion

        #endregion

        #region IEquatable<GetLogResponse> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two GetLog responses for equality.
        /// </summary>
        /// <param name="Object">A GetLog response to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is GetLogResponse getLogResponse &&
                   Equals(getLogResponse);

        #endregion

        #region Equals(GetLogResponse)

        /// <summary>
        /// Compares two GetLog responses for equality.
        /// </summary>
        /// <param name="GetLogResponse">A GetLog response to compare with.</param>
        public override Boolean Equals(GetLogResponse? GetLogResponse)

            => GetLogResponse is not null &&

               Status.     Equals(GetLogResponse.Status) &&

             ((Filename   is     null && GetLogResponse.Filename   is     null) ||
              (Filename   is not null && GetLogResponse.Filename   is not null && Filename.  Equals(GetLogResponse.Filename)))  &&

             ((StatusInfo is     null && GetLogResponse.StatusInfo is     null) ||
               StatusInfo is not null && GetLogResponse.StatusInfo is not null && StatusInfo.Equals(GetLogResponse.StatusInfo)) &&

               base.GenericEquals(GetLogResponse);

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
