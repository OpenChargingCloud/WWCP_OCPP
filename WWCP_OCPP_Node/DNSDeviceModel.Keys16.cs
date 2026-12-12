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

using Newtonsoft.Json.Linq;

using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.Node.Configuration;

using OCPP16 = cloud.charging.open.protocols.OCPPv1_6;
using OCPP21 = cloud.charging.open.protocols.OCPPv2_1;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// The configuration keys of OCPP 1.6 the Secure DNS white paper gives the
    /// name servers (section 3.2): read from the node when a central system
    /// asks, and a change of one made as the CSMS of OCPP 2.1 makes it - so
    /// that what one version may change, and what it comes to, is the other's
    /// as well.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A key is turned into the entries of a SetVariables request of
    /// DNSClientController and the DNSServerController of each server and
    /// handed to this model, with ACID where it is several: the same checks,
    /// the same pre-flight for the names of the CSMS, the same log line naming
    /// the central system. Where they are all accepted the key is, and
    /// rejected otherwise - OCPP 1.6 has no reason to give.
    /// </para>
    /// <para>
    /// A list (CSL) is per server, in the order of "dns.servers", and the n-th
    /// entry is the server of the n-th id of DNSClientController.Servers. A
    /// shorter list's last value holds for the servers after it, an empty
    /// entry takes the one before it - the default for the first - and a
    /// longer list is rejected. "dns.ports" and "dns.queryTimeouts" are the
    /// exceptions: an empty or missing entry there means the port of that
    /// server's transport and the timeout of "dns.queryTimeout", because one
    /// repeated from the server before would be the wrong one as soon as the
    /// servers differ.
    /// </para>
    /// <para>
    /// "dns.servers" changes the addresses at their places, which keep their
    /// ids, adds new servers at the end, each with the next free id, which take
    /// the transport, pin rules and group of roots of the last one as the lists
    /// say, but none of its pins, and takes away the ones beyond its end - all
    /// through DNSClientController.Servers as OCPP 2.1 would.
    /// </para>
    /// <para>
    /// The keys of a name server over SSH are those of the white paper "DNS
    /// over SSH" (section 7.5). A key is one change, and the rules for such a
    /// server (its section 7.2) are about several variables at once - one
    /// over SSH must be believable, and nothing of SSH may be set on one that
    /// is not - so a key that could never be set by itself says what goes
    /// with it. A host key or a CA pinned by "dns.sshHostKeyPins.n" or
    /// "dns.sshHostCAs.n", or "Shared" in "dns.sshConnection", makes that
    /// server one asked over SSH, on the connection the key is about; and
    /// "dns.transports" taking a server away from SSH takes what it had there
    /// with it. "dns.transports" alone cannot make a server one over SSH: it
    /// would be one nothing authenticates. In "dns.sshUserNames" and
    /// "dns.sshConnection" an empty or missing entry is that server's own
    /// default - the station's identity, and Dedicated - and not the entry
    /// before it: a login or a shared connection repeated onto the next
    /// server would sign in, or look for an SSH peer, where nobody meant to.
    /// </para>
    /// <para>
    /// Where SSHFP records may name the host key of a name server over SSH -
    /// white paper "SSH Host Key Fingerprints in the DNS", section 9 -,
    /// "dns.sshfp" and "dns.sshfpUpdates" are lists per server whose empty or
    /// missing entry is the default, DNSSEC and Follow, and so the entry of
    /// every server not asked over SSH; "dns.sshfpHostKeyPins.n" are the host
    /// keys the n-th server adopted from them, which only an empty value
    /// changes: it clears them.
    /// </para>
    /// </remarks>
    public sealed partial class DNSDeviceModel : OCPP16.CP.IConfigurationKeySource
    {

        #region Data

        /// <summary>
        /// The keys of the paper the node can answer: the variable each stands
        /// for, whether it is a list per server, and the default of a list.
        /// </summary>
        private static readonly (String Key, String Variable, Boolean PerServer, String Default)[] keys16 = [
            ("dns.enabled",           "Enabled",           false,  ""),
            ("dns.servers",           "Address",           true,   ""),
            ("dns.ports",             "Port",              true,   ""),
            ("dns.transports",        "Transport",         true,   "UDP"),
            ("dns.queryTimeouts",     "QueryTimeout",      true,   ""),
            ("dns.queryTimeout",      "QueryTimeout",      false,  ""),
            ("dns.maxRetries",        "MaxRetries",        false,  ""),
            ("dns.recursionDesired",  "RecursionDesired",  false,  ""),
            ("dns.useCache",          "UseCache",          false,  ""),
            ("dns.dnssecOK",          "DNSSECOK",          false,  ""),
            ("dns.followCNAMEs",      "FollowCNAMEs",      false,  ""),
            ("dns.maxCNAMEFollows",   "MaxCNAMEFollows",   false,  ""),
            ("dns.encryptedOnly",     "EncryptedOnly",     false,  ""),
            ("dns.serveStale",        "ServeStale",        false,  ""),
            ("dns.ocppStatus",        "OCPPStatus",        true,   ""),
            // DNS Push (white paper "DNS Push for OCPP", section 7.4).
            ("dns.push",              "Push",              true,   "false"),
            ("dns.pushPorts",         "PushPort",          true,   ""),
            ("dns.pushStatus",        "PushStatus",        true,   ""),
            ("dns.pushSubscriptions", "PushSubscriptions", true,   ""),
            ("dns.pushNames",         "PushNames",         false,  ""),
            ("dns.pushMoveSpread",    "PushMoveSpread",    false,  ""),
            // DNSSEC for pushed changes ("DNS Push in Operation", section 6.2).
            ("dns.validateZones",     "ValidateZones",     false,  ""),
            ("dns.dnssecStatus",      "DNSSECStatus",      false,  ""),
            ("dns.onPinMismatch",     "OnPinMismatch",     true,   "Refuse"),
            ("dns.trustOnFirstUse",   "TrustOnFirstUse",   true,   "None"),
            ("dns.rootCAs",           "RootCAs",           true,   ""),
            ("dns.sshUserNames",      "SSHUserName",       true,   ""),
            ("dns.sshConnection",     "SSHConnection",     true,   "Dedicated"),
            ("dns.sshfp",             "SSHFP",             true,   "DNSSEC"),
            ("dns.sshfpUpdates",      "SSHFPUpdates",      true,   "Follow"),
            ("dns.sshHostKeyFingerprints", "SSHHostKeyFingerprint", true, ""),
            ("dns.multicast.enabled",      "MulticastEnabled",           false,  ""),
            ("dns.multicast.interfaces",   "MulticastInterfaces",        false,  ""),
            ("dns.multicast.ipv4",         "MulticastIPv4",              false,  ""),
            ("dns.multicast.ipv6",         "MulticastIPv6",              false,  ""),
            ("dns.multicast.responder",    "MulticastResponderEnabled",  false,  ""),
            ("dns.multicast.hostName",     "MulticastHostName",          false,  "")
        ];

        /// <summary>
        /// The keys that are read, and not written.
        /// </summary>
        private static readonly String[] readOnly16 = [ "dns.sshHostKeyFingerprints", "dns.ocppStatus", "dns.pushStatus", "dns.pushSubscriptions", "dns.dnssecStatus" ];

        /// <summary>
        /// The pins of the n-th server, numbered from 1.
        /// </summary>
        private static readonly (String Key, String Variable)[] pinKeys16 = [
            ("dns.certificatePins",   "CertificatePins"),
            ("dns.rootPins",          "RootPins"),
            ("dns.sshHostKeyPins",    "SSHHostKeyPins"),
            ("dns.sshHostCAs",        "SSHHostCAs"),
            ("dns.sshfpHostKeyPins",  "SSHFPHostKeyPins")
        ];

        /// <summary>
        /// The lists whose empty or missing entry is the server's own default
        /// rather than the entry before it.
        /// </summary>
        private static readonly String[] ownDefaults16 = [ "dns.ports", "dns.queryTimeouts", "dns.sshUserNames", "dns.sshConnection", "dns.sshfp", "dns.sshfpUpdates", "dns.pushPorts" ];

        /// <summary>
        /// What a server added by "dns.servers" takes from the last one: the
        /// lists that hold their last value for the servers after it.
        /// </summary>
        private static readonly String[] repeatedForNewServers16 = [ "Transport", "OnPinMismatch", "TrustOnFirstUse", "RootCAs" ];

        private static readonly Regex pinKey16 = new (@"^(dns\.[A-Za-z]+)\.([1-9][0-9]*)$",
                                                      RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        #endregion


        #region Keys

        /// <summary>
        /// The keys of the name servers, with one pair of pin keys per server
        /// there is now.
        /// </summary>
        public IEnumerable<String> Keys
        {
            get
            {

                var keys  = keys16.Select(key => key.Key).ToList();
                var count = IdsIn(section()).Count;

                foreach (var (key, _) in pinKeys16)
                    for (var n = 1; n <= count; n++)
                        keys.Add($"{key}.{n}");

                return keys;

            }
        }

        #endregion

        #region Get(Key)

        /// <summary>
        /// The key of this name with what it says now, or null where it is none
        /// of the name servers' keys.
        /// </summary>
        public OCPP16.ConfigurationKey? Get(String Key)
        {

            if (!TryKey(Key, out var name, out var variable, out var perServer, out var number))
                return null;

            var now    = section();
            var ids    = IdsIn(now);
            String? value;

            if (number is UInt16 n)
                value = n >= 1 && n <= ids.Count ? ServerValueIn(now, ids[n - 1], variable) : null;

            else if (perServer)
                value = String.Join(",", ids.Select(id => Value16In(now, id, variable) ?? ""));

            else
                value = ClientValueIn(now, variable);

            return value is null
                       ? null
                       : new OCPP16.ConfigurationKey(name,
                                                     readOnly16.Contains(name, StringComparer.OrdinalIgnoreCase)
                                                         ? OCPP16.AccessRights.ReadOnly
                                                         : OCPP16.AccessRights.ReadWrite,
                                                     value);

        }

        #endregion

        #region ChangeAsync(Key, Value, Sender, CancellationToken = default)

        /// <summary>
        /// Change the key of this name as the CSMS of OCPP 2.1 changes the
        /// variables it stands for - or answer null where it is none of the
        /// name servers' keys.
        /// </summary>
        public async Task<OCPP16.ConfigurationStatus?> ChangeAsync(String             Key,
                                                                   String             Value,
                                                                   String?            Sender,
                                                                   CancellationToken  CancellationToken = default)
        {

            if (Get(Key) is null ||
                !TryKey(Key, out var name, out var variable, out var perServer, out var number))
            {
                return null;
            }

            // What the node says, and nobody sets.
            if (readOnly16.Contains(name, StringComparer.OrdinalIgnoreCase))
                return OCPP16.ConfigurationStatus.Rejected;

            var now      = section();
            var ids      = IdsIn(now);
            var entries  = new List<OCPP21.SetVariableData>();

            if (number is UInt16 n)
                entries.Add(ServerEntry(ids[n - 1], variable, Value.Trim()));

            else if (variable == "Address")
            {
                if (!TryServers(now, ids, Value, entries))
                    return OCPP16.ConfigurationStatus.Rejected;
            }

            else if (perServer)
            {

                var ownDefault = ownDefaults16.Contains(name, StringComparer.OrdinalIgnoreCase);

                if (!TryList(Value, ids.Count, ownDefault ? null : DefaultOf(name), out var values))
                    return OCPP16.ConfigurationStatus.Rejected;

                // Each server's own default, where its entry is empty or missing.
                for (var at = 0; at < ids.Count; at++)
                    entries.Add(ServerEntry(ids[at], variable, values[at].Length == 0 && ownDefault ? DefaultOf(name) : values[at]));

            }

            else
                entries.Add(ClientEntry(variable, Value.Trim()));

            WhatGoesWithSSH(now, entries);

            if (entries.Count == 0)
                return OCPP16.ConfigurationStatus.Accepted;

            OCPP21.ComponentConfig[] components = [ new OCPP21.DNSClientController(this), .. OCPP21.DNSServerController.AllOf(this) ];

            var results = await OCPP21.DeviceModel.SetVariablesAsync(
                                    new OCPP21.CSMS.SetVariablesRequest(
                                        Destination:           SourceRouting.CSMS,
                                        VariableData:          entries,
                                        DataConsistencyModel:  entries.Count > 1 ? OCPP21.DataConsistencyModel.ACID : null,
                                        NetworkPath:           NetworkingNode_Id.TryParse(Sender ?? "", out var sender)
                                                                   ? NetworkPath.From(sender)
                                                                   : NetworkPath.Empty
                                    ),
                                    (componentName, evse) => components.Where(component => String.Equals(component.Name, componentName, StringComparison.OrdinalIgnoreCase)),
                                    CancellationToken,
                                    NewInstance
                                );

            return results.All(result => result.AttributeStatus == OCPP21.SetVariableStatus.Accepted)
                       ? OCPP16.ConfigurationStatus.Accepted
                       : OCPP16.ConfigurationStatus.Rejected;

        }

        #endregion


        #region (private static) WhatGoesWithSSH(Section, Entries)

        /// <summary>
        /// What a key of a name server over SSH says beside the variable it
        /// stands for, so that it can be set at all: a key is one change, and a
        /// server over SSH is made, and unmade, by several variables at once
        /// (white paper "DNS-over-SSH", section 7.2).
        /// </summary>
        /// <remarks>
        /// A host key or a CA pinned on a server that is not asked over SSH
        /// makes it one that is, on a connection of its own - also where it
        /// shared one; Shared on such a server makes it one over SSH as well;
        /// and a Transport that takes a server away from SSH clears what it
        /// had there. Nothing is added that the key's own entries say
        /// already.
        /// </remarks>
        /// <param name="Section">How the node resolves names now.</param>
        /// <param name="Entries">The entries the key stands for, which are added to.</param>
        private static void WhatGoesWithSSH(JObject                       Section,
                                            List<OCPP21.SetVariableData>  Entries)
        {

            Boolean Says(String Server, String Variable)

                => Entries.Any(entry => String.Equals(entry.Component.Instance, Server,   StringComparison.OrdinalIgnoreCase) &&
                                        String.Equals(entry.Variable.Name,      Variable, StringComparison.OrdinalIgnoreCase));

            foreach (var entry in Entries.ToArray())
            {

                if (entry.Component.Instance is not String server ||
                    !String.Equals(entry.Component.Name, ServerComponent, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var value      = entry.AttributeValue ?? "";
                var overSSH    = String.Equals(ServerValueIn(Section, server, "Transport"),     "SSH",    StringComparison.OrdinalIgnoreCase);
                var shared     = String.Equals(ServerValueIn(Section, server, "SSHConnection"), "Shared", StringComparison.OrdinalIgnoreCase);

                switch (entry.Variable.Name.ToLowerInvariant())
                {

                    case "sshhostkeypins" or "sshhostcas" when value.Length > 0:

                        if (!overSSH && !Says(server, "Transport"))
                            Entries.Add(ServerEntry(server, "Transport",     "SSH"));

                        if (shared   && !Says(server, "SSHConnection"))
                            Entries.Add(ServerEntry(server, "SSHConnection", "Dedicated"));

                        break;

                    case "sshconnection" when String.Equals(value, "Shared", StringComparison.OrdinalIgnoreCase):

                        if (!overSSH && !Says(server, "Transport"))
                            Entries.Add(ServerEntry(server, "Transport",     "SSH"));

                        break;

                    // "CentralSystem" in "dns.servers": a name server over the OCPP connection
                    // (white paper "DNS over OCPP", section 7.5) - and nothing it was held to
                    // beside it, which a server over OCPP cannot be held to.
                    case "address" when String.Equals(value, CentralSystem, StringComparison.OrdinalIgnoreCase) &&
                                        !String.Equals(ServerValueIn(Section, server, "Transport"), "OCPP", StringComparison.OrdinalIgnoreCase):

                        if (!Says(server, "Transport"))
                            Entries.Add(ServerEntry(server, "Transport", "OCPP"));

                        foreach (var (variable, cleared) in new[] { ("CertificatePins", ""), ("RootPins", ""), ("RootCAs", ""), ("TrustOnFirstUse", "None"), ("OnPinMismatch", "Refuse"), ("Port", ""),
                                                                    ("SSHConnection", "Dedicated"), ("SSHUserName", ""), ("SSHHostKeyPins", ""), ("SSHHostCAs", "") })
                            if (!Says(server, variable) && ServerValueIn(Section, server, variable) is String had && had.Length > 0 && had != cleared)
                                Entries.Add(ServerEntry(server, variable, cleared));

                        break;

                    case "transport" when overSSH && !String.Equals(value, "SSH", StringComparison.OrdinalIgnoreCase):

                        foreach (var (variable, cleared) in new[] { ("SSHConnection", "Dedicated"), ("SSHUserName", ""), ("SSHHostKeyPins", ""), ("SSHHostCAs", "") })
                            if (!Says(server, variable) && ServerValueIn(Section, server, variable) is String had && had != cleared)
                                Entries.Add(ServerEntry(server, variable, cleared));

                        break;

                }

            }

        }

        #endregion

        #region (private) TryServers(Section, Ids, Value, Entries)

        /// <summary>
        /// The entries "dns.servers" stands for: a new address for a server at
        /// its place, a new server at the end with the next free id and what the
        /// lists give it, and the servers beyond the end taken away - the last
        /// two by DNSClientController.Servers.
        /// </summary>
        private static Boolean TryServers(JObject                       Section,
                                          IReadOnlyList<String>         Ids,
                                          String                        Value,
                                          List<OCPP21.SetVariableData>  Entries)
        {

            var addresses = Value.Trim().Length == 0 ? [] : Value.Split(',').Select(entry => entry.Trim()).ToArray();

            if (addresses.Any(address => address.Length == 0) || addresses.Length > MaxServersIn(Section))
                return false;

            // The ids the servers will have: those of the ones kept, and for each
            // new one the id the node would give it at its place.
            var ids = DNSConfiguration.IdsOf([.. Ids.Take(addresses.Length), .. Enumerable.Repeat<String?>(null, Math.Max(0, addresses.Length - Ids.Count))]);

            if (!ids.SequenceEqual(Ids))
                Entries.Add(ClientEntry("Servers", String.Join(",", ids)));

            for (var at = 0; at < addresses.Length; at++)
            {

                if (at < Ids.Count)
                {
                    if (!String.Equals(Value16In(Section, ids[at], "Address"), addresses[at], StringComparison.OrdinalIgnoreCase))
                        Entries.Add(ServerEntry(ids[at], "Address", addresses[at]));
                }

                else
                {

                    Entries.Add(ServerEntry(ids[at], "Address", addresses[at]));

                    // "The last value repeats": what every list says of a
                    // server after its end - but no pins, whose keys are the
                    // server's own, and no port or timeout, whose missing
                    // entry is the server's default.
                    // Nor that it is asked over SSH: a new server has no host
                    // key to be believed by yet, and is asked as a new one is
                    // until its own keys say otherwise.
                    if (Ids.Count > 0)
                        foreach (var variable in repeatedForNewServers16)
                            if (ServerValueIn(Section, Ids[^1], variable) is String last && last.Length > 0 &&
                                !(variable == "Transport" && String.Equals(last, "SSH", StringComparison.OrdinalIgnoreCase)))
                                Entries.Add(ServerEntry(ids[at], variable, last));

                }

            }

            return true;

        }

        #endregion

        #region (private static) TryList(Value, Count, Default, out Values)

        /// <summary>
        /// A comma separated list of one value per server, as the paper reads
        /// it: where a default is given, an empty entry is the one before it -
        /// the default for the first - and a shorter list's last value holds for
        /// the rest; where none is, an empty or missing entry is "", each
        /// server's own default. A longer list is no list for these servers.
        /// </summary>
        private static Boolean TryList(String            Value,
                                       Int32             Count,
                                       String?           Default,
                                       out List<String>  Values)
        {

            Values = [];

            var written = Value.Trim().Length == 0 ? [] : Value.Split(',').Select(entry => entry.Trim()).ToArray();

            if (written.Length > Count)
                return false;

            var previous = Default ?? "";

            foreach (var entry in written)
            {
                previous = entry.Length > 0 || Default is null ? entry : previous;
                Values.Add(previous);
            }

            while (Values.Count < Count)
                Values.Add(Default is null ? "" : previous);

            return true;

        }

        #endregion

        #region (private static) TryKey(Key, out Name, out Variable, out PerServer, out Number)

        /// <summary>
        /// A key of the paper this node has: its name as the paper writes
        /// it, the variable it stands for, whether it is a list per server, and
        /// the number of the server for a pin key.
        /// </summary>
        private static Boolean TryKey(String       Key,
                                      out String   Name,
                                      out String   Variable,
                                      out Boolean  PerServer,
                                      out UInt16?  Number)
        {

            Name       = "";
            Variable   = "";
            PerServer  = false;
            Number     = null;

            var key    = Key.Trim();
            var match  = pinKey16.Match(key);

            if (match.Success)
            {

                if (pinKeys16.FirstOrDefault(pin => String.Equals(pin.Key, match.Groups[1].Value, StringComparison.OrdinalIgnoreCase)) is not { Key: not null } pin ||
                    !UInt16.TryParse(match.Groups[2].Value, out var number))
                {
                    return false;
                }

                Name      = $"{pin.Key}.{number}";
                Variable  = pin.Variable;
                Number    = number;
                return true;

            }

            if (keys16.FirstOrDefault(entry => String.Equals(entry.Key, key, StringComparison.OrdinalIgnoreCase)) is { Key: not null } known)
            {
                Name       = known.Key;
                Variable   = known.Variable;
                PerServer  = known.PerServer;
                return true;
            }

            return false;

        }

        #endregion

        #region (private static) Value16In(Section, Server, Variable)

        /// <summary>
        /// A value of a server as OCPP 1.6 says it: the Address of a server over OCPP is
        /// "CentralSystem", the one connection there is (white paper "DNS over OCPP",
        /// section 7.5).
        /// </summary>
        private static String? Value16In(JObject  Section,
                                         String   Server,
                                         String   Variable)

            => Variable == "Address" &&
               String.Equals(ServerValueIn(Section, Server, "Transport"), "OCPP", StringComparison.OrdinalIgnoreCase)
                   ? CentralSystem
                   : ServerValueIn(Section, Server, Variable);

        #endregion

        #region (private static) DefaultOf / ClientEntry / ServerEntry

        private static String DefaultOf(String Key)

            => keys16.FirstOrDefault(entry => String.Equals(entry.Key, Key, StringComparison.OrdinalIgnoreCase)).Default ?? "";

        private static OCPP21.SetVariableData ClientEntry(String  Variable,
                                                          String  Value)

            => new (new OCPP21.Component(ClientComponent), new OCPP21.Variable(Variable), Value);

        private static OCPP21.SetVariableData ServerEntry(String  Server,
                                                          String  Variable,
                                                          String  Value)

            => new (new OCPP21.Component(ServerComponent, Server), new OCPP21.Variable(Variable), Value);

        #endregion

    }

}
