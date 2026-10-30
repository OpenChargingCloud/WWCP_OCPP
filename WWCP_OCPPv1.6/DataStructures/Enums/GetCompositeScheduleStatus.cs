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
    /// Extensions methods for the get composite schedule status.
    /// </summary>
    public static class GetCompositeScheduleStatusExtensions
    {

        #region Parse(Text)

        public static GetCompositeScheduleStatus Parse(String Text)

            => Text.Trim() switch {
                   "Accepted"  => GetCompositeScheduleStatus.Accepted,
                   "Rejected"  => GetCompositeScheduleStatus.Rejected,
                   _           => GetCompositeScheduleStatus.Unknown,
               };

        #endregion

        #region TryParse(Text, out Value)

        /// <summary>
        /// Try to parse the given text as an official get composite schedule status wire value.
        /// </summary>
        /// <param name="Text">A text representation of a get composite schedule status.</param>
        /// <param name="Value">The parsed get composite schedule status.</param>
        public static Boolean TryParse(String Text, out GetCompositeScheduleStatus Value)

            => EnumWireValues.TryParse<GetCompositeScheduleStatus>(Text, Parse, AsText, GetCompositeScheduleStatus.Unknown, out Value);

        #endregion

        #region AsText(this GetCompositeScheduleStatus)

        public static String AsText(this GetCompositeScheduleStatus GetCompositeScheduleStatus)

            => GetCompositeScheduleStatus switch {
                   GetCompositeScheduleStatus.Accepted  => "Accepted",
                   GetCompositeScheduleStatus.Rejected  => "Rejected",
                   _                                    => "Unknown",
               };

        #endregion

    }


    /// <summary>
    /// Defines the reset-status-values.
    /// </summary>
    public enum GetCompositeScheduleStatus
    {

        /// <summary>
        /// Unknown get composite schedule status.
        /// </summary>
        Unknown,

        /// <summary>
        /// Request has been accepted and will be executed.
        /// </summary>
        Accepted,

        /// <summary>
        /// Request has not been accepted and will not be executed.
        /// </summary>
        Rejected

    }

}
