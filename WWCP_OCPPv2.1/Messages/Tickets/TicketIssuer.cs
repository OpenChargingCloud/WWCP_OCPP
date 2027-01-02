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

using System.Diagnostics.CodeAnalysis;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// A ticket issuer of an EMSP, whose ticket signatures a charging station believes,
    /// as SetTicketIssuers names it (white paper "Charging Tickets", section 10).
    /// </summary>
    /// <param name="Algorithm">The signature algorithm of the issuer, e.g. "ML-DSA-44-Ed25519" or "ES256".</param>
    /// <param name="KeyId">The key identification: the SHA-256 of the certificate, as hex.</param>
    /// <param name="PEM">The certificate of the issuer, as PEM.</param>
    public sealed record TicketIssuer(String  Algorithm,
                                      String  KeyId,
                                      String  PEM)
    {

        /// <summary>
        /// Try to parse the given JSON representation of a ticket issuer.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="TicketIssuer">The parsed ticket issuer.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                                 JSON,
                                       [NotNullWhen(true)]  out TicketIssuer?  TicketIssuer,
                                       [NotNullWhen(false)] out String?        ErrorResponse)
        {

            TicketIssuer = null;

            if (JSON["algorithm"]?.Value<String>() is not String algorithm || algorithm.Trim().Length == 0)
            {
                ErrorResponse = "A ticket issuer needs its 'algorithm'!";
                return false;
            }

            if (JSON["kid"]?.Value<String>() is not String keyId || keyId.Trim().Length == 0)
            {
                ErrorResponse = "A ticket issuer needs its 'kid'!";
                return false;
            }

            if (JSON["pem"]?.Value<String>() is not String pem || pem.Trim().Length == 0)
            {
                ErrorResponse = "A ticket issuer needs its 'pem'!";
                return false;
            }

            TicketIssuer   = new TicketIssuer(algorithm.Trim(), keyId.Trim(), pem.Trim());
            ErrorResponse  = null;
            return true;

        }

        /// <summary>
        /// The JSON representation of this ticket issuer.
        /// </summary>
        public JObject ToJSON()

            => new (
                   new JProperty("algorithm",  Algorithm),
                   new JProperty("kid",        KeyId),
                   new JProperty("pem",        PEM)
               );

        /// <summary>
        /// Try to read the given CBOR representation of a ticket issuer - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="TicketIssuer">The ticket issuer.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                               CBOR,
                                           [NotNullWhen(true)]  out TicketIssuer?  TicketIssuer,
                                           [NotNullWhen(false)] out String?        ErrorResponse)
        {

            TicketIssuer = null;

            if (CBOR.Kind != CBORValueKind.Map)
            {
                ErrorResponse = "The given CBOR representation of a ticket issuer is not a map!";
                return false;
            }

            if (!CBOR.ParseMandatoryText("algorithm", "signature algorithm", out var algorithm, out ErrorResponse) ||
                algorithm.Trim().Length == 0)
            {
                ErrorResponse = "A ticket issuer needs its 'algorithm'!";
                return false;
            }

            if (!CBOR.ParseMandatoryText("kid", "key identification", out var keyId, out ErrorResponse) ||
                keyId.Trim().Length == 0)
            {
                ErrorResponse = "A ticket issuer needs its 'kid'!";
                return false;
            }

            if (!CBOR.ParseMandatoryText("pem", "certificate", out var pem, out ErrorResponse) ||
                pem.Trim().Length == 0)
            {
                ErrorResponse = "A ticket issuer needs its 'pem'!";
                return false;
            }

            TicketIssuer   = new TicketIssuer(algorithm.Trim(), keyId.Trim(), pem.Trim());
            ErrorResponse  = null;
            return true;

        }

        /// <summary>
        /// The CBOR representation of this ticket issuer: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        public CBORValue ToCBOR()

            => OCPPCBORExtensions.Map(
                   ("algorithm",  CBORValue.FromText(Algorithm)),
                   ("kid",        CBORValue.FromText(KeyId)),
                   ("pem",        CBORValue.FromText(PEM))
               );

    }

}
