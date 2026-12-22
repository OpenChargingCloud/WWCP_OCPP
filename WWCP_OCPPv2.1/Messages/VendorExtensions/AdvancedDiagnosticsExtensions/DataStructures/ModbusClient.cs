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

using System.Diagnostics.CodeAnalysis;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// Whom a charging station showed its meter during a QueryModbus: the
    /// certificate or login it signed in with - never a password or a secret.
    /// </summary>
    /// <remarks>
    /// The way it signed in and the method are text, so that a value a newer
    /// charging station knows is passed on and not refused (white paper
    /// "QueryModbus", section 4).
    /// </remarks>
    public sealed class ModbusClient : IEquatable<ModbusClient>
    {

        #region Properties

        /// <summary>
        /// Configured, Named (the request's identity), Ephemeral or None.
        /// </summary>
        public String           Credentials    { get; }

        /// <summary>
        /// Certificate, Password, TOTP, SSHKey or None.
        /// </summary>
        public String           Method         { get; }

        /// <summary>
        /// The login, over a WebSocket or SSH.
        /// </summary>
        public String?          Login          { get; }

        /// <summary>
        /// The id of the TLS identity shown; null for an ephemeral one.
        /// </summary>
        public String?          Identity       { get; }

        /// <summary>
        /// The SunSpec role in the certificate shown; null where it carries none.
        /// </summary>
        public String?          Role           { get; }

        /// <summary>
        /// The SHA-256 fingerprint of the certificate or of the SSH public key shown.
        /// </summary>
        public String?          Fingerprint    { get; }

        /// <summary>
        /// The end of the validity of the certificate shown.
        /// </summary>
        public DateTimeOffset?  NotAfter       { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new description of whom a charging station showed its meter.
        /// </summary>
        /// <param name="Credentials">Configured, Named, Ephemeral or None.</param>
        /// <param name="Method">Certificate, Password, TOTP, SSHKey or None.</param>
        /// <param name="Login">The login, over a WebSocket or SSH.</param>
        /// <param name="Identity">The id of the TLS identity shown.</param>
        /// <param name="Role">The SunSpec role in the certificate shown.</param>
        /// <param name="Fingerprint">The SHA-256 fingerprint of the certificate or of the SSH public key shown.</param>
        /// <param name="NotAfter">The end of the validity of the certificate shown.</param>
        public ModbusClient(String           Credentials,
                            String           Method,
                            String?          Login         = null,
                            String?          Identity      = null,
                            String?          Role          = null,
                            String?          Fingerprint   = null,
                            DateTimeOffset?  NotAfter      = null)
        {

            this.Credentials  = Credentials;
            this.Method       = Method;
            this.Login        = Login;
            this.Identity     = Identity;
            this.Role         = Role;
            this.Fingerprint  = Fingerprint;
            this.NotAfter     = NotAfter;

            unchecked
            {

                hashCode =  this.Credentials. GetHashCode()       * 17 ^
                            this.Method.      GetHashCode()       * 13 ^
                           (this.Login?.      GetHashCode() ?? 0) * 11 ^
                           (this.Identity?.   GetHashCode() ?? 0) *  7 ^
                           (this.Role?.       GetHashCode() ?? 0) *  5 ^
                           (this.Fingerprint is not null ? StringComparer.OrdinalIgnoreCase.GetHashCode(this.Fingerprint) : 0) *  3 ^
                           (this.NotAfter?.   GetHashCode() ?? 0);

            }

        }

        #endregion


        #region (static) TryParse(JSON, out ModbusClient, out ErrorResponse)

        /// <summary>
        /// Try to parse the given JSON representation of whom a charging station
        /// showed its meter.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="ModbusClient">The parsed description.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                                 JSON,
                                       [NotNullWhen(true)]  out ModbusClient?  ModbusClient,
                                       [NotNullWhen(false)] out String?        ErrorResponse)
        {

            ModbusClient = null;

            try
            {

                if (!JSON.ParseMandatoryText("credentials",  "way of signing in",  out var    credentials,  out ErrorResponse) ||
                    !JSON.ParseMandatoryText("method",       "sign-in method",     out var    method,       out ErrorResponse))
                {
                    return false;
                }

                if (!TryParseOptionalText(JSON, "login",        out var login,        out ErrorResponse) ||
                    !TryParseOptionalText(JSON, "identity",     out var identity,     out ErrorResponse) ||
                    !TryParseOptionalText(JSON, "role",         out var role,         out ErrorResponse) ||
                    !TryParseOptionalText(JSON, "fingerprint",  out var fingerprint,  out ErrorResponse))
                {
                    return false;
                }

                // A timestamp, which JObject.Parse may already have read as a date.
                if (JSON.ParseOptional("notAfter",
                                       "end of the validity",
                                       out DateTimeOffset? notAfter,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                ModbusClient = new ModbusClient(credentials,
                                                method,
                                                login,
                                                identity,
                                                role,
                                                fingerprint,
                                                notAfter);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ErrorResponse = "The given JSON representation of whom a meter was shown is invalid: " + e.Message;
                return false;
            }

            static Boolean TryParseOptionalText(JObject JSON, String Key, out String? Text, [NotNullWhen(false)] out String? ErrorResponse)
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

        }

        #endregion

        #region ToJSON()

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        public JObject ToJSON()

            => JSONObject.Create(

                         new JProperty("credentials",  Credentials),
                         new JProperty("method",       Method),

                   Login       is not null ? new JProperty("login",        Login)                    : null,
                   Identity    is not null ? new JProperty("identity",     Identity)                 : null,
                   Role        is not null ? new JProperty("role",         Role)                     : null,
                   Fingerprint is not null ? new JProperty("fingerprint",  Fingerprint)              : null,
                   NotAfter.HasValue       ? new JProperty("notAfter",     NotAfter.Value.ToISO8601()) : null

               );

        #endregion

        #region (static) TryParseCBOR(CBOR, out ModbusClient, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of whom a charging station
        /// showed its meter.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="ModbusClient">The description.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                               CBOR,
                                           [NotNullWhen(true)]  out ModbusClient?  ModbusClient,
                                           [NotNullWhen(false)] out String?        ErrorResponse)
        {

            ModbusClient = null;

            try
            {

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of whom a meter was shown is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("credentials",  "way of signing in",  out var credentials,  out ErrorResponse) ||
                    !CBOR.ParseMandatoryText("method",       "sign-in method",     out var method,       out ErrorResponse))
                {
                    return false;
                }

                String? login = null, identity = null, role = null, fingerprint = null;

                foreach (var (key, assign) in new (String, Action<String?>)[] {
                                                  ("login",        text => login        = text),
                                                  ("identity",     text => identity     = text),
                                                  ("role",         text => role         = text),
                                                  ("fingerprint",  text => fingerprint  = text)
                                              })
                {

                    CBOR.ParseOptionalText(key, key, out var text, out ErrorResponse);

                    if (ErrorResponse is not null)
                        return false;

                    assign(text);

                }

                CBOR.ParseOptionalValue("notAfter",
                                        "end of the validity",
                                        OCPPCBORExtensions.TryParseTimestamp,
                                        out DateTimeOffset? notAfter,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                ModbusClient = new ModbusClient(credentials,
                                                method,
                                                login,
                                                identity,
                                                role,
                                                fingerprint,
                                                notAfter);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ErrorResponse = "The given CBOR representation of whom a meter was shown is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR()

        /// <summary>
        /// Return the CBOR representation of this object: the keys of its JSON
        /// object, and its values as what they are.
        /// </summary>
        public CBORValue ToCBOR()

            => OCPPCBORExtensions.Map(
                   ("credentials",  CBORValue.FromText(Credentials)),
                   ("method",       CBORValue.FromText(Method)),
                   ("login",        OCPPCBORExtensions.Text(Login)),
                   ("identity",     OCPPCBORExtensions.Text(Identity)),
                   ("role",         OCPPCBORExtensions.Text(Role)),
                   ("fingerprint",  OCPPCBORExtensions.Text(Fingerprint)),
                   ("notAfter",     NotAfter?.ToCBOR())
               );

        #endregion


        #region IEquatable<ModbusClient> Members

        /// <summary>
        /// Compares two descriptions for equality.
        /// </summary>
        /// <param name="Object">A description to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is ModbusClient modbusClient &&
                   Equals(modbusClient);

        /// <summary>
        /// Compares two descriptions for equality.
        /// </summary>
        /// <param name="ModbusClient">A description to compare with.</param>
        public Boolean Equals(ModbusClient? ModbusClient)

            => ModbusClient is not null &&

               String.Equals(Credentials,  ModbusClient.Credentials,  StringComparison.Ordinal) &&
               String.Equals(Method,       ModbusClient.Method,       StringComparison.Ordinal) &&
               String.Equals(Login,        ModbusClient.Login,        StringComparison.Ordinal) &&
               String.Equals(Identity,     ModbusClient.Identity,     StringComparison.Ordinal) &&
               String.Equals(Role,         ModbusClient.Role,         StringComparison.Ordinal) &&
               String.Equals(Fingerprint,  ModbusClient.Fingerprint,  StringComparison.OrdinalIgnoreCase) &&
               NotAfter == ModbusClient.NotAfter;

        #endregion

        #region (override) GetHashCode()

        private readonly Int32 hashCode;

        /// <summary>
        /// Return the hash code of this object.
        /// </summary>
        public override Int32 GetHashCode()
            => hashCode;

        #endregion

        #region (override) ToString()

        /// <summary>
        /// Return a text representation of this object.
        /// </summary>
        public override String ToString()

            => String.Concat(
                   Credentials,
                   " ",
                   Method,
                   Identity is not null ? $" '{Identity}'"      : "",
                   Login    is not null ? $" as {Login}"        : "",
                   Role     is not null ? $" ({Role})"          : ""
               );

        #endregion

    }

}
