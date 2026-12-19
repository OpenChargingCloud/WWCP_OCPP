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

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// The CertificateSigned request.
    /// </summary>
    public class CertificateSignedRequest : ARequest<CertificateSignedRequest>,
                                            IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/certificateSignedRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext           Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The signed PEM encoded X.509 certificates.
        /// This can also contain the necessary sub CA certificates.
        /// 
        /// This can also contain the necessary sub CA certificates.
        /// In that case, the order of the bundle should follow the
        /// certificate chain, starting from the leaf certificate.
        /// The Configuration Variable MaxCertificateChainSize can
        /// be used to limit the maximum size of this field.
        /// </summary>
        [Mandatory]
        public OCPP.CertificateChain   CertificateChain    { get; }


        /// <summary>
        /// Indicates the type of the signed certificate that
        /// is returned.When omitted the certificate is used for both
        /// the 15118 connection(if implemented) and the Charging
        /// Station to CSMS connection.This field is required when a
        /// typeOfCertificate was included in the
        /// SignCertificateRequest that requested this certificate to
        /// be signed AND both the 15118 connection and the
        /// Charging Station connection are implemented.
        /// </summary>
        [Optional]
        public CertificateSigningUse?  CertificateType             { get; }

        /// <summary>
        /// The optional identification of the SignCertificate request this
        /// certificate was signed for.
        /// </summary>
        /// <remarks>
        /// OCPP 2.1 has it, and it was neither read nor written: a charging
        /// station could not tell which of its requests a certificate answers.
        /// </remarks>
        [Optional]
        public Int32?                  SignCertificateRequestId    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a certificate signing request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="CertificateChain">The signed PEM encoded X.509 certificates. This can also contain the necessary sub CA certificates.</param>
        /// <param name="CertificateType">The certificate/key usage.</param>
        /// <param name="SignCertificateRequestId">The optional identification of the SignCertificate request this certificate was signed for.</param>
        ///
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">The timeout of this request.</param>
        /// <param name="EventTrackingId">An event tracking identification for correlating this request with other events.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public CertificateSignedRequest(SourceRouting            Destination,
                                        OCPP.CertificateChain    CertificateChain,
                                        CertificateSigningUse?   CertificateType            = null,
                                        Int32?                   SignCertificateRequestId   = null,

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
                   nameof(CertificateSignedRequest)[..^7],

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

            this.CertificateChain          = CertificateChain;
            this.CertificateType           = CertificateType;
            this.SignCertificateRequestId  = SignCertificateRequestId;

            unchecked
            {
                hashCode = this.CertificateChain.          GetHashCode()       * 7 ^
                          (this.CertificateType?.          GetHashCode() ?? 0) * 5 ^
                          (this.SignCertificateRequestId?. GetHashCode() ?? 0) * 3 ^
                           base.                           GetHashCode();
            }

        }

        #endregion


        #region Documentation

        // {
        //     "$schema": "http://json-schema.org/draft-06/schema#",
        //     "$id": "urn:OCPP:Cp:2:2025:1:CertificateSignedRequest",
        //     "comment": "OCPP 2.1 Edition 1 (c) OCA, Creative Commons Attribution-NoDerivatives 4.0 International Public License",
        //     "definitions": {
        //         "CertificateSigningUseEnumType": {
        //             "description": "Indicates the type of the signed certificate that is returned. When omitted the certificate is used for both the 15118 connection (if implemented) and the Charging Station to CSMS connection. This field is required when a typeOfCertificate was included in the &lt;&lt;signcertificaterequest,SignCertificateRequest&gt;&gt; that requested this certificate to be signed AND both the 15118 connection and the Charging Station connection are implemented.",
        //             "javaType": "CertificateSigningUseEnum",
        //             "type": "string",
        //             "additionalProperties": false,
        //             "enum": [
        //                 "ChargingStationCertificate",
        //                 "V2GCertificate",
        //                 "V2G20Certificate"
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
        //         "certificateChain": {
        //             "description": "The signed PEM encoded X.509 certificate. This SHALL also contain the necessary sub CA certificates, when applicable. The order of the bundle follows the certificate chain, starting from the leaf certificate.\r\n\r\nThe Configuration Variable &lt;&lt;configkey-max-certificate-chain-size,MaxCertificateChainSize&gt;&gt; can be used to limit the maximum size of this field.",
        //             "type": "string",
        //             "maxLength": 10000
        //         },
        //         "certificateType": {
        //             "$ref": "#/definitions/CertificateSigningUseEnumType"
        //         },
        //         "requestId": {
        //             "description": "RequestId to correlate this message with the SignCertificateRequest.",
        //             "type": "integer"
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "certificateChain"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a CertificateSigned request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomCertificateSignedRequestParser">A delegate to parse custom CertificateSigned requests.</param>
        public static CertificateSignedRequest Parse(JObject                                                 JSON,
                                                     Request_Id                                              RequestId,
                                                     SourceRouting                                           Destination,
                                                     NetworkPath                                             NetworkPath,
                                                     DateTimeOffset?                                         RequestTimestamp                       = null,
                                                     TimeSpan?                                               RequestTimeout                         = null,
                                                     EventTracking_Id?                                       EventTrackingId                        = null,
                                                     CustomJObjectParserDelegate<CertificateSignedRequest>?  CustomCertificateSignedRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var certificateSignedRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomCertificateSignedRequestParser))
            {
                return certificateSignedRequest;
            }

            throw new ArgumentException("The given JSON representation of a CertificateSigned request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out CertificateSignedRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a CertificateSigned request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="CertificateSignedRequest">The parsed CertificateSigned request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomCertificateSignedRequestParser">A delegate to parse custom CertificateSigned requests.</param>
        public static Boolean TryParse(JObject                                                 JSON,
                                       Request_Id                                              RequestId,
                                       SourceRouting                                           Destination,
                                       NetworkPath                                             NetworkPath,
                                       [NotNullWhen(true)]  out CertificateSignedRequest?      CertificateSignedRequest,
                                       [NotNullWhen(false)] out String?                        ErrorResponse,
                                       DateTimeOffset?                                         RequestTimestamp                       = null,
                                       TimeSpan?                                               RequestTimeout                         = null,
                                       EventTracking_Id?                                       EventTrackingId                        = null,
                                       CustomJObjectParserDelegate<CertificateSignedRequest>?  CustomCertificateSignedRequestParser   = null)
        {

            try
            {

                CertificateSignedRequest = null;

                #region CertificateChain     [mandatory]

                if (!JSON.ParseMandatoryText("certificateChain",
                                             "certificate chain",
                                             out String? certificateChainText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!OCPP.CertificateChain.TryParse(certificateChainText,
                                                    out var CertificateChain,
                                                    out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region CertificateType      [optional]

                if (JSON.ParseOptional("certificateType",
                                       "certificate signing use",
                                       CertificateSigningUse.TryParse,
                                       out CertificateSigningUse? CertificateType,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region SignCertificateRequestId    [optional]

                if (JSON.ParseOptional("requestId",
                                       "SignCertificate request identification",
                                       out Int32? SignCertificateRequestId,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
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


                CertificateSignedRequest = new CertificateSignedRequest(

                                               Destination,
                                               CertificateChain,
                                               CertificateType,
                                               SignCertificateRequestId,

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

                if (CustomCertificateSignedRequestParser is not null)
                    CertificateSignedRequest = CustomCertificateSignedRequestParser(JSON,
                                                                                    CertificateSignedRequest);

                return true;

            }
            catch (Exception e)
            {
                CertificateSignedRequest  = null;
                ErrorResponse             = "The given JSON representation of a CertificateSigned request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomCertificateSignedRequestSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomCertificateSignedRequestSerializer">A delegate to serialize custom CertificateSigned requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                     IncludeJSONLDContext                       = false,
                              CustomJObjectSerializerDelegate<CertificateSignedRequest>?  CustomCertificateSignedRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?                 CustomSignatureSerializer                  = null,
                              CustomJObjectSerializerDelegate<CustomData>?                CustomCustomDataSerializer                 = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",           DefaultJSONLDContext. ToString())
                               : null,

                                 new JProperty("certificateChain",   CertificateChain.     ToString()),

                           CertificateType.HasValue
                               ? new JProperty("certificateType",    CertificateType.Value.ToString())
                               : null,

                           SignCertificateRequestId.HasValue
                               ? new JProperty("requestId",          SignCertificateRequestId.Value)
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",         new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                                CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",         CustomData.           ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomCertificateSignedRequestSerializer is not null
                       ? CustomCertificateSignedRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out CertificateSignedRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a CertificateSigned request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="CertificateSignedRequest">The CertificateSigned request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomCertificateSignedRequestParser">A delegate to read custom CertificateSigned requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                            CBOR,
                                           Request_Id                                           RequestId,
                                           SourceRouting                                        Destination,
                                           NetworkPath                                          NetworkPath,
                                           [NotNullWhen(true)]  out CertificateSignedRequest?   CertificateSignedRequest,
                                           [NotNullWhen(false)] out String?                     ErrorResponse,
                                           DateTimeOffset?                                      RequestTimestamp                       = null,
                                           TimeSpan?                                            RequestTimeout                         = null,
                                           EventTracking_Id?                                    EventTrackingId                        = null,
                                           CustomCBORParserDelegate<CertificateSignedRequest>?  CustomCertificateSignedRequestParser   = null)
        {

            try
            {

                CertificateSignedRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a CertificateSigned request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("certificateChain",
                                             "certificate chain",
                                             out var certificateChainText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!OCPP.CertificateChain.TryParse(certificateChainText,
                                                    out var CertificateChain,
                                                    out ErrorResponse))
                {
                    return false;
                }

                CertificateSigningUse? CertificateType = null;

                if (CBOR.ParseOptionalText("certificateType",
                                           "certificate signing use",
                                           out var CertificateTypeText,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;


                    if (!global::cloud.charging.open.protocols.OCPPv2_1.CertificateSigningUse.TryParse(CertificateTypeText!, out var CertificateTypeValue))
                    {
                        ErrorResponse = $"Invalid certificate signing use '{CertificateTypeText}'!";
                        return false;
                    }

                    CertificateType = CertificateTypeValue;

                }

                if (ErrorResponse is not null)
                    return false;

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


                CertificateSignedRequest = new CertificateSignedRequest(

                                               Destination,
                                               CertificateChain,
                                               CertificateType,
                                               SignCertificateRequestId,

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

                if (CustomCertificateSignedRequestParser is not null)
                    CertificateSignedRequest = CustomCertificateSignedRequestParser(CBOR,
                                                                                   CertificateSignedRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                CertificateSignedRequest = null;
                ErrorResponse = "The given CBOR representation of a CertificateSigned request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomCertificateSignedRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this CertificateSigned request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomCertificateSignedRequestSerializer">A delegate to serialize custom CertificateSigned requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<CertificateSignedRequest>? CustomCertificateSignedRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("certificateChain",          CBORValue.FromText(CertificateChain.ToString())),
                           ("certificateType",           OCPPCBORExtensions.Text(CertificateType?.ToString())),
                           ("requestId",                 OCPPCBORExtensions.Int(SignCertificateRequestId)),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomCertificateSignedRequestSerializer is not null
                       ? CustomCertificateSignedRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (CertificateSignedRequest1, CertificateSignedRequest2)

        /// <summary>
        /// Compares two CertificateSigned requests for equality.
        /// </summary>
        /// <param name="CertificateSignedRequest1">A CertificateSigned request.</param>
        /// <param name="CertificateSignedRequest2">Another CertificateSigned request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (CertificateSignedRequest? CertificateSignedRequest1,
                                           CertificateSignedRequest? CertificateSignedRequest2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(CertificateSignedRequest1, CertificateSignedRequest2))
                return true;

            // If one is null, but not both, return false.
            if (CertificateSignedRequest1 is null || CertificateSignedRequest2 is null)
                return false;

            return CertificateSignedRequest1.Equals(CertificateSignedRequest2);

        }

        #endregion

        #region Operator != (CertificateSignedRequest1, CertificateSignedRequest2)

        /// <summary>
        /// Compares two CertificateSigned requests for inequality.
        /// </summary>
        /// <param name="CertificateSignedRequest1">A CertificateSigned request.</param>
        /// <param name="CertificateSignedRequest2">Another CertificateSigned request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (CertificateSignedRequest? CertificateSignedRequest1,
                                           CertificateSignedRequest? CertificateSignedRequest2)

            => !(CertificateSignedRequest1 == CertificateSignedRequest2);

        #endregion

        #endregion

        #region IEquatable<CertificateSignedRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two CertificateSigned requests for equality.
        /// </summary>
        /// <param name="Object">A CertificateSigned request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is CertificateSignedRequest certificateSignedRequest &&
                   Equals(certificateSignedRequest);

        #endregion

        #region Equals(CertificateSignedRequest)

        /// <summary>
        /// Compares two CertificateSigned requests for equality.
        /// </summary>
        /// <param name="CertificateSignedRequest">A CertificateSigned request to compare with.</param>
        public override Boolean Equals(CertificateSignedRequest? CertificateSignedRequest)

            => CertificateSignedRequest is not null &&

               CertificateChain.Equals(CertificateSignedRequest.CertificateChain) &&

            ((!CertificateType.HasValue && !CertificateSignedRequest.CertificateType.HasValue) ||
               CertificateType.HasValue &&  CertificateSignedRequest.CertificateType.HasValue && CertificateType.Value.Equals(CertificateSignedRequest.CertificateType.Value)) &&

               Nullable.Equals(SignCertificateRequestId, CertificateSignedRequest.SignCertificateRequestId) &&

               base.     GenericEquals(CertificateSignedRequest);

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

            => CertificateChain.ToString();

        #endregion

    }

}
