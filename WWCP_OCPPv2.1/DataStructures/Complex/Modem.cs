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
    /// A wireless communication module.
    /// </summary>
    /// <param name="ICCID">An optional integrated circuit card identifier of the modem’s SIM card.</param>
    /// <param name="IMSI">An optional IMSI of the modem’s SIM card.</param>
    /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
    public class Modem(String?      ICCID        = null,
                       String?      IMSI         = null,
                       CustomData?  CustomData   = null) : ACustomData(CustomData),
                                                           IEquatable<Modem>,
                                                           ICBORSerializable<Modem>
    {

        #region Properties

        /// <summary>
        /// The ICCID of the modem’s SIM card.
        /// [max 20]
        /// </summary>
        [Optional]
        public String? ICCID    { get; } = ICCID;

        /// <summary>
        /// The IMSI of the modem’s SIM card.
        /// [max 20]
        /// </summary>
        [Optional]
        public String? IMSI     { get; } = IMSI;

        #endregion


        #region Documentation

        // {
        //     "description": "Defines parameters required for initiating and maintaining wireless communication with other devices.",
        //     "javaType": "Modem",
        //     "type": "object",
        //     "additionalProperties": false,
        //     "properties": {
        //         "iccid": {
        //             "description": "This contains the ICCID of the modem\u2019s SIM card.",
        //             "type": "string",
        //             "maxLength": 20
        //         },
        //         "imsi": {
        //             "description": "This contains the IMSI of the modem\u2019s SIM card.",
        //             "type": "string",
        //             "maxLength": 20
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     }
        // }

        #endregion

        #region (static) Parse   (JSON,                       CustomModemParser = null)

        /// <summary>
        /// Parse the given JSON representation of a communication module.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="CustomModemParser">An optional delegate to parse custom modem values.</param>
        public static Modem Parse(JObject                              JSON,
                                  CustomJObjectParserDelegate<Modem>?  CustomModemParser   = null)
        {

            if (TryParse(JSON,
                         out var modem,
                         out var errorResponse,
                         CustomModemParser) &&
                modem is not null)
            {
                return modem;
            }

            throw new ArgumentException("The given JSON representation of a modem is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) Parse   (BinaryStream, BinaryFormat, CustomModemParser = null)

        /// <summary>
        /// Parse the given JSON representation of a communication module.
        /// </summary>
        /// <param name="BinaryStream">The binary stream to be parsed.</param>
        /// <param name="BinaryFormat">The binary format to be used for parsing.</param>
        /// <param name="CustomModemParser">An optional delegate to parse custom modem values.</param>
        public static Modem Parse(MemoryStream                        BinaryStream,
                                  SerializationFormats                BinaryFormat,
                                  CustomBinaryParserDelegate<Modem>?  CustomModemParser   = null)
        {

            if (TryParse(BinaryStream,
                         BinaryFormat,
                         out var modem,
                         out var errorResponse,
                         CustomModemParser) &&
                modem is not null)
            {
                return modem;
            }

            throw new ArgumentException($"The given '{BinaryFormat}' binary representation of a modem is invalid: {errorResponse}",
                                        nameof(BinaryStream));

        }

        #endregion

        #region (static) TryParse(ModemJSON,                  out Modem, out ErrorResponse, CustomModemParser = null)

        // Note: The following is needed to satisfy pattern matching delegates! Do not refactor it!

        /// <summary>
        /// Try to parse the given JSON representation of a communication module.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Modem">The parsed communication module.</param>
        public static Boolean TryParse(JObject                            JSON,
                                       [MaybeNullWhen(true)] out Modem?   Modem,
                                       [NotNullWhen(false)]  out String?  ErrorResponse)

            => TryParse(JSON,
                        out Modem,
                        out ErrorResponse,
                        null);


        /// <summary>
        /// Try to parse the given JSON representation of a communication module.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Modem">The parsed communication module.</param>
        /// <param name="CustomModemParser">An optional delegate to parse custom modem values.</param>
        public static Boolean TryParse(JObject                              JSON,
                                       [MaybeNullWhen(true)] out Modem?     Modem,
                                       [NotNullWhen(false)]  out String?    ErrorResponse,
                                       CustomJObjectParserDelegate<Modem>?  CustomModemParser   = null)
        {

            try
            {

                Modem = default;

                #region ICCID         [optional]

                if (JSON.ParseOptional("iccid",
                                       "integrated circuit card identifier",
                                       out String? ICCID,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region IMSI          [optional]

                if (JSON.ParseOptional("imsi",
                                       "international mobile subscriber identity",
                                       out String? IMSI,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region CustomData    [optional]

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


                Modem = new Modem(
                            ICCID?.Trim(),
                            IMSI?. Trim(),
                            CustomData
                        );

                if (CustomModemParser is not null)
                    Modem = CustomModemParser(JSON,
                                              Modem);

                if (ICCID is null &&
                    IMSI  is null)
                {
                    Modem = null;
                }

                return true;

            }
            catch (Exception e)
            {
                Modem          = default;
                ErrorResponse  = "The given JSON representation of a modem is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region (static) TryParse(BinaryStream, BinaryFormat, out Modem, out ErrorResponse, CustomModemParser = null)

        /// <summary>
        /// Try to parse the given binary representation of a modem.
        /// </summary>
        /// <param name="BinaryStream">The binary stream to be parsed.</param>
        /// <param name="BinaryFormat">The binary format to be used for parsing.</param>
        /// <param name="Modem">The parsed modem.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomModemParser">An optional delegate to parse custom modems.</param>
        public static Boolean TryParse(MemoryStream                        BinaryStream,
                                       SerializationFormats                       BinaryFormat,
                                       [MaybeNullWhen(true)] out Modem?    Modem,
                                       [NotNullWhen(false)]  out String?   ErrorResponse,
                                       CustomBinaryParserDelegate<Modem>?  CustomModemParser   = null)
        {

            ErrorResponse  = null;

            String? ICCID  = null;
            String? IMSI   = null;

            try
            {

                switch (BinaryFormat)
                {

                    #region Compact Format

                    case SerializationFormats.BinaryCompact:
                    {

                        var ICCIDLength  = (Byte) BinaryStream.ReadByte();
                        ICCID            = BinaryStream.ReadUTF8String(ICCIDLength);

                        var IMSILength   = (Byte) BinaryStream.ReadByte();
                        IMSI             = BinaryStream.ReadUTF8String(IMSILength);

                    }
                    break;

                    #endregion

                }


                Modem = ICCID is not null &&
                        IMSI  is not null

                            ? new Modem(
                                  ICCID,
                                  IMSI
                              )

                            : null;

                //if (CustomModemParser is not null)
                //    Modem = CustomModemParser(Binary,
                //                              Modem);

                return true;

            }
            catch (Exception e)
            {
                Modem          = null;
                ErrorResponse  = "The given binary representation of a modem is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON  (CustomModemSerializer = null, CustomCustomDataSerializer = null)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomModemSerializer">A delegate to serialize custom modems.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<Modem>?       CustomModemSerializer        = null,
                              CustomJObjectSerializerDelegate<CustomData>?  CustomCustomDataSerializer   = null)
        {

            var json = JSONObject.Create(

                           ICCID      is not null
                               ? new JProperty("iccid",        ICCID)
                               : null,

                           IMSI       is not null
                               ? new JProperty("imsi",         IMSI)
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomModemSerializer is not null
                       ? CustomModemSerializer(this, json)
                       : json;

        }

        #endregion

        #region ToBinary(CustomModemSerializer = null)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomModemSerializer">A delegate to serialize custom modems.</param>
        public Byte[] ToBinary(CustomBinarySerializerDelegate<Modem>?  CustomModemSerializer   = null)
        {

            if (ICCID is null &&
                IMSI  is null)
            {
                return [];
            }

            var binaryStream          = new MemoryStream();

            var iccidBytes            = ICCID?.ToString().SubstringMax(255).ToUTF8Bytes() ?? [];
            binaryStream.WriteByte((Byte) iccidBytes.Length);
            binaryStream.Write    (iccidBytes,  0, iccidBytes.Length);

            var imsiBytes             = IMSI?. ToString().SubstringMax(255).ToUTF8Bytes() ?? [];
            binaryStream.WriteByte((Byte) imsiBytes. Length);
            binaryStream.Write    (imsiBytes,   0, imsiBytes. Length);

            var binary = binaryStream.ToArray();

            return CustomModemSerializer is not null
                       ? CustomModemSerializer(this, binary)
                       : binary;

        }

        #endregion


        #region (static) TryParseCBOR(CBOR, out Modem, out ErrorResponse, CustomModemParser = null)

        /// <summary>
        /// Try to read the given CBOR representation of a modem.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Modem">The modem.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                  CBOR,
                                       [NotNullWhen(true)]  out Modem?  Modem,
                                       [NotNullWhen(false)] out String?           ErrorResponse)

            => TryParseCBOR(CBOR,
                            out Modem,
                            out ErrorResponse,
                            null);


        /// <summary>
        /// Try to read the given CBOR representation of a modem.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Modem">The modem.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomModemParser">An optional delegate to read custom modems.</param>
        public static Boolean TryParseCBOR(CBORValue                                   CBOR,
                                       [NotNullWhen(true)]  out Modem?           Modem,
                                       [NotNullWhen(false)] out String?            ErrorResponse,
                                       CustomCBORParserDelegate<Modem>?  CustomModemParser)
        {

            try
            {

                Modem = default;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a modem is not a map!";
                    return false;
                }

                CBOR.ParseOptionalText("iccid",
                                       "ICCID",
                                       out var ICCID,
                                       out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalText("imsi",
                                       "IMSI",
                                       out var IMSI,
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

                Modem = new Modem(
                            ICCID,
                            IMSI,
                            CustomData
                        );

                if (CustomModemParser is not null)
                    Modem = CustomModemParser(CBOR,
                                       Modem);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                Modem  = default;
                ErrorResponse  = "The given CBOR representation of a modem is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region (static) ICBORSerializable<Modem>.TryParse(CBOR, out Modem, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of a modem - see TryParseCBOR(),
        /// which is not called TryParse, so that a method group of TryParse stays the JSON one.
        /// </summary>
        static Boolean ICBORSerializable<Modem>.TryParse(CBORValue                         CBOR,
                                                       out Modem                  Value,
                                                       [NotNullWhen(false)] out String?  ErrorResponse)
        {
            var result = TryParseCBOR(CBOR, out var value, out ErrorResponse);
            Value = value!;
            return result;
        }

        #endregion

        #region ToCBOR(CustomModemSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this modem: the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomModemSerializer">A delegate to serialize custom modems.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<Modem>? CustomModemSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("iccid",                                  OCPPCBORExtensions.Text(ICCID)),
                           ("imsi",                                   OCPPCBORExtensions.Text(IMSI)),
                           ("customData",              CustomData?.ToCBOR())
                       );

            return CustomModemSerializer is not null
                       ? CustomModemSerializer(this, cbor)
                       : cbor;

        }

        #endregion

        #region Operator overloading

        #region Operator == (Modem1, Modem2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="Modem1">A modem.</param>
        /// <param name="Modem2">Another modem.</param>
        /// <returns>true|false</returns>
        public static Boolean operator == (Modem? Modem1,
                                           Modem? Modem2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(Modem1, Modem2))
                return true;

            // If one is null, but not both, return false.
            if (Modem1 is null || Modem2 is null)
                return false;

            return Modem1.Equals(Modem2);

        }

        #endregion

        #region Operator != (Modem1, Modem2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="Modem1">A modem.</param>
        /// <param name="Modem2">Another modem.</param>
        /// <returns>true|false</returns>
        public static Boolean operator != (Modem? Modem1,
                                           Modem? Modem2)

            => !(Modem1 == Modem2);

        #endregion

        #endregion

        #region IEquatable<Modem> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two modems for equality.
        /// </summary>
        /// <param name="Object">A modem to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is Modem modem &&
                   Equals(modem);

        #endregion

        #region Equals(Modem)

        /// <summary>
        /// Compares two modems for equality.
        /// </summary>
        /// <param name="Modem">A modem to compare with.</param>
        public Boolean Equals(Modem? Modem)

            => Modem is not null &&

             ((ICCID is     null && Modem.ICCID is     null) ||
              (ICCID is not null && Modem.ICCID is not null && ICCID.Equals(Modem.ICCID))) &&

             ((IMSI  is     null && Modem.IMSI  is     null) ||
              (IMSI  is not null && Modem.IMSI  is not null && IMSI. Equals(Modem.IMSI)))  &&

               base.Equals(Modem);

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

                return (ICCID?.GetHashCode() ?? 0) * 5 ^
                       (IMSI?. GetHashCode() ?? 0) * 3 ^

                       base.   GetHashCode();

            }
        }

        #endregion

        #region (override) ToString()

        /// <summary>
        /// Return a text representation of this object.
        /// </summary>
        public override String ToString()

            => new String?[] {

                    ICCID is not null
                        ? $"ICCID: {ICCID}"
                        : null,

                    IMSI  is not null
                        ? $"IMSI: {IMSI}"
                        : null

               }.Where(text => text is not null).
                 AggregateWith(", ");

        #endregion

    }

}
