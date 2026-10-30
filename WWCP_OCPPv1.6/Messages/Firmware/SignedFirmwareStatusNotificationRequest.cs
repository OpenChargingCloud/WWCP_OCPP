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

namespace cloud.charging.open.protocols.OCPPv1_6.CP
{

    /// <summary>
    /// The SignedFirmwareStatusNotification request.
    /// </summary>
    [SecurityExtensions]
    public class SignedFirmwareStatusNotificationRequest : ARequest<SignedFirmwareStatusNotificationRequest>,
                                                           IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v1.6/cp/signedFirmwareStatusNotificationRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext   Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The status of the firmware installation.
        /// </summary>
        public FirmwareStatus  Status             { get; }

        /// <summary>
        /// The optional identification of the SignedUpdateFirmware request
        /// that caused this notification.
        /// </summary>
        public Int32?          UpdateRequestId    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new SignedFirmwareStatusNotification request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="Status">The status of the firmware installation.</param>
        /// <param name="UpdateRequestId">The optional identification of the SignedUpdateFirmware request that caused this notification.</param>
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
        public SignedFirmwareStatusNotificationRequest(SourceRouting            Destination,
                                                       FirmwareStatus           Status,
                                                       Int32?                   UpdateRequestId       = null,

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
                   nameof(SignedFirmwareStatusNotificationRequest)[..^7],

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

            this.Status           = Status;
            this.UpdateRequestId  = UpdateRequestId;

            unchecked
            {
                hashCode =  this.Status.          GetHashCode()       * 5 ^
                           (this.UpdateRequestId?.GetHashCode() ?? 0) * 3 ^
                            base.                 GetHashCode();
            }

        }

        #endregion


        #region Documentation

        // {
        //   "$schema": "http://json-schema.org/draft-06/schema#",
        //   "$id": "urn:OCPP:Cp:1.6:2020:3:SignedFirmwareStatusNotification.req",
        //   "definitions": {
        //     "FirmwareStatusEnumType": {
        //       "type": "string",
        //       "additionalProperties": false,
        //       "enum": [
        //         "Downloaded",
        //         "DownloadFailed",
        //         "Downloading",
        //         "DownloadScheduled",
        //         "DownloadPaused",
        //         "Idle",
        //         "InstallationFailed",
        //         "Installing",
        //         "Installed",
        //         "InstallRebooting",
        //         "InstallScheduled",
        //         "InstallVerificationFailed",
        //         "InvalidSignature",
        //         "SignatureVerified"
        //       ]
        //     }
        //   },
        //   "type": "object",
        //   "additionalProperties": false,
        //   "properties": {
        //     "status": {
        //       "$ref": "#/definitions/FirmwareStatusEnumType"
        //     },
        //     "requestId": {
        //       "type": "integer"
        //     }
        //   },
        //   "required": [
        //     "status"
        //   ]
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a SignedFirmwareStatusNotification request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomSignedFirmwareStatusNotificationRequestParser">An optional delegate to parse custom SignedFirmwareStatusNotification requests.</param>
        public static SignedFirmwareStatusNotificationRequest Parse(JObject                                                                JSON,
                                                                    Request_Id                                                             RequestId,
                                                                    SourceRouting                                                          Destination,
                                                                    NetworkPath                                                            NetworkPath,
                                                                    DateTimeOffset?                                                        RequestTimestamp                                      = null,
                                                                    TimeSpan?                                                              RequestTimeout                                        = null,
                                                                    EventTracking_Id?                                                      EventTrackingId                                       = null,
                                                                    CustomJObjectParserDelegate<SignedFirmwareStatusNotificationRequest>?  CustomSignedFirmwareStatusNotificationRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var signedFirmwareStatusNotificationRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomSignedFirmwareStatusNotificationRequestParser))
            {
                return signedFirmwareStatusNotificationRequest;
            }

            throw new ArgumentException("The given JSON representation of a SignedFirmwareStatusNotification request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out SignedFirmwareStatusNotificationRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a SignedFirmwareStatusNotification request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="SignedFirmwareStatusNotificationRequest">The parsed SignedFirmwareStatusNotification request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomSignedFirmwareStatusNotificationRequestParser">An optional delegate to parse custom SignedFirmwareStatusNotification requests.</param>
        public static Boolean TryParse(JObject                                                                JSON,
                                       Request_Id                                                             RequestId,
                                       SourceRouting                                                          Destination,
                                       NetworkPath                                                            NetworkPath,
                                       [NotNullWhen(true)]  out SignedFirmwareStatusNotificationRequest?      SignedFirmwareStatusNotificationRequest,
                                       [NotNullWhen(false)] out String?                                       ErrorResponse,
                                       DateTimeOffset?                                                        RequestTimestamp                                      = null,
                                       TimeSpan?                                                              RequestTimeout                                        = null,
                                       EventTracking_Id?                                                      EventTrackingId                                       = null,
                                       CustomJObjectParserDelegate<SignedFirmwareStatusNotificationRequest>?  CustomSignedFirmwareStatusNotificationRequestParser   = null)
        {

            try
            {

                SignedFirmwareStatusNotificationRequest = null;

                #region Status        [mandatory]

                if (!JSON.ParseMandatory("status",
                                         "firmware status",
                                         FirmwareStatusExtensions.TryParse,
                                         out FirmwareStatus Status,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region UpdateRequestId    [optional]

                if (JSON.ParseOptional("requestId",
                                       "update request identification",
                                       out Int32? UpdateRequestId,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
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


                SignedFirmwareStatusNotificationRequest = new SignedFirmwareStatusNotificationRequest(

                                                              Destination,
                                                              Status,
                                                              UpdateRequestId,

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

                if (CustomSignedFirmwareStatusNotificationRequestParser is not null)
                    SignedFirmwareStatusNotificationRequest = CustomSignedFirmwareStatusNotificationRequestParser(JSON,
                                                                                                                  SignedFirmwareStatusNotificationRequest);

                return true;

            }
            catch (Exception e)
            {
                SignedFirmwareStatusNotificationRequest  = null;
                ErrorResponse                            = "The given JSON representation of a SignedFirmwareStatusNotification request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomSignedFirmwareStatusNotificationRequestSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomSignedFirmwareStatusNotificationRequestSerializer">A delegate to serialize custom SignedFirmwareStatusNotification requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<SignedFirmwareStatusNotificationRequest>?  CustomSignedFirmwareStatusNotificationRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?                                CustomSignatureSerializer                                 = null,
                              CustomJObjectSerializerDelegate<CustomData>?                               CustomCustomDataSerializer                                = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("status",       Status.    AsText()),

                           UpdateRequestId.HasValue
                               ? new JProperty("requestId",    UpdateRequestId.Value)
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomSignedFirmwareStatusNotificationRequestSerializer is not null
                       ? CustomSignedFirmwareStatusNotificationRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out SignedFirmwareStatusNotificationRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a SignedFirmwareStatusNotification request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="SignedFirmwareStatusNotificationRequest">The SignedFirmwareStatusNotification request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomSignedFirmwareStatusNotificationRequestParser">A delegate to read custom SignedFirmwareStatusNotification requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                                           CBOR,
                                           Request_Id                                                          RequestId,
                                           SourceRouting                                                       Destination,
                                           NetworkPath                                                         NetworkPath,
                                           [NotNullWhen(true)]  out SignedFirmwareStatusNotificationRequest?   SignedFirmwareStatusNotificationRequest,
                                           [NotNullWhen(false)] out String?                                    ErrorResponse,
                                           DateTimeOffset?                                                     RequestTimestamp                                      = null,
                                           TimeSpan?                                                           RequestTimeout                                        = null,
                                           EventTracking_Id?                                                   EventTrackingId                                       = null,
                                           CustomCBORParserDelegate<SignedFirmwareStatusNotificationRequest>?  CustomSignedFirmwareStatusNotificationRequestParser   = null)
        {

            try
            {

                SignedFirmwareStatusNotificationRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a SignedFirmwareStatusNotification request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("status",
                                             "firmware status",
                                             out var StatusText,
                                             out ErrorResponse))
                {
                    return false;
                }

                var Status = FirmwareStatusExtensions.Parse(StatusText);

                Int32? UpdateRequestId = null;

                if (CBOR.ParseOptionalInt64("requestId",
                                             "update request identification",
                                             out var UpdateRequestIdNumber,
                                             out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;


                    if (UpdateRequestIdNumber is not Int64 UpdateRequestIdValue || UpdateRequestIdValue < Int32.MinValue || UpdateRequestIdValue > Int32.MaxValue)
                    {
                        ErrorResponse = $"Invalid update request identification '{UpdateRequestIdNumber}'!";
                        return false;
                    }

                    UpdateRequestId = (Int32) UpdateRequestIdValue;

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


                SignedFirmwareStatusNotificationRequest = new SignedFirmwareStatusNotificationRequest(

                                                              Destination,
                                                              Status,
                                                              UpdateRequestId,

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

                if (CustomSignedFirmwareStatusNotificationRequestParser is not null)
                    SignedFirmwareStatusNotificationRequest = CustomSignedFirmwareStatusNotificationRequestParser(CBOR,
                                                                                                                 SignedFirmwareStatusNotificationRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SignedFirmwareStatusNotificationRequest = null;
                ErrorResponse = "The given CBOR representation of a SignedFirmwareStatusNotification request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomSignedFirmwareStatusNotificationRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this SignedFirmwareStatusNotification request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomSignedFirmwareStatusNotificationRequestSerializer">A delegate to serialize custom SignedFirmwareStatusNotification requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<SignedFirmwareStatusNotificationRequest>? CustomSignedFirmwareStatusNotificationRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("status",                    CBORValue.FromText(Status.AsText())),
                           ("requestId",                 OCPPCBORExtensions.Int(UpdateRequestId)),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomSignedFirmwareStatusNotificationRequestSerializer is not null
                       ? CustomSignedFirmwareStatusNotificationRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (SignedFirmwareStatusNotificationRequest1, SignedFirmwareStatusNotificationRequest2)

        /// <summary>
        /// Compares two SignedFirmwareStatusNotification requests for equality.
        /// </summary>
        /// <param name="SignedFirmwareStatusNotificationRequest1">A SignedFirmwareStatusNotification request.</param>
        /// <param name="SignedFirmwareStatusNotificationRequest2">Another SignedFirmwareStatusNotification request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (SignedFirmwareStatusNotificationRequest? SignedFirmwareStatusNotificationRequest1,
                                           SignedFirmwareStatusNotificationRequest? SignedFirmwareStatusNotificationRequest2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(SignedFirmwareStatusNotificationRequest1, SignedFirmwareStatusNotificationRequest2))
                return true;

            // If one is null, but not both, return false.
            if (SignedFirmwareStatusNotificationRequest1 is null || SignedFirmwareStatusNotificationRequest2 is null)
                return false;

            return SignedFirmwareStatusNotificationRequest1.Equals(SignedFirmwareStatusNotificationRequest2);

        }

        #endregion

        #region Operator != (SignedFirmwareStatusNotificationRequest1, SignedFirmwareStatusNotificationRequest2)

        /// <summary>
        /// Compares two SignedFirmwareStatusNotification requests for inequality.
        /// </summary>
        /// <param name="SignedFirmwareStatusNotificationRequest1">A SignedFirmwareStatusNotification request.</param>
        /// <param name="SignedFirmwareStatusNotificationRequest2">Another SignedFirmwareStatusNotification request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (SignedFirmwareStatusNotificationRequest? SignedFirmwareStatusNotificationRequest1,
                                           SignedFirmwareStatusNotificationRequest? SignedFirmwareStatusNotificationRequest2)

            => !(SignedFirmwareStatusNotificationRequest1 == SignedFirmwareStatusNotificationRequest2);

        #endregion

        #endregion

        #region IEquatable<SignedFirmwareStatusNotificationRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two SignedFirmwareStatusNotification requests for equality.
        /// </summary>
        /// <param name="Object">A SignedFirmwareStatusNotification request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is SignedFirmwareStatusNotificationRequest signedFirmwareStatusNotificationRequest &&
                   Equals(signedFirmwareStatusNotificationRequest);


        #endregion

        #region Equals(SignedFirmwareStatusNotificationRequest)

        /// <summary>
        /// Compares two SignedFirmwareStatusNotification requests for equality.
        /// </summary>
        /// <param name="SignedFirmwareStatusNotificationRequest">A SignedFirmwareStatusNotification request to compare with.</param>
        public override Boolean Equals(SignedFirmwareStatusNotificationRequest? SignedFirmwareStatusNotificationRequest)

            => SignedFirmwareStatusNotificationRequest is not null &&

               Status.     Equals(SignedFirmwareStatusNotificationRequest.Status) &&

            ((!UpdateRequestId.HasValue && !SignedFirmwareStatusNotificationRequest.UpdateRequestId.HasValue) ||
               UpdateRequestId.HasValue &&  SignedFirmwareStatusNotificationRequest.UpdateRequestId.HasValue && UpdateRequestId.Value.Equals(SignedFirmwareStatusNotificationRequest.UpdateRequestId.Value)) &&

               base.GenericEquals(SignedFirmwareStatusNotificationRequest);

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

            => $"{Status}{(UpdateRequestId.HasValue ? $" ({UpdateRequestId.Value})" : "")}";

        #endregion

    }

}
