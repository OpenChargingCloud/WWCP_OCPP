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
using cloud.charging.open.protocols.OCPPv1_6.CS;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.CP
{

    /// <summary>
    /// An InstallCertificate response.
    /// </summary>
    [SecurityExtensions]
    public class InstallCertificateResponse : AResponse<InstallCertificateRequest,
                                                        InstallCertificateResponse>,
                                              IResponse<Result>
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v1.6/cp/installCertificateResponse");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext      Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The success or failure of the InstallCertificate request.
        /// </summary>
        public CertificateStatus  Status    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new InstallCertificate response.
        /// </summary>
        /// <param name="Request">The InstallCertificate request leading to this response.</param>
        /// <param name="Status">The success or failure of the InstallCertificate request.</param>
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
        public InstallCertificateResponse(InstallCertificateRequest  Request,
                                          CertificateStatus          Status,

                                          Result?                    Result                = null,
                                          DateTimeOffset?            ResponseTimestamp     = null,

                                          SourceRouting?             Destination           = null,
                                          NetworkPath?               NetworkPath           = null,

                                          IEnumerable<KeyPair>?      SignKeys              = null,
                                          IEnumerable<SignInfo>?     SignInfos             = null,
                                          IEnumerable<Signature>?    Signatures            = null,

                                          CustomData?                CustomData            = null,

                                          SerializationFormats?      SerializationFormat   = null,
                                          CancellationToken          CancellationToken     = default)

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

            this.Status = Status;

            unchecked
            {

                hashCode = this.Status.GetHashCode() * 3 ^
                           base.       GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //   "$schema": "http://json-schema.org/draft-06/schema#",
        //   "$id": "urn:OCPP:Cp:1.6:2020:3:InstallCertificate.conf",
        //   "definitions": {
        //     "InstallCertificateStatusEnumType": {
        //       "type": "string",
        //       "additionalProperties": false,
        //       "enum": [
        //         "Accepted",
        //         "Failed",
        //         "Rejected"
        //       ]
        //     }
        //   },
        //   "type": "object",
        //   "additionalProperties": false,
        //   "properties": {
        //     "status": {
        //       "$ref": "#/definitions/InstallCertificateStatusEnumType"
        //     }
        //   },
        //   "required": [
        //     "status"
        //   ]
        // }

        #endregion

        #region (static) Parse   (Request, JSON, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of an InstallCertificate response.
        /// </summary>
        /// <param name="Request">The InstallCertificate request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="ResponseTimestamp">The timestamp of the response message creation.</param>
        /// <param name="CustomInstallCertificateResponseParser">An optional delegate to parse custom InstallCertificate responses.</param>
        /// <param name="CustomSignatureParser">A delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">A delegate to parse custom data objects.</param>
        public static InstallCertificateResponse Parse(InstallCertificateRequest                                 Request,
                                                       JObject                                                   JSON,
                                                       SourceRouting                                             Destination,
                                                       NetworkPath                                               NetworkPath,
                                                       DateTimeOffset?                                           ResponseTimestamp                        = null,
                                                       CustomJObjectParserDelegate<InstallCertificateResponse>?  CustomInstallCertificateResponseParser   = null,
                                                       CustomJObjectParserDelegate<Signature>?                   CustomSignatureParser                    = null,
                                                       CustomJObjectParserDelegate<CustomData>?                  CustomCustomDataParser                   = null)
        {

            if (TryParse(Request,
                         JSON,
                         Destination,
                         NetworkPath,
                         out var installCertificateResponse,
                         out var errorResponse,
                         ResponseTimestamp,
                         CustomInstallCertificateResponseParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
            {
                return installCertificateResponse;
            }

            throw new ArgumentException("The given JSON representation of an InstallCertificate response is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(Request, JSON, Destination, NetworkPath, out InstallCertificateResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of an InstallCertificate response.
        /// </summary>
        /// <param name="Request">The InstallCertificate request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="InstallCertificateResponse">The parsed InstallCertificate response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">The timestamp of the response message creation.</param>
        /// <param name="CustomInstallCertificateResponseParser">An optional delegate to parse custom InstallCertificate responses.</param>
        /// <param name="CustomSignatureParser">A delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">A delegate to parse custom data objects.</param>
        public static Boolean TryParse(InstallCertificateRequest                                 Request,
                                       JObject                                                   JSON,
                                       SourceRouting                                             Destination,
                                       NetworkPath                                               NetworkPath,
                                       [NotNullWhen(true)]  out InstallCertificateResponse?      InstallCertificateResponse,
                                       [NotNullWhen(false)] out String?                          ErrorResponse,
                                       DateTimeOffset?                                           ResponseTimestamp                        = null,
                                       CustomJObjectParserDelegate<InstallCertificateResponse>?  CustomInstallCertificateResponseParser   = null,
                                       CustomJObjectParserDelegate<Signature>?                   CustomSignatureParser                    = null,
                                       CustomJObjectParserDelegate<CustomData>?                  CustomCustomDataParser                   = null)
        {

            try
            {

                InstallCertificateResponse = null;

                #region Status        [mandatory]

                if (!JSON.ParseMandatory("status",
                                         "InstallCertificate status",
                                         CertificateStatusExtensions.TryParse,
                                         out CertificateStatus Status,
                                         out ErrorResponse))
                {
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


                InstallCertificateResponse = new InstallCertificateResponse(

                                                 Request,
                                                 Status,

                                                 null,
                                                 ResponseTimestamp,

                                                 Destination,
                                                 NetworkPath,

                                                 null,
                                                 null,
                                                 Signatures,

                                                 CustomData

                                             );

                if (CustomInstallCertificateResponseParser is not null)
                    InstallCertificateResponse = CustomInstallCertificateResponseParser(JSON,
                                                                                        InstallCertificateResponse);

                return true;

            }
            catch (Exception e)
            {
                InstallCertificateResponse  = null;
                ErrorResponse               = "The given JSON representation of an InstallCertificate response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomInstallCertificateResponseSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomInstallCertificateResponseSerializer">A delegate to serialize custom InstallCertificate responses.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<InstallCertificateResponse>?  CustomInstallCertificateResponseSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?                   CustomSignatureSerializer                    = null,
                              CustomJObjectSerializerDelegate<CustomData>?                  CustomCustomDataSerializer                   = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("status",       Status.AsText()),

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomInstallCertificateResponseSerializer is not null
                       ? CustomInstallCertificateResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ..., out InstallCertificateResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of an InstallCertificate response - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="InstallCertificateResponse">The InstallCertificate response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomInstallCertificateResponseParser">A delegate to read custom InstallCertificate responses.</param>
        public static Boolean TryParseCBOR(InstallCertificateRequest                              Request,
                                           CBORValue                                              CBOR,
                                           SourceRouting                                          Destination,
                                           NetworkPath                                            NetworkPath,
                                           [NotNullWhen(true)]  out InstallCertificateResponse?   InstallCertificateResponse,
                                           [NotNullWhen(false)] out String?                       ErrorResponse,
                                           DateTimeOffset?                                        ResponseTimestamp                        = null,
                                           CustomCBORParserDelegate<InstallCertificateResponse>?  CustomInstallCertificateResponseParser   = null)
        {

            try
            {

                InstallCertificateResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of an InstallCertificate response is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("status",
                                             "InstallCertificate status",
                                             out var StatusText,
                                             out ErrorResponse))
                {
                    return false;
                }

                var Status = CertificateStatusExtensions.Parse(StatusText);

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


                InstallCertificateResponse = new InstallCertificateResponse(

                                                 Request,
                                                 Status,

                                                 null,
                                                 ResponseTimestamp,

                                                 Destination,
                                                 NetworkPath,

                                                 null,
                                                 null,
                                                 Signatures,

                                                 CustomData

                                             );

                if (CustomInstallCertificateResponseParser is not null)
                    InstallCertificateResponse = CustomInstallCertificateResponseParser(CBOR,
                                                                                       InstallCertificateResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                InstallCertificateResponse = null;
                ErrorResponse = "The given CBOR representation of an InstallCertificate response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomInstallCertificateResponseSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this InstallCertificate response: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomInstallCertificateResponseSerializer">A delegate to serialize custom InstallCertificate responses.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<InstallCertificateResponse>? CustomInstallCertificateResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("status",                    CBORValue.FromText(Status.AsText())),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomInstallCertificateResponseSerializer is not null
                       ? CustomInstallCertificateResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Static methods

        /// <summary>
        /// The InstallCertificate failed because of a request error.
        /// </summary>
        /// <param name="Request">The InstallCertificate request.</param>
        public static InstallCertificateResponse RequestError(InstallCertificateRequest  Request,
                                                              EventTracking_Id           EventTrackingId,
                                                              ResultCode                 ErrorCode,
                                                              String?                    ErrorDescription    = null,
                                                              JObject?                   ErrorDetails        = null,
                                                              DateTimeOffset?            ResponseTimestamp   = null,

                                                              SourceRouting?             Destination         = null,
                                                              NetworkPath?               NetworkPath         = null,

                                                              IEnumerable<KeyPair>?      SignKeys            = null,
                                                              IEnumerable<SignInfo>?     SignInfos           = null,
                                                              IEnumerable<Signature>?    Signatures          = null,

                                                              CustomData?                CustomData          = null)

            => new (

                   Request,
                   CertificateStatus.Rejected,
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
        /// The InstallCertificate failed.
        /// </summary>
        /// <param name="Request">The InstallCertificate request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static InstallCertificateResponse FormationViolation(InstallCertificateRequest  Request,
                                                                    String                     ErrorDescription)

            => new (Request,
                    CertificateStatus.Rejected,
                    Result:  Result.FormationViolation(
                                 $"Invalid data format: {ErrorDescription}"
                             ));


        /// <summary>
        /// The InstallCertificate failed.
        /// </summary>
        /// <param name="Request">The InstallCertificate request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static InstallCertificateResponse SignatureError(InstallCertificateRequest  Request,
                                                                String                     ErrorDescription)

            => new (Request,
                    CertificateStatus.Rejected,
                    Result:  Result.SignatureError(
                                 $"Invalid signature(s): {ErrorDescription}"
                             ));


        /// <summary>
        /// The InstallCertificate failed.
        /// </summary>
        /// <param name="Request">The InstallCertificate request.</param>
        /// <param name="Description">An optional error description.</param>
        public static InstallCertificateResponse Failed(InstallCertificateRequest  Request,
                                                        String?                    Description   = null)

            => new (Request,
                    CertificateStatus.Rejected,
                    Result:  Result.Server(Description));


        /// <summary>
        /// The InstallCertificate failed because of an exception.
        /// </summary>
        /// <param name="Request">The InstallCertificate request.</param>
        /// <param name="Exception">The exception.</param>
        public static InstallCertificateResponse ExceptionOccurred(InstallCertificateRequest  Request,
                                                                  Exception                  Exception)

            => new (Request,
                    CertificateStatus.Rejected,
                    Result:  Result.FromException(Exception));

        #endregion


        #region Operator overloading

        #region Operator == (InstallCertificateResponse1, InstallCertificateResponse2)

        /// <summary>
        /// Compares two InstallCertificate responses for equality.
        /// </summary>
        /// <param name="InstallCertificateResponse1">An InstallCertificate response.</param>
        /// <param name="InstallCertificateResponse2">Another InstallCertificate response.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (InstallCertificateResponse? InstallCertificateResponse1,
                                           InstallCertificateResponse? InstallCertificateResponse2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(InstallCertificateResponse1, InstallCertificateResponse2))
                return true;

            // If one is null, but not both, return false.
            if (InstallCertificateResponse1 is null || InstallCertificateResponse2 is null)
                return false;

            return InstallCertificateResponse1.Equals(InstallCertificateResponse2);

        }

        #endregion

        #region Operator != (InstallCertificateResponse1, InstallCertificateResponse2)

        /// <summary>
        /// Compares two InstallCertificate responses for inequality.
        /// </summary>
        /// <param name="InstallCertificateResponse1">An InstallCertificate response.</param>
        /// <param name="InstallCertificateResponse2">Another InstallCertificate response.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (InstallCertificateResponse? InstallCertificateResponse1,
                                           InstallCertificateResponse? InstallCertificateResponse2)

            => !(InstallCertificateResponse1 == InstallCertificateResponse2);

        #endregion

        #endregion

        #region IEquatable<InstallCertificateResponse> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two InstallCertificate responses for equality.
        /// </summary>
        /// <param name="Object">An InstallCertificate response to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is InstallCertificateResponse installCertificateResponse &&
                   Equals(installCertificateResponse);

        #endregion

        #region Equals(InstallCertificateResponse)

        /// <summary>
        /// Compares two InstallCertificate responses for equality.
        /// </summary>
        /// <param name="InstallCertificateResponse">An InstallCertificate response to compare with.</param>
        public override Boolean Equals(InstallCertificateResponse? InstallCertificateResponse)

            => InstallCertificateResponse is not null &&
                   Status.Equals(InstallCertificateResponse.Status);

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
