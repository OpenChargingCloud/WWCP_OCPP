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
    /// Extension method for the value format.
    /// </summary>
    public static class ValueFormatExtensions
    {

        #region Parse(Text)

        public static ValueFormats Parse(String Text)

            => Text.Trim() switch {
                   "SignedData"  => ValueFormats.SignedData,
                   _             => ValueFormats.Raw
               };

        #endregion

        #region TryParse(Text, out Value)

        /// <summary>
        /// Try to parse the given text as an official value formats wire value.
        /// </summary>
        /// <param name="Text">A text representation of a value formats.</param>
        /// <param name="Value">The parsed value formats.</param>
        public static Boolean TryParse(String Text, out ValueFormats Value)

            => EnumWireValues.TryParse<ValueFormats>(Text, Parse, AsText, null, out Value);

        #endregion

        #region AsText(this ValueFormat)

        public static String AsText(this ValueFormats ValueFormat)

            => ValueFormat switch {
                   ValueFormats.SignedData  => "SignedData",
                   _                        => "Raw"
               };

        #endregion

    }


    /// <summary>
    /// Defines the value-format-values.
    /// </summary>
    public enum ValueFormats
    {

        /// <summary>
        ///  Data is to be interpreted as integer/decimal numeric data.
        /// </summary>
        Raw,

        /// <summary>
        /// Data is represented as a signed binary data block, encoded as hex data.
        /// </summary>
        SignedData

    }

}
