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
    /// An NTP client controller of the Secure Time Synchronization white paper
    /// (section 3.2.4): one time server of exactly one group. The instance is
    /// the client id, unique across all groups.
    /// </summary>
    /// <remarks>
    /// Its variables are those of the paper that the given source can answer,
    /// read from it at every read. A variable it cannot answer is left out, so
    /// that a CSMS asking for it learns it is unknown rather than reading an
    /// empty value as an answer.
    /// </remarks>
    public class NTPClientController : ALogicalComponentConfig
    {

        #region Data

        /// <summary>
        /// The variables of the paper, in its order.
        /// </summary>
        internal static readonly ControllerVariable[] Variables = [

            new ("Enabled",                     DataTypes.Boolean,     "Whether the client is asked. A disabled client keeps its configuration.",                                                                    Writable: true),
            new ("ServerURL",                   DataTypes.String,      "The server to ask, as a host name or an IP address: in mode NTS the NTS-KE server, unless NTSKEServerURL names another one; in modes NTP and NTPTLS the NTP server, in mode NTPSSH the SSH server whose channel carries NTP.",  MaxLimit: 253,                 Writable: true),
            new ("ServerPort",                  DataTypes.Integer,     "The NTP port - of NTP over TLS in mode NTPTLS; in mode NTS the port the NTS-KE response names takes precedence.",                            MinLimit: 1,  MaxLimit: 65535,                 Writable: true),
            new ("Mode",                        DataTypes.OptionList,  "How the time is protected. NTS: NTS (RFC 8915). NTSSSH: NTS with its key exchange over SSH (white paper \"NTS Key Establishment over SSH\"). " +
                                                                       "NTPTLS: NTP over TLS to a smart meter gateway. NTPSSH: NTPv4 or NTPv5 itself over SSH (white paper \"NTS Key Establishment over SSH\", section 10). " +
                                                                       "NTP: NTP without authentication, never for the legal group. The version of NTP is Versions.",
                                                                       ValuesList: [ "NTP", "NTS", "NTSSSH", "NTPTLS", "NTPSSH" ],                                                                                 Writable: true),
            new ("Versions",                    DataTypes.SequenceList, "The versions of NTP the client may speak with this server, the preferred one first: in the modes NTS and NTSSSH the next protocols of the NTS-KE request.",
                                                                       ValuesList: [ "v5", "v4" ],                                                                                                           Writable: true),
            new ("Priority",                    DataTypes.Integer,     "Clients with lower values are asked first; clients with the same value together, and their answers must reach the quorum on their own.", MinLimit: 0, MaxLimit: 255, Writable: true),
            new ("DelayAsymmetry",              DataTypes.Decimal,     "A correction, in milliseconds, applied to the offsets measured with this server for known stable asymmetries of the delays.",                Writable: true, MayBeEmpty: true),
            new ("DelayVarAsymmetry",           DataTypes.Decimal,     "Where a measurement held up beyond the shortest of the last delays was held up, as chrony's asymmetry: -0.5 all on the way there, +0.5 all on the way back.", MinLimit: -0.5m, MaxLimit: 0.5m, Writable: true, MayBeEmpty: true),
            new ("NTSKEServerURL",              DataTypes.String,      "An NTS-KE server other than ServerURL, as a host name or an IP address; empty when ServerURL is the NTS-KE server.",  MaxLimit: 253,                 Writable: true),
            new ("NTSKEServerPort",             DataTypes.Integer,     "The NTS-KE port.",                                                                                             MinLimit: 1,  MaxLimit: 65535,                 Writable: true),
            new ("RootCAs",                     DataTypes.String,      "The certificate group of NetworkTimeRootCertificate root CAs the server's certificate must chain to.",                       MaxLimit: 50,                  Writable: true),
            new ("CertificatePins",             DataTypes.String,      "Comma separated SHA-256 fingerprints of the certificates this server may show.",                                                            Writable: true, MaxItems: 16),
            new ("RootPins",                    DataTypes.String,      "Comma separated SHA-256 fingerprints of the root CA certificates this server's chain may end at.",                                          Writable: true, MaxItems: 16),
            new ("OnPinMismatch",               DataTypes.OptionList,  "What a certificate matching none of the pins leads to.",                                       ValuesList: [ "Refuse", "Record", "Accept" ],        Writable: true),
            new ("TrustOnFirstUse",             DataTypes.OptionList,  "What is learned as a pin from the first certificate the server is believed with.",            ValuesList: [ "None", "Root", "Certificate" ],       Writable: true),
            new ("NoCertTimeCheckAfterReboot",  DataTypes.Boolean,     "Whether the validity period of the server's certificate is not checked for the first request after a reboot.",                             Writable: true),
            new ("MinRefresh",                  DataTypes.Integer,     "The time since the last NTS-KE handshake after which a new one is started.",                  MinLimit: 60,                   InSeconds: true,  Writable: true),
            new ("MaxRefresh",                  DataTypes.Integer,     "The time since the last NTS-KE handshake within which a new one must have succeeded.",        MinLimit: 60,                   InSeconds: true,  Writable: true),
            new ("AEADAlgorithm",               DataTypes.OptionList,  "The one AEAD algorithm offered for the NTS authentication of NTP messages; empty offers every one, the server choosing.",
                                                                       ValuesList: [ "AES-SIV-CMAC-256", "AES-128-GCM-SIV" ],                                                                                        Writable: true, MayBeEmpty: true),
            new ("SignedResponses",             DataTypes.Boolean,     "Whether a digitally signed second response is requested.",                                                                                  Writable: true),

            // Modes NTSSSH and NTPSSH, sections 7 and 10.7 of the white paper "NTS Key Establishment over SSH".
            new ("SSHPort",                     DataTypes.Integer,     "The SSH port of the server in modes NTSSSH and NTPSSH.",                                     MinLimit: 1,  MaxLimit: 65535,                 Writable: true),
            new ("SSHUserName",                 DataTypes.String,      "The user name of the SSH user authentication in modes NTSSSH (default ntske) and NTPSSH (default ntp).",     MaxLimit: 32,                  Writable: true),
            new ("SSHHostKeyPins",              DataTypes.String,      "Comma separated SHA-256 fingerprints of the host keys the server may show, as SHA256:<base64> of ssh-keygen -l.",                         Writable: true, MaxItems: 16),
            new ("SSHHostCAs",                  DataTypes.String,      "Comma separated SHA-256 fingerprints of the SSH CA keys that may sign the host certificate of the server.",                                 Writable: true, MaxItems: 4),
            // Section 9 of the white paper "SSH Host Key Fingerprints in the DNS".
            new ("SSHFP",               DataTypes.OptionList,  "Which SSHFP answers may name the host key of the server where no host key and no CA is configured: Off none, Any every answer, Resolver the AD bit of a name server reached over TLS, HTTPS or SSH, DNSSEC signatures the station validates itself.", ValuesList: [ "Off", "Any", "Resolver", "DNSSEC" ], Writable: true),
            new ("SSHFPUpdates",        DataTypes.OptionList,  "What changed SSHFP records do to the host keys adopted from them: Keep them, Follow the records, or FollowAndReport, which tells every replacement as a security event.", ValuesList: [ "Keep", "Follow", "FollowAndReport" ], Writable: true),
            new ("SSHFPHostKeyPins",    DataTypes.String,      "Comma separated SHA-256 fingerprints of the host keys adopted from SSHFP records, written by the station; empty clears them, so that the next connection adopts anew.", Writable: true, MayBeEmpty: true, MaxItems: 16),
            new ("SSHConnection",               DataTypes.OptionList,  "Dedicated: an SSH connection of its own. Shared: one more channel of the SSH connection the station shares with the SSH peer the server's host is.", ValuesList: [ "Dedicated", "Shared" ], Writable: true),
            new ("SSHClientPublicKey",          DataTypes.String,      "The public key the charging station authenticates with, in the authorized_keys format of OpenSSH."),
            new ("SSHHostKeyFingerprint",       DataTypes.String,      "The SHA-256 fingerprint of the host key the server showed at its last NTS-KE handshake over SSH."),

            new ("Problem",                    DataTypes.Boolean,     "True while the last NTS-KE handshake with this server was refused, or its last exchange failed."),
            new ("CertificateStatus",           DataTypes.OptionList,  "The verdict of the last TLS handshake with this server, of NTS-KE or of NTP over TLS; empty before the first one, in mode NTP and over SSH.", ValuesList: [ "Accepted", "Recorded", "Tolerated", "PinMismatch", "Untrusted", "WrongName", "NoCertificate" ]),
            new ("CertificateFingerprint",      DataTypes.String,      "The SHA-256 fingerprint of the certificate the server showed at its last NTS-KE handshake."),
            new ("RootFingerprint",             DataTypes.String,      "The SHA-256 fingerprint of the root CA the chain of its last TLS handshake ended at; empty over SSH."),
            new ("KnownSince",                  DataTypes.DateTime,    "Since when the server is believed with its current certificate - over SSH on a connection of its own, with its current host key."),
            new ("LastKeyExchange",             DataTypes.DateTime,    "When the last NTS-KE handshake with this server succeeded."),
            new ("Cookies",                     DataTypes.Integer,     "The number of unused NTS cookies held for this server."),
            new ("NegotiatedVersion",           DataTypes.String,      "The version of NTP the client spoke with this server at its last exchange that got an answer, v5 or v4; empty before the first one.")

        ];

        #endregion

        #region Properties

        /// <summary>
        /// The id of the client: the instance.
        /// </summary>
        public String  Client    { get; }

        /// <summary>
        /// The id of the group the client belongs to.
        /// </summary>
        public String   Group     { get; }

        /// <summary>
        /// Whether this stands for a client a SetVariables request makes, which
        /// the source does not have yet - see <see cref="NewInstance"/>.
        /// </summary>
        public Boolean  IsNew     { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create the NTP client controller of the given client of the given source.
        /// </summary>
        /// <param name="Source">Where the values come from.</param>
        /// <param name="Group">The id of the group the client belongs to.</param>
        /// <param name="Client">The id of the client; its instance.</param>
        /// <param name="Description">An optional multi-language description of the controller.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        public NTPClientController(INTPControllerSource  Source,
                                   String                Group,
                                   String                Client,
                                   I18NString?           Description   = null,
                                   CustomData?           CustomData    = null)

            : this(Source, Group, Client, false, Description, CustomData)

        { }

        private NTPClientController(INTPControllerSource  Source,
                                    String                Group,
                                    String                Client,
                                    Boolean               IsNew,
                                    I18NString?           Description,
                                    CustomData?           CustomData)

            : base(nameof(NTPClientController),
                   Client,
                   Description ?? I18NString.Create($"The time server '{Client}' of the group '{Group}' of this charging station (Secure Time Synchronization)."),
                   CustomData)

        {

            if (!IsNew && !Source.ClientsOf(Group).Contains(Client, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException($"The source has no client '{Client}' in the group '{Group}'!", nameof(Client));

            this.Client   = Client;
            this.Group    = Group;
            this.IsNew    = IsNew;

            // Written only by a source that takes a change: every write goes to
            // it with the others of its request, since what one variable may be
            // depends on the others.
            var setter    = Source as ISetVariablesSource;
            var answered  = new HashSet<String>(Source.ClientVariables, StringComparer.OrdinalIgnoreCase);
            var written   = new HashSet<String>(setter is not null ? Source.WritableClientVariables : [], StringComparer.OrdinalIgnoreCase);

            foreach (var variable in Variables.Where(variable => answered.Contains(variable.Name)))
                variableConfigs.Add(
                    variable.ToVariableConfig(() => Source.ClientValue(Client, variable.Name),
                                              written.Contains(variable.Name),
                                              Monitored:  true,
                                              Supported:  Source.SupportedClientValues(variable.Name))
                );

            if (written.Count > 0)
                SetVariablesSource = setter;

        }

        #endregion


        #region (static) NewInstance(Source, Group, Client)

        /// <summary>
        /// The controller of a client the source does not have yet, standing in
        /// for it while a SetVariables request that makes it is set: with the
        /// variables the source writes, and the source to write them.
        /// </summary>
        /// <param name="Source">Where the values of the client will come from.</param>
        /// <param name="Group">The id of the group the request puts the client into.</param>
        /// <param name="Client">The id of the new client; its instance.</param>
        public static NTPClientController NewInstance(INTPControllerSource  Source,
                                                      String                Group,
                                                      String                Client)

            => new (Source, Group, Client, true, null, null);

        #endregion

        #region (static) TryCheck(Client, Variable, Value, out Refusal)

        /// <summary>
        /// Whether the given variable of the paper can be set to the given value
        /// for the given client by its type, its limits and its values alone -
        /// or why not, as a SetVariables result says it. Whether the value fits
        /// the rest of the configuration is for the source to ask.
        /// </summary>
        /// <param name="Client">The id of the client, for the sentence.</param>
        /// <param name="Variable">The name of the variable, in any case.</param>
        /// <param name="Value">The value as it was sent.</param>
        /// <param name="Refusal">Why the value cannot be set.</param>
        public static Boolean TryCheck(String                                Client,
                                       String                                Variable,
                                       String?                               Value,
                                       [NotNullWhen(false)] out StatusInfo?  Refusal)

            => ControllerVariable.TryCheck(Variables, $"{nameof(NTPClientController)}[{Client}]", Variable, Value, out Refusal);

        #endregion

        #region (static) TryCheck(Source, Client, Variable, Value, out Refusal)

        /// <summary>
        /// Whether the given variable of the paper can be set to the given value
        /// for the given client by its type, its limits, its values and the
        /// values the given source supports of it - or why not, as a
        /// SetVariables result says it.
        /// </summary>
        /// <param name="Source">The source that would write it, saying what it supports.</param>
        /// <param name="Client">The id of the client, for the sentence.</param>
        /// <param name="Variable">The name of the variable, in any case.</param>
        /// <param name="Value">The value as it was sent.</param>
        /// <param name="Refusal">Why the value cannot be set.</param>
        public static Boolean TryCheck(INTPControllerSource                  Source,
                                       String                                Client,
                                       String                                Variable,
                                       String?                               Value,
                                       [NotNullWhen(false)] out StatusInfo?  Refusal)

            => ControllerVariable.TryCheck(Variables, $"{nameof(NTPClientController)}[{Client}]", Variable, Value, Source.SupportedClientValues, out Refusal);

        #endregion


        #region (static) AllOf(Source)

        /// <summary>
        /// The NTP client controllers of every client of every group of the
        /// given source. A client id named by a second group as well is left to
        /// the first, since a client belongs to exactly one group.
        /// </summary>
        /// <param name="Source">Where the values come from.</param>
        public static IEnumerable<NTPClientController> AllOf(INTPControllerSource Source)

            => Source.Groups.
                      Distinct  (StringComparer.OrdinalIgnoreCase).
                      SelectMany(group  => Source.ClientsOf(group).Select(client => (group, client))).
                      DistinctBy(member => member.client, StringComparer.OrdinalIgnoreCase).
                      Select    (member => new NTPClientController(Source, member.group, member.client));

        #endregion

    }

}
