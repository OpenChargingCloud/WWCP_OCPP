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
    /// The NotifyAllowedEnergyTransfer request.
    /// </summary>
    public class NotifyAllowedEnergyTransferRequest : ARequest<NotifyAllowedEnergyTransferRequest>,
                                                      IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/notifyAllowedEnergyTransferRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext                    Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The transaction for which the allowed energy transfer modes apply.
        /// </summary>
        [Mandatory]
        public Transaction_Id                   TransactionId                 { get; }

        /// <summary>
        /// The enumeration of allowed energy transfer modes.
        /// </summary>
        [Mandatory]
        public IEnumerable<EnergyTransferMode>  AllowedEnergyTransferModes    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new NotifyAllowedEnergyTransfer request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="TransactionId">The transaction for which the allowed energy transfer modes apply.</param>
        /// <param name="AllowedEnergyTransferModes">An enumeration of allowed energy transfer modes.</param>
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
        public NotifyAllowedEnergyTransferRequest(SourceRouting                    Destination,
                                                  Transaction_Id                   TransactionId,
                                                  IEnumerable<EnergyTransferMode>  AllowedEnergyTransferModes,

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
                   nameof(NotifyAllowedEnergyTransferRequest)[..^7],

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

            if (!AllowedEnergyTransferModes.Any())
                throw new ArgumentException("The given enumeration of allowed energy transfer modes must not be empty!",
                                            nameof(AllowedEnergyTransferModes));

            this.TransactionId               = TransactionId;
            this.AllowedEnergyTransferModes  = AllowedEnergyTransferModes.Distinct();

            unchecked
            {
                hashCode = this.TransactionId.             GetHashCode()  * 5 ^
                           this.AllowedEnergyTransferModes.CalcHashCode() * 3 ^
                           base.GetHashCode();
            }

        }

        #endregion


        #region Documentation

        // {
        //     "$schema": "http://json-schema.org/draft-06/schema#",
        //     "$id": "urn:OCPP:Cp:2:2025:1:NotifyAllowedEnergyTransferRequest",
        //     "comment": "OCPP 2.1 Edition 1 (c) OCA, Creative Commons Attribution-NoDerivatives 4.0 International Public License",
        //     "definitions": {
        //         "EnergyTransferModeEnumType": {
        //             "javaType": "EnergyTransferModeEnum",
        //             "type": "string",
        //             "additionalProperties": false,
        //             "enum": [
        //                 "AC_single_phase",
        //                 "AC_two_phase",
        //                 "AC_three_phase",
        //                 "DC",
        //                 "AC_BPT",
        //                 "AC_BPT_DER",
        //                 "AC_DER",
        //                 "DC_BPT",
        //                 "DC_ACDP",
        //                 "DC_ACDP_BPT",
        //                 "WPT"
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
        //         "transactionId": {
        //             "description": "The transaction for which the allowed energy transfer is allowed.",
        //             "type": "string",
        //             "maxLength": 36
        //         },
        //         "allowedEnergyTransfer": {
        //             "description": "Modes of energy transfer that are accepted by CSMS.",
        //             "type": "array",
        //             "additionalItems": false,
        //             "items": {
        //                 "$ref": "#/definitions/EnergyTransferModeEnumType"
        //             },
        //             "minItems": 1
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "transactionId",
        //         "allowedEnergyTransfer"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a NotifyAllowedEnergyTransfer request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomNotifyAllowedEnergyTransferRequestParser">A delegate to parse custom NotifyAllowedEnergyTransfer requests.</param>
        public static NotifyAllowedEnergyTransferRequest Parse(JObject                                                           JSON,
                                                               Request_Id                                                        RequestId,
                                                               SourceRouting                                                     Destination,
                                                               NetworkPath                                                       NetworkPath,
                                                               DateTimeOffset?                                                   RequestTimestamp                                 = null,
                                                               TimeSpan?                                                         RequestTimeout                                   = null,
                                                               EventTracking_Id?                                                 EventTrackingId                                  = null,
                                                               CustomJObjectParserDelegate<NotifyAllowedEnergyTransferRequest>?  CustomNotifyAllowedEnergyTransferRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var notifyAllowedEnergyTransferRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomNotifyAllowedEnergyTransferRequestParser))
            {
                return notifyAllowedEnergyTransferRequest;
            }

            throw new ArgumentException("The given JSON representation of a NotifyAllowedEnergyTransfer request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out NotifyAllowedEnergyTransferRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a NotifyAllowedEnergyTransfer request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="NotifyAllowedEnergyTransferRequest">The parsed NotifyAllowedEnergyTransfer request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomNotifyAllowedEnergyTransferRequestParser">A delegate to parse custom NotifyAllowedEnergyTransfer requests.</param>
        public static Boolean TryParse(JObject                                                           JSON,
                                       Request_Id                                                        RequestId,
                                       SourceRouting                                                     Destination,
                                       NetworkPath                                                       NetworkPath,
                                       [NotNullWhen(true)]  out NotifyAllowedEnergyTransferRequest?      NotifyAllowedEnergyTransferRequest,
                                       [NotNullWhen(false)] out String?                                  ErrorResponse,
                                       DateTimeOffset?                                                   RequestTimestamp                                 = null,
                                       TimeSpan?                                                         RequestTimeout                                   = null,
                                       EventTracking_Id?                                                 EventTrackingId                                  = null,
                                       CustomJObjectParserDelegate<NotifyAllowedEnergyTransferRequest>?  CustomNotifyAllowedEnergyTransferRequestParser   = null)
        {

            try
            {

                NotifyAllowedEnergyTransferRequest = null;

                #region TransactionId                 [mandatory]

                if (!JSON.ParseMandatory("transactionId",
                                         "transaction identification",
                                         Transaction_Id.TryParse,
                                         out Transaction_Id TransactionId,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region AllowedEnergyTransferModes    [mandatory]

                if (!JSON.ParseMandatoryHashSet("allowedEnergyTransfer",
                                                "allowed energy transfer modes",
                                                EnergyTransferMode.TryParse,
                                                out HashSet<EnergyTransferMode> AllowedEnergyTransferModes,
                                                out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Signatures                    [optional, OCPP_CSE]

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

                #region CustomData                    [optional]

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


                NotifyAllowedEnergyTransferRequest = new NotifyAllowedEnergyTransferRequest(

                                                         Destination,
                                                         TransactionId,
                                                         AllowedEnergyTransferModes,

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

                if (CustomNotifyAllowedEnergyTransferRequestParser is not null)
                    NotifyAllowedEnergyTransferRequest = CustomNotifyAllowedEnergyTransferRequestParser(JSON,
                                                                                                        NotifyAllowedEnergyTransferRequest);

                return true;

            }
            catch (Exception e)
            {
                NotifyAllowedEnergyTransferRequest  = null;
                ErrorResponse                       = "The given JSON representation of a NotifyAllowedEnergyTransfer request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomNotifyAllowedEnergyTransferRequestSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomNotifyAllowedEnergyTransferRequestSerializer">A delegate to serialize custom NotifyAllowedEnergyTransfer requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                               IncludeJSONLDContext                                 = false,
                              CustomJObjectSerializerDelegate<NotifyAllowedEnergyTransferRequest>?  CustomNotifyAllowedEnergyTransferRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?                           CustomSignatureSerializer                            = null,
                              CustomJObjectSerializerDelegate<CustomData>?                          CustomCustomDataSerializer                           = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",                DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("transactionId",           TransactionId.       ToString()),
                                 new JProperty("allowedEnergyTransfer",   new JArray(AllowedEnergyTransferModes.Select(allowedEnergyTransferMode => allowedEnergyTransferMode.ToString()))),

                           Signatures.Any()
                               ? new JProperty("signatures",              new JArray(Signatures.                Select(signature                 => signature.                ToJSON(CustomSignatureSerializer,
                                                                                                                                                                                     CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",              CustomData.          ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomNotifyAllowedEnergyTransferRequestSerializer is not null
                       ? CustomNotifyAllowedEnergyTransferRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out NotifyAllowedEnergyTransferRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a NotifyAllowedEnergyTransfer request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="NotifyAllowedEnergyTransferRequest">The NotifyAllowedEnergyTransfer request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomNotifyAllowedEnergyTransferRequestParser">A delegate to read custom NotifyAllowedEnergyTransfer requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                                      CBOR,
                                           Request_Id                                                     RequestId,
                                           SourceRouting                                                  Destination,
                                           NetworkPath                                                    NetworkPath,
                                           [NotNullWhen(true)]  out NotifyAllowedEnergyTransferRequest?   NotifyAllowedEnergyTransferRequest,
                                           [NotNullWhen(false)] out String?                               ErrorResponse,
                                           DateTimeOffset?                                                RequestTimestamp                                 = null,
                                           TimeSpan?                                                      RequestTimeout                                   = null,
                                           EventTracking_Id?                                              EventTrackingId                                  = null,
                                           CustomCBORParserDelegate<NotifyAllowedEnergyTransferRequest>?  CustomNotifyAllowedEnergyTransferRequestParser   = null)
        {

            try
            {

                NotifyAllowedEnergyTransferRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a NotifyAllowedEnergyTransfer request is not a map!";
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

                if (!CBOR.ParseMandatoryList<EnergyTransferMode>("allowedEnergyTransfer",
                                               "allowed energy transfer modes",
                                               (CBORValue item, out EnergyTransferMode value, out String? errorResponse) => {
                                                   value         = default;
                                                   errorResponse = item.Kind == CBORValueKind.TextString && EnergyTransferMode.TryParse(item.AsText(), out value)
                                                                       ? null
                                                                       : $"Invalid allowed energy transfer mode '{item}'!";
                                                   return errorResponse is null;
                                               },
                                               out var AllowedEnergyTransferModes,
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


                NotifyAllowedEnergyTransferRequest = new NotifyAllowedEnergyTransferRequest(

                                                         Destination,
                                                         TransactionId,
                                                         AllowedEnergyTransferModes,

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

                if (CustomNotifyAllowedEnergyTransferRequestParser is not null)
                    NotifyAllowedEnergyTransferRequest = CustomNotifyAllowedEnergyTransferRequestParser(CBOR,
                                                                                                       NotifyAllowedEnergyTransferRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                NotifyAllowedEnergyTransferRequest = null;
                ErrorResponse = "The given CBOR representation of a NotifyAllowedEnergyTransfer request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomNotifyAllowedEnergyTransferRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this NotifyAllowedEnergyTransfer request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomNotifyAllowedEnergyTransferRequestSerializer">A delegate to serialize custom NotifyAllowedEnergyTransfer requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<NotifyAllowedEnergyTransferRequest>? CustomNotifyAllowedEnergyTransferRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("transactionId",             CBORValue.FromText(TransactionId.ToString())),
                           ("allowedEnergyTransfer",     OCPPCBORExtensions.Array(AllowedEnergyTransferModes, x => CBORValue.FromText(x.ToString()))),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomNotifyAllowedEnergyTransferRequestSerializer is not null
                       ? CustomNotifyAllowedEnergyTransferRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (NotifyAllowedEnergyTransferRequest1, NotifyAllowedEnergyTransferRequest2)

        /// <summary>
        /// Compares two NotifyAllowedEnergyTransfer requests for equality.
        /// </summary>
        /// <param name="NotifyAllowedEnergyTransferRequest1">A NotifyAllowedEnergyTransfer request.</param>
        /// <param name="NotifyAllowedEnergyTransferRequest2">Another NotifyAllowedEnergyTransfer request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (NotifyAllowedEnergyTransferRequest? NotifyAllowedEnergyTransferRequest1,
                                           NotifyAllowedEnergyTransferRequest? NotifyAllowedEnergyTransferRequest2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(NotifyAllowedEnergyTransferRequest1, NotifyAllowedEnergyTransferRequest2))
                return true;

            // If one is null, but not both, return false.
            if (NotifyAllowedEnergyTransferRequest1 is null || NotifyAllowedEnergyTransferRequest2 is null)
                return false;

            return NotifyAllowedEnergyTransferRequest1.Equals(NotifyAllowedEnergyTransferRequest2);

        }

        #endregion

        #region Operator != (NotifyAllowedEnergyTransferRequest1, NotifyAllowedEnergyTransferRequest2)

        /// <summary>
        /// Compares two NotifyAllowedEnergyTransfer requests for inequality.
        /// </summary>
        /// <param name="NotifyAllowedEnergyTransferRequest1">A NotifyAllowedEnergyTransfer request.</param>
        /// <param name="NotifyAllowedEnergyTransferRequest2">Another NotifyAllowedEnergyTransfer request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (NotifyAllowedEnergyTransferRequest? NotifyAllowedEnergyTransferRequest1,
                                           NotifyAllowedEnergyTransferRequest? NotifyAllowedEnergyTransferRequest2)

            => !(NotifyAllowedEnergyTransferRequest1 == NotifyAllowedEnergyTransferRequest2);

        #endregion

        #endregion

        #region IEquatable<NotifyAllowedEnergyTransferRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two NotifyAllowedEnergyTransfer requests for equality.
        /// </summary>
        /// <param name="Object">A NotifyAllowedEnergyTransfer request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is NotifyAllowedEnergyTransferRequest notifyAllowedEnergyTransferRequest &&
                   Equals(notifyAllowedEnergyTransferRequest);

        #endregion

        #region Equals(NotifyAllowedEnergyTransferRequest)

        /// <summary>
        /// Compares two NotifyAllowedEnergyTransfer requests for equality.
        /// </summary>
        /// <param name="NotifyAllowedEnergyTransferRequest">A NotifyAllowedEnergyTransfer request to compare with.</param>
        public override Boolean Equals(NotifyAllowedEnergyTransferRequest? NotifyAllowedEnergyTransferRequest)

            => NotifyAllowedEnergyTransferRequest is not null &&

               AllowedEnergyTransferModes.Count().Equals(NotifyAllowedEnergyTransferRequest.AllowedEnergyTransferModes.Count()) &&
               AllowedEnergyTransferModes.All(allowedEnergyTransferMode => NotifyAllowedEnergyTransferRequest.AllowedEnergyTransferModes.Contains(allowedEnergyTransferMode)) &&

               base.GenericEquals(NotifyAllowedEnergyTransferRequest);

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

            => $"{AllowedEnergyTransferModes.Count()} allowed energy transfer modes";

        #endregion


    }

}
