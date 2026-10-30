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

namespace cloud.charging.open.protocols.OCPPv1_6
{

    /// <summary>
    /// Strict parsing of OCPP v1.6 enumeration wire values on top of the
    /// lenient Parse/AsText mappers, which map any unknown text onto a
    /// placeholder or onto a default value.
    /// </summary>
    internal static class EnumWireValues
    {

        /// <summary>
        /// Try to parse the given text as an official wire value: The text is
        /// accepted only when the mapped value serializes back to exactly the
        /// same text and is not the placeholder for unknown text.
        /// </summary>
        /// <param name="Text">A text representation of the enumeration value.</param>
        /// <param name="Parse">The lenient mapper of the enumeration.</param>
        /// <param name="AsText">The serializer of the enumeration.</param>
        /// <param name="Placeholder">The value Parse returns for unknown text, unless this value is an official wire value itself.</param>
        /// <param name="Value">The parsed enumeration value.</param>
        public static Boolean TryParse<TEnum>(String               Text,
                                              Func<String, TEnum>  Parse,
                                              Func<TEnum, String>  AsText,
                                              TEnum?               Placeholder,
                                              out TEnum            Value)

            where TEnum : struct, Enum

        {

            var text = Text?.Trim() ?? "";

            Value = Parse(text);

            if (AsText(Value) == text &&
               !Value.Equals(Placeholder))
            {
                return true;
            }

            Value = default;
            return false;

        }

    }

}
