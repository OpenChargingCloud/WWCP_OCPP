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
using cloud.charging.open.protocols.OCPPv2_1.CS;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// The NotifyCustomerInformation response.
    /// </summary>
    public class NotifyCustomerInformationResponse : AResponse<NotifyCustomerInformationRequest,
                                                               NotifyCustomerInformationResponse>,
                                                     IResponse<Result>
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/notifyCustomerInformationResponse");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext Context
            => DefaultJSONLDContext;

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new NotifyCustomerInformation response.
        /// </summary>
        /// <param name="Request">The NotifyCustomerInformation request leading to this response.</param>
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
        public NotifyCustomerInformationResponse(NotifyCustomerInformationRequest  Request,

                                                 Result?                           Result                = null,
                                                 DateTimeOffset?                   ResponseTimestamp     = null,

                                                 SourceRouting?                    Destination           = null,
                                                 NetworkPath?                      NetworkPath           = null,

                                                 IEnumerable<KeyPair>?             SignKeys              = null,
                                                 IEnumerable<SignInfo>?            SignInfos             = null,
                                                 IEnumerable<Signature>?           Signatures            = null,

                                                 CustomData?                       CustomData            = null,

                                                 SerializationFormats?             SerializationFormat   = null,
                                                 CancellationToken                 CancellationToken     = default)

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

        { }

        #endregion


        #region Documentation

        // {
        //     "$schema": "http://json-schema.org/draft-06/schema#",
        //     "$id": "urn:OCPP:Cp:2:2025:1:NotifyCustomerInformationResponse",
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
        /// Parse the given JSON representation of a NotifyCustomerInformation response.
        /// </summary>
        /// <param name="Request">The NotifyCustomerInformation request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="CustomNotifyCustomerInformationResponseParser">A delegate to parse custom NotifyCustomerInformation responses.</param>
        public static NotifyCustomerInformationResponse Parse(NotifyCustomerInformationRequest                                 Request,
                                                              JObject                                                          JSON,
                                                              SourceRouting                                                    Destination,
                                                              NetworkPath                                                      NetworkPath,
                                                              DateTimeOffset?                                                  ResponseTimestamp                               = null,
                                                              CustomJObjectParserDelegate<NotifyCustomerInformationResponse>?  CustomNotifyCustomerInformationResponseParser   = null,
                                                              CustomJObjectParserDelegate<Signature>?                          CustomSignatureParser                           = null,
                                                              CustomJObjectParserDelegate<CustomData>?                         CustomCustomDataParser                          = null)
        {

            if (TryParse(Request,
                         JSON,
                         Destination,
                         NetworkPath,
                         out var notifyCustomerInformationResponse,
                         out var errorResponse,
                         ResponseTimestamp,
                         CustomNotifyCustomerInformationResponseParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
            {
                return notifyCustomerInformationResponse;
            }

            throw new ArgumentException("The given JSON representation of a NotifyCustomerInformation response is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(Request, JSON, Destination, NetworkPath, out NotifyCustomerInformationResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a NotifyCustomerInformation response.
        /// </summary>
        /// <param name="Request">The NotifyCustomerInformation request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="NotifyCustomerInformationResponse">The parsed NotifyCustomerInformation response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomNotifyCustomerInformationResponseParser">A delegate to parse custom NotifyCustomerInformation responses.</param>
        public static Boolean TryParse(NotifyCustomerInformationRequest                                 Request,
                                       JObject                                                          JSON,
                                       SourceRouting                                                    Destination,
                                       NetworkPath                                                      NetworkPath,
                                       [NotNullWhen(true)]  out NotifyCustomerInformationResponse?      NotifyCustomerInformationResponse,
                                       [NotNullWhen(false)] out String?                                 ErrorResponse,
                                       DateTimeOffset?                                                  ResponseTimestamp                               = null,
                                       CustomJObjectParserDelegate<NotifyCustomerInformationResponse>?  CustomNotifyCustomerInformationResponseParser   = null,
                                       CustomJObjectParserDelegate<Signature>?                          CustomSignatureParser                           = null,
                                       CustomJObjectParserDelegate<CustomData>?                         CustomCustomDataParser                          = null)
        {

            ErrorResponse = null;

            try
            {

                NotifyCustomerInformationResponse = null;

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


                NotifyCustomerInformationResponse = new NotifyCustomerInformationResponse(

                                                        Request,

                                                        null,
                                                        ResponseTimestamp,

                                                        Destination,
                                                        NetworkPath,

                                                        null,
                                                        null,
                                                        Signatures,

                                                        CustomData

                                                    );

                if (CustomNotifyCustomerInformationResponseParser is not null)
                    NotifyCustomerInformationResponse = CustomNotifyCustomerInformationResponseParser(JSON,
                                                                                                      NotifyCustomerInformationResponse);

                return true;

            }
            catch (Exception e)
            {
                NotifyCustomerInformationResponse  = null;
                ErrorResponse                      = "The given JSON representation of a NotifyCustomerInformation response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomNotifyCustomerInformationResponseSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomNotifyCustomerInformationResponseSerializer">A delegate to serialize custom NotifyCustomerInformation responses.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                              IncludeJSONLDContext                                = false,
                              CustomJObjectSerializerDelegate<NotifyCustomerInformationResponse>?  CustomNotifyCustomerInformationResponseSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?                          CustomSignatureSerializer                           = null,
                              CustomJObjectSerializerDelegate<CustomData>?                         CustomCustomDataSerializer                          = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",     DefaultJSONLDContext.ToString())
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.          ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomNotifyCustomerInformationResponseSerializer is not null
                       ? CustomNotifyCustomerInformationResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ..., out NotifyCustomerInformationResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a NotifyCustomerInformation response - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="NotifyCustomerInformationResponse">The NotifyCustomerInformation response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomNotifyCustomerInformationResponseParser">A delegate to read custom NotifyCustomerInformation responses.</param>
        public static Boolean TryParseCBOR(NotifyCustomerInformationRequest                              Request,
                                           CBORValue                                                     CBOR,
                                           SourceRouting                                                 Destination,
                                           NetworkPath                                                   NetworkPath,
                                           [NotNullWhen(true)]  out NotifyCustomerInformationResponse?   NotifyCustomerInformationResponse,
                                           [NotNullWhen(false)] out String?                              ErrorResponse,
                                           DateTimeOffset?                                               ResponseTimestamp                               = null,
                                           CustomCBORParserDelegate<NotifyCustomerInformationResponse>?  CustomNotifyCustomerInformationResponseParser   = null)
        {

            try
            {

                NotifyCustomerInformationResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a NotifyCustomerInformation response is not a map!";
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


                NotifyCustomerInformationResponse = new NotifyCustomerInformationResponse(

                                                        Request,

                                                        null,
                                                        ResponseTimestamp,

                                                        Destination,
                                                        NetworkPath,

                                                        null,
                                                        null,
                                                        Signatures,

                                                        CustomData

                                                    );

                if (CustomNotifyCustomerInformationResponseParser is not null)
                    NotifyCustomerInformationResponse = CustomNotifyCustomerInformationResponseParser(CBOR,
                                                                                                     NotifyCustomerInformationResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                NotifyCustomerInformationResponse = null;
                ErrorResponse = "The given CBOR representation of a NotifyCustomerInformation response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomNotifyCustomerInformationResponseSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this NotifyCustomerInformation response: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomNotifyCustomerInformationResponseSerializer">A delegate to serialize custom NotifyCustomerInformation responses.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<NotifyCustomerInformationResponse>? CustomNotifyCustomerInformationResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomNotifyCustomerInformationResponseSerializer is not null
                       ? CustomNotifyCustomerInformationResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Static methods

        /// <summary>
        /// The NotifyCustomerInformation failed because of a request error.
        /// </summary>
        /// <param name="Request">The NotifyCustomerInformation request.</param>
        public static NotifyCustomerInformationResponse RequestError(NotifyCustomerInformationRequest  Request,
                                                                     EventTracking_Id                  EventTrackingId,
                                                                     ResultCode                        ErrorCode,
                                                                     String?                           ErrorDescription    = null,
                                                                     JObject?                          ErrorDetails        = null,
                                                                     DateTimeOffset?                   ResponseTimestamp   = null,

                                                                     SourceRouting?                    Destination         = null,
                                                                     NetworkPath?                      NetworkPath         = null,

                                                                     IEnumerable<KeyPair>?             SignKeys            = null,
                                                                     IEnumerable<SignInfo>?            SignInfos           = null,
                                                                     IEnumerable<Signature>?           Signatures          = null,

                                                                     CustomData?                       CustomData          = null)

            => new (

                   Request,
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
        /// The NotifyCustomerInformation failed.
        /// </summary>
        /// <param name="Request">The NotifyCustomerInformation request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static NotifyCustomerInformationResponse FormationViolation(NotifyCustomerInformationRequest  Request,
                                                                           String                            ErrorDescription)

            => new (Request,
                    Result.FormationViolation(
                        $"Invalid data format: {ErrorDescription}"
                    ));


        /// <summary>
        /// The NotifyCustomerInformation failed.
        /// </summary>
        /// <param name="Request">The NotifyCustomerInformation request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static NotifyCustomerInformationResponse SignatureError(NotifyCustomerInformationRequest  Request,
                                                                       String                            ErrorDescription)

            => new (Request,
                    Result.SignatureError(
                        $"Invalid signature(s): {ErrorDescription}"
                    ));


        /// <summary>
        /// The NotifyCustomerInformation failed.
        /// </summary>
        /// <param name="Request">The NotifyCustomerInformation request.</param>
        /// <param name="Description">An optional error description.</param>
        public static NotifyCustomerInformationResponse Failed(NotifyCustomerInformationRequest  Request,
                                                               String?                           Description   = null)

            => new (Request,
                    Result.Server(Description));


        /// <summary>
        /// The NotifyCustomerInformation failed because of an exception.
        /// </summary>
        /// <param name="Request">The NotifyCustomerInformation request.</param>
        /// <param name="Exception">The exception.</param>
        public static NotifyCustomerInformationResponse ExceptionOccurred(NotifyCustomerInformationRequest  Request,
                                                                         Exception                         Exception)

            => new (Request,
                    Result.FromException(Exception));

        #endregion


        #region Operator overloading

        #region Operator == (NotifyCustomerInformationResponse1, NotifyCustomerInformationResponse2)

        /// <summary>
        /// Compares two NotifyCustomerInformation responses for equality.
        /// </summary>
        /// <param name="NotifyCustomerInformationResponse1">A NotifyCustomerInformation response.</param>
        /// <param name="NotifyCustomerInformationResponse2">Another NotifyCustomerInformation response.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (NotifyCustomerInformationResponse? NotifyCustomerInformationResponse1,
                                           NotifyCustomerInformationResponse? NotifyCustomerInformationResponse2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(NotifyCustomerInformationResponse1, NotifyCustomerInformationResponse2))
                return true;

            // If one is null, but not both, return false.
            if (NotifyCustomerInformationResponse1 is null || NotifyCustomerInformationResponse2 is null)
                return false;

            return NotifyCustomerInformationResponse1.Equals(NotifyCustomerInformationResponse2);

        }

        #endregion

        #region Operator != (NotifyCustomerInformationResponse1, NotifyCustomerInformationResponse2)

        /// <summary>
        /// Compares two NotifyCustomerInformation responses for inequality.
        /// </summary>
        /// <param name="NotifyCustomerInformationResponse1">A NotifyCustomerInformation response.</param>
        /// <param name="NotifyCustomerInformationResponse2">Another NotifyCustomerInformation response.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (NotifyCustomerInformationResponse? NotifyCustomerInformationResponse1,
                                           NotifyCustomerInformationResponse? NotifyCustomerInformationResponse2)

            => !(NotifyCustomerInformationResponse1 == NotifyCustomerInformationResponse2);

        #endregion

        #endregion

        #region IEquatable<NotifyCustomerInformationResponse> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two NotifyCustomerInformation responses for equality.
        /// </summary>
        /// <param name="Object">A NotifyCustomerInformation response to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is NotifyCustomerInformationResponse notifyCustomerInformationResponse &&
                   Equals(notifyCustomerInformationResponse);

        #endregion

        #region Equals(NotifyCustomerInformationResponse)

        /// <summary>
        /// Compares two NotifyCustomerInformation responses for equality.
        /// </summary>
        /// <param name="NotifyCustomerInformationResponse">A NotifyCustomerInformation response to compare with.</param>
        public override Boolean Equals(NotifyCustomerInformationResponse? NotifyCustomerInformationResponse)

            => NotifyCustomerInformationResponse is not null &&
                   base.GenericEquals(NotifyCustomerInformationResponse);

        #endregion

        #endregion

        #region (override) GetHashCode()

        /// <summary>
        /// Return the HashCode of this object.
        /// </summary>
        public override Int32 GetHashCode()

            => base.GetHashCode();

        #endregion

        #region (override) ToString()

        /// <summary>
        /// Return a text representation of this object.
        /// </summary>
        public override String ToString()

            => "NotifyCustomerInformationResponse";

        #endregion

    }

}
