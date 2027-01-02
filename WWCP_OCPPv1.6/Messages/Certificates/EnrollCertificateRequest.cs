/*
 * Copyright (c) 2014-2027 GraphDefined GmbH <achim.friedland@graphdefined.com>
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
    /// The EnrollCertificate request: a central system has a charge point make
    /// a key that never leaves it, and ask for its certificate in
    /// SignCertificate - or, for an SSH key, show it in SignSSHKey (white paper
    /// "Certificate Enrollment over OCPP", section 7.1).
    /// </summary>
    /// <remarks>
    /// A message of this implementation, not of OCPP 1.6, where SignCertificate
    /// and CertificateSigned carry the request id and the certificate type as
    /// optional fields. The charge point answers at once
    /// whether it will; the key is made afterwards, and the request id ties the
    /// signing request and the certificate to this request. Everything a use
    /// case needs beyond the common fields is an extension named by its JSON-LD
    /// context.
    /// </remarks>
    public class EnrollCertificateRequest : ARequest<EnrollCertificateRequest>,
                                            IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v1.6/cs/enrollCertificateRequest");

        /// <summary>
        /// The largest number of characters of a key algorithm.
        /// </summary>
        public const Byte MaxKeyAlgorithmLength = 50;

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext                     Context
            => DefaultJSONLDContext;

        /// <summary>
        /// Chosen by the CSMS; copied into SignCertificate or SignSSHKey and expected in
        /// CertificateSigned or SSHKeySigned.
        /// </summary>
        [Mandatory]
        public Int32                             EnrollCertificateRequestId    { get; }

        /// <summary>
        /// Which kind of certificate.
        /// </summary>
        [Mandatory]
        public String                            CertificateType               { get; }

        /// <summary>
        /// The kind of key, e.g. "ecdsa-p256"; null for the kind of the certificate
        /// replaced, or else the node's default for this type.
        /// </summary>
        [Optional]
        public String?                           KeyAlgorithm                  { get; }

        /// <summary>
        /// Attributes of the subject.
        /// </summary>
        [Optional]
        public CertificateSubject?               Subject                       { get; }

        /// <summary>
        /// The names and addresses the certificate is to cover.
        /// </summary>
        [Optional]
        public SubjectAltNames?                  SubjectAltNames               { get; }

        /// <summary>
        /// The certificate the new one replaces.
        /// </summary>
        [Optional]
        public CertificateHashData?              Replaces                      { get; }

        /// <summary>
        /// The root the certificate is to chain up to; copied into SignCertificate.
        /// </summary>
        [Optional]
        public CertificateHashData?              HashRootCertificate           { get; }

        /// <summary>
        /// One object per use case, named by its JSON-LD context.
        /// </summary>
        [Optional]
        public IEnumerable<EnrollmentExtension>  Extensions                    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new EnrollCertificate request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="EnrollCertificateRequestId">Chosen by the CSMS; copied into SignCertificate or SignSSHKey.</param>
        /// <param name="CertificateType">Which kind of certificate.</param>
        /// <param name="KeyAlgorithm">The kind of key, e.g. "ecdsa-p256".</param>
        /// <param name="Subject">Attributes of the subject.</param>
        /// <param name="SubjectAltNames">The names and addresses the certificate is to cover.</param>
        /// <param name="Replaces">The certificate the new one replaces.</param>
        /// <param name="HashRootCertificate">The root the certificate is to chain up to.</param>
        /// <param name="Extensions">One object per use case, named by its JSON-LD context.</param>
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
        public EnrollCertificateRequest(SourceRouting                      Destination,
                                        Int32                              EnrollCertificateRequestId,
                                        String                             CertificateType,
                                        String?                            KeyAlgorithm          = null,
                                        CertificateSubject?                Subject               = null,
                                        SubjectAltNames?                   SubjectAltNames       = null,
                                        CertificateHashData?               Replaces              = null,
                                        CertificateHashData?               HashRootCertificate   = null,
                                        IEnumerable<EnrollmentExtension>?  Extensions            = null,

                                        IEnumerable<KeyPair>?              SignKeys              = null,
                                        IEnumerable<SignInfo>?             SignInfos             = null,
                                        IEnumerable<Signature>?            Signatures            = null,

                                        CustomData?                        CustomData            = null,

                                        Request_Id?                        RequestId             = null,
                                        DateTimeOffset?                    RequestTimestamp      = null,
                                        TimeSpan?                          RequestTimeout        = null,
                                        EventTracking_Id?                  EventTrackingId       = null,
                                        NetworkPath?                       NetworkPath           = null,
                                        SerializationFormats?              SerializationFormat   = null,
                                        CancellationToken                  CancellationToken     = default)

            : base(Destination,
                   nameof(EnrollCertificateRequest)[..^7],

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

            if (CertificateType.Trim().Length == 0 || CertificateType.Length > MaxKeyAlgorithmLength)
                throw new ArgumentException($"The certificate type must be 1 to {MaxKeyAlgorithmLength} characters!", nameof(CertificateType));

            if (KeyAlgorithm is not null && (KeyAlgorithm.Trim().Length == 0 || KeyAlgorithm.Length > MaxKeyAlgorithmLength))
                throw new ArgumentException($"The key algorithm must be 1 to {MaxKeyAlgorithmLength} characters!", nameof(KeyAlgorithm));

            this.EnrollCertificateRequestId  = EnrollCertificateRequestId;
            this.CertificateType             = CertificateType.Trim();
            this.KeyAlgorithm                = KeyAlgorithm?.Trim();
            this.Subject                     = Subject         is { IsEmpty: false } ? Subject         : null;
            this.SubjectAltNames             = SubjectAltNames is { IsEmpty: false } ? SubjectAltNames : null;
            this.Replaces                    = Replaces;
            this.HashRootCertificate         = HashRootCertificate;
            this.Extensions                  = Extensions?.Distinct().ToArray() ?? [];

            unchecked
            {

                hashCode = this.EnrollCertificateRequestId.GetHashCode()       * 23 ^
                           this.CertificateType.           GetHashCode()       * 19 ^
                          (this.KeyAlgorithm?.             GetHashCode() ?? 0) * 17 ^
                          (this.Subject?.                  GetHashCode() ?? 0) * 13 ^
                          (this.SubjectAltNames?.          GetHashCode() ?? 0) * 11 ^
                          (this.Replaces?.                 GetHashCode() ?? 0) *  7 ^
                          (this.HashRootCertificate?.      GetHashCode() ?? 0) *  5 ^
                           this.Extensions.                CalcHashCode()      *  3 ^
                           base.                           GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "requestId":        4711,
        //     "certificateType":  "ModbusTLSClientCertificate",
        //     "keyAlgorithm":     "ecdsa-p256",
        //     "subject":          { "commonName": "CS001-meter" },
        //     "extensions": [
        //         {
        //             "@context":  "https://open.charging.cloud/context/pki/modbus-tls",
        //             "critical":  true,
        //             "role":      "ReadOnly",
        //             "evses":     [ 1, 2 ],
        //             "use":       "read"
        //         }
        //     ],
        //     "customData":       { ... }
        // }

        #endregion

        #region Extension(Context)

        /// <summary>
        /// The extension of the given context, or null.
        /// </summary>
        /// <param name="Context">A JSON-LD context, e.g. CertificateEnrollment.ModbusTLS.</param>
        public EnrollmentExtension? Extension(String Context)

            => Extensions.FirstOrDefault(extension => extension.Context == Context);

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of an EnrollCertificate request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomEnrollCertificateRequestParser">An optional delegate to parse custom EnrollCertificate requests.</param>
        public static EnrollCertificateRequest Parse(JObject                                                 JSON,
                                                     Request_Id                                              RequestId,
                                                     SourceRouting                                           Destination,
                                                     NetworkPath                                             NetworkPath,
                                                     DateTimeOffset?                                         RequestTimestamp                       = null,
                                                     TimeSpan?                                               RequestTimeout                         = null,
                                                     EventTracking_Id?                                       EventTrackingId                        = null,
                                                     CustomJObjectParserDelegate<EnrollCertificateRequest>?  CustomEnrollCertificateRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var enrollCertificateRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomEnrollCertificateRequestParser))
            {
                return enrollCertificateRequest;
            }

            throw new ArgumentException("The given JSON representation of an EnrollCertificate request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out EnrollCertificateRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of an EnrollCertificate request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="EnrollCertificateRequest">The parsed EnrollCertificate request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomEnrollCertificateRequestParser">An optional delegate to parse custom EnrollCertificate requests.</param>
        public static Boolean TryParse(JObject                                                 JSON,
                                       Request_Id                                              RequestId,
                                       SourceRouting                                           Destination,
                                       NetworkPath                                             NetworkPath,
                                       [NotNullWhen(true)]  out EnrollCertificateRequest?      EnrollCertificateRequest,
                                       [NotNullWhen(false)] out String?                        ErrorResponse,
                                       DateTimeOffset?                                         RequestTimestamp                       = null,
                                       TimeSpan?                                               RequestTimeout                         = null,
                                       EventTracking_Id?                                       EventTrackingId                        = null,
                                       CustomJObjectParserDelegate<EnrollCertificateRequest>?  CustomEnrollCertificateRequestParser   = null)
        {

            try
            {

                EnrollCertificateRequest = null;

                #region RequestId              [mandatory]

                if (!JSON.ParseMandatory("requestId",
                                         "EnrollCertificate request identification",
                                         out Int32 enrollCertificateRequestId,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region CertificateType        [mandatory]

                if (!JSON.ParseMandatoryText("certificateType",
                                             "certificate type",
                                             out String? certificateType,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (certificateType.Trim().Length == 0 || certificateType.Length > MaxKeyAlgorithmLength)
                {
                    ErrorResponse = $"The certificate type is not a text of 1 to {MaxKeyAlgorithmLength} characters!";
                    return false;
                }

                #endregion

                #region KeyAlgorithm           [optional]

                String? keyAlgorithm = null;

                if (JSON["keyAlgorithm"] is JToken keyAlgorithmToken && keyAlgorithmToken.Type != JTokenType.Null)
                {

                    if (keyAlgorithmToken.Type != JTokenType.String ||
                        keyAlgorithmToken.Value<String>() is not String text ||
                        text.Trim().Length == 0 ||
                        text.Length > MaxKeyAlgorithmLength)
                    {
                        ErrorResponse = $"The key algorithm is not a text of 1 to {MaxKeyAlgorithmLength} characters!";
                        return false;
                    }

                    keyAlgorithm = text;

                }

                #endregion

                #region Subject                [optional]

                if (JSON.ParseOptionalJSON("subject",
                                           "subject",
                                           CertificateSubject.TryParse,
                                           out CertificateSubject? subject,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region SubjectAltNames        [optional]

                if (JSON.ParseOptionalJSON("subjectAltNames",
                                           "subject alternative names",
                                           OCPP.SubjectAltNames.TryParse,
                                           out SubjectAltNames? subjectAltNames,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Replaces               [optional]

                if (JSON.ParseOptionalJSON("replaces",
                                           "certificate replaced",
                                           CertificateHashData.TryParse,
                                           out CertificateHashData? replaces,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region HashRootCertificate    [optional]

                if (JSON.ParseOptionalJSON("hashRootCertificate",
                                           "hash of the root certificate",
                                           CertificateHashData.TryParse,
                                           out CertificateHashData? hashRootCertificate,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Extensions             [optional]

                var extensions = new List<EnrollmentExtension>();

                if (JSON["extensions"] is JToken extensionsToken && extensionsToken.Type != JTokenType.Null)
                {

                    if (extensionsToken is not JArray extensionsArray)
                    {
                        ErrorResponse = "The extensions are not an array!";
                        return false;
                    }

                    foreach (var item in extensionsArray)
                    {

                        if (item is not JObject extensionJSON)
                        {
                            ErrorResponse = "An extension is not an object!";
                            return false;
                        }

                        if (!EnrollmentExtension.TryParse(extensionJSON, out var extension, out ErrorResponse))
                            return false;

                        extensions.Add(extension);

                    }

                }

                #endregion

                #region Signatures             [optional, OCPP_CSE]

                if (JSON.ParseOptionalHashSet("signatures",
                                              "cryptographic signatures",
                                              Signature.TryParse,
                                              out HashSet<Signature> signatures,
                                              out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region CustomData             [optional]

                if (JSON.ParseOptionalJSONMayBeNull("customData",
                                                    "custom data",
                                                    WWCP.CustomData.TryParse,
                                                    out CustomData? customData,
                                                    out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                EnrollCertificateRequest = new EnrollCertificateRequest(

                                               Destination,
                                               enrollCertificateRequestId,
                                               certificateType,
                                               keyAlgorithm,
                                               subject,
                                               subjectAltNames,
                                               replaces,
                                               hashRootCertificate,
                                               extensions,

                                               null,
                                               null,
                                               signatures,

                                               customData,

                                               RequestId,
                                               RequestTimestamp,
                                               RequestTimeout,
                                               EventTrackingId,
                                               NetworkPath

                                           );

                if (CustomEnrollCertificateRequestParser is not null)
                    EnrollCertificateRequest = CustomEnrollCertificateRequestParser(JSON,
                                                                                    EnrollCertificateRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                EnrollCertificateRequest  = null;
                ErrorResponse             = "The given JSON representation of an EnrollCertificate request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomEnrollCertificateRequestSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomEnrollCertificateRequestSerializer">A delegate to serialize custom EnrollCertificate requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<EnrollCertificateRequest>?  CustomEnrollCertificateRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?                 CustomSignatureSerializer                  = null,
                              CustomJObjectSerializerDelegate<CustomData>?                CustomCustomDataSerializer                 = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("requestId",             EnrollCertificateRequestId),
                                 new JProperty("certificateType",       CertificateType),

                           KeyAlgorithm is not null
                               ? new JProperty("keyAlgorithm",          KeyAlgorithm)
                               : null,

                           Subject is not null
                               ? new JProperty("subject",               Subject.ToJSON())
                               : null,

                           SubjectAltNames is not null
                               ? new JProperty("subjectAltNames",       SubjectAltNames.ToJSON())
                               : null,

                           Replaces is not null
                               ? new JProperty("replaces",              Replaces.ToJSON())
                               : null,

                           HashRootCertificate is not null
                               ? new JProperty("hashRootCertificate",   HashRootCertificate.ToJSON())
                               : null,

                           Extensions.Any()
                               ? new JProperty("extensions",            new JArray(Extensions.Select(extension => extension.ToJSON())))
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",            new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                                   CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",            CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomEnrollCertificateRequestSerializer is not null
                       ? CustomEnrollCertificateRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out EnrollCertificateRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of an EnrollCertificate request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="EnrollCertificateRequest">The EnrollCertificate request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomEnrollCertificateRequestParser">A delegate to read custom EnrollCertificate requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                            CBOR,
                                           Request_Id                                           RequestId,
                                           SourceRouting                                        Destination,
                                           NetworkPath                                          NetworkPath,
                                           [NotNullWhen(true)]  out EnrollCertificateRequest?   EnrollCertificateRequest,
                                           [NotNullWhen(false)] out String?                     ErrorResponse,
                                           DateTimeOffset?                                      RequestTimestamp                       = null,
                                           TimeSpan?                                            RequestTimeout                         = null,
                                           EventTracking_Id?                                    EventTrackingId                        = null,
                                           CustomCBORParserDelegate<EnrollCertificateRequest>?  CustomEnrollCertificateRequestParser   = null)
        {

            try
            {

                EnrollCertificateRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of an EnrollCertificate request is not a map!";
                    return false;
                }

                if (!CBOR.ParseOptionalInt64("requestId",
                                             "EnrollCertificate request identification",
                                             out var requestIdNumber,
                                             out ErrorResponse) ||
                    requestIdNumber is not Int64 requestIdValue ||
                    requestIdValue < Int32.MinValue ||
                    requestIdValue > Int32.MaxValue)
                {
                    ErrorResponse ??= "The EnrollCertificate request identification is missing or not a 32-bit integer!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("certificateType",
                                             "certificate type",
                                             out var certificateTypeText,
                                             out ErrorResponse))
                {
                    return false;
                }

                var certificateType = certificateTypeText;

                if (certificateType.Trim().Length == 0 || certificateType.Length > MaxKeyAlgorithmLength)
                {
                    ErrorResponse = $"Invalid certificate type '{certificateTypeText}'!";
                    return false;
                }

                if (CBOR.ParseOptionalText("keyAlgorithm",
                                           "key algorithm",
                                           out var keyAlgorithm,
                                           out ErrorResponse))
                {

                    if (ErrorResponse is not null)
                        return false;

                    if (keyAlgorithm is not null &&
                       (keyAlgorithm.Trim().Length == 0 || keyAlgorithm.Length > MaxKeyAlgorithmLength))
                    {
                        ErrorResponse = $"The key algorithm is not a text of 1 to {MaxKeyAlgorithmLength} characters!";
                        return false;
                    }

                }

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("subject",
                                   "subject",
                                   CertificateSubject.TryParseCBOR,
                                   out CertificateSubject? subject,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("subjectAltNames",
                                   "subject alternative names",
                                   OCPP.SubjectAltNames.TryParseCBOR,
                                   out SubjectAltNames? subjectAltNames,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("replaces",
                                   "certificate replaced",
                                   CertificateHashData.TryParseCBOR,
                                   out CertificateHashData? replaces,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("hashRootCertificate",
                                   "hash of the root certificate",
                                   CertificateHashData.TryParseCBOR,
                                   out CertificateHashData? hashRootCertificate,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalList<EnrollmentExtension>("extensions",
                                                            "extensions",
                                                            EnrollmentExtension.TryParseCBOR,
                                                            out var extensions,
                                                            out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalList<Signature>("signatures",
                                                  "cryptographic signatures",
                                                  OCPPCBORExtensions.TryParseSignature,
                                                  out var signatures,
                                                  out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("customData",
                                   "custom data",
                                   OCPPCBORExtensions.TryParseCustomData,
                                   out CustomData? customData,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;


                EnrollCertificateRequest = new EnrollCertificateRequest(

                                               Destination,
                                               (Int32) requestIdValue,
                                               certificateType,
                                               keyAlgorithm,
                                               subject,
                                               subjectAltNames,
                                               replaces,
                                               hashRootCertificate,
                                               extensions,

                                               null,
                                               null,
                                               signatures,

                                               customData,

                                               RequestId,
                                               RequestTimestamp,
                                               RequestTimeout,
                                               EventTrackingId,
                                               NetworkPath

                                           );

                if (CustomEnrollCertificateRequestParser is not null)
                    EnrollCertificateRequest = CustomEnrollCertificateRequestParser(CBOR,
                                                                                    EnrollCertificateRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                EnrollCertificateRequest  = null;
                ErrorResponse             = "The given CBOR representation of an EnrollCertificate request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomEnrollCertificateRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this EnrollCertificate request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomEnrollCertificateRequestSerializer">A delegate to serialize custom EnrollCertificate requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<EnrollCertificateRequest>? CustomEnrollCertificateRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("requestId",             OCPPCBORExtensions.Int(EnrollCertificateRequestId)),
                           ("certificateType",       CBORValue.FromText(CertificateType)),
                           ("keyAlgorithm",          OCPPCBORExtensions.Text(KeyAlgorithm)),
                           ("subject",               Subject?.            ToCBOR()),
                           ("subjectAltNames",       SubjectAltNames?.    ToCBOR()),
                           ("replaces",              Replaces?.           ToCBOR()),
                           ("hashRootCertificate",   HashRootCertificate?.ToCBOR()),
                           ("extensions",            OCPPCBORExtensions.Array(Extensions, extension => extension.ToCBOR())),
                           ("signatures",            OCPPCBORExtensions.Array(Signatures, s         => s.ToCBOR())),
                           ("customData",            CustomData?.ToCBOR())
                       );

            return CustomEnrollCertificateRequestSerializer is not null
                       ? CustomEnrollCertificateRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (EnrollCertificateRequest1, EnrollCertificateRequest2)

        /// <summary>
        /// Compares two EnrollCertificate requests for equality.
        /// </summary>
        /// <param name="EnrollCertificateRequest1">An EnrollCertificate request.</param>
        /// <param name="EnrollCertificateRequest2">Another EnrollCertificate request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (EnrollCertificateRequest? EnrollCertificateRequest1,
                                           EnrollCertificateRequest? EnrollCertificateRequest2)
        {

            if (ReferenceEquals(EnrollCertificateRequest1, EnrollCertificateRequest2))
                return true;

            if (EnrollCertificateRequest1 is null || EnrollCertificateRequest2 is null)
                return false;

            return EnrollCertificateRequest1.Equals(EnrollCertificateRequest2);

        }

        #endregion

        #region Operator != (EnrollCertificateRequest1, EnrollCertificateRequest2)

        /// <summary>
        /// Compares two EnrollCertificate requests for inequality.
        /// </summary>
        /// <param name="EnrollCertificateRequest1">An EnrollCertificate request.</param>
        /// <param name="EnrollCertificateRequest2">Another EnrollCertificate request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (EnrollCertificateRequest? EnrollCertificateRequest1,
                                           EnrollCertificateRequest? EnrollCertificateRequest2)

            => !(EnrollCertificateRequest1 == EnrollCertificateRequest2);

        #endregion

        #endregion

        #region IEquatable<EnrollCertificateRequest> Members

        /// <summary>
        /// Compares two EnrollCertificate requests for equality.
        /// </summary>
        /// <param name="Object">An EnrollCertificate request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is EnrollCertificateRequest enrollCertificateRequest &&
                   Equals(enrollCertificateRequest);


        /// <summary>
        /// Compares two EnrollCertificate requests for equality.
        /// </summary>
        /// <param name="EnrollCertificateRequest">An EnrollCertificate request to compare with.</param>
        public override Boolean Equals(EnrollCertificateRequest? EnrollCertificateRequest)

            => EnrollCertificateRequest is not null &&

               EnrollCertificateRequestId.Equals(EnrollCertificateRequest.EnrollCertificateRequestId) &&
               String.Equals(CertificateType, EnrollCertificateRequest.CertificateType, StringComparison.Ordinal) &&
               String.Equals(KeyAlgorithm, EnrollCertificateRequest.KeyAlgorithm, StringComparison.Ordinal) &&
               Equals(Subject,             EnrollCertificateRequest.Subject)                           &&
               Equals(SubjectAltNames,     EnrollCertificateRequest.SubjectAltNames)                   &&
               Equals(Replaces,            EnrollCertificateRequest.Replaces)                          &&
               Equals(HashRootCertificate, EnrollCertificateRequest.HashRootCertificate)               &&
               Extensions.SequenceEqual(EnrollCertificateRequest.Extensions)                           &&

               base.GenericEquals(EnrollCertificateRequest);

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

            => $"{CertificateType} #{EnrollCertificateRequestId}{(KeyAlgorithm is not null ? $" ({KeyAlgorithm})" : "")}" +
               (Extensions.Any() ? $" with {Extensions.Count()} extension(s)" : "");

        #endregion

    }

}
