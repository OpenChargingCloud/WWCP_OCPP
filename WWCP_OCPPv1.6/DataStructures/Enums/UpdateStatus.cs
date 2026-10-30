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
    /// Extensions methods for the update status.
    /// </summary>
    public static class UpdateStatusExtensions
    {

        #region Parse(Text)

        public static UpdateStatus Parse(String Text)

            => Text.Trim() switch {
                   "Accepted"         => UpdateStatus.Accepted,
                   "Failed"           => UpdateStatus.Failed,
                   "NotSupported"     => UpdateStatus.NotSupported,
                   "VersionMismatch"  => UpdateStatus.VersionMismatch,
                   _                  => UpdateStatus.Unknown
               };

        #endregion

        #region TryParse(Text, out Value)

        /// <summary>
        /// Try to parse the given text as an official update status wire value.
        /// </summary>
        /// <param name="Text">A text representation of a update status.</param>
        /// <param name="Value">The parsed update status.</param>
        public static Boolean TryParse(String Text, out UpdateStatus Value)

            => EnumWireValues.TryParse<UpdateStatus>(Text, Parse, AsText, UpdateStatus.Unknown, out Value);

        #endregion

        #region AsText(this UpdateStatus)

        public static String AsText(this UpdateStatus UpdateStatus)

            => UpdateStatus switch {
                   UpdateStatus.Accepted         => "Accepted",
                   UpdateStatus.Failed           => "Failed",
                   UpdateStatus.NotSupported     => "NotSupported",
                   UpdateStatus.VersionMismatch  => "VersionMismatch",
                   _                             => "Unknown"
               };

        #endregion

    }


    /// <summary>
    /// Defines the update-status-values.
    /// </summary>
    public enum UpdateStatus
    {

        /// <summary>
        /// Unknown update status.
        /// </summary>
        Unknown,

        /// <summary>
        /// Local authorization list successfully updated.
        /// </summary>
        Accepted,

        /// <summary>
        /// Failed to update the local authorization list.
        /// </summary>
        Failed,

        /// <summary>
        /// Update of Local Authorization List is not
        /// supported by Charge Point.
        /// </summary>
        NotSupported,

        /// <summary>
        /// Version number in the request for a differential
        /// update is less or equal then version number of
        /// current list.
        /// </summary>
        VersionMismatch

    }

}
