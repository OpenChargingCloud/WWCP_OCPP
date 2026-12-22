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
    /// The GetTariffs request.
    /// </summary>
    public class GetTariffsRequest : ARequest<GetTariffsRequest>,
                                    IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/getTariffsRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext  Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The optional EVSE identification to get the tariff from.
        /// </summary>
        [Optional]
        public EVSE_Id?       EVSEId    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new GetTariffs request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="EVSEId">An optional EVSE identification to get the tariff from.</param>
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
        public GetTariffsRequest(SourceRouting            Destination,
                                 EVSE_Id?                 EVSEId                = null,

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
                   nameof(GetTariffsRequest)[..^7],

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

            this.EVSEId = EVSEId;

            unchecked
            {
                hashCode = (this.EVSEId?.GetHashCode() ?? 0) * 3 ^
                            base.        GetHashCode();
            }

        }

        #endregion


        #region Documentation

        // {
        //     "$schema": "http://json-schema.org/draft-06/schema#",
        //     "$id": "urn:OCPP:Cp:2:2025:1:GetTariffsRequest",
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
        //         "evseId": {
        //             "description": "EVSE id to get tariff from. When _evseId_ = 0, this gets tariffs from all EVSEs.",
        //             "type": "integer",
        //             "minimum": 0.0
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "evseId"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a GetTariffs request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomGetTariffsRequestParser">A delegate to parse custom setTariffs requests.</param>
        public static GetTariffsRequest Parse(JObject                                          JSON,
                                              Request_Id                                       RequestId,
                                              SourceRouting                                    Destination,
                                              NetworkPath                                      NetworkPath,
                                              DateTimeOffset?                                  RequestTimestamp                = null,
                                              TimeSpan?                                        RequestTimeout                  = null,
                                              EventTracking_Id?                                EventTrackingId                 = null,
                                              CustomJObjectParserDelegate<GetTariffsRequest>?  CustomGetTariffsRequestParser   = null,
                                              CustomJObjectParserDelegate<Signature>?          CustomSignatureParser           = null,
                                              CustomJObjectParserDelegate<CustomData>?         CustomCustomDataParser          = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var getTariffsRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomGetTariffsRequestParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
            {
                return getTariffsRequest;
            }

            throw new ArgumentException("The given JSON representation of a GetTariffs request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out GetTariffsRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a GetTariffs request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="GetTariffsRequest">The parsed setTariffs request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomGetTariffsRequestParser">A delegate to parse custom setTariffs requests.</param>
        public static Boolean TryParse(JObject                                          JSON,
                                       Request_Id                                       RequestId,
                                       SourceRouting                                    Destination,
                                       NetworkPath                                      NetworkPath,
                                       [NotNullWhen(true)]  out GetTariffsRequest?      GetTariffsRequest,
                                       [NotNullWhen(false)] out String?                 ErrorResponse,
                                       DateTimeOffset?                                  RequestTimestamp                = null,
                                       TimeSpan?                                        RequestTimeout                  = null,
                                       EventTracking_Id?                                EventTrackingId                 = null,
                                       CustomJObjectParserDelegate<GetTariffsRequest>?  CustomGetTariffsRequestParser   = null,
                                       CustomJObjectParserDelegate<Signature>?          CustomSignatureParser           = null,
                                       CustomJObjectParserDelegate<CustomData>?         CustomCustomDataParser          = null)
        {

            try
            {

                GetTariffsRequest = null;

                #region EVSEId        [mandatory]

                // Required in OCPP 2.1 - 0 for every EVSE - and it was read as
                // optional.
                if (!JSON.ParseMandatory("evseId",
                                         "EVSE identification",
                                         EVSE_Id.TryParse,
                                         out EVSE_Id EVSEId,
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


                GetTariffsRequest = new GetTariffsRequest(

                                        Destination,
                                        EVSEId,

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

                if (CustomGetTariffsRequestParser is not null)
                    GetTariffsRequest = CustomGetTariffsRequestParser(JSON,
                                                                      GetTariffsRequest);

                return true;

            }
            catch (Exception e)
            {
                GetTariffsRequest  = null;
                ErrorResponse     = "The given JSON representation of a GetTariffs request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomGetTariffsRequestSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomGetTariffsRequestSerializer">A delegate to serialize custom setTariffs requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                              IncludeJSONLDContext                = false,
                              CustomJObjectSerializerDelegate<GetTariffsRequest>?  CustomGetTariffsRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?          CustomSignatureSerializer           = null,
                              CustomJObjectSerializerDelegate<CustomData>?         CustomCustomDataSerializer          = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",     DefaultJSONLDContext.ToString())
                               : null,

                           // Always: the schema requires it, and no EVSE is all of them, 0.
                                 new JProperty("evseId",       EVSEId?.Value ?? 0),

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.          ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomGetTariffsRequestSerializer is not null
                       ? CustomGetTariffsRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out GetTariffsRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a GetTariffs request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="GetTariffsRequest">The GetTariffs request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomGetTariffsRequestParser">A delegate to read custom GetTariffs requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                     CBOR,
                                           Request_Id                                    RequestId,
                                           SourceRouting                                 Destination,
                                           NetworkPath                                   NetworkPath,
                                           [NotNullWhen(true)]  out GetTariffsRequest?   GetTariffsRequest,
                                           [NotNullWhen(false)] out String?              ErrorResponse,
                                           DateTimeOffset?                               RequestTimestamp                = null,
                                           TimeSpan?                                     RequestTimeout                  = null,
                                           EventTracking_Id?                             EventTrackingId                 = null,
                                           CustomCBORParserDelegate<GetTariffsRequest>?  CustomGetTariffsRequestParser   = null)
        {

            try
            {

                GetTariffsRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a GetTariffs request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryUInt64("evseId",
                                               "EVSE identification",
                                               out var EVSEIdNumber,
                                               out ErrorResponse))
                {
                    return false;
                }

                if (EVSEIdNumber > UInt16.MaxValue || !global::cloud.charging.open.protocols.OCPPv2_1.EVSE_Id.TryParse((UInt16) EVSEIdNumber, out var EVSEId))
                {
                    ErrorResponse = $"Invalid EVSE identification '{EVSEIdNumber}'!";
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


                GetTariffsRequest = new GetTariffsRequest(

                                        Destination,
                                        EVSEId,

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

                if (CustomGetTariffsRequestParser is not null)
                    GetTariffsRequest = CustomGetTariffsRequestParser(CBOR,
                                                                     GetTariffsRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                GetTariffsRequest = null;
                ErrorResponse = "The given CBOR representation of a GetTariffs request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomGetTariffsRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this GetTariffs request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomGetTariffsRequestSerializer">A delegate to serialize custom GetTariffs requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<GetTariffsRequest>? CustomGetTariffsRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("evseId",                    OCPPCBORExtensions.UInt(EVSEId?.Value)),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomGetTariffsRequestSerializer is not null
                       ? CustomGetTariffsRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (GetTariffsRequest1, GetTariffsRequest2)

        /// <summary>
        /// Compares two GetTariffs requests for equality.
        /// </summary>
        /// <param name="GetTariffsRequest1">A GetTariffs request.</param>
        /// <param name="GetTariffsRequest2">Another setTariff request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (GetTariffsRequest? GetTariffsRequest1,
                                           GetTariffsRequest? GetTariffsRequest2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(GetTariffsRequest1, GetTariffsRequest2))
                return true;

            // If one is null, but not both, return false.
            if (GetTariffsRequest1 is null || GetTariffsRequest2 is null)
                return false;

            return GetTariffsRequest1.Equals(GetTariffsRequest2);

        }

        #endregion

        #region Operator != (GetTariffsRequest1, GetTariffsRequest2)

        /// <summary>
        /// Compares two GetTariffs requests for inequality.
        /// </summary>
        /// <param name="GetTariffsRequest1">A GetTariffs request.</param>
        /// <param name="GetTariffsRequest2">Another setTariff request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (GetTariffsRequest? GetTariffsRequest1,
                                           GetTariffsRequest? GetTariffsRequest2)

            => !(GetTariffsRequest1 == GetTariffsRequest2);

        #endregion

        #endregion

        #region IEquatable<GetTariffsRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two GetTariffsRequest requests for equality.
        /// </summary>
        /// <param name="Object">A GetTariffsRequest request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is GetTariffsRequest getTariffsRequest &&
                   Equals(getTariffsRequest);

        #endregion

        #region Equals(GetTariffsRequest)

        /// <summary>
        /// Compares two GetTariffsRequest requests for equality.
        /// </summary>
        /// <param name="GetTariffsRequest">A GetTariffsRequest request to compare with.</param>
        public override Boolean Equals(GetTariffsRequest? GetTariffsRequest)

            => GetTariffsRequest is not null &&

            ((!EVSEId.HasValue && !GetTariffsRequest.EVSEId.HasValue) ||
              (EVSEId.HasValue &&  GetTariffsRequest.EVSEId.HasValue && EVSEId.Value.Equals(GetTariffsRequest.EVSEId.Value))) &&

               base.GenericEquals(GetTariffsRequest);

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

            => $"Get tariff{(EVSEId.HasValue ? $" from EVSE: {EVSEId.Value}" : "")}";

        #endregion

    }

}
