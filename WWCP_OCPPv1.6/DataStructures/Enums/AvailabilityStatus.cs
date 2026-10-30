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
    /// Extensions methods for the availability status.
    /// </summary>
    public static class AvailabilityStatusExtensions
    {

        #region Parse(Text)

        public static AvailabilityStatus Parse(String Text)

            => Text.Trim() switch {
                   "Accepted"   => AvailabilityStatus.Accepted,
                   "Rejected"   => AvailabilityStatus.Rejected,
                   "Scheduled"  => AvailabilityStatus.Scheduled,
                   _            => AvailabilityStatus.Unknown
               };

        #endregion

        #region TryParse(Text, out Value)

        /// <summary>
        /// Try to parse the given text as an official availability status wire value.
        /// </summary>
        /// <param name="Text">A text representation of a availability status.</param>
        /// <param name="Value">The parsed availability status.</param>
        public static Boolean TryParse(String Text, out AvailabilityStatus Value)

            => EnumWireValues.TryParse<AvailabilityStatus>(Text, Parse, AsText, AvailabilityStatus.Unknown, out Value);

        #endregion

        #region AsText(this AvailabilityStatus)

        public static String AsText(this AvailabilityStatus AvailabilityStatus)

            => AvailabilityStatus switch {
                   AvailabilityStatus.Accepted   => "Accepted",
                   AvailabilityStatus.Rejected   => "Rejected",
                   AvailabilityStatus.Scheduled  => "Scheduled",
                   _                             => "Unknown"
               };

        #endregion

    }


    /// <summary>
    /// Defines the availability-status-values.
    /// </summary>
    public enum AvailabilityStatus
    {

        /// <summary>
        /// Unknown availability status.
        /// </summary>
        Unknown,

        /// <summary>
        /// Request has been accepted and will be executed.
        /// </summary>
        Accepted,

        /// <summary>
        /// Request has not been accepted and will not be executed.
        /// </summary>
        Rejected,

        /// <summary>
        /// Request has been accepted and will be executed when
        /// transaction(s) in progress have finished.
        /// </summary>
        Scheduled

    }

}
