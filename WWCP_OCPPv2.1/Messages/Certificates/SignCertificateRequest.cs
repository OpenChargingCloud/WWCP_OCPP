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
    /// The SignCertificate request.
    /// </summary>
    public class SignCertificateRequest : ARequest<SignCertificateRequest>,
                                          IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/cs/signCertificateRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext           Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The PEM encoded RFC 2986 certificate signing request (CSR)
        /// [max 5500].
        /// </summary>
        [Mandatory]
        public String                  CSR                         { get; }

        /// <summary>
        /// The optional identification of this SignCertificate request, which
        /// the CertificateSigned request answering it carries.
        /// </summary>
        /// <remarks>
        /// Optional in OCPP 2.1, and it was never read: every SignCertificate
        /// request received came out with the identification 1.
        /// </remarks>
        [Optional]
        public Int32?                  SignCertificateRequestId    { get; }

        /// <summary>
        /// Whether the certificate is to be used for both the 15118 connection (if implemented)
        /// and the charging station to central system (CSMS) connection.
        /// </summary>
        [Optional]
        public CertificateSigningUse?  CertificateType             { get; }

        /// <summary>
        /// The optional hash of the root certificate the charging station wants
        /// the new certificate to be issued under.
        /// </summary>
        [Optional]
        public CertificateHashData?    HashRootCertificate         { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new SignCertificate request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="SignCertificateRequestId">An optional request identification to match this message with the CertificateSigned request.</param>
        /// <param name="CSR">The PEM encoded RFC 2986 certificate signing request (CSR) [max 5500].</param>
        /// <param name="CertificateType">Whether the certificate is to be used for both the 15118 connection (if implemented) and the charging station to central system (CSMS) connection.</param>
        /// <param name="HashRootCertificate">The optional hash of the root certificate the new certificate is to be issued under.</param>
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
        public SignCertificateRequest(SourceRouting            Destination,
                                      Int32?                   SignCertificateRequestId,
                                      String                   CSR,
                                      CertificateSigningUse?   CertificateType       = null,
                                      CertificateHashData?     HashRootCertificate   = null,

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
                   nameof(SignCertificateRequest)[..^7],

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

            this.CSR                       = CSR;
            this.SignCertificateRequestId  = SignCertificateRequestId;
            this.CertificateType           = CertificateType;
            this.HashRootCertificate       = HashRootCertificate;

            unchecked
            {

                hashCode =  this.CSR.                      GetHashCode()       * 11 ^
                           (this.SignCertificateRequestId?.GetHashCode() ?? 0) *  7 ^
                           (this.CertificateType?.         GetHashCode() ?? 0) *  5 ^
                           (this.HashRootCertificate?.     GetHashCode() ?? 0) *  3 ^
                            base.                          GetHashCode();

            }

        }

        #endregion


        //ToDo: This request has a breaking change in OCPP v2.1!

        #region Documentation

        // {
        //     "$schema": "http://json-schema.org/draft-06/schema#",
        //     "$id": "urn:OCPP:Cp:2:2025:1:SignCertificateRequest",
        //     "comment": "OCPP 2.1 Edition 1 (c) OCA, Creative Commons Attribution-NoDerivatives 4.0 International Public License",
        //     "definitions": {
        //         "CertificateSigningUseEnumType": {
        //             "description": "Indicates the type of certificate that is to be signed. When omitted the certificate is to be used for both the 15118 connection (if implemented) and the Charging Station to CSMS connection.",
        //             "javaType": "CertificateSigningUseEnum",
        //             "type": "string",
        //             "additionalProperties": false,
        //             "enum": [
        //                 "ChargingStationCertificate",
        //                 "V2GCertificate",
        //                 "V2G20Certificate"
        //             ]
        //         },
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
        //         "CertificateHashDataType": {
        //             "javaType": "CertificateHashData",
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
        //                 "customData": {
        //                     "$ref": "#/definitions/CustomDataType"
        //                 }
        //             },
        //             "required": [
        //                 "hashAlgorithm",
        //                 "issuerNameHash",
        //                 "issuerKeyHash",
        //                 "serialNumber"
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
        //         "csr": {
        //             "description": "The Charging Station SHALL send the public key in form of a Certificate Signing Request (CSR) as described in RFC 2986 [22] and then PEM encoded, using the &lt;&lt;signcertificaterequest,SignCertificateRequest&gt;&gt; message.",
        //             "type": "string",
        //             "maxLength": 5500
        //         },
        //         "certificateType": {
        //             "$ref": "#/definitions/CertificateSigningUseEnumType"
        //         },
        //         "hashRootCertificate": {
        //             "$ref": "#/definitions/CertificateHashDataType"
        //         },
        //         "requestId": {
        //             "description": "*(2.1)* RequestId to match this message with the CertificateSignedRequest.",
        //             "type": "integer"
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "csr"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a SignCertificate request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomSignCertificateRequestParser">A delegate to parse custom SignCertificate requests.</param>
        public static SignCertificateRequest Parse(JObject                                               JSON,
                                                   Request_Id                                            RequestId,
                                                   SourceRouting                                         Destination,
                                                   NetworkPath                                           NetworkPath,
                                                   DateTimeOffset?                                       RequestTimestamp                     = null,
                                                   TimeSpan?                                             RequestTimeout                       = null,
                                                   EventTracking_Id?                                     EventTrackingId                      = null,
                                                   CustomJObjectParserDelegate<SignCertificateRequest>?  CustomSignCertificateRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var signCertificateRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomSignCertificateRequestParser))
            {
                return signCertificateRequest;
            }

            throw new ArgumentException("The given JSON representation of a SignCertificate request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out SignCertificateRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a SignCertificate request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="SignCertificateRequest">The parsed SignCertificate request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomSignCertificateRequestParser">A delegate to parse custom SignCertificate requests.</param>
        public static Boolean TryParse(JObject                                               JSON,
                                       Request_Id                                            RequestId,
                                       SourceRouting                                         Destination,
                                       NetworkPath                                           NetworkPath,
                                       [NotNullWhen(true)]  out SignCertificateRequest?      SignCertificateRequest,
                                       [NotNullWhen(false)] out String?                      ErrorResponse,
                                       DateTimeOffset?                                       RequestTimestamp                     = null,
                                       TimeSpan?                                             RequestTimeout                       = null,
                                       EventTracking_Id?                                     EventTrackingId                      = null,
                                       CustomJObjectParserDelegate<SignCertificateRequest>?  CustomSignCertificateRequestParser   = null)
        {

            try
            {

                SignCertificateRequest = null;

                #region SignCertificateRequestId    [optional]

                // Optional, as OCPP 2.1 has it - and OCPP 2.0.1, which has none.
                if (JSON.ParseOptional("requestId",
                                       "SignCertificate request identification",
                                       out Int32? SignCertificateRequestId,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region HashRootCertificate         [optional]

                if (JSON.ParseOptionalJSON("hashRootCertificate",
                                           "hash of the root certificate",
                                           CertificateHashData.TryParse,
                                           out CertificateHashData? HashRootCertificate,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region CSR                         [mandatory]

                if (!JSON.ParseMandatoryText("csr",
                                             "certificate signing request",
                                             out String? CSR,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region CertificateType             [optional]

                if (JSON.ParseOptional("certificateType",
                                       "certificate type",
                                       CertificateSigningUse.TryParse,
                                       out CertificateSigningUse? CertificateType,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Signatures                  [optional, OCPP_CSE]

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

                #region CustomData                  [optional]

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


                SignCertificateRequest = new SignCertificateRequest(

                                             Destination,
                                             SignCertificateRequestId,
                                             CSR,
                                             CertificateType,
                                             HashRootCertificate,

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

                if (CustomSignCertificateRequestParser is not null)
                    SignCertificateRequest = CustomSignCertificateRequestParser(JSON,
                                                                                SignCertificateRequest);

                return true;

            }
            catch (Exception e)
            {
                SignCertificateRequest  = null;
                ErrorResponse           = "The given JSON representation of a SignCertificate request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomSignCertificateRequestSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomSignCertificateRequestSerializer">A delegate to serialize custom SignCertificate requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                   IncludeJSONLDContext                     = false,
                              CustomJObjectSerializerDelegate<SignCertificateRequest>?  CustomSignCertificateRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?               CustomSignatureSerializer                = null,
                              CustomJObjectSerializerDelegate<CustomData>?              CustomCustomDataSerializer               = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",          DefaultJSONLDContext. ToString())
                               : null,

                                 new JProperty("csr",                   CSR),

                           SignCertificateRequestId.HasValue
                               ? new JProperty("requestId",             SignCertificateRequestId.Value)
                               : null,

                           CertificateType.HasValue
                               ? new JProperty("certificateType",       CertificateType.Value.ToString())
                               : null,

                           HashRootCertificate is not null
                               ? new JProperty("hashRootCertificate",   HashRootCertificate.ToJSON(CustomCustomDataSerializer: CustomCustomDataSerializer))
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",        new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                               CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",        CustomData.           ToJSON(CustomCustomDataSerializer))
                               : null


                       );

            return CustomSignCertificateRequestSerializer is not null
                       ? CustomSignCertificateRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out SignCertificateRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a SignCertificate request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="SignCertificateRequest">The SignCertificate request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomSignCertificateRequestParser">A delegate to read custom SignCertificate requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                          CBOR,
                                           Request_Id                                         RequestId,
                                           SourceRouting                                      Destination,
                                           NetworkPath                                        NetworkPath,
                                           [NotNullWhen(true)]  out SignCertificateRequest?   SignCertificateRequest,
                                           [NotNullWhen(false)] out String?                   ErrorResponse,
                                           DateTimeOffset?                                    RequestTimestamp                     = null,
                                           TimeSpan?                                          RequestTimeout                       = null,
                                           EventTracking_Id?                                  EventTrackingId                      = null,
                                           CustomCBORParserDelegate<SignCertificateRequest>?  CustomSignCertificateRequestParser   = null)
        {

            try
            {

                SignCertificateRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a SignCertificate request is not a map!";
                    return false;
                }

                Int32? SignCertificateRequestId = null;

                if (CBOR.ParseOptionalInt64("requestId",
                                             "SignCertificate request identification",
                                             out var SignCertificateRequestIdNumber,
                                             out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;


                    if (SignCertificateRequestIdNumber is not Int64 SignCertificateRequestIdValue || SignCertificateRequestIdValue < Int32.MinValue || SignCertificateRequestIdValue > Int32.MaxValue)
                    {
                        ErrorResponse = $"Invalid SignCertificate request identification '{SignCertificateRequestIdNumber}'!";
                        return false;
                    }

                    SignCertificateRequestId = (Int32) SignCertificateRequestIdValue;

                }

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("hashRootCertificate",
                                   "hash of the root certificate",
                                   OCPPv2_1.CertificateHashData.TryParseCBOR,
                                   out CertificateHashData? HashRootCertificate,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                if (!CBOR.ParseMandatoryText("csr",
                                       "certificate signing request",
                                       out var CSR,
                                       out ErrorResponse))
                {
                    return false;
                }

                CertificateSigningUse? CertificateType = null;

                if (CBOR.ParseOptionalText("certificateType",
                                           "certificate type",
                                           out var CertificateTypeText,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;


                    if (!global::cloud.charging.open.protocols.OCPPv2_1.CertificateSigningUse.TryParse(CertificateTypeText!, out var CertificateTypeValue))
                    {
                        ErrorResponse = $"Invalid certificate type '{CertificateTypeText}'!";
                        return false;
                    }

                    CertificateType = CertificateTypeValue;

                }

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


                SignCertificateRequest = new SignCertificateRequest(

                                             Destination,
                                             SignCertificateRequestId,
                                             CSR,
                                             CertificateType,
                                             HashRootCertificate,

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

                if (CustomSignCertificateRequestParser is not null)
                    SignCertificateRequest = CustomSignCertificateRequestParser(CBOR,
                                                                               SignCertificateRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SignCertificateRequest = null;
                ErrorResponse = "The given CBOR representation of a SignCertificate request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomSignCertificateRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this SignCertificate request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomSignCertificateRequestSerializer">A delegate to serialize custom SignCertificate requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<SignCertificateRequest>? CustomSignCertificateRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("requestId",                 OCPPCBORExtensions.Int(SignCertificateRequestId)),
                           ("hashRootCertificate",       HashRootCertificate?.ToCBOR()),
                           ("csr",                       CBORValue.FromText(CSR)),
                           ("certificateType",           OCPPCBORExtensions.Text(CertificateType?.ToString())),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomSignCertificateRequestSerializer is not null
                       ? CustomSignCertificateRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (SignCertificateRequest1, SignCertificateRequest2)

        /// <summary>
        /// Compares two SignCertificate requests for equality.
        /// </summary>
        /// <param name="SignCertificateRequest1">A SignCertificate request.</param>
        /// <param name="SignCertificateRequest2">Another SignCertificate request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (SignCertificateRequest? SignCertificateRequest1,
                                           SignCertificateRequest? SignCertificateRequest2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(SignCertificateRequest1, SignCertificateRequest2))
                return true;

            // If one is null, but not both, return false.
            if (SignCertificateRequest1 is null || SignCertificateRequest2 is null)
                return false;

            return SignCertificateRequest1.Equals(SignCertificateRequest2);

        }

        #endregion

        #region Operator != (SignCertificateRequest1, SignCertificateRequest2)

        /// <summary>
        /// Compares two SignCertificate requests for inequality.
        /// </summary>
        /// <param name="SignCertificateRequest1">A SignCertificate request.</param>
        /// <param name="SignCertificateRequest2">Another SignCertificate request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (SignCertificateRequest? SignCertificateRequest1,
                                           SignCertificateRequest? SignCertificateRequest2)

            => !(SignCertificateRequest1 == SignCertificateRequest2);

        #endregion

        #endregion

        #region IEquatable<SignCertificateRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two SignCertificate requests for equality.
        /// </summary>
        /// <param name="Object">A SignCertificate request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is SignCertificateRequest signCertificateRequest &&
                   Equals(signCertificateRequest);

        #endregion

        #region Equals(SignCertificateRequest)

        /// <summary>
        /// Compares two SignCertificate requests for equality.
        /// </summary>
        /// <param name="SignCertificateRequest">A SignCertificate request to compare with.</param>
        public override Boolean Equals(SignCertificateRequest? SignCertificateRequest)

            => SignCertificateRequest is not null &&

               CSR.                     Equals(SignCertificateRequest.CSR)                      &&
               Nullable.Equals(SignCertificateRequestId, SignCertificateRequest.SignCertificateRequestId) &&
               Nullable.Equals(CertificateType,          SignCertificateRequest.CertificateType)          &&

             ((HashRootCertificate is null && SignCertificateRequest.HashRootCertificate is null) ||
              (HashRootCertificate is not null && HashRootCertificate.Equals(SignCertificateRequest.HashRootCertificate))) &&

               base.GenericEquals(SignCertificateRequest);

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

                   $"{CSR.SubstringMax(20)},",

                   CertificateType.HasValue
                       ? $" ({CertificateType})"
                       : ""

               );

        #endregion

    }

}
