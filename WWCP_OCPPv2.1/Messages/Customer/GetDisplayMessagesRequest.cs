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
    /// The GetDisplayMessages request.
    /// </summary>
    public class GetDisplayMessagesRequest : ARequest<GetDisplayMessagesRequest>,
                                             IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/getDisplayMessagesRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext                   Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The unique identification of this GetDisplayMessages request.
        /// </summary>
        [Mandatory]
        public Int32                           GetDisplayMessagesRequestId    { get; }

        /// <summary>
        /// An optional filter on display message identifications.
        /// This field SHALL NOT contain more ids than set in NumberOfDisplayMessages.maxLimit.
        /// </summary>
        [Optional]
        public IEnumerable<DisplayMessage_Id>  Ids                            { get; }

        /// <summary>
        /// The optional filter on message priorities.
        /// </summary>
        [Optional]
        public MessagePriority?                Priority                       { get; }

        /// <summary>
        /// The optional filter on message states.
        /// </summary>
        [Optional]
        public MessageState?                   State                          { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new GetDisplayMessages request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="GetDisplayMessagesRequestId">The unique identification of this GetDisplayMessages request.</param>
        /// <param name="Ids">An optional filter on display message identifications. This field SHALL NOT contain more ids than set in NumberOfDisplayMessages.maxLimit.</param>
        /// <param name="Priority">The optional filter on message priorities.</param>
        /// <param name="State">The optional filter on message states.</param>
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
        public GetDisplayMessagesRequest(SourceRouting                    Destination,
                                         Int32                            GetDisplayMessagesRequestId,
                                         IEnumerable<DisplayMessage_Id>?  Ids                   = null,
                                         MessagePriority?                 Priority              = null,
                                         MessageState?                    State                 = null,

                                         IEnumerable<KeyPair>?            SignKeys              = null,
                                         IEnumerable<SignInfo>?           SignInfos             = null,
                                         IEnumerable<Signature>?          Signatures            = null,

                                         CustomData?                      CustomData            = null,

                                         Request_Id?                      RequestId             = null,
                                         DateTimeOffset?                  RequestTimestamp      = null,
                                         TimeSpan?                        RequestTimeout        = null,
                                         EventTracking_Id?                EventTrackingId       = null,
                                         NetworkPath?                     NetworkPath           = null,
                                         SerializationFormats?            SerializationFormat   = null,
                                         CancellationToken                CancellationToken     = default)

            : base(Destination,
                   nameof(GetDisplayMessagesRequest)[..^7],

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

            this.GetDisplayMessagesRequestId  = GetDisplayMessagesRequestId;
            this.Ids                          = Ids?.Distinct() ?? Array.Empty<DisplayMessage_Id>();
            this.Priority                     = Priority;
            this.State                        = State;


            unchecked
            {

                hashCode = this.GetDisplayMessagesRequestId.GetHashCode()       * 11 ^
                           this.Ids.                        CalcHashCode()      *  7 ^
                          (this.Priority?.                  GetHashCode() ?? 0) *  5 ^
                          (this.State?.                     GetHashCode() ?? 0) *  3 ^

                           base.                            GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "$schema": "http://json-schema.org/draft-06/schema#",
        //     "$id": "urn:OCPP:Cp:2:2025:1:GetDisplayMessagesRequest",
        //     "comment": "OCPP 2.1 Edition 1 (c) OCA, Creative Commons Attribution-NoDerivatives 4.0 International Public License",
        //     "definitions": {
        //         "MessagePriorityEnumType": {
        //             "description": "If provided the Charging Station shall return Display Messages with the given priority only.",
        //             "javaType": "MessagePriorityEnum",
        //             "type": "string",
        //             "additionalProperties": false,
        //             "enum": [
        //                 "AlwaysFront",
        //                 "InFront",
        //                 "NormalCycle"
        //             ]
        //         },
        //         "MessageStateEnumType": {
        //             "description": "If provided the Charging Station shall return Display Messages with the given state only. ",
        //             "javaType": "MessageStateEnum",
        //             "type": "string",
        //             "additionalProperties": false,
        //             "enum": [
        //                 "Charging",
        //                 "Faulted",
        //                 "Idle",
        //                 "Unavailable",
        //                 "Suspended",
        //                 "Discharging"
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
        //             "description": "If provided the Charging Station shall return Display Messages of the given ids. This field SHALL NOT contain more ids than set in &lt;&lt;configkey-number-of-display-messages,NumberOfDisplayMessages.maxLimit&gt;&gt;",
        //             "type": "array",
        //             "additionalItems": false,
        //             "items": {
        //                 "type": "integer",
        //                 "minimum": 0.0
        //             },
        //             "minItems": 1
        //         },
        //         "requestId": {
        //             "description": "The Id of this request.",
        //             "type": "integer"
        //         },
        //         "priority": {
        //             "$ref": "#/definitions/MessagePriorityEnumType"
        //         },
        //         "state": {
        //             "$ref": "#/definitions/MessageStateEnumType"
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "requestId"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a GetDisplayMessages request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomGetDisplayMessagesRequestParser">A delegate to parse custom GetDisplayMessages requests.</param>
        public static GetDisplayMessagesRequest Parse(JObject                                                  JSON,
                                                      Request_Id                                               RequestId,
                                                      SourceRouting                                            Destination,
                                                      NetworkPath                                              NetworkPath,
                                                      DateTimeOffset?                                          RequestTimestamp                        = null,
                                                      TimeSpan?                                                RequestTimeout                          = null,
                                                      EventTracking_Id?                                        EventTrackingId                         = null,
                                                      CustomJObjectParserDelegate<GetDisplayMessagesRequest>?  CustomGetDisplayMessagesRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var getDisplayMessagesRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomGetDisplayMessagesRequestParser))
            {
                return getDisplayMessagesRequest;
            }

            throw new ArgumentException("The given JSON representation of a GetDisplayMessages request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out GetDisplayMessagesRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a GetDisplayMessages request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="GetDisplayMessagesRequest">The parsed GetDisplayMessages request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomGetDisplayMessagesRequestParser">A delegate to parse custom GetDisplayMessages requests.</param>
        public static Boolean TryParse(JObject                                                  JSON,
                                       Request_Id                                               RequestId,
                                       SourceRouting                                            Destination,
                                       NetworkPath                                              NetworkPath,
                                       [NotNullWhen(true)]  out GetDisplayMessagesRequest?      GetDisplayMessagesRequest,
                                       [NotNullWhen(false)] out String?                         ErrorResponse,
                                       DateTimeOffset?                                          RequestTimestamp                        = null,
                                       TimeSpan?                                                RequestTimeout                          = null,
                                       EventTracking_Id?                                        EventTrackingId                         = null,
                                       CustomJObjectParserDelegate<GetDisplayMessagesRequest>?  CustomGetDisplayMessagesRequestParser   = null)
        {

            try
            {

                GetDisplayMessagesRequest = null;

                #region GetDisplayMessagesRequestId    [mandatory]

                if (!JSON.ParseMandatory("requestId",
                                         "GetDisplayMessages request identification",
                                         out Int32 GetDisplayMessagesRequestId,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Ids                            [optional]

                if (JSON.ParseOptionalHashSet("id",
                                              "display message identifications",
                                              DisplayMessage_Id.TryParse,
                                              out HashSet<DisplayMessage_Id> Ids,
                                              out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Priority                       [optional]

                if (JSON.ParseOptional("priority",
                                       "display message priority",
                                       MessagePriority.TryParse,
                                       out MessagePriority? Priority,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region State                          [optional]

                if (JSON.ParseOptional("state",
                                       "display message state",
                                       MessageState.TryParse,
                                       out MessageState? State,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Signatures                     [optional, OCPP_CSE]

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

                #region CustomData                     [optional]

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


                GetDisplayMessagesRequest = new GetDisplayMessagesRequest(

                                                Destination,
                                                GetDisplayMessagesRequestId,
                                                Ids,
                                                Priority,
                                                State,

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

                if (CustomGetDisplayMessagesRequestParser is not null)
                    GetDisplayMessagesRequest = CustomGetDisplayMessagesRequestParser(JSON,
                                                                                      GetDisplayMessagesRequest);

                return true;

            }
            catch (Exception e)
            {
                GetDisplayMessagesRequest  = null;
                ErrorResponse              = "The given JSON representation of a GetDisplayMessages request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomGetDisplayMessagesRequestSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomGetDisplayMessagesRequestSerializer">A delegate to serialize custom GetDisplayMessages requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                      IncludeJSONLDContext                        = false,
                              CustomJObjectSerializerDelegate<GetDisplayMessagesRequest>?  CustomGetDisplayMessagesRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?                  CustomSignatureSerializer                   = null,
                              CustomJObjectSerializerDelegate<CustomData>?                 CustomCustomDataSerializer                  = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",     DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("requestId",    GetDisplayMessagesRequestId),

                           Ids.Any()
                               ? new JProperty("id",           new JArray(Ids.Select(id => id.Value)))
                               : null,

                           Priority.HasValue
                               ? new JProperty("priority",     Priority.Value.      ToString())
                               : null,

                           State.HasValue
                               ? new JProperty("state",        State.   Value.      ToString())
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.          ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomGetDisplayMessagesRequestSerializer is not null
                       ? CustomGetDisplayMessagesRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out GetDisplayMessagesRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a GetDisplayMessages request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="GetDisplayMessagesRequest">The GetDisplayMessages request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomGetDisplayMessagesRequestParser">A delegate to read custom GetDisplayMessages requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                             CBOR,
                                           Request_Id                                            RequestId,
                                           SourceRouting                                         Destination,
                                           NetworkPath                                           NetworkPath,
                                           [NotNullWhen(true)]  out GetDisplayMessagesRequest?   GetDisplayMessagesRequest,
                                           [NotNullWhen(false)] out String?                      ErrorResponse,
                                           DateTimeOffset?                                       RequestTimestamp                        = null,
                                           TimeSpan?                                             RequestTimeout                          = null,
                                           EventTracking_Id?                                     EventTrackingId                         = null,
                                           CustomCBORParserDelegate<GetDisplayMessagesRequest>?  CustomGetDisplayMessagesRequestParser   = null)
        {

            try
            {

                GetDisplayMessagesRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a GetDisplayMessages request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryInt64("requestId",
                                               "GetDisplayMessages request identification",
                                               out var GetDisplayMessagesRequestIdNumber,
                                               out ErrorResponse))
                {
                    return false;
                }

                if (GetDisplayMessagesRequestIdNumber < Int32.MinValue || GetDisplayMessagesRequestIdNumber > Int32.MaxValue)
                {
                    ErrorResponse = $"Invalid GetDisplayMessages request identification '{GetDisplayMessagesRequestIdNumber}'!";
                    return false;
                }

                var GetDisplayMessagesRequestId = (Int32) GetDisplayMessagesRequestIdNumber;

                CBOR.ParseOptionalList<DisplayMessage_Id>("id",
                                               "display message identifications",
                                               (CBORValue item, out DisplayMessage_Id value, out String? errorResponse) => {
                                                   value         = default;
                                                   errorResponse = item.Kind == CBORValueKind.UnsignedInteger && item.AsUInt64() <= UInt64.MaxValue && global::cloud.charging.open.protocols.OCPPv2_1.DisplayMessage_Id.TryParse((UInt64) item.AsUInt64(), out value)
                                                                       ? null
                                                                       : $"Invalid display message identification '{item}'!";
                                                   return errorResponse is null;
                                               },
                                               out var Ids,
                                               out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                MessagePriority? Priority = null;

                if (CBOR.ParseOptionalText("priority",
                                           "display message priority",
                                           out var PriorityText,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;


                    if (!global::cloud.charging.open.protocols.OCPPv2_1.MessagePriority.TryParse(PriorityText!, out var PriorityValue))
                    {
                        ErrorResponse = $"Invalid display message priority '{PriorityText}'!";
                        return false;
                    }

                    Priority = PriorityValue;

                }

                if (ErrorResponse is not null)
                    return false;

                MessageState? State = null;

                if (CBOR.ParseOptionalText("state",
                                           "display message state",
                                           out var StateText,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;


                    if (!global::cloud.charging.open.protocols.OCPPv2_1.MessageState.TryParse(StateText!, out var StateValue))
                    {
                        ErrorResponse = $"Invalid display message state '{StateText}'!";
                        return false;
                    }

                    State = StateValue;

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


                GetDisplayMessagesRequest = new GetDisplayMessagesRequest(

                                                Destination,
                                                GetDisplayMessagesRequestId,
                                                Ids,
                                                Priority,
                                                State,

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

                if (CustomGetDisplayMessagesRequestParser is not null)
                    GetDisplayMessagesRequest = CustomGetDisplayMessagesRequestParser(CBOR,
                                                                                     GetDisplayMessagesRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                GetDisplayMessagesRequest = null;
                ErrorResponse = "The given CBOR representation of a GetDisplayMessages request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomGetDisplayMessagesRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this GetDisplayMessages request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomGetDisplayMessagesRequestSerializer">A delegate to serialize custom GetDisplayMessages requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<GetDisplayMessagesRequest>? CustomGetDisplayMessagesRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("requestId",                 CBORValue.FromInt64(GetDisplayMessagesRequestId)),
                           ("id",                        OCPPCBORExtensions.Array(Ids, x => CBORValue.FromUInt64(x.Value))),
                           ("priority",                  OCPPCBORExtensions.Text(Priority?.ToString())),
                           ("state",                     OCPPCBORExtensions.Text(State?.ToString())),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomGetDisplayMessagesRequestSerializer is not null
                       ? CustomGetDisplayMessagesRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (GetDisplayMessagesRequest1, GetDisplayMessagesRequest2)

        /// <summary>
        /// Compares two GetDisplayMessages requests for equality.
        /// </summary>
        /// <param name="GetDisplayMessagesRequest1">A GetDisplayMessages request.</param>
        /// <param name="GetDisplayMessagesRequest2">Another GetDisplayMessages request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (GetDisplayMessagesRequest? GetDisplayMessagesRequest1,
                                           GetDisplayMessagesRequest? GetDisplayMessagesRequest2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(GetDisplayMessagesRequest1, GetDisplayMessagesRequest2))
                return true;

            // If one is null, but not both, return false.
            if (GetDisplayMessagesRequest1 is null || GetDisplayMessagesRequest2 is null)
                return false;

            return GetDisplayMessagesRequest1.Equals(GetDisplayMessagesRequest2);

        }

        #endregion

        #region Operator != (GetDisplayMessagesRequest1, GetDisplayMessagesRequest2)

        /// <summary>
        /// Compares two GetDisplayMessages requests for inequality.
        /// </summary>
        /// <param name="GetDisplayMessagesRequest1">A GetDisplayMessages request.</param>
        /// <param name="GetDisplayMessagesRequest2">Another GetDisplayMessages request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (GetDisplayMessagesRequest? GetDisplayMessagesRequest1,
                                           GetDisplayMessagesRequest? GetDisplayMessagesRequest2)

            => !(GetDisplayMessagesRequest1 == GetDisplayMessagesRequest2);

        #endregion

        #endregion

        #region IEquatable<GetDisplayMessagesRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two GetDisplayMessages requests for equality.
        /// </summary>
        /// <param name="Object">A GetDisplayMessages request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is GetDisplayMessagesRequest getDisplayMessagesRequest &&
                   Equals(getDisplayMessagesRequest);

        #endregion

        #region Equals(GetDisplayMessagesRequest)

        /// <summary>
        /// Compares two GetDisplayMessages requests for equality.
        /// </summary>
        /// <param name="GetDisplayMessagesRequest">A GetDisplayMessages request to compare with.</param>
        public override Boolean Equals(GetDisplayMessagesRequest? GetDisplayMessagesRequest)

            => GetDisplayMessagesRequest is not null &&

               GetDisplayMessagesRequestId.Equals(GetDisplayMessagesRequest.GetDisplayMessagesRequestId) &&

               Ids.Count().Equals(GetDisplayMessagesRequest.Ids.Count()) &&
               Ids.All(id => GetDisplayMessagesRequest.Ids.Contains(id)) &&

            ((!Priority.HasValue && !GetDisplayMessagesRequest.Priority.HasValue) ||
              (Priority.HasValue &&  GetDisplayMessagesRequest.Priority.HasValue && Priority.Value.Equals(GetDisplayMessagesRequest.Priority.Value))) &&

            ((!State.   HasValue && !GetDisplayMessagesRequest.State.   HasValue) ||
              (State.   HasValue &&  GetDisplayMessagesRequest.State.   HasValue && State.   Value.Equals(GetDisplayMessagesRequest.State.   Value))) &&

               base.GenericEquals(GetDisplayMessagesRequest);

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

                   GetDisplayMessagesRequestId,

                   Ids.Any()
                       ? ": " + Ids.AggregateWith(",")
                       : "",

                   Priority.HasValue
                       ? " with priority: " + Priority.Value.ToString()
                       : "",

                   State.HasValue
                       ? " having state: "  + State.   Value.ToString()
                       : ""

               );

        #endregion

    }

}
