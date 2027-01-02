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

using System.Text;

using org.GraphDefined.Vanaheimr.Hermod.HTTP;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6
{

    /// <summary>
    /// An HTTP Basic Authentication with the octets an AuthorizationKey stands for as its password.
    /// </summary>
    /// <remarks>
    /// OCPP-J 1.6, 6.2.2: the password is a key of up to 20 octets, which are sent as they are, and
    /// the AuthorizationKey is their hexadecimal representation. The security whitepaper, edition 3,
    /// 2.3, shows the AuthorizationKey itself in the header: that is an
    /// <see cref="HTTPBasicAuthentication"/> with the AuthorizationKey as its password.
    /// </remarks>
    public sealed class AuthorizationKeyAuthentication : IHTTPAuthentication
    {

        #region Data

        private readonly Byte[] octets;

        #endregion

        #region Properties

        /// <summary>
        /// The identity of the charge point.
        /// </summary>
        public String  Username    { get; }

        /// <summary>
        /// The HTTP request header representation.
        /// </summary>
        public String  HTTPText
            => $"Basic {Convert.ToBase64String([.. Encoding.UTF8.GetBytes($"{Username}:"), .. octets])}";

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Send the octets the given AuthorizationKey stands for.
        /// </summary>
        /// <param name="Username">The identity of the charge point.</param>
        /// <param name="AuthorizationKey">The AuthorizationKey: 32 up to 40 hexadecimal digits, which are 16 up to 20 octets (security whitepaper, edition 3, A00.FR.205).</param>
        public AuthorizationKeyAuthentication(String  Username,
                                              String  AuthorizationKey)
        {

            // Never with the key itself: what is thrown ends up in a log.
            if (AuthorizationKey.Length is < 32 or > 40 ||
                AuthorizationKey.Length % 2 != 0        ||
               !AuthorizationKey.All(Char.IsAsciiHexDigit))
            {
                throw new ArgumentException("An AuthorizationKey whose octets are to be sent has to have 32 up to 40 hexadecimal digits, and an even number of them!", nameof(AuthorizationKey));
            }

            this.Username  = Username;
            this.octets    = Convert.FromHexString(AuthorizationKey);

        }

        #endregion


        #region (override) ToString()

        /// <summary>
        /// Return a text representation of this object, without the key.
        /// </summary>
        public override String ToString()

            => $"'{Username}' with the octets of its AuthorizationKey";

        #endregion

    }

}
