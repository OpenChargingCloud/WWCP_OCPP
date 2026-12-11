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

using System.Globalization;
using System.Text.RegularExpressions;

using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Configuration;

using OCPP16 = cloud.charging.open.protocols.OCPPv1_6;
using OCPP21 = cloud.charging.open.protocols.OCPPv2_1;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// The configuration keys of OCPP 1.6 the Secure Time Synchronization white
    /// paper gives the time servers (section 3.3): read from the node when a
    /// central system asks, and a change of one made as the CSMS of OCPP 2.1
    /// makes it - so that what one version may change, and what it comes to,
    /// is the other's as well.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A key is turned into the entries of a SetVariables request of the NTP
    /// controllers and handed to the same Device Model, with ACID where it is
    /// several: the same checks, the same refusals, the same log line naming
    /// the central system. Where they are all accepted the key is, and
    /// rejected otherwise - OCPP 1.6 has no reason to give.
    /// </para>
    /// <para>
    /// A list (CSL) is per server, in the order of "ntp.&lt;group&gt;.servers",
    /// which is the order of the group's servers in the file, switched-off ones
    /// included. A shorter list's last value holds for the servers after it, an
    /// empty entry takes the one before it - the default for the first - and a
    /// longer list is rejected. "ntp.&lt;group&gt;.servers" itself renames the
    /// servers at their places, adds new ones at the end, which take the
    /// ports, priority, root group and pin rules of the last one but none of
    /// its pins, and takes away the ones beyond its end.
    /// </para>
    /// <para>
    /// OCPP 1.6 changes one key at a time, so minInterval and maxInterval each
    /// set the one interval the node checks at, where 2.1 has to set both at
    /// once. Keys of the paper the node does not have - the common
    /// "ntp.reboot.allowJumps", as the node never steps its clock - are not
    /// listed, and a change of one is NotSupported. The common
    /// "ntp.reboot.noCertTimeCheck" is every server's
    /// NoCertTimeCheckAfterReboot: true where every server over TLS has it,
    /// and set on every one of them, whichever group it is in.
    /// "ntp.&lt;group&gt;.signedResponses" is the group's, where 2.1 has each
    /// server's SignedResponses: true where every server is asked, and set on
    /// every server. "ntske.&lt;group&gt;.servers" is a list like "aead": an
    /// empty entry is a server that is its own key exchange server.
    /// Groups cannot be made or taken away through 1.6.
    /// </para>
    /// <para>
    /// "ntske.&lt;group&gt;.aead" is a list like the others but for an empty
    /// entry, which is a server whose key exchange offers every algorithm, the
    /// server choosing - not the one before it. Read, a server reads as
    /// AEADAlgorithm does: what its entry names, or else what its last key
    /// exchange agreed on.
    /// </para>
    /// <para>
    /// The common "ntp.timeAdjustmentReportingThreshold" is ClockCtrlr's
    /// TimeAdjustmentReportingThreshold, and so the legal group's: listed
    /// where there is one, and "" for never, as in 2.1.
    /// </para>
    /// <para>
    /// A key exchange over SSH - section 7 of the white paper "NTS Key
    /// Establishment over SSH" - has keys of its own: "ntp.&lt;group&gt;.mode"
    /// is a list per server that takes NTSSSH as well - and NTPTLS, NTPSSH and
    /// NTP, which the legal group refuses -, read as one value
    /// where every server has it; "ntske.&lt;group&gt;.sshPorts",
    /// "sshUserNames" and "sshConnection" are lists per server,
    /// "ntske.&lt;group&gt;.sshHostKeyPins.n" and "sshHostCAs.n" the n-th
    /// server's, and the common "ntske.sshClientPublicKey" is the key the node
    /// signs in with, made at the first read, and read-only. Where SSHFP records
    /// may name a host key (white paper "SSH Host Key Fingerprints in the DNS",
    /// section 9), "ntske.&lt;group&gt;.sshfp" and "sshfpUpdates" are lists per
    /// server, and "ntske.&lt;group&gt;.sshfpHostKeyPins.n" the n-th server's
    /// adopted host keys, which only an empty value changes: it clears them.
    /// </para>
    /// <para>
    /// A list is written for the servers it applies to in their mode, and an
    /// entry for any other is left alone, whatever it says: a port of NTS-KE
    /// over TLS for a server over SSH, an SSH port for one over TLS or on the
    /// shared connection. A list that applies to none of the group's servers
    /// is rejected, so that a central system learns to switch the mode first,
    /// as 2.1 refuses those variables outside it. A server's own key of one
    /// that does not apply to it may be emptied, which changes nothing.
    /// </para>
    /// <para>
    /// A server over SSH on a connection of its own is held to a host key or
    /// a CA, and a key is one change: so, as "DNS-over-SSH" (section 7.5) has
    /// it for name servers, a host key or a CA pinned by
    /// "ntske.&lt;group&gt;.sshHostKeyPins.n" or "sshHostCAs.n" on a server
    /// not asked over SSH makes it one that is - NTSSSH where it had NTS,
    /// NTPSSH where it had NTPTLS or NTP - on a connection of its own, also
    /// where it shared one; Shared in "ntske.&lt;group&gt;.sshConnection" on
    /// such a server makes it one over SSH as well. "ntp.&lt;group&gt;.mode"
    /// alone cannot put a server over SSH on a connection of its own: it
    /// would be one nothing authenticates. A server added by
    /// "ntp.&lt;group&gt;.servers" goes over SSH as the last one goes only
    /// on the shared connection or with the last one's CAs.
    /// </para>
    /// </remarks>
    public sealed partial class NTSDeviceModel : OCPP16.CP.IConfigurationKeySource
    {

        #region Data

        /// <summary>
        /// The keys of every group, by the name after "ntp.&lt;group&gt;." or
        /// "ntske.&lt;group&gt;.": the variable of NTPClientGroupController it
        /// is, or of NTPClientController for a list - and its default.
        /// </summary>
        private static readonly (String Key, String Variable, Boolean PerServer, String Default)[] groupKeys16 = [
            ("ntp.enabled",              "Enabled",          false,  ""),
            ("ntp.servers",              "ServerURL",        true,   ""),
            ("ntp.ports",                "ServerPort",       true,   "123"),
            ("ntp.mode",                 "Mode",             true,   "NTS"),
            ("ntp.versions",             "Versions",         true,   "v4"),
            ("ntp.negotiatedVersion",    "NegotiatedVersion",true,   ""),
            ("ntp.priority",             "Priority",         true,   "0"),
            ("ntp.minInterval",          "MinInterval",      false,  ""),
            ("ntp.maxInterval",          "MaxInterval",      false,  ""),
            ("ntp.timeout",              "Timeout",          false,  ""),
            ("ntp.minServers",           "MinServers",       false,  ""),
            ("ntp.maxDeviation",         "MaxDeviation",     false,  ""),
            ("ntp.errorLogging",         "ErrorLogging",     false,  ""),
            ("ntp.maxErrors",            "MaxErrors",        false,  ""),
            ("ntp.preflight",            "Preflight",        false,  ""),
            ("ntp.signedResponses",      "SignedResponses",  false,  "false"),
            ("ntp.rootCAs",              "RootCAs",          true,   ""),
            ("ntp.delayAsym",            "DelayAsymmetry",   true,   "0"),
            ("ntp.delayVarAsym",         "DelayVarAsymmetry",true,   "0"),
            ("ntske.ports",              "NTSKEServerPort",  true,   "4460"),
            ("ntske.servers",            "NTSKEServerURL",   true,   ""),
            ("ntske.onPinMismatch",      "OnPinMismatch",    true,   "Refuse"),
            ("ntske.trustOnFirstUse",    "TrustOnFirstUse",  true,   "None"),
            ("ntske.aead",               "AEADAlgorithm",    true,   ""),
            ("ntske.minRefresh",         "MinRefresh",       true,   "43200"),
            ("ntske.maxRefresh",         "MaxRefresh",       true,   "86400"),
            ("ntske.sshPorts",           "SSHPort",          true,   NTSServerSSH.DefaultPort.ToString()),
            ("ntske.sshUserNames",       "SSHUserName",      true,   NTSServerSSH.DefaultUser),
            ("ntske.sshConnection",      "SSHConnection",    true,   "Dedicated"),
            ("ntske.sshfp",              "SSHFP",            true,   "DNSSEC"),
            ("ntske.sshfpUpdates",       "SSHFPUpdates",     true,   "Follow")
        ];

        /// <summary>
        /// The keys of the legal group alone.
        /// </summary>
        private static readonly (String Key, String Variable)[] legalKeys16 = [
            ("ntp.authority",            "LegalTimeAuthority"),
            ("ntp.tolerance",            "LegalTimeTolerance"),
            ("ntp.maxAge",               "LegalTimeMaxAge")
        ];

        /// <summary>
        /// The pins of the n-th server, numbered from 1.
        /// </summary>
        private static readonly (String Key, String Variable)[] pinKeys16 = [
            ("ntske.certificatePins",    "CertificatePins"),
            ("ntske.rootPins",           "RootPins"),
            ("ntske.sshHostKeyPins",     "SSHHostKeyPins"),
            ("ntske.sshHostCAs",         "SSHHostCAs"),
            ("ntske.sshfpHostKeyPins",   "SSHFPHostKeyPins")
        ];

        /// <summary>
        /// The common key of the reporting threshold, ClockCtrlr's
        /// TimeAdjustmentReportingThreshold.
        /// </summary>
        private const String thresholdKey16 = "ntp.timeAdjustmentReportingThreshold";

        /// <summary>
        /// The common key of the key the node signs in with at the SSH servers
        /// of its time servers, SSHClientPublicKey: read-only.
        /// </summary>
        private const String clientKeyKey16 = "ntske.sshClientPublicKey";

        /// <summary>
        /// The common key of NoCertTimeCheckAfterReboot of every server over
        /// TLS, whichever group it is in.
        /// </summary>
        private const String noCertTimeCheckKey16 = "ntp.reboot.noCertTimeCheck";

        /// <summary>
        /// The modes a server's key exchange goes in, as 2.1 writes them.
        /// </summary>
        private static readonly IReadOnlyList<String> modes16 = TimeServerModes.All;

        private static readonly Regex key16 = new (@"^(ntp|ntske)\.([a-z][a-z0-9-]*)\.([A-Za-z]+)(?:\.([1-9][0-9]*))?$",
                                                   RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        #endregion


        #region Keys

        /// <summary>
        /// The keys of every group there is now, with one pair of pin keys per
        /// server of it.
        /// </summary>
        public IEnumerable<String> Keys
        {
            get
            {

                var keys = new List<String>();

                if (node.NTSGroupOf(NTSGroup.LegalId) is not null)
                    keys.Add(thresholdKey16);

                if (Groups.Any())
                {
                    keys.Add(clientKeyKey16);
                    keys.Add(noCertTimeCheckKey16);
                }

                foreach (var group in Groups)
                {

                    foreach (var (key, _, _, _) in groupKeys16)
                        keys.Add(NameOf(key, group));

                    if (String.Equals(group, NTSGroup.LegalId, StringComparison.OrdinalIgnoreCase))
                        foreach (var (key, _) in legalKeys16)
                            keys.Add(NameOf(key, group));

                    var count = ClientsOf(group).Count();

                    foreach (var (key, _) in pinKeys16)
                        for (var n = 1; n <= count; n++)
                            keys.Add($"{NameOf(key, group)}.{n}");

                }

                return keys;

            }
        }

        #endregion

        #region Get(Key)

        /// <summary>
        /// The key of this name with what it says now, or null where it is none
        /// of the time servers' keys.
        /// </summary>
        public OCPP16.ConfigurationKey? Get(String Key)
        {

            if (IsThresholdKey(Key))
                return node.NTSGroupOf(NTSGroup.LegalId) is not null
                           ? new OCPP16.ConfigurationKey(thresholdKey16, OCPP16.AccessRights.ReadWrite, ClockValue("TimeAdjustmentReportingThreshold") ?? "")
                           : null;

            // The node's own key, whichever server asks for it, made at the
            // first read as SSHClientPublicKey is: read-only, as in 2.1.
            if (IsClientKeyKey(Key))
                return Groups.Any()
                           ? new OCPP16.ConfigurationKey(clientKeyKey16, OCPP16.AccessRights.ReadOnly, node.NTSKEClientPublicKey ?? "")
                           : null;

            // Every server's, of every group: true where every server over TLS
            // has it.
            if (IsNoCertTimeCheckKey(Key))
                return Groups.Any()
                           ? new OCPP16.ConfigurationKey(noCertTimeCheckKey16,
                                                         OCPP16.AccessRights.ReadWrite,
                                                         OverTLS() is { Length: > 0 } overTLS &&
                                                         overTLS.All(client => ClientValue(client, "NoCertTimeCheckAfterReboot") == "true") ? "true" : "false")
                           : null;

            if (!TryKey(Key, out var group, out var name, out var variable, out var perServer, out var number))
                return null;

            var clients = ClientsOf(group).ToArray();
            String? value;

            if (number is Int32 n)
            {

                if (n > clients.Length)
                    return null;

                value = ClientValue(clients[n - 1], variable);

            }

            // A list per server, but one value where every server has it - as
            // 1.6 wrote it before a key exchange went over SSH.
            else if (variable == "Mode")
            {
                var modes = clients.Select(client => ClientValue(client, variable) ?? "NTS").ToArray();
                value     = modes.Distinct().Count() > 1
                                ? String.Join(",", modes)
                                : modes.FirstOrDefault() ?? "NTS";
            }

            // The versions of a server are a list of their own, so within its
            // entry they are separated by spaces: "v5 v4, v4".
            else if (variable == "Versions")
                value = String.Join(",", clients.Select(client => VersionsOf16(ClientValue(client, variable))));

            else if (perServer)
                value = String.Join(",", clients.Select(client => ClientValue(client, variable) ?? ""));

            // The group's in 1.6 and each server's in 2.1: true where every
            // server of the group is asked.
            //   Of the servers with NTS: the others have no signed responses.
            else if (variable == "SignedResponses")
                value = clients.Where(client => AppliesTo(client, variable)).ToArray() is { Length: > 0 } signing &&
                        signing.All(client => ClientValue(client, variable) == "true") ? "true" : "false";

            else
                value = GroupValue(group, variable);

            return value is null
                       ? null
                       : new OCPP16.ConfigurationKey(name,
                                                     variable == "NegotiatedVersion" ? OCPP16.AccessRights.ReadOnly : OCPP16.AccessRights.ReadWrite,
                                                     value);

        }

        #endregion

        #region ChangeAsync(Key, Value, Sender, CancellationToken = default)

        /// <summary>
        /// Change the key of this name as the CSMS of OCPP 2.1 changes the
        /// variables it stands for - or answer null where it is none of the
        /// time servers' keys.
        /// </summary>
        public async Task<OCPP16.ConfigurationStatus?> ChangeAsync(String             Key,
                                                                   String             Value,
                                                                   String?            Sender,
                                                                   CancellationToken  CancellationToken = default)
        {

            if (IsThresholdKey(Key))
                return Get(Key) is null
                           ? null
                           : await SetAsync([ new OCPP21.SetVariableData(new OCPP21.Component(OCPP21.ClockController.ComponentName),
                                                                         new OCPP21.Variable("TimeAdjustmentReportingThreshold"),
                                                                         Value.Trim()) ],
                                            Sender,
                                            CancellationToken);

            if (IsClientKeyKey(Key))
                return Get(Key) is null
                           ? null
                           : OCPP16.ConfigurationStatus.Rejected;

            // Set on every server over TLS, of every group, as 2.1 sets each
            // one; a server over SSH or without TLS shows no certificate.
            if (IsNoCertTimeCheckKey(Key))
            {

                if (Get(Key) is null)
                    return null;

                if (Value.Trim().ToLowerInvariant() is not ("true" or "false"))
                    return OCPP16.ConfigurationStatus.Rejected;

                var overTLS = OverTLS();

                if (overTLS.Length == 0)
                    return Value.Trim().ToLowerInvariant() == "true"
                               ? OCPP16.ConfigurationStatus.Rejected
                               : OCPP16.ConfigurationStatus.Accepted;

                return await SetAsync([ .. overTLS.Select(client => ClientEntry(client, "NoCertTimeCheckAfterReboot", Value.Trim().ToLowerInvariant())) ],
                                      Sender,
                                      CancellationToken);

            }

            if (Get(Key) is null ||
                !TryKey(Key, out var group, out _, out var variable, out var perServer, out var number))
            {
                return null;
            }

            // What each server's last key exchange agreed to: read-only, as in 2.1.
            if (variable == "NegotiatedVersion")
                return OCPP16.ConfigurationStatus.Rejected;

            var clients  = ClientsOf(group).ToArray();
            var entries  = new List<OCPP21.SetVariableData>();

            // The n-th server's own key: refused where it does not apply in its
            // mode, as 2.1 refuses it - but emptied, it changes nothing. A host
            // key or a CA pinned on a server not asked over SSH on a connection
            // of its own makes it one that is: a key is one change, and a server
            // over SSH is never held to nothing (as "DNS-over-SSH", section 7.5,
            // has it for name servers).
            if (number is Int32 n)
            {

                var client = clients[n - 1];

                if (!AppliesTo(client, variable))
                {

                    if (Value.Trim().Length == 0)
                        return OCPP16.ConfigurationStatus.Accepted;

                    if (variable is not ("SSHHostKeyPins" or "SSHHostCAs"))
                        return OCPP16.ConfigurationStatus.Rejected;

                    if (OverSSHMode(ClientValue(client, "Mode")) is String overSSH)
                        entries.Add(ClientEntry(client, "Mode",          overSSH));
                    else
                        entries.Add(ClientEntry(client, "SSHConnection", "Dedicated"));

                }

                entries.Add(ClientEntry(client, variable, Value.Trim()));

            }

            // Each server's mode, where it is another: switched, a server
            // leaves behind what only the other mode has, as in 2.1.
            else if (variable == "Mode")
            {

                if (!TryList(Value, clients.Length, DefaultOf(variable), out var values))
                    return OCPP16.ConfigurationStatus.Rejected;

                for (var index = 0; index < clients.Length; index++)
                {

                    if (modes16.FirstOrDefault(mode => String.Equals(mode, values[index], StringComparison.OrdinalIgnoreCase)) is not String mode)
                        return OCPP16.ConfigurationStatus.Rejected;

                    if (ClientValue(clients[index], variable) != mode)
                        entries.Add(ClientEntry(clients[index], variable, mode));

                }

            }

            // Every server of the group with NTS, as 2.1 sets each one; one
            // without NTS has no signed responses to ask for.
            else if (variable == "SignedResponses")
            {

                if (Value.Trim().ToLowerInvariant() is not ("true" or "false"))
                    return OCPP16.ConfigurationStatus.Rejected;

                var signing = clients.Where(client => AppliesTo(client, variable)).ToArray();

                if (signing.Length == 0 && Value.Trim().ToLowerInvariant() == "true")
                    return OCPP16.ConfigurationStatus.Rejected;

                foreach (var client in signing)
                    entries.Add(ClientEntry(client, variable, Value.Trim().ToLowerInvariant()));

            }

            else if (variable is "MinInterval" or "MaxInterval")
            {
                entries.Add(GroupEntry(group, "MinInterval", Value.Trim()));
                entries.Add(GroupEntry(group, "MaxInterval", Value.Trim()));
            }

            else if (variable == "ServerURL")
            {
                if (!TryServers(group, clients, Value, entries))
                    return OCPP16.ConfigurationStatus.Rejected;
            }

            else if (perServer)
            {

                // The user name a list begins with where it names none is the one
                // of each server's mode - "ntske" in NTSSSH, "ntp" in NTPSSH (section
                // 10.7 of the white paper "NTS Key Establishment over SSH") - and an
                // empty one is what the Device Model writes for it.
                if (!TryList(Value, clients.Length, variable == "SSHUserName" ? "" : DefaultOf(variable), out var values, EmptyIsUnset: variable is "AEADAlgorithm" or "NTSKEServerURL"))
                    return OCPP16.ConfigurationStatus.Rejected;

                if (variable == "SSHConnection")
                {

                    if (values.Any(value => value.ToLowerInvariant() is not ("dedicated" or "shared")))
                        return OCPP16.ConfigurationStatus.Rejected;

                    // As the Device Model writes them, whatever case they came in.
                    values = [.. values.Select(value => value.ToLowerInvariant() == "shared" ? "Shared" : "Dedicated")];

                }

                // A server's versions, separated by spaces, as the Device Model's
                // SequenceList writes them: separated by commas.
                if (variable == "Versions")
                    values = [.. values.Select(value => String.Join(",", value.Split(' ', StringSplitOptions.RemoveEmptyEntries)))];

                // Written for the servers it applies to in their mode, and
                // refused where that is none of them. Shared on a server not
                // asked over SSH makes it one that is, on that connection (as
                // "DNS-over-SSH", section 7.5, has it for name servers).
                var applies = clients.Select(client => AppliesTo(client, variable)).ToArray();

                if (variable == "SSHConnection")
                    for (var index = 0; index < clients.Length; index++)
                        if (!applies[index] && values[index] == "Shared" &&
                            OverSSHMode(ClientValue(clients[index], "Mode")) is String overSSH)
                        {
                            entries.Add(ClientEntry(clients[index], "Mode", overSSH));
                            applies[index] = true;
                        }

                if (clients.Length > 0 && !applies.Any(applying => applying))
                    return OCPP16.ConfigurationStatus.Rejected;

                for (var index = 0; index < clients.Length; index++)
                    if (applies[index])
                        entries.Add(ClientEntry(clients[index], variable, values[index]));

            }

            else
                entries.Add(GroupEntry(group, variable, Value.Trim()));

            if (entries.Count == 0)
                return OCPP16.ConfigurationStatus.Accepted;

            return await SetAsync(entries, Sender, CancellationToken);

        }

        #endregion


        #region (private) SetAsync(Entries, Sender, CancellationToken)

        /// <summary>
        /// The entries a key stands for, set as the CSMS of OCPP 2.1 sets them,
        /// with ACID where they are several: accepted where all of them are.
        /// </summary>
        private async Task<OCPP16.ConfigurationStatus> SetAsync(List<OCPP21.SetVariableData>  Entries,
                                                                String?                       Sender,
                                                                CancellationToken             CancellationToken)
        {

            OCPP21.ComponentConfig[] components = [ new OCPP21.ClockController(this), .. OCPP21.NTPController.AllOf(this) ];

            var results = await OCPP21.DeviceModel.SetVariablesAsync(
                                    new OCPP21.CSMS.SetVariablesRequest(
                                        Destination:           SourceRouting.CSMS,
                                        VariableData:          Entries,
                                        DataConsistencyModel:  Entries.Count > 1 ? OCPP21.DataConsistencyModel.ACID : null,
                                        NetworkPath:           NetworkingNode_Id.TryParse(Sender ?? "", out var sender)
                                                                   ? NetworkPath.From(sender)
                                                                   : NetworkPath.Empty
                                    ),
                                    (name, evse) => components.Where(component => String.Equals(component.Name, name, StringComparison.OrdinalIgnoreCase)),
                                    CancellationToken,
                                    NewInstance
                                );

            return results.All(result => result.AttributeStatus == OCPP21.SetVariableStatus.Accepted)
                       ? OCPP16.ConfigurationStatus.Accepted
                       : OCPP16.ConfigurationStatus.Rejected;

        }

        #endregion


        #region (private) TryServers(Group, Clients, Value, Entries)

        /// <summary>
        /// The entries "ntp.&lt;group&gt;.servers" stands for: a new host for a
        /// server at its place, a new server at the end with what the last one
        /// is held to beside its pins, and the group's list without the servers
        /// beyond the end.
        /// </summary>
        private Boolean TryServers(String                        Group,
                                   String[]                      Clients,
                                   String                        Value,
                                   List<OCPP21.SetVariableData>  Entries)
        {

            if (!TryList(Value, null, "", out var hosts) || hosts.Any(host => host.Length == 0))
                return false;

            var ids    = new List<String>();
            var taken  = new HashSet<String>(Groups.SelectMany(ClientsOf), StringComparer.OrdinalIgnoreCase);

            for (var index = 0; index < hosts.Count; index++)
            {

                if (index < Clients.Length)
                {

                    ids.Add(Clients[index]);

                    if (!String.Equals(ClientValue(Clients[index], "ServerURL"), hosts[index], StringComparison.OrdinalIgnoreCase))
                        Entries.Add(ClientEntry(Clients[index], "ServerURL", hosts[index]));

                    continue;

                }

                // Named as the node names a server that has no id of its own,
                // and made with what the last server is held to beside its
                // pins: what "the last value repeats" says of every other list.
                var id = Enumerable.Range(1, Int32.MaxValue - 1).Select(n => $"{Group}-{n}").First(candidate => !taken.Contains(candidate));

                taken.Add(id);
                ids.  Add(id);

                Entries.Add(ClientEntry(id, "ServerURL", hosts[index]));

                if (Clients.Length > 0)
                {

                    // Its key exchange as the last one's goes: over SSH, on
                    // the shared connection or one of its own, with the CAs
                    // whose host certificates for its own name it believes -
                    // but no host key the last one is pinned to.
                    // In the last one's mode.
                    var lastMode    = ClientValue(Clients[^1], "Mode") ?? TimeServerModes.NTS;
                    var lastOverSSH = lastMode is TimeServerModes.NTSSSH or TimeServerModes.NTPSSH;
                    var lastShared  = lastOverSSH && ClientValue(Clients[^1], "SSHConnection") == "Shared";
                    var lastCAs     = lastOverSSH && !lastShared && ClientValue(Clients[^1], "SSHHostCAs") is { Length: > 0 };

                    // Over SSH on a connection of its own only with the last
                    // one's CAs to be held to: it has no host key of its own to
                    // be believed by yet, and goes as a new server goes until
                    // its own keys say otherwise (as "DNS-over-SSH", section
                    // 7.5, has it for name servers).
                    var asLast      = !lastOverSSH || lastShared || lastCAs;

                    if (asLast && lastMode != TimeServerModes.NTS)
                    {

                        Entries.Add(ClientEntry(id, "Mode", lastMode));

                        if (lastShared)
                            Entries.Add(ClientEntry(id, "SSHConnection", "Shared"));

                    }

                    // What a mismatch comes to only where it gets something a
                    // mismatch can be found against: the last one's CAs, or
                    // what it is to learn on first use - not its pins.
                    var somethingToMismatch = lastCAs ||
                                              (!lastOverSSH && ClientValue(Clients[^1], "TrustOnFirstUse") is String learning &&
                                               learning.Length > 0 && !String.Equals(learning, "None", StringComparison.OrdinalIgnoreCase));

                    foreach (var variable in new[] { "ServerPort", "NTSKEServerPort", "Priority", "RootCAs", "OnPinMismatch", "TrustOnFirstUse", "SSHPort", "SSHUserName", "SSHHostCAs" })
                        if (AppliesTo(Clients[^1], variable) &&
                            (asLast || variable is not ("SSHPort" or "SSHUserName" or "SSHHostCAs" or "OnPinMismatch")) &&
                            (variable != "OnPinMismatch" || somethingToMismatch) &&
                            ClientValue(Clients[^1], variable) is String last && last.Length > 0 &&
                            (variable is not ("SSHPort" or "SSHUserName") || last != DefaultOf(variable, lastMode)))
                        {
                            Entries.Add(ClientEntry(id, variable, last));
                        }

                    // The AEAD algorithm its entry offers, and not what
                    // AEADAlgorithm reads where it names none - the one its
                    // last key exchange agreed on, which the new server would
                    // then be held to offer alone.
                    if (AEADSetFor(Clients[^1]) is { Length: > 0 } aead)
                        Entries.Add(ClientEntry(id, "AEADAlgorithm", aead));

                }

            }

            if (!ids.SequenceEqual(Clients, StringComparer.OrdinalIgnoreCase))
                Entries.Insert(0, GroupEntry(Group, "Clients", String.Join(",", ids)));

            return true;

        }

        #endregion

        #region (private static) TryList(Value, Count, Default, out Values)

        /// <summary>
        /// A comma separated list as the paper reads it: an empty entry is the
        /// one before it - the default for the first - and where a count is
        /// given, a shorter list's last value holds for the rest, and a longer
        /// one is no list for it.
        /// </summary>
        /// <param name="EmptyIsUnset">Whether an empty entry is a server for which nothing is set, rather than the one before it: for the AEAD algorithm, where "" offers every one, and the key exchange server, where "" is the server itself.</param>
        private static Boolean TryList(String                 Value,
                                       Int32?                 Count,
                                       String                 Default,
                                       out List<String>       Values,
                                       Boolean                EmptyIsUnset = false)
        {

            Values = [];

            var written = Value.Trim().Length == 0 ? [] : Value.Split(',').Select(entry => entry.Trim()).ToArray();

            if (Count is Int32 count && written.Length > count)
                return false;

            var previous = Default;

            foreach (var entry in written)
            {
                previous = entry.Length > 0 || EmptyIsUnset ? entry : previous;
                Values.Add(previous);
            }

            while (Count is Int32 wanted && Values.Count < wanted)
                Values.Add(previous);

            return true;

        }

        #endregion

        #region (private static) TryKey(Key, out Group, out Name, out Variable, out PerServer, out Number)

        /// <summary>
        /// A key of the paper this node has: its group, its name as the paper
        /// writes it, the variable it stands for, whether it is a list per
        /// server, and the number of the server for a pin key.
        /// </summary>
        private Boolean TryKey(String       Key,
                               out String   Group,
                               out String   Name,
                               out String   Variable,
                               out Boolean  PerServer,
                               out Int32?   Number)
        {

            Group      = "";
            Name       = "";
            Variable   = "";
            PerServer  = false;
            Number     = null;

            var match  = key16.Match(Key.Trim());

            if (!match.Success)
                return false;

            var prefix  = match.Groups[1].Value.ToLowerInvariant();
            var group   = Groups.FirstOrDefault(id => String.Equals(id, match.Groups[2].Value, StringComparison.OrdinalIgnoreCase));
            var name    = $"{prefix}.{match.Groups[3].Value}";

            if (group is null)
                return false;

            Group = group;

            if (match.Groups[4].Success)
            {

                if (pinKeys16.FirstOrDefault(pin => String.Equals(pin.Key, name, StringComparison.OrdinalIgnoreCase)) is not { Key: not null } pin)
                    return false;

                Number    = Int32.Parse(match.Groups[4].Value);
                Variable  = pin.Variable;
                Name      = $"{NameOf(pin.Key, group)}.{Number}";
                return true;

            }

            if (groupKeys16.FirstOrDefault(entry => String.Equals(entry.Key, name, StringComparison.OrdinalIgnoreCase)) is { Key: not null } known)
            {
                Variable   = known.Variable;
                PerServer  = known.PerServer;
                Name       = NameOf(known.Key, group);
                return true;
            }

            if (String.Equals(group, NTSGroup.LegalId, StringComparison.OrdinalIgnoreCase) &&
                legalKeys16.FirstOrDefault(entry => String.Equals(entry.Key, name, StringComparison.OrdinalIgnoreCase)) is { Key: not null } legal)
            {
                Variable  = legal.Variable;
                Name      = NameOf(legal.Key, group);
                return true;
            }

            return false;

        }

        #endregion

        #region (private static) OverSSHMode(Mode)

        /// <summary>
        /// The mode over SSH a server in the given mode goes to where a key of
        /// SSH puts it there - its key exchange over SSH where it had NTS, its
        /// NTP over SSH where it had none - or null where it is over SSH
        /// already.
        /// </summary>
        private static String? OverSSHMode(String? Mode)

            => Mode switch {
                   TimeServerModes.NTSSSH or TimeServerModes.NTPSSH  => null,
                   TimeServerModes.NTPTLS or TimeServerModes.NTP     => TimeServerModes.NTPSSH,
                   _                                                 => TimeServerModes.NTSSSH
               };

        #endregion

        #region (private) AppliesTo(Client, Variable)

        /// <summary>
        /// Whether a variable of a server applies to it in its mode: nothing of
        /// TLS over SSH, nothing of SSH over TLS, and on a shared connection
        /// none of a connection of its own - section 7 of the white paper "NTS
        /// Key Establishment over SSH".
        /// </summary>
        /// <summary>
        /// A server's Versions as its entry of "ntp.&lt;group&gt;.versions"
        /// writes it: "v5,v4" of 2.1 as "v5 v4".
        /// </summary>
        private static String VersionsOf16(String? Versions)

            => String.Join(" ", (Versions ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

        private Boolean AppliesTo(String  Client,
                                  String  Variable)
        {

            var mode     = ClientValue(Client, "Mode") ?? TimeServerModes.NTS;
            var overSSH  = mode is TimeServerModes.NTSSSH or TimeServerModes.NTPSSH;
            var withNTS  = mode is TimeServerModes.NTS    or TimeServerModes.NTSSSH;
            var shared   = overSSH &&
                           ClientValue(Client, "SSHConnection")        == "Shared";

            // Without NTS nothing of the key exchange, in NTP over SSH no port of
            // NTP, in NTP without authentication no certificate (section 10.7 of
            // "NTS Key Establishment over SSH", section 3.2.4 of "Secure Time
            // Synchronization").
            return Variable switch {
                "NTSKEServerPort" or "NTSKEServerURL"                        =>  mode == TimeServerModes.NTS,
                "RootCAs"         or "CertificatePins" or
                "RootPins"        or "TrustOnFirstUse"                       =>  mode is TimeServerModes.NTS or TimeServerModes.NTPTLS,
                "AEADAlgorithm"   or "MinRefresh"      or
                "MaxRefresh"      or "SignedResponses"                       =>  withNTS,
                "NoCertTimeCheckAfterReboot"                                 =>  mode is TimeServerModes.NTS or TimeServerModes.NTPTLS,
                "ServerPort"                                                 =>  mode != TimeServerModes.NTPSSH,
                "SSHConnection"                                              =>  overSSH,
                "SSHPort"         or "SSHUserName"    or
                "SSHHostKeyPins"  or "SSHHostCAs"     or
                "SSHFP"           or "SSHFPUpdates"   or
                "SSHFPHostKeyPins"                                           =>  overSSH && !shared,
                "OnPinMismatch"                                              => !shared && mode != TimeServerModes.NTP,
                _                                                            =>  true
            };

        }

        #endregion

        #region (private static) IsThresholdKey(Key) / IsClientKeyKey(Key)

        private static Boolean IsThresholdKey(String Key)

            => String.Equals(Key.Trim(), thresholdKey16, StringComparison.OrdinalIgnoreCase);

        private static Boolean IsClientKeyKey(String Key)

            => String.Equals(Key.Trim(), clientKeyKey16, StringComparison.OrdinalIgnoreCase);

        private static Boolean IsNoCertTimeCheckKey(String Key)

            => String.Equals(Key.Trim(), noCertTimeCheckKey16, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// The servers over TLS of every group, whose certificate's validity
        /// can wait for a time found.
        /// </summary>
        private String[] OverTLS()

            => [.. Groups.SelectMany(ClientsOf).Where(client => AppliesTo(client, "NoCertTimeCheckAfterReboot"))];

        #endregion

        #region (private static) NameOf / DefaultOf / GroupEntry / ClientEntry

        /// <summary>
        /// "ntp.minServers" of the group "legal": "ntp.legal.minServers".
        /// </summary>
        private static String NameOf(String  Key,
                                     String  Group)
        {
            var dot = Key.IndexOf('.');
            return $"{Key[..dot]}.{Group}{Key[dot..]}";
        }

        private static String DefaultOf(String Variable)

            => groupKeys16.FirstOrDefault(entry => entry.Variable == Variable).Default ?? "";

        /// <summary>
        /// The default of a variable for a server in the given mode: the user
        /// name of NTPSSH is "ntp", not the "ntske" of NTSSSH.
        /// </summary>
        private static String DefaultOf(String Variable, String Mode)

            => Variable == "SSHUserName" && Mode == TimeServerModes.NTPSSH
                   ? TimeServerModes.DefaultNTPOverSSHUser
                   : DefaultOf(Variable);

        private static OCPP21.SetVariableData GroupEntry(String  Group,
                                                         String  Variable,
                                                         String  Value)

            => new (new OCPP21.Component("NTPClientGroupController", Group), new OCPP21.Variable(Variable), Value);

        private static OCPP21.SetVariableData ClientEntry(String  Client,
                                                          String  Variable,
                                                          String  Value)

            => new (new OCPP21.Component("NTPClientController", Client), new OCPP21.Variable(Variable), Value);

        #endregion

    }

}
