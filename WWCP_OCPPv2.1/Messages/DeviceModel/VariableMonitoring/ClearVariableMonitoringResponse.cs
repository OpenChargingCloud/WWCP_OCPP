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
    /// The ClearVariableMonitoring response.
    /// </summary>
    public class ClearVariableMonitoringResponse : AResponse<ClearVariableMonitoringRequest,
                                                             ClearVariableMonitoringResponse>,
                                                   IResponse<Result>
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/cs/clearVariableMonitoringResponse");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext                       Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The enumeration of ClearVariableMonitoring results.
        /// </summary>
        [Mandatory]
        public IEnumerable<ClearMonitoringResult>  ClearMonitoringResults    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new ClearVariableMonitoring response.
        /// </summary>
        /// <param name="Request">The ClearVariableMonitoring request leading to this response.</param>
        /// <param name="ClearMonitoringResults">An enumeration of ClearVariableMonitoring results.</param>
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
        public ClearVariableMonitoringResponse(ClearVariableMonitoringRequest      Request,
                                               IEnumerable<ClearMonitoringResult>  ClearMonitoringResults,

                                               Result?                             Result                = null,
                                               DateTimeOffset?                     ResponseTimestamp     = null,

                                               SourceRouting?                      Destination           = null,
                                               NetworkPath?                        NetworkPath           = null,

                                               IEnumerable<KeyPair>?               SignKeys              = null,
                                               IEnumerable<SignInfo>?              SignInfos             = null,
                                               IEnumerable<Signature>?             Signatures            = null,

                                               CustomData?                         CustomData            = null,

                                               SerializationFormats?               SerializationFormat   = null,
                                               CancellationToken                   CancellationToken     = default)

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

            this.ClearMonitoringResults = ClearMonitoringResults.Distinct();

            unchecked
            {

                hashCode = this.Request.               GetHashCode()  * 5 ^
                           this.ClearMonitoringResults.CalcHashCode() * 3 ^
                           base.GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "$schema": "http://json-schema.org/draft-06/schema#",
        //     "$id": "urn:OCPP:Cp:2:2025:1:ClearVariableMonitoringResponse",
        //     "comment": "OCPP 2.1 Edition 1 (c) OCA, Creative Commons Attribution-NoDerivatives 4.0 International Public License",
        //     "definitions": {
        //         "ClearMonitoringStatusEnumType": {
        //             "description": "Result of the clear request for this monitor, identified by its Id.",
        //             "javaType": "ClearMonitoringStatusEnum",
        //             "type": "string",
        //             "additionalProperties": false,
        //             "enum": [
        //                 "Accepted",
        //                 "Rejected",
        //                 "NotFound"
        //             ]
        //         },
        //         "ClearMonitoringResultType": {
        //             "javaType": "ClearMonitoringResult",
        //             "type": "object",
        //             "additionalProperties": false,
        //             "properties": {
        //                 "status": {
        //                     "$ref": "#/definitions/ClearMonitoringStatusEnumType"
        //                 },
        //                 "id": {
        //                     "description": "Id of the monitor of which a clear was requested.",
        //                     "type": "integer",
        //                     "minimum": 0.0
        //                 },
        //                 "statusInfo": {
        //                     "$ref": "#/definitions/StatusInfoType"
        //                 },
        //                 "customData": {
        //                     "$ref": "#/definitions/CustomDataType"
        //                 }
        //             },
        //             "required": [
        //                 "status",
        //                 "id"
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
        //         "clearMonitoringResult": {
        //             "type": "array",
        //             "additionalItems": false,
        //             "items": {
        //                 "$ref": "#/definitions/ClearMonitoringResultType"
        //             },
        //             "minItems": 1
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "clearMonitoringResult"
        //     ]
        // }

        #endregion

        #region (static) Parse   (Request, JSON, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a ClearVariableMonitoring response.
        /// </summary>
        /// <param name="Request">The ClearVariableMonitoring request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="CustomClearVariableMonitoringResponseParser">A delegate to parse custom ClearVariableMonitoring responses.</param>
        public static ClearVariableMonitoringResponse Parse(ClearVariableMonitoringRequest                                 Request,
                                                            JObject                                                        JSON,
                                                            SourceRouting                                                  Destination,
                                                            NetworkPath                                                    NetworkPath,
                                                            DateTimeOffset?                                                ResponseTimestamp                             = null,
                                                            CustomJObjectParserDelegate<ClearVariableMonitoringResponse>?  CustomClearVariableMonitoringResponseParser   = null,
                                                            CustomJObjectParserDelegate<ClearMonitoringResult>?            CustomClearMonitoringResultParser             = null,
                                                            CustomJObjectParserDelegate<StatusInfo>?                       CustomStatusInfoParser                        = null,
                                                            CustomJObjectParserDelegate<Signature>?                        CustomSignatureParser                         = null,
                                                            CustomJObjectParserDelegate<CustomData>?                       CustomCustomDataParser                        = null)
        {

            if (TryParse(Request,
                         JSON,
                         Destination,
                         NetworkPath,
                         out var clearVariableMonitoringResponse,
                         out var errorResponse,
                         ResponseTimestamp,
                         CustomClearVariableMonitoringResponseParser,
                         CustomClearMonitoringResultParser,
                         CustomStatusInfoParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
            {
                return clearVariableMonitoringResponse;
            }

            throw new ArgumentException("The given JSON representation of a ClearVariableMonitoring response is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(Request, JSON, out ClearVariableMonitoringResponse, Destination, NetworkPath, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a ClearVariableMonitoring response.
        /// </summary>
        /// <param name="Request">The ClearVariableMonitoring request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="ClearVariableMonitoringResponse">The parsed ClearVariableMonitoring response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomClearVariableMonitoringResponseParser">A delegate to parse custom ClearVariableMonitoring responses.</param>
        public static Boolean TryParse(ClearVariableMonitoringRequest                                 Request,
                                       JObject                                                        JSON,
                                       SourceRouting                                                  Destination,
                                       NetworkPath                                                    NetworkPath,
                                       [NotNullWhen(true)]  out ClearVariableMonitoringResponse?      ClearVariableMonitoringResponse,
                                       [NotNullWhen(false)] out String?                               ErrorResponse,
                                       DateTimeOffset?                                                ResponseTimestamp                             = null,
                                       CustomJObjectParserDelegate<ClearVariableMonitoringResponse>?  CustomClearVariableMonitoringResponseParser   = null,
                                       CustomJObjectParserDelegate<ClearMonitoringResult>?            CustomClearMonitoringResultParser             = null,
                                       CustomJObjectParserDelegate<StatusInfo>?                       CustomStatusInfoParser                        = null,
                                       CustomJObjectParserDelegate<Signature>?                        CustomSignatureParser                         = null,
                                       CustomJObjectParserDelegate<CustomData>?                       CustomCustomDataParser                        = null)
        {

            try
            {

                ClearVariableMonitoringResponse = null;

                #region ClearMonitoringResults    [mandatory]

                if (!JSON.ParseMandatoryHashSet("clearMonitoringResult",
                                                "ClearVariableMonitoring results",
                                                ClearMonitoringResult.TryParse,
                                                out HashSet<ClearMonitoringResult> ClearMonitoringResults,
                                                out ErrorResponse))
                {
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


                ClearVariableMonitoringResponse = new ClearVariableMonitoringResponse(

                                                      Request,
                                                      ClearMonitoringResults,

                                                      null,
                                                      ResponseTimestamp,

                                                      Destination,
                                                      NetworkPath,

                                                      null,
                                                      null,
                                                      Signatures,

                                                      CustomData

                                                  );

                if (CustomClearVariableMonitoringResponseParser is not null)
                    ClearVariableMonitoringResponse = CustomClearVariableMonitoringResponseParser(JSON,
                                                                                                  ClearVariableMonitoringResponse);

                return true;

            }
            catch (Exception e)
            {
                ClearVariableMonitoringResponse  = null;
                ErrorResponse                    = "The given JSON representation of a ClearVariableMonitoring response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomClearVariableMonitoringResponseSerializer = null, CustomClearMonitoringResultSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomClearVariableMonitoringResponseSerializer">A delegate to serialize custom ClearVariableMonitoring responses.</param>
        /// <param name="CustomStatusInfoSerializer">A delegate to serialize a custom status infos.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                            IncludeJSONLDContext                              = false,
                              CustomJObjectSerializerDelegate<ClearVariableMonitoringResponse>?  CustomClearVariableMonitoringResponseSerializer   = null,
                              CustomJObjectSerializerDelegate<ClearMonitoringResult>?            CustomClearMonitoringResultSerializer             = null,
                              CustomJObjectSerializerDelegate<StatusInfo>?                       CustomStatusInfoSerializer                        = null,
                              CustomJObjectSerializerDelegate<Signature>?                        CustomSignatureSerializer                         = null,
                              CustomJObjectSerializerDelegate<CustomData>?                       CustomCustomDataSerializer                        = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",                DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("clearMonitoringResult",   new JArray(ClearMonitoringResults.Select(result    => result.   ToJSON(CustomClearMonitoringResultSerializer,
                                                                                                                                                 CustomStatusInfoSerializer,
                                                                                                                                                 CustomCustomDataSerializer)))),

                           Signatures.Any()
                               ? new JProperty("signatures",              new JArray(Signatures.            Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                                                 CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",              CustomData.          ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomClearVariableMonitoringResponseSerializer is not null
                       ? CustomClearVariableMonitoringResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ..., out ClearVariableMonitoringResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a ClearVariableMonitoring response - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="ClearVariableMonitoringResponse">The ClearVariableMonitoring response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomClearVariableMonitoringResponseParser">A delegate to read custom ClearVariableMonitoring responses.</param>
        public static Boolean TryParseCBOR(ClearVariableMonitoringRequest                              Request,
                                           CBORValue                                                   CBOR,
                                           SourceRouting                                               Destination,
                                           NetworkPath                                                 NetworkPath,
                                           [NotNullWhen(true)]  out ClearVariableMonitoringResponse?   ClearVariableMonitoringResponse,
                                           [NotNullWhen(false)] out String?                            ErrorResponse,
                                           DateTimeOffset?                                             ResponseTimestamp                             = null,
                                           CustomCBORParserDelegate<ClearVariableMonitoringResponse>?  CustomClearVariableMonitoringResponseParser   = null)
        {

            try
            {

                ClearVariableMonitoringResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a ClearVariableMonitoring response is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryList<ClearMonitoringResult>("clearMonitoringResult",
                                               "ClearVariableMonitoring results",
                                               OCPPv2_1.ClearMonitoringResult.TryParseCBOR,
                                               out var ClearMonitoringResults,
                                               out ErrorResponse))
                {
                    return false;
                }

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


                ClearVariableMonitoringResponse = new ClearVariableMonitoringResponse(

                                                      Request,
                                                      ClearMonitoringResults,

                                                      null,
                                                      ResponseTimestamp,

                                                      Destination,
                                                      NetworkPath,

                                                      null,
                                                      null,
                                                      Signatures,

                                                      CustomData

                                                  );

                if (CustomClearVariableMonitoringResponseParser is not null)
                    ClearVariableMonitoringResponse = CustomClearVariableMonitoringResponseParser(CBOR,
                                                                                                 ClearVariableMonitoringResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ClearVariableMonitoringResponse = null;
                ErrorResponse = "The given CBOR representation of a ClearVariableMonitoring response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomClearVariableMonitoringResponseSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this ClearVariableMonitoring response: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomClearVariableMonitoringResponseSerializer">A delegate to serialize custom ClearVariableMonitoring responses.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<ClearVariableMonitoringResponse>? CustomClearVariableMonitoringResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("clearMonitoringResult",     OCPPCBORExtensions.Array(ClearMonitoringResults, x => x.ToCBOR())),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomClearVariableMonitoringResponseSerializer is not null
                       ? CustomClearVariableMonitoringResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Static methods

        /// <summary>
        /// The ClearVariableMonitoring failed because of a request error.
        /// </summary>
        /// <param name="Request">The ClearVariableMonitoring request.</param>
        public static ClearVariableMonitoringResponse RequestError(ClearVariableMonitoringRequest  Request,
                                                                   EventTracking_Id                EventTrackingId,
                                                                   ResultCode                      ErrorCode,
                                                                   String?                         ErrorDescription    = null,
                                                                   JObject?                        ErrorDetails        = null,
                                                                   DateTimeOffset?                 ResponseTimestamp   = null,

                                                                   SourceRouting?                  Destination         = null,
                                                                   NetworkPath?                    NetworkPath         = null,

                                                                   IEnumerable<KeyPair>?           SignKeys            = null,
                                                                   IEnumerable<SignInfo>?          SignInfos           = null,
                                                                   IEnumerable<Signature>?         Signatures          = null,

                                                                   CustomData?                     CustomData          = null)

            => new (

                   Request,
                   [],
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
        /// The ClearVariableMonitoring failed.
        /// </summary>
        /// <param name="Request">The ClearVariableMonitoring request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static ClearVariableMonitoringResponse FormationViolation(ClearVariableMonitoringRequest  Request,
                                                                         String                          ErrorDescription)

            => new (Request,
                    [],
                    Result.FormationViolation(
                        $"Invalid data format: {ErrorDescription}"
                    ));


        /// <summary>
        /// The ClearVariableMonitoring failed.
        /// </summary>
        /// <param name="Request">The ClearVariableMonitoring request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static ClearVariableMonitoringResponse SignatureError(ClearVariableMonitoringRequest  Request,
                                                                     String                          ErrorDescription)

            => new (Request,
                    [],
                    Result.SignatureError(
                        $"Invalid signature(s): {ErrorDescription}"
                    ));


        /// <summary>
        /// The ClearVariableMonitoring failed.
        /// </summary>
        /// <param name="Request">The ClearVariableMonitoring request.</param>
        /// <param name="Description">An optional error description.</param>
        public static ClearVariableMonitoringResponse Failed(ClearVariableMonitoringRequest  Request,
                                                             String?                         Description   = null)

            => new (Request,
                    [],
                    Result.Server(Description));


        /// <summary>
        /// The ClearVariableMonitoring failed because of an exception.
        /// </summary>
        /// <param name="Request">The ClearVariableMonitoring request.</param>
        /// <param name="Exception">The exception.</param>
        public static ClearVariableMonitoringResponse ExceptionOccurred(ClearVariableMonitoringRequest  Request,
                                                                       Exception                       Exception)

            => new (Request,
                    [],
                    Result.FromException(Exception));

        #endregion


        #region Operator overloading

        #region Operator == (ClearVariableMonitoringResponse1, ClearVariableMonitoringResponse2)

        /// <summary>
        /// Compares two ClearVariableMonitoring responses for equality.
        /// </summary>
        /// <param name="ClearVariableMonitoringResponse1">A ClearVariableMonitoring response.</param>
        /// <param name="ClearVariableMonitoringResponse2">Another ClearVariableMonitoring response.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (ClearVariableMonitoringResponse? ClearVariableMonitoringResponse1,
                                           ClearVariableMonitoringResponse? ClearVariableMonitoringResponse2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(ClearVariableMonitoringResponse1, ClearVariableMonitoringResponse2))
                return true;

            // If one is null, but not both, return false.
            if (ClearVariableMonitoringResponse1 is null || ClearVariableMonitoringResponse2 is null)
                return false;

            return ClearVariableMonitoringResponse1.Equals(ClearVariableMonitoringResponse2);

        }

        #endregion

        #region Operator != (ClearVariableMonitoringResponse1, ClearVariableMonitoringResponse2)

        /// <summary>
        /// Compares two ClearVariableMonitoring responses for inequality.
        /// </summary>
        /// <param name="ClearVariableMonitoringResponse1">A ClearVariableMonitoring response.</param>
        /// <param name="ClearVariableMonitoringResponse2">Another ClearVariableMonitoring response.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (ClearVariableMonitoringResponse? ClearVariableMonitoringResponse1,
                                           ClearVariableMonitoringResponse? ClearVariableMonitoringResponse2)

            => !(ClearVariableMonitoringResponse1 == ClearVariableMonitoringResponse2);

        #endregion

        #endregion

        #region IEquatable<ClearVariableMonitoringResponse> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two ClearVariableMonitoring responses for equality.
        /// </summary>
        /// <param name="Object">A ClearVariableMonitoring response to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is ClearVariableMonitoringResponse clearVariableMonitoringResponse &&
                   Equals(clearVariableMonitoringResponse);

        #endregion

        #region Equals(ClearVariableMonitoringResponse)

        /// <summary>
        /// Compares two ClearVariableMonitoring responses for equality.
        /// </summary>
        /// <param name="ClearVariableMonitoringResponse">A ClearVariableMonitoring response to compare with.</param>
        public override Boolean Equals(ClearVariableMonitoringResponse? ClearVariableMonitoringResponse)

            => ClearVariableMonitoringResponse is not null &&

               ClearMonitoringResults.Count().Equals(ClearVariableMonitoringResponse.ClearMonitoringResults.Count())         &&
               ClearMonitoringResults.All(result => ClearVariableMonitoringResponse.ClearMonitoringResults.Contains(result)) &&

               base.GenericEquals(ClearVariableMonitoringResponse);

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

            => ClearMonitoringResults.Select(result => result.Id + ": " + result.Status.ToString()).AggregateWith(", ");

        #endregion

    }

}
