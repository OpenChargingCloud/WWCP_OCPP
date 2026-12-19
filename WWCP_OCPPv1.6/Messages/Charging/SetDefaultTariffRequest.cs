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
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.CS
{

    /// <summary>
    /// The SetDefaultTariff request: a central system gives a connector of a charge point,
    /// or all of its connectors, a default tariff - the message of OCPP 2.1, as a message of
    /// its own of OCPP 1.6, with the connector identification of OCPP 1.6 in place of the
    /// EVSE identification (0 means every connector, as evseId 0 means every EVSE in
    /// OCPP 2.1) and the tariff in the shape of OCPP 2.1.
    /// </summary>
    public class SetDefaultTariffRequest : ARequest<SetDefaultTariffRequest>,
                                           IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v1.6/cs/setDefaultTariffRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext  Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The identification of the connector the default tariff applies to.
        /// A value of 0 means "all connectors" of the charge point.
        /// </summary>
        [Mandatory]
        public Connector_Id   ConnectorId    { get; }

        /// <summary>
        /// The default tariff.
        /// </summary>
        [Mandatory]
        public Tariff         Tariff         { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new SetDefaultTariff request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="ConnectorId">The identification of the connector the default tariff applies to. A value of 0 means "all connectors".</param>
        /// <param name="Tariff">The default tariff.</param>
        ///
        /// <param name="SignKeys">An optional enumeration of keys to be used for signing this request.</param>
        /// <param name="SignInfos">An optional enumeration of information to be used for signing this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this request.</param>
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
        public SetDefaultTariffRequest(SourceRouting            Destination,
                                       Connector_Id             ConnectorId,
                                       Tariff                   Tariff,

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
                   nameof(SetDefaultTariffRequest)[..^7],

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

            this.ConnectorId  = ConnectorId;
            this.Tariff       = Tariff;

            unchecked
            {

                hashCode = this.ConnectorId.GetHashCode() * 5 ^
                           this.Tariff.     GetHashCode() * 3 ^
                           base.            GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // No official schema of OCPP 1.6: the one of OCPP 2.1, with the connector
        // identification of OCPP 1.6, an integer, in place of the EVSE identification.
        //
        // {
        //     "$schema":  "http://json-schema.org/draft-06/schema#",
        //     "$id":      "urn:OCPP:Cp:1.6:2026:12:SetDefaultTariffRequest",
        //     "type":     "object",
        //     "additionalProperties": false,
        //     "properties": {
        //         "connectorId": {
        //             "description": "Connector the tariff applies to; 0 means all connectors.",
        //             "type": "integer",
        //             "minimum": 0.0
        //         },
        //         "tariff": {
        //             "$ref": "#/definitions/TariffType"
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "connectorId",
        //         "tariff"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a SetDefaultTariff request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomSetDefaultTariffRequestParser">A delegate to parse custom SetDefaultTariff requests.</param>
        public static SetDefaultTariffRequest Parse(JObject                                                JSON,
                                                    Request_Id                                             RequestId,
                                                    SourceRouting                                          Destination,
                                                    NetworkPath                                            NetworkPath,
                                                    DateTimeOffset?                                        RequestTimestamp                      = null,
                                                    TimeSpan?                                              RequestTimeout                        = null,
                                                    EventTracking_Id?                                      EventTrackingId                       = null,
                                                    CustomJObjectParserDelegate<SetDefaultTariffRequest>?  CustomSetDefaultTariffRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var request,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomSetDefaultTariffRequestParser))
            {
                return request;
            }

            throw new ArgumentException("The given JSON representation of a SetDefaultTariff request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out SetDefaultTariffRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a SetDefaultTariff request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="SetDefaultTariffRequest">The parsed SetDefaultTariff request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomSetDefaultTariffRequestParser">A delegate to parse custom SetDefaultTariff requests.</param>
        public static Boolean TryParse(JObject                                                JSON,
                                       Request_Id                                             RequestId,
                                       SourceRouting                                          Destination,
                                       NetworkPath                                            NetworkPath,
                                       [NotNullWhen(true)]  out SetDefaultTariffRequest?      SetDefaultTariffRequest,
                                       [NotNullWhen(false)] out String?                       ErrorResponse,
                                       DateTimeOffset?                                        RequestTimestamp                      = null,
                                       TimeSpan?                                              RequestTimeout                        = null,
                                       EventTracking_Id?                                      EventTrackingId                       = null,
                                       CustomJObjectParserDelegate<SetDefaultTariffRequest>?  CustomSetDefaultTariffRequestParser   = null)
        {

            try
            {

                SetDefaultTariffRequest = null;

                #region ConnectorId    [mandatory]

                if (!JSON.ParseMandatory("connectorId",
                                         "connector identification",
                                         Connector_Id.TryParse,
                                         out Connector_Id ConnectorId,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Tariff         [mandatory]

                if (!JSON.ParseMandatoryJSON("tariff",
                                             "tariff",
                                             OCPPv1_6.Tariff.TryParse,
                                             out Tariff? Tariff,
                                             out ErrorResponse))
                {
                    return false;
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


                SetDefaultTariffRequest = new SetDefaultTariffRequest(

                                              Destination,
                                              ConnectorId,
                                              Tariff,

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

                if (CustomSetDefaultTariffRequestParser is not null)
                    SetDefaultTariffRequest = CustomSetDefaultTariffRequestParser(JSON,
                                                                                  SetDefaultTariffRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SetDefaultTariffRequest  = null;
                ErrorResponse            = "The given JSON representation of a SetDefaultTariff request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(IncludeJSONLDContext = false, CustomSetDefaultTariffRequestSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="IncludeJSONLDContext">Whether to include the JSON-LD context or not.</param>
        /// <param name="CustomSetDefaultTariffRequestSerializer">A delegate to serialize custom SetDefaultTariff requests.</param>
        /// <param name="CustomTariffSerializer">A delegate to serialize custom tariff JSON objects.</param>
        /// <param name="CustomMessageContentSerializer">A delegate to serialize custom MessageContent objects.</param>
        /// <param name="CustomPriceSerializer">A delegate to serialize custom price JSON objects.</param>
        /// <param name="CustomTaxRateSerializer">A delegate to serialize custom TaxRate JSON objects.</param>
        /// <param name="CustomTariffConditionsSerializer">A delegate to serialize custom TariffConditions JSON objects.</param>
        /// <param name="CustomTariffEnergySerializer">A delegate to serialize custom TariffEnergy JSON objects.</param>
        /// <param name="CustomTariffEnergyPriceSerializer">A delegate to serialize custom TariffEnergyPrice JSON objects.</param>
        /// <param name="CustomTariffTimeSerializer">A delegate to serialize custom TariffTime JSON objects.</param>
        /// <param name="CustomTariffTimePriceSerializer">A delegate to serialize custom TariffTimePrice JSON objects.</param>
        /// <param name="CustomTariffFixedSerializer">A delegate to serialize custom TariffFixed JSON objects.</param>
        /// <param name="CustomTariffFixedPriceSerializer">A delegate to serialize custom TariffFixedPrice JSON objects.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                    IncludeJSONLDContext                      = false,
                              CustomJObjectSerializerDelegate<SetDefaultTariffRequest>?  CustomSetDefaultTariffRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Tariff>?                   CustomTariffSerializer                    = null,
                              CustomJObjectSerializerDelegate<MessageContent>?           CustomMessageContentSerializer            = null,
                              CustomJObjectSerializerDelegate<Price>?                    CustomPriceSerializer                     = null,
                              CustomJObjectSerializerDelegate<TaxRate>?                  CustomTaxRateSerializer                   = null,
                              CustomJObjectSerializerDelegate<TariffConditions>?         CustomTariffConditionsSerializer          = null,
                              CustomJObjectSerializerDelegate<TariffEnergy>?             CustomTariffEnergySerializer              = null,
                              CustomJObjectSerializerDelegate<TariffEnergyPrice>?        CustomTariffEnergyPriceSerializer         = null,
                              CustomJObjectSerializerDelegate<TariffTime>?               CustomTariffTimeSerializer                = null,
                              CustomJObjectSerializerDelegate<TariffTimePrice>?          CustomTariffTimePriceSerializer           = null,
                              CustomJObjectSerializerDelegate<TariffFixed>?              CustomTariffFixedSerializer               = null,
                              CustomJObjectSerializerDelegate<TariffFixedPrice>?         CustomTariffFixedPriceSerializer          = null,
                              CustomJObjectSerializerDelegate<Signature>?                CustomSignatureSerializer                 = null,
                              CustomJObjectSerializerDelegate<CustomData>?               CustomCustomDataSerializer                = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",     DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("connectorId",  ConnectorId.Value),

                                 new JProperty("tariff",       Tariff.ToJSON(CustomTariffSerializer,
                                                                             CustomMessageContentSerializer,
                                                                             CustomPriceSerializer,
                                                                             CustomTaxRateSerializer,
                                                                             CustomTariffConditionsSerializer,
                                                                             CustomTariffEnergySerializer,
                                                                             CustomTariffEnergyPriceSerializer,
                                                                             CustomTariffTimeSerializer,
                                                                             CustomTariffTimePriceSerializer,
                                                                             CustomTariffFixedSerializer,
                                                                             CustomTariffFixedPriceSerializer,
                                                                             CustomSignatureSerializer,
                                                                             CustomCustomDataSerializer)),

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                        CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomSetDefaultTariffRequestSerializer is not null
                       ? CustomSetDefaultTariffRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out SetDefaultTariffRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a SetDefaultTariff request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="SetDefaultTariffRequest">The SetDefaultTariff request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomSetDefaultTariffRequestParser">A delegate to read custom SetDefaultTariff requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                           CBOR,
                                           Request_Id                                          RequestId,
                                           SourceRouting                                       Destination,
                                           NetworkPath                                         NetworkPath,
                                           [NotNullWhen(true)]  out SetDefaultTariffRequest?   SetDefaultTariffRequest,
                                           [NotNullWhen(false)] out String?                    ErrorResponse,
                                           DateTimeOffset?                                     RequestTimestamp                      = null,
                                           TimeSpan?                                           RequestTimeout                        = null,
                                           EventTracking_Id?                                   EventTrackingId                       = null,
                                           CustomCBORParserDelegate<SetDefaultTariffRequest>?  CustomSetDefaultTariffRequestParser   = null)
        {

            try
            {

                SetDefaultTariffRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a SetDefaultTariff request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryUInt64("connectorId",
                                               "connector identification",
                                               out var ConnectorIdNumber,
                                               out ErrorResponse))
                {
                    return false;
                }

                if (!Connector_Id.TryParse((UInt64) ConnectorIdNumber, out var ConnectorId))
                {
                    ErrorResponse = $"Invalid connector identification '{ConnectorIdNumber}'!";
                    return false;
                }

                if (!CBOR.ParseMandatory("tariff",
                                         "tariff",
                                         OCPPv1_6.Tariff.TryParseCBOR,
                                         out Tariff? Tariff,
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


                SetDefaultTariffRequest = new SetDefaultTariffRequest(

                                              Destination,
                                              ConnectorId,
                                              Tariff,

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

                if (CustomSetDefaultTariffRequestParser is not null)
                    SetDefaultTariffRequest = CustomSetDefaultTariffRequestParser(CBOR,
                                                                                  SetDefaultTariffRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SetDefaultTariffRequest  = null;
                ErrorResponse            = "The given CBOR representation of a SetDefaultTariff request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomSetDefaultTariffRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this SetDefaultTariff request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomSetDefaultTariffRequestSerializer">A delegate to serialize custom SetDefaultTariff requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<SetDefaultTariffRequest>? CustomSetDefaultTariffRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("connectorId",               CBORValue.FromUInt64(ConnectorId.Value)),
                           ("tariff",                    Tariff.ToCBOR()),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomSetDefaultTariffRequestSerializer is not null
                       ? CustomSetDefaultTariffRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        /// <summary>
        /// Compares two SetDefaultTariff requests for equality.
        /// </summary>
        /// <param name="SetDefaultTariffRequest1">A SetDefaultTariff request.</param>
        /// <param name="SetDefaultTariffRequest2">Another SetDefaultTariff request.</param>
        public static Boolean operator == (SetDefaultTariffRequest? SetDefaultTariffRequest1,
                                           SetDefaultTariffRequest? SetDefaultTariffRequest2)

            => ReferenceEquals(SetDefaultTariffRequest1, SetDefaultTariffRequest2) ||
               (SetDefaultTariffRequest1 is not null && SetDefaultTariffRequest2 is not null && SetDefaultTariffRequest1.Equals(SetDefaultTariffRequest2));

        /// <summary>
        /// Compares two SetDefaultTariff requests for inequality.
        /// </summary>
        /// <param name="SetDefaultTariffRequest1">A SetDefaultTariff request.</param>
        /// <param name="SetDefaultTariffRequest2">Another SetDefaultTariff request.</param>
        public static Boolean operator != (SetDefaultTariffRequest? SetDefaultTariffRequest1,
                                           SetDefaultTariffRequest? SetDefaultTariffRequest2)

            => !(SetDefaultTariffRequest1 == SetDefaultTariffRequest2);

        #endregion

        #region IEquatable<SetDefaultTariffRequest> Members

        /// <summary>
        /// Compares two SetDefaultTariff requests for equality.
        /// </summary>
        /// <param name="Object">A SetDefaultTariff request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is SetDefaultTariffRequest request &&
                   Equals(request);

        /// <summary>
        /// Compares two SetDefaultTariff requests for equality.
        /// </summary>
        /// <param name="SetDefaultTariffRequest">A SetDefaultTariff request to compare with.</param>
        public override Boolean Equals(SetDefaultTariffRequest? SetDefaultTariffRequest)

            => SetDefaultTariffRequest is not null &&

               ConnectorId.Equals(SetDefaultTariffRequest.ConnectorId) &&
               Tariff.     Equals(SetDefaultTariffRequest.Tariff)      &&

               base.GenericEquals(SetDefaultTariffRequest);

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

            => $"Set default tariff '{Tariff.Id}'{(ConnectorId.Value != 0 ? $" on connector {ConnectorId}" : " on all connectors")}";

        #endregion

    }

}
