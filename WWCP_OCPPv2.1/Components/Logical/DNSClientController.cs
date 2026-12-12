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
    /// The DNS client controller of the Secure DNS white paper (section 3.1.1):
    /// what applies to name resolution as a whole. It has no instance.
    /// </summary>
    /// <remarks>
    /// Its variables are those of the paper that the given source can answer,
    /// read from it at every read. A variable it cannot answer is left out, so
    /// that a CSMS asking for it learns it is unknown rather than reading an
    /// empty value as an answer.
    /// </remarks>
    public class DNSClientController : ALogicalComponentConfig
    {

        #region Data

        /// <summary>
        /// The variables of the paper, in its order.
        /// </summary>
        internal static readonly ControllerVariable[] Variables = [

            new ("Enabled",          DataTypes.Boolean,     "Whether names are resolved at all. Switched off, no name is resolved, the CSMS's included.",                                                   Writable: true),
            new ("QueryTimeout",     DataTypes.Decimal,     "How long one query may take.",                                                            MinLimit: 0.1m, MaxLimit: 120, InSeconds: true,  Writable: true),
            new ("MaxRetries",       DataTypes.Integer,     "How often an unanswered query is sent again.",                                            MinLimit: 0,    MaxLimit: 255,                   Writable: true),
            new ("RecursionDesired", DataTypes.OptionList,  "Whether queries ask the server to recurse: Set, Unset, or Default to leave each query as it is.", ValuesList: [ "Set", "Unset", "Default" ],  Writable: true),
            new ("UseCache",         DataTypes.Boolean,     "Whether answers are kept for their time to live.",                                                                                                             Writable: true),
            new ("DNSSECOK",         DataTypes.Boolean,     "Whether queries set the DNSSEC OK bit (RFC 3225).",                                                                                                            Writable: true),
            new ("FollowCNAMEs",     DataTypes.Boolean,     "Whether CNAME records are followed.",                                                                                                                          Writable: true),
            new ("MaxCNAMEFollows",  DataTypes.Integer,     "How many CNAME records are followed at most.",                                            MinLimit: 0,    MaxLimit: 255,                   Writable: true),
            new ("Servers",          DataTypes.String,      "The ids of the DNSServerController instances, comma separated, in the order the name servers are kept. A new id adds a name server, whose Address must be set in the same request; an id taken out removes it.", MaxItems: 16, Writable: true),
            new ("MaxServers",       DataTypes.Integer,     "The most DNSServerController instances this charging station takes."),
            new ("UDPPayloadSize",   DataTypes.Integer,     "The EDNS(0) UDP payload size this charging station announces."),
            new ("ClientSubnet",     DataTypes.String,      "The EDNS Client Subnet sent with queries (RFC 7871), or empty for none."),
            new ("EncryptedOnly",    DataTypes.Boolean,     "Whether only the name servers reached over TLS or HTTPS are asked: one over an unencrypted transport is not asked, and none can be added.",                     Writable: true),
            // White paper "DNS over OCPP", section 7.4: serving stale data (RFC 8767).
            new ("ServeStale",       DataTypes.Integer,     "How long an answer may still be used after its time to live has run out while no configured name server answers; 0 for never. A stale answer is handed on with a time to live of 30 seconds.", MinLimit: 0, MaxLimit: 604800, InSeconds: true, Writable: true),
            new ("ServerSource",     DataTypes.OptionList,  "System: the name servers of the operating system or the network. Manual: those of DNSServerController.", ValuesList: [ "System", "Manual" ], Writable: true),

            // DNS Push, section 7.2 of the white paper "DNS Push for OCPP".
            new ("PushNames",        DataTypes.String,      "Names the station subscribes to besides those it dials, comma separated, each as <name>/<type>, e.g. _ntske._tcp.time.example.org/SRV; at most 16 names in all, those dialled first.", MaxItems: 16, Writable: true, MayBeEmpty: true),
            // DNSSEC for pushed changes ("DNS Push in Operation", section 6.2). A list of
            // names, as PushNames: a MemberList would take its members from a ValuesList.
            new ("ValidateZones",    DataTypes.String,      "The zones whose pushed changes the station validates with DNSSEC before a connection moves, comma separated, at most 16. A change that does not validate moves nothing and raises DNSChangeBogus; the trust anchors are the root's and those of the station's configuration.", MaxItems: 16, Writable: true, MayBeEmpty: true),
            new ("DNSSECStatus",     DataTypes.OptionList,  "Whether validation can run: Off (no zone to validate), Validating, NoTime (the clock is not set by the time servers yet: nothing of these zones moves), NoTrustAnchor.", ValuesList: [ "Off", "Validating", "NoTime", "NoTrustAnchor" ]),
            new ("PushMoveSpread",   DataTypes.Integer,     "Within how many seconds, chosen at random, the station leaves a target whose records a push removed; 0 for at once. Kept and shown: the station does not move for a push yet, and uses pushed records at its next dial.", MinLimit: 0, MaxLimit: 86400, InSeconds: true, Writable: true),

            // Multicast DNS (mDNS-Concept.md, B.7), beyond the paper: names
            // under ".local" and the charging station's own name there.
            new ("MulticastEnabled",           DataTypes.Boolean,  "Whether names under .local are asked for by Multicast DNS (RFC 6762). Off unless switched on.",                                Writable: true),
            new ("MulticastInterfaces",        DataTypes.String,   "The network interfaces Multicast DNS uses, by name, comma separated; empty for every interface that is up and can multicast.", MaxItems: 32, Writable: true, MayBeEmpty: true),
            new ("MulticastIPv4",              DataTypes.Boolean,  "Whether Multicast DNS uses the IPv4 group 224.0.0.251.",                                                                        Writable: true),
            new ("MulticastIPv6",              DataTypes.Boolean,  "Whether Multicast DNS uses the IPv6 group ff02::fb.",                                                                           Writable: true),
            new ("MulticastResponderEnabled",  DataTypes.Boolean,  "Whether the charging station answers for its own name, MulticastHostName.local.",                                             Writable: true),
            new ("MulticastHostName",          DataTypes.String,   "The name the charging station answers for, without .local: one DNS label.",                         MaxLimit: 63,     Writable: true)

        ];

        #endregion

        #region (static) TryCheck(Variable, Value, out Refusal)

        /// <summary>
        /// Whether the given variable of the paper can be set to the given value
        /// by its type, its limits and its values alone - or why not, as a
        /// SetVariables result says it. Whether the value fits the rest of the
        /// configuration is for the source to ask.
        /// </summary>
        /// <param name="Variable">The name of the variable, in any case.</param>
        /// <param name="Value">The value as it was sent.</param>
        /// <param name="Refusal">Why the value cannot be set.</param>
        public static Boolean TryCheck(String                                Variable,
                                       String?                               Value,
                                       [NotNullWhen(false)] out StatusInfo?  Refusal)
        {

            var variable = Variables.FirstOrDefault(variable => String.Equals(variable.Name, Variable, StringComparison.OrdinalIgnoreCase));

            if (variable is null)
            {
                Refusal = new StatusInfo("NotFound", $"Unknown variable '{Variable}' of component '{nameof(DNSClientController)}'!");
                return false;
            }

            return variable.TryCheck(Value, $"{nameof(DNSClientController)}.{variable.Name}", out Refusal);

        }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create the DNS client controller of the given source.
        /// </summary>
        /// <param name="Source">Where the values come from.</param>
        /// <param name="Description">An optional multi-language description of the controller.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        public DNSClientController(IDNSControllerSource  Source,
                                   I18NString?           Description   = null,
                                   CustomData?           CustomData    = null)

            : base(nameof(DNSClientController),
                   null,
                   Description ?? I18NString.Create("How this charging station resolves names (Secure DNS)."),
                   CustomData)

        {

            // Written only by a source that takes a change: every write goes to
            // it with the others of its request, since what one variable may be
            // depends on the others.
            var setter   = Source as ISetVariablesSource;
            var answered = new HashSet<String>(Source.ClientVariables, StringComparer.OrdinalIgnoreCase) {
                               "Servers"
                           };
            var written  = new HashSet<String>(setter is not null ? Source.WritableClientVariables : [], StringComparer.OrdinalIgnoreCase);

            // Each may be monitored: a value changes on the page and from the
            // command line as well, without the CSMS asking. Servers is read
            // from the ids of the instances, so that the two cannot disagree.
            foreach (var variable in Variables.Where(variable => answered.Contains(variable.Name)))
                variableConfigs.Add(
                    variable.ToVariableConfig(variable.Name == "Servers"
                                                  ? () => String.Join(",", Source.ServerIds)
                                                  : () => Source.ClientValue(variable.Name),
                                              written.Contains(variable.Name),
                                              Monitored: true)
                );

            if (written.Count > 0)
                SetVariablesSource = setter;

        }

        #endregion

    }

}
