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
    /// A signed update firmware response.
    /// </summary>
    [SecurityExtensions]
    public class SignedUpdateFirmwareResponse : AResponse<SignedUpdateFirmwareRequest,
                                                          SignedUpdateFirmwareResponse>,
                                                IResponse<Result>
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v1.6/cp/signedUpdateFirmwareResponse");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext         Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The success or failure of the signed update firmware request.
        /// </summary>
        public UpdateFirmwareStatus  Status    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new signed update firmware response.
        /// </summary>
        /// <param name="Request">The signed update firmware request leading to this response.</param>
        /// <param name="Status">The success or failure of the signed update firmware request.</param>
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
        public SignedUpdateFirmwareResponse(SignedUpdateFirmwareRequest  Request,
                                            UpdateFirmwareStatus         Status,

                                            Result?                      Result                = null,
                                            DateTimeOffset?              ResponseTimestamp     = null,

                                            SourceRouting?               Destination           = null,
                                            NetworkPath?                 NetworkPath           = null,

                                            IEnumerable<KeyPair>?        SignKeys              = null,
                                            IEnumerable<SignInfo>?       SignInfos             = null,
                                            IEnumerable<Signature>?      Signatures            = null,

                                            CustomData?                  CustomData            = null,

                                            SerializationFormats?        SerializationFormat   = null,
                                            CancellationToken            CancellationToken     = default)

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

            this.Status = Status;

        }

        #endregion


        #region Documentation

        // {
        //   "$schema": "http://json-schema.org/draft-06/schema#",
        //   "$id": "urn:OCPP:Cp:1.6:2020:3:SignedUpdateFirmware.conf",
        //   "definitions": {
        //     "UpdateFirmwareStatusEnumType": {
        //       "type": "string",
        //       "additionalProperties": false,
        //       "enum": [
        //         "Accepted",
        //         "Rejected",
        //         "AcceptedCanceled",
        //         "InvalidCertificate",
        //         "RevokedCertificate"
        //       ]
        //     }
        //   },
        //   "type": "object",
        //   "additionalProperties": false,
        //   "properties": {
        //     "status": {
        //       "$ref": "#/definitions/UpdateFirmwareStatusEnumType"
        //     }
        //   },
        //   "required": [
        //     "status"
        //   ]
        // }

        #endregion

        #region (static) Parse   (Request, JSON, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a signed update firmware response.
        /// </summary>
        /// <param name="Request">The SignedUpdateFirmware request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="ResponseTimestamp">The timestamp of the response message creation.</param>
        /// <param name="CustomSignedUpdateFirmwareResponseParser">An optional delegate to parse custom SignedUpdateFirmware responses.</param>
        /// <param name="CustomSignatureParser">A delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">A delegate to parse custom data objects.</param>
        public static SignedUpdateFirmwareResponse Parse(SignedUpdateFirmwareRequest                                 Request,
                                                         JObject                                                     JSON,
                                                         SourceRouting                                               Destination,
                                                         NetworkPath                                                 NetworkPath,
                                                         DateTimeOffset?                                             ResponseTimestamp                          = null,
                                                         CustomJObjectParserDelegate<SignedUpdateFirmwareResponse>?  CustomSignedUpdateFirmwareResponseParser   = null,
                                                         CustomJObjectParserDelegate<Signature>?                     CustomSignatureParser                      = null,
                                                         CustomJObjectParserDelegate<CustomData>?                    CustomCustomDataParser                     = null)
        {

            if (TryParse(Request,
                         JSON,
                         Destination,
                         NetworkPath,
                         out var signedUpdateFirmwareResponse,
                         out var errorResponse,
                         ResponseTimestamp,
                         CustomSignedUpdateFirmwareResponseParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
            {
                return signedUpdateFirmwareResponse;
            }

            throw new ArgumentException("The given JSON representation of a signed update firmware response is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(Request, JSON, Destination, NetworkPath, out SignedUpdateFirmwareResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a signed update firmware response.
        /// </summary>
        /// <param name="Request">The SignedUpdateFirmware request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="SignedUpdateFirmwareResponse">The parsed SignedUpdateFirmware response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">The timestamp of the response message creation.</param>
        /// <param name="CustomSignedUpdateFirmwareResponseParser">An optional delegate to parse custom SignedUpdateFirmware responses.</param>
        /// <param name="CustomSignatureParser">A delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">A delegate to parse custom data objects.</param>
        public static Boolean TryParse(SignedUpdateFirmwareRequest                                 Request,
                                       JObject                                                     JSON,
                                       SourceRouting                                               Destination,
                                       NetworkPath                                                 NetworkPath,
                                       [NotNullWhen(true)]  out SignedUpdateFirmwareResponse?      SignedUpdateFirmwareResponse,
                                       [NotNullWhen(false)] out String?                            ErrorResponse,
                                       DateTimeOffset?                                             ResponseTimestamp                          = null,
                                       CustomJObjectParserDelegate<SignedUpdateFirmwareResponse>?  CustomSignedUpdateFirmwareResponseParser   = null,
                                       CustomJObjectParserDelegate<Signature>?                     CustomSignatureParser                      = null,
                                       CustomJObjectParserDelegate<CustomData>?                    CustomCustomDataParser                     = null)
        {

            try
            {

                SignedUpdateFirmwareResponse = null;

                #region Status        [mandatory]

                if (!JSON.ParseMandatory("status",
                                         "signed update firmware status",
                                         UpdateFirmwareStatusExtensions.TryParse,
                                         out UpdateFirmwareStatus Status,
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


                SignedUpdateFirmwareResponse = new SignedUpdateFirmwareResponse(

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


                if (CustomSignedUpdateFirmwareResponseParser is not null)
                    SignedUpdateFirmwareResponse = CustomSignedUpdateFirmwareResponseParser(JSON,
                                                                                            SignedUpdateFirmwareResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SignedUpdateFirmwareResponse  = null;
                ErrorResponse                 = "The given JSON representation of a signed update firmware response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomSignedUpdateFirmwareResponseSerializer = null)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomSignedUpdateFirmwareResponseSerializer">A delegate to serialize custom signed update firmware responses.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<SignedUpdateFirmwareResponse>?  CustomSignedUpdateFirmwareResponseSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?                     CustomSignatureSerializer                      = null,
                              CustomJObjectSerializerDelegate<CustomData>?                    CustomCustomDataSerializer                     = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("status",       Status.    AsText()),

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomSignedUpdateFirmwareResponseSerializer is not null
                       ? CustomSignedUpdateFirmwareResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ..., out SignedUpdateFirmwareResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a SignedUpdateFirmware response - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="SignedUpdateFirmwareResponse">The SignedUpdateFirmware response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomSignedUpdateFirmwareResponseParser">A delegate to read custom SignedUpdateFirmware responses.</param>
        public static Boolean TryParseCBOR(SignedUpdateFirmwareRequest                              Request,
                                           CBORValue                                                CBOR,
                                           SourceRouting                                            Destination,
                                           NetworkPath                                              NetworkPath,
                                           [NotNullWhen(true)]  out SignedUpdateFirmwareResponse?   SignedUpdateFirmwareResponse,
                                           [NotNullWhen(false)] out String?                         ErrorResponse,
                                           DateTimeOffset?                                          ResponseTimestamp                          = null,
                                           CustomCBORParserDelegate<SignedUpdateFirmwareResponse>?  CustomSignedUpdateFirmwareResponseParser   = null)
        {

            try
            {

                SignedUpdateFirmwareResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a SignedUpdateFirmware response is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("status",
                                             "signed update firmware status",
                                             out var StatusText,
                                             out ErrorResponse))
                {
                    return false;
                }

                var Status = UpdateFirmwareStatusExtensions.Parse(StatusText);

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


                SignedUpdateFirmwareResponse = new SignedUpdateFirmwareResponse(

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

                if (CustomSignedUpdateFirmwareResponseParser is not null)
                    SignedUpdateFirmwareResponse = CustomSignedUpdateFirmwareResponseParser(CBOR,
                                                                                           SignedUpdateFirmwareResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SignedUpdateFirmwareResponse = null;
                ErrorResponse = "The given CBOR representation of a SignedUpdateFirmware response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomSignedUpdateFirmwareResponseSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this SignedUpdateFirmware response: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomSignedUpdateFirmwareResponseSerializer">A delegate to serialize custom SignedUpdateFirmware responses.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<SignedUpdateFirmwareResponse>? CustomSignedUpdateFirmwareResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("status",                    CBORValue.FromText(Status.AsText())),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomSignedUpdateFirmwareResponseSerializer is not null
                       ? CustomSignedUpdateFirmwareResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Static methods

        /// <summary>
        /// The SignedUpdateFirmware failed because of a request error.
        /// </summary>
        /// <param name="Request">The SignedUpdateFirmware request.</param>
        public static SignedUpdateFirmwareResponse RequestError(SignedUpdateFirmwareRequest  Request,
                                                                EventTracking_Id             EventTrackingId,
                                                                ResultCode                   ErrorCode,
                                                                String?                      ErrorDescription    = null,
                                                                JObject?                     ErrorDetails        = null,
                                                                DateTimeOffset?              ResponseTimestamp   = null,

                                                                SourceRouting?               Destination         = null,
                                                                NetworkPath?                 NetworkPath         = null,

                                                                IEnumerable<KeyPair>?        SignKeys            = null,
                                                                IEnumerable<SignInfo>?       SignInfos           = null,
                                                                IEnumerable<Signature>?      Signatures          = null,

                                                                CustomData?                  CustomData          = null)

            => new (

                   Request,
                   UpdateFirmwareStatus.Rejected,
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
        /// The SignedUpdateFirmware failed.
        /// </summary>
        /// <param name="Request">The SignedUpdateFirmware request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static SignedUpdateFirmwareResponse FormationViolation(SignedUpdateFirmwareRequest  Request,
                                                                      String                       ErrorDescription)

            => new (Request,
                    UpdateFirmwareStatus.Rejected,
                    Result:  Result.FormationViolation(
                                 $"Invalid data format: {ErrorDescription}"
                             ));


        /// <summary>
        /// The SignedUpdateFirmware failed.
        /// </summary>
        /// <param name="Request">The SignedUpdateFirmware request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static SignedUpdateFirmwareResponse SignatureError(SignedUpdateFirmwareRequest  Request,
                                                                  String                       ErrorDescription)

            => new (Request,
                    UpdateFirmwareStatus.Rejected,
                    Result:  Result.SignatureError(
                                 $"Invalid signature(s): {ErrorDescription}"
                             ));


        /// <summary>
        /// The SignedUpdateFirmware failed.
        /// </summary>
        /// <param name="Request">The SignedUpdateFirmware request.</param>
        /// <param name="Description">An optional error description.</param>
        public static SignedUpdateFirmwareResponse Failed(SignedUpdateFirmwareRequest  Request,
                                                          String?                      Description   = null)

            => new (Request,
                    UpdateFirmwareStatus.Rejected,
                    Result:  Result.Server(Description));


        /// <summary>
        /// The SignedUpdateFirmware failed because of an exception.
        /// </summary>
        /// <param name="Request">The SignedUpdateFirmware request.</param>
        /// <param name="Exception">The exception.</param>
        public static SignedUpdateFirmwareResponse ExceptionOccurred(SignedUpdateFirmwareRequest  Request,
                                                                    Exception                    Exception)

            => new (Request,
                    UpdateFirmwareStatus.Rejected,
                    Result:  Result.FromException(Exception));

        #endregion


        #region Operator overloading

        #region Operator == (SignedUpdateFirmwareResponse1, SignedUpdateFirmwareResponse2)

        /// <summary>
        /// Compares two signed update firmware responses for equality.
        /// </summary>
        /// <param name="SignedUpdateFirmwareResponse1">A signed update firmware response.</param>
        /// <param name="SignedUpdateFirmwareResponse2">Another signed update firmware response.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (SignedUpdateFirmwareResponse? SignedUpdateFirmwareResponse1,
                                           SignedUpdateFirmwareResponse? SignedUpdateFirmwareResponse2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(SignedUpdateFirmwareResponse1, SignedUpdateFirmwareResponse2))
                return true;

            // If one is null, but not both, return false.
            if (SignedUpdateFirmwareResponse1 is null || SignedUpdateFirmwareResponse2 is null)
                return false;

            return SignedUpdateFirmwareResponse1.Equals(SignedUpdateFirmwareResponse2);

        }

        #endregion

        #region Operator != (SignedUpdateFirmwareResponse1, SignedUpdateFirmwareResponse2)

        /// <summary>
        /// Compares two signed update firmware responses for inequality.
        /// </summary>
        /// <param name="SignedUpdateFirmwareResponse1">A signed update firmware response.</param>
        /// <param name="SignedUpdateFirmwareResponse2">Another signed update firmware response.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (SignedUpdateFirmwareResponse? SignedUpdateFirmwareResponse1,
                                           SignedUpdateFirmwareResponse? SignedUpdateFirmwareResponse2)

            => !(SignedUpdateFirmwareResponse1 == SignedUpdateFirmwareResponse2);

        #endregion

        #endregion

        #region IEquatable<SignedUpdateFirmwareResponse> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two signed update firmware responses for equality.
        /// </summary>
        /// <param name="Object">A signed update firmware response to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is SignedUpdateFirmwareResponse signedUpdateFirmwareResponse &&
                   Equals(signedUpdateFirmwareResponse);

        #endregion

        #region Equals(SignedUpdateFirmwareResponse)

        /// <summary>
        /// Compares two signed update firmware responses for equality.
        /// </summary>
        /// <param name="SignedUpdateFirmwareResponse">A signed update firmware response to compare with.</param>
        public override Boolean Equals(SignedUpdateFirmwareResponse? SignedUpdateFirmwareResponse)

            => SignedUpdateFirmwareResponse is not null &&
                   Status.Equals(SignedUpdateFirmwareResponse.Status);

        #endregion

        #endregion

        #region (override) GetHashCode()

        /// <summary>
        /// Return the HashCode of this object.
        /// </summary>
        public override Int32 GetHashCode()

            => Status.GetHashCode();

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
