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
    /// What a charging station made of its meter during a QueryModbus: the
    /// certificate or host key it showed, and the verdict.
    /// </summary>
    /// <remarks>
    /// The verdict is text: over TLS one of the values of
    /// ModbusTLSClientController.CertificateStatus, over SSH Accepted, Learned,
    /// Recorded, Tolerated, PinMismatch, Awaiting or WeakAlgorithms (white paper
    /// "QueryModbus", section 3) - so that a verdict a newer charging station
    /// knows is passed on and not refused.
    /// </remarks>
    public sealed class ModbusMeterAuthentication : IEquatable<ModbusMeterAuthentication>
    {

        #region Properties

        /// <summary>
        /// Whether the charging station went ahead with the meter.
        /// </summary>
        public Boolean  Accepted                  { get; }

        /// <summary>
        /// The verdict.
        /// </summary>
        public String   Status                    { get; }

        /// <summary>
        /// The SHA-256 fingerprint of the certificate the meter showed.
        /// </summary>
        public String?  CertificateFingerprint    { get; }

        /// <summary>
        /// The SHA-256 fingerprint of the root CA its chain ended at.
        /// </summary>
        public String?  RootFingerprint           { get; }

        /// <summary>
        /// The SHA-256 fingerprint of the SSH host key the meter showed.
        /// </summary>
        public String?  HostKeyFingerprint        { get; }

        /// <summary>
        /// The TLS version of the connection, e.g. TLSv1.3.
        /// </summary>
        public String?  TLSVersion                { get; }

        /// <summary>
        /// The cipher suite of the connection.
        /// </summary>
        public String?  CipherSuite               { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new verdict on a meter.
        /// </summary>
        /// <param name="Accepted">Whether the charging station went ahead with the meter.</param>
        /// <param name="Status">The verdict.</param>
        /// <param name="CertificateFingerprint">The SHA-256 fingerprint of the certificate the meter showed.</param>
        /// <param name="RootFingerprint">The SHA-256 fingerprint of the root CA its chain ended at.</param>
        /// <param name="HostKeyFingerprint">The SHA-256 fingerprint of the SSH host key the meter showed.</param>
        /// <param name="TLSVersion">The TLS version of the connection.</param>
        /// <param name="CipherSuite">The cipher suite of the connection.</param>
        public ModbusMeterAuthentication(Boolean  Accepted,
                                         String   Status,
                                         String?  CertificateFingerprint   = null,
                                         String?  RootFingerprint          = null,
                                         String?  HostKeyFingerprint       = null,
                                         String?  TLSVersion               = null,
                                         String?  CipherSuite              = null)
        {

            this.Accepted                = Accepted;
            this.Status                  = Status;
            this.CertificateFingerprint  = CertificateFingerprint;
            this.RootFingerprint         = RootFingerprint;
            this.HostKeyFingerprint      = HostKeyFingerprint;
            this.TLSVersion              = TLSVersion;
            this.CipherSuite             = CipherSuite;

            unchecked
            {

                hashCode =  this.Accepted.               GetHashCode()       * 17 ^
                            this.Status.                 GetHashCode()       * 13 ^
                           (this.CertificateFingerprint is not null ? StringComparer.OrdinalIgnoreCase.GetHashCode(this.CertificateFingerprint) : 0) * 11 ^
                           (this.RootFingerprint        is not null ? StringComparer.OrdinalIgnoreCase.GetHashCode(this.RootFingerprint)        : 0) *  7 ^
                           (this.HostKeyFingerprint?.    GetHashCode() ?? 0) *  5 ^
                           (this.TLSVersion?.            GetHashCode() ?? 0) *  3 ^
                           (this.CipherSuite?.           GetHashCode() ?? 0);

            }

        }

        #endregion


        #region (static) TryParse(JSON, out ModbusMeterAuthentication, out ErrorResponse)

        /// <summary>
        /// Try to parse the given JSON representation of a verdict on a meter.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="ModbusMeterAuthentication">The parsed verdict.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                                              JSON,
                                       [NotNullWhen(true)]  out ModbusMeterAuthentication?  ModbusMeterAuthentication,
                                       [NotNullWhen(false)] out String?                     ErrorResponse)
        {

            ModbusMeterAuthentication = null;

            try
            {

                if (!JSON.ParseMandatoryText("status", "verdict", out var    status, out ErrorResponse))
                    return false;

                if (JSON["accepted"] is not JValue { Type: JTokenType.Boolean } accepted)
                {
                    ErrorResponse = "Whether the meter was believed must be a boolean!";
                    return false;
                }

                if (!TryParseOptionalText(JSON, "certificateFingerprint",  out var certificateFingerprint,  out ErrorResponse) ||
                    !TryParseOptionalText(JSON, "rootFingerprint",         out var rootFingerprint,         out ErrorResponse) ||
                    !TryParseOptionalText(JSON, "hostKeyFingerprint",      out var hostKeyFingerprint,      out ErrorResponse) ||
                    !TryParseOptionalText(JSON, "tlsVersion",              out var tlsVersion,              out ErrorResponse) ||
                    !TryParseOptionalText(JSON, "cipherSuite",             out var cipherSuite,             out ErrorResponse))
                {
                    return false;
                }

                ModbusMeterAuthentication = new ModbusMeterAuthentication(accepted.Value<Boolean>(),
                                                                          status,
                                                                          certificateFingerprint,
                                                                          rootFingerprint,
                                                                          hostKeyFingerprint,
                                                                          tlsVersion,
                                                                          cipherSuite);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ErrorResponse = "The given JSON representation of a verdict on a meter is invalid: " + e.Message;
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

                         new JProperty("accepted",                Accepted),
                         new JProperty("status",                  Status),

                   CertificateFingerprint is not null ? new JProperty("certificateFingerprint",  CertificateFingerprint) : null,
                   RootFingerprint        is not null ? new JProperty("rootFingerprint",         RootFingerprint)        : null,
                   HostKeyFingerprint     is not null ? new JProperty("hostKeyFingerprint",      HostKeyFingerprint)     : null,
                   TLSVersion             is not null ? new JProperty("tlsVersion",              TLSVersion)             : null,
                   CipherSuite            is not null ? new JProperty("cipherSuite",             CipherSuite)            : null

               );

        #endregion

        #region (static) TryParseCBOR(CBOR, out ModbusMeterAuthentication, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of a verdict on a meter.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="ModbusMeterAuthentication">The verdict.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                            CBOR,
                                           [NotNullWhen(true)]  out ModbusMeterAuthentication?  ModbusMeterAuthentication,
                                           [NotNullWhen(false)] out String?                     ErrorResponse)
        {

            ModbusMeterAuthentication = null;

            try
            {

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a verdict on a meter is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryBoolean("accepted",  "whether the meter was believed",  out var accepted,  out ErrorResponse) ||
                    !CBOR.ParseMandatoryText   ("status",    "verdict",                         out var status,    out ErrorResponse))
                {
                    return false;
                }

                String? certificateFingerprint = null, rootFingerprint = null, hostKeyFingerprint = null, tlsVersion = null, cipherSuite = null;

                foreach (var (key, assign) in new (String, Action<String?>)[] {
                                                  ("certificateFingerprint",  text => certificateFingerprint  = text),
                                                  ("rootFingerprint",         text => rootFingerprint         = text),
                                                  ("hostKeyFingerprint",      text => hostKeyFingerprint      = text),
                                                  ("tlsVersion",              text => tlsVersion              = text),
                                                  ("cipherSuite",             text => cipherSuite             = text)
                                              })
                {

                    CBOR.ParseOptionalText(key, key, out var text, out ErrorResponse);

                    if (ErrorResponse is not null)
                        return false;

                    assign(text);

                }

                ModbusMeterAuthentication = new ModbusMeterAuthentication(accepted,
                                                                          status,
                                                                          certificateFingerprint,
                                                                          rootFingerprint,
                                                                          hostKeyFingerprint,
                                                                          tlsVersion,
                                                                          cipherSuite);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ErrorResponse = "The given CBOR representation of a verdict on a meter is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR()

        /// <summary>
        /// Return the CBOR representation of this verdict: the keys of its JSON
        /// object, and its values as what they are.
        /// </summary>
        public CBORValue ToCBOR()

            => OCPPCBORExtensions.Map(
                   ("accepted",                CBORValue.FromBoolean(Accepted)),
                   ("status",                  CBORValue.FromText(Status)),
                   ("certificateFingerprint",  OCPPCBORExtensions.Text(CertificateFingerprint)),
                   ("rootFingerprint",         OCPPCBORExtensions.Text(RootFingerprint)),
                   ("hostKeyFingerprint",      OCPPCBORExtensions.Text(HostKeyFingerprint)),
                   ("tlsVersion",              OCPPCBORExtensions.Text(TLSVersion)),
                   ("cipherSuite",             OCPPCBORExtensions.Text(CipherSuite))
               );

        #endregion


        #region IEquatable<ModbusMeterAuthentication> Members

        /// <summary>
        /// Compares two verdicts for equality.
        /// </summary>
        /// <param name="Object">A verdict to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is ModbusMeterAuthentication modbusMeterAuthentication &&
                   Equals(modbusMeterAuthentication);

        /// <summary>
        /// Compares two verdicts for equality.
        /// </summary>
        /// <param name="ModbusMeterAuthentication">A verdict to compare with.</param>
        public Boolean Equals(ModbusMeterAuthentication? ModbusMeterAuthentication)

            => ModbusMeterAuthentication is not null &&

               Accepted == ModbusMeterAuthentication.Accepted &&
               String.Equals(Status,                 ModbusMeterAuthentication.Status,                 StringComparison.Ordinal) &&
               String.Equals(CertificateFingerprint, ModbusMeterAuthentication.CertificateFingerprint, StringComparison.OrdinalIgnoreCase) &&
               String.Equals(RootFingerprint,        ModbusMeterAuthentication.RootFingerprint,        StringComparison.OrdinalIgnoreCase) &&
               String.Equals(HostKeyFingerprint,     ModbusMeterAuthentication.HostKeyFingerprint,     StringComparison.Ordinal) &&
               String.Equals(TLSVersion,             ModbusMeterAuthentication.TLSVersion,             StringComparison.Ordinal) &&
               String.Equals(CipherSuite,            ModbusMeterAuthentication.CipherSuite,            StringComparison.Ordinal);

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

            => $"{Status}{(Accepted ? "" : ", not believed")}";

        #endregion

    }

}
