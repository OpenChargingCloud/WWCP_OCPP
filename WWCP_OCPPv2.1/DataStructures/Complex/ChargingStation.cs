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
    /// A charging station is a physical system where an electrical vehicle can be charged.
    /// </summary>
    public class ChargingStation : ACustomData,
                                   ICBORSerializable<ChargingStation>,
                                   IEquatable<ChargingStation>
    {

        #region Properties

        /// <summary>
        /// The model of the charging station.
        /// [max 20]
        /// </summary>
        [Mandatory]
        public String   Model              { get; }

        /// <summary>
        /// The vendor name/identification (not necessarily unique).
        /// [max 50]
        /// </summary>
        [Mandatory]
        public String   VendorName         { get; }

        /// <summary>
        /// The optional vendor-specific charging station identifier.
        /// It must match the "Common Name" within the TLS client certificate.
        /// [max 25]
        /// </summary>
        public String?  SerialNumber       { get; }

        /// <summary>
        /// The optional (wireless) communication module.
        /// </summary>
        public Modem?   Modem              { get; }

        /// <summary>
        /// The optional firmware version of the charging station. 50
        /// [max 50]
        /// </summary>
        public String?  FirmwareVersion    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new charging station.
        /// </summary>
        /// <param name="Model">The model of the charging station.</param>
        /// <param name="VendorName">The vendor name/identification (not necessarily unique).</param>
        /// <param name="SerialNumber">An optional vendor-specific charging station identifier.</param>
        /// <param name="FirmwareVersion">An optional firmware version of the charging station.</param>
        /// <param name="Modem">An optional (wireless) communication module.</param>
        /// <param name="CustomData">Optional custom data to allow to store any kind of customer specific data.</param>
        public ChargingStation(String       Model,
                               String       VendorName,
                               String?      SerialNumber      = null,
                               String?      FirmwareVersion   = null,
                               Modem?       Modem             = null,
                               CustomData?  CustomData        = null)

            : base(CustomData)

        {

            this.Model            = Model;
            this.VendorName       = VendorName;
            this.SerialNumber     = SerialNumber;
            this.FirmwareVersion  = FirmwareVersion;
            this.Modem            = Modem;

            unchecked
            {

                hashCode = this.Model.           GetHashCode()       * 13 ^
                           this.VendorName.      GetHashCode()       * 11 ^
                          (this.SerialNumber?.   GetHashCode() ?? 0) *  7 ^
                          (this.Modem?.          GetHashCode() ?? 0) *  5 ^
                          (this.FirmwareVersion?.GetHashCode() ?? 0) *  3 ^
                           base.                 GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "description": "The physical system where an Electrical Vehicle (EV) can be charged.",
        //     "javaType": "ChargingStation",
        //     "type": "object",
        //     "additionalProperties": false,
        //     "properties": {
        //         "serialNumber": {
        //             "description": "Vendor-specific device identifier.",
        //             "type": "string",
        //             "maxLength": 25
        //         },
        //         "model": {
        //             "description": "Defines the model of the device.",
        //             "type": "string",
        //             "maxLength": 20
        //         },
        //         "modem": {
        //             "$ref": "#/definitions/ModemType"
        //         },
        //         "vendorName": {
        //             "description": "Identifies the vendor (not necessarily in a unique manner).",
        //             "type": "string",
        //             "maxLength": 50
        //         },
        //         "firmwareVersion": {
        //             "description": "This contains the firmware version of the Charging Station.",
        //             "type": "string",
        //             "maxLength": 50
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "model",
        //         "vendorName"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, ...)

        /// <summary>
        /// Parse the given JSON representation of a charging station.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="CustomChargingStationParser">An optional delegate to parse custom charging stations.</param>
        /// <param name="CustomCustomDataParser">An optional delegate to parse custom CustomData objects.</param>
        public static ChargingStation Parse(JObject                                        JSON,
                                            CustomJObjectParserDelegate<ChargingStation>?  CustomChargingStationParser   = null,
                                            CustomJObjectParserDelegate<CustomData>?       CustomCustomDataParser        = null)
        {

            if (TryParse(JSON,
                         out var chargingStation,
                         out var errorResponse,
                         CustomChargingStationParser,
                         CustomCustomDataParser))
            {
                return chargingStation;
            }

            throw new ArgumentException("The given JSON representation of a charging station is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON,   out ChargingStation, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a charging station.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="ChargingStation">The parsed charging station.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                                    JSON,
                                       [NotNullWhen(true)]  out ChargingStation?  ChargingStation,
                                       [NotNullWhen(false)] out String?           ErrorResponse)

            => TryParse(JSON,
                        out ChargingStation,
                        out ErrorResponse,
                        null,
                        null);


        /// <summary>
        /// Try to parse the given JSON representation of a charging station.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="ChargingStation">The parsed charging station.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomChargingStationParser">An optional delegate to parse custom charging stations.</param>
        /// <param name="CustomCustomDataParser">An optional delegate to parse custom CustomData objects.</param>
        public static Boolean TryParse(JObject                                        JSON,
                                       [NotNullWhen(true)]  out ChargingStation?      ChargingStation,
                                       [NotNullWhen(false)] out String?               ErrorResponse,
                                       CustomJObjectParserDelegate<ChargingStation>?  CustomChargingStationParser,
                                       CustomJObjectParserDelegate<CustomData>?       CustomCustomDataParser        = null)
        {

            try
            {

                ChargingStation = default;

                #region Model              [mandatory]

                if (!JSON.ParseMandatoryText("model",
                                             "charging station model",
                                             out var Model,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region VendorName         [mandatory]

                if (!JSON.ParseMandatoryText("vendorName",
                                             "vendor name/identification",
                                             out var VendorName,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region SerialNumber       [optional]

                var SerialNumber = JSON.GetOptional("serialNumber");

                #endregion

                #region FirmwareVersion    [optional]

                var FirmwareVersion = JSON.GetOptional("firmwareVersion");

                #endregion

                #region Modem              [optional]

                if (JSON.ParseOptionalJSON("modem",
                                           "wireless communication module",
                                           OCPPv2_1.Modem.TryParse,
                                           out Modem? Modem,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region CustomData         [optional]

                if (JSON.ParseOptionalJSON("customData",
                                           "custom data",
                                           (JObject json, [NotNullWhen(true)] out CustomData? customData, [NotNullWhen(false)] out String? errorResponse)
                                                 => WWCP.CustomData.TryParse(json, out customData, out errorResponse, CustomCustomDataParser),
                                           out CustomData? CustomData,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                ChargingStation = new ChargingStation(
                                      Model,
                                      VendorName,
                                      SerialNumber,
                                      FirmwareVersion,
                                      Modem,
                                      CustomData
                                  );

                if (CustomChargingStationParser is not null)
                    ChargingStation = CustomChargingStationParser(JSON,
                                                                  ChargingStation);

                return true;

            }
            catch (Exception e)
            {
                ChargingStation  = default;
                ErrorResponse    = "The given JSON representation of a charging station is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region (static) TryParse(Binary, out ChargingStation, out ErrorResponse, CustomChargingStationParser = null)

        /// <summary>
        /// Try to parse the given binary representation of a charging station.
        /// </summary>
        /// <param name="Binary">The binary to be parsed.</param>
        /// <param name="ChargingStation">The parsed charging station.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomChargingStationParser">An optional delegate to parse custom charging stations.</param>
        public static Boolean TryParse(Byte[]                                        Binary,
                                       [NotNullWhen(true)]  out ChargingStation?     ChargingStation,
                                       [NotNullWhen(false)] out String?              ErrorResponse,
                                       CustomBinaryParserDelegate<ChargingStation>?  CustomChargingStationParser   = null)
        {

            ChargingStation          = null;
            ErrorResponse            = null;

            String? model            = null;
            String? vendorName       = null;
            String? serialNumber     = null;
            String? firmwareVersion  = null;
            Modem?  modem            = null;

            try
            {

                var stream        = new MemoryStream(Binary);
                var binaryFormat  = SerializationFormatsExtensions.Parse(stream.ReadUInt16());

                switch (binaryFormat)
                {

                    #region Compact Format

                    case SerializationFormats.BinaryCompact:
                    {

                        var modelLength            = (Byte) stream.ReadByte();
                        model                      = stream.ReadUTF8String(modelLength);

                        var vendorNameLength       = (Byte) stream.ReadByte();
                        vendorName                 = stream.ReadUTF8String(vendorNameLength);

                        var serialNumberLength     = (Byte) stream.ReadByte();
                        serialNumber               = serialNumberLength    > 0
                                                         ? stream.ReadUTF8String(serialNumberLength)
                                                         : null;

                        var firmwareVersionLength  = (Byte) stream.ReadByte();
                        firmwareVersion            = firmwareVersionLength > 0
                                                         ? stream.ReadUTF8String(firmwareVersionLength)
                                                         : null;

                        if (!Modem.TryParse(stream, binaryFormat, out modem, out ErrorResponse))
                            return false;

                    }
                    break;

                    #endregion

                }


                if (model      is not null &&
                    vendorName is not null)
                {

                    ChargingStation = new ChargingStation(
                                              model,
                                              vendorName,
                                              serialNumber,
                                              firmwareVersion,
                                              modem
                                          );

                    if (CustomChargingStationParser is not null)
                        ChargingStation = CustomChargingStationParser(Binary,
                                                                      ChargingStation);

                    return true;

                }

                ErrorResponse = "The given binary representation of a charging station is invalid!";
                return false;

            }
            catch (Exception e)
            {
                ErrorResponse = "The given binary representation of a charging station is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON  (CustomChargingStationSerializer = null, CustomModemSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomChargingStationSerializer">A delegate to serialize custom charging stations.</param>
        /// <param name="CustomModemSerializer">A delegate to serialize custom modems.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<ChargingStation>?  CustomChargingStationSerializer   = null,
                              CustomJObjectSerializerDelegate<Modem>?            CustomModemSerializer             = null,
                              CustomJObjectSerializerDelegate<CustomData>?       CustomCustomDataSerializer        = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("model",             Model),
                                 new JProperty("vendorName",        VendorName),

                           SerialNumber    is not null
                               ? new JProperty("serialNumber",      SerialNumber)
                               : null,

                           Modem           is not null
                               ? new JProperty("modem",             Modem.     ToJSON(CustomModemSerializer,
                                                                                      CustomCustomDataSerializer))
                               : null,

                           FirmwareVersion is not null
                               ? new JProperty("firmwareVersion",   FirmwareVersion)
                               : null,

                           CustomData      is not null
                               ? new JProperty("customData",        CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomChargingStationSerializer is not null
                       ? CustomChargingStationSerializer(this, json)
                       : json;

        }

        #endregion

        #region ToBinary(CustomChargingStationSerializer = null, CustomModemSerializer = null)

        /// <summary>
        /// Return a binary representation of this object.
        /// </summary>
        /// <param name="CustomChargingStationSerializer">A delegate to serialize custom charging stations.</param>
        /// <param name="CustomModemSerializer">A delegate to serialize custom modems.</param>
        public Byte[] ToBinary(CustomBinarySerializerDelegate<ChargingStation>?  CustomChargingStationSerializer   = null,
                               CustomBinarySerializerDelegate<Modem>?            CustomModemSerializer             = null)
        {

            var binaryStream          = new MemoryStream();

            var binaryFormat          = SerializationFormats.BinaryCompact;
            binaryStream.Write    (binaryFormat.AsBytes(), 0, 2);


            var modelBytes            = Model.           ToString().SubstringMax(255).ToUTF8Bytes();
            binaryStream.WriteByte((Byte) modelBytes.     Length);
            binaryStream.Write    (modelBytes,            0, modelBytes.       Length);

            var vendorNameBytes       = VendorName.      ToString().SubstringMax(255).ToUTF8Bytes();
            binaryStream.WriteByte((Byte) vendorNameBytes.Length);
            binaryStream.Write    (vendorNameBytes,       0, vendorNameBytes.  Length);

            var serialNumberBytes     = SerialNumber?.   ToString().SubstringMax(255).ToUTF8Bytes() ?? [];
            binaryStream.WriteByte((Byte) serialNumberBytes.Length);
            binaryStream.Write    (serialNumberBytes,     0, serialNumberBytes.Length);

            var firmwareVersionBytes  = FirmwareVersion?.ToString().SubstringMax(255).ToUTF8Bytes() ?? [];
            binaryStream.WriteByte((Byte) firmwareVersionBytes.Length);
            binaryStream.Write    (firmwareVersionBytes,  0, firmwareVersionBytes.Length);

            var modemBytes            = Modem?.ToBinary(CustomModemSerializer) ?? [];
            if (modemBytes.Length > 0)
            {
                binaryStream.WriteByte((Byte) modemBytes.Length);
                binaryStream.Write    (modemBytes,        0, modemBytes.Length);
            }


            var binary = binaryStream.ToArray();

            return CustomChargingStationSerializer is not null
                       ? CustomChargingStationSerializer(this, binary)
                       : binary;

        }

        #endregion


        #region (static) TryParseCBOR(CBOR, out ChargingStation, out ErrorResponse, CustomChargingStationParser = null)

        /// <summary>
        /// Try to read the given CBOR representation of a charging station.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="ChargingStation">The charging station.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                  CBOR,
                                       [NotNullWhen(true)]  out ChargingStation?  ChargingStation,
                                       [NotNullWhen(false)] out String?           ErrorResponse)

            => TryParseCBOR(CBOR,
                            out ChargingStation,
                            out ErrorResponse,
                            null);


        /// <summary>
        /// Try to read the given CBOR representation of a charging station.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="ChargingStation">The charging station.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomChargingStationParser">An optional delegate to read custom charging stations.</param>
        public static Boolean TryParseCBOR(CBORValue                                   CBOR,
                                       [NotNullWhen(true)]  out ChargingStation?           ChargingStation,
                                       [NotNullWhen(false)] out String?            ErrorResponse,
                                       CustomCBORParserDelegate<ChargingStation>?  CustomChargingStationParser)
        {

            try
            {

                ChargingStation = default;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a charging station is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("model",
                                             "model",
                                             out var Model,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!CBOR.ParseMandatoryText("vendorName",
                                             "vendor name",
                                             out var VendorName,
                                             out ErrorResponse))
                {
                    return false;
                }

                CBOR.ParseOptionalText("serialNumber",
                                       "serial number",
                                       out var SerialNumber,
                                       out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalText("firmwareVersion",
                                       "firmware version",
                                       out var FirmwareVersion,
                                       out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("modem",
                                   "modem",
                                   OCPPv2_1.Modem.TryParseCBOR,
                                   out Modem? Modem,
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

                ChargingStation = new ChargingStation(
                                      Model,
                                      VendorName,
                                      SerialNumber,
                                      FirmwareVersion,
                                      Modem,
                                      CustomData
                                  );

                if (CustomChargingStationParser is not null)
                    ChargingStation = CustomChargingStationParser(CBOR,
                                                 ChargingStation);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ChargingStation  = default;
                ErrorResponse  = "The given CBOR representation of a charging station is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region (static) ICBORSerializable<ChargingStation>.TryParse(CBOR, out ChargingStation, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of a charging station - see TryParseCBOR(),
        /// which is not called TryParse, so that a method group of TryParse stays the JSON one.
        /// </summary>
        static Boolean ICBORSerializable<ChargingStation>.TryParse(CBORValue                         CBOR,
                                                                 out ChargingStation                  Value,
                                                                 [NotNullWhen(false)] out String?  ErrorResponse)
        {
            var result = TryParseCBOR(CBOR, out var value, out ErrorResponse);
            Value = value!;
            return result;
        }

        #endregion

        #region ToCBOR(CustomChargingStationSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this charging station: the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomChargingStationSerializer">A delegate to serialize custom charging stations.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<ChargingStation>? CustomChargingStationSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("serialNumber",                           OCPPCBORExtensions.Text(SerialNumber)),
                           ("model",                                  CBORValue.FromText(Model)),
                           ("modem",                                  Modem?.ToCBOR()),
                           ("vendorName",                             CBORValue.FromText(VendorName)),
                           ("firmwareVersion",                        OCPPCBORExtensions.Text(FirmwareVersion)),
                           ("customData",              CustomData?.ToCBOR())
                       );

            return CustomChargingStationSerializer is not null
                       ? CustomChargingStationSerializer(this, cbor)
                       : cbor;

        }

        #endregion

        #region Operator overloading

        #region Operator == (ChargingStation1, ChargingStation2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="ChargingStation1">A charging station.</param>
        /// <param name="ChargingStation2">Another charging station.</param>
        /// <returns>true|false</returns>
        public static Boolean operator == (ChargingStation? ChargingStation1,
                                           ChargingStation? ChargingStation2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(ChargingStation1, ChargingStation2))
                return true;

            // If one is null, but not both, return false.
            if (ChargingStation1 is null || ChargingStation2 is null)
                return false;

            return ChargingStation1.Equals(ChargingStation2);

        }

        #endregion

        #region Operator != (ChargingStation1, ChargingStation2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="ChargingStation1">A charging station.</param>
        /// <param name="ChargingStation2">Another charging station.</param>
        /// <returns>true|false</returns>
        public static Boolean operator != (ChargingStation? ChargingStation1,
                                           ChargingStation? ChargingStation2)

            => !(ChargingStation1 == ChargingStation2);

        #endregion

        #endregion

        #region IEquatable<ChargingStation> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two charging stations for equality.
        /// </summary>
        /// <param name="Object">A charging station to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is ChargingStation chargingStation &&
                   Equals(chargingStation);

        #endregion

        #region Equals(ChargingStation)

        /// <summary>
        /// Compares two charging stations for equality.
        /// </summary>
        /// <param name="ChargingStation">A charging station to compare with.</param>
        public Boolean Equals(ChargingStation? ChargingStation)

            => ChargingStation is not null &&

               Model.     Equals(ChargingStation.Model)      &&
               VendorName.Equals(ChargingStation.VendorName) &&

             ((CustomData      is     null && ChargingStation.CustomData      is     null) ||
              (CustomData      is not null && ChargingStation.CustomData      is not null && CustomData.     Equals(ChargingStation.CustomData)))      &&

             ((SerialNumber    is     null && ChargingStation.SerialNumber    is     null) ||
              (SerialNumber    is not null && ChargingStation.SerialNumber    is not null && SerialNumber.   Equals(ChargingStation.SerialNumber)))    &&

             ((Modem           is     null && ChargingStation.Modem           is     null) ||
              (Modem           is not null && ChargingStation.Modem           is not null && Modem.          Equals(ChargingStation.Modem)))           &&

             ((FirmwareVersion is     null && ChargingStation.FirmwareVersion is     null) ||
              (FirmwareVersion is not null && ChargingStation.FirmwareVersion is not null && FirmwareVersion.Equals(ChargingStation.FirmwareVersion))) &&

               base.      Equals(ChargingStation);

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

                   $"model: '{Model}', vendor name: '{VendorName}'",

                   SerialNumber    is not null
                       ? $", serial number: {SerialNumber}"
                       : "",

                   FirmwareVersion is not null
                       ? $", firmware version: {FirmwareVersion}"
                       : "",

                   Modem           is not null
                       ? $", modem: {Modem}"
                       : ""

               );

        #endregion

    }

}
