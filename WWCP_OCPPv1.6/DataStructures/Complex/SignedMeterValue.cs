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

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP;

using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6
{

    /// <summary>
    /// A signed meter value of OCPP 1.6 after the OCA paper "Signed Meter Values in OCPP"
    /// v1.0 (2025-02-10): the SignedMeterValueType of OCPP 2.x, as a JSON text in the value
    /// of a SampledValue with the format SignedData.
    /// </summary>
    /// <remarks>
    /// The paper asks for empty strings where the signing method is contained in the signed
    /// data and where no public key is sent: both are written as "" when they are not given,
    /// and read as not given when they are "".
    /// </remarks>
    public class SignedMeterValue : ACustomData,
                                    ICBORSerializable<SignedMeterValue>,
                                    IEquatable<SignedMeterValue>
    {

        #region Properties

        /// <summary>
        /// The signed data of the meter, base64 encoded, in the format of the encoding method,
        /// e.g. an OCMF document.
        /// </summary>
        [Mandatory]
        public String   SignedMeterData    { get; }

        /// <summary>
        /// The format used by the meter to encode its data, e.g. "OCMF".
        /// </summary>
        [Mandatory]
        public String   EncodingMethod     { get; }

        /// <summary>
        /// The optional method used to create the digital signature - not given, when it is
        /// contained in the signed meter data, as it is in OCMF.
        /// </summary>
        [Optional]
        public String?  SigningMethod      { get; }

        /// <summary>
        /// The optional public key of the meter in the OCA form of the paper (see OCAPublicKey),
        /// sent as the configuration key PublicKeyWithSignedMeterValue says.
        /// </summary>
        [Optional]
        public String?  PublicKey          { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new signed meter value.
        /// </summary>
        /// <param name="SignedMeterData">The signed data of the meter, base64 encoded, e.g. an OCMF document.</param>
        /// <param name="EncodingMethod">The format used by the meter to encode its data, e.g. "OCMF".</param>
        /// <param name="SigningMethod">The optional method used to create the digital signature - not given, when it is contained in the signed meter data.</param>
        /// <param name="PublicKey">The optional public key of the meter in the OCA form of the paper (see OCAPublicKey).</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        public SignedMeterValue(String       SignedMeterData,
                                String       EncodingMethod,
                                String?      SigningMethod   = null,
                                String?      PublicKey       = null,
                                CustomData?  CustomData      = null)

            : base(CustomData)

        {

            this.SignedMeterData  = SignedMeterData;
            this.EncodingMethod   = EncodingMethod;

            // "" is what the paper writes for "not given": the same as null here.
            this.SigningMethod    = SigningMethod.IsNotNullOrEmpty() ? SigningMethod : null;
            this.PublicKey        = PublicKey.    IsNotNullOrEmpty() ? PublicKey     : null;

            unchecked
            {

                hashCode = this.SignedMeterData.GetHashCode()       * 11 ^
                           this.EncodingMethod. GetHashCode()       *  5 ^
                          (this.SigningMethod?. GetHashCode() ?? 0) *  7 ^
                          (this.PublicKey?.     GetHashCode() ?? 0) *  3 ^
                           base.                GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // The SignedMeterValueType of OCPP 2.1, as the paper "Signed Meter Values in OCPP"
        // uses it for OCPP 1.6: as a JSON text in the value of a SampledValue.
        //
        // {
        //     "description": "Represent a signed version of the meter value.",
        //     "javaType": "SignedMeterValue",
        //     "type": "object",
        //     "additionalProperties": false,
        //     "properties": {
        //         "signedMeterData": {
        //             "description": "Base64 encoded, contains the signed data from the meter in the format specified in _encodingMethod_,
        //                             which might contain more then just the meter value. It can contain information like timestamps,
        //                             reference to a customer etc.",
        //             "type": "string",
        //             "maxLength": 32768
        //         },
        //         "signingMethod": {
        //             "description": "Method used to create the digital signature. Optional, if already included in _signedMeterData_.
        //                             Standard values for this are defined in Appendix as SigningMethodEnumStringType.",
        //             "type": "string",
        //             "maxLength": 50
        //         },
        //         "encodingMethod": {
        //             "description": "Format used by the energy meter to encode the meter data. For example: OCMF or EDL.",
        //             "type": "string",
        //             "maxLength": 50
        //         },
        //         "publicKey": {
        //             "description": "Base64 encoded, sending depends on configuration variable _PublicKeyWithSignedMeterValue_.",
        //             "type": "string",
        //             "maxLength": 2500
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "signedMeterData",
        //         "encodingMethod"
        //     ]
        // }
        //
        // Example of the paper for OCPP 1.6, the value of a SampledValue with format "SignedData":
        //
        // "{\"signedMeterData\":\"T0NNRnx7...\",\"signingMethod\":\"\",\"encodingMethod\":\"OCMF\",\"publicKey\":\"\"}"

        #endregion

        #region (static) Parse        (JSON, CustomSignedMeterValueParser = null)

        /// <summary>
        /// Parse the given JSON representation of a signed meter value.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="CustomSignedMeterValueParser">A delegate to parse custom signed meter values.</param>
        public static SignedMeterValue Parse(JObject                                         JSON,
                                             CustomJObjectParserDelegate<SignedMeterValue>?  CustomSignedMeterValueParser   = null)
        {

            if (TryParse(JSON,
                         out var signedMeterValue,
                         out var errorResponse,
                         CustomSignedMeterValueParser))
            {
                return signedMeterValue;
            }

            throw new ArgumentException("The given JSON representation of a signed meter value is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse     (JSON, out SignedMeterValue, out ErrorResponse, CustomSignedMeterValueParser = null)

        // Note: The following is needed to satisfy pattern matching delegates! Do not refactor it!

        /// <summary>
        /// Try to parse the given JSON representation of a signed meter value.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="SignedMeterValue">The parsed signed meter value.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                                     JSON,
                                       [NotNullWhen(true)]  out SignedMeterValue?  SignedMeterValue,
                                       [NotNullWhen(false)] out String?            ErrorResponse)

            => TryParse(JSON,
                        out SignedMeterValue,
                        out ErrorResponse,
                        null);


        /// <summary>
        /// Try to parse the given JSON representation of a signed meter value.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="SignedMeterValue">The parsed signed meter value.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomSignedMeterValueParser">A delegate to parse custom signed meter values.</param>
        public static Boolean TryParse(JObject                                         JSON,
                                       [NotNullWhen(true)]  out SignedMeterValue?      SignedMeterValue,
                                       [NotNullWhen(false)] out String?                ErrorResponse,
                                       CustomJObjectParserDelegate<SignedMeterValue>?  CustomSignedMeterValueParser   = null)
        {

            try
            {

                SignedMeterValue = default;

                #region SignedMeterData    [mandatory]

                if (!JSON.ParseMandatoryText("signedMeterData",
                                             "signed meter data",
                                             out String? SignedMeterData,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region EncodingMethod     [mandatory]

                if (!JSON.ParseMandatoryText("encodingMethod",
                                             "encoding method",
                                             out String? EncodingMethod,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region SigningMethod      [optional, "" when contained in the signed meter data]

                var SigningMethod = JSON.GetString("signingMethod");

                #endregion

                #region PublicKey          [optional, "" when not sent]

                var PublicKey = JSON.GetString("publicKey");

                #endregion

                #region CustomData         [optional]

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


                SignedMeterValue = new SignedMeterValue(
                                       SignedMeterData,
                                       EncodingMethod,
                                       SigningMethod,
                                       PublicKey,
                                       CustomData
                                   );

                if (CustomSignedMeterValueParser is not null)
                    SignedMeterValue = CustomSignedMeterValueParser(JSON,
                                                                    SignedMeterValue);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SignedMeterValue  = default;
                ErrorResponse     = "The given JSON representation of a signed meter value is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region (static) TryParseValue(SampledValueValue, out SignedMeterValue)

        /// <summary>
        /// Try to read the given value of a SampledValue - with the format SignedData - as a
        /// signed meter value after the OCA paper: a JSON text of a SignedMeterValueType.
        /// Anything else, e.g. the raw text of an OCMF document ("OCMF|..."), is not one.
        /// </summary>
        /// <param name="SampledValueValue">The value of a SampledValue.</param>
        /// <param name="SignedMeterValue">The signed meter value.</param>
        public static Boolean TryParseValue(String                                     SampledValueValue,
                                            [NotNullWhen(true)] out SignedMeterValue?  SignedMeterValue)
        {

            SignedMeterValue = null;

            var text = SampledValueValue?.Trim();

            if (text is null || !text.StartsWith('{'))
                return false;

            try
            {

                if (JsonConvert.DeserializeObject(text, new JsonSerializerSettings { DateParseHandling = DateParseHandling.None }) is JObject json &&
                    json["signedMeterData"]?.Type == JTokenType.String &&
                    TryParse(json, out var signedMeterValue, out _))
                {
                    SignedMeterValue = signedMeterValue;
                    return true;
                }

            }
            catch
            { }

            return false;

        }

        #endregion

        #region ToJSON(CustomSignedMeterValueSerializer = null, CustomCustomDataSerializer = null)

        /// <summary>
        /// Return a JSON representation of this object - with an empty signing method and an
        /// empty public key when they are not given, as the paper writes them.
        /// </summary>
        /// <param name="CustomSignedMeterValueSerializer">A delegate to serialize custom signed meter values.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<SignedMeterValue>?  CustomSignedMeterValueSerializer   = null,
                              CustomJObjectSerializerDelegate<CustomData>?        CustomCustomDataSerializer         = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("signedMeterData",   SignedMeterData),
                                 new JProperty("signingMethod",     SigningMethod ?? ""),
                                 new JProperty("encodingMethod",    EncodingMethod),
                                 new JProperty("publicKey",         PublicKey     ?? ""),

                           CustomData is not null
                               ? new JProperty("customData",        CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomSignedMeterValueSerializer is not null
                       ? CustomSignedMeterValueSerializer(this, json)
                       : json;

        }

        #endregion

        #region ToValue(CustomSignedMeterValueSerializer = null, CustomCustomDataSerializer = null)

        /// <summary>
        /// Return the value of a SampledValue with the format SignedData: the compact JSON
        /// text of this signed meter value.
        /// </summary>
        /// <param name="CustomSignedMeterValueSerializer">A delegate to serialize custom signed meter values.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public String ToValue(CustomJObjectSerializerDelegate<SignedMeterValue>?  CustomSignedMeterValueSerializer   = null,
                              CustomJObjectSerializerDelegate<CustomData>?        CustomCustomDataSerializer         = null)

            => ToJSON(CustomSignedMeterValueSerializer,
                      CustomCustomDataSerializer).ToString(Formatting.None);

        #endregion

        #region (static) TryParseCBOR (CBOR, out SignedMeterValue, out ErrorResponse, CustomSignedMeterValueParser = null)

        /// <summary>
        /// Try to read the given CBOR representation of a signed meter value.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="SignedMeterValue">The signed meter value.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                   CBOR,
                                           [NotNullWhen(true)]  out SignedMeterValue?  SignedMeterValue,
                                           [NotNullWhen(false)] out String?            ErrorResponse)

            => TryParseCBOR(CBOR,
                            out SignedMeterValue,
                            out ErrorResponse,
                            null);


        /// <summary>
        /// Try to read the given CBOR representation of a signed meter value.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="SignedMeterValue">The signed meter value.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomSignedMeterValueParser">An optional delegate to read custom signed meter values.</param>
        public static Boolean TryParseCBOR(CBORValue                                    CBOR,
                                           [NotNullWhen(true)]  out SignedMeterValue?   SignedMeterValue,
                                           [NotNullWhen(false)] out String?             ErrorResponse,
                                           CustomCBORParserDelegate<SignedMeterValue>?  CustomSignedMeterValueParser)
        {

            try
            {

                SignedMeterValue = default;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a signed meter value is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("signedMeterData",
                                             "signed meter data",
                                             out var SignedMeterData,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!CBOR.ParseMandatoryText("encodingMethod",
                                             "encoding method",
                                             out var EncodingMethod,
                                             out ErrorResponse))
                {
                    return false;
                }

                CBOR.ParseOptionalText("signingMethod",
                                       "signing method",
                                       out var SigningMethod,
                                       out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalText("publicKey",
                                       "public key",
                                       out var PublicKey,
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

                SignedMeterValue = new SignedMeterValue(
                                       SignedMeterData,
                                       EncodingMethod,
                                       SigningMethod,
                                       PublicKey,
                                       CustomData
                                   );

                if (CustomSignedMeterValueParser is not null)
                    SignedMeterValue = CustomSignedMeterValueParser(CBOR,
                                                                    SignedMeterValue);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SignedMeterValue  = default;
                ErrorResponse     = "The given CBOR representation of a signed meter value is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region (static) ICBORSerializable<SignedMeterValue>.TryParse(CBOR, out SignedMeterValue, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of a signed meter value - see TryParseCBOR(),
        /// which is not called TryParse, so that a method group of TryParse stays the JSON one.
        /// </summary>
        static Boolean ICBORSerializable<SignedMeterValue>.TryParse(CBORValue                         CBOR,
                                                                    out SignedMeterValue              Value,
                                                                    [NotNullWhen(false)] out String?  ErrorResponse)
        {
            var result = TryParseCBOR(CBOR, out var value, out ErrorResponse);
            Value = value!;
            return result;
        }

        #endregion

        #region ToCBOR(CustomSignedMeterValueSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this signed meter value: the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomSignedMeterValueSerializer">A delegate to serialize custom signed meter values.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<SignedMeterValue>? CustomSignedMeterValueSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("signedMeterData",         CBORValue.FromText(SignedMeterData)),
                           ("signingMethod",           CBORValue.FromText(SigningMethod ?? "")),
                           ("encodingMethod",          CBORValue.FromText(EncodingMethod)),
                           ("publicKey",               CBORValue.FromText(PublicKey     ?? "")),
                           ("customData",              CustomData?.ToCBOR())
                       );

            return CustomSignedMeterValueSerializer is not null
                       ? CustomSignedMeterValueSerializer(this, cbor)
                       : cbor;

        }

        #endregion

        #region Clone()

        /// <summary>
        /// Clone this signed meter value.
        /// </summary>
        public SignedMeterValue Clone()

            => new (
                   new String(SignedMeterData.ToCharArray()),
                   new String(EncodingMethod. ToCharArray()),
                   SigningMethod is not null ? new String(SigningMethod.ToCharArray()) : null,
                   PublicKey     is not null ? new String(PublicKey.    ToCharArray()) : null,
                   CustomData
               );

        #endregion


        #region Operator overloading

        #region Operator == (SignedMeterValue1, SignedMeterValue2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="SignedMeterValue1">A signed meter value.</param>
        /// <param name="SignedMeterValue2">Another signed meter value.</param>
        /// <returns>true|false</returns>
        public static Boolean operator == (SignedMeterValue? SignedMeterValue1,
                                           SignedMeterValue? SignedMeterValue2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(SignedMeterValue1, SignedMeterValue2))
                return true;

            // If one is null, but not both, return false.
            if (SignedMeterValue1 is null || SignedMeterValue2 is null)
                return false;

            return SignedMeterValue1.Equals(SignedMeterValue2);

        }

        #endregion

        #region Operator != (SignedMeterValue1, SignedMeterValue2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="SignedMeterValue1">A signed meter value.</param>
        /// <param name="SignedMeterValue2">Another signed meter value.</param>
        /// <returns>true|false</returns>
        public static Boolean operator != (SignedMeterValue? SignedMeterValue1,
                                           SignedMeterValue? SignedMeterValue2)

            => !(SignedMeterValue1 == SignedMeterValue2);

        #endregion

        #endregion

        #region IEquatable<SignedMeterValue> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two signed meter values for equality.
        /// </summary>
        /// <param name="Object">A signed meter value to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is SignedMeterValue signedMeterValue &&
                   Equals(signedMeterValue);

        #endregion

        #region Equals(SignedMeterValue)

        /// <summary>
        /// Compares two signed meter values for equality.
        /// </summary>
        /// <param name="SignedMeterValue">A signed meter value to compare with.</param>
        public Boolean Equals(SignedMeterValue? SignedMeterValue)

            => SignedMeterValue is not null &&

               String.Equals(SignedMeterData, SignedMeterValue.SignedMeterData, StringComparison.Ordinal) &&
               String.Equals(SigningMethod,   SignedMeterValue.SigningMethod,   StringComparison.Ordinal) &&
               String.Equals(EncodingMethod,  SignedMeterValue.EncodingMethod,  StringComparison.Ordinal) &&
               String.Equals(PublicKey,       SignedMeterValue.PublicKey,       StringComparison.Ordinal) &&

               base.  Equals(SignedMeterValue);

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

                   $"{EncodingMethod}: '{SignedMeterData}'",

                   SigningMethod is not null
                       ? $", signing method: {SigningMethod}"
                       : "",

                   PublicKey     is not null
                       ? $", public key: {PublicKey}"
                       : ""

               );

        #endregion

    }

}
