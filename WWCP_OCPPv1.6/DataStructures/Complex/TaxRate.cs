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

namespace cloud.charging.open.protocols.OCPPv1_6
{

    /// <summary>
    /// A tax rate.
    /// </summary>
    public readonly struct TaxRate : IEquatable<TaxRate>,
                                     ICBORSerializable<TaxRate>,
                                     IComparable<TaxRate>,
                                     IComparable
    {

        #region Properties

        /// <summary>
        /// Type of this tax, e.g. "VAT", "State", "Federal".
        /// </summary>
        [Mandatory]
        public TaxType     Type     { get; }

        /// <summary>
        /// The tax percentage.
        /// </summary>
        [Mandatory]
        public Percentage  Tax      { get; }

        /// <summary>
        /// The stack level.
        /// </summary>
        [Optional]
        public UInt32?      Stack         { get; }

        /// <summary>
        /// An optional custom data object allowing to store any kind of
        /// customer specific data.
        /// </summary>
        [Optional]
        public CustomData?  CustomData    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new TaxRate.
        /// </summary>
        /// <param name="Type">The type of this tax, e.g. "VAT", "State", "Federal".</param>
        /// <param name="Tax">The tax percentage.</param>
        /// <param name="Stack">The optional stack level for this type of tax.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        public TaxRate(TaxType      Type,
                       Percentage   Tax,
                       UInt32?      Stack        = null,
                       CustomData?  CustomData   = null)
        {

            this.Type        = Type;
            this.Tax         = Tax;
            this.Stack       = Stack;
            this.CustomData  = CustomData;

            unchecked
            {

                hashCode = this.Type.       GetHashCode()       * 7 ^
                           this.Tax.        GetHashCode()       * 5 ^
                          (this.Stack?.     GetHashCode() ?? 0) * 3 ^
                          (this.CustomData?.GetHashCode() ?? 0);

            }

        }

        #endregion


        #region Documentation

        // {
        //     "description": "Tax percentage",
        //     "javaType": "TaxRate",
        //     "type": "object",
        //     "additionalProperties": false,
        //     "properties": {
        //         "type": {
        //             "description": "Type of this tax, e.g.  \"Federal \",  \"State\", for information on receipt.",
        //             "type": "string",
        //             "maxLength": 20
        //         },
        //         "tax": {
        //             "description": "Tax percentage",
        //             "type": "number"
        //         },
        //         "stack": {
        //             "description": "Stack level for this type of tax. Default value, when absent, is 0.
        //                             _stack_ = 0: tax on net price;
        //                             _stack_ = 1: tax added on top of _stack_ 0;
        //                             _stack_ = 2: tax added on top of _stack_ 1, etc. ",
        //             "type": "integer",
        //             "minimum": 0.0
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "type",
        //         "tax"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, CustomTaxRateParser = null)

        /// <summary>
        /// Parse the given JSON representation of a TaxRate.
        /// </summary>
        /// <param name="JSON">The JSON to parse.</param>
        /// <param name="CustomTaxRateParser">An optional delegate to parse custom TaxRate JSON objects.</param>
        public static TaxRate Parse(JObject                                JSON,
                                    CustomJObjectParserDelegate<TaxRate>?  CustomTaxRateParser   = null)
        {

            if (TryParse(JSON,
                         out var taxRate,
                         out var errorResponse,
                         CustomTaxRateParser))
            {
                return taxRate;
            }

            throw new ArgumentException("The given JSON representation of a TaxRate is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, out TaxRate, out ErrorResponse, CustomTaxRateParser = null)

        // Note: The following is needed to satisfy pattern matching delegates! Do not refactor it!

        /// <summary>
        /// Try to parse the given JSON representation of a TaxRate.
        /// </summary>
        /// <param name="JSON">The JSON to parse.</param>
        /// <param name="TaxRate">The parsed connector.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                           JSON,
                                       [NotNullWhen(true)]  out TaxRate  TaxRate,
                                       [NotNullWhen(false)] out String?  ErrorResponse)

            => TryParse(JSON,
                        out TaxRate,
                        out ErrorResponse,
                        null);


        /// <summary>
        /// Try to parse the given JSON representation of a TaxRate.
        /// </summary>
        /// <param name="JSON">The JSON to parse.</param>
        /// <param name="TaxRate">The parsed connector.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomTaxRateParser">An optional delegate to parse custom TaxRate JSON objects.</param>
        public static Boolean TryParse(JObject                                JSON,
                                       [NotNullWhen(true)]  out TaxRate       TaxRate,
                                       [NotNullWhen(false)] out String?       ErrorResponse,
                                       CustomJObjectParserDelegate<TaxRate>?  CustomTaxRateParser)
        {

            try
            {

                TaxRate = default;

                if (JSON?.HasValues != true)
                {
                    ErrorResponse = "The given JSON object must not be null or empty!";
                    return false;
                }

                #region Parse Type     [mandatory]

                if (!JSON.ParseMandatory("type",
                                         "tax type",
                                         TaxType.TryParse,
                                         out TaxType Type,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Parse Tax      [mandatory]

                if (!JSON.ParseMandatory("tax",
                                         "tax percentage",
                                         Percentage.TryParse,
                                         out Percentage Tax,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Parse Stack    [optional]

                if (JSON.ParseOptional("stack",
                                       "stack level",
                                       out UInt32? Stack,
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


                TaxRate = new TaxRate(
                              Type,
                              Tax,
                              Stack,
                              CustomData
                          );


                if (CustomTaxRateParser is not null)
                    TaxRate = CustomTaxRateParser(JSON,
                                                  TaxRate);

                return true;

            }
            catch (Exception e)
            {
                TaxRate        = default;
                ErrorResponse  = "The given JSON representation of a TaxRate is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomTaxRateSerializer = null)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomTaxRateSerializer">A delegate to serialize custom TaxRate JSON objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<TaxRate>? CustomTaxRateSerializer = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("type",    Type. ToString()),
                                 new JProperty("tax",     Tax.  Value),

                           Stack.HasValue
                               ? new JProperty("stack",        Stack.Value)
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON())
                               : null

                       );

            return CustomTaxRateSerializer is not null
                       ? CustomTaxRateSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, out TaxRate, out ErrorResponse, CustomTaxRateParser = null)

        /// <summary>
        /// Try to read the given CBOR representation of a tax rate.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="TaxRate">The tax rate.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                  CBOR,
                                                             out TaxRate   TaxRate,
                                       [NotNullWhen(false)] out String?           ErrorResponse)

            => TryParseCBOR(CBOR,
                            out TaxRate,
                            out ErrorResponse,
                            null);


        /// <summary>
        /// Try to read the given CBOR representation of a tax rate.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="TaxRate">The tax rate.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomTaxRateParser">An optional delegate to read custom tax rates.</param>
        public static Boolean TryParseCBOR(CBORValue                                   CBOR,
                                                             out TaxRate            TaxRate,
                                       [NotNullWhen(false)] out String?            ErrorResponse,
                                       CustomCBORParserDelegate<TaxRate>?  CustomTaxRateParser)
        {

            try
            {

                TaxRate = default;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a tax rate is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("type",
                                             "tax type",
                                             out var TypeText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!TaxType.TryParse(TypeText, out var Type))
                {
                    ErrorResponse = $"Invalid tax type '{TypeText}'!";
                    return false;
                }

                if (!CBOR.ParseMandatoryValue("tax",
                                              "tax",
                                              OCPPCBORExtensions.TryParsePercentage,
                                              out Percentage Tax,
                                              out ErrorResponse))
                {
                    return false;
                }

                UInt32? Stack = null;

                if (CBOR.ParseOptionalUInt64("stack",
                                             "stack",
                                             out var StackNumber,
                                             out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;


                    if (StackNumber is not UInt64 StackValue || StackValue > UInt32.MaxValue)
                    {
                        ErrorResponse = $"Invalid stack '{StackNumber}'!";
                        return false;
                    }

                    Stack = (UInt32) StackValue;

                }

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("customData",
                                   "custom data",
                                   OCPPCBORExtensions.TryParseCustomData,
                                   out CustomData? CustomData,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                TaxRate = new TaxRate(
                              Type,
                              Tax,
                              Stack,
                              CustomData
                          );

                if (CustomTaxRateParser is not null)
                    TaxRate = CustomTaxRateParser(CBOR,
                                         TaxRate);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                TaxRate  = default;
                ErrorResponse  = "The given CBOR representation of a tax rate is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region (static) ICBORSerializable<TaxRate>.TryParse(CBOR, out TaxRate, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of a tax rate - see TryParseCBOR(),
        /// which is not called TryParse, so that a method group of TryParse stays the JSON one.
        /// </summary>
        static Boolean ICBORSerializable<TaxRate>.TryParse(CBORValue                         CBOR,
                                                         out TaxRate                  Value,
                                                         [NotNullWhen(false)] out String?  ErrorResponse)
        {
            var result = TryParseCBOR(CBOR, out var value, out ErrorResponse);
            Value = value;
            return result;
        }

        #endregion

        #region ToCBOR(CustomTaxRateSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this tax rate: the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomTaxRateSerializer">A delegate to serialize custom tax rates.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<TaxRate>? CustomTaxRateSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("type",                    CBORValue.FromText(Type.ToString())),
                           ("tax",                     Tax.ToCBOR()),
                           ("stack",                   OCPPCBORExtensions.UInt(Stack)),
                           ("customData",              CustomData?.ToCBOR())
                       );

            return CustomTaxRateSerializer is not null
                       ? CustomTaxRateSerializer(this, cbor)
                       : cbor;

        }

        #endregion

        #region Clone()

        /// <summary>
        /// Clone this tax rate.
        /// </summary>
        public TaxRate Clone()

            => new (
                   Type.Clone(),
                   Tax,
                   Stack,
                   CustomData
               );

        #endregion


        #region Static definitions

        #region (static) VAT     (Percentage)

        /// <summary>
        /// Valued Added Tax.
        /// </summary>
        /// <param name="Percentage">The tax percentage.</param>
        public static TaxRate VAT(Percentage Percentage)

            => new (
                   Type:  TaxType.VAT,
                   Tax:   Percentage
               );


        /// <summary>
        /// Valued Added Tax.
        /// </summary>
        /// <param name="Percentage">The tax percentage.</param>
        public static TaxRate VAT(Decimal Percentage)

            => new (
                   Type:  TaxType.VAT,
                   Tax:   org.GraphDefined.Vanaheimr.Illias.Percentage.Parse(Percentage)
               );

        #endregion

        #region (static) State   (Percentage)

        /// <summary>
        /// A state tax.
        /// </summary>
        /// <param name="Percentage">The tax percentage.</param>
        public static TaxRate State(Percentage Percentage)

            => new (
                   Type:  TaxType.State,
                   Tax:   Percentage
               );

        #endregion

        #region (static) Federal (Percentage)

        /// <summary>
        /// A federal tax.
        /// </summary>
        /// <param name="Percentage">The tax percentage.</param>
        public static TaxRate Federal(Percentage Percentage)

            => new (
                   Type:  TaxType.Federal,
                   Tax:   Percentage
               );

        #endregion

        #endregion


        #region Operator overloading

        #region Operator == (TaxRate1, TaxRate2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="TaxRate1">A TaxRate.</param>
        /// <param name="TaxRate2">Another TaxRate.</param>
        /// <returns>true|false</returns>
        public static Boolean operator == (TaxRate TaxRate1,
                                           TaxRate TaxRate2)

            => TaxRate1.Equals(TaxRate2);

        #endregion

        #region Operator != (TaxRate1, TaxRate2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="TaxRate1">A TaxRate.</param>
        /// <param name="TaxRate2">Another TaxRate.</param>
        /// <returns>true|false</returns>
        public static Boolean operator != (TaxRate TaxRate1,
                                           TaxRate TaxRate2)

            => !(TaxRate1 == TaxRate2);

        #endregion

        #region Operator <  (TaxRate1, TaxRate2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="TaxRate1">A TaxRate.</param>
        /// <param name="TaxRate2">Another TaxRate.</param>
        /// <returns>true|false</returns>
        public static Boolean operator < (TaxRate TaxRate1,
                                          TaxRate TaxRate2)

            => TaxRate1.CompareTo(TaxRate2) < 0;

        #endregion

        #region Operator <= (TaxRate1, TaxRate2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="TaxRate1">A TaxRate.</param>
        /// <param name="TaxRate2">Another TaxRate.</param>
        /// <returns>true|false</returns>
        public static Boolean operator <= (TaxRate TaxRate1,
                                           TaxRate TaxRate2)

            => !(TaxRate1 > TaxRate2);

        #endregion

        #region Operator >  (TaxRate1, TaxRate2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="TaxRate1">A TaxRate.</param>
        /// <param name="TaxRate2">Another TaxRate.</param>
        /// <returns>true|false</returns>
        public static Boolean operator > (TaxRate TaxRate1,
                                          TaxRate TaxRate2)

            => TaxRate1.CompareTo(TaxRate2) > 0;

        #endregion

        #region Operator >= (TaxRate1, TaxRate2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="TaxRate1">A TaxRate.</param>
        /// <param name="TaxRate2">Another TaxRate.</param>
        /// <returns>true|false</returns>
        public static Boolean operator >= (TaxRate TaxRate1,
                                           TaxRate TaxRate2)

            => !(TaxRate1 < TaxRate2);

        #endregion

        #endregion

        #region IComparable<TaxRate> Members

        #region CompareTo(Object)

        /// <summary>
        /// Compares two TaxRates.
        /// </summary>
        /// <param name="Object">A TaxRate to compare with.</param>
        public Int32 CompareTo(Object? Object)

            => Object is TaxRate taxRate
                   ? CompareTo(taxRate)
                   : throw new ArgumentException("The given object is not a TaxRate!",
                                                 nameof(Object));

        #endregion

        #region CompareTo(TaxRate)

        /// <summary>
        /// Compares two TaxRates.
        /// </summary>
        /// <param name="TaxRate">A TaxRate to compare with.</param>
        public Int32 CompareTo(TaxRate TaxRate)
        {

            var c = Type.   CompareTo(TaxRate.Type);

            if (c == 0)
                c = Tax.    CompareTo(TaxRate.Tax);

            if (c == 0 && Stack.HasValue && TaxRate.Stack.HasValue)
                Stack.Value.CompareTo(TaxRate.Stack.Value);

            return c;

        }

        #endregion

        #endregion

        #region IEquatable<TaxRate> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two TaxRates for equality.
        /// </summary>
        /// <param name="Object">A TaxRate to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is TaxRate taxRate &&
                   Equals(taxRate);

        #endregion

        #region Equals(TaxRate)

        /// <summary>
        /// Compares two TaxRates for equality.
        /// </summary>
        /// <param name="TaxRate">A TaxRate to compare with.</param>
        public Boolean Equals(TaxRate TaxRate)

            => Type. Equals(TaxRate.Type) &&
               Tax.  Equals(TaxRate.Tax)  &&

            ((!Stack.HasValue && !TaxRate.Stack.HasValue) ||
              (Stack.HasValue &&  TaxRate.Stack.HasValue && Stack.Value == TaxRate.Stack.Value)) &&

            ((CustomData is null && TaxRate.CustomData is null) ||
             (CustomData is not null && CustomData.Equals(TaxRate.CustomData)));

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

                   $"{Tax}% {Type}",

                   Stack.HasValue
                       ? $", stack: {Stack.Value}"
                       : ""

               );

        #endregion

    }

}
