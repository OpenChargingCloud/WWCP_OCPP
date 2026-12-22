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

namespace cloud.charging.open.protocols.OCPPv1_6.CS
{

    /// <summary>
    /// The CertificateSigned request.
    /// </summary>
    [SecurityExtensions]
    public class CertificateSignedRequest : ARequest<CertificateSignedRequest>,
                                            IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v1.6/cs/certificateSignedRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext     Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The signed PEM encoded X.509 certificates.
        /// This can also contain the necessary sub CA certificates.
        /// </summary>
        public CertificateChain  CertificateChain    { get; }

        /// <summary>
        /// The id of the EnrollCertificate request this answers, where it answers one
        /// (white paper "Certificate Enrollment over OCPP", section 7.1).
        /// </summary>
        [Optional]
        public Int32?   SignCertificateRequestId    { get; }

        /// <summary>
        /// The certificate type, e.g. ModbusTLSClientCertificate; null for the
        /// charge point's own certificate, as without the field.
        /// </summary>
        [Optional]
        public String?  CertificateType             { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a CertificateSigned request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="CertificateChain">The signed PEM encoded X.509 certificates. This can also contain the necessary sub CA certificates.</param>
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
        /// <param name="SignCertificateRequestId">The id of the EnrollCertificate request this answers.</param>
        /// <param name="CertificateType">The certificate type; null for the charge point's own certificate.</param>
        public CertificateSignedRequest(SourceRouting            Destination,
                                        CertificateChain         CertificateChain,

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
                                        CancellationToken        CancellationToken     = default,
                                        Int32?                   SignCertificateRequestId   = null,
                                        String?                  CertificateType            = null)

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
                   SerializationFormat,
                   CancellationToken)

        {

            this.CertificateChain = CertificateChain;
            this.SignCertificateRequestId = SignCertificateRequestId;
            this.CertificateType = CertificateType?.Trim() is { Length: > 0 } certificateType ? certificateType : null;

            unchecked
            {

                hashCode = this.CertificateChain.GetHashCode() * 7 ^
                          (this.SignCertificateRequestId?.GetHashCode() ?? 0) * 5 ^
                          (this.CertificateType?.GetHashCode() ?? 0) * 3 ^
                           base.                 GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //   "$schema": "http://json-schema.org/draft-06/schema#",
        //   "$id": "urn:OCPP:Cp:1.6:2020:3:CertificateSigned.req",
        //     "type": "object",
        //     "properties": {
        //         "certificateChain": {
        //             "type": "string",
        //             "maxLength": 10000
        //         }
        //     },
        //     "additionalProperties": false,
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
        /// <param name="CustomCertificateSignedRequestParser">An optional delegate to parse custom CertificateSigned requests.</param>
        public static CertificateSignedRequest Parse(JObject                                                 JSON,
                                                     Request_Id                                              RequestId,
                                                     SourceRouting                                           Destination,
                                                     NetworkPath                                             NetworkPath,
                                                     DateTimeOffset?                                         RequestTimestamp                       = null,
                                                     TimeSpan?                                               RequestTimeout                         = null,
                                                     EventTracking_Id?                                       EventTrackingId                        = null,
                                                     CustomJObjectParserDelegate<CertificateSignedRequest>?  CustomCertificateSignedRequestParser   = null,
                                                     CustomJObjectParserDelegate<Signature>?                 CustomSignatureParser                  = null,
                                                     CustomJObjectParserDelegate<CustomData>?                CustomCustomDataParser                 = null)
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
                         CustomCertificateSignedRequestParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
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
        /// <param name="CustomCertificateSignedRequestParser">An optional delegate to parse custom CertificateSigned requests.</param>
        /// <param name="CustomSignatureParser">An optional delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">An optional delegate to parse custom CustomData objects.</param>
        public static Boolean TryParse(JObject                                                 JSON,
                                       Request_Id                                              RequestId,
                                       SourceRouting                                           Destination,
                                       NetworkPath                                             NetworkPath,
                                       [NotNullWhen(true)]  out CertificateSignedRequest?      CertificateSignedRequest,
                                       [NotNullWhen(false)] out String?                        ErrorResponse,
                                       DateTimeOffset?                                         RequestTimestamp                       = null,
                                       TimeSpan?                                               RequestTimeout                         = null,
                                       EventTracking_Id?                                       EventTrackingId                        = null,
                                       CustomJObjectParserDelegate<CertificateSignedRequest>?  CustomCertificateSignedRequestParser   = null,
                                       CustomJObjectParserDelegate<Signature>?                 CustomSignatureParser                  = null,
                                       CustomJObjectParserDelegate<CustomData>?                CustomCustomDataParser                 = null)
        {

            try
            {

                CertificateSignedRequest = null;

                #region CertificateChain    [mandatory]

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

                if (CertificateChain is null)
                    return false;

                #endregion

                #region RequestId, CertificateType    [optional]

                if (JSON.ParseOptional("requestId",
                                       "EnrollCertificate request identification",
                                       out Int32? enrollCertificateRequestId,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                String? certificateType = null;

                if (JSON["certificateType"] is JToken certificateTypeToken && certificateTypeToken.Type != JTokenType.Null)
                {

                    if (certificateTypeToken.Type != JTokenType.String)
                    {
                        ErrorResponse = "The certificate type is not a text!";
                        return false;
                    }

                    certificateType = certificateTypeToken.Value<String>();

                }

                #endregion

                #region Signatures          [optional, OCPP_CSE]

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

                #region CustomData          [optional]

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

                                               null,
                                               null,
                                               Signatures,

                                               CustomData,

                                               RequestId,
                                               RequestTimestamp,
                                               RequestTimeout,
                                               EventTrackingId,
                                               NetworkPath,
                                               SignCertificateRequestId: enrollCertificateRequestId,
                                               CertificateType: certificateType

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
        public JObject ToJSON(CustomJObjectSerializerDelegate<CertificateSignedRequest>?  CustomCertificateSignedRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?                 CustomSignatureSerializer                  = null,
                              CustomJObjectSerializerDelegate<CustomData>?                CustomCustomDataSerializer                 = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("certificateChain",   CertificateChain.ToString()),

                           SignCertificateRequestId.HasValue
                               ? new JProperty("requestId",         SignCertificateRequestId.Value)
                               : null,

                           CertificateType is not null
                               ? new JProperty("certificateType",   CertificateType)
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",         new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                                CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",         CustomData.      ToJSON(CustomCustomDataSerializer))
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

                Int32? enrollCertificateRequestId = null;

                if (CBOR.ParseOptionalInt64("requestId",
                                            "EnrollCertificate request identification",
                                            out var requestIdNumber,
                                            out ErrorResponse))
                {

                    if (ErrorResponse is not null)
                        return false;

                    if (requestIdNumber is Int64 requestIdValue)
                    {

                        if (requestIdValue < Int32.MinValue || requestIdValue > Int32.MaxValue)
                        {
                            ErrorResponse = $"Invalid EnrollCertificate request identification '{requestIdValue}'!";
                            return false;
                        }

                        enrollCertificateRequestId = (Int32) requestIdValue;

                    }

                }

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalText("certificateType",
                                       "certificate type",
                                       out var certificateType,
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


                CertificateSignedRequest = new CertificateSignedRequest(

                                               Destination,
                                               CertificateChain,

                                               null,
                                               null,
                                               Signatures,

                                               CustomData,

                                               RequestId,
                                               RequestTimestamp,
                                               RequestTimeout,
                                               EventTrackingId,
                                               NetworkPath,
                                               SignCertificateRequestId: enrollCertificateRequestId,
                                               CertificateType: certificateType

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
                           ("requestId",                 OCPPCBORExtensions.Int(SignCertificateRequestId)),
                           ("certificateType",           OCPPCBORExtensions.Text(CertificateType)),
                           ("signatures",               OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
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
               SignCertificateRequestId == CertificateSignedRequest.SignCertificateRequestId &&
               String.Equals(CertificateType, CertificateSignedRequest.CertificateType, StringComparison.Ordinal) &&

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
