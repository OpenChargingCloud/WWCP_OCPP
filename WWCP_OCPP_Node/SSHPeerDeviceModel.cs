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

using org.GraphDefined.Vanaheimr.Hermod;
using System.Globalization;
using System.Text.RegularExpressions;

using Newtonsoft.Json.Linq;

using cloud.charging.open.protocols.OCPPv2_1;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Configuration;
using cloud.charging.open.protocols.WWCP.Node.SecureShell;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// The SSH peers of a node as the OCPP Device Model has them:
    /// SSHPeerController, read from the "ssh.peers" of the node's configuration
    /// at every read, and written there by a SetVariables request.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A peer comes and goes through Peers of the instance without a name. One
    /// that is added needs its Address and a host key or a CA to hold it to in
    /// the same request, with ACID or BASE: a peer nobody could believe is
    /// never stored, so there is no moment in between.
    /// </para>
    /// <para>
    /// What is written is the whole list, as the node takes it - read, changed
    /// and written while the node holds its configuration
    /// (<see cref="WWCPNode.TryUpdateSSHPeers"/>), so that a change made
    /// elsewhere in between, on the node's page or by another request, is
    /// neither missed nor written over. OldAttributeValue is compared then
    /// as well: with what the variable is when it is set.
    /// </para>
    /// </remarks>
    public sealed partial class SSHPeerDeviceModel : ISSHPeerControllerSource,
                                             ISetVariablesSource,
                                             INewInstancesSource
    {

        #region Data

        /// <summary>
        /// The name of the component.
        /// </summary>
        public const String Component = nameof(SSHPeerController);

        private static readonly String[] nodeVariables          = [ "Peers", "ClientPublicKey" ];
        private static readonly String[] writableNodeVariables  = [ "Peers" ];
        private static readonly String[] peerVariables          = [ "Address", "Port", "UserName", "HostKeyPins", "HostCAs", "OnPinMismatch", "SSHFP", "SSHFPUpdates", "SSHFPHostKeyPins", "HostKeyFingerprint", "Connected", "Problem",
                                                                    "FileTransfers", "FileTransferUsers", "UploadPaths", "DownloadPaths", "FileTransferConnection", "FileTransferPublicKeys", "FileTransferPendingPublicKeys", "FileTransferKeyStates" ];
        private static readonly String[] writablePeerVariables  = [ "Address", "Port", "UserName", "HostKeyPins", "HostCAs", "OnPinMismatch", "SSHFP", "SSHFPUpdates", "SSHFPHostKeyPins",
                                                                    "FileTransfers", "FileTransferUsers", "UploadPaths", "DownloadPaths", "FileTransferConnection" ];

        private static readonly Regex    peerId                 = new ("^[A-Za-z0-9][A-Za-z0-9._-]{0,31}$", RegexOptions.CultureInvariant);

        private readonly WWCPNode        node;
        private readonly Action<String>? log;
        private readonly SemaphoreSlim   oneRequestAtATime      = new (1, 1);

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IEnumerable<String>  PeerIds
            => node.ConfiguredSSHPeers.Select(peer => peer.Id);

        /// <inheritdoc/>
        public IEnumerable<String>  NodeVariables            => nodeVariables;

        /// <inheritdoc/>
        public IEnumerable<String>  WritableNodeVariables    => writableNodeVariables;

        /// <inheritdoc/>
        public IEnumerable<String>  PeerVariables            => peerVariables;

        /// <inheritdoc/>
        public IEnumerable<String>  WritablePeerVariables    => writablePeerVariables;

        /// <summary>
        /// The component whose instances a SetVariables request may add.
        /// </summary>
        public IEnumerable<String>  NewInstanceComponents    => [ Component ];

        #endregion

        #region Constructor(s)

        /// <summary>
        /// The SSH peers of the given node.
        /// </summary>
        /// <param name="Node">The node.</param>
        /// <param name="Log">Where a change is said, as a sentence.</param>
        public SSHPeerDeviceModel(WWCPNode         Node,
                                  Action<String>?  Log   = null)
        {
            this.node  = Node;
            this.log   = Log;
        }

        #endregion


        #region NodeValue(Variable)

        /// <inheritdoc/>
        public String? NodeValue(String Variable)

            => Variable.ToLowerInvariant() switch {
                   "peers"            => String.Join(",", PeerIds),
                   "clientpublickey"  => node.SSHPeerClientPublicKey ?? "",
                   _                  => null
               };

        #endregion

        #region PeerValue(Peer, Variable)

        /// <inheritdoc/>
        public String? PeerValue(String Peer, String Variable)
        {

            if (node.ConfiguredSSHPeers.FirstOrDefault(peer => String.Equals(peer.Id, Peer, StringComparison.OrdinalIgnoreCase)) is not SSHPeerConfiguration entry)
                return null;

            var judgement = node.SSHPeerHostKeyJudgementOf(entry.Id);

            return Variable.ToLowerInvariant() switch {
                       "address"             => entry.Address.Trimmed,
                       "port"                => entry.Port.ToString(),
                       "username"            => entry.User?.ToString() ?? "",
                       "hostkeypins"         => String.Join(",", entry.Trust.Pins),
                       "hostcas"             => String.Join(",", entry.Trust.CAs),
                       "onpinmismatch"       => entry.Trust.OnMismatch.ToString(),
                       "sshfp"               => entry.Trust.SSHFP.AsOption(),
                       "sshfpupdates"        => entry.Trust.SSHFPUpdates.AsOption(),
                       "sshfphostkeypins"    => String.Join(",", entry.Trust.AdoptedPins),
                       "hostkeyfingerprint"  => judgement?.Shown ?? "",
                       "connected"           => node.SSHPeerTo(entry.Address)?.Connection.Current is not null ? "true" : "false",
                       "problem"             => judgement is { Accepted: false } ? "true" : "false",

                       // What it may be used for as a file server.
                       "filetransfers"           => String.Join(",", new[] { (FileTransferDirections.Upload,   "Upload"),
                                                                             (FileTransferDirections.Download, "Download") }.
                                                                         Where (direction => entry.FileTransfers?.Allows(direction.Item1) == true).
                                                                         Select(direction => direction.Item2)),
                       "filetransferusers"       => String.Join(",", entry.FileTransfers?.Logins        ?? []),
                       "uploadpaths"             => String.Join(",", entry.FileTransfers?.UploadPaths   ?? []),
                       "downloadpaths"           => String.Join(",", entry.FileTransfers?.DownloadPaths ?? []),
                       "filetransferconnection"  => entry.FileTransfers?.IsShared == true ? "Shared" : "Dedicated",

                       // The keys are the node's, one per login, made when they are first read:
                       // what a CSMS enters at the file server.
                       "filetransferpublickeys"  => String.Join(",", node.FileTransferLogins(entry.Id).
                                                                          Select(login => node.FileTransferPublicKey(entry.Id, login)).
                                                                          Where (line  => line is not null)),
                       // The next key of each login during a rotation (section 9.3).
                       "filetransferpendingpublickeys"  => String.Join(",", node.FileTransferLogins(entry.Id).
                                                                                 Select(login => node.FileTransferPendingPublicKey(entry.Id, login)).
                                                                                 Where (line  => line is not null)),
                       "filetransferkeystates"   => String.Join(",", node.FileTransferLogins(entry.Id).
                                                                          Select(login => $"{login}={node.FileTransferKeyState(entry.Id, login) ?? "Unconfirmed"}")),

                       _                     => null
                   };

        }

        #endregion


        #region NewInstance(Component, Request)

        /// <summary>
        /// The stand-in for a peer the node does not have, while the request
        /// that adds it is set: one the request's Peers names - and nothing
        /// else.
        /// </summary>
        public ComponentConfig? NewInstance(Component            Component,
                                            SetVariablesRequest  Request)
        {

            if (Component.Instance is not String instance ||
                !String.Equals(Component.Name, SSHPeerDeviceModel.Component, StringComparison.OrdinalIgnoreCase) ||
                !peerId.IsMatch(instance) ||
                PeerIds.Contains(instance, StringComparer.OrdinalIgnoreCase))
            {
                return null;
            }

            return Request.VariableData.Any(entry => String.Equals(entry.Component.Name, SSHPeerDeviceModel.Component, StringComparison.OrdinalIgnoreCase) &&
                                                     entry.Component.Instance is null &&
                                                     String.Equals(entry.Variable.Name, "Peers", StringComparison.OrdinalIgnoreCase) &&
                                                     ListOf(entry.AttributeValue ?? "").Contains(instance, StringComparer.OrdinalIgnoreCase))
                       ? SSHPeerController.NewInstance(this, instance)
                       : null;

        }

        #endregion

        #region BaseUnitOf(Component)

        /// <summary>
        /// What is set as one with BASE: each peer the node has by itself, and
        /// the instance without a name with the peers its Peers adds.
        /// </summary>
        public Object BaseUnitOf(ComponentConfig Component)

            => Component is SSHPeerController { IsNew: false, Peer: String peer }
                   ? "peer:" + peer.ToLowerInvariant()
                   : "peers";

        #endregion

        #region SetVariablesAsync(Entries, DataConsistencyModel, CancellationToken)

        /// <summary>
        /// Set variables of the SSH peers: all of the given entries at once
        /// with ACID and BASE, each by itself otherwise.
        /// </summary>
        /// <remarks>
        /// Who may write them is not asked here. SSHPeerController is a
        /// component like every other to the signature policy of the OCPP
        /// node, which decides it before a request comes this far: nothing
        /// while its mode is "Off", so that a CSMS that signs nothing sets
        /// the peers as it sets everything else, and by the role of the
        /// signer once it is enforced.
        /// </remarks>
        public async Task<IReadOnlyList<SetVariableResult>> SetVariablesAsync(IReadOnlyList<SetVariableEntry>  Entries,
                                                                              DataConsistencyModel             DataConsistencyModel,
                                                                              CancellationToken                CancellationToken)
        {

            var results = new SetVariableResult?[Entries.Count];
            var atomic  = DataConsistencyModel == DataConsistencyModel.ACID ||
                          DataConsistencyModel == DataConsistencyModel.BASE;

            await oneRequestAtATime.WaitAsync(CancellationToken);

            try
            {

                if (atomic)
                {

                    var refused = -1;

                    var (saved, reason, why) = await Change(table => {

                                                                for (var i = 0; i < Entries.Count; i++)
                                                                {
                                                                    if (!TryApply(table, Entries[i], Entries, out var code, out var info))
                                                                    {
                                                                        refused = i;
                                                                        return (code, info);
                                                                    }
                                                                }

                                                                return null;

                                                            },
                                                            SenderOf(Entries));

                    if (refused >= 0)
                    {
                        for (var j = 0; j < Entries.Count; j++)
                            results[j] = j == refused
                                             ? Result(Entries[j], SetVariableStatus.Rejected,   reason,        why)
                                             : Result(Entries[j], SetVariableStatus.Rolledback, "Unspecified", $"{Where(Entries[refused])} was refused.");
                        return results!;
                    }

                    for (var j = 0; j < Entries.Count; j++)
                        results[j] = saved
                                         ? Result(Entries[j], SetVariableStatus.Accepted)
                                         : Result(Entries[j], SetVariableStatus.Rejected, reason, why);

                    return results!;

                }

                for (var i = 0; i < Entries.Count; i++)
                {

                    // A peer that is added is its name in Peers and what it is
                    // held to, which no single entry says.
                    if (Entries[i].Component is SSHPeerController { IsNew: true } ||
                        AddsAPeer(Entries[i]))
                    {
                        results[i] = Result(Entries[i], SetVariableStatus.Rejected, "InvalidValue",
                                            $"{Where(Entries[i])}: an SSH peer is added by Peers together with its Address and a host key or a CA to hold it to, in one request with the data consistency model ACID or BASE.");
                        continue;
                    }

                    var entry = Entries[i];

                    var (saved, reason, why) = await Change(table => TryApply(table, entry, [ entry ], out var code, out var info)
                                                                         ? null
                                                                         : (code, info),
                                                            SenderOf(Entries));

                    results[i] = saved
                                     ? Result(Entries[i], SetVariableStatus.Accepted)
                                     : Result(Entries[i], SetVariableStatus.Rejected, reason, why);

                }

                return results!;

            }
            finally
            {
                oneRequestAtATime.Release();
            }

        }

        #endregion


        #region (private) Row, TableOf(Peers)

        /// <summary>
        /// A peer as a request changes it.
        /// </summary>
        private sealed class Row(String Id)
        {

            public String        Id          { get; }      = Id;
            public String        Address     { get; set; } = "";
            public IPPort?       Port        { get; set; }
            public String?       User        { get; set; }
            public List<String>  Pins        { get; set; } = [];
            public List<String>  CAs         { get; set; } = [];
            public String        OnMismatch  { get; set; } = "refuse";

            // Where SSHFP records may name its host key (white paper "SSH Host
            // Key Fingerprints in the DNS", section 9): written into its entry
            // as the node reads it, the adopted pins only where cleared.
            public SSHFPDeviceModel.Settings SSHFP { get; set; } = SSHFPDeviceModel.Settings.Of(null);

            // What the peer may be used for as a file server, as its entry has it: carried
            // through every change of the peers, or it would be lost at the first one.
            public JObject?      FileTransfers  { get; set; }

            /// <summary>
            /// Set one of the lists of "fileTransfers", and let go of the whole
            /// object where nothing is left that it says.
            /// </summary>
            public void SetFileTransfers(String Name, JToken? Value)
            {

                var json = FileTransfers ?? new JObject(new JProperty("directions", new JArray()));

                if (Value is null || Value is JArray { Count: 0 })
                    json.Remove(Name);
                else
                    json[Name] = Value;

                if (json["directions"] is null)
                    json["directions"] = new JArray();

                // A peer that is allowed nothing and says nothing else is no file server.
                FileTransfers = json.Count == 1 && json["directions"] is JArray { Count: 0 }
                                    ? null
                                    : json;

            }

            public JObject ToJSON()
            {

                var json = new JObject(
                               new JProperty("id",       Id),
                               new JProperty("address",  Address)
                           );

                if (Port is not null)        json.Add("port",         Port.Value.ToUInt16());
                if (User is not null)        json.Add("user",         User);
                if (Pins.Count > 0)          json.Add("hostKeyPins",  new JArray(Pins));
                if (CAs. Count > 0)          json.Add("hostCAs",      new JArray(CAs));
                if (OnMismatch != "refuse")  json.Add("onMismatch",   OnMismatch);
                SSHFP.Write(json);
                if (FileTransfers is not null) json.Add("fileTransfers", FileTransfers.DeepClone());

                return json;

            }

        }

        private static List<Row> TableOf(IEnumerable<SSHPeerConfiguration> Peers)

            => [.. Peers.Select(peer => new Row(peer.Id) {
                                             Address     = peer.Address.Trimmed,
                                             Port        = peer.Trust.Port,
                                             User        = peer.User.ToString(),
                                             Pins        = [.. peer.Trust.Pins],
                                             CAs         = [.. peer.Trust.CAs],
                                             OnMismatch  = peer.Trust.OnMismatch.AsText(),
                                             SSHFP       = SSHFPDeviceModel.Settings.Of(peer.Trust.ToJSON()),
                                             FileTransfers  = peer.FileTransfers?.ToJSON()
                                         })];

        #endregion

        #region (private) TryApply(Table, Entry, Together, out ReasonCode, out AdditionalInfo)

        /// <summary>
        /// Make the change of one entry in the given table, or say why not.
        /// </summary>
        /// <param name="Table">The peers as they are, with the entries before applied.</param>
        /// <param name="Entry">The entry.</param>
        /// <param name="Together">The entries that are set as one with it.</param>
        private Boolean TryApply(List<Row>                        Table,
                                 SetVariableEntry                 Entry,
                                 IReadOnlyList<SetVariableEntry>  Together,
                                 out String                       ReasonCode,
                                 out String                       AdditionalInfo)
        {

            ReasonCode      = "InvalidValue";
            AdditionalInfo  = "";

            var peer      = (Entry.Component as SSHPeerController)?.Peer;
            var variable  = Entry.Variable.Name;
            var value     = Entry.Data.AttributeValue ?? "";

            if (!(peer is null ? writableNodeVariables : writablePeerVariables).Contains(variable, StringComparer.OrdinalIgnoreCase))
            {
                ReasonCode      = "ReadOnly";
                AdditionalInfo  = $"{Where(Entry)} is read-only.";
                return false;
            }

            if (!SSHPeerController.TryCheck(peer, variable, value, out var refusal))
            {
                ReasonCode      = refusal.ReasonCode;
                AdditionalInfo  = refusal.AdditionalInfo ?? "";
                return false;
            }

            // Set only where it still is what the sender believes it to be.
            if (Entry.Data.OldAttributeValue is String believed &&
                !(Entry.Component is SSHPeerController { IsNew: true }) &&
                believed != ((peer is null ? NodeValue(variable) : PeerValue(peer, variable)) ?? ""))
            {
                ReasonCode      = "ValueChanged";
                AdditionalInfo  = $"{Where(Entry)} is no longer '{believed}'.";
                return false;
            }

            #region Peers: who comes and who goes

            if (peer is null)
            {

                var ids = ListOf(value);

                if (ids.FirstOrDefault(id => !peerId.IsMatch(id)) is String bad)
                {
                    AdditionalInfo = $"{Where(Entry)}: '{bad}' is no name of a peer: letters, digits, '.', '_' and '-', and at most 32 of them.";
                    return false;
                }

                if (ids.GroupBy(id => id, StringComparer.OrdinalIgnoreCase).FirstOrDefault(group => group.Count() > 1) is { } twice)
                {
                    AdditionalInfo = $"{Where(Entry)} names '{twice.Key}' twice.";
                    return false;
                }

                var rows = ids.Select(id => Table.FirstOrDefault(row => String.Equals(row.Id, id, StringComparison.OrdinalIgnoreCase)) ?? new Row(id)).ToList();

                Table.Clear();
                Table.AddRange(rows);

                return true;

            }

            #endregion

            // A peer Peers of the same change adds is in the table only once
            // that entry was applied: whichever comes first makes it.
            var row = Table.FirstOrDefault(row => String.Equals(row.Id, peer, StringComparison.OrdinalIgnoreCase));

            if (row is null)
            {

                var added = Together.Any(other => other.Component is SSHPeerController { Peer: null } &&
                                                  String.Equals(other.Variable.Name, "Peers", StringComparison.OrdinalIgnoreCase) &&
                                                  ListOf(other.Data.AttributeValue ?? "").Contains(peer, StringComparer.OrdinalIgnoreCase));

                if (!added)
                {
                    ReasonCode      = "NotFound";
                    AdditionalInfo  = $"This node has no SSH peer '{peer}': add it with {Component}.Peers in the same request.";
                    return false;
                }

                row = new Row(peer);
                Table.Add(row);

            }

            switch (variable.ToLowerInvariant())
            {

                // Another host: the keys adopted from the SSHFP records of the
                // one before are none of its own.
                case "address":
                    if (!String.Equals(row.Address.TrimEnd('.'), value.Trim().TrimEnd('.'), StringComparison.OrdinalIgnoreCase) &&
                        row.SSHFP.AdoptedPins.Count > 0)
                    {
                        row.SSHFP.TrySet("SSHFPHostKeyPins", "", Where(Entry), out _);
                    }
                    row.Address     = value.Trim();
                    break;

                // Where SSHFP records may name its host key; the pins adopted
                // from them are only cleared.
                case "sshfp":
                case "sshfpupdates":
                case "sshfphostkeypins":
                    if (!row.SSHFP.TrySet(variable, value, Where(Entry), out var notSSHFP))
                    {
                        AdditionalInfo = notSSHFP;
                        return false;
                    }
                    break;

                case "port":
                    row.Port        = IPPort.Parse(value);
                    break;

                case "username":
                    row.User        = value.Trim().Length > 0 ? value.Trim() : null;
                    break;

                case "hostkeypins":
                    row.Pins        = ListOf(value);
                    break;

                case "hostcas":
                    row.CAs         = ListOf(value);
                    break;

                case "onpinmismatch":
                    row.OnMismatch  = value.Trim().ToLowerInvariant();
                    break;

                // What it may be used for as a file server: said as lists here, kept as the
                // "fileTransfers" object of its entry, and checked as that is read.
                case "filetransfers":
                    row.SetFileTransfers("directions",    new JArray(ListOf(value).Select(direction => direction.ToLowerInvariant())));
                    break;
                case "filetransferusers":
                    row.SetFileTransfers("users",         new JArray(ListOf(value)));
                    break;
                case "uploadpaths":
                    row.SetFileTransfers("uploadPaths",   new JArray(ListOf(value)));
                    break;
                case "downloadpaths":
                    row.SetFileTransfers("downloadPaths", new JArray(ListOf(value)));
                    break;
                case "filetransferconnection":
                    row.SetFileTransfers("connection",    value.Trim().Equals("Shared", StringComparison.OrdinalIgnoreCase) ? "shared" : null);
                    break;

            }

            return true;

        }

        #endregion

        #region (private) Change(Edit, Sender)

        /// <summary>
        /// Have the node change its peers: the given edit is made in a table
        /// of the peers as the node has them at that moment, while the node
        /// holds its configuration, and what comes of it is read as its
        /// configuration file is read, saved there, and in effect at once.
        /// </summary>
        /// <remarks>
        /// Read, changed and written as one: a peer somebody else added or
        /// changed in between - on the node's page, in its file - is in the
        /// table the edit is made in, and is not written over. And what an
        /// entry believes a variable to be (OldAttributeValue) is compared
        /// with what it is when it is set, not with what it was a moment
        /// before.
        /// </remarks>
        /// <param name="Edit">Changes the table, or says why not: the reason code and what to say.</param>
        /// <param name="Sender">Who asked, for the log.</param>
        private async Task<(Boolean Saved, String ReasonCode, String AdditionalInfo)> Change(Func<List<Row>, (String ReasonCode, String AdditionalInfo)?>  Edit,
                                                                                           String                                                       Sender)
        {

            List<Row>                                    Table    = [];
            (String ReasonCode, String AdditionalInfo)?  refused  = null;

            String InWords(String Error)
            {

                for (var i = 0; i < Table.Count; i++)
                    Error = Error.Replace($"ssh.peers[{i}]", $"{Component}[{Table[i].Id}]", StringComparison.Ordinal);

                return Error.Length > 1024 ? Error[..1024] : Error;

            }

            var changed = await node.TryUpdateSSHPeers(peers => {

                                    Table    = TableOf(peers);
                                    refused  = Edit(Table);

                                    // A name Peers took out and put in again would be the same peer:
                                    // the order of the list is the order of the file.
                                    return refused is null
                                               ? new JArray(Table.Select(row => row.ToJSON()))
                                               : null;

                                });

            if (refused is (String, String) why)
                return (false, why.ReasonCode, why.AdditionalInfo);

            if (changed.Error is String error)
                return (false, changed.NotSaved ? "InternalError" : "InvalidValue", InWords(error));

            log?.Invoke($"The SSH peers of this node were set over OCPP by {Sender}: {(Table.Count > 0 ? String.Join(", ", Table.Select(row => $"'{row.Id}' ({row.Address})")) : "none")}.");

            return (true, "", "");

        }

        #endregion

        #region (private static) Helpers

        private static List<String> ListOf(String Value)

            => [.. Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)];

        private Boolean AddsAPeer(SetVariableEntry Entry)

            => Entry.Component is SSHPeerController { Peer: null } &&
               String.Equals(Entry.Variable.Name, "Peers", StringComparison.OrdinalIgnoreCase) &&
               ListOf(Entry.Data.AttributeValue ?? "").Any(id => !PeerIds.Contains(id, StringComparer.OrdinalIgnoreCase));

        private static String SenderOf(IReadOnlyList<SetVariableEntry> Entries)

            => Entries.FirstOrDefault()?.Request?.NetworkPath is { Length: > 0 } path
                   ? path.Source.ToString()
                   : "CSMS";

        private static String Where(SetVariableEntry Entry)

            => Entry.Component is SSHPeerController { Peer: String peer }
                   ? $"{Component}[{peer}].{Entry.Variable.Name}"
                   : $"{Component}.{Entry.Variable.Name}";

        private static SetVariableResult Result(SetVariableEntry   Entry,
                                                SetVariableStatus  Status,
                                                String?            ReasonCode       = null,
                                                String?            AdditionalInfo   = null)

            => new (
                   AttributeStatus:       Status,
                   Component:             Entry.Data.Component,
                   Variable:              Entry.Data.Variable,
                   AttributeType:         Entry.Variable.Attributes?.Type ?? AttributeTypes.Actual,
                   AttributeStatusInfo:   ReasonCode is not null
                                              ? new StatusInfo(ReasonCode, AdditionalInfo)
                                              : null
               );

        #endregion

    }

}
