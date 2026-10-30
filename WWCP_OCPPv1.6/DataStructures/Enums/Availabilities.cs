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
    /// Extensions methods for the availability types.
    /// </summary>
    public static class AvailabilityTypesExtensions
    {

        #region Parse(Text)

        public static Availabilities Parse(String Text)

            => Text.Trim() switch {
                   "Inoperative"  => Availabilities.Inoperative,
                   "Operative"    => Availabilities.Operative,
                   _              => Availabilities.Unknown
               };

        #endregion

        #region TryParse(Text, out Value)

        /// <summary>
        /// Try to parse the given text as an official availabilities wire value.
        /// </summary>
        /// <param name="Text">A text representation of a availabilities.</param>
        /// <param name="Value">The parsed availabilities.</param>
        public static Boolean TryParse(String Text, out Availabilities Value)

            => EnumWireValues.TryParse<Availabilities>(Text, Parse, AsText, Availabilities.Unknown, out Value);

        #endregion

        #region AsText(this AvailabilityType)

        public static String AsText(this Availabilities AvailabilityType)

            => AvailabilityType switch {
                   Availabilities.Inoperative  => "Inoperative",
                   Availabilities.Operative    => "Operative",
                   _                           => "Unknown"
               };

        #endregion

    }


    /// <summary>
    /// Defines the availability-type-values.
    /// </summary>
    public enum Availabilities
    {

        /// <summary>
        /// Unknown availability type.
        /// </summary>
        Unknown,

        /// <summary>
        /// Charge point is not available for charging.
        /// </summary>
        Inoperative,

        /// <summary>
        /// Charge point is available for charging.
        /// </summary>
        Operative

    }

}
