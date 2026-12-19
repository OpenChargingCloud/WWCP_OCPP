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
    /// The ReserveNow request.
    /// </summary>
    public class ReserveNowRequest : ARequest<ReserveNowRequest>,
                                     IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/reserveNowRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext    Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The unique identification of this reservation.
        /// </summary>
        [Mandatory]
        public Reservation_Id   Id               { get; }

        /// <summary>
        /// The timestamp when the reservation ends.
        /// </summary>
        [Mandatory]
        public DateTimeOffset   ExpiryDate       { get; }

        /// <summary>
        /// The unique token identification for which the reservation is being made.
        /// </summary>
        [Mandatory]
        public IdToken          IdToken          { get; }

        /// <summary>
        /// The optional connector type to be reserved.
        /// </summary>
        [Optional]
        public ConnectorType?  ConnectorType    { get; }

        /// <summary>
        /// The identification of the EVSE to be reserved.
        /// A value of 0 means that the reservation is not for
        /// a specific connector.
        /// </summary>
        [Optional]
        public EVSE_Id?         EVSEId           { get; }

        /// <summary>
        /// The optional group identifier for which the reservation is being made.
        /// </summary>
        [Optional]
        public IdToken?         GroupIdToken     { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new ReserveNow request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="Id">The unique identification of this reservation.</param>
        /// <param name="ExpiryDate">The timestamp when the reservation ends.</param>
        /// <param name="IdToken">The unique token identification for which the reservation is being made.</param>
        /// <param name="ConnectorType">An optional connector type to be reserved..</param>
        /// <param name="EVSEId">The identification of the EVSE to be reserved. A value of 0 means that the reservation is not for a specific EVSE.</param>
        /// <param name="GroupIdToken">An optional group identifier for which the reservation is being made.</param>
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
        public ReserveNowRequest(SourceRouting            Destination,
                                 Reservation_Id           Id,
                                 DateTimeOffset           ExpiryDate,
                                 IdToken                  IdToken,
                                 ConnectorType?           ConnectorType         = null,
                                 EVSE_Id?                 EVSEId                = null,
                                 IdToken?                 GroupIdToken          = null,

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
                   nameof(ReserveNowRequest)[..^7],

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

            this.Id             = Id;
            this.ExpiryDate     = ExpiryDate;
            this.IdToken        = IdToken;
            this.ConnectorType  = ConnectorType;
            this.EVSEId         = EVSEId;
            this.GroupIdToken   = GroupIdToken;


            unchecked
            {

                hashCode = this.Id.            GetHashCode()       * 17 ^
                           this.ExpiryDate.    GetHashCode()       * 13 ^
                           this.IdToken.       GetHashCode()       * 11 ^

                          (this.ConnectorType?.GetHashCode() ?? 0) *  7 ^
                          (this.EVSEId?.       GetHashCode() ?? 0) *  5 ^
                          (this.GroupIdToken?. GetHashCode() ?? 0) *  3 ^

                           base.               GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "$schema": "http://json-schema.org/draft-06/schema#",
        //     "$id": "urn:OCPP:Cp:2:2025:1:ReserveNowRequest",
        //     "comment": "OCPP 2.1 Edition 1 (c) OCA, Creative Commons Attribution-NoDerivatives 4.0 International Public License",
        //     "definitions": {
        //         "AdditionalInfoType": {
        //             "description": "Contains a case insensitive identifier to use for the authorization and the type of authorization to support multiple forms of identifiers.",
        //             "javaType": "AdditionalInfo",
        //             "type": "object",
        //             "additionalProperties": false,
        //             "properties": {
        //                 "additionalIdToken": {
        //                     "description": "*(2.1)* This field specifies the additional IdToken.",
        //                     "type": "string",
        //                     "maxLength": 255
        //                 },
        //                 "type": {
        //                     "description": "_additionalInfo_ can be used to send extra information to CSMS in addition to the regular authorization with _IdToken_. _AdditionalInfo_ contains one or more custom _types_, which need to be agreed upon by all parties involved. When the _type_ is not supported, the CSMS/Charging Station MAY ignore the _additionalInfo_.",
        //                     "type": "string",
        //                     "maxLength": 50
        //                 },
        //                 "customData": {
        //                     "$ref": "#/definitions/CustomDataType"
        //                 }
        //             },
        //             "required": [
        //                 "additionalIdToken",
        //                 "type"
        //             ]
        //         },
        //         "IdTokenType": {
        //             "description": "Contains a case insensitive identifier to use for the authorization and the type of authorization to support multiple forms of identifiers.",
        //             "javaType": "IdToken",
        //             "type": "object",
        //             "additionalProperties": false,
        //             "properties": {
        //                 "additionalInfo": {
        //                     "type": "array",
        //                     "additionalItems": false,
        //                     "items": {
        //                         "$ref": "#/definitions/AdditionalInfoType"
        //                     },
        //                     "minItems": 1
        //                 },
        //                 "idToken": {
        //                     "description": "*(2.1)* IdToken is case insensitive. Might hold the hidden id of an RFID tag, but can for example also contain a UUID.",
        //                     "type": "string",
        //                     "maxLength": 255
        //                 },
        //                 "type": {
        //                     "description": "*(2.1)* Enumeration of possible idToken types. Values defined in Appendix as IdTokenEnumStringType.",
        //                     "type": "string",
        //                     "maxLength": 20
        //                 },
        //                 "customData": {
        //                     "$ref": "#/definitions/CustomDataType"
        //                 }
        //             },
        //             "required": [
        //                 "idToken",
        //                 "type"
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
        //         "id": {
        //             "description": "Id of reservation.",
        //             "type": "integer",
        //             "minimum": 0.0
        //         },
        //         "expiryDateTime": {
        //             "description": "Date and time at which the reservation expires.",
        //             "type": "string",
        //             "format": "date-time"
        //         },
        //         "connectorType": {
        //             "description": "This field specifies the connector type. Values defined in Appendix as ConnectorEnumStringType.",
        //             "type": "string",
        //             "maxLength": 20
        //         },
        //         "idToken": {
        //             "$ref": "#/definitions/IdTokenType"
        //         },
        //         "evseId": {
        //             "description": "This contains ID of the evse to be reserved.",
        //             "type": "integer",
        //             "minimum": 0.0
        //         },
        //         "groupIdToken": {
        //             "$ref": "#/definitions/IdTokenType"
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "id",
        //         "expiryDateTime",
        //         "idToken"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a ReserveNow request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomReserveNowRequestParser">A delegate to parse custom ReserveNow requests.</param>
        public static ReserveNowRequest Parse(JObject                                          JSON,
                                              Request_Id                                       RequestId,
                                              SourceRouting                                    Destination,
                                              NetworkPath                                      NetworkPath,
                                              DateTimeOffset?                                  RequestTimestamp                = null,
                                              TimeSpan?                                        RequestTimeout                  = null,
                                              EventTracking_Id?                                EventTrackingId                 = null,
                                              CustomJObjectParserDelegate<ReserveNowRequest>?  CustomReserveNowRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var reserveNowRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomReserveNowRequestParser))
            {
                return reserveNowRequest;
            }

            throw new ArgumentException("The given JSON representation of a ReserveNow response is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out ReserveNowRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a ReserveNow request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="ReserveNowRequest">The parsed ReserveNow request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomReserveNowRequestParser">A delegate to parse custom ReserveNowRequest requests.</param>
        public static Boolean TryParse(JObject                                          JSON,
                                       Request_Id                                       RequestId,
                                       SourceRouting                                    Destination,
                                       NetworkPath                                      NetworkPath,
                                       [NotNullWhen(true)]  out ReserveNowRequest?      ReserveNowRequest,
                                       [NotNullWhen(false)] out String?                 ErrorResponse,
                                       DateTimeOffset?                                  RequestTimestamp                = null,
                                       TimeSpan?                                        RequestTimeout                  = null,
                                       EventTracking_Id?                                EventTrackingId                 = null,
                                       CustomJObjectParserDelegate<ReserveNowRequest>?  CustomReserveNowRequestParser   = null)
        {

            try
            {

                ReserveNowRequest = null;

                #region Id                   [mandatory]

                if (!JSON.ParseMandatory("id",
                                         "reservation identification",
                                         Reservation_Id.TryParse,
                                         out Reservation_Id Id,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region ExpiryDateTime       [mandatory]

                if (!JSON.ParseMandatory("expiryDateTime",
                                         "expiry timestamp",
                                         out DateTime ExpiryDateTime,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region IdToken              [mandatory]

                if (!JSON.ParseMandatoryJSON("idToken",
                                             "identification token",
                                             OCPPv2_1.IdToken.TryParse,
                                             out IdToken? IdToken,
                                             out ErrorResponse) ||
                     IdToken is null)
                {
                    return false;
                }

                #endregion

                #region ConnectorType        [optional]

                if (JSON.ParseOptional("connectorType",
                                       "connector type",
                                       OCPPv2_1.ConnectorType.TryParse,
                                       out ConnectorType? ConnectorType,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region EVSEId               [optional]

                if (JSON.ParseOptional("evseId",
                                       "evse identification",
                                       EVSE_Id.TryParse,
                                       out EVSE_Id? EVSEId,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region GroupIdToken         [optional]

                if (JSON.ParseOptionalJSON("groupIdToken",
                                           "group identification token",
                                           OCPPv2_1.IdToken.TryParse,
                                           out IdToken GroupIdToken,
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


                ReserveNowRequest = new ReserveNowRequest(

                                        Destination,
                                        Id,
                                        ExpiryDateTime,
                                        IdToken,
                                        ConnectorType,
                                        EVSEId,
                                        GroupIdToken,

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

                if (CustomReserveNowRequestParser is not null)
                    ReserveNowRequest = CustomReserveNowRequestParser(JSON,
                                                                      ReserveNowRequest);

                return true;

            }
            catch (Exception e)
            {
                ReserveNowRequest  = null;
                ErrorResponse      = "The given JSON representation of a ReserveNow request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomReserveNowRequestSerializer = null, CustomIdTokenSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomReserveNowRequestSerializer">A delegate to serialize custom ReserveNow requests.</param>
        /// <param name="CustomIdTokenSerializer">A delegate to serialize custom identification tokens.</param>
        /// <param name="CustomAdditionalInfoSerializer">A delegate to serialize custom additional information objects.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                              IncludeJSONLDContext                = false,
                              CustomJObjectSerializerDelegate<ReserveNowRequest>?  CustomReserveNowRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<IdToken>?            CustomIdTokenSerializer             = null,
                              CustomJObjectSerializerDelegate<AdditionalInfo>?     CustomAdditionalInfoSerializer      = null,
                              CustomJObjectSerializerDelegate<Signature>?          CustomSignatureSerializer           = null,
                              CustomJObjectSerializerDelegate<CustomData>?         CustomCustomDataSerializer          = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",         DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("id",               Id.Value),
                                 new JProperty("expiryDateTime",   ExpiryDate.          ToISO8601()),
                                 new JProperty("idToken",          IdToken.             ToJSON(CustomIdTokenSerializer,
                                                                                               CustomAdditionalInfoSerializer,
                                                                                               CustomCustomDataSerializer)),

                           ConnectorType.HasValue
                               ? new JProperty("connectorType",    ConnectorType.Value. ToString())
                               : null,

                           EVSEId.HasValue
                               ? new JProperty("evseId",           EVSEId.Value.Value)
                               : null,

                           GroupIdToken is not null
                               ? new JProperty("groupIdToken",     GroupIdToken.        ToJSON(CustomIdTokenSerializer,
                                                                                               CustomAdditionalInfoSerializer,
                                                                                               CustomCustomDataSerializer))
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",       new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                              CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",       CustomData.          ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomReserveNowRequestSerializer is not null
                       ? CustomReserveNowRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out ReserveNowRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a ReserveNow request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="ReserveNowRequest">The ReserveNow request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomReserveNowRequestParser">A delegate to read custom ReserveNow requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                     CBOR,
                                           Request_Id                                    RequestId,
                                           SourceRouting                                 Destination,
                                           NetworkPath                                   NetworkPath,
                                           [NotNullWhen(true)]  out ReserveNowRequest?   ReserveNowRequest,
                                           [NotNullWhen(false)] out String?              ErrorResponse,
                                           DateTimeOffset?                               RequestTimestamp                = null,
                                           TimeSpan?                                     RequestTimeout                  = null,
                                           EventTracking_Id?                             EventTrackingId                 = null,
                                           CustomCBORParserDelegate<ReserveNowRequest>?  CustomReserveNowRequestParser   = null)
        {

            try
            {

                ReserveNowRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a ReserveNow request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryUInt64("id",
                                               "reservation identification",
                                               out var IdNumber,
                                               out ErrorResponse))
                {
                    return false;
                }

                if (IdNumber > UInt64.MaxValue || !global::cloud.charging.open.protocols.OCPPv2_1.Reservation_Id.TryParse((UInt64) IdNumber, out var Id))
                {
                    ErrorResponse = $"Invalid reservation identification '{IdNumber}'!";
                    return false;
                }

                if (!CBOR.ParseMandatoryValue("expiryDateTime",
                                              "expiry timestamp",
                                              OCPPCBORExtensions.TryParseTimestamp,
                                              out DateTimeOffset ExpiryDateTime,
                                              out ErrorResponse))
                {
                    return false;
                }

                if (!CBOR.ParseMandatory("idToken",
                                         "identification token",
                                         OCPPv2_1.IdToken.TryParseCBOR,
                                         out IdToken? IdToken,
                                         out ErrorResponse))
                {
                    return false;
                }

                ConnectorType? ConnectorType = null;

                if (CBOR.ParseOptionalText("connectorType",
                                           "connector type",
                                           out var ConnectorTypeText,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;


                    if (!global::cloud.charging.open.protocols.OCPPv2_1.ConnectorType.TryParse(ConnectorTypeText!, out var ConnectorTypeValue))
                    {
                        ErrorResponse = $"Invalid connector type '{ConnectorTypeText}'!";
                        return false;
                    }

                    ConnectorType = ConnectorTypeValue;

                }

                if (ErrorResponse is not null)
                    return false;

                EVSE_Id? EVSEId = null;

                if (CBOR.ParseOptionalUInt64("evseId",
                                             "evse identification",
                                             out var EVSEIdNumber,
                                             out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;


                    if (EVSEIdNumber is not UInt64 EVSEIdValue || EVSEIdValue > UInt16.MaxValue || !global::cloud.charging.open.protocols.OCPPv2_1.EVSE_Id.TryParse((UInt16) EVSEIdValue, out var EVSEIdId))
                    {
                        ErrorResponse = $"Invalid evse identification '{EVSEIdNumber}'!";
                        return false;
                    }

                    EVSEId = EVSEIdId;

                }

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("groupIdToken",
                                   "group identification token",
                                   OCPPv2_1.IdToken.TryParseCBOR,
                                   out IdToken? GroupIdToken,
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


                ReserveNowRequest = new ReserveNowRequest(

                                        Destination,
                                        Id,
                                        ExpiryDateTime,
                                        IdToken,
                                        ConnectorType,
                                        EVSEId,
                                        GroupIdToken,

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

                if (CustomReserveNowRequestParser is not null)
                    ReserveNowRequest = CustomReserveNowRequestParser(CBOR,
                                                                     ReserveNowRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ReserveNowRequest = null;
                ErrorResponse = "The given CBOR representation of a ReserveNow request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomReserveNowRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this ReserveNow request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomReserveNowRequestSerializer">A delegate to serialize custom ReserveNow requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<ReserveNowRequest>? CustomReserveNowRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("id",                        CBORValue.FromUInt64(Id.Value)),
                           ("expiryDateTime",            ExpiryDate.ToCBOR()),
                           ("idToken",                   IdToken.ToCBOR()),
                           ("connectorType",             OCPPCBORExtensions.Text(ConnectorType?.ToString())),
                           ("evseId",                    OCPPCBORExtensions.UInt(EVSEId?.Value)),
                           ("groupIdToken",              GroupIdToken?.ToCBOR()),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomReserveNowRequestSerializer is not null
                       ? CustomReserveNowRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (ReserveNowRequest1, ReserveNowRequest2)

        /// <summary>
        /// Compares two ReserveNow requests for equality.
        /// </summary>
        /// <param name="ReserveNowRequest1">A ReserveNow request.</param>
        /// <param name="ReserveNowRequest2">Another ReserveNow request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (ReserveNowRequest? ReserveNowRequest1,
                                           ReserveNowRequest? ReserveNowRequest2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(ReserveNowRequest1, ReserveNowRequest2))
                return true;

            // If one is null, but not both, return false.
            if (ReserveNowRequest1 is null || ReserveNowRequest2 is null)
                return false;

            return ReserveNowRequest1.Equals(ReserveNowRequest2);

        }

        #endregion

        #region Operator != (ReserveNowRequest1, ReserveNowRequest2)

        /// <summary>
        /// Compares two ReserveNow requests for inequality.
        /// </summary>
        /// <param name="ReserveNowRequest1">A ReserveNow request.</param>
        /// <param name="ReserveNowRequest2">Another ReserveNow request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (ReserveNowRequest? ReserveNowRequest1,
                                           ReserveNowRequest? ReserveNowRequest2)

            => !(ReserveNowRequest1 == ReserveNowRequest2);

        #endregion

        #endregion

        #region IEquatable<ReserveNowRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two ReserveNow requests for equality.
        /// </summary>
        /// <param name="Object">A ReserveNow request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is ReserveNowRequest reserveNowRequest &&
                   Equals(reserveNowRequest);

        #endregion

        #region Equals(ReserveNowRequest)

        /// <summary>
        /// Compares two ReserveNow requests for equality.
        /// </summary>
        /// <param name="ReserveNowRequest">A ReserveNow request to compare with.</param>
        public override Boolean Equals(ReserveNowRequest? ReserveNowRequest)

            => ReserveNowRequest is not null &&

               Id.Equals(ReserveNowRequest.Id) &&
               ExpiryDate.   Equals(ReserveNowRequest.ExpiryDate)    &&
               IdToken.      Equals(ReserveNowRequest.IdToken)       &&

            ((!ConnectorType.HasValue    && !ReserveNowRequest.ConnectorType.HasValue)    ||
              (ConnectorType.HasValue    &&  ReserveNowRequest.ConnectorType.HasValue    && ConnectorType.Equals(ReserveNowRequest.ConnectorType)))  &&

            ((!EVSEId.       HasValue    && !ReserveNowRequest.EVSEId.       HasValue)    ||
              (EVSEId.       HasValue    &&  ReserveNowRequest.EVSEId.       HasValue    && EVSEId.       Equals(ReserveNowRequest.EVSEId)))         &&

             ((GroupIdToken  is     null &&  ReserveNowRequest.GroupIdToken  is     null) ||
              (GroupIdToken  is not null &&  ReserveNowRequest.GroupIdToken  is not null && GroupIdToken. Equals(ReserveNowRequest.GroupIdToken)))   &&

               base.  GenericEquals(ReserveNowRequest);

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

                   Id,
                   " till ",
                   ExpiryDate.ToISO8601(),
                   " for ",
                   IdToken.ToString(),

                   ConnectorType.HasValue
                       ? ", connector type: " + ConnectorType.Value.ToString()
                       : "",

                   EVSEId.HasValue
                       ? ", EVSE Id: "        + EVSEId.       Value.ToString()
                       : "",

                   GroupIdToken is not null
                       ? "GroupIdToken: "     + GroupIdToken.       ToString()
                       : ""

               );

        #endregion

    }

}
