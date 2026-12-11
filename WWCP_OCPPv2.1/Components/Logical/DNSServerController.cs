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

using System.Diagnostics.CodeAnalysis;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// A DNS server controller of the Secure DNS white paper (section 3.1.2):
    /// one name server. The instance is the server's id, which it keeps
    /// whatever its address becomes and whichever servers are added or taken
    /// away around it.
    /// </summary>
    /// <remarks>
    /// Servers come and go through DNSClientController.Servers, as time servers
    /// do through the Clients of their group. Its variables are those of the
    /// paper that the given source can answer, read from it at every read.
    /// <para>
    /// The transport SSH and the variables beginning with "SSH" are those of
    /// the white paper "DNS-over-SSH" (section 7.1): a name server asked over
    /// the subsystem "dns@open.charging.cloud", held to its host key instead
    /// of a certificate - or, with SSHConnection Shared, asked on the SSH
    /// connection the station keeps to the SSH peer its Address names.
    /// </para>
    /// </remarks>
    public class DNSServerController : ALogicalComponentConfig
    {

        #region Data

        /// <summary>
        /// The variables of the paper, in its order.
        /// </summary>
        internal static readonly ControllerVariable[] Variables = [

            new ("Address",                 DataTypes.String,      "The IP address or the domain name of the name server.",                                           MaxLimit: 253,                                      Writable: true),
            new ("Port",                    DataTypes.Integer,     "The port of the name server; by default the one of its transport.",                               MinLimit: 1, MaxLimit: 65535,                       Writable: true, MayBeEmpty: true),
            new ("Transport",               DataTypes.OptionList,  "How the name server is asked.",                                                                    ValuesList: [ "UDP", "TCP", "TLS", "HTTPS", "HTTPS_GET", "SSH", "OCPP" ], Writable: true),
            new ("QueryTimeout",            DataTypes.Decimal,     "How long one query to this server may take; empty for the one of DNSClientController.",           MinLimit: 0.1m, MaxLimit: 120, InSeconds: true,     Writable: true, MayBeEmpty: true),
            new ("CertificatePins",         DataTypes.String,      "Comma separated SHA-256 fingerprints of the certificates this server may show.",                  MaxItems: 16,                                       Writable: true),
            new ("RootPins",                DataTypes.String,      "Comma separated SHA-256 fingerprints of the root CA certificates this server's chain may end at.", MaxItems: 16,                                      Writable: true),
            new ("OnPinMismatch",           DataTypes.OptionList,  "What a certificate matching none of the pins leads to.",                                           ValuesList: [ "Refuse", "Record", "Accept" ],       Writable: true),
            new ("TrustOnFirstUse",         DataTypes.OptionList,  "What is learned as a pin at the first handshake without a mismatch.",                             ValuesList: [ "None", "Root", "Certificate" ],      Writable: true),
            new ("AuthenticationName",      DataTypes.String,      "The name the server's certificate must be issued for (RFC 8310).",                                MaxLimit: 253,                                      Writable: true),
            new ("RootCAs",                 DataTypes.String,      "The certificate group of NameServerRootCertificate root CAs this server's chain must end at.",     MaxLimit: 50,                                       Writable: true),
            new ("Enabled",                 DataTypes.Boolean,     "Whether this server is asked.",                                                                                                                       Writable: true),
            new ("Priority",                DataTypes.Integer,     "Servers of a lower priority are asked first, those of the same priority together.",               MinLimit: 0, MaxLimit: 255,                         Writable: true),
            new ("Problem",                 DataTypes.Boolean,     "True while the last TLS handshake with this server was refused."),
            new ("CertificateStatus",       DataTypes.OptionList,  "The verdict of the last TLS handshake; empty before the first one and for unencrypted transports.", ValuesList: [ "Accepted", "Recorded", "Tolerated", "PinMismatch", "Untrusted", "WrongName", "NoCertificate" ]),
            new ("CertificateFingerprint",  DataTypes.String,      "The SHA-256 fingerprint of the certificate the server showed at its last handshake."),
            new ("RootFingerprint",         DataTypes.String,      "The SHA-256 fingerprint of the root CA its chain ended at."),
            new ("KnownSince",              DataTypes.DateTime,    "Since when the server is believed with its current certificate - over SSH, with its current host key."),

            // Transport SSH, section 7.1 of the white paper "DNS-over-SSH".
            new ("SSHUserName",             DataTypes.String,      "The login of the SSH user authentication; empty for the station's own identity.",                 MaxLimit: 32,                                       Writable: true),
            new ("SSHHostKeyPins",          DataTypes.String,      "Comma separated SHA-256 fingerprints of the host keys the server may show, as SHA256:<base64> of ssh-keygen -l.", MaxItems: 16,                        Writable: true),
            new ("SSHHostCAs",              DataTypes.String,      "Comma separated SHA-256 fingerprints of the SSH CA keys that may sign the host certificate of the server, for its Address as a principal.", MaxItems: 4, Writable: true),
            // Section 9 of the white paper "SSH Host Key Fingerprints in the DNS".
            new ("SSHFP",               DataTypes.OptionList,  "Which SSHFP answers may name the host key of the server where no host key and no CA is configured: Off none, Any every answer, Resolver the AD bit of a name server reached over TLS, HTTPS or SSH, DNSSEC signatures the station validates itself.", ValuesList: [ "Off", "Any", "Resolver", "DNSSEC" ], Writable: true),
            new ("SSHFPUpdates",        DataTypes.OptionList,  "What changed SSHFP records do to the host keys adopted from them: Keep them, Follow the records, or FollowAndReport, which tells every replacement as a security event.", ValuesList: [ "Keep", "Follow", "FollowAndReport" ], Writable: true),
            new ("SSHFPHostKeyPins",    DataTypes.String,      "Comma separated SHA-256 fingerprints of the host keys adopted from SSHFP records, written by the station; empty clears them, so that the next connection adopts anew.", Writable: true, MayBeEmpty: true, MaxItems: 16),
            new ("SSHConnection",           DataTypes.OptionList,  "Dedicated: an SSH connection of the name server's own. Shared: one more channel of the SSH connection the station keeps to the SSH peer its Address names.", ValuesList: [ "Dedicated", "Shared" ], Writable: true),
            new ("SSHClientPublicKey",      DataTypes.String,      "The public key the charging station authenticates with, in the authorized_keys format of OpenSSH."),
            new ("SSHHostKeyFingerprint",   DataTypes.String,      "The SHA-256 fingerprint of the host key the server showed at its last handshake."),
            new ("SSHStatus",               DataTypes.OptionList,  "The outcome of the last attempt to ask the server over SSH; empty before the first one.",         ValuesList: [ "Accepted", "PinMismatch", "Untrusted", "WeakAlgorithms", "AuthenticationFailed", "SubsystemRefused", "NoSSHPeer" ]),

            // Transport OCPP, section 7.1 of the white paper "DNS over OCPP": Address names the
            // OCPP connection asked over, and Port does not apply.
            new ("OCPPStatus",              DataTypes.OptionList,  "The outcome of the last ResolveDNS over the OCPP connection: answered; the connection is down; the other node does not know ResolveDNS; it refused; no response in time; the connection's key is on probation. Empty before the first.", ValuesList: [ "Accepted", "NotConnected", "NotImplemented", "Refused", "TimedOut", "OnProbation" ]),
            new ("OCPPTimeout",             DataTypes.Integer,     "The timeout of a ResolveDNS over the OCPP connection.",                                           MinLimit: 1, MaxLimit: 30, InSeconds: true,         Writable: true),

            // DNS Push, section 7.1 of the white paper "DNS Push for OCPP": whether the station
            // subscribes here to the names it dials, and what became of it.
            new ("Push",                    DataTypes.Boolean,     "Whether the station subscribes at this name server to the names it dials and to DNSClientController.PushNames: over SSH in the channel it asks in, over TLS in a DSO session on the connection it asks on, or on PushPort where that one takes none.", Writable: true),
            new ("PushPort",                DataTypes.Integer,     "Over TLS: the port of DNS Push, dialled where the connection for queries takes no subscription; empty for 5352.", MinLimit: 1, MaxLimit: 65535, Writable: true, MayBeEmpty: true),
            new ("PushStatus",              DataTypes.OptionList,  "What became of the last attempt to subscribe here: Off where Push is false; NotSupported where the server knows no DSO or DNS Push; Refused for REFUSED or NOTAUTH; RetryLater for another error; NotConnected where nothing could be asked yet.", ValuesList: [ "Off", "Subscribed", "NotSupported", "Refused", "RetryLater", "NotConnected" ]),
            new ("PushSubscriptions",       DataTypes.Integer,     "How many subscriptions the station holds at this name server.",                                   MinLimit: 0, MaxLimit: 64)

        ];

        #endregion

        #region Properties

        /// <summary>
        /// The id of the name server: the instance.
        /// </summary>
        public String   Server    { get; }

        /// <summary>
        /// Whether this stands for a name server a SetVariables request adds,
        /// which the source does not have yet - see <see cref="NewInstance"/>.
        /// </summary>
        public Boolean  IsNew     { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create the DNS server controller of the given name server of the given source.
        /// </summary>
        /// <param name="Source">Where the values come from.</param>
        /// <param name="Server">The id of the name server; its instance.</param>
        /// <param name="Description">An optional multi-language description of the controller.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        public DNSServerController(IDNSControllerSource  Source,
                                   String                Server,
                                   I18NString?           Description   = null,
                                   CustomData?           CustomData    = null)

            : this(Source, Server, false, Description, CustomData)

        { }

        private DNSServerController(IDNSControllerSource  Source,
                                    String                Server,
                                    Boolean               IsNew,
                                    I18NString?           Description,
                                    CustomData?           CustomData)

            : base(nameof(DNSServerController),
                   Server,
                   Description ?? I18NString.Create($"The name server '{Server}' of this charging station (Secure DNS)."),
                   CustomData)

        {

            if (!IsNew && !Source.ServerIds.Contains(Server, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException($"The source has no name server '{Server}'!", nameof(Server));

            this.Server  = Server;
            this.IsNew   = IsNew;

            // Written only by a source that takes a change, as the client's -
            // see DNSClientController.
            var setter   = Source as ISetVariablesSource;
            var answered = new HashSet<String>(Source.ServerVariables, StringComparer.OrdinalIgnoreCase);
            var written  = new HashSet<String>(setter is not null ? Source.WritableServerVariables : [], StringComparer.OrdinalIgnoreCase);

            // Each may be monitored: the pins change by trust on first use, and
            // the verdict at a handshake - the Delta monitor of the paper.
            foreach (var variable in Variables.Where(variable => answered.Contains(variable.Name)))
                variableConfigs.Add(
                    variable.ToVariableConfig(() => Source.ServerValue(Server, variable.Name),
                                              written.Contains(variable.Name),
                                              Monitored: true)
                );

            if (written.Count > 0)
                SetVariablesSource = setter;

        }

        #endregion


        #region (static) NewInstance(Source, Server)

        /// <summary>
        /// The controller of a name server the source does not have yet,
        /// standing in for it while a SetVariables request that adds it is set:
        /// with the variables the source writes, and the source to write them.
        /// </summary>
        /// <param name="Source">Where the values of the name server will come from.</param>
        /// <param name="Server">The id of the new name server; its instance.</param>
        public static DNSServerController NewInstance(IDNSControllerSource  Source,
                                                      String                Server)

            => new (Source, Server, true, null, null);

        #endregion

        #region (static) TryCheck(Server, Variable, Value, out Refusal)

        /// <summary>
        /// Whether the given variable of the paper can be set to the given value
        /// by its type, its limits and its values alone - or why not, as a
        /// SetVariables result says it. Whether the value fits the rest of the
        /// configuration is for the source to ask.
        /// </summary>
        /// <param name="Server">The id of the name server, to name it in a refusal.</param>
        /// <param name="Variable">The name of the variable, in any case.</param>
        /// <param name="Value">The value as it was sent.</param>
        /// <param name="Refusal">Why the value cannot be set.</param>
        public static Boolean TryCheck(String                                Server,
                                       String                                Variable,
                                       String?                               Value,
                                       [NotNullWhen(false)] out StatusInfo?  Refusal)
        {

            var variable = Variables.FirstOrDefault(variable => String.Equals(variable.Name, Variable, StringComparison.OrdinalIgnoreCase));

            if (variable is null)
            {
                Refusal = new StatusInfo("NotFound", $"Unknown variable '{Variable}' of component '{nameof(DNSServerController)}'!");
                return false;
            }

            return variable.TryCheck(Value, $"{nameof(DNSServerController)}[{Server}].{variable.Name}", out Refusal);

        }

        #endregion


        #region (static) AllOf(Source)

        /// <summary>
        /// The DNS server controllers of every name server of the given source.
        /// </summary>
        /// <param name="Source">Where the values come from.</param>
        public static IEnumerable<DNSServerController> AllOf(IDNSControllerSource Source)

            => Source.ServerIds.
                      Distinct(StringComparer.OrdinalIgnoreCase).
                      Select  (server => new DNSServerController(Source, server));

        #endregion

    }

}
