/*
 * Copyright (c) 2014-2027 GraphDefined GmbH <achim.friedland@graphdefined.com>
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
    /// The ChangeTransactionTariff request: a central system gives a running transaction
    /// of a charge point another tariff - the message of OCPP 2.1, as a message of its own
    /// of OCPP 1.6, with the transaction identification of OCPP 1.6 (an integer) and the
    /// tariff in the shape of OCPP 2.1.
    /// </summary>
    public class ChangeTransactionTariffRequest : ARequest<ChangeTransactionTariffRequest>,
                                                  IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v1.6/cs/changeTransactionTariffRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext   Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The identification of the transaction whose tariff is to be changed.
        /// </summary>
        [Mandatory]
        public Transaction_Id  TransactionId    { get; }

        /// <summary>
        /// The tariff to be applied to the transaction from now on.
        /// </summary>
        [Mandatory]
        public Tariff          Tariff           { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new ChangeTransactionTariff request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="TransactionId">The identification of the transaction whose tariff is to be changed.</param>
        /// <param name="Tariff">The tariff to be applied to the transaction from now on.</param>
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
        public ChangeTransactionTariffRequest(SourceRouting            Destination,
                                              Transaction_Id           TransactionId,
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
                   nameof(ChangeTransactionTariffRequest)[..^7],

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
            this.Tariff         = Tariff;

            unchecked
            {

                hashCode = this.TransactionId.GetHashCode() * 5 ^
                           this.Tariff.       GetHashCode() * 3 ^
                           base.              GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // No official schema of OCPP 1.6: the one of OCPP 2.1, with the transaction
        // identification of OCPP 1.6, an integer, as in RemoteStopTransaction.
        //
        // {
        //     "$schema":  "http://json-schema.org/draft-06/schema#",
        //     "$id":      "urn:OCPP:Cp:1.6:2026:12:ChangeTransactionTariffRequest",
        //     "type":     "object",
        //     "additionalProperties": false,
        //     "properties": {
        //         "tariff": {
        //             "$ref": "#/definitions/TariffType"
        //         },
        //         "transactionId": {
        //             "description": "Transaction id for new tariff.",
        //             "type": "integer"
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "transactionId",
        //         "tariff"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a ChangeTransactionTariff request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomChangeTransactionTariffRequestParser">A delegate to parse custom ChangeTransactionTariff requests.</param>
        public static ChangeTransactionTariffRequest Parse(JObject                                                       JSON,
                                                           Request_Id                                                    RequestId,
                                                           SourceRouting                                                 Destination,
                                                           NetworkPath                                                   NetworkPath,
                                                           DateTimeOffset?                                               RequestTimestamp                             = null,
                                                           TimeSpan?                                                     RequestTimeout                               = null,
                                                           EventTracking_Id?                                             EventTrackingId                              = null,
                                                           CustomJObjectParserDelegate<ChangeTransactionTariffRequest>?  CustomChangeTransactionTariffRequestParser   = null)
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
                         CustomChangeTransactionTariffRequestParser))
            {
                return request;
            }

            throw new ArgumentException("The given JSON representation of a ChangeTransactionTariff request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out ChangeTransactionTariffRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a ChangeTransactionTariff request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="ChangeTransactionTariffRequest">The parsed ChangeTransactionTariff request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomChangeTransactionTariffRequestParser">A delegate to parse custom ChangeTransactionTariff requests.</param>
        public static Boolean TryParse(JObject                                                       JSON,
                                       Request_Id                                                    RequestId,
                                       SourceRouting                                                 Destination,
                                       NetworkPath                                                   NetworkPath,
                                       [NotNullWhen(true)]  out ChangeTransactionTariffRequest?      ChangeTransactionTariffRequest,
                                       [NotNullWhen(false)] out String?                              ErrorResponse,
                                       DateTimeOffset?                                               RequestTimestamp                             = null,
                                       TimeSpan?                                                     RequestTimeout                               = null,
                                       EventTracking_Id?                                             EventTrackingId                              = null,
                                       CustomJObjectParserDelegate<ChangeTransactionTariffRequest>?  CustomChangeTransactionTariffRequestParser   = null)
        {

            try
            {

                ChangeTransactionTariffRequest = null;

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

                #region Tariff           [mandatory]

                if (!JSON.ParseMandatoryJSON("tariff",
                                             "tariff",
                                             OCPPv1_6.Tariff.TryParse,
                                             out Tariff? Tariff,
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


                ChangeTransactionTariffRequest = new ChangeTransactionTariffRequest(

                                                     Destination,
                                                     TransactionId,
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

                if (CustomChangeTransactionTariffRequestParser is not null)
                    ChangeTransactionTariffRequest = CustomChangeTransactionTariffRequestParser(JSON,
                                                                                               ChangeTransactionTariffRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ChangeTransactionTariffRequest  = null;
                ErrorResponse                   = "The given JSON representation of a ChangeTransactionTariff request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(IncludeJSONLDContext = false, CustomChangeTransactionTariffRequestSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="IncludeJSONLDContext">Whether to include the JSON-LD context or not.</param>
        /// <param name="CustomChangeTransactionTariffRequestSerializer">A delegate to serialize custom ChangeTransactionTariff requests.</param>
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
        public JObject ToJSON(Boolean                                                           IncludeJSONLDContext                             = false,
                              CustomJObjectSerializerDelegate<ChangeTransactionTariffRequest>?  CustomChangeTransactionTariffRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Tariff>?                          CustomTariffSerializer                           = null,
                              CustomJObjectSerializerDelegate<MessageContent>?                  CustomMessageContentSerializer                   = null,
                              CustomJObjectSerializerDelegate<Price>?                           CustomPriceSerializer                            = null,
                              CustomJObjectSerializerDelegate<TaxRate>?                         CustomTaxRateSerializer                          = null,
                              CustomJObjectSerializerDelegate<TariffConditions>?                CustomTariffConditionsSerializer                 = null,
                              CustomJObjectSerializerDelegate<TariffEnergy>?                    CustomTariffEnergySerializer                     = null,
                              CustomJObjectSerializerDelegate<TariffEnergyPrice>?               CustomTariffEnergyPriceSerializer                = null,
                              CustomJObjectSerializerDelegate<TariffTime>?                      CustomTariffTimeSerializer                       = null,
                              CustomJObjectSerializerDelegate<TariffTimePrice>?                 CustomTariffTimePriceSerializer                  = null,
                              CustomJObjectSerializerDelegate<TariffFixed>?                     CustomTariffFixedSerializer                      = null,
                              CustomJObjectSerializerDelegate<TariffFixedPrice>?                CustomTariffFixedPriceSerializer                 = null,
                              CustomJObjectSerializerDelegate<Signature>?                       CustomSignatureSerializer                        = null,
                              CustomJObjectSerializerDelegate<CustomData>?                      CustomCustomDataSerializer                       = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",       DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("transactionId",  TransactionId.Value),

                                 new JProperty("tariff",         Tariff.ToJSON(CustomTariffSerializer,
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
                               ? new JProperty("signatures",     new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",     CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomChangeTransactionTariffRequestSerializer is not null
                       ? CustomChangeTransactionTariffRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out ChangeTransactionTariffRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a ChangeTransactionTariff request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="ChangeTransactionTariffRequest">The ChangeTransactionTariff request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomChangeTransactionTariffRequestParser">A delegate to read custom ChangeTransactionTariff requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                                  CBOR,
                                           Request_Id                                                 RequestId,
                                           SourceRouting                                              Destination,
                                           NetworkPath                                                NetworkPath,
                                           [NotNullWhen(true)]  out ChangeTransactionTariffRequest?   ChangeTransactionTariffRequest,
                                           [NotNullWhen(false)] out String?                           ErrorResponse,
                                           DateTimeOffset?                                            RequestTimestamp                             = null,
                                           TimeSpan?                                                  RequestTimeout                               = null,
                                           EventTracking_Id?                                          EventTrackingId                              = null,
                                           CustomCBORParserDelegate<ChangeTransactionTariffRequest>?  CustomChangeTransactionTariffRequestParser   = null)
        {

            try
            {

                ChangeTransactionTariffRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a ChangeTransactionTariff request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryUInt64("transactionId",
                                               "transaction identification",
                                               out var TransactionIdNumber,
                                               out ErrorResponse))
                {
                    return false;
                }

                if (!Transaction_Id.TryParse((UInt64) TransactionIdNumber, out var TransactionId))
                {
                    ErrorResponse = $"Invalid transaction identification '{TransactionIdNumber}'!";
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


                ChangeTransactionTariffRequest = new ChangeTransactionTariffRequest(

                                                     Destination,
                                                     TransactionId,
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

                if (CustomChangeTransactionTariffRequestParser is not null)
                    ChangeTransactionTariffRequest = CustomChangeTransactionTariffRequestParser(CBOR,
                                                                                               ChangeTransactionTariffRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ChangeTransactionTariffRequest  = null;
                ErrorResponse                   = "The given CBOR representation of a ChangeTransactionTariff request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomChangeTransactionTariffRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this ChangeTransactionTariff request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomChangeTransactionTariffRequestSerializer">A delegate to serialize custom ChangeTransactionTariff requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<ChangeTransactionTariffRequest>? CustomChangeTransactionTariffRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("transactionId",             CBORValue.FromUInt64(TransactionId.Value)),
                           ("tariff",                    Tariff.ToCBOR()),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomChangeTransactionTariffRequestSerializer is not null
                       ? CustomChangeTransactionTariffRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        /// <summary>
        /// Compares two ChangeTransactionTariff requests for equality.
        /// </summary>
        /// <param name="ChangeTransactionTariffRequest1">A ChangeTransactionTariff request.</param>
        /// <param name="ChangeTransactionTariffRequest2">Another ChangeTransactionTariff request.</param>
        public static Boolean operator == (ChangeTransactionTariffRequest? ChangeTransactionTariffRequest1,
                                           ChangeTransactionTariffRequest? ChangeTransactionTariffRequest2)

            => ReferenceEquals(ChangeTransactionTariffRequest1, ChangeTransactionTariffRequest2) ||
               (ChangeTransactionTariffRequest1 is not null && ChangeTransactionTariffRequest2 is not null && ChangeTransactionTariffRequest1.Equals(ChangeTransactionTariffRequest2));

        /// <summary>
        /// Compares two ChangeTransactionTariff requests for inequality.
        /// </summary>
        /// <param name="ChangeTransactionTariffRequest1">A ChangeTransactionTariff request.</param>
        /// <param name="ChangeTransactionTariffRequest2">Another ChangeTransactionTariff request.</param>
        public static Boolean operator != (ChangeTransactionTariffRequest? ChangeTransactionTariffRequest1,
                                           ChangeTransactionTariffRequest? ChangeTransactionTariffRequest2)

            => !(ChangeTransactionTariffRequest1 == ChangeTransactionTariffRequest2);

        #endregion

        #region IEquatable<ChangeTransactionTariffRequest> Members

        /// <summary>
        /// Compares two ChangeTransactionTariff requests for equality.
        /// </summary>
        /// <param name="Object">A ChangeTransactionTariff request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is ChangeTransactionTariffRequest request &&
                   Equals(request);

        /// <summary>
        /// Compares two ChangeTransactionTariff requests for equality.
        /// </summary>
        /// <param name="ChangeTransactionTariffRequest">A ChangeTransactionTariff request to compare with.</param>
        public override Boolean Equals(ChangeTransactionTariffRequest? ChangeTransactionTariffRequest)

            => ChangeTransactionTariffRequest is not null &&

               TransactionId.Equals(ChangeTransactionTariffRequest.TransactionId) &&
               Tariff.       Equals(ChangeTransactionTariffRequest.Tariff)        &&

               base.GenericEquals(ChangeTransactionTariffRequest);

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

            => $"Change tariff '{Tariff.Id}' for transaction '{TransactionId}'";

        #endregion

    }

}
