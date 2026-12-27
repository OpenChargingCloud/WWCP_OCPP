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

using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// Extension methods for security event types.
    /// </summary>
    public static class SecurityEventTypeExtensions
    {

        /// <summary>
        /// Indicates whether this security event type is null or empty.
        /// </summary>
        /// <param name="SecurityEvent">A security event type.</param>
        public static Boolean IsNullOrEmpty(this SecurityEventType? SecurityEvent)
            => !SecurityEvent.HasValue || SecurityEvent.Value.IsNullOrEmpty;

        /// <summary>
        /// Indicates whether this security event type is null or empty.
        /// </summary>
        /// <param name="SecurityEvent">A security event type.</param>
        public static Boolean IsNotNullOrEmpty(this SecurityEventType? SecurityEvent)
            => SecurityEvent.HasValue && SecurityEvent.Value.IsNotNullOrEmpty;

    }


    /// <summary>
    /// A security event type.
    /// </summary>
    public readonly struct SecurityEventType : IId,
                                               IEquatable<SecurityEventType>,
                                               IComparable<SecurityEventType>
    {

        #region Properties

        /// <summary>
        /// The security event type.
        /// </summary>
        public String    Text           { get; }

        /// <summary>
        /// The optional description of the security event type.
        /// </summary>
        public String?   Description    { get; }

        /// <summary>
        /// Whether the security event type is critical.
        /// </summary>
        public Boolean?  IsCritical     { get; }


        /// <summary>
        /// Indicates whether this identification is null or empty.
        /// </summary>
        public readonly Boolean IsNullOrEmpty
            => Text.IsNullOrEmpty();

        /// <summary>
        /// Indicates whether this identification is NOT null or empty.
        /// </summary>
        public readonly Boolean IsNotNullOrEmpty
            => Text.IsNotNullOrEmpty();

        /// <summary>
        /// The length of the security event type.
        /// </summary>
        public readonly UInt64 Length
            => (UInt64) (Text?.Length ?? 0);

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new security event type.
        /// </summary>
        /// <param name="Text">The string representation of the security event type.</param>
        /// <param name="Description">An optional description of the security event type.</param>
        /// <param name="IsCritical">Whether the security event type is critical.</param>
        private SecurityEventType(String    Text,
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
        /// Parse the given string as a security event type.
        /// </summary>
        /// <param name="Text">A text representation of a security event type.</param>
        public static SecurityEventType Parse(String Text)
        {

            if (TryParse(Text, out var securityEventType))
                return securityEventType;

            throw new ArgumentException($"Invalid text representation of a security event type: '{Text}'!",
                                        nameof(Text));

        }

        #endregion

        #region (static) TryParse(Text)

        /// <summary>
        /// Try to parse the given text as a security event type.
        /// </summary>
        /// <param name="Text">A text representation of a security event type.</param>
        public static SecurityEventType? TryParse(String Text)
        {

            if (TryParse(Text, out var securityEventType))
                return securityEventType;

            return null;

        }

        #endregion

        #region (static) TryParse(Text, out SecurityEvent)

        /// <summary>
        /// Try to parse the given text as a security event type.
        /// </summary>
        /// <param name="Text">A text representation of a security event type.</param>
        /// <param name="SecurityEvent">The parsed security event type.</param>
        public static Boolean TryParse(String Text, out SecurityEventType SecurityEvent)
        {

            Text = Text.Trim();

            if (Text.IsNotNullOrEmpty())
            {
                SecurityEvent = new SecurityEventType(Text);
                return true;
            }

            SecurityEvent = default;
            return false;

        }

        #endregion

        #region Clone()

        /// <summary>
        /// Clone this security event type.
        /// </summary>
        public SecurityEventType Clone()

            => new (
                   Text.        CloneString(),
                   Description?.CloneString(),
                   IsCritical
               );

        #endregion


        #region ToJSON(CustomSecurityEventSerializer = null)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomSecurityEventSerializer">A delegate to serialize security event types.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<SecurityEventType>? CustomSecurityEventSerializer = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("text",          Text),

                           Description is not null
                               ? new JProperty("description",   Description)
                               : null,

                           IsCritical.HasValue
                               ? new JProperty("isCritical",    IsCritical.Value)
                               : null

                       );

            return CustomSecurityEventSerializer is not null
                       ? CustomSecurityEventSerializer(this, json)
                       : json;

        }

        #endregion

        #region ToCBOR(CustomSecurityEventSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this security event type: the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomSecurityEventSerializer">A delegate to serialize security event types.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<SecurityEventType>? CustomSecurityEventSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("text",         CBORValue.FromText(Text)),
                           ("description",  OCPPCBORExtensions.Text(Description)),
                           ("isCritical",   OCPPCBORExtensions.Flag(IsCritical))
                       );

            return CustomSecurityEventSerializer is not null
                       ? CustomSecurityEventSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Statics

        /// <summary>
        /// The Charge Point firmware is updated.
        /// </summary>
        public readonly static SecurityEventType FirmwareUpdated                        = new ("FirmwareUpdated",
                                                                                               "The Charge Point firmware is updated.",
                                                                                                true);

        /// <summary>
        /// The authentication credentials provided by the Charge Point were rejected by the Central System.
        /// </summary>
        public readonly static SecurityEventType FailedToAuthenticateAtCSMS             = new ("FailedToAuthenticateAtCsms",
                                                                                               "The authentication credentials provided by the Charge Point were rejected by the Central System.",
                                                                                                false);

        /// <summary>
        /// The authentication credentials provided by the Central System were rejected by the Charge Point.
        /// </summary>
        public readonly static SecurityEventType CSMSFailedToAuthenticate               = new ("CsmsFailedToAuthenticate",
                                                                                               "The authentication credentials provided by the Central System were rejected by the Charge Point.",
                                                                                                false);

        /// <summary>
        /// The system time on the Charge Point was changed.
        /// </summary>
        public readonly static SecurityEventType SettingSystemTime                      = new ("SettingSystemTime",
                                                                                               "The system time on the Charge Point was changed.",
                                                                                                true);

        /// <summary>
        /// The Charge Point has booted.
        /// </summary>
        public readonly static SecurityEventType StartupOfTheDevice                     = new ("StartupOfTheDevice",
                                                                                               "The Charge Point has booted.",
                                                                                                true);

        /// <summary>
        /// The Charge Point was rebooted or reset.
        /// </summary>
        public readonly static SecurityEventType ResetOrReboot                          = new ("ResetOrReboot",
                                                                                               "The Charge Point was rebooted or reset.",
                                                                                                true);

        /// <summary>
        /// The security log was cleared.
        /// </summary>
        public readonly static SecurityEventType SecurityLogWasCleared                  = new ("SecurityLogWasCleared",
                                                                                               "The security log was cleared.",
                                                                                                true);

        /// <summary>
        /// Security parameters, such as keys or the security profile used, were changed.
        /// </summary>
        public readonly static SecurityEventType ReconfigurationOfSecurityParameters    = new ("ReconfigurationOfSecurityParameters",
                                                                                               "Security parameters, such as keys or the security profile used, were changed.",
                                                                                                false);

        /// <summary>
        /// The Flash or RAM memory of the Charge Point is getting full.
        /// </summary>
        public readonly static SecurityEventType MemoryExhaustion                       = new ("MemoryExhaustion",
                                                                                               "The Flash or RAM memory of the Charge Point is getting full.",
                                                                                                true);

        /// <summary>
        /// The Charge Point has received messages that are not valid OCPP messages, if signed messages, signage invalid/incorrect.
        /// </summary>
        public readonly static SecurityEventType InvalidMessages                        = new ("InvalidMessages",
                                                                                               "The Charge Point has received messages that are not valid OCPP messages, if signed messages, signage invalid/incorrect.",
                                                                                                false);

        /// <summary>
        /// The Charge Point has received a replayed message (other than the Central System trying to resend a message because it there was for example a network problem).
        /// </summary>
        public readonly static SecurityEventType AttemptedReplayAttacks                 = new ("AttemptedReplayAttacks",
                                                                                               "The Charge Point has received a replayed message (other than the Central System trying to resend a message because it there was for example a network problem).",
                                                                                                false);

        /// <summary>
        /// The physical tamper detection sensor was triggered.
        /// </summary>
        public readonly static SecurityEventType TamperDetectionActivated               = new ("TamperDetectionActivated",
                                                                                               "The physical tamper detection sensor was triggered.",
                                                                                                true);

        /// <summary>
        /// The firmware signature is not valid.
        /// </summary>
        public readonly static SecurityEventType InvalidFirmwareSignature               = new ("InvalidFirmwareSignature",
                                                                                               "The firmware signature is not valid.",
                                                                                                false);

        /// <summary>
        /// The certificate used to verify the firmware signature is not valid.
        /// </summary>
        public readonly static SecurityEventType InvalidFirmwareSigningCertificate      = new ("InvalidFirmwareSigningCertificate",
                                                                                               "The certificate used to verify the firmware signature is not valid.",
                                                                                                false);

        /// <summary>
        /// The certificate that the Central System uses was not valid or could not be verified.
        /// </summary>
        public readonly static SecurityEventType InvalidCSMSCertificate                 = new ("InvalidCsmsCertificate",
                                                                                               "The certificate that the Central System uses was not valid or could not be verified.",
                                                                                                false);

        /// <summary>
        /// The certificate sent to the Charge Point using the SignCertificate.conf message is not a valid certificate.
        /// </summary>
        public readonly static SecurityEventType InvalidChargingStationCertificate      = new ("InvalidChargingStationCertificate",
                                                                                               "The certificate sent to the Charge Point using the SignCertificate.conf message is not a valid certificate.",
                                                                                                false);

        /// <summary>
        /// The Charging Station discarded the renewed client certificate, because it was unable to successfully establish a connection using it.
        /// </summary>
        public readonly static SecurityEventType DiscardedRenewedClientCertificate      = new ("DiscardedRenewedClientCertificate",
                                                                                               "The Charging Station discarded the renewed client certificate, because it was unable to successfully establish a connection using it.",
                                                                                                true);

        /// <summary>
        /// The TLS version used by the Central System is lower than 1.2 and is not allowed by the security specification.
        /// </summary>
        public readonly static SecurityEventType InvalidTLSVersion                      = new ("InvalidTLSVersion",
                                                                                               "The TLS version used by the Central System is lower than 1.2 and is not allowed by the security specification.",
                                                                                                false);

        /// <summary>
        /// The Central System did only allow connections using TLS cipher suites that are not allowed by the security specification.
        /// </summary>
        public readonly static SecurityEventType InvalidTLSCipherSuite                  = new ("InvalidTLSCipherSuite",
                                                                                               "The Central System did only allow connections using TLS cipher suites that are not allowed by the security specification.",
                                                                                                false);

        /// <summary>
        /// Successful login to the local maintenance interface.
        /// The techInfo should tell the user and the origin of the login: { 'user': '...', 'origin': '...' }.
        /// </summary>
        public readonly static SecurityEventType MaintenanceLoginAccepted               = new ("MaintenanceLoginAccepted",
                                                                                               "Successful login to the local maintenance interface.",
                                                                                                true);

        /// <summary>
        /// Failed login attempt to the local maintenance interface.
        /// The techInfo should tell the user and the origin of the login: { 'user': '...', 'origin': '...' }.
        /// </summary>
        public readonly static SecurityEventType MaintenanceLoginFailed                 = new ("MaintenanceLoginFailed",
                                                                                               "Failed login attempt to the local maintenance interface.",
                                                                                                true);

        /// <summary>
        /// A request carried no signature, and needed one (Signed OCPP Messages and Signer Roles, section 5.4).
        /// </summary>
        public readonly static SecurityEventType MessageSignatureMissing                = new ("MessageSignatureMissing",
                                                                                               "A request carried no signature, and needed one (Signed OCPP Messages and Signer Roles, section 5.4).",
                                                                                                true);

        /// <summary>
        /// A signature of a request did not hold: it was broken, signed another frame, or was of a format that is not accepted (Signed OCPP Messages and Signer Roles, section 5.4).
        /// </summary>
        public readonly static SecurityEventType MessageSignatureInvalid                = new ("MessageSignatureInvalid",
                                                                                               "A signature of a request did not hold: it was broken, signed another frame, or was of a format that is not accepted (Signed OCPP Messages and Signer Roles, section 5.4).",
                                                                                                true);

        /// <summary>
        /// The signatures of a request held, and no key behind them is known to this node (Signed OCPP Messages and Signer Roles, section 5.4).
        /// </summary>
        public readonly static SecurityEventType MessageSignerUnknown                   = new ("MessageSignerUnknown",
                                                                                               "The signatures of a request held, and no key behind them is known to this node (Signed OCPP Messages and Signer Roles, section 5.4).",
                                                                                                true);

        /// <summary>
        /// The signers of a request are known, and may not do what it asked for (Signed OCPP Messages and Signer Roles, section 5.4).
        /// </summary>
        public readonly static SecurityEventType MessageSignerNotAuthorized             = new ("MessageSignerNotAuthorized",
                                                                                               "The signers of a request are known, and may not do what it asked for (Signed OCPP Messages and Signer Roles, section 5.4).",
                                                                                                true);

        /// <summary>
        /// A signature of a request was seen before within its validity (Signed OCPP Messages and Signer Roles, section 5.4).
        /// </summary>
        public readonly static SecurityEventType MessageReplayed                        = new ("MessageReplayed",
                                                                                               "A signature of a request was seen before within its validity (Signed OCPP Messages and Signer Roles, section 5.4).",
                                                                                                true);

        /// <summary>
        /// A signature of a request was made too far in the future, or its validity had passed (Signed OCPP Messages and Signer Roles, section 5.4).
        /// </summary>
        public readonly static SecurityEventType MessageSignatureExpired                = new ("MessageSignatureExpired",
                                                                                               "A signature of a request was made too far in the future, or its validity had passed (Signed OCPP Messages and Signer Roles, section 5.4).",
                                                                                                true);

        /// <summary>
        /// The signer roles or the signature policy of the node were changed, over the network or at the node itself (Signed OCPP Messages and Signer Roles, section 5.4).
        /// </summary>
        public readonly static SecurityEventType RoleTableChanged                       = new ("RoleTableChanged",
                                                                                               "The signer roles or the signature policy of the node were changed, over the network or at the node itself (Signed OCPP Messages and Signer Roles, section 5.4).",
                                                                                                true);

        /// <summary>
        /// The legal group of time servers reached MaxErrors: the station keeps no legal time until a round of it produces a time again (Secure Time Synchronization, section 3.2.6).
        /// </summary>
        public readonly static SecurityEventType LegalTimeLimited                       = new ("LegalTimeLimited",
                                                                                               "The legal group of time servers reached MaxErrors: the station keeps no legal time until a round of it produces a time again (Secure Time Synchronization, section 3.2.6).",
                                                                                                true);

        /// <summary>
        /// A round of the legal group of time servers produced a time again after it had reached MaxErrors (Secure Time Synchronization, section 3.2.6).
        /// </summary>
        public readonly static SecurityEventType LegalTimeRestored                      = new ("LegalTimeRestored",
                                                                                               "A round of the legal group of time servers produced a time again after it had reached MaxErrors (Secure Time Synchronization, section 3.2.6).",
                                                                                                false);

        /// <summary>
        /// An NTS-KE or NTP-over-TLS handshake was refused: wrong name, untrusted chain, or a pin mismatch with OnPinMismatch = Refuse (Secure Time Synchronization, section 3.2.6).
        /// </summary>
        public readonly static SecurityEventType InvalidTimeServerCertificate           = new ("InvalidTimeServerCertificate",
                                                                                               "An NTS-KE or NTP-over-TLS handshake was refused: wrong name, untrusted chain, or a pin mismatch with OnPinMismatch = Refuse (Secure Time Synchronization, section 3.2.6).",
                                                                                                true);

        /// <summary>
        /// A time server was believed with another certificate or root CA than before (Secure Time Synchronization, section 3.2.6).
        /// </summary>
        public readonly static SecurityEventType TimeServerCertificateChanged           = new ("TimeServerCertificateChanged",
                                                                                               "A time server was believed with another certificate or root CA than before (Secure Time Synchronization, section 3.2.6).",
                                                                                                true);

        /// <summary>
        /// A time server was used despite a pin mismatch, as OnPinMismatch = Record or Accept says (Secure Time Synchronization, section 3.2.6).
        /// </summary>
        public readonly static SecurityEventType TimeServerPinMismatchTolerated         = new ("TimeServerPinMismatchTolerated",
                                                                                               "A time server was used despite a pin mismatch, as OnPinMismatch = Record or Accept says (Secure Time Synchronization, section 3.2.6).",
                                                                                                false);

        /// <summary>
        /// A time server over SSH showed a host key that neither a pin nor a CA vouches for, or an invalid host certificate (Secure Time Synchronization, section 3.2.6).
        /// </summary>
        public readonly static SecurityEventType InvalidTimeServerHostKey               = new ("InvalidTimeServerHostKey",
                                                                                               "A time server over SSH showed a host key that neither a pin nor a CA vouches for, or an invalid host certificate (Secure Time Synchronization, section 3.2.6).",
                                                                                                true);

        /// <summary>
        /// A time server over SSH was believed with another host key than before (Secure Time Synchronization, section 3.2.6).
        /// </summary>
        public readonly static SecurityEventType TimeServerHostKeyChanged               = new ("TimeServerHostKeyChanged",
                                                                                               "A time server over SSH was believed with another host key than before (Secure Time Synchronization, section 3.2.6).",
                                                                                                false);

        /// <summary>
        /// A time server over SSH was believed by another SSH host certificate of one of its CAs than before: a renewal, or another of its CAs (Secure Time Synchronization, section 3.2.6).
        /// </summary>
        public readonly static SecurityEventType TimeServerHostCertificateChanged       = new ("TimeServerHostCertificateChanged",
                                                                                               "A time server over SSH was believed by another SSH host certificate of one of its CAs than before: a renewal, or another of its CAs (Secure Time Synchronization, section 3.2.6).",
                                                                                                false);

        /// <summary>
        /// A time server over SSH did not take the station's key (Secure Time Synchronization, section 3.2.6).
        /// </summary>
        public readonly static SecurityEventType TimeServerAuthenticationFailed         = new ("TimeServerAuthenticationFailed",
                                                                                               "A time server over SSH did not take the station's key (Secure Time Synchronization, section 3.2.6).",
                                                                                                false);

        /// <summary>
        /// A TLS handshake with a name server was refused: wrong name, untrusted chain, no certificate, or a pin mismatch with OnPinMismatch = Refuse (Secure Name Resolution, section 3.1.4).
        /// </summary>
        public readonly static SecurityEventType InvalidNameServerCertificate           = new ("InvalidNameServerCertificate",
                                                                                               "A TLS handshake with a name server was refused: wrong name, untrusted chain, no certificate, or a pin mismatch with OnPinMismatch = Refuse (Secure Name Resolution, section 3.1.4).",
                                                                                                true);

        /// <summary>
        /// A name server was used despite a pin mismatch, as OnPinMismatch = Record or Accept says (Secure Name Resolution, section 3.1.4).
        /// </summary>
        public readonly static SecurityEventType NameServerPinMismatchTolerated         = new ("NameServerPinMismatchTolerated",
                                                                                               "A name server was used despite a pin mismatch, as OnPinMismatch = Record or Accept says (Secure Name Resolution, section 3.1.4).",
                                                                                                false);

        /// <summary>
        /// A name server was believed with another certificate or root CA than before (Secure Name Resolution, section 3.1.4).
        /// </summary>
        public readonly static SecurityEventType NameServerCertificateChanged           = new ("NameServerCertificateChanged",
                                                                                               "A name server was believed with another certificate or root CA than before (Secure Name Resolution, section 3.1.4).",
                                                                                                true);

        /// <summary>
        /// A name server over SSH showed a host key that neither a pin nor a CA vouches for, or an invalid host certificate (DNS-over-SSH, section 7.4).
        /// </summary>
        public readonly static SecurityEventType InvalidNameServerHostKey               = new ("InvalidNameServerHostKey",
                                                                                               "A name server over SSH showed a host key that neither a pin nor a CA vouches for, or an invalid host certificate (DNS-over-SSH, section 7.4).",
                                                                                                true);

        /// <summary>
        /// A name server over SSH was believed with another host key than before (DNS-over-SSH, section 7.4).
        /// </summary>
        public readonly static SecurityEventType NameServerHostKeyChanged               = new ("NameServerHostKeyChanged",
                                                                                               "A name server over SSH was believed with another host key than before (DNS-over-SSH, section 7.4).",
                                                                                                false);

        /// <summary>
        /// A name server over SSH was believed by another SSH host certificate of one of its CAs than before: a renewal, or another of its CAs (DNS-over-SSH, section 7.4).
        /// </summary>
        public readonly static SecurityEventType NameServerHostCertificateChanged       = new ("NameServerHostCertificateChanged",
                                                                                               "A name server over SSH was believed by another SSH host certificate of one of its CAs than before: a renewal, or another of its CAs (DNS-over-SSH, section 7.4).",
                                                                                                false);

        /// <summary>
        /// A name server over SSH did not take the station's key (DNS-over-SSH, section 7.4).
        /// </summary>
        public readonly static SecurityEventType NameServerAuthenticationFailed         = new ("NameServerAuthenticationFailed",
                                                                                               "A name server over SSH did not take the station's key (DNS-over-SSH, section 7.4).",
                                                                                                false);

        /// <summary>
        /// A name server refused a subscription of the station to a name (REFUSED, NOTAUTH): once per name server and name, not per attempt (DNS Push for OCPP, section 7.3).
        /// </summary>
        public readonly static SecurityEventType DNSPushRefused                         = new ("DNSPushRefused",
                                                                                               "A name server refused a subscription of the station to a name (REFUSED, NOTAUTH): once per name server and name, not per attempt (DNS Push for OCPP, section 7.3).",
                                                                                                false);

        /// <summary>
        /// A connection moved to another target of its name, make-before-break, after a pushed change removed the address it was connected to; the techInfo names the old and the new target (DNS Push in Operation, section 3.4).
        /// </summary>
        public readonly static SecurityEventType DNSPushMovedTarget                     = new ("DNSPushMovedTarget",
                                                                                               "A connection moved to another target of its name, make-before-break, after a pushed change removed the address it was connected to; the techInfo names the old and the new target (DNS Push in Operation, section 3.4).",
                                                                                                false);

        /// <summary>
        /// A connection did not move after a pushed change: the new target failed the checks of any connection, or refused it; the old connection stays. Once per target (DNS Push in Operation, section 3.4).
        /// </summary>
        public readonly static SecurityEventType DNSChangeMoveFailed                    = new ("DNSChangeMoveFailed",
                                                                                               "A connection did not move after a pushed change: the new target failed the checks of any connection, or refused it; the old connection stays. Once per target (DNS Push in Operation, section 3.4).",
                                                                                                false);

        /// <summary>
        /// All addresses of the name a connection was dialled through were removed: the connection stays as it is. Once per change (DNS Push in Operation, section 3.3).
        /// </summary>
        public readonly static SecurityEventType DNSChangeNoTarget                      = new ("DNSChangeNoTarget",
                                                                                               "All addresses of the name a connection was dialled through were removed: the connection stays as it is. Once per change (DNS Push in Operation, section 3.3).",
                                                                                                false);

        /// <summary>
        /// A connection reached its moves per hour (DNSMovesPerHour): further changes are taken at the next dial. Once per hour (DNS Push in Operation, section 3.3).
        /// </summary>
        public readonly static SecurityEventType DNSChangeMoveBudget                    = new ("DNSChangeMoveBudget",
                                                                                               "A connection reached its moves per hour (DNSMovesPerHour): further changes are taken at the next dial. Once per hour (DNS Push in Operation, section 3.3).",
                                                                                                false);

        /// <summary>
        /// A pushed change of a name in a zone the station validates (DNSClientController.ValidateZones) did not validate with DNSSEC, or could not be validated: no connection moved. Once per name (DNS Push in Operation, section 4.3).
        /// </summary>
        public readonly static SecurityEventType DNSChangeBogus                         = new ("DNSChangeBogus",
                                                                                               "A pushed change of a name in a zone the station validates (DNSClientController.ValidateZones) did not validate with DNSSEC, or could not be validated: no connection moved. Once per name (DNS Push in Operation, section 4.3).",
                                                                                                false);

        /// <summary>
        /// An ssh:// connection to a CSMS or another next hop is held to another host key than before, adopted from the SSHFP records of its server (SSH Host Key Fingerprints in the DNS, section 8).
        /// </summary>
        public readonly static SecurityEventType CsmsHostKeyChanged                     = new ("CsmsHostKeyChanged",
                                                                                               "An ssh:// connection to a CSMS or another next hop is held to another host key than before, adopted from the SSHFP records of its server (SSH Host Key Fingerprints in the DNS, section 8).",
                                                                                                false);

        /// <summary>
        /// An SSH peer is held to another host key than before, adopted from its SSHFP records (SSH Host Key Fingerprints in the DNS, section 8).
        /// </summary>
        public readonly static SecurityEventType SSHPeerHostKeyChanged                  = new ("SSHPeerHostKeyChanged",
                                                                                               "An SSH peer is held to another host key than before, adopted from its SSHFP records (SSH Host Key Fingerprints in the DNS, section 8).",
                                                                                                false);

        /// <summary>
        /// A file server over SFTP is held to another host key than before, adopted from its SSHFP records (SSH Host Key Fingerprints in the DNS, section 8).
        /// </summary>
        public readonly static SecurityEventType FileServerHostKeyChanged               = new ("FileServerHostKeyChanged",
                                                                                               "A file server over SFTP is held to another host key than before, adopted from its SSHFP records (SSH Host Key Fingerprints in the DNS, section 8).",
                                                                                                false);

        /// <summary>
        /// The certificate of an energy meter read over Modbus/TLS or over wss:// was refused: wrong name, untrusted chain, no certificate, or a pin mismatch with OnPinMismatch = Refuse (Secure Modbus, section 9.3).
        /// </summary>
        public readonly static SecurityEventType InvalidEnergyMeterCertificate          = new ("InvalidEnergyMeterCertificate",
                                                                                               "The certificate of an energy meter read over Modbus/TLS or over wss:// was refused: wrong name, untrusted chain, no certificate, or a pin mismatch with OnPinMismatch = Refuse (Secure Modbus, section 9.3).",
                                                                                                true);

        /// <summary>
        /// An energy meter was read despite a pin mismatch, as OnPinMismatch = Record or Accept says (Secure Modbus, section 9.3).
        /// </summary>
        public readonly static SecurityEventType EnergyMeterPinMismatchTolerated        = new ("EnergyMeterPinMismatchTolerated",
                                                                                               "An energy meter was read despite a pin mismatch, as OnPinMismatch = Record or Accept says (Secure Modbus, section 9.3).",
                                                                                                false);

        /// <summary>
        /// An energy meter was believed with another certificate or root CA than before (Secure Modbus, section 9.3).
        /// </summary>
        public readonly static SecurityEventType EnergyMeterCertificateChanged          = new ("EnergyMeterCertificateChanged",
                                                                                               "An energy meter was believed with another certificate or root CA than before (Secure Modbus, section 9.3).",
                                                                                                true);

        /// <summary>
        /// The station's connection was closed with 4000 (Superseded): a newer connection of its identity took its place, which is not the station's own where it has none (EVQI Transport, section 12.6).
        /// </summary>
        public readonly static SecurityEventType ConnectionSuperseded                   = new ("ConnectionSuperseded",
                                                                                               "The station's connection was closed with 4000 (Superseded): a newer connection of its identity took its place, which is not the station's own where it has none (EVQI Transport, section 12.6).",
                                                                                                true);

        /// <summary>
        /// The station was refused three times in a row - its WebSocket upgrade answered 409, its SSH HELLO refused with "connection-exists": another connection of its identity is alive (EVQI Transport, section 12.6).
        /// </summary>
        public readonly static SecurityEventType DuplicateIdentity                      = new ("DuplicateIdentity",
                                                                                               "The station was refused three times in a row - its WebSocket upgrade answered 409, its SSH HELLO refused with \"connection-exists\": another connection of its identity is alive (EVQI Transport, section 12.6).",
                                                                                                true);

        #endregion


        #region Operator overloading

        #region Operator == (SecurityEvent1, SecurityEvent2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="SecurityEvent1">A security event type.</param>
        /// <param name="SecurityEvent2">Another security event type.</param>
        /// <returns>true|false</returns>
        public static Boolean operator == (SecurityEventType SecurityEvent1,
                                           SecurityEventType SecurityEvent2)

            => SecurityEvent1.Equals(SecurityEvent2);

        #endregion

        #region Operator != (SecurityEvent1, SecurityEvent2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="SecurityEvent1">A security event type.</param>
        /// <param name="SecurityEvent2">Another security event type.</param>
        /// <returns>true|false</returns>
        public static Boolean operator != (SecurityEventType SecurityEvent1,
                                           SecurityEventType SecurityEvent2)

            => !SecurityEvent1.Equals(SecurityEvent2);

        #endregion

        #region Operator <  (SecurityEvent1, SecurityEvent2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="SecurityEvent1">A security event type.</param>
        /// <param name="SecurityEvent2">Another security event type.</param>
        /// <returns>true|false</returns>
        public static Boolean operator < (SecurityEventType SecurityEvent1,
                                          SecurityEventType SecurityEvent2)

            => SecurityEvent1.CompareTo(SecurityEvent2) < 0;

        #endregion

        #region Operator <= (SecurityEvent1, SecurityEvent2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="SecurityEvent1">A security event type.</param>
        /// <param name="SecurityEvent2">Another security event type.</param>
        /// <returns>true|false</returns>
        public static Boolean operator <= (SecurityEventType SecurityEvent1,
                                           SecurityEventType SecurityEvent2)

            => SecurityEvent1.CompareTo(SecurityEvent2) <= 0;

        #endregion

        #region Operator >  (SecurityEvent1, SecurityEvent2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="SecurityEvent1">A security event type.</param>
        /// <param name="SecurityEvent2">Another security event type.</param>
        /// <returns>true|false</returns>
        public static Boolean operator > (SecurityEventType SecurityEvent1,
                                          SecurityEventType SecurityEvent2)

            => SecurityEvent1.CompareTo(SecurityEvent2) > 0;

        #endregion

        #region Operator >= (SecurityEvent1, SecurityEvent2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="SecurityEvent1">A security event type.</param>
        /// <param name="SecurityEvent2">Another security event type.</param>
        /// <returns>true|false</returns>
        public static Boolean operator >= (SecurityEventType SecurityEvent1,
                                           SecurityEventType SecurityEvent2)

            => SecurityEvent1.CompareTo(SecurityEvent2) >= 0;

        #endregion

        #endregion

        #region IComparable<SecurityEvent> Members

        #region CompareTo(Object)

        /// <summary>
        /// Compares two security event types.
        /// </summary>
        /// <param name="Object">A security event type to compare with.</param>
        public Int32 CompareTo(Object? Object)

            => Object is SecurityEventType securityEventType
                   ? CompareTo(securityEventType)
                   : throw new ArgumentException("The given object is not a security event type!",
                                                 nameof(Object));

        #endregion

        #region CompareTo(SecurityEvent)

        /// <summary>
        /// Compares two security event types.
        /// </summary>
        /// <param name="SecurityEvent">A security event type to compare with.</param>
        public Int32 CompareTo(SecurityEventType SecurityEvent)

            => String.Compare(Text,
                              SecurityEvent.Text,
                              StringComparison.OrdinalIgnoreCase);

        #endregion

        #endregion

        #region IEquatable<SecurityEvent> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two security event types for equality.
        /// </summary>
        /// <param name="Object">A security event type to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is SecurityEventType securityEventType &&
                   Equals(securityEventType);

        #endregion

        #region Equals(SecurityEvent)

        /// <summary>
        /// Compares two security event types for equality.
        /// </summary>
        /// <param name="SecurityEvent">A security event type to compare with.</param>
        public Boolean Equals(SecurityEventType SecurityEvent)

            => String.Equals(Text,
                             SecurityEvent.Text,
                             StringComparison.OrdinalIgnoreCase);

        #endregion

        #endregion

        #region (override) GetHashCode()

        /// <summary>
        /// Return the hash code of this object.
        /// </summary>
        public override Int32 GetHashCode()

            => Text?.ToLower().GetHashCode() ?? 0;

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
