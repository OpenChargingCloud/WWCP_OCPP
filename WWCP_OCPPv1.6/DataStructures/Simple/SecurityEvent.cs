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

#region Usings

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6
{

    /// <summary>
    /// Extension methods for security events.
    /// </summary>
    public static class SecurityEventExtensions
    {

        /// <summary>
        /// Indicates whether this security event is null or empty.
        /// </summary>
        /// <param name="SecurityEvent">A security event.</param>
        public static Boolean IsNullOrEmpty(this SecurityEvent? SecurityEvent)
            => !SecurityEvent.HasValue || SecurityEvent.Value.IsNullOrEmpty;

        /// <summary>
        /// Indicates whether this security event is null or empty.
        /// </summary>
        /// <param name="SecurityEvent">A security event.</param>
        public static Boolean IsNotNullOrEmpty(this SecurityEvent? SecurityEvent)
            => SecurityEvent.HasValue && SecurityEvent.Value.IsNotNullOrEmpty;

    }


    /// <summary>
    /// A security event.
    /// </summary>
    public readonly struct SecurityEvent : IId,
                                           IEquatable<SecurityEvent>,
                                           IComparable<SecurityEvent>
    {

        #region Properties

        /// <summary>
        /// The security event.
        /// </summary>
        public String    Text           { get; }

        /// <summary>
        /// The optional description of the security event.
        /// </summary>
        public String?   Description    { get; }

        /// <summary>
        /// Whether the security event is critical.
        /// </summary>
        public Boolean?  IsCritical     { get; }


        /// <summary>
        /// Indicates whether this identification is null or empty.
        /// </summary>
        public Boolean IsNullOrEmpty
            => Text.IsNullOrEmpty();

        /// <summary>
        /// Indicates whether this identification is NOT null or empty.
        /// </summary>
        public Boolean IsNotNullOrEmpty
            => Text.IsNotNullOrEmpty();

        /// <summary>
        /// The length of the security event.
        /// </summary>
        public UInt64 Length
            => (UInt64) (Text?.Length ?? 0);

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new security event.
        /// </summary>
        /// <param name="Text">The string representation of the security event.</param>
        /// <param name="Description">An optional description of the security event.</param>
        /// <param name="IsCritical">Whether the security event is critical.</param>
        private SecurityEvent(String    Text,
                              String?   Description   = null,
                              Boolean?  IsCritical    = null)
        {

            this.Text         = Text;
            this.Description  = Description;
            this.IsCritical   = IsCritical;

        }

        #endregion


        #region (static) Parse   (Text)

        /// <summary>
        /// Parse the given string as a security event.
        /// </summary>
        /// <param name="Text">A text representation of a security event.</param>
        public static SecurityEvent Parse(String Text)
        {

            if (TryParse(Text, out var securityEvent))
                return securityEvent;

            throw new ArgumentException("Invalid text representation of a security event: '" + Text + "'!",
                                        nameof(Text));

        }

        #endregion

        #region (static) TryParse(Text)

        /// <summary>
        /// Try to parse the given text as a security event.
        /// </summary>
        /// <param name="Text">A text representation of a security event.</param>
        public static SecurityEvent? TryParse(String Text)
        {

            if (TryParse(Text, out var securityEvent))
                return securityEvent;

            return null;

        }

        #endregion

        #region (static) TryParse(Text, out SecurityEvent)

        /// <summary>
        /// Try to parse the given text as a security event.
        /// </summary>
        /// <param name="Text">A text representation of a security event.</param>
        /// <param name="SecurityEvent">The parsed security event.</param>
        public static Boolean TryParse(String Text, out SecurityEvent SecurityEvent)
        {

            Text = Text.Trim();

            if (Text.IsNotNullOrEmpty())
            {
                SecurityEvent = new SecurityEvent(Text);
                return true;
            }

            SecurityEvent = default;
            return false;

        }

        #endregion

        #region Clone

        /// <summary>
        /// Clone this security event.
        /// </summary>
        public SecurityEvent Clone

            => new (
                   new String(Text?.       ToCharArray()),
                   new String(Description?.ToCharArray()),
                   IsCritical
               );

        #endregion


        #region ToJSON(CustomSecurityEventSerializer = null)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomSecurityEventSerializer">A delegate to serialize security events.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<SecurityEvent>? CustomSecurityEventSerializer = null)
        {

            var json = JSONObject.Create(

                           new JProperty("text", Text),

                           Description is not null
                               ? new JProperty("description",  Description)
                               : null,

                           IsCritical.HasValue
                               ? new JProperty("isCritical",   IsCritical.Value)
                               : null

                       );

            return CustomSecurityEventSerializer is not null
                       ? CustomSecurityEventSerializer(this, json)
                       : json;

        }

        #endregion


        #region Statics

        /// <summary>
        /// The Charge Point firmware is updated.
        /// </summary>
        public readonly static SecurityEvent FirmwareUpdated                        = new ("FirmwareUpdated",
                                                                                           "The Charge Point firmware is updated.",
                                                                                            true);

        /// <summary>
        /// The authentication credentials provided by the Charge Point were rejected by the Central System.
        /// </summary>
        public readonly static SecurityEvent FailedToAuthenticateAtCentralSystem    = new ("FailedToAuthenticateAtCentralSystem",
                                                                                           "The authentication credentials provided by the Charge Point were rejected by the Central System.",
                                                                                            false);

        /// <summary>
        /// The authentication credentials provided by the Central System were rejected by the Charge Point.
        /// </summary>
        public readonly static SecurityEvent CentralSystemFailedToAuthenticate      = new ("CentralSystemFailedToAuthenticate",
                                                                                           "The authentication credentials provided by the Central System were rejected by the Charge Point.",
                                                                                            false);

        /// <summary>
        /// The system time on the Charge Point was changed.
        /// </summary>
        public readonly static SecurityEvent SettingSystemTime                      = new ("SettingSystemTime",
                                                                                           "The system time on the Charge Point was changed.",
                                                                                            true);

        /// <summary>
        /// The Charge Point has booted.
        /// </summary>
        public readonly static SecurityEvent StartupOfTheDevice                     = new ("StartupOfTheDevice",
                                                                                           "The Charge Point has booted.",
                                                                                            true);

        /// <summary>
        /// The Charge Point was rebooted or reset.
        /// </summary>
        public readonly static SecurityEvent ResetOrReboot                          = new ("ResetOrReboot",
                                                                                           "The Charge Point was rebooted or reset.",
                                                                                            true);

        /// <summary>
        /// The security log was cleared.
        /// </summary>
        public readonly static SecurityEvent SecurityLogWasCleared                  = new ("SecurityLogWasCleared",
                                                                                           "The security log was cleared.",
                                                                                            true);

        /// <summary>
        /// Security parameters, such as keys or the security profile used, were changed.
        /// </summary>
        public readonly static SecurityEvent ReconfigurationOfSecurityParameters    = new ("ReconfigurationOfSecurityParameters",
                                                                                           "Security parameters, such as keys or the security profile used, were changed.",
                                                                                            false);

        /// <summary>
        /// The Flash or RAM memory of the Charge Point is getting full.
        /// </summary>
        public readonly static SecurityEvent MemoryExhaustion                       = new ("MemoryExhaustion",
                                                                                           "The Flash or RAM memory of the Charge Point is getting full.",
                                                                                            true);

        /// <summary>
        /// The Charge Point has received messages that are not valid OCPP messages, if signed messages, signage invalid/incorrect.
        /// </summary>
        public readonly static SecurityEvent InvalidMessages                        = new ("InvalidMessages",
                                                                                           "The Charge Point has received messages that are not valid OCPP messages, if signed messages, signage invalid/incorrect.",
                                                                                            false);

        /// <summary>
        /// The Charge Point has received a replayed message (other than the Central System trying to resend a message because it there was for example a network problem).
        /// </summary>
        public readonly static SecurityEvent AttemptedReplayAttacks                 = new ("AttemptedReplayAttacks",
                                                                                           "The Charge Point has received a replayed message (other than the Central System trying to resend a message because it there was for example a network problem).",
                                                                                            false);

        /// <summary>
        /// The physical tamper detection sensor was triggered.
        /// </summary>
        public readonly static SecurityEvent TamperDetectionActivated               = new ("TamperDetectionActivated",
                                                                                           "The physical tamper detection sensor was triggered.",
                                                                                            true);

        /// <summary>
        /// The firmware signature is not valid.
        /// </summary>
        public readonly static SecurityEvent InvalidFirmwareSignature               = new ("InvalidFirmwareSignature",
                                                                                           "The firmware signature is not valid.",
                                                                                            false);

        /// <summary>
        /// The certificate used to verify the firmware signature is not valid.
        /// </summary>
        public readonly static SecurityEvent InvalidFirmwareSigningCertificate      = new ("InvalidFirmwareSigningCertificate",
                                                                                           "The certificate used to verify the firmware signature is not valid.",
                                                                                            false);

        /// <summary>
        /// The certificate that the Central System uses was not valid or could not be verified.
        /// </summary>
        public readonly static SecurityEvent InvalidCentralSystemCertificate        = new ("InvalidCentralSystemCertificate",
                                                                                           "The certificate that the Central System uses was not valid or could not be verified.",
                                                                                            false);

        /// <summary>
        /// The certificate sent to the Charge Point using the SignCertificate.conf message is not a valid certificate.
        /// </summary>
        public readonly static SecurityEvent InvalidChargePointCertificate          = new ("InvalidChargePointCertificate",
                                                                                           "The certificate sent to the Charge Point using the SignCertificate.conf message is not a valid certificate.",
                                                                                            false);

        /// <summary>
        /// The TLS version used by the Central System is lower than 1.2 and is not allowed by the security specification.
        /// </summary>
        public readonly static SecurityEvent InvalidTLSVersion                      = new ("InvalidTLSVersion",
                                                                                           "The TLS version used by the Central System is lower than 1.2 and is not allowed by the security specification.",
                                                                                            false);

        /// <summary>
        /// The Central System did only allow connections using TLS cipher suites that are not allowed by the security specification.
        /// </summary>
        public readonly static SecurityEvent InvalidTLSCipherSuite                  = new ("InvalidTLSCipherSuite",
                                                                                           "The Central System did only allow connections using TLS cipher suites that are not allowed by the security specification.",
                                                                                            false);

        /// <summary>
        /// A request carried no signature, and needed one (Signed OCPP Messages and Signer Roles, section 5.4).
        /// </summary>
        public readonly static SecurityEvent MessageSignatureMissing                = new ("MessageSignatureMissing",
                                                                                           "A request carried no signature, and needed one (Signed OCPP Messages and Signer Roles, section 5.4).",
                                                                                            true);

        /// <summary>
        /// A signature of a request did not hold: it was broken, signed another frame, or was of a format that is not accepted (Signed OCPP Messages and Signer Roles, section 5.4).
        /// </summary>
        public readonly static SecurityEvent MessageSignatureInvalid                = new ("MessageSignatureInvalid",
                                                                                           "A signature of a request did not hold: it was broken, signed another frame, or was of a format that is not accepted (Signed OCPP Messages and Signer Roles, section 5.4).",
                                                                                            true);

        /// <summary>
        /// The signatures of a request held, and no key behind them is known to this node (Signed OCPP Messages and Signer Roles, section 5.4).
        /// </summary>
        public readonly static SecurityEvent MessageSignerUnknown                   = new ("MessageSignerUnknown",
                                                                                           "The signatures of a request held, and no key behind them is known to this node (Signed OCPP Messages and Signer Roles, section 5.4).",
                                                                                            true);

        /// <summary>
        /// The signers of a request are known, and may not do what it asked for (Signed OCPP Messages and Signer Roles, section 5.4).
        /// </summary>
        public readonly static SecurityEvent MessageSignerNotAuthorized             = new ("MessageSignerNotAuthorized",
                                                                                           "The signers of a request are known, and may not do what it asked for (Signed OCPP Messages and Signer Roles, section 5.4).",
                                                                                            true);

        /// <summary>
        /// A signature of a request was seen before within its validity (Signed OCPP Messages and Signer Roles, section 5.4).
        /// </summary>
        public readonly static SecurityEvent MessageReplayed                        = new ("MessageReplayed",
                                                                                           "A signature of a request was seen before within its validity (Signed OCPP Messages and Signer Roles, section 5.4).",
                                                                                            true);

        /// <summary>
        /// A signature of a request was made too far in the future, or its validity had passed (Signed OCPP Messages and Signer Roles, section 5.4).
        /// </summary>
        public readonly static SecurityEvent MessageSignatureExpired                = new ("MessageSignatureExpired",
                                                                                           "A signature of a request was made too far in the future, or its validity had passed (Signed OCPP Messages and Signer Roles, section 5.4).",
                                                                                            true);

        /// <summary>
        /// The signer roles or the signature policy of the node were changed, over the network or at the node itself (Signed OCPP Messages and Signer Roles, section 5.4).
        /// </summary>
        public readonly static SecurityEvent RoleTableChanged                       = new ("RoleTableChanged",
                                                                                           "The signer roles or the signature policy of the node were changed, over the network or at the node itself (Signed OCPP Messages and Signer Roles, section 5.4).",
                                                                                            true);

        /// <summary>
        /// The legal group of time servers reached MaxErrors: the station keeps no legal time until a round of it produces a time again (Secure Time Synchronization, section 3.2.6).
        /// </summary>
        public readonly static SecurityEvent LegalTimeLimited                       = new ("LegalTimeLimited",
                                                                                           "The legal group of time servers reached MaxErrors: the station keeps no legal time until a round of it produces a time again (Secure Time Synchronization, section 3.2.6).",
                                                                                            true);

        /// <summary>
        /// A round of the legal group of time servers produced a time again after it had reached MaxErrors (Secure Time Synchronization, section 3.2.6).
        /// </summary>
        public readonly static SecurityEvent LegalTimeRestored                      = new ("LegalTimeRestored",
                                                                                           "A round of the legal group of time servers produced a time again after it had reached MaxErrors (Secure Time Synchronization, section 3.2.6).",
                                                                                            false);

        /// <summary>
        /// An NTS-KE or NTP-over-TLS handshake was refused: wrong name, untrusted chain, or a pin mismatch with OnPinMismatch = Refuse (Secure Time Synchronization, section 3.2.6).
        /// </summary>
        public readonly static SecurityEvent InvalidTimeServerCertificate           = new ("InvalidTimeServerCertificate",
                                                                                           "An NTS-KE or NTP-over-TLS handshake was refused: wrong name, untrusted chain, or a pin mismatch with OnPinMismatch = Refuse (Secure Time Synchronization, section 3.2.6).",
                                                                                            true);

        /// <summary>
        /// A time server was believed with another certificate or root CA than before (Secure Time Synchronization, section 3.2.6).
        /// </summary>
        public readonly static SecurityEvent TimeServerCertificateChanged           = new ("TimeServerCertificateChanged",
                                                                                           "A time server was believed with another certificate or root CA than before (Secure Time Synchronization, section 3.2.6).",
                                                                                            true);

        /// <summary>
        /// A time server was used despite a pin mismatch, as OnPinMismatch = Record or Accept says (Secure Time Synchronization, section 3.2.6).
        /// </summary>
        public readonly static SecurityEvent TimeServerPinMismatchTolerated         = new ("TimeServerPinMismatchTolerated",
                                                                                           "A time server was used despite a pin mismatch, as OnPinMismatch = Record or Accept says (Secure Time Synchronization, section 3.2.6).",
                                                                                            false);

        /// <summary>
        /// A time server over SSH showed a host key that neither a pin nor a CA vouches for, or an invalid host certificate (Secure Time Synchronization, section 3.2.6).
        /// </summary>
        public readonly static SecurityEvent InvalidTimeServerHostKey               = new ("InvalidTimeServerHostKey",
                                                                                           "A time server over SSH showed a host key that neither a pin nor a CA vouches for, or an invalid host certificate (Secure Time Synchronization, section 3.2.6).",
                                                                                            true);

        /// <summary>
        /// A time server over SSH was believed with another host key than before (Secure Time Synchronization, section 3.2.6).
        /// </summary>
        public readonly static SecurityEvent TimeServerHostKeyChanged               = new ("TimeServerHostKeyChanged",
                                                                                           "A time server over SSH was believed with another host key than before (Secure Time Synchronization, section 3.2.6).",
                                                                                            false);

        /// <summary>
        /// A time server over SSH was believed by another SSH host certificate of one of its CAs than before: a renewal, or another of its CAs (Secure Time Synchronization, section 3.2.6).
        /// </summary>
        public readonly static SecurityEvent TimeServerHostCertificateChanged       = new ("TimeServerHostCertificateChanged",
                                                                                           "A time server over SSH was believed by another SSH host certificate of one of its CAs than before: a renewal, or another of its CAs (Secure Time Synchronization, section 3.2.6).",
                                                                                            false);

        /// <summary>
        /// A time server over SSH did not take the station's key (Secure Time Synchronization, section 3.2.6).
        /// </summary>
        public readonly static SecurityEvent TimeServerAuthenticationFailed         = new ("TimeServerAuthenticationFailed",
                                                                                           "A time server over SSH did not take the station's key (Secure Time Synchronization, section 3.2.6).",
                                                                                            false);

        /// <summary>
        /// A TLS handshake with a name server was refused: wrong name, untrusted chain, no certificate, or a pin mismatch with OnPinMismatch = Refuse (Secure Name Resolution, section 3.1.4).
        /// </summary>
        public readonly static SecurityEvent InvalidNameServerCertificate           = new ("InvalidNameServerCertificate",
                                                                                           "A TLS handshake with a name server was refused: wrong name, untrusted chain, no certificate, or a pin mismatch with OnPinMismatch = Refuse (Secure Name Resolution, section 3.1.4).",
                                                                                            true);

        /// <summary>
        /// A name server was used despite a pin mismatch, as OnPinMismatch = Record or Accept says (Secure Name Resolution, section 3.1.4).
        /// </summary>
        public readonly static SecurityEvent NameServerPinMismatchTolerated         = new ("NameServerPinMismatchTolerated",
                                                                                           "A name server was used despite a pin mismatch, as OnPinMismatch = Record or Accept says (Secure Name Resolution, section 3.1.4).",
                                                                                            false);

        /// <summary>
        /// A name server was believed with another certificate or root CA than before (Secure Name Resolution, section 3.1.4).
        /// </summary>
        public readonly static SecurityEvent NameServerCertificateChanged           = new ("NameServerCertificateChanged",
                                                                                           "A name server was believed with another certificate or root CA than before (Secure Name Resolution, section 3.1.4).",
                                                                                            true);

        /// <summary>
        /// A name server over SSH showed a host key that neither a pin nor a CA vouches for, or an invalid host certificate (DNS-over-SSH, section 7.4).
        /// </summary>
        public readonly static SecurityEvent InvalidNameServerHostKey               = new ("InvalidNameServerHostKey",
                                                                                           "A name server over SSH showed a host key that neither a pin nor a CA vouches for, or an invalid host certificate (DNS-over-SSH, section 7.4).",
                                                                                            true);

        /// <summary>
        /// A name server over SSH was believed with another host key than before (DNS-over-SSH, section 7.4).
        /// </summary>
        public readonly static SecurityEvent NameServerHostKeyChanged               = new ("NameServerHostKeyChanged",
                                                                                           "A name server over SSH was believed with another host key than before (DNS-over-SSH, section 7.4).",
                                                                                            false);

        /// <summary>
        /// A name server over SSH was believed by another SSH host certificate of one of its CAs than before: a renewal, or another of its CAs (DNS-over-SSH, section 7.4).
        /// </summary>
        public readonly static SecurityEvent NameServerHostCertificateChanged       = new ("NameServerHostCertificateChanged",
                                                                                           "A name server over SSH was believed by another SSH host certificate of one of its CAs than before: a renewal, or another of its CAs (DNS-over-SSH, section 7.4).",
                                                                                            false);

        /// <summary>
        /// A name server over SSH did not take the station's key (DNS-over-SSH, section 7.4).
        /// </summary>
        public readonly static SecurityEvent NameServerAuthenticationFailed         = new ("NameServerAuthenticationFailed",
                                                                                           "A name server over SSH did not take the station's key (DNS-over-SSH, section 7.4).",
                                                                                            false);

        /// <summary>
        /// A name server refused a subscription of the station to a name (REFUSED, NOTAUTH): once per name server and name, not per attempt (DNS Push for OCPP, section 7.3).
        /// </summary>
        public readonly static SecurityEvent DNSPushRefused                         = new ("DNSPushRefused",
                                                                                           "A name server refused a subscription of the station to a name (REFUSED, NOTAUTH): once per name server and name, not per attempt (DNS Push for OCPP, section 7.3).",
                                                                                            false);

        /// <summary>
        /// A connection moved to another target of its name, make-before-break, after a pushed change removed the address it was connected to; the techInfo names the old and the new target (DNS Push in Operation, section 3.4).
        /// </summary>
        public readonly static SecurityEvent DNSPushMovedTarget                     = new ("DNSPushMovedTarget",
                                                                                           "A connection moved to another target of its name, make-before-break, after a pushed change removed the address it was connected to; the techInfo names the old and the new target (DNS Push in Operation, section 3.4).",
                                                                                            false);

        /// <summary>
        /// A connection did not move after a pushed change: the new target failed the checks of any connection, or refused it; the old connection stays. Once per target (DNS Push in Operation, section 3.4).
        /// </summary>
        public readonly static SecurityEvent DNSChangeMoveFailed                    = new ("DNSChangeMoveFailed",
                                                                                           "A connection did not move after a pushed change: the new target failed the checks of any connection, or refused it; the old connection stays. Once per target (DNS Push in Operation, section 3.4).",
                                                                                            false);

        /// <summary>
        /// All addresses of the name a connection was dialled through were removed: the connection stays as it is. Once per change (DNS Push in Operation, section 3.3).
        /// </summary>
        public readonly static SecurityEvent DNSChangeNoTarget                      = new ("DNSChangeNoTarget",
                                                                                           "All addresses of the name a connection was dialled through were removed: the connection stays as it is. Once per change (DNS Push in Operation, section 3.3).",
                                                                                            false);

        /// <summary>
        /// A connection reached its moves per hour (DNSMovesPerHour): further changes are taken at the next dial. Once per hour (DNS Push in Operation, section 3.3).
        /// </summary>
        public readonly static SecurityEvent DNSChangeMoveBudget                    = new ("DNSChangeMoveBudget",
                                                                                           "A connection reached its moves per hour (DNSMovesPerHour): further changes are taken at the next dial. Once per hour (DNS Push in Operation, section 3.3).",
                                                                                            false);

        /// <summary>
        /// A pushed change of a name in a zone the station validates (dns.validateZones) did not validate with DNSSEC, or could not be validated: no connection moved. Once per name (DNS Push in Operation, section 4.3).
        /// </summary>
        public readonly static SecurityEvent DNSChangeBogus                         = new ("DNSChangeBogus",
                                                                                           "A pushed change of a name in a zone the station validates (dns.validateZones) did not validate with DNSSEC, or could not be validated: no connection moved. Once per name (DNS Push in Operation, section 4.3).",
                                                                                            false);

        /// <summary>
        /// An ssh:// connection to a CSMS or another next hop is held to another host key than before, adopted from the SSHFP records of its server (SSH Host Key Fingerprints in the DNS, section 8).
        /// </summary>
        public readonly static SecurityEvent CsmsHostKeyChanged                     = new ("CsmsHostKeyChanged",
                                                                                           "An ssh:// connection to a CSMS or another next hop is held to another host key than before, adopted from the SSHFP records of its server (SSH Host Key Fingerprints in the DNS, section 8).",
                                                                                            false);

        /// <summary>
        /// An SSH peer is held to another host key than before, adopted from its SSHFP records (SSH Host Key Fingerprints in the DNS, section 8).
        /// </summary>
        public readonly static SecurityEvent SSHPeerHostKeyChanged                  = new ("SSHPeerHostKeyChanged",
                                                                                           "An SSH peer is held to another host key than before, adopted from its SSHFP records (SSH Host Key Fingerprints in the DNS, section 8).",
                                                                                            false);

        /// <summary>
        /// A file server over SFTP is held to another host key than before, adopted from its SSHFP records (SSH Host Key Fingerprints in the DNS, section 8).
        /// </summary>
        public readonly static SecurityEvent FileServerHostKeyChanged               = new ("FileServerHostKeyChanged",
                                                                                           "A file server over SFTP is held to another host key than before, adopted from its SSHFP records (SSH Host Key Fingerprints in the DNS, section 8).",
                                                                                            false);

        /// <summary>
        /// The certificate of an energy meter read over Modbus/TLS or over wss:// was refused: wrong name, untrusted chain, no certificate, or a pin mismatch with OnPinMismatch = Refuse (Secure Modbus, section 9.3).
        /// </summary>
        public readonly static SecurityEvent InvalidEnergyMeterCertificate          = new ("InvalidEnergyMeterCertificate",
                                                                                           "The certificate of an energy meter read over Modbus/TLS or over wss:// was refused: wrong name, untrusted chain, no certificate, or a pin mismatch with OnPinMismatch = Refuse (Secure Modbus, section 9.3).",
                                                                                            true);

        /// <summary>
        /// An energy meter was read despite a pin mismatch, as OnPinMismatch = Record or Accept says (Secure Modbus, section 9.3).
        /// </summary>
        public readonly static SecurityEvent EnergyMeterPinMismatchTolerated        = new ("EnergyMeterPinMismatchTolerated",
                                                                                           "An energy meter was read despite a pin mismatch, as OnPinMismatch = Record or Accept says (Secure Modbus, section 9.3).",
                                                                                            false);

        /// <summary>
        /// An energy meter was believed with another certificate or root CA than before (Secure Modbus, section 9.3).
        /// </summary>
        public readonly static SecurityEvent EnergyMeterCertificateChanged          = new ("EnergyMeterCertificateChanged",
                                                                                           "An energy meter was believed with another certificate or root CA than before (Secure Modbus, section 9.3).",
                                                                                            true);

        /// <summary>
        /// The charge point's connection was closed with 4000 (Superseded): a newer connection of its identity took its place, which is not the charge point's own where it has none (EVQI Transport, section 12.6).
        /// </summary>
        public readonly static SecurityEvent ConnectionSuperseded                   = new ("ConnectionSuperseded",
                                                                                           "The charge point's connection was closed with 4000 (Superseded): a newer connection of its identity took its place, which is not the charge point's own where it has none (EVQI Transport, section 12.6).",
                                                                                            true);

        /// <summary>
        /// The charge point was refused three times in a row - its WebSocket upgrade answered 409, its SSH HELLO refused with "connection-exists": another connection of its identity is alive (EVQI Transport, section 12.6).
        /// </summary>
        public readonly static SecurityEvent DuplicateIdentity                      = new ("DuplicateIdentity",
                                                                                           "The charge point was refused three times in a row - its WebSocket upgrade answered 409, its SSH HELLO refused with \"connection-exists\": another connection of its identity is alive (EVQI Transport, section 12.6).",
                                                                                            true);

        #endregion


        #region Operator overloading

        #region Operator == (SecurityEvent1, SecurityEvent2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="SecurityEvent1">A security event.</param>
        /// <param name="SecurityEvent2">Another security event.</param>
        /// <returns>true|false</returns>
        public static Boolean operator == (SecurityEvent SecurityEvent1,
                                           SecurityEvent SecurityEvent2)

            => SecurityEvent1.Equals(SecurityEvent2);

        #endregion

        #region Operator != (SecurityEvent1, SecurityEvent2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="SecurityEvent1">A security event.</param>
        /// <param name="SecurityEvent2">Another security event.</param>
        /// <returns>true|false</returns>
        public static Boolean operator != (SecurityEvent SecurityEvent1,
                                           SecurityEvent SecurityEvent2)

            => !SecurityEvent1.Equals(SecurityEvent2);

        #endregion

        #region Operator <  (SecurityEvent1, SecurityEvent2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="SecurityEvent1">A security event.</param>
        /// <param name="SecurityEvent2">Another security event.</param>
        /// <returns>true|false</returns>
        public static Boolean operator < (SecurityEvent SecurityEvent1,
                                          SecurityEvent SecurityEvent2)

            => SecurityEvent1.CompareTo(SecurityEvent2) < 0;

        #endregion

        #region Operator <= (SecurityEvent1, SecurityEvent2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="SecurityEvent1">A security event.</param>
        /// <param name="SecurityEvent2">Another security event.</param>
        /// <returns>true|false</returns>
        public static Boolean operator <= (SecurityEvent SecurityEvent1,
                                           SecurityEvent SecurityEvent2)

            => SecurityEvent1.CompareTo(SecurityEvent2) <= 0;

        #endregion

        #region Operator >  (SecurityEvent1, SecurityEvent2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="SecurityEvent1">A security event.</param>
        /// <param name="SecurityEvent2">Another security event.</param>
        /// <returns>true|false</returns>
        public static Boolean operator > (SecurityEvent SecurityEvent1,
                                          SecurityEvent SecurityEvent2)

            => SecurityEvent1.CompareTo(SecurityEvent2) > 0;

        #endregion

        #region Operator >= (SecurityEvent1, SecurityEvent2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="SecurityEvent1">A security event.</param>
        /// <param name="SecurityEvent2">Another security event.</param>
        /// <returns>true|false</returns>
        public static Boolean operator >= (SecurityEvent SecurityEvent1,
                                           SecurityEvent SecurityEvent2)

            => SecurityEvent1.CompareTo(SecurityEvent2) >= 0;

        #endregion

        #endregion

        #region IComparable<SecurityEvent> Members

        #region CompareTo(Object)

        /// <summary>
        /// Compares two security events.
        /// </summary>
        /// <param name="Object">A security event to compare with.</param>
        public Int32 CompareTo(Object? Object)

            => Object is SecurityEvent securityEvent
                   ? CompareTo(securityEvent)
                   : throw new ArgumentException("The given object is not a security event!",
                                                 nameof(Object));

        #endregion

        #region CompareTo(SecurityEvent)

        /// <summary>
        /// Compares two security events.
        /// </summary>
        /// <param name="SecurityEvent">A security event to compare with.</param>
        public Int32 CompareTo(SecurityEvent SecurityEvent)

            => String.Compare(Text,
                              SecurityEvent.Text,
                              StringComparison.Ordinal);

        #endregion

        #endregion

        #region IEquatable<SecurityEvent> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two security events for equality.
        /// </summary>
        /// <param name="Object">A security event to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is SecurityEvent securityEvent &&
                   Equals(securityEvent);

        #endregion

        #region Equals(SecurityEvent)

        /// <summary>
        /// Compares two security events for equality.
        /// </summary>
        /// <param name="SecurityEvent">A security event to compare with.</param>
        public Boolean Equals(SecurityEvent SecurityEvent)

            => String.Equals(Text,
                             SecurityEvent.Text,
                             StringComparison.Ordinal);

        #endregion

        #endregion

        #region (override) GetHashCode()

        /// <summary>
        /// Return the hash code of this object.
        /// </summary>
        public override Int32 GetHashCode()

            => Text?.GetHashCode() ?? 0;

        #endregion

        #region (override) ToString()

        /// <summary>
        /// Return a text representation of this object.
        /// </summary>
        public override String ToString()

            => Text ?? "";

        #endregion

    }

}
