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
using org.GraphDefined.Vanaheimr.Hermod.HTTP;

using cloud.charging.open.protocols.WWCP;

using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// The result of a ClearTariffs request.
    /// </summary>
    public class ClearTariffsResult : ACustomData,
                                      ICBORSerializable<ClearTariffsResult>,
                                      IEquatable<ClearTariffsResult>,
                                      IComparable<ClearTariffsResult>,
                                      IComparable
    {

        #region Properties

        /// <summary>
        /// The ClearTariffs status.
        /// </summary>
        [Mandatory]
        public TariffClearStatus  Status        { get; }

        /// <summary>
        /// The tariff identification for which _status_ is reported.
        /// If no tariffs were found, then this field is absent, and _status_ will be `NoTariff`.
        /// </summary>
        [Optional]
        public Tariff_Id?         TariffId      { get; }

        /// <summary>
        /// An optional element providing more information about the ClearTariffs status.
        /// </summary>
        [Optional]
        public StatusInfo?        StatusInfo    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new ClearTariffs result.
        /// </summary>
        /// <param name="TariffId">The tariff identification for which _status_ is reported. If no tariffs were found, then this field is absent, and _status_ will be `NoTariff`.</param>
        /// <param name="Status">The ClearTariffs status.</param>
        /// <param name="StatusInfo">An optional element providing more information about the ClearTariffs status.</param>
        public ClearTariffsResult(TariffClearStatus  Status,
                                  Tariff_Id?         TariffId     = null,
                                  StatusInfo?        StatusInfo   = null,
                                  CustomData?        CustomData   = null)

            : base(CustomData)

        {

            this.Status      = Status;
            this.TariffId    = TariffId;
            this.StatusInfo  = StatusInfo;

            unchecked
            {

                hashCode = this.Status.     GetHashCode()       * 5 ^
                          (this.TariffId?.  GetHashCode() ?? 0) * 3 ^
                          (this.StatusInfo?.GetHashCode() ?? 0) ^
                          base.GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "javaType": "ClearTariffsResult",
        //     "type": "object",
        //     "additionalProperties": false,
        //     "properties": {
        //         "statusInfo": {
        //             "$ref": "#/definitions/StatusInfoType"
        //         },
        //         "tariffId": {
        //             "description": "Id of tariff for which _status_ is reported. If no tariffs were found, then this field is absent, and _status_ will be `NoTariff`.",
        //             "type": "string",
        //             "maxLength": 60
        //         },
        //         "status": {
        //             "$ref": "#/definitions/TariffClearStatusEnumType"
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "status"
        //     ]
        // }

        #endregion

        #region (static) Parse    (JSON, CustomClearTariffsResultParser = null)

        /// <summary>
        /// Parse the given JSON representation of a ClearTariffsResult.
        /// </summary>
        /// <param name="JSON">The JSON to parse.</param>
        /// <param name="CustomClearTariffsResultParser">An optional delegate to parse custom ClearTariffsResult JSON objects.</param>
        public static ClearTariffsResult Parse(JObject                                           JSON,
                                               CustomJObjectParserDelegate<ClearTariffsResult>?  CustomClearTariffsResultParser   = null,
                                               CustomJObjectParserDelegate<StatusInfo>?          CustomStatusInfoParser           = null,
                                               CustomJObjectParserDelegate<CustomData>?          CustomCustomDataParser           = null)
        {

            if (TryParse(JSON,
                         out var clearTariffsResult,
                         out var errorResponse,
                         CustomClearTariffsResultParser,
                         CustomStatusInfoParser,
                         CustomCustomDataParser))
            {
                return clearTariffsResult;
            }

            throw new ArgumentException("The given JSON representation of a ClearTariffsResult is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse (JSON, out ClearTariffsResult, out ErrorResponse, CustomClearTariffsResultParser = null)

        // Note: The following is needed to satisfy pattern matching delegates! Do not refactor it!

        /// <summary>
        /// Try to parse the given JSON representation of a ClearTariffsResult.
        /// </summary>
        /// <param name="JSON">The JSON to parse.</param>
        /// <param name="ClearTariffsResult">The parsed ClearTariffsResult.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                                       JSON,
                                       [NotNullWhen(true)]  out ClearTariffsResult?  ClearTariffsResult,
                                       [NotNullWhen(false)] out String?              ErrorResponse)

            => TryParse(JSON,
                        out ClearTariffsResult,
                        out ErrorResponse,
                        null,
                        null,
                        null);


        /// <summary>
        /// Try to parse the given JSON representation of a ClearTariffsResult.
        /// </summary>
        /// <param name="JSON">The JSON to parse.</param>
        /// <param name="ClearTariffsResult">The parsed ClearTariffsResult.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomClearTariffsResultParser">An optional delegate to parse custom ClearTariffsResult JSON objects.</param>
        public static Boolean TryParse(JObject                                           JSON,
                                       [NotNullWhen(true)]  out ClearTariffsResult?      ClearTariffsResult,
                                       [NotNullWhen(false)] out String?                  ErrorResponse,
                                       CustomJObjectParserDelegate<ClearTariffsResult>?  CustomClearTariffsResultParser,
                                       CustomJObjectParserDelegate<StatusInfo>?          CustomStatusInfoParser,
                                       CustomJObjectParserDelegate<CustomData>?          CustomCustomDataParser)
        {

            try
            {

                ClearTariffsResult = null;

                if (JSON?.HasValues != true)
                {
                    ErrorResponse = "The given JSON object must not be null or empty!";
                    return false;
                }

                #region Parse Status        [mandatory]

                if (!JSON.ParseMandatory("status",
                                         "ClearTariffs status",
                                         TariffClearStatus.TryParse,
                                         out TariffClearStatus Status,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Parse TariffId      [optional]

                if (JSON.ParseOptional("tariffId",
                                       "tariff identification",
                                       Tariff_Id.TryParse,
                                       out Tariff_Id? TariffId,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Parse StatusInfo    [optional]

                if (JSON.ParseOptionalJSON("statusInfo",
                                           "status info",
                                           OCPPv2_1.StatusInfo.TryParse,
                                           out StatusInfo? StatusInfo,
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


                ClearTariffsResult = new ClearTariffsResult(
                                         Status,
                                         TariffId,
                                         StatusInfo,
                                         CustomData
                                     );


                if (CustomClearTariffsResultParser is not null)
                    ClearTariffsResult = CustomClearTariffsResultParser(JSON,
                                                                        ClearTariffsResult);

                return true;

            }
            catch (Exception e)
            {
                ClearTariffsResult  = default;
                ErrorResponse       = "The given JSON representation of a ClearTariffsResult is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomClearTariffsResultSerializer = null)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomClearTariffsResultSerializer">A delegate to serialize custom ClearTariffsResult JSON objects.</param>
        /// <param name="CustomStatusInfoSerializer">A delegate to serialize a custom status infos.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<ClearTariffsResult>? CustomClearTariffsResultSerializer = null,
                              CustomJObjectSerializerDelegate<StatusInfo>?         CustomStatusInfoSerializer         = null,
                              CustomJObjectSerializerDelegate<CustomData>?         CustomCustomDataSerializer         = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("status",       Status.        ToString()),

                           TariffId.HasValue
                               ? new JProperty("tariffId",     TariffId.Value.ToString())
                               : null,


                           StatusInfo is not null
                               ? new JProperty("statusInfo",   StatusInfo.    ToJSON(CustomStatusInfoSerializer,
                                                                                     CustomCustomDataSerializer))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON())
                               : null

                       );

            return CustomClearTariffsResultSerializer is not null
                       ? CustomClearTariffsResultSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, out ClearTariffsResult, out ErrorResponse, CustomClearTariffsResultParser = null)

        /// <summary>
        /// Try to read the given CBOR representation of a clear tariffs result.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="ClearTariffsResult">The clear tariffs result.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                  CBOR,
                                       [NotNullWhen(true)]  out ClearTariffsResult?  ClearTariffsResult,
                                       [NotNullWhen(false)] out String?           ErrorResponse)

            => TryParseCBOR(CBOR,
                            out ClearTariffsResult,
                            out ErrorResponse,
                            null);


        /// <summary>
        /// Try to read the given CBOR representation of a clear tariffs result.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="ClearTariffsResult">The clear tariffs result.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomClearTariffsResultParser">An optional delegate to read custom clear tariffs results.</param>
        public static Boolean TryParseCBOR(CBORValue                                   CBOR,
                                       [NotNullWhen(true)]  out ClearTariffsResult?           ClearTariffsResult,
                                       [NotNullWhen(false)] out String?            ErrorResponse,
                                       CustomCBORParserDelegate<ClearTariffsResult>?  CustomClearTariffsResultParser)
        {

            try
            {

                ClearTariffsResult = default;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a clear tariffs result is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("status",
                                             "tariff clear status",
                                             out var StatusText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!TariffClearStatus.TryParse(StatusText, out var Status))
                {
                    ErrorResponse = $"Invalid tariff clear status '{StatusText}'!";
                    return false;
                }

                Tariff_Id? TariffId = null;

                if (CBOR.ParseOptionalText("tariffId",
                                           "tariff identification",
                                           out var TariffIdText,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;


                    if (!Tariff_Id.TryParse(TariffIdText!, out var TariffIdValue))
                    {
                        ErrorResponse = $"Invalid tariff identification '{TariffIdText}'!";
                        return false;
                    }

                    TariffId = TariffIdValue;

                }

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("statusInfo",
                                   "status information",
                                   OCPPv2_1.StatusInfo.TryParseCBOR,
                                   out StatusInfo? StatusInfo,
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

                ClearTariffsResult = new ClearTariffsResult(
                                         Status,
                                         TariffId,
                                         StatusInfo,
                                         CustomData
                                     );

                if (CustomClearTariffsResultParser is not null)
                    ClearTariffsResult = CustomClearTariffsResultParser(CBOR,
                                                    ClearTariffsResult);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ClearTariffsResult  = default;
                ErrorResponse  = "The given CBOR representation of a clear tariffs result is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region (static) ICBORSerializable<ClearTariffsResult>.TryParse(CBOR, out ClearTariffsResult, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of a clear tariffs result - see TryParseCBOR(),
        /// which is not called TryParse, so that a method group of TryParse stays the JSON one.
        /// </summary>
        static Boolean ICBORSerializable<ClearTariffsResult>.TryParse(CBORValue                         CBOR,
                                                                    out ClearTariffsResult                  Value,
                                                                    [NotNullWhen(false)] out String?  ErrorResponse)
        {
            var result = TryParseCBOR(CBOR, out var value, out ErrorResponse);
            Value = value!;
            return result;
        }

        #endregion

        #region ToCBOR(CustomClearTariffsResultSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this clear tariffs result: the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomClearTariffsResultSerializer">A delegate to serialize custom clear tariffs results.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<ClearTariffsResult>? CustomClearTariffsResultSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("status",                                 CBORValue.FromText(Status.ToString())),
                           ("tariffId",                               OCPPCBORExtensions.Text(TariffId?.ToString())),
                           ("statusInfo",                             StatusInfo?.ToCBOR()),
                           ("customData",              CustomData?.ToCBOR())
                       );

            return CustomClearTariffsResultSerializer is not null
                       ? CustomClearTariffsResultSerializer(this, cbor)
                       : cbor;

        }

        #endregion

        #region Clone()

        /// <summary>
        /// Clone this ClearTariffsResult.
        /// </summary>
        public ClearTariffsResult Clone()

            => new (
                   Status,
                   TariffId?.  Clone(),
                   StatusInfo?.Clone(),
                   CustomData
               );

        #endregion


        #region Operator overloading

        #region Operator == (ClearTariffsResult1, ClearTariffsResult2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="ClearTariffsResult1">An ClearTariffsResult.</param>
        /// <param name="ClearTariffsResult2">Another ClearTariffsResult.</param>
        /// <returns>true|false</returns>
        public static Boolean operator == (ClearTariffsResult ClearTariffsResult1,
                                           ClearTariffsResult ClearTariffsResult2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(ClearTariffsResult1, ClearTariffsResult2))
                return true;

            // If one is null, but not both, return false.
            if (ClearTariffsResult1 is null || ClearTariffsResult2 is null)
                return false;

            return ClearTariffsResult1.Equals(ClearTariffsResult2);

        }

        #endregion

        #region Operator != (ClearTariffsResult1, ClearTariffsResult2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="ClearTariffsResult1">An ClearTariffsResult.</param>
        /// <param name="ClearTariffsResult2">Another ClearTariffsResult.</param>
        /// <returns>true|false</returns>
        public static Boolean operator != (ClearTariffsResult ClearTariffsResult1,
                                           ClearTariffsResult ClearTariffsResult2)

            => !(ClearTariffsResult1 == ClearTariffsResult2);

        #endregion

        #region Operator <  (ClearTariffsResult1, ClearTariffsResult2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="ClearTariffsResult1">An ClearTariffsResult.</param>
        /// <param name="ClearTariffsResult2">Another ClearTariffsResult.</param>
        /// <returns>true|false</returns>
        public static Boolean operator < (ClearTariffsResult ClearTariffsResult1,
                                          ClearTariffsResult ClearTariffsResult2)

            => ClearTariffsResult1 is null
                   ? throw new ArgumentNullException(nameof(ClearTariffsResult1), "The given ClearTariffsResult must not be null!")
                   : ClearTariffsResult1.CompareTo(ClearTariffsResult2) < 0;

        #endregion

        #region Operator <= (ClearTariffsResult1, ClearTariffsResult2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="ClearTariffsResult1">An ClearTariffsResult.</param>
        /// <param name="ClearTariffsResult2">Another ClearTariffsResult.</param>
        /// <returns>true|false</returns>
        public static Boolean operator <= (ClearTariffsResult ClearTariffsResult1,
                                           ClearTariffsResult ClearTariffsResult2)

            => !(ClearTariffsResult1 > ClearTariffsResult2);

        #endregion

        #region Operator >  (ClearTariffsResult1, ClearTariffsResult2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="ClearTariffsResult1">An ClearTariffsResult.</param>
        /// <param name="ClearTariffsResult2">Another ClearTariffsResult.</param>
        /// <returns>true|false</returns>
        public static Boolean operator > (ClearTariffsResult ClearTariffsResult1,
                                          ClearTariffsResult ClearTariffsResult2)

            => ClearTariffsResult1 is null
                   ? throw new ArgumentNullException(nameof(ClearTariffsResult1), "The given ClearTariffsResult must not be null!")
                   : ClearTariffsResult1.CompareTo(ClearTariffsResult2) > 0;

        #endregion

        #region Operator >= (ClearTariffsResult1, ClearTariffsResult2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="ClearTariffsResult1">An ClearTariffsResult.</param>
        /// <param name="ClearTariffsResult2">Another ClearTariffsResult.</param>
        /// <returns>true|false</returns>
        public static Boolean operator >= (ClearTariffsResult ClearTariffsResult1,
                                           ClearTariffsResult ClearTariffsResult2)

            => !(ClearTariffsResult1 < ClearTariffsResult2);

        #endregion

        #endregion

        #region IComparable<ClearTariffsResult> Members

        #region CompareTo(Object)

        /// <summary>
        /// Compares two ClearTariffsResults.
        /// </summary>
        /// <param name="Object">An ClearTariffsResult to compare with.</param>
        public Int32 CompareTo(Object? Object)

            => Object is ClearTariffsResult clearTariffsResult
                   ? CompareTo(clearTariffsResult)
                   : throw new ArgumentException("The given object is not a ClearTariffsResult!",
                                                 nameof(Object));

        #endregion

        #region CompareTo(ClearTariffsResult)

        /// <summary>
        /// Compares two ClearTariffsResults.
        /// </summary>
        /// <param name="ClearTariffsResult">An ClearTariffsResult to compare with.</param>
        public Int32 CompareTo(ClearTariffsResult? ClearTariffsResult)
        {

            if (ClearTariffsResult is null)
                throw new ArgumentNullException(nameof(ClearTariffsResult), "The given ClearTariffsResult must not be null!");

            var c = Status.CompareTo(ClearTariffsResult.Status);

            if (c == 0 && TariffId.HasValue && ClearTariffsResult.TariffId.HasValue)
                c = TariffId.Value.CompareTo(ClearTariffsResult.TariffId.Value);

            return c;

        }

        #endregion

        #endregion

        #region IEquatable<ClearTariffsResult> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two ClearTariffsResults for equality.
        /// </summary>
        /// <param name="Object">An ClearTariffsResult to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is ClearTariffsResult clearTariffsResult &&
                   Equals(clearTariffsResult);

        #endregion

        #region Equals(ClearTariffsResult)

        /// <summary>
        /// Compares two ClearTariffsResults for equality.
        /// </summary>
        /// <param name="ClearTariffsResult">An ClearTariffsResult to compare with.</param>
        public Boolean Equals(ClearTariffsResult? ClearTariffsResult)

            => ClearTariffsResult is not null &&

               Status.  Equals(ClearTariffsResult.Status)   &&

            ((!TariffId.  HasValue    && !ClearTariffsResult.TariffId.  HasValue)    ||
              (TariffId.  HasValue    &&  ClearTariffsResult.TariffId.  HasValue    && TariffId.  Equals(ClearTariffsResult.TariffId))) &&

             ((StatusInfo is     null &&  ClearTariffsResult.StatusInfo is     null) ||
              (StatusInfo is not null &&  ClearTariffsResult.StatusInfo is not null && StatusInfo.Equals(ClearTariffsResult.StatusInfo))) &&

               base.Equals(ClearTariffsResult);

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

            => $"{TariffId} ({Status}){(StatusInfo is not null ? $", '{StatusInfo}'" : "")}";

        #endregion

    }

}
