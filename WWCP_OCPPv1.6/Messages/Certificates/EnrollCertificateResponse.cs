/*
 * Copyright (c) 2014-2026 GraphDefined GmbH <achim.friedland@graphdefined.com>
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
using cloud.charging.open.protocols.OCPPv1_6.CS;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.CP
{

    /// <summary>
    /// An EnrollCertificate response: whether the charge point will make the key
    /// and send its signing request in SignCertificate - or the key in
    /// SignSSHKey - with the request id of the request.
    /// </summary>
    /// <remarks>
    /// The charge point answers at once, before a key is made. Rejected says why in the
    /// status information, with a reason code of the white paper "Certificate
    /// Enrollment over OCPP", section 3.3.
    /// </remarks>
    public class EnrollCertificateResponse : AResponse<EnrollCertificateRequest,
                                                   EnrollCertificateResponse>,
                                         IResponse<Result>
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v1.6/cp/enrollCertificateResponse");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext           Context
            => DefaultJSONLDContext;

        /// <summary>
        /// Accepted when the charge point will send the signing request, Rejected when it will not.
        /// </summary>
        public GenericStatus           Status        { get; }

        /// <summary>
        /// Optional detailed status information, such as the reason code of a rejection.
        /// </summary>
        [Optional]
        public NetworkTimeStatusInfo?  StatusInfo    { get; }

        /// <summary>
        /// The id the new identity will have on the charge point, where it names its identities.
        /// </summary>
        [Optional]
        public String?        IdentityId    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new EnrollCertificate response.
        /// </summary>
        /// <param name="Request">The EnrollCertificate request leading to this response.</param>
        /// <param name="Status">Accepted when the charge point will send the signing request, Rejected when it will not.</param>
        /// <param name="StatusInfo">Optional detailed status information, such as the reason code of a rejection.</param>
        /// <param name="IdentityId">The id the new identity will have, where the charge point names its identities.</param>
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
        /// <param name="SerializationFormat">The optional serialization format for this response.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public EnrollCertificateResponse(EnrollCertificateRequest     Request,
                                     GenericStatus            Status,
                                     NetworkTimeStatusInfo?   StatusInfo            = null,
                                     String?                  IdentityId            = null,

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

                   SerializationFormat,
                   CancellationToken)

        {

            this.Status      = Status;
            this.StatusInfo  = StatusInfo;
            this.IdentityId  = IdentityId;

            unchecked
            {

                hashCode = this.Status.GetHashCode() * 5 ^
                          (this.IdentityId?.GetHashCode() ?? 0) * 3 ^
                           base.       GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // tba.

        #endregion

        #region (static) Parse   (Request, JSON, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of an EnrollCertificate response.
        /// </summary>
        /// <param name="Request">The EnrollCertificate request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="ResponseTimestamp">The timestamp of the response message creation.</param>
        /// <param name="CustomEnrollCertificateResponseParser">An optional delegate to parse custom EnrollCertificate responses.</param>
        /// <param name="CustomSignatureParser">A delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">A delegate to parse custom data objects.</param>
        public static EnrollCertificateResponse Parse(EnrollCertificateRequest                                   Request,
                                                  JObject                                                JSON,
                                                  SourceRouting                                          Destination,
                                                  NetworkPath                                            NetworkPath,
                                                  DateTimeOffset?                                        ResponseTimestamp                     = null,
                                                  CustomJObjectParserDelegate<EnrollCertificateResponse>?    CustomEnrollCertificateResponseParser     = null,
                                                  CustomJObjectParserDelegate<Signature>?                CustomSignatureParser                 = null,
                                                  CustomJObjectParserDelegate<CustomData>?               CustomCustomDataParser                = null)
        {

            if (TryParse(Request,
                         JSON,
                         Destination,
                         NetworkPath,
                         out var enrollCertificateResponse,
                         out var errorResponse,
                         ResponseTimestamp,
                         CustomEnrollCertificateResponseParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
            {
                return enrollCertificateResponse;
            }

            throw new ArgumentException("The given JSON representation of an EnrollCertificate response is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(Request, JSON, Destination, NetworkPath, out EnrollCertificateResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of an EnrollCertificate response.
        /// </summary>
        /// <param name="Request">The EnrollCertificate request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="EnrollCertificateResponse">The parsed EnrollCertificate response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">The timestamp of the response message creation.</param>
        /// <param name="CustomEnrollCertificateResponseParser">An optional delegate to parse custom EnrollCertificate responses.</param>
        /// <param name="CustomSignatureParser">A delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">A delegate to parse custom data objects.</param>
        public static Boolean TryParse(EnrollCertificateRequest                                   Request,
                                       JObject                                                JSON,
                                       SourceRouting                                          Destination,
                                       NetworkPath                                            NetworkPath,
                                       [NotNullWhen(true)]  out EnrollCertificateResponse?        EnrollCertificateResponse,
                                       [NotNullWhen(false)] out String?                       ErrorResponse,
                                       DateTimeOffset?                                        ResponseTimestamp                     = null,
                                       CustomJObjectParserDelegate<EnrollCertificateResponse>?    CustomEnrollCertificateResponseParser     = null,
                                       CustomJObjectParserDelegate<Signature>?                CustomSignatureParser                 = null,
                                       CustomJObjectParserDelegate<CustomData>?               CustomCustomDataParser                = null)
        {

            try
            {

                EnrollCertificateResponse = null;

                #region Status         [mandatory]

                if (!JSON.ParseMandatory("status",
                                         "generic status",
                                         GenericStatus.TryParse,
                                         out GenericStatus status,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region StatusInfo     [optional]

                if (JSON.ParseOptionalJSON("statusInfo",
                                           "detailed status info",
                                           NetworkTimeStatusInfo.TryParse,
                                           out NetworkTimeStatusInfo? statusInfo,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region IdentityId     [optional]

                String? identityId = null;

                if (JSON["identityId"] is JToken identityIdToken && identityIdToken.Type != JTokenType.Null)
                {

                    if (identityIdToken.Type != JTokenType.String)
                    {
                        ErrorResponse = "The identity id is not a text!";
                        return false;
                    }

                    identityId = identityIdToken.Value<String>();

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

                if (JSON.ParseOptionalJSONMayBeNull("customData",
                                                    "custom data",
                                                    WWCP.CustomData.TryParse,
                                                    out CustomData? CustomData,
                                                    out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                EnrollCertificateResponse = new EnrollCertificateResponse(

                                            Request,
                                            status,
                                            statusInfo,
                                            identityId,

                                            null,
                                            ResponseTimestamp,

                                            Destination,
                                            NetworkPath,

                                            null,
                                            null,
                                            Signatures,

                                            CustomData

                                        );

                if (CustomEnrollCertificateResponseParser is not null)
                    EnrollCertificateResponse = CustomEnrollCertificateResponseParser(JSON,
                                                                              EnrollCertificateResponse);

                return true;

            }
            catch (Exception e)
            {
                EnrollCertificateResponse    = null;
                ErrorResponse            = "The given JSON representation of an EnrollCertificate response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomEnrollCertificateResponseSerializer = null, CustomStatusInfoSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomEnrollCertificateResponseSerializer">A delegate to serialize custom EnrollCertificate responses.</param>
        /// <param name="CustomStatusInfoSerializer">A delegate to serialize a custom status infos.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<EnrollCertificateResponse>?    CustomEnrollCertificateResponseSerializer     = null,
                              CustomJObjectSerializerDelegate<NetworkTimeStatusInfo>?    CustomStatusInfoSerializer                = null,
                              CustomJObjectSerializerDelegate<Signature>?                CustomSignatureSerializer                 = null,
                              CustomJObjectSerializerDelegate<CustomData>?               CustomCustomDataSerializer                = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("status",        Status.ToString()),

                           StatusInfo is not null
                               ? new JProperty("statusInfo",    StatusInfo.ToJSON(CustomStatusInfoSerializer,
                                                                                  CustomCustomDataSerializer))
                               : null,

                           IdentityId is not null
                               ? new JProperty("identityId",    IdentityId)
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",    new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                           CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",    CustomData. ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomEnrollCertificateResponseSerializer is not null
                       ? CustomEnrollCertificateResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ..., out EnrollCertificateResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of an EnrollCertificate response - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="EnrollCertificateResponse">The EnrollCertificate response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomEnrollCertificateResponseParser">A delegate to read custom EnrollCertificate responses.</param>
        public static Boolean TryParseCBOR(EnrollCertificateRequest                                Request,
                                           CBORValue                                           CBOR,
                                           SourceRouting                                       Destination,
                                           NetworkPath                                         NetworkPath,
                                           [NotNullWhen(true)]  out EnrollCertificateResponse?     EnrollCertificateResponse,
                                           [NotNullWhen(false)] out String?                    ErrorResponse,
                                           DateTimeOffset?                                     ResponseTimestamp                     = null,
                                           CustomCBORParserDelegate<EnrollCertificateResponse>?    CustomEnrollCertificateResponseParser     = null)
        {

            try
            {

                EnrollCertificateResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of an EnrollCertificate response is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("status",
                                             "generic status",
                                             out var statusText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!Enum.TryParse(statusText, out GenericStatus status))
                {
                    ErrorResponse = $"Invalid generic status '{statusText}'!";
                    return false;
                }

                CBOR.ParseOptional("statusInfo",
                                   "detailed status info",
                                   NetworkTimeStatusInfo.TryParseCBOR,
                                   out NetworkTimeStatusInfo? statusInfo,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalText("identityId",
                                       "identity id",
                                       out var identityId,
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


                EnrollCertificateResponse = new EnrollCertificateResponse(

                                            Request,
                                            status,
                                            statusInfo,
                                            identityId,

                                            null,
                                            ResponseTimestamp,

                                            Destination,
                                            NetworkPath,

                                            null,
                                            null,
                                            Signatures,

                                            CustomData

                                        );

                if (CustomEnrollCertificateResponseParser is not null)
                    EnrollCertificateResponse = CustomEnrollCertificateResponseParser(CBOR,
                                                                             EnrollCertificateResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                EnrollCertificateResponse = null;
                ErrorResponse = "The given CBOR representation of an EnrollCertificate response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomEnrollCertificateResponseSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this EnrollCertificate response: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomEnrollCertificateResponseSerializer">A delegate to serialize custom EnrollCertificate responses.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<EnrollCertificateResponse>? CustomEnrollCertificateResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("status",                    CBORValue.FromText(Status.AsText())),
                           ("statusInfo",                StatusInfo?.ToCBOR()),
                           ("identityId",                OCPPCBORExtensions.Text(IdentityId)),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomEnrollCertificateResponseSerializer is not null
                       ? CustomEnrollCertificateResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Static methods

        /// <summary>
        /// The EnrollCertificate failed because of a request error.
        /// </summary>
        /// <param name="Request">The EnrollCertificate request leading to this response.</param>
        public static EnrollCertificateResponse RequestError(EnrollCertificateRequest     Request,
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
                   GenericStatus.Rejected,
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
        /// The EnrollCertificate failed.
        /// </summary>
        /// <param name="Request">The EnrollCertificate request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static EnrollCertificateResponse FormationViolation(EnrollCertificateRequest    Request,
                                                               String                  ErrorDescription)

            => new (Request,
                    GenericStatus.Rejected,
                    Result:               Result.FormationViolation(
                                              $"Invalid data format: {ErrorDescription}"
                                          ),
                    SerializationFormat:  Request.SerializationFormat);


        /// <summary>
        /// The EnrollCertificate failed.
        /// </summary>
        /// <param name="Request">The EnrollCertificate request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static EnrollCertificateResponse SignatureError(EnrollCertificateRequest    Request,
                                                           String                  ErrorDescription)

            => new (Request,
                    GenericStatus.Rejected,
                    Result:               Result.SignatureError(
                                              $"Invalid signature(s): {ErrorDescription}"
                                          ),
                    SerializationFormat:  Request.SerializationFormat);


        /// <summary>
        /// The EnrollCertificate failed.
        /// </summary>
        /// <param name="Request">The EnrollCertificate request.</param>
        /// <param name="Description">An optional error description.</param>
        public static EnrollCertificateResponse Failed(EnrollCertificateRequest    Request,
                                                   String?                 Description   = null)

            => new (Request,
                    GenericStatus.Rejected,
                    Result:               Result.Server(Description),
                    SerializationFormat:  Request.SerializationFormat);


        /// <summary>
        /// The EnrollCertificate failed because of an exception.
        /// </summary>
        /// <param name="Request">The EnrollCertificate request.</param>
        /// <param name="Exception">The exception.</param>
        public static EnrollCertificateResponse ExceptionOccurred(EnrollCertificateRequest    Request,
                                                              Exception               Exception)

            => new (Request,
                    GenericStatus.Rejected,
                    Result:               Result.FromException(Exception),
                    SerializationFormat:  Request.SerializationFormat);

        #endregion


        #region Operator overloading

        #region Operator == (EnrollCertificateResponse1, EnrollCertificateResponse2)

        /// <summary>
        /// Compares two EnrollCertificate responses for equality.
        /// </summary>
        /// <param name="EnrollCertificateResponse1">An EnrollCertificate response.</param>
        /// <param name="EnrollCertificateResponse2">Another EnrollCertificate response.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (EnrollCertificateResponse? EnrollCertificateResponse1,
                                           EnrollCertificateResponse? EnrollCertificateResponse2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(EnrollCertificateResponse1, EnrollCertificateResponse2))
                return true;

            // If one is null, but not both, return false.
            if (EnrollCertificateResponse1 is null || EnrollCertificateResponse2 is null)
                return false;

            return EnrollCertificateResponse1.Equals(EnrollCertificateResponse2);

        }

        #endregion

        #region Operator != (EnrollCertificateResponse1, EnrollCertificateResponse2)

        /// <summary>
        /// Compares two EnrollCertificate responses for inequality.
        /// </summary>
        /// <param name="EnrollCertificateResponse1">An EnrollCertificate response.</param>
        /// <param name="EnrollCertificateResponse2">Another EnrollCertificate response.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (EnrollCertificateResponse? EnrollCertificateResponse1,
                                           EnrollCertificateResponse? EnrollCertificateResponse2)

            => !(EnrollCertificateResponse1 == EnrollCertificateResponse2);

        #endregion

        #endregion

        #region IEquatable<EnrollCertificateResponse> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two EnrollCertificate responses for equality.
        /// </summary>
        /// <param name="Object">An EnrollCertificate response to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is EnrollCertificateResponse enrollCertificateResponse &&
                   Equals(enrollCertificateResponse);

        #endregion

        #region Equals(EnrollCertificateResponse)

        /// <summary>
        /// Compares two EnrollCertificate responses for equality.
        /// </summary>
        /// <param name="EnrollCertificateResponse">An EnrollCertificate response to compare with.</param>
        public override Boolean Equals(EnrollCertificateResponse? EnrollCertificateResponse)

            => EnrollCertificateResponse is not null &&

               Status.     Equals(EnrollCertificateResponse.Status) &&
               String.Equals(IdentityId, EnrollCertificateResponse.IdentityId, StringComparison.Ordinal) &&

             ((StatusInfo is     null && EnrollCertificateResponse.StatusInfo is     null) ||
               StatusInfo is not null && EnrollCertificateResponse.StatusInfo is not null && StatusInfo.Equals(EnrollCertificateResponse.StatusInfo)) &&

               base.GenericEquals(EnrollCertificateResponse);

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

                   Status,

                   StatusInfo is not null
                       ? $", statusInfo: '{StatusInfo}'"
                       : ""

               );

        #endregion

    }

}
