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
    /// A TariffEnergy tariff element.
    /// </summary>
    public class TariffEnergy : ACustomData,
                                ICBORSerializable<TariffEnergy>,
                                IEquatable<TariffEnergy>
    {

        #region Properties

        /// <summary>
        /// The enumeration of tariff prices and conditions.
        /// </summary>
        [Mandatory]
        public IEnumerable<TariffEnergyPrice>  Prices      { get;  }

        /// <summary>
        /// The optional enumeration of applicable tax percentages for this tariff dimension.
        /// If omitted, no tax is applicable.
        /// Not providing a tax is different from 0% tax, which would be a value of 0.0 here.
        /// </summary>
        [Optional]
        public IEnumerable<TaxRate>            TaxRates    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new TariffEnergy tariff element.
        /// </summary>
        /// <param name="Prices">An enumeration of tariff prices and conditions.</param>
        /// <param name="TaxRates">An optional enumeration of applicable tax percentages for this tariff dimension.</param>
        public TariffEnergy(IEnumerable<TariffEnergyPrice>  Prices,
                            IEnumerable<TaxRate>?           TaxRates   = null,
                            CustomData?                     CustomData = null)

            : base(CustomData)

        {

            if (!Prices.Any())
                throw new ArgumentNullException(nameof(Prices), "The given enumeration of prices must not be empty!");

            // The same price twice is no mistake, and a signature is about all of them.
            this.Prices    = [.. Prices];
            this.TaxRates  = [.. TaxRates ?? []];

            unchecked
            {

                hashCode = this.Prices.  CalcHashCode() * 3 ^
                           this.TaxRates.CalcHashCode() ^
                           base.GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "description": "Price elements and tax for energy",
        //     "javaType": "TariffEnergy",
        //     "type": "object",
        //     "additionalProperties": false,
        //     "properties": {
        //         "prices": {
        //             "type": "array",
        //             "additionalItems": false,
        //             "items": {
        //                 "$ref": "#/definitions/TariffEnergyPriceType"
        //             },
        //             "minItems": 1
        //         },
        //         "taxRates": {
        //             "type": "array",
        //             "additionalItems": false,
        //             "items": {
        //                 "$ref": "#/definitions/TaxRateType"
        //             },
        //             "minItems": 1,
        //             "maxItems": 5
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "prices"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, CustomTariffEnergyParser = null)

        /// <summary>
        /// Parse the given JSON representation of a TariffEnergy tariff element.
        /// </summary>
        /// <param name="JSON">The JSON to parse.</param>
        /// <param name="CustomTariffEnergyParser">An optional delegate to parse custom TariffEnergy tariff element JSON objects.</param>
        public static TariffEnergy Parse(JObject                                     JSON,
                                         CustomJObjectParserDelegate<TariffEnergy>?  CustomTariffEnergyParser   = null)
        {

            if (TryParse(JSON,
                         out var tariffEnergy,
                         out var errorResponse,
                         CustomTariffEnergyParser))
            {
                return tariffEnergy;
            }

            throw new ArgumentException("The given JSON representation of a TariffEnergy tariff element is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, out TariffEnergy, out ErrorResponse, CustomTariffEnergyParser = null)

        // Note: The following is needed to satisfy pattern matching delegates! Do not refactor it!

        /// <summary>
        /// Try to parse the given JSON representation of a tariff element.
        /// </summary>
        /// <param name="JSON">The JSON to parse.</param>
        /// <param name="TariffEnergy">The parsed tariff element.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                                 JSON,
                                       [NotNullWhen(true)]  out TariffEnergy?  TariffEnergy,
                                       [NotNullWhen(false)] out String?        ErrorResponse)

            => TryParse(JSON,
                        out TariffEnergy,
                        out ErrorResponse,
                        null);


        /// <summary>
        /// Try to parse the given JSON representation of a tariff element.
        /// </summary>
        /// <param name="JSON">The JSON to parse.</param>
        /// <param name="TariffEnergy">The parsed tariff element.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomTariffEnergyParser">An optional delegate to parse custom tariff element JSON objects.</param>
        public static Boolean TryParse(JObject                                     JSON,
                                       [NotNullWhen(true)]  out TariffEnergy?      TariffEnergy,
                                       [NotNullWhen(false)] out String?            ErrorResponse,
                                       CustomJObjectParserDelegate<TariffEnergy>?  CustomTariffEnergyParser   = null)
        {

            try
            {

                TariffEnergy = default;

                if (JSON?.HasValues != true)
                {
                    ErrorResponse = "The given JSON object must not be null or empty!";
                    return false;
                }

                #region Parse Prices      [mandatory]

                if (!JSON.ParseMandatoryJSON("prices",
                                             "energy prices",
                                             TariffEnergyPrice.TryParse,
                                             out IEnumerable<TariffEnergyPrice> Prices,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Parse TaxRates    [optional]

                if (JSON.ParseOptionalJSON("taxRates",
                                           "tax rates",
                                           TaxRate.TryParse,
                                           out IEnumerable<TaxRate> TaxRates,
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


                TariffEnergy = new TariffEnergy(
                                   Prices,
                                   TaxRates,
                                   CustomData
                               );


                if (CustomTariffEnergyParser is not null)
                    TariffEnergy = CustomTariffEnergyParser(JSON,
                                                            TariffEnergy);

                return true;

            }
            catch (Exception e)
            {
                TariffEnergy   = default;
                ErrorResponse  = "The given JSON representation of a TariffEnergy tariff element is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomTariffEnergySerializer = null, CustomPriceComponentSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomTariffEnergySerializer">A delegate to serialize custom TariffEnergy JSON objects.</param>
        /// <param name="CustomTariffEnergyPriceSerializer">A delegate to serialize custom TariffEnergyPrice JSON objects.</param>
        /// <param name="CustomTariffConditionsSerializer">A delegate to serialize custom TariffConditions JSON objects.</param>
        /// <param name="CustomTaxRateSerializer">A delegate to serialize custom TaxRate JSON objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<TariffEnergy>?       CustomTariffEnergySerializer        = null,
                              CustomJObjectSerializerDelegate<TariffEnergyPrice>?  CustomTariffEnergyPriceSerializer   = null,
                              CustomJObjectSerializerDelegate<TariffConditions>?   CustomTariffConditionsSerializer    = null,
                              CustomJObjectSerializerDelegate<TaxRate>?            CustomTaxRateSerializer             = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("prices",   new JArray(Prices.  Select(tariffEnergyPrice => tariffEnergyPrice.ToJSON(CustomTariffEnergyPriceSerializer,
                                                                                                                                    CustomTariffConditionsSerializer)))),

                           TaxRates.Any()
                               ? new JProperty("taxRates",  new JArray(TaxRates.Select(taxRate           => taxRate.          ToJSON(CustomTaxRateSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON())
                               : null

                       );

            return CustomTariffEnergySerializer is not null
                       ? CustomTariffEnergySerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, out TariffEnergy, out ErrorResponse, CustomTariffEnergyParser = null)

        /// <summary>
        /// Try to read the given CBOR representation of a tariff energy.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="TariffEnergy">The tariff energy.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                  CBOR,
                                       [NotNullWhen(true)]  out TariffEnergy?  TariffEnergy,
                                       [NotNullWhen(false)] out String?           ErrorResponse)

            => TryParseCBOR(CBOR,
                            out TariffEnergy,
                            out ErrorResponse,
                            null);


        /// <summary>
        /// Try to read the given CBOR representation of a tariff energy.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="TariffEnergy">The tariff energy.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomTariffEnergyParser">An optional delegate to read custom tariff energys.</param>
        public static Boolean TryParseCBOR(CBORValue                                   CBOR,
                                       [NotNullWhen(true)]  out TariffEnergy?           TariffEnergy,
                                       [NotNullWhen(false)] out String?            ErrorResponse,
                                       CustomCBORParserDelegate<TariffEnergy>?  CustomTariffEnergyParser)
        {

            try
            {

                TariffEnergy = default;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a tariff energy is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryList<TariffEnergyPrice>("prices",
                                                     "prices",
                                                     OCPPv2_1.TariffEnergyPrice.TryParseCBOR,
                                                     out var Prices,
                                                     out ErrorResponse))
                {
                    return false;
                }

                CBOR.ParseOptionalList<TaxRate>("taxRates",
                                               "tax rates",
                                               OCPPv2_1.TaxRate.TryParseCBOR,
                                               out var TaxRates,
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

                TariffEnergy = new TariffEnergy(
                                Prices,
                                TaxRates,
                                CustomData
                            );

                if (CustomTariffEnergyParser is not null)
                    TariffEnergy = CustomTariffEnergyParser(CBOR,
                                              TariffEnergy);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                TariffEnergy  = default;
                ErrorResponse  = "The given CBOR representation of a tariff energy is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region (static) ICBORSerializable<TariffEnergy>.TryParse(CBOR, out TariffEnergy, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of a tariff energy - see TryParseCBOR(),
        /// which is not called TryParse, so that a method group of TryParse stays the JSON one.
        /// </summary>
        static Boolean ICBORSerializable<TariffEnergy>.TryParse(CBORValue                         CBOR,
                                                              out TariffEnergy                  Value,
                                                              [NotNullWhen(false)] out String?  ErrorResponse)
        {
            var result = TryParseCBOR(CBOR, out var value, out ErrorResponse);
            Value = value!;
            return result;
        }

        #endregion

        #region ToCBOR(CustomTariffEnergySerializer = null)

        /// <summary>
        /// Return the CBOR representation of this tariff energy: the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomTariffEnergySerializer">A delegate to serialize custom tariff energys.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<TariffEnergy>? CustomTariffEnergySerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("prices",                  CBORValue.FromArray(Prices.Select(price => price.ToCBOR()))),
                           ("taxRates",                OCPPCBORExtensions.Array(TaxRates, taxRate => taxRate.ToCBOR())),
                           ("customData",              CustomData?.ToCBOR())
                       );

            return CustomTariffEnergySerializer is not null
                       ? CustomTariffEnergySerializer(this, cbor)
                       : cbor;

        }

        #endregion

        #region Clone()

        /// <summary>
        /// Clone this TariffEnergy tariff element.
        /// </summary>
        public TariffEnergy Clone()

            => new (
                   Prices.  Select(tariffEnergyPrice => tariffEnergyPrice.Clone()),
                   TaxRates.Select(taxRate           => taxRate.          Clone()),
                   CustomData
               );

        #endregion


        #region Operator overloading

        #region Operator == (TariffEnergy1, TariffEnergy2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="TariffEnergy1">A TariffEnergy tariff element.</param>
        /// <param name="TariffEnergy2">Another TariffEnergy tariff element.</param>
        /// <returns>true|false</returns>
        public static Boolean operator == (TariffEnergy? TariffEnergy1,
                                           TariffEnergy? TariffEnergy2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(TariffEnergy1, TariffEnergy2))
                return true;

            // If one is null, but not both, return false.
            if (TariffEnergy1 is null || TariffEnergy2 is null)
                return false;

            return TariffEnergy1.Equals(TariffEnergy2);

        }

        #endregion

        #region Operator != (TariffEnergy1, TariffEnergy2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="TariffEnergy1">A TariffEnergy tariff element.</param>
        /// <param name="TariffEnergy2">Another TariffEnergy tariff element.</param>
        /// <returns>true|false</returns>
        public static Boolean operator != (TariffEnergy? TariffEnergy1,
                                           TariffEnergy? TariffEnergy2)

            => !(TariffEnergy1 == TariffEnergy2);

        #endregion

        #endregion

        #region IEquatable<TariffEnergy> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two TariffEnergy tariff elements for equality.
        /// </summary>
        /// <param name="Object">A TariffEnergy tariff element to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is TariffEnergy tariffEnergy &&
                   Equals(tariffEnergy);

        #endregion

        #region Equals(TariffEnergy)

        /// <summary>
        /// Compares two TariffEnergy tariff elements for equality.
        /// </summary>
        /// <param name="TariffEnergy">A TariffEnergy tariff element to compare with.</param>
        public Boolean Equals(TariffEnergy? TariffEnergy)

            => TariffEnergy is not null &&

               Prices.  Count().Equals(TariffEnergy.Prices.  Count()) &&
               TaxRates.Count().Equals(TariffEnergy.TaxRates.Count()) &&

               Prices.  All(tariffEnergyPrice => TariffEnergy.Prices.  Contains(tariffEnergyPrice)) &&
               TaxRates.All(taxRate           => TariffEnergy.TaxRates.Contains(taxRate)) &&

               base.Equals(TariffEnergy);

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

            => $"{Prices.Count()} prices, {TaxRates.Count()} tax rates";

        #endregion

    }

}
