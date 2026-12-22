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

using System.Text;
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6
{

    /// <summary>
    /// The public key of a meter in the form of the OCA paper "Signed Meter Values in OCPP"
    /// v1.0 (2025-02-10), as in the publicKey of a signed meter value and in the configuration
    /// keys MeterPublicKey[ConnectorId]: the base64 of the colon-separated text
    /// "oca:&lt;encoding&gt;:&lt;content-type&gt;:&lt;printed public key&gt;", with the encoding
    /// "base16" (hex, case-insensitive; non-hex characters and a 0x prefix are ignored) or
    /// "base64", and the content type "asn1" (a DER encoded SubjectPublicKeyInfo).
    /// </summary>
    /// <example>
    /// The hex SubjectPublicKeyInfo "3056..." is "oca:base16:asn1:3056...", sent as the base64
    /// of that text.
    /// </example>
    public static class OCAPublicKey
    {

        #region Data

        /// <summary>
        /// The first part of the colon-separated text of the paper.
        /// </summary>
        public const            String  Prefix              = "oca";

        /// <summary>
        /// The encoding of the printed public key as hex.
        /// </summary>
        public const            String  Base16              = "base16";

        /// <summary>
        /// The encoding of the printed public key as base64.
        /// </summary>
        public const            String  Base64              = "base64";

        /// <summary>
        /// The content type of a DER encoded SubjectPublicKeyInfo.
        /// </summary>
        public const            String  ASN1                = "asn1";

        // A 0x at the start or after a character that is not hex, as in "0x30 0x56":
        // it is taken away before the characters that are not hex, or its 0 would stay.
        private static readonly Regex   hexPrefix           = new ("(?<![0-9A-Fa-f])0[xX]", RegexOptions.Compiled);
        private static readonly Regex   notHex              = new ("[^0-9A-Fa-f]",          RegexOptions.Compiled);

        #endregion


        #region Encode   (HexSubjectPublicKeyInfo)

        /// <summary>
        /// The OCA form of the given hex encoded SubjectPublicKeyInfo: the base64 of
        /// "oca:base16:asn1:" and the hex, as it is given.
        /// </summary>
        /// <param name="HexSubjectPublicKeyInfo">The hex encoded DER of a SubjectPublicKeyInfo.</param>
        public static String Encode(String HexSubjectPublicKeyInfo)

            => Convert.ToBase64String(
                   Encoding.UTF8.GetBytes(
                       $"{Prefix}:{Base16}:{ASN1}:{HexSubjectPublicKeyInfo.Trim()}"
                   )
               );

        #endregion

        #region TryDecode(Value, out HexSubjectPublicKeyInfo)

        /// <summary>
        /// Try to read the given public key in the OCA form: the base64 of
        /// "oca:base16:asn1:&lt;hex&gt;" or "oca:base64:asn1:&lt;base64&gt;".
        /// </summary>
        /// <param name="Value">A public key in the OCA form, e.g. the publicKey of a signed meter value.</param>
        /// <param name="HexSubjectPublicKeyInfo">The SubjectPublicKeyInfo as upper case hex, without separators.</param>
        public static Boolean TryDecode(String?                               Value,
                                        [NotNullWhen(true)] out String?       HexSubjectPublicKeyInfo)
        {

            HexSubjectPublicKeyInfo = null;

            if (String.IsNullOrWhiteSpace(Value))
                return false;

            String text;

            try
            {
                text = Encoding.UTF8.GetString(Convert.FromBase64String(Value.Trim()));
            }
            catch
            {
                return false;
            }

            // The printed key may have colons of its own, as hex often is printed: "30:56:...".
            var parts = text.Split(':', 4);

            if (parts.Length != 4                                                           ||
                !String.Equals(parts[0].Trim(), Prefix, StringComparison.OrdinalIgnoreCase) ||
                !String.Equals(parts[2].Trim(), ASN1,   StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var encoding  = parts[1].Trim();
            var printed   = parts[3];

            if (String.Equals(encoding, Base16, StringComparison.OrdinalIgnoreCase))
            {

                var hex = notHex.Replace(hexPrefix.Replace(printed, ""), "").ToUpperInvariant();

                if (hex.Length == 0 || hex.Length % 2 != 0)
                    return false;

                HexSubjectPublicKeyInfo = hex;
                return true;

            }

            if (String.Equals(encoding, Base64, StringComparison.OrdinalIgnoreCase))
            {

                try
                {

                    var bytes = Convert.FromBase64String(printed.Trim());

                    if (bytes.Length == 0)
                        return false;

                    HexSubjectPublicKeyInfo = Convert.ToHexString(bytes);
                    return true;

                }
                catch
                {
                    return false;
                }

            }

            return false;

        }

        #endregion

    }

}
