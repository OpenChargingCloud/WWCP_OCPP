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
    /// A charging limit.
    /// </summary>
    public class ChargingLimit : ACustomData,
                                 ICBORSerializable<ChargingLimit>,
                                 IEquatable<ChargingLimit>
    {

        #region Properties

        /// <summary>
        /// The source of the charging limit.
        /// </summary>
        [Mandatory]
        public ChargingLimitSource  ChargingLimitSource    { get; }

        /// <summary>
        /// Optional indication whether the charging limit is critical for the grid.
        /// </summary>
        [Optional]
        public Boolean?             IsGridCritical         { get; }

        /// <summary>
        /// Optional indication whether the reported limit concerns local generation
        /// that is provides extra capacity, instead of a limitation.
        /// </summary>
        [Optional]
        public Boolean?             IsLocalGeneration      { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new charging limit.
        /// </summary>
        /// <param name="ChargingLimitSource">The source of the charging limit.</param>
        /// <param name="IsGridCritical">Optional indication whether the charging limit is critical for the grid.</param>
        /// <param name="IsLocalGeneration">Optional indication whether the reported limit concerns local generation that is provides extra capacity, instead of a limitation.</param>
        public ChargingLimit(ChargingLimitSource  ChargingLimitSource,
                             Boolean?             IsGridCritical      = null,
                             Boolean?             IsLocalGeneration   = null,
                             CustomData?          CustomData          = null)

            : base(CustomData)

        {

            this.ChargingLimitSource  = ChargingLimitSource;
            this.IsGridCritical       = IsGridCritical;
            this.IsLocalGeneration    = IsLocalGeneration;

        }

        #endregion


        #region Documentation

        // {
        //     "javaType": "ChargingLimit",
        //     "type": "object",
        //     "additionalProperties": false,
        //     "properties": {
        //         "chargingLimitSource": {
        //             "description": "Represents the source of the charging limit.
        //                             Values defined in appendix as ChargingLimitSourceEnumStringType.",
        //             "type": "string",
        //             "maxLength": 20
        //         },
        //         "isLocalGeneration": {
        //             "description": "True when the reported limit concerns local generation that is
        //                             providing extra capacity, instead of a limitation.",
        //             "type": "boolean"
        //         },
        //         "isGridCritical": {
        //             "description": "Indicates whether the charging limit is critical for the grid.",
        //             "type": "boolean"
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "chargingLimitSource"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, CustomChargingLimitParser = null)

        /// <summary>
        /// Parse the given JSON representation of a charging limit.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="CustomChargingLimitParser">A delegate to parse custom charging limit JSON objects.</param>
        public static ChargingLimit Parse(JObject                                      JSON,
                                          CustomJObjectParserDelegate<ChargingLimit>?  CustomChargingLimitParser   = null)
        {

            if (TryParse(JSON,
                         out var chargingLimit,
                         out var errorResponse,
                         CustomChargingLimitParser))
            {
                return chargingLimit;
            }

            throw new ArgumentException("The given JSON representation of a charging limit is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, out ChargingLimit, out ErrorResponse, CustomChargingLimitParser = null)

        // Note: The following is needed to satisfy pattern matching delegates! Do not refactor it!

        /// <summary>
        /// Try to parse the given JSON representation of a charging limit.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="ChargingLimit">The parsed connector type.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                                  JSON,
                                       [NotNullWhen(true)]  out ChargingLimit?  ChargingLimit,
                                       [NotNullWhen(false)] out String?         ErrorResponse)

            => TryParse(JSON,
                        out ChargingLimit,
                        out ErrorResponse,
                        null);


        /// <summary>
        /// Try to parse the given JSON representation of a charging limit.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="ChargingLimit">The parsed connector type.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomChargingLimitParser">A delegate to parse custom charging limit JSON objects.</param>
        public static Boolean TryParse(JObject                                      JSON,
                                       [NotNullWhen(true)]  out ChargingLimit?      ChargingLimit,
                                       [NotNullWhen(false)] out String?             ErrorResponse,
                                       CustomJObjectParserDelegate<ChargingLimit>?  CustomChargingLimitParser)
        {

            try
            {

                ChargingLimit = default;

                #region ChargingLimitSource    [mandatory]

                if (!JSON.ParseMandatory("chargingLimitSource",
                                         "charging limit source",
                                         OCPPv2_1.ChargingLimitSource.TryParse,
                                         out ChargingLimitSource ChargingLimitSource,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region IsGridCritical         [optional]

                if (JSON.ParseOptional("isGridCritical",
                                       "is grid critical",
                                       out Boolean? IsGridCritical,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                       return false;
                }

                #endregion

                #region IsLocalGeneration      [optional]

                if (JSON.ParseOptional("isLocalGeneration",
                                       "is local generation",
                                       out Boolean? IsLocalGeneration,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region CustomData             [optional]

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


                ChargingLimit = new ChargingLimit(
                                    ChargingLimitSource,
                                    IsGridCritical,
                                    IsLocalGeneration,
                                    CustomData
                                );

                if (CustomChargingLimitParser is not null)
                    ChargingLimit = CustomChargingLimitParser(JSON,
                                                              ChargingLimit);

                return true;

            }
            catch (Exception e)
            {
                ChargingLimit  = default;
                ErrorResponse  = "The given JSON representation of a charging limit is invalid: " + e.Message;
                return false;

            }

        }

        #endregion

        #region ToJSON(CustomChargingLimitSerializer = null, CustomCustomDataSerializer = null)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomChargingLimitSerializer">A delegate to serialize custom charging limits.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<ChargingLimit>?  CustomChargingLimitSerializer   = null,
                              CustomJObjectSerializerDelegate<CustomData>?     CustomCustomDataSerializer      = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("chargingLimitSource",   ChargingLimitSource.ToString()),

                           IsGridCritical.HasValue
                               ? new JProperty("isGridCritical",        IsGridCritical)
                               : null,

                           IsLocalGeneration.HasValue
                               ? new JProperty("isLocalGeneration",     IsLocalGeneration)
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",            CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomChargingLimitSerializer is not null
                       ? CustomChargingLimitSerializer(this, json)
                       : json;

        }

        #endregion


        #region (static) TryParseCBOR(CBOR, out ChargingLimit, out ErrorResponse, CustomChargingLimitParser = null)

        /// <summary>
        /// Try to read the given CBOR representation of a charging limit.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="ChargingLimit">The charging limit.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                  CBOR,
                                       [NotNullWhen(true)]  out ChargingLimit?  ChargingLimit,
                                       [NotNullWhen(false)] out String?           ErrorResponse)

            => TryParseCBOR(CBOR,
                            out ChargingLimit,
                            out ErrorResponse,
                            null);


        /// <summary>
        /// Try to read the given CBOR representation of a charging limit.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="ChargingLimit">The charging limit.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomChargingLimitParser">An optional delegate to read custom charging limits.</param>
        public static Boolean TryParseCBOR(CBORValue                                   CBOR,
                                       [NotNullWhen(true)]  out ChargingLimit?           ChargingLimit,
                                       [NotNullWhen(false)] out String?            ErrorResponse,
                                       CustomCBORParserDelegate<ChargingLimit>?  CustomChargingLimitParser)
        {

            try
            {

                ChargingLimit = default;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a charging limit is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("chargingLimitSource",
                                             "charging limit source",
                                             out var ChargingLimitSourceText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!OCPPv2_1.ChargingLimitSource.TryParse(ChargingLimitSourceText, out var ChargingLimitSource))
                {
                    ErrorResponse = $"Invalid charging limit source '{ChargingLimitSourceText}'!";
                    return false;
                }

                CBOR.ParseOptionalBoolean("isGridCritical",
                                          "is grid critical",
                                          out var IsGridCritical,
                                          out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalBoolean("isLocalGeneration",
                                          "is local generation",
                                          out var IsLocalGeneration,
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

                ChargingLimit = new ChargingLimit(
                                    ChargingLimitSource,
                                    IsGridCritical,
                                    IsLocalGeneration,
                                    CustomData
                                );

                if (CustomChargingLimitParser is not null)
                    ChargingLimit = CustomChargingLimitParser(CBOR,
                                               ChargingLimit);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ChargingLimit  = default;
                ErrorResponse  = "The given CBOR representation of a charging limit is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region (static) ICBORSerializable<ChargingLimit>.TryParse(CBOR, out ChargingLimit, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of a charging limit - see TryParseCBOR(),
        /// which is not called TryParse, so that a method group of TryParse stays the JSON one.
        /// </summary>
        static Boolean ICBORSerializable<ChargingLimit>.TryParse(CBORValue                         CBOR,
                                                               out ChargingLimit                  Value,
                                                               [NotNullWhen(false)] out String?  ErrorResponse)
        {
            var result = TryParseCBOR(CBOR, out var value, out ErrorResponse);
            Value = value!;
            return result;
        }

        #endregion

        #region ToCBOR(CustomChargingLimitSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this charging limit: the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomChargingLimitSerializer">A delegate to serialize custom charging limits.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<ChargingLimit>? CustomChargingLimitSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("chargingLimitSource",                    CBORValue.FromText(ChargingLimitSource.ToString())),
                           ("isGridCritical",                         OCPPCBORExtensions.Flag(IsGridCritical)),
                           ("isLocalGeneration",                      OCPPCBORExtensions.Flag(IsLocalGeneration)),
                           ("customData",              CustomData?.ToCBOR())
                       );

            return CustomChargingLimitSerializer is not null
                       ? CustomChargingLimitSerializer(this, cbor)
                       : cbor;

        }

        #endregion

        #region Operator overloading

        #region Operator == (ChargingLimit1, ChargingLimit2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="ChargingLimit1">A charging limit.</param>
        /// <param name="ChargingLimit2">Another charging limit.</param>
        /// <returns>true|false</returns>
        public static Boolean operator == (ChargingLimit ChargingLimit1,
                                           ChargingLimit ChargingLimit2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(ChargingLimit1, ChargingLimit2))
                return true;

            // If one is null, but not both, return false.
            if (ChargingLimit1 is null || ChargingLimit2 is null)
                return false;

            return ChargingLimit1.Equals(ChargingLimit2);

        }

        #endregion

        #region Operator != (ChargingLimit1, ChargingLimit2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="ChargingLimit1">A charging limit.</param>
        /// <param name="ChargingLimit2">Another charging limit.</param>
        /// <returns>true|false</returns>
        public static Boolean operator != (ChargingLimit ChargingLimit1,
                                           ChargingLimit ChargingLimit2)

            => !(ChargingLimit1 == ChargingLimit2);

        #endregion

        #endregion

        #region IEquatable<ChargingLimit> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two charging limits for equality..
        /// </summary>
        /// <param name="Object">A charging limit to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is ChargingLimit chargingLimit &&
                   Equals(chargingLimit);

        #endregion

        #region Equals(ChargingLimit)

        /// <summary>
        /// Compares two charging limits for equality.
        /// </summary>
        /// <param name="ChargingLimit">A charging limit to compare with.</param>
        public Boolean Equals(ChargingLimit? ChargingLimit)

            => ChargingLimit is not null &&

               ChargingLimitSource.Equals(ChargingLimit.ChargingLimitSource) &&

            ((!IsGridCritical.   HasValue && !ChargingLimit.IsGridCritical.   HasValue) ||
              (IsGridCritical.   HasValue &&  ChargingLimit.IsGridCritical.   HasValue && IsGridCritical.   Value.Equals(ChargingLimit.IsGridCritical.   Value))) &&

            ((!IsLocalGeneration.HasValue && !ChargingLimit.IsLocalGeneration.HasValue) ||
              (IsLocalGeneration.HasValue &&  ChargingLimit.IsLocalGeneration.HasValue && IsLocalGeneration.Value.Equals(ChargingLimit.IsLocalGeneration.Value))) &&

               base.Equals(ChargingLimit);

        #endregion

        #endregion

        #region (override) GetHashCode()

        /// <summary>
        /// Return the HashCode of this object.
        /// </summary>
        public override Int32 GetHashCode()
        {
            unchecked
            {

                return ChargingLimitSource.GetHashCode()       * 7 ^
                      (IsGridCritical?.    GetHashCode() ?? 0) * 5 ^
                      (IsLocalGeneration?. GetHashCode() ?? 0) * 3 ^
                       base.               GetHashCode();

            }
        }

        #endregion

        #region (override) ToString()

        /// <summary>
        /// Return a text representation of this object.
        /// </summary>
        public override String ToString()

            => String.Concat(

                   ChargingLimitSource,

                   IsGridCritical.HasValue
                       ? IsGridCritical.Value
                             ? ", grid critical"
                             : ""
                       : "",

                   IsLocalGeneration.HasValue
                       ? IsLocalGeneration.Value
                             ? ", local generation"
                             : ""
                       : ""

               );

        #endregion

    }

}
