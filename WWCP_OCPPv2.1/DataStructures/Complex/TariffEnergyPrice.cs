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

using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// The prices within a TariffEnergy tariff element.
    /// </summary>
    public class TariffEnergyPrice : ACustomData,
                                  ICBORSerializable<TariffEnergyPrice>
    {

        #region Properties

        /// <summary>
        /// The price per kWh (excl. tax) for this tariff element.
        /// </summary>
        [Mandatory]
        public Decimal            PriceKWh      { get; }

        /// <summary>
        /// The optional step size.
        /// When absent, the exact amount is billed.
        /// When present, this type is billed in blocks of stepSize of the base unit: Wh.
        /// Amounts are rounded up to a multiple of stepSize.
        /// </summary>
        /// <example>
        /// When the step_size is 1000, then energy will be billed in blocks of 1 kWh.
        /// So if 1005 Wh was charged 2 kWh (2 blocks of step_size) will be billed.
        /// </example>
        [Optional]
        public WattHour?          StepSize      { get; }

        /// <summary>
        /// Optional tariff conditions.
        /// </summary>
        [Optional]
        public TariffConditions?  Conditions    { get;  }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create new prices for an energy tariff element.
        /// </summary>
        /// <param name="PriceKWh">A price per kWh (excl. tax) for this TariffEnergyPrice.</param>
        /// <param name="StepSize">An optional Wh step size.</param>
        /// <param name="Conditions">Optional tariff conditions.</param>
        public TariffEnergyPrice(Decimal            PriceKWh,
                                 WattHour?          StepSize     = null,
                                 TariffConditions?  Conditions   = null,
                                 CustomData?        CustomData   = null)

            : base(CustomData)

        {

            this.PriceKWh    = PriceKWh;
            this.StepSize    = StepSize;
            this.Conditions  = Conditions;

            unchecked
            {

                hashCode = this.PriceKWh.   GetHashCode()       * 5 ^
                          (this.StepSize?.  GetHashCode() ?? 0) * 3 ^
                          (this.Conditions?.GetHashCode() ?? 0) ^
                          base.GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "description": "Tariff with optional conditions for an energy price.",
        //     "javaType": "TariffEnergyPrice",
        //     "type": "object",
        //     "additionalProperties": false,
        //     "properties": {
        //         "priceKwh": {
        //             "description": "Price per kWh (excl. tax) for this element.",
        //             "type": "number"
        //         },
        //         "conditions": {
        //             "$ref": "#/definitions/TariffConditionsType"
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "priceKwh"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, CustomTariffEnergyPricesParser = null)

        /// <summary>
        /// Parse the given JSON representation of a TariffEnergyPrice.
        /// </summary>
        /// <param name="JSON">The JSON to parse.</param>
        /// <param name="CustomTariffEnergyPriceParser">An optional delegate to parse custom TariffEnergyPrice JSON objects.</param>
        /// <param name="CustomTariffConditionsParser">An optional delegate to parse custom TariffConditions JSON objects.</param>
        public static TariffEnergyPrice Parse(JObject                                          JSON,
                                              CustomJObjectParserDelegate<TariffEnergyPrice>?  CustomTariffEnergyPriceParser   = null,
                                              CustomJObjectParserDelegate<TariffConditions>?   CustomTariffConditionsParser    = null)
        {

            if (TryParse(JSON,
                         out var tariffEnergyPrice,
                         out var errorResponse,
                         CustomTariffEnergyPriceParser,
                         CustomTariffConditionsParser))
            {
                return tariffEnergyPrice;
            }

            throw new ArgumentException("The given JSON representation of a TariffEnergyPrice is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, out TariffEnergyPrices, out ErrorResponse, CustomTariffEnergyPricesParser = null)

        // Note: The following is needed to satisfy pattern matching delegates! Do not refactor it!

        /// <summary>
        /// Try to parse the given JSON representation of a TariffEnergyPrice.
        /// </summary>
        /// <param name="JSON">The JSON to parse.</param>
        /// <param name="TariffEnergyPrice">The parsed TariffEnergyPrice.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                                      JSON,
                                       [NotNullWhen(true)]  out TariffEnergyPrice?  TariffEnergyPrice,
                                       [NotNullWhen(false)] out String?             ErrorResponse)

            => TryParse(JSON,
                        out TariffEnergyPrice,
                        out ErrorResponse,
                        null);


        /// <summary>
        /// Try to parse the given JSON representation of a TariffEnergyPrice.
        /// </summary>
        /// <param name="JSON">The JSON to parse.</param>
        /// <param name="TariffEnergyPrice">The parsed TariffEnergyPrice.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomTariffEnergyPriceParser">An optional delegate to parse custom TariffEnergyPrice JSON objects.</param>
        /// <param name="CustomTariffConditionsParser">An optional delegate to parse custom TariffConditions JSON objects.</param>
        public static Boolean TryParse(JObject                                          JSON,
                                       [NotNullWhen(true)]  out TariffEnergyPrice?      TariffEnergyPrice,
                                       [NotNullWhen(false)] out String?                 ErrorResponse,
                                       CustomJObjectParserDelegate<TariffEnergyPrice>?  CustomTariffEnergyPriceParser   = null,
                                       CustomJObjectParserDelegate<TariffConditions>?   CustomTariffConditionsParser    = null)
        {

            try
            {

                TariffEnergyPrice = default;

                if (JSON?.HasValues != true)
                {
                    ErrorResponse = "The given JSON object must not be null or empty!";
                    return false;
                }

                #region Parse PriceKWh      [mandatory]

                if (!JSON.ParseMandatory("priceKwh",
                                         "price per KWh",
                                         out Decimal PriceKWh,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Parse StepSize      [optional]

                JSON.ParseOptional("stepSize",
                                   "price components",
                                   WattHour.TryParse,
                                   out WattHour? StepSize,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                #endregion

                #region Parse Conditions    [optional]

                if (JSON.ParseOptionalJSONMayBeNull("conditions",
                                                    "tariff conditions",
                                                    TariffConditions.TryParse,
                                                    out TariffConditions? Conditions,
                                                    out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                #region Parse CustomData    [optional]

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


                TariffEnergyPrice = new TariffEnergyPrice(
                                        PriceKWh,
                                        StepSize,
                                        Conditions,
                                        CustomData
                                    );


                if (CustomTariffEnergyPriceParser is not null)
                    TariffEnergyPrice = CustomTariffEnergyPriceParser(JSON,
                                                                      TariffEnergyPrice);

                return true;

            }
            catch (Exception e)
            {
                TariffEnergyPrice  = default;
                ErrorResponse      = "The given JSON representation of a TariffEnergyPrice is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomTariffEnergyPriceSerializer = null, CustomTariffConditionsSerializer = null)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomTariffEnergyPriceSerializer">A delegate to serialize custom tariff element JSON objects.</param>
        /// <param name="CustomTariffConditionsSerializer">A delegate to serialize custom tariff restrictions JSON objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<TariffEnergyPrice>?  CustomTariffEnergyPriceSerializer   = null,
                              CustomJObjectSerializerDelegate<TariffConditions>?   CustomTariffConditionsSerializer    = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("priceKwh",     PriceKWh),

                           // No "stepSize": OCPP 2.1 Edition 2 has none, and a peer
                           // that validates against its schema refuses the object.
                           // It is still read, from those that send one.

                           Conditions is not null
                               ? new JProperty("conditions",   Conditions.ToJSON(CustomTariffConditionsSerializer))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON())
                               : null

                       );

            return CustomTariffEnergyPriceSerializer is not null
                       ? CustomTariffEnergyPriceSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, out TariffEnergyPrice, out ErrorResponse, CustomTariffEnergyPriceParser = null)

        /// <summary>
        /// Try to read the given CBOR representation of a tariff energy price.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="TariffEnergyPrice">The tariff energy price.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                  CBOR,
                                       [NotNullWhen(true)]  out TariffEnergyPrice?  TariffEnergyPrice,
                                       [NotNullWhen(false)] out String?           ErrorResponse)

            => TryParseCBOR(CBOR,
                            out TariffEnergyPrice,
                            out ErrorResponse,
                            null);


        /// <summary>
        /// Try to read the given CBOR representation of a tariff energy price.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="TariffEnergyPrice">The tariff energy price.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomTariffEnergyPriceParser">An optional delegate to read custom tariff energy prices.</param>
        public static Boolean TryParseCBOR(CBORValue                                   CBOR,
                                       [NotNullWhen(true)]  out TariffEnergyPrice?           TariffEnergyPrice,
                                       [NotNullWhen(false)] out String?            ErrorResponse,
                                       CustomCBORParserDelegate<TariffEnergyPrice>?  CustomTariffEnergyPriceParser)
        {

            try
            {

                TariffEnergyPrice = default;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a tariff energy price is not a map!";
                    return false;
                }

                // "priceKwh" in JSON: the unit is in the value.
                if (!CBOR.ParseMandatory("price",
                                         "price per kWh",
                                         (CBORValue value, out Decimal amount, out String? errorResponse) =>
                                             OCPPCBORExtensions.TryParseRate(value, org.GraphDefined.Vanaheimr.MetrologicalCBOR.UnitOfMeasure.WattHour, 3, out amount, out errorResponse),
                                         out Decimal PriceKWh,
                                         out ErrorResponse))
                {
                    return false;
                }

                CBOR.ParseOptional("conditions",
                                   "conditions",
                                   OCPPv2_1.TariffConditions.TryParseCBOR,
                                   out TariffConditions? Conditions,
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

                TariffEnergyPrice = new TariffEnergyPrice(
                                        PriceKWh,
                                        null,
                                        Conditions,
                                        CustomData
                                    );

                if (CustomTariffEnergyPriceParser is not null)
                    TariffEnergyPrice = CustomTariffEnergyPriceParser(CBOR,
                                                   TariffEnergyPrice);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                TariffEnergyPrice  = default;
                ErrorResponse  = "The given CBOR representation of a tariff energy price is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region (static) ICBORSerializable<TariffEnergyPrice>.TryParse(CBOR, out TariffEnergyPrice, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of a tariff energy price - see TryParseCBOR(),
        /// which is not called TryParse, so that a method group of TryParse stays the JSON one.
        /// </summary>
        static Boolean ICBORSerializable<TariffEnergyPrice>.TryParse(CBORValue                         CBOR,
                                                                   out TariffEnergyPrice                  Value,
                                                                   [NotNullWhen(false)] out String?  ErrorResponse)
        {
            var result = TryParseCBOR(CBOR, out var value, out ErrorResponse);
            Value = value!;
            return result;
        }

        #endregion

        #region ToCBOR(CustomTariffEnergyPriceSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this tariff energy price: the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomTariffEnergyPriceSerializer">A delegate to serialize custom tariff energy prices.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<TariffEnergyPrice>? CustomTariffEnergyPriceSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("price",                   OCPPCBORExtensions.RateToCBOR(PriceKWh, org.GraphDefined.Vanaheimr.MetrologicalCBOR.UnitOfMeasure.WattHour, 3)),
                           ("conditions",              Conditions?.ToCBOR()),
                           ("customData",              CustomData?.ToCBOR())
                       );

            return CustomTariffEnergyPriceSerializer is not null
                       ? CustomTariffEnergyPriceSerializer(this, cbor)
                       : cbor;

        }

        #endregion

        #region Clone()

        /// <summary>
        /// Clone this TariffEnergyPrice.
        /// </summary>
        public TariffEnergyPrice Clone()

            => new (
                   PriceKWh,
                   StepSize,
                   Conditions?.Clone(),
                   CustomData
               );

        #endregion


        #region Operator overloading

        #region Operator == (TariffEnergyPrices1, TariffEnergyPrices2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="TariffEnergyPrices1">A TariffEnergyPrice.</param>
        /// <param name="TariffEnergyPrices2">Another TariffEnergyPrice.</param>
        /// <returns>true|false</returns>
        public static Boolean operator == (TariffEnergyPrice? TariffEnergyPrices1,
                                           TariffEnergyPrice? TariffEnergyPrices2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(TariffEnergyPrices1, TariffEnergyPrices2))
                return true;

            // If one is null, but not both, return false.
            if (TariffEnergyPrices1 is null || TariffEnergyPrices2 is null)
                return false;

            return TariffEnergyPrices1.Equals(TariffEnergyPrices2);

        }

        #endregion

        #region Operator != (TariffEnergyPrices1, TariffEnergyPrices2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="TariffEnergyPrices1">A TariffEnergyPrice.</param>
        /// <param name="TariffEnergyPrices2">Another TariffEnergyPrice.</param>
        /// <returns>true|false</returns>
        public static Boolean operator != (TariffEnergyPrice? TariffEnergyPrices1,
                                           TariffEnergyPrice? TariffEnergyPrices2)

            => !(TariffEnergyPrices1 == TariffEnergyPrices2);

        #endregion

        #endregion

        #region IEquatable<TariffEnergyPrices> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two TariffEnergyPrices for equality.
        /// </summary>
        /// <param name="Object">A TariffEnergyPrice to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is TariffEnergyPrice tariffEnergyPrice &&
                   Equals(tariffEnergyPrice);

        #endregion

        #region Equals(TariffEnergyPrices)

        /// <summary>
        /// Compares two TariffEnergyPrices for equality.
        /// </summary>
        /// <param name="TariffEnergyPrice">A TariffEnergyPrice to compare with.</param>
        public Boolean Equals(TariffEnergyPrice? TariffEnergyPrice)

            => TariffEnergyPrice is not null &&

               PriceKWh.Equals(TariffEnergyPrice.PriceKWh) &&

            ((!StepSize.HasValue      && !TariffEnergyPrice.StepSize.HasValue)      ||
              (StepSize.HasValue      &&  TariffEnergyPrice.StepSize.HasValue      && StepSize.Value.Equals(TariffEnergyPrice.StepSize.Value))) &&

             ((Conditions is     null &&  TariffEnergyPrice.Conditions is     null) ||
              (Conditions is not null &&  TariffEnergyPrice.Conditions is not null && Conditions.    Equals(TariffEnergyPrice.Conditions))) &&

               base.Equals(TariffEnergyPrice);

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

            => $"{PriceKWh} €/kWh{(StepSize is not null ? $", per {StepSize.Value} Wh" : "")}{(Conditions is not null ? $", with '{Conditions}'" : "")}!";

        #endregion

    }

}
