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

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The NotifyPriorityCharging request.
    /// </summary>
    public class NotifyPriorityChargingRequest : ARequest<NotifyPriorityChargingRequest>,
                                                 IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/cs/notifyPriorityChargingRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext   Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The transaction for which priority charging is requested.
        /// </summary>
        [Mandatory]
        public Transaction_Id  TransactionId    { get; }

        /// <summary>
        /// True, when priority charging was activated,
        /// or false, when it has stopped using the priority charging profile.
        /// </summary>
        [Mandatory]
        public Boolean         Activated        { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a NotifyPriorityCharging request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="TransactionId">The transaction for which priority charging is requested.</param>
        /// <param name="Activated">True, when priority charging was activated, or false, when it has stopped using the priority charging profile.</param>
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
        public NotifyPriorityChargingRequest(SourceRouting            Destination,
                                             Transaction_Id           TransactionId,
                                             Boolean                  Activated,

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
                   nameof(NotifyPriorityChargingRequest)[..^7],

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

            this.TransactionId  = TransactionId;
            this.Activated      = Activated;

            unchecked
            {
                hashCode = TransactionId.GetHashCode() * 5 ^
                           Activated.    GetHashCode() * 3 ^
                           base.         GetHashCode();
            }

        }

        #endregion


        #region Documentation

        // {
        //     "$schema": "http://json-schema.org/draft-06/schema#",
        //     "$id": "urn:OCPP:Cp:2:2025:1:NotifyPriorityChargingRequest",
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
        //         "transactionId": {
        //             "description": "The transaction for which priority charging is requested.",
        //             "type": "string",
        //             "maxLength": 36
        //         },
        //         "activated": {
        //             "description": "True if priority charging was activated. False if it has stopped using the priority charging profile.",
        //             "type": "boolean"
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "transactionId",
        //         "activated"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a NotifyPriorityCharging request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomNotifyPriorityChargingRequestParser">A delegate to parse custom NotifyPriorityCharging requests.</param>
        public static NotifyPriorityChargingRequest Parse(JObject                                                      JSON,
                                                          Request_Id                                                   RequestId,
                                                          SourceRouting                                                Destination,
                                                          NetworkPath                                                  NetworkPath,
                                                          DateTimeOffset?                                              RequestTimestamp                            = null,
                                                          TimeSpan?                                                    RequestTimeout                              = null,
                                                          EventTracking_Id?                                            EventTrackingId                             = null,
                                                          CustomJObjectParserDelegate<NotifyPriorityChargingRequest>?  CustomNotifyPriorityChargingRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var notifyPriorityChargingRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomNotifyPriorityChargingRequestParser))
            {
                return notifyPriorityChargingRequest;
            }

            throw new ArgumentException("The given JSON representation of a NotifyPriorityCharging request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out NotifyPriorityChargingRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a NotifyPriorityCharging request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="NotifyPriorityChargingRequest">The parsed NotifyPriorityCharging request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomNotifyPriorityChargingRequestParser">A delegate to parse custom NotifyPriorityCharging requests.</param>
        public static Boolean TryParse(JObject                                                      JSON,
                                       Request_Id                                                   RequestId,
                                       SourceRouting                                                Destination,
                                       NetworkPath                                                  NetworkPath,
                                       [NotNullWhen(true)]  out NotifyPriorityChargingRequest?      NotifyPriorityChargingRequest,
                                       [NotNullWhen(false)] out String?                             ErrorResponse,
                                       DateTimeOffset?                                              RequestTimestamp                            = null,
                                       TimeSpan?                                                    RequestTimeout                              = null,
                                       EventTracking_Id?                                            EventTrackingId                             = null,
                                       CustomJObjectParserDelegate<NotifyPriorityChargingRequest>?  CustomNotifyPriorityChargingRequestParser   = null)
        {

            try
            {

                NotifyPriorityChargingRequest = null;

                #region TransactionId    [mandatory]

                if (!JSON.ParseMandatory("transactionId",
                                         "transaction identification",
                                         Transaction_Id.TryParse,
                                         out Transaction_Id TransactionId,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Activated        [mandatory]

                if (!JSON.ParseMandatory("activated",
                                         "activated",
                                         out Boolean Activated,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Signatures       [optional, OCPP_CSE]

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

                #region CustomData       [optional]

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


                NotifyPriorityChargingRequest = new NotifyPriorityChargingRequest(

                                                    Destination,
                                                    TransactionId,
                                                    Activated,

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

                if (CustomNotifyPriorityChargingRequestParser is not null)
                    NotifyPriorityChargingRequest = CustomNotifyPriorityChargingRequestParser(JSON,
                                                                                              NotifyPriorityChargingRequest);

                return true;

            }
            catch (Exception e)
            {
                NotifyPriorityChargingRequest  = null;
                ErrorResponse                  = "The given JSON representation of a NotifyPriorityCharging request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomNotifyPriorityChargingRequestSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomNotifyPriorityChargingRequestSerializer">A delegate to serialize custom NotifyPriorityCharging requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                          IncludeJSONLDContext                            = false,
                              CustomJObjectSerializerDelegate<NotifyPriorityChargingRequest>?  CustomNotifyPriorityChargingRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?                      CustomSignatureSerializer                       = null,
                              CustomJObjectSerializerDelegate<CustomData>?                     CustomCustomDataSerializer                      = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",        DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("transactionId",   TransactionId.       ToString()),
                                 new JProperty("activated",       Activated),

                           Signatures.Any()
                               ? new JProperty("signatures",      new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                             CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",      CustomData.          ToJSON(CustomCustomDataSerializer))
                               : null);

            return CustomNotifyPriorityChargingRequestSerializer is not null
                       ? CustomNotifyPriorityChargingRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out NotifyPriorityChargingRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a NotifyPriorityCharging request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="NotifyPriorityChargingRequest">The NotifyPriorityCharging request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomNotifyPriorityChargingRequestParser">A delegate to read custom NotifyPriorityCharging requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                                 CBOR,
                                           Request_Id                                                RequestId,
                                           SourceRouting                                             Destination,
                                           NetworkPath                                               NetworkPath,
                                           [NotNullWhen(true)]  out NotifyPriorityChargingRequest?   NotifyPriorityChargingRequest,
                                           [NotNullWhen(false)] out String?                          ErrorResponse,
                                           DateTimeOffset?                                           RequestTimestamp                            = null,
                                           TimeSpan?                                                 RequestTimeout                              = null,
                                           EventTracking_Id?                                         EventTrackingId                             = null,
                                           CustomCBORParserDelegate<NotifyPriorityChargingRequest>?  CustomNotifyPriorityChargingRequestParser   = null)
        {

            try
            {

                NotifyPriorityChargingRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a NotifyPriorityCharging request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("transactionId",
                                             "transaction identification",
                                             out var TransactionIdText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!global::cloud.charging.open.protocols.OCPPv2_1.Transaction_Id.TryParse(TransactionIdText, out var TransactionId))
                {
                    ErrorResponse = $"Invalid transaction identification '{TransactionIdText}'!";
                    return false;
                }

                if (!CBOR.ParseMandatoryBoolean("activated",
                                       "activated",
                                       out var Activated,
                                       out ErrorResponse))
                {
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


                NotifyPriorityChargingRequest = new NotifyPriorityChargingRequest(

                                                    Destination,
                                                    TransactionId,
                                                    Activated,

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

                if (CustomNotifyPriorityChargingRequestParser is not null)
                    NotifyPriorityChargingRequest = CustomNotifyPriorityChargingRequestParser(CBOR,
                                                                                             NotifyPriorityChargingRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                NotifyPriorityChargingRequest = null;
                ErrorResponse = "The given CBOR representation of a NotifyPriorityCharging request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomNotifyPriorityChargingRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this NotifyPriorityCharging request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomNotifyPriorityChargingRequestSerializer">A delegate to serialize custom NotifyPriorityCharging requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<NotifyPriorityChargingRequest>? CustomNotifyPriorityChargingRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("transactionId",             CBORValue.FromText(TransactionId.ToString())),
                           ("activated",                 CBORValue.FromBoolean(Activated)),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomNotifyPriorityChargingRequestSerializer is not null
                       ? CustomNotifyPriorityChargingRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (NotifyPriorityChargingRequest1, NotifyPriorityChargingRequest2)

        /// <summary>
        /// Compares two NotifyPriorityCharging requests for equality.
        /// </summary>
        /// <param name="NotifyPriorityChargingRequest1">A NotifyPriorityCharging request.</param>
        /// <param name="NotifyPriorityChargingRequest2">Another NotifyPriorityCharging request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (NotifyPriorityChargingRequest? NotifyPriorityChargingRequest1,
                                           NotifyPriorityChargingRequest? NotifyPriorityChargingRequest2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(NotifyPriorityChargingRequest1, NotifyPriorityChargingRequest2))
                return true;

            // If one is null, but not both, return false.
            if (NotifyPriorityChargingRequest1 is null || NotifyPriorityChargingRequest2 is null)
                return false;

            return NotifyPriorityChargingRequest1.Equals(NotifyPriorityChargingRequest2);

        }

        #endregion

        #region Operator != (NotifyPriorityChargingRequest1, NotifyPriorityChargingRequest2)

        /// <summary>
        /// Compares two NotifyPriorityCharging requests for inequality.
        /// </summary>
        /// <param name="NotifyPriorityChargingRequest1">A NotifyPriorityCharging request.</param>
        /// <param name="NotifyPriorityChargingRequest2">Another NotifyPriorityCharging request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (NotifyPriorityChargingRequest? NotifyPriorityChargingRequest1,
                                           NotifyPriorityChargingRequest? NotifyPriorityChargingRequest2)

            => !(NotifyPriorityChargingRequest1 == NotifyPriorityChargingRequest2);

        #endregion

        #endregion

        #region IEquatable<NotifyPriorityChargingRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two NotifyPriorityCharging requests for equality.
        /// </summary>
        /// <param name="Object">A NotifyPriorityCharging request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is NotifyPriorityChargingRequest notifyPriorityChargingRequest &&
                   Equals(notifyPriorityChargingRequest);

        #endregion

        #region Equals(NotifyPriorityChargingRequest)

        /// <summary>
        /// Compares two NotifyPriorityCharging requests for equality.
        /// </summary>
        /// <param name="NotifyPriorityChargingRequest">A NotifyPriorityCharging request to compare with.</param>
        public override Boolean Equals(NotifyPriorityChargingRequest? NotifyPriorityChargingRequest)

            => NotifyPriorityChargingRequest is not null &&

               TransactionId.Equals(NotifyPriorityChargingRequest.TransactionId) &&
               Activated.    Equals(NotifyPriorityChargingRequest.Activated)     &&

               base.GenericEquals(NotifyPriorityChargingRequest);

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

            => $"'{TransactionId}' was {(Activated ? "activated" : "deactivated")}";

        #endregion

    }

}
