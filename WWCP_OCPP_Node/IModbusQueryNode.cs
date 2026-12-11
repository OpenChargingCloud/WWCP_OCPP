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

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// A node that asks the Modbus devices it reads - the meters of a charging
    /// station's EVSEs - on request: QueryModbus of the white paper "QueryModbus"
    /// (Whitepapers/SecureModbus/QueryModbus.md).
    /// </summary>
    /// <remarks>
    /// WWCP_OCPP knows no meter: which meter an EVSE has, how it is reached and
    /// whom the node shows it are the station's. So the bridge leaves the
    /// question to the node, as the node's web interface and command line do,
    /// and only turns the answer into OCPP 1.6 or 2.1 - none of the three can
    /// say something about a meter the others do not.
    /// </remarks>
    public interface IModbusQueryNode
    {

        /// <summary>
        /// Send one Modbus request to the meter of an EVSE or to the meter of
        /// the id the query names, as the query says,
        /// and say what came back - or why nothing was sent.
        /// </summary>
        /// <param name="Query">What to ask, of which meter, signed in as whom.</param>
        /// <param name="CancellationToken">To give up.</param>
        Task<ModbusQueryResult> QueryModbusAsync(ModbusQuery        Query,
                                                 CancellationToken  CancellationToken   = default);

    }


    /// <summary>
    /// How the node signs in for a QueryModbus: as it signs in for itself, with
    /// a secret nobody knows, or with nothing.
    /// </summary>
    public enum ModbusQueryCredentials
    {

        /// <summary>
        /// As the node signs in for itself - or with the TLS identity the query
        /// names.
        /// </summary>
        Configured,

        /// <summary>
        /// The configured way of signing in, with a secret made for this query
        /// and thrown away: a fresh key and self-signed certificate, a fresh SSH
        /// key, a random password.
        /// </summary>
        Ephemeral,

        /// <summary>
        /// No client certificate, no Authorization header, SSH authentication
        /// "none".
        /// </summary>
        None

    }


    /// <summary>
    /// One QueryModbus: what to send to the meter of an EVSE, and how.
    /// </summary>
    /// <param name="EVSE">The EVSE whose meter is asked; its id in OCPP 2.1, n of meters.&lt;n&gt; in OCPP 1.6; null where the meter is named by its id.</param>
    /// <param name="Function">The Modbus function: 3, 4, 6 or 16 - checked by the node.</param>
    /// <param name="Address">The first register, as on the wire.</param>
    /// <param name="Count">For a read: how many registers.</param>
    /// <param name="Values">For a write: the values.</param>
    /// <param name="Unit">The unit address; null for the meter's own.</param>
    /// <param name="Identity">The id of the TLS identity to show instead of the configured one.</param>
    /// <param name="Credentials">How to sign in otherwise; null for Configured.</param>
    /// <param name="NewConnection">Over a WebSocket or SSH: a connection of its own with the configured credentials.</param>
    /// <param name="Timeout">For opening the connection and for the exchange, each; null for the node's own.</param>
    /// <param name="AskedBy">Who asked, for the log: "ocpp:CSMS1", "cli:root", "web:root".</param>
    /// <param name="Meter">The meter asked, by its id, instead of the meter of an EVSE (white paper "Secure Modbus", section 9.7.3): a charging station takes either, a node whose meters are of no EVSE only this.</param>
    public sealed record ModbusQuery(UInt32?                  EVSE,
                                     Int64                    Function,
                                     Int64                    Address,
                                     Int64?                   Count,
                                     IReadOnlyList<Int64>?    Values,
                                     Int64?                   Unit,
                                     String?                  Identity,
                                     ModbusQueryCredentials?  Credentials,
                                     Boolean                  NewConnection,
                                     TimeSpan?                Timeout,
                                     String                   AskedBy,
                                     String?                  Meter          = null);


    /// <summary>
    /// Whom the node showed the meter: the certificate or login it signed in
    /// with - never a password or a secret.
    /// </summary>
    /// <param name="Credentials">Configured, Named (the query's Identity), Ephemeral or None.</param>
    /// <param name="Method">Certificate, Password, TOTP, SSHKey or None.</param>
    /// <param name="Login">The login, over a WebSocket or SSH.</param>
    /// <param name="Identity">The id of the TLS identity shown; null for an ephemeral one.</param>
    /// <param name="Role">The SunSpec role in the certificate shown.</param>
    /// <param name="Fingerprint">The SHA-256 fingerprint of the certificate or SSH public key shown.</param>
    /// <param name="NotAfter">The end of the validity of the certificate shown.</param>
    public sealed record ModbusQueryClient(String           Credentials,
                                           String           Method,
                                           String?          Login         = null,
                                           String?          Identity      = null,
                                           String?          Role          = null,
                                           String?          Fingerprint   = null,
                                           DateTimeOffset?  NotAfter      = null);


    /// <summary>
    /// What the node made of the meter: its certificate or host key, and the
    /// verdict.
    /// </summary>
    /// <param name="Accepted">Whether the node went ahead with the meter.</param>
    /// <param name="Status">The verdict: over TLS the values of CertificateStatus, over SSH Accepted, Learned, Recorded, Tolerated, PinMismatch, Awaiting, WeakAlgorithms.</param>
    /// <param name="CertificateFingerprint">The SHA-256 fingerprint of the certificate the meter showed.</param>
    /// <param name="RootFingerprint">The SHA-256 fingerprint of the root CA its chain ended at.</param>
    /// <param name="HostKeyFingerprint">The SHA-256 fingerprint of the SSH host key the meter showed.</param>
    /// <param name="TLSVersion">The TLS version, e.g. TLSv1.3.</param>
    /// <param name="CipherSuite">The cipher suite.</param>
    public sealed record ModbusQueryMeter(Boolean  Accepted,
                                          String   Status,
                                          String?  CertificateFingerprint   = null,
                                          String?  RootFingerprint          = null,
                                          String?  HostKeyFingerprint       = null,
                                          String?  TLSVersion               = null,
                                          String?  CipherSuite              = null);


    /// <summary>
    /// What came of a QueryModbus: Rejected with a reason code where nothing was
    /// sent (RejectedWith is set), otherwise Accepted with the outcome.
    /// </summary>
    /// <param name="RejectedWith">The reason code where nothing was sent: UnknownEVSE, NoMeter, UnsupportedFunction, InvalidRequest, UnknownIdentity, IdentityDisabled, NoIdentity, NotApplicable, NotConnected, WriteRoleRequired, Busy.</param>
    /// <param name="EVSE">The EVSE whose meter was asked.</param>
    /// <param name="Unit">The unit address the request was sent to.</param>
    /// <param name="Function">The Modbus function.</param>
    /// <param name="Address">The first register.</param>
    /// <param name="Count">How many registers were read or written.</param>
    /// <param name="Transport">mbaps, ws, wss or ssh.</param>
    /// <param name="URL">Where the meter was asked, without a password.</param>
    /// <param name="Connection">Existing or New.</param>
    /// <param name="Outcome">Answered, Exception, Untrusted, Refused, Unreachable, TimedOut or Failed.</param>
    /// <param name="Registers">The registers read, the first at Address.</param>
    /// <param name="ExceptionCode">The Modbus exception code.</param>
    /// <param name="Exception">Its name.</param>
    /// <param name="RequestPDU">The PDU sent, in hexadecimal.</param>
    /// <param name="ResponsePDU">The PDU received, in hexadecimal.</param>
    /// <param name="SignedInAs">Whom the node showed the meter.</param>
    /// <param name="Meter">What the node made of the meter.</param>
    /// <param name="Runtime">How long the whole query took.</param>
    /// <param name="Error">Why nothing was sent, or what went wrong, in words.</param>
    public sealed record ModbusQueryResult(String?                   RejectedWith,
                                           UInt32?                   EVSE           = null,
                                           Byte?                     Unit           = null,
                                           Byte?                     Function       = null,
                                           UInt16?                   Address        = null,
                                           UInt16?                   Count          = null,
                                           String?                   Transport      = null,
                                           String?                   URL            = null,
                                           String?                   Connection     = null,
                                           String?                   Outcome        = null,
                                           IReadOnlyList<UInt16>?    Registers      = null,
                                           Byte?                     ExceptionCode  = null,
                                           String?                   Exception      = null,
                                           String?                   RequestPDU     = null,
                                           String?                   ResponsePDU    = null,
                                           ModbusQueryClient?        SignedInAs     = null,
                                           ModbusQueryMeter?         Meter          = null,
                                           TimeSpan?                 Runtime        = null,
                                           String?                   Error          = null)
    {

        /// <summary>
        /// Whether something was sent - which says nothing about what came of it.
        /// </summary>
        public Boolean IsAccepted
            => RejectedWith is null;

        /// <summary>
        /// Nothing sent, for the given reason.
        /// </summary>
        public static ModbusQueryResult Rejected(String   ReasonCode,
                                                 String   Error,
                                                 UInt32?  EVSE = null)

            => new (ReasonCode, EVSE, Error: Error);

    }


    /// <summary>
    /// The reason codes of a QueryModbus that sent nothing.
    /// </summary>
    public static class ModbusQueryRefusals
    {
        public const String UnknownEVSE          = "UnknownEVSE";
        public const String NoMeter              = "NoMeter";
        public const String UnsupportedFunction  = "UnsupportedFunction";
        public const String InvalidRequest       = "InvalidRequest";
        public const String UnknownIdentity      = "UnknownIdentity";
        public const String IdentityDisabled     = "IdentityDisabled";
        public const String NoIdentity           = "NoIdentity";
        public const String NotApplicable        = "NotApplicable";
        public const String NotConnected         = "NotConnected";
        public const String WriteRoleRequired    = "WriteRoleRequired";
        public const String Busy                 = "Busy";
    }

}
