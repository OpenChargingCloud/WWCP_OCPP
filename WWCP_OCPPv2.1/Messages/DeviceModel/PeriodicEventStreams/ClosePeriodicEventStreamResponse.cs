/*
 * Copyright (c) 2014-2025 GraphDefined GmbH <achim.friedland@graphdefined.com>
 * This file is part of WWCP OCPP <https://github.com/CloseChargingCloud/WWCP_OCPP>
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

using cloud.charging.open.protocols.OCPPv2_1.CS;

using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// An close periodic event stream response.
    /// </summary>
    public class ClosePeriodicEventStreamResponse : AResponse<ClosePeriodicEventStreamRequest,
                                                              ClosePeriodicEventStreamResponse>,
                                                    IResponse<Result>
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/closePeriodicEventStreamResponse");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext  Context
            => DefaultJSONLDContext;

        /// <summary>
        /// An optional element providing more information about the registration status.
        /// </summary>
        [Optional]
        public StatusInfo?    StatusInfo    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new close periodic event stream response.
        /// </summary>
        /// <param name="Request">The close periodic event stream request leading to this response.</param>
        /// <param name="StatusInfo">An optional element providing more information about the registration status.</param>
        /// 
        /// <param name="Result">The machine-readable result code.</param>
        /// <param name="ResponseTimestamp">The timestamp of the response message.</param>
        /// 
        /// <param name="Destination">The destination identification of the message within the overlay network.</param>
        /// <param name="NetworkPath">The networking path of the message through the overlay network.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to be used for signing this response.</param>
        /// <param name="SignInfos">An optional enumeration of information to be used for signing this response.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        public ClosePeriodicEventStreamResponse(ClosePeriodicEventStreamRequest  Request,
                                                StatusInfo?                      StatusInfo            = null,

                                                Result?                          Result                = null,
                                                DateTimeOffset?                  ResponseTimestamp     = null,

                                                SourceRouting?                   Destination           = null,
                                                NetworkPath?                     NetworkPath           = null,

                                                IEnumerable<KeyPair>?            SignKeys              = null,
                                                IEnumerable<SignInfo>?           SignInfos             = null,
                                                IEnumerable<Signature>?          Signatures            = null,

                                                CustomData?                      CustomData            = null,

                                                SerializationFormats?            SerializationFormat   = null,
                                                CancellationToken                CancellationToken     = default)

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

            this.StatusInfo  = StatusInfo;

            unchecked
            {

                hashCode = (this.StatusInfo?.GetHashCode() ?? 0) * 3 ^
                            base.            GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "$schema": "http://json-schema.org/draft-06/schema#",
        //     "$id": "urn:OCPP:Cp:2:2025:1:ClosePeriodicEventStreamResponse",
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
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     }
        // }

        #endregion

        #region (static) Parse   (Request, JSON, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of an close periodic event stream response.
        /// </summary>
        /// <param name="Request">The close periodic event stream request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="ResponseTimestamp">The timestamp of the response message.</param>
        /// <param name="CustomClosePeriodicEventStreamResponseParser">A delegate to parse custom close periodic event stream responses.</param>
        public static ClosePeriodicEventStreamResponse Parse(ClosePeriodicEventStreamRequest                                 Request,
                                                             JObject                                                         JSON,
                                                             SourceRouting                                                   Destination,
                                                             NetworkPath                                                     NetworkPath,
                                                             DateTimeOffset?                                                 ResponseTimestamp                              = null,
                                                             CustomJObjectParserDelegate<ClosePeriodicEventStreamResponse>?  CustomClosePeriodicEventStreamResponseParser   = null,
                                                             CustomJObjectParserDelegate<StatusInfo>?                        CustomStatusInfoParser                         = null,
                                                             CustomJObjectParserDelegate<Signature>?                         CustomSignatureParser                          = null,
                                                             CustomJObjectParserDelegate<CustomData>?                        CustomCustomDataParser                         = null)
        {


            if (TryParse(Request,
                         JSON,
                         Destination,
                         NetworkPath,
                         out var closePeriodicEventStreamResponse,
                         out var errorResponse,
                         ResponseTimestamp,
                         CustomClosePeriodicEventStreamResponseParser,
                         CustomStatusInfoParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
            {
                return closePeriodicEventStreamResponse;
            }

            throw new ArgumentException("The given JSON representation of an close periodic event stream response is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(Request, JSON, Destination, NetworkPath, out ClosePeriodicEventStreamResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of an close periodic event stream response.
        /// </summary>
        /// <param name="Request">The close periodic event stream request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="ClosePeriodicEventStreamResponse">The parsed close periodic event stream response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">The timestamp of the response message.</param>
        /// <param name="CustomClosePeriodicEventStreamResponseParser">A delegate to parse custom close periodic event stream responses.</param>
        public static Boolean TryParse(ClosePeriodicEventStreamRequest                                 Request,
                                       JObject                                                         JSON,
                                       SourceRouting                                                   Destination,
                                       NetworkPath                                                     NetworkPath,
                                       [NotNullWhen(true)]  out ClosePeriodicEventStreamResponse?      ClosePeriodicEventStreamResponse,
                                       [NotNullWhen(false)] out String?                                ErrorResponse,
                                       DateTimeOffset?                                                 ResponseTimestamp                              = null,
                                       CustomJObjectParserDelegate<ClosePeriodicEventStreamResponse>?  CustomClosePeriodicEventStreamResponseParser   = null,
                                       CustomJObjectParserDelegate<StatusInfo>?                        CustomStatusInfoParser                         = null,
                                       CustomJObjectParserDelegate<Signature>?                         CustomSignatureParser                          = null,
                                       CustomJObjectParserDelegate<CustomData>?                        CustomCustomDataParser                         = null)
        {

            try
            {

                ClosePeriodicEventStreamResponse = null;

                #region StatusInfo     [optional]

                if (JSON.ParseOptionalJSON("statusInfo",
                                           "status info",
                                           OCPPv2_1.StatusInfo.TryParse,
                                           out StatusInfo StatusInfo,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Signatures     [optional, OCPP_CSE]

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

                #region CustomData     [optional]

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


                ClosePeriodicEventStreamResponse = new ClosePeriodicEventStreamResponse(

                                                       Request,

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

                if (CustomClosePeriodicEventStreamResponseParser is not null)
                    ClosePeriodicEventStreamResponse = CustomClosePeriodicEventStreamResponseParser(JSON,
                                                                                                    ClosePeriodicEventStreamResponse);

                return true;

            }
            catch (Exception e)
            {
                ClosePeriodicEventStreamResponse  = null;
                ErrorResponse                     = "The given JSON representation of an close periodic event stream response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomClosePeriodicEventStreamResponseSerializer = null, CustomStatusInfoSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomClosePeriodicEventStreamResponseSerializer">A delegate to serialize custom close periodic event stream responses.</param>
        /// <param name="CustomStatusInfoSerializer">A delegate to serialize a custom status infos.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                             IncludeJSONLDContext                               = false,
                              CustomJObjectSerializerDelegate<ClosePeriodicEventStreamResponse>?  CustomClosePeriodicEventStreamResponseSerializer   = null,
                              CustomJObjectSerializerDelegate<StatusInfo>?                        CustomStatusInfoSerializer                         = null,
                              CustomJObjectSerializerDelegate<Signature>?                         CustomSignatureSerializer                          = null,
                              CustomJObjectSerializerDelegate<CustomData>?                        CustomCustomDataSerializer                         = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",     DefaultJSONLDContext.ToString())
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

            return CustomClosePeriodicEventStreamResponseSerializer is not null
                       ? CustomClosePeriodicEventStreamResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ..., out ClosePeriodicEventStreamResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a ClosePeriodicEventStream response - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="ClosePeriodicEventStreamResponse">The ClosePeriodicEventStream response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomClosePeriodicEventStreamResponseParser">A delegate to read custom ClosePeriodicEventStream responses.</param>
        public static Boolean TryParseCBOR(ClosePeriodicEventStreamRequest                              Request,
                                           CBORValue                                                    CBOR,
                                           SourceRouting                                                Destination,
                                           NetworkPath                                                  NetworkPath,
                                           [NotNullWhen(true)]  out ClosePeriodicEventStreamResponse?   ClosePeriodicEventStreamResponse,
                                           [NotNullWhen(false)] out String?                             ErrorResponse,
                                           DateTimeOffset?                                              ResponseTimestamp                              = null,
                                           CustomCBORParserDelegate<ClosePeriodicEventStreamResponse>?  CustomClosePeriodicEventStreamResponseParser   = null)
        {

            try
            {

                ClosePeriodicEventStreamResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a ClosePeriodicEventStream response is not a map!";
                    return false;
                }

                CBOR.ParseOptional("statusInfo",
                                   "status info",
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


                ClosePeriodicEventStreamResponse = new ClosePeriodicEventStreamResponse(

                                                       Request,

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

                if (CustomClosePeriodicEventStreamResponseParser is not null)
                    ClosePeriodicEventStreamResponse = CustomClosePeriodicEventStreamResponseParser(CBOR,
                                                                                                   ClosePeriodicEventStreamResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ClosePeriodicEventStreamResponse = null;
                ErrorResponse = "The given CBOR representation of a ClosePeriodicEventStream response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomClosePeriodicEventStreamResponseSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this ClosePeriodicEventStream response: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomClosePeriodicEventStreamResponseSerializer">A delegate to serialize custom ClosePeriodicEventStream responses.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<ClosePeriodicEventStreamResponse>? CustomClosePeriodicEventStreamResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("statusInfo",                StatusInfo?.ToCBOR()),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomClosePeriodicEventStreamResponseSerializer is not null
                       ? CustomClosePeriodicEventStreamResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Static methods

        /// <summary>
        /// The close periodic event stream failed because of a request error.
        /// </summary>
        /// <param name="Request">The close periodic event stream request.</param>
        public static ClosePeriodicEventStreamResponse RequestError(ClosePeriodicEventStreamRequest  Request,
                                                                    EventTracking_Id                 EventTrackingId,
                                                                    ResultCode                       ErrorCode,
                                                                    String?                          ErrorDescription    = null,
                                                                    JObject?                         ErrorDetails        = null,
                                                                    DateTimeOffset?                  ResponseTimestamp   = null,

                                                                    SourceRouting?                   Destination         = null,
                                                                    NetworkPath?                     NetworkPath         = null,

                                                                    IEnumerable<KeyPair>?            SignKeys            = null,
                                                                    IEnumerable<SignInfo>?           SignInfos           = null,
                                                                    IEnumerable<Signature>?          Signatures          = null,

                                                                    CustomData?                      CustomData          = null)

            => new (

                   Request,
                   Result:             Result.FromErrorResponse(
                                           ErrorCode,
                                           ErrorDescription,
                                           ErrorDetails
                                       ),
                   ResponseTimestamp:  ResponseTimestamp,

                   Destination:        Destination,
                   NetworkPath:        NetworkPath,

                   SignKeys:           SignKeys,
                   SignInfos:          SignInfos,
                   Signatures:         Signatures,

                   CustomData:         CustomData

               );


        /// <summary>
        /// The close periodic event stream failed.
        /// </summary>
        /// <param name="Request">The close periodic event stream request.</param>
        /// <param name="ErrorDescription">An error description.</param>
        public static ClosePeriodicEventStreamResponse FormationViolation(ClosePeriodicEventStreamRequest  Request,
                                                                          String                           ErrorDescription)

            => new (Request,
                    Result:  Result.FormationViolation(
                                 $"Invalid data format: {ErrorDescription}"
                             ));


        /// <summary>
        /// The close periodic event stream failed.
        /// </summary>
        /// <param name="Request">The close periodic event stream request.</param>
        /// <param name="ErrorDescription">An error description.</param>
        public static ClosePeriodicEventStreamResponse SignatureError(ClosePeriodicEventStreamRequest  Request,
                                                                      String                           ErrorDescription)

            => new (Request,
                    Result:  Result.SignatureError(
                                 $"Invalid signature(s): {ErrorDescription}"
                             ));


        /// <summary>
        /// The close periodic event stream failed.
        /// </summary>
        /// <param name="Request">The close periodic event stream request.</param>
        /// <param name="Description">An optional error description.</param>
        public static ClosePeriodicEventStreamResponse Failed(ClosePeriodicEventStreamRequest  Request,
                                                              String?                          Description   = null)

            => new (Request,
                    Result:  Result.Server(Description));


        /// <summary>
        /// The close periodic event stream failed because of an exception.
        /// </summary>
        /// <param name="Request">The close periodic event stream request.</param>
        /// <param name="Exception">The exception.</param>
        public static ClosePeriodicEventStreamResponse ExceptionOccurred(ClosePeriodicEventStreamRequest  Request,
                                                                         Exception                        Exception)

            => new (Request,
                    Result:  Result.FromException(Exception));

        #endregion


        #region Operator overloading

        #region Operator == (ClosePeriodicEventStreamResponse1, ClosePeriodicEventStreamResponse2)

        /// <summary>
        /// Compares two close periodic event stream responses for equality.
        /// </summary>
        /// <param name="ClosePeriodicEventStreamResponse1">An close periodic event stream response.</param>
        /// <param name="ClosePeriodicEventStreamResponse2">Another close periodic event stream response.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (ClosePeriodicEventStreamResponse? ClosePeriodicEventStreamResponse1,
                                           ClosePeriodicEventStreamResponse? ClosePeriodicEventStreamResponse2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(ClosePeriodicEventStreamResponse1, ClosePeriodicEventStreamResponse2))
                return true;

            // If one is null, but not both, return false.
            if (ClosePeriodicEventStreamResponse1 is null || ClosePeriodicEventStreamResponse2 is null)
                return false;

            return ClosePeriodicEventStreamResponse1.Equals(ClosePeriodicEventStreamResponse2);

        }

        #endregion

        #region Operator != (ClosePeriodicEventStreamResponse1, ClosePeriodicEventStreamResponse2)

        /// <summary>
        /// Compares two close periodic event stream responses for inequality.
        /// </summary>
        /// <param name="ClosePeriodicEventStreamResponse1">An close periodic event stream response.</param>
        /// <param name="ClosePeriodicEventStreamResponse2">Another close periodic event stream response.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (ClosePeriodicEventStreamResponse? ClosePeriodicEventStreamResponse1,
                                           ClosePeriodicEventStreamResponse? ClosePeriodicEventStreamResponse2)

            => !(ClosePeriodicEventStreamResponse1 == ClosePeriodicEventStreamResponse2);

        #endregion

        #endregion

        #region IEquatable<ClosePeriodicEventStreamResponse> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two close periodic event stream responses for equality.
        /// </summary>
        /// <param name="Object">An close periodic event stream response to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is ClosePeriodicEventStreamResponse closePeriodicEventStreamResponse &&
                   Equals(closePeriodicEventStreamResponse);

        #endregion

        #region Equals(ClosePeriodicEventStreamResponse)

        /// <summary>
        /// Compares two close periodic event stream responses for equality.
        /// </summary>
        /// <param name="ClosePeriodicEventStreamResponse">An close periodic event stream response to compare with.</param>
        public override Boolean Equals(ClosePeriodicEventStreamResponse? ClosePeriodicEventStreamResponse)

            => ClosePeriodicEventStreamResponse is not null &&

             ((StatusInfo is     null && ClosePeriodicEventStreamResponse.StatusInfo is     null) ||
              (StatusInfo is not null && ClosePeriodicEventStreamResponse.StatusInfo is not null && StatusInfo.Equals(ClosePeriodicEventStreamResponse.StatusInfo))) &&

               base.GenericEquals(ClosePeriodicEventStreamResponse);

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

            => base.ToString();

        #endregion

    }

}
