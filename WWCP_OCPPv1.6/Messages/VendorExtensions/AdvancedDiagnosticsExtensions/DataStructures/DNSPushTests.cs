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

using System.Globalization;
using System.Diagnostics.CodeAnalysis;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6
{

    /// <summary>
    /// What the messages of "DNS Push in Operation", chapter 5, read alike: optional texts,
    /// numbers, flags and lists that are strict about their types.
    /// </summary>
    internal static class DNSPushTests
    {

        internal delegate Boolean TryParseObject<T>(JObject JSON, [NotNullWhen(true)] out T? Value, [NotNullWhen(false)] out String? ErrorResponse);


        internal static Boolean IsOneOf(String Value, String[] Allowed)
            => Allowed.Contains(Value, StringComparer.Ordinal);


        internal static Boolean TryText(JObject JSON, String Key, out String? Text, [NotNullWhen(false)] out String? ErrorResponse)
        {

            Text           = null;
            ErrorResponse  = null;

            if (JSON[Key] is null or { Type: JTokenType.Null })
                return true;

            if (JSON[Key] is not JValue { Type: JTokenType.String } value)
            {
                ErrorResponse = $"'{Key}' must be text!";
                return false;
            }

            Text = value.Value<String>();
            return true;

        }


        internal static Boolean TryFlag(JObject JSON, String Key, out Boolean? Flag, [NotNullWhen(false)] out String? ErrorResponse)
        {

            Flag           = null;
            ErrorResponse  = null;

            if (JSON[Key] is null or { Type: JTokenType.Null })
                return true;

            if (JSON[Key] is not JValue { Type: JTokenType.Boolean } value)
            {
                ErrorResponse = $"'{Key}' must be a boolean!";
                return false;
            }

            Flag = value.Value<Boolean>();
            return true;

        }


        internal static Boolean TryUInt32(JObject JSON, String Key, UInt32 Minimum, out UInt32? Number, [NotNullWhen(false)] out String? ErrorResponse)
        {

            Number         = null;
            ErrorResponse  = null;

            if (JSON[Key] is null or { Type: JTokenType.Null })
                return true;

            if (JSON[Key] is not JValue { Type: JTokenType.Integer } value ||
                !UInt32.TryParse(Convert.ToString(value.Value, CultureInfo.InvariantCulture),
                                 NumberStyles.None,
                                 CultureInfo.InvariantCulture,
                                 out var number) ||
                number < Minimum)
            {
                ErrorResponse = $"'{Key}' must be a whole number of at least {Minimum}!";
                return false;
            }

            Number = number;
            return true;

        }


        internal static Boolean TryCBORUInt32(CBORValue CBOR, String Key, UInt32 Minimum, out UInt32? Number, [NotNullWhen(false)] out String? ErrorResponse)
        {

            Number = null;

            CBOR.ParseOptionalUInt64(Key, Key, out var number, out ErrorResponse);

            if (ErrorResponse is not null)
                return false;

            if (number.HasValue && (number.Value < Minimum || number.Value > UInt32.MaxValue))
            {
                ErrorResponse = $"'{Key}' must be a whole number of at least {Minimum}!";
                return false;
            }

            Number         = (UInt32?) number;
            ErrorResponse  = null;
            return true;

        }


        internal static Boolean TryTexts(JObject JSON, String Key, Boolean Mandatory, out List<String> Texts, [NotNullWhen(false)] out String? ErrorResponse)
        {

            Texts          = [];
            ErrorResponse  = null;

            if (JSON[Key] is null or { Type: JTokenType.Null })
            {

                if (Mandatory)
                {
                    ErrorResponse = $"'{Key}' is missing!";
                    return false;
                }

                return true;

            }

            if (JSON[Key] is not JArray array)
            {
                ErrorResponse = $"'{Key}' must be an array!";
                return false;
            }

            foreach (var item in array)
            {

                if (item is not JValue { Type: JTokenType.String } text)
                {
                    ErrorResponse = $"Every entry of '{Key}' must be text!";
                    return false;
                }

                Texts.Add(text.Value<String>() ?? "");

            }

            return true;

        }


        internal static Boolean TryCBORTexts(CBORValue CBOR, String Key, Boolean Mandatory, out List<String> Texts, [NotNullWhen(false)] out String? ErrorResponse)
        {

            Texts = [];

            var present = CBOR.ParseOptionalList<String>(Key, Key, TryParseCBORText, out var texts, out ErrorResponse);

            if (ErrorResponse is not null)
                return false;

            if (!present && Mandatory)
            {
                ErrorResponse = $"'{Key}' is missing!";
                return false;
            }

            Texts          = texts ?? [];
            ErrorResponse  = null;
            return true;

        }


        internal static Boolean TryParseCBORText(CBORValue CBOR, [NotNullWhen(true)] out String? Text, [NotNullWhen(false)] out String? ErrorResponse)
        {

            if (CBOR.Kind == CBORValueKind.TextString)
            {
                Text           = CBOR.AsText();
                ErrorResponse  = null;
                return true;
            }

            Text           = null;
            ErrorResponse  = "An entry that must be text is not!";
            return false;

        }


        internal static Boolean TryObjects<T>(JObject JSON, String Key, TryParseObject<T> TryParse, out List<T> Objects, [NotNullWhen(false)] out String? ErrorResponse)
        {

            Objects        = [];
            ErrorResponse  = null;

            if (JSON[Key] is null or { Type: JTokenType.Null })
                return true;

            if (JSON[Key] is not JArray array)
            {
                ErrorResponse = $"'{Key}' must be an array!";
                return false;
            }

            foreach (var item in array)
            {

                if (item is not JObject itemJSON ||
                    !TryParse(itemJSON, out var parsed, out ErrorResponse))
                {
                    ErrorResponse ??= $"Every entry of '{Key}' must be an object!";
                    return false;
                }

                Objects.Add(parsed);

            }

            return true;

        }

    }

}
