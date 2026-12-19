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
    /// The GetCertificateStatus request.
    /// </summary>
    public class GetCertificateStatusRequest : ARequest<GetCertificateStatusRequest>,
                                               IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/cs/getCertificateStatusRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext    Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The certificate of which the status is requested.
        /// </summary>
        [Mandatory]
        public OCSPRequestData  OCSPRequestData    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new GetCertificateStatus request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="OCSPRequestData">The certificate of which the status is requested.</param>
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
        public GetCertificateStatusRequest(SourceRouting            Destination,
                                           OCSPRequestData          OCSPRequestData,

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
                   nameof(GetCertificateStatusRequest)[..^7],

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

            this.OCSPRequestData = OCSPRequestData;

            unchecked
            {
                hashCode = this.OCSPRequestData.GetHashCode() * 3 ^
                           base.                GetHashCode();
            }

        }

        #endregion


        #region Documentation

        // {
        //     "$schema": "http://json-schema.org/draft-06/schema#",
        //     "$id": "urn:OCPP:Cp:2:2025:1:GetCertificateStatusRequest",
        //     "comment": "OCPP 2.1 Edition 1 (c) OCA, Creative Commons Attribution-NoDerivatives 4.0 International Public License",
        //     "definitions": {
        //         "HashAlgorithmEnumType": {
        //             "description": "Used algorithms for the hashes provided.",
        //             "javaType": "HashAlgorithmEnum",
        //             "type": "string",
        //             "additionalProperties": false,
        //             "enum": [
        //                 "SHA256",
        //                 "SHA384",
        //                 "SHA512"
        //             ]
        //         },
        //         "OCSPRequestDataType": {
        //             "description": "Information about a certificate for an OCSP check.",
        //             "javaType": "OCSPRequestData",
        //             "type": "object",
        //             "additionalProperties": false,
        //             "properties": {
        //                 "hashAlgorithm": {
        //                     "$ref": "#/definitions/HashAlgorithmEnumType"
        //                 },
        //                 "issuerNameHash": {
        //                     "description": "The hash of the issuer\u2019s distinguished\r\nname (DN), that must be calculated over the DER\r\nencoding of the issuer\u2019s name field in the certificate\r\nbeing checked.",
        //                     "type": "string",
        //                     "maxLength": 128
        //                 },
        //                 "issuerKeyHash": {
        //                     "description": "The hash of the DER encoded public key:\r\nthe value (excluding tag and length) of the subject\r\npublic key field in the issuer\u2019s certificate.",
        //                     "type": "string",
        //                     "maxLength": 128
        //                 },
        //                 "serialNumber": {
        //                     "description": "The string representation of the\r\nhexadecimal value of the serial number without the\r\nprefix \"0x\" and without leading zeroes.",
        //                     "type": "string",
        //                     "maxLength": 40
        //                 },
        //                 "responderURL": {
        //                     "description": "This contains the responder URL (Case insensitive). ",
        //                     "type": "string",
        //                     "maxLength": 2000
        //                 },
        //                 "customData": {
        //                     "$ref": "#/definitions/CustomDataType"
        //                 }
        //             },
        //             "required": [
        //                 "hashAlgorithm",
        //                 "issuerNameHash",
        //                 "issuerKeyHash",
        //                 "serialNumber",
        //                 "responderURL"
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
        //         "ocspRequestData": {
        //             "$ref": "#/definitions/OCSPRequestDataType"
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "ocspRequestData"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a GetCertificateStatus request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomGetCertificateStatusRequestParser">A delegate to parse custom GetCertificateStatus requests.</param>
        public static GetCertificateStatusRequest Parse(JObject                                                    JSON,
                                                        Request_Id                                                 RequestId,
                                                        SourceRouting                                              Destination,
                                                        NetworkPath                                                NetworkPath,
                                                        DateTimeOffset?                                            RequestTimestamp                          = null,
                                                        TimeSpan?                                                  RequestTimeout                            = null,
                                                        EventTracking_Id?                                          EventTrackingId                           = null,
                                                        CustomJObjectParserDelegate<GetCertificateStatusRequest>?  CustomGetCertificateStatusRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var getCertificateStatusRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomGetCertificateStatusRequestParser))
            {
                return getCertificateStatusRequest;
            }

            throw new ArgumentException("The given JSON representation of a GetCertificateStatus request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out GetCertificateStatusRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a GetCertificateStatus request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="GetCertificateStatusRequest">The parsed GetCertificateStatus request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomGetCertificateStatusRequestParser">A delegate to parse custom GetCertificateStatus requests.</param>
        public static Boolean TryParse(JObject                                                    JSON,
                                       Request_Id                                                 RequestId,
                                       SourceRouting                                              Destination,
                                       NetworkPath                                                NetworkPath,
                                       [NotNullWhen(true)]  out GetCertificateStatusRequest?      GetCertificateStatusRequest,
                                       [NotNullWhen(false)] out String?                           ErrorResponse,
                                       DateTimeOffset?                                            RequestTimestamp                          = null,
                                       TimeSpan?                                                  RequestTimeout                            = null,
                                       EventTracking_Id?                                          EventTrackingId                           = null,
                                       CustomJObjectParserDelegate<GetCertificateStatusRequest>?  CustomGetCertificateStatusRequestParser   = null)
        {

            try
            {

                GetCertificateStatusRequest = null;

                #region OCSPRequestData      [mandatory]

                if (!JSON.ParseMandatoryJSON("ocspRequestData",
                                             "OCSP request data",
                                             OCPPv2_1.OCSPRequestData.TryParse,
                                             out OCSPRequestData? OCSPRequestData,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Signatures           [optional, OCPP_CSE]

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

                #region CustomData           [optional]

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


                GetCertificateStatusRequest = new GetCertificateStatusRequest(

                                                  Destination,
                                                  OCSPRequestData,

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

                if (CustomGetCertificateStatusRequestParser is not null)
                    GetCertificateStatusRequest = CustomGetCertificateStatusRequestParser(JSON,
                                                                                          GetCertificateStatusRequest);

                return true;

            }
            catch (Exception e)
            {
                GetCertificateStatusRequest  = null;
                ErrorResponse                = "The given JSON representation of a GetCertificateStatus request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomGetCertificateStatusRequestSerializer = null, CustomOCSPRequestDataSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomGetCertificateStatusRequestSerializer">A delegate to serialize custom GetCertificateStatus requests.</param>
        /// <param name="CustomOCSPRequestDataSerializer">A delegate to serialize custom OCSP request data.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                        IncludeJSONLDContext                          = false,
                              CustomJObjectSerializerDelegate<GetCertificateStatusRequest>?  CustomGetCertificateStatusRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<OCSPRequestData>?              CustomOCSPRequestDataSerializer               = null,
                              CustomJObjectSerializerDelegate<Signature>?                    CustomSignatureSerializer                     = null,
                              CustomJObjectSerializerDelegate<CustomData>?                   CustomCustomDataSerializer                    = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",          DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("ocspRequestData",   OCSPRequestData.     ToJSON(CustomOCSPRequestDataSerializer,
                                                                                                CustomCustomDataSerializer)),

                           Signatures.Any()
                               ? new JProperty("signatures",        new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                               CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",        CustomData.          ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomGetCertificateStatusRequestSerializer is not null
                       ? CustomGetCertificateStatusRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out GetCertificateStatusRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a GetCertificateStatus request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="GetCertificateStatusRequest">The GetCertificateStatus request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomGetCertificateStatusRequestParser">A delegate to read custom GetCertificateStatus requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                               CBOR,
                                           Request_Id                                              RequestId,
                                           SourceRouting                                           Destination,
                                           NetworkPath                                             NetworkPath,
                                           [NotNullWhen(true)]  out GetCertificateStatusRequest?   GetCertificateStatusRequest,
                                           [NotNullWhen(false)] out String?                        ErrorResponse,
                                           DateTimeOffset?                                         RequestTimestamp                          = null,
                                           TimeSpan?                                               RequestTimeout                            = null,
                                           EventTracking_Id?                                       EventTrackingId                           = null,
                                           CustomCBORParserDelegate<GetCertificateStatusRequest>?  CustomGetCertificateStatusRequestParser   = null)
        {

            try
            {

                GetCertificateStatusRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a GetCertificateStatus request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatory("ocspRequestData",
                                         "OCSP request data",
                                         OCPPv2_1.OCSPRequestData.TryParseCBOR,
                                         out OCSPRequestData? OCSPRequestData,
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


                GetCertificateStatusRequest = new GetCertificateStatusRequest(

                                                  Destination,
                                                  OCSPRequestData,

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

                if (CustomGetCertificateStatusRequestParser is not null)
                    GetCertificateStatusRequest = CustomGetCertificateStatusRequestParser(CBOR,
                                                                                         GetCertificateStatusRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                GetCertificateStatusRequest = null;
                ErrorResponse = "The given CBOR representation of a GetCertificateStatus request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomGetCertificateStatusRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this GetCertificateStatus request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomGetCertificateStatusRequestSerializer">A delegate to serialize custom GetCertificateStatus requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<GetCertificateStatusRequest>? CustomGetCertificateStatusRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("ocspRequestData",           OCSPRequestData.ToCBOR()),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomGetCertificateStatusRequestSerializer is not null
                       ? CustomGetCertificateStatusRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (GetCertificateStatusRequest1, GetCertificateStatusRequest2)

        /// <summary>
        /// Compares two GetCertificateStatus requests for equality.
        /// </summary>
        /// <param name="GetCertificateStatusRequest1">A GetCertificateStatus request.</param>
        /// <param name="GetCertificateStatusRequest2">Another GetCertificateStatus request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (GetCertificateStatusRequest? GetCertificateStatusRequest1,
                                           GetCertificateStatusRequest? GetCertificateStatusRequest2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(GetCertificateStatusRequest1, GetCertificateStatusRequest2))
                return true;

            // If one is null, but not both, return false.
            if (GetCertificateStatusRequest1 is null || GetCertificateStatusRequest2 is null)
                return false;

            return GetCertificateStatusRequest1.Equals(GetCertificateStatusRequest2);

        }

        #endregion

        #region Operator != (GetCertificateStatusRequest1, GetCertificateStatusRequest2)

        /// <summary>
        /// Compares two GetCertificateStatus requests for inequality.
        /// </summary>
        /// <param name="GetCertificateStatusRequest1">A GetCertificateStatus request.</param>
        /// <param name="GetCertificateStatusRequest2">Another GetCertificateStatus request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (GetCertificateStatusRequest? GetCertificateStatusRequest1,
                                           GetCertificateStatusRequest? GetCertificateStatusRequest2)

            => !(GetCertificateStatusRequest1 == GetCertificateStatusRequest2);

        #endregion

        #endregion

        #region IEquatable<GetCertificateStatusRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two GetCertificateStatus requests for equality.
        /// </summary>
        /// <param name="Object">A GetCertificateStatus request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is GetCertificateStatusRequest getCertificateStatusRequest &&
                   Equals(getCertificateStatusRequest);

        #endregion

        #region Equals(GetCertificateStatusRequest)

        /// <summary>
        /// Compares two GetCertificateStatus requests for equality.
        /// </summary>
        /// <param name="GetCertificateStatusRequest">A GetCertificateStatus request to compare with.</param>
        public override Boolean Equals(GetCertificateStatusRequest? GetCertificateStatusRequest)

            => GetCertificateStatusRequest is not null &&

               OCSPRequestData.Equals(GetCertificateStatusRequest.OCSPRequestData) &&

               base.    GenericEquals(GetCertificateStatusRequest);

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

            => $"GetCertificateStatus: {OCSPRequestData.SerialNumber}";

        #endregion

    }

}
