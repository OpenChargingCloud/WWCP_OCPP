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

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;

using cloud.charging.open.protocols.OCPPv2_1;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Connections;

using OCPPVersion = cloud.charging.open.protocols.WWCP.Node.Connections.OCPPVersion;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// The peers of a node as the OCPP Device Model has them: OCPPPeersController
    /// and an OCPPPeerController per peer of OCPP, read from the node's
    /// connections at every read and written there (the white paper "CSMS
    /// Migration with EVQI Transport Extensions", section 4.1).
    /// </summary>
    /// <remarks>
    /// <para>
    /// With IndependentRequests, each entry is applied one at a time in request
    /// order: a peer's Url adds it disabled, and Enabled activates it once it is
    /// whole. With ACID, all entries of OCPPPeersController and OCPPPeerController
    /// in the request are validated and applied as one atomic transaction in
    /// dependency order (Url, Identity, credentials/version/profile, Kind/MayTakeOver,
    /// Enabled, ConnectionMode, Role, Remove), persisted together or rolled back
    /// completely. With BASE, each peer (and OCPPPeersController) is one atomic
    /// transaction of its own.
    /// </para>
    /// <para>
    /// Who may write what is asked here, by the peer the request came from:
    /// the primary everything, a successor the connection mode of the other
    /// peers - by which it takes over, where it puts the primary on demand -,
    /// every other peer nothing.
    /// </para>
    /// </remarks>
    public sealed partial class OCPPPeerDeviceModel : IOCPPPeerControllerSource,
                                                      ISetVariablesSource,
                                                      INewInstancesSource
    {

        #region Data

        /// <summary>
        /// The name of the component of a peer.
        /// </summary>
        public const String Component = nameof(OCPPPeerController);

        /// <summary>
        /// How many peers a node takes.
        /// </summary>
        public const Int32 MaxPeers = 16;

        /// <summary>
        /// How long a change that hangs up or connects anew the connection a
        /// request came over waits, so that the response to it is on its way.
        /// </summary>
        public static readonly TimeSpan AfterTheResponse = TimeSpan.FromMilliseconds(250);

        private static readonly Regex   userInfo  = new ("^([A-Za-z][A-Za-z0-9+.-]*://)(?:[^@/]*@)?(.*)$", RegexOptions.CultureInvariant);

        private readonly WWCPNode                  node;
        private readonly Func<String, String?>?    registrationOf;
        private readonly Action<String>?           log;
        private readonly SemaphoreSlim             oneRequestAtATime  = new (1, 1);

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IEnumerable<String> PeerIds

            => node.Connections?.Peers.
                    Where (IsOCPP).
                    Select(peer => peer.Id) ?? [];

        /// <inheritdoc/>
        public IEnumerable<String> NewInstanceComponents
            => [ Component ];

        #endregion

        #region Constructor(s)

        /// <summary>
        /// The peers of the given node.
        /// </summary>
        /// <param name="Node">The node.</param>
        /// <param name="RegistrationOf">What the back end of a connection answered to the BootNotification, by connection id.</param>
        /// <param name="Log">Where a change is said, as a sentence.</param>
        public OCPPPeerDeviceModel(WWCPNode                Node,
                                   Func<String, String?>?  RegistrationOf   = null,
                                   Action<String>?         Log              = null)
        {
            this.node            = Node;
            this.registrationOf  = RegistrationOf;
            this.log             = Log;
        }

        #endregion


        #region PeersValue(Variable)

        /// <inheritdoc/>
        public String? PeersValue(String Variable)

            => Variable.ToLowerInvariant() switch {
                   "peers"     => String.Join(",", PeerIds),
                   "primary"   => node.Connections.Primaries.TryGetValue(ConnectionUse.OCPP, out var primary) ? primary.Id : "",
                   "maxpeers"                   => MaxPeers.ToString(),
                   "closeconnectionsperminute"  => node.Connections.CloseConnectionsPerMinute.ToString(),
                   "testconnectionsperminute"   => node.Connections.TestConnectionsPerMinute. ToString(),
                   _           => null
               };

        #endregion

        #region PeerValue(Peer, Variable)

        /// <inheritdoc/>
        public String? PeerValue(String Peer, String Variable)
        {

            if (PeerOf(Peer) is not PeerEntry peer)
                return null;

            var endpoint = EndpointOf(peer);

            LiveConnection? Live()
                => node.LiveConnections().FirstOrDefault(connection => connection.Peer.Id == peer.Id);

            return Variable.ToLowerInvariant() switch {
                       "url"                 => endpoint is not null ? WithoutLogin(endpoint.URL.ToString()) : "",
                       "identity"            => endpoint?.URL.Login?.ToString() ?? peer.Identity ?? "",
                       "basicauthpassword"   => "",
                       "hostkeypins"         => endpoint?.SshHostKey ?? "",
                       "securityprofile"     => endpoint is not null ? SecurityProfileOf(endpoint) : "",
                       "ocppversion"         => peer.OCPPVersion == OCPPVersion.OCPP1_6 ? "OCPP16" : "OCPP21",
                       "role"                => peer.Role.ToString(),
                       "kind"                => peer.Kind.ToString(),
                       "enabled"             => peer.Enabled     ? "true" : "false",
                       "maytakeover"         => peer.MayTakeOver ? "true" : "false",
                       "connectionmode"      => node.Connections.IsPersistent(peer) ? "Persistent" : "OnDemand",
                       "remove"              => "false",
                       "connected"           => Live()?.State?.Status == ConnectionStatus.Connected ? "true" : "false",
                       "connectionid"        => Live()?.ConnectionId ?? "",
                       "registrationstatus"  => (Live() is LiveConnection live ? registrationOf?.Invoke(live.ConnectionId) : null) ?? "NotAsked",
                       "ondnschange"         => DNSChangeSettings.AsText(peer.DNSChanges.ModeFor(peer.Kind)),
                       "dnsmovespread"       => (peer.DNSChanges.MoveSpread ?? (UInt32) node.DNSPushMoveSpread.TotalSeconds).ToString(CultureInfo.InvariantCulture),
                       "dnsmovesettle"       => peer.DNSChanges.SettleOrDefault.ToString(CultureInfo.InvariantCulture),
                       "dnsmovesperhour"     => peer.DNSChanges.MaxMovesPerHourOrDefault.ToString(CultureInfo.InvariantCulture),
                       "dialledthrough"      => node.DNSChangeStatusOfPeer(peer.Id)?.DialledThrough ?? "",
                       "dnscurrent"          => node.DNSChangeStatusOfPeer(peer.Id)?.Current == false ? "false" : "true",
                       _                     => null
                   };

        }

        #endregion


        #region NewInstance(Component, Request)

        /// <summary>
        /// The stand-in for a peer the node does not have, while a request that
        /// writes its Url is set.
        /// </summary>
        public ComponentConfig? NewInstance(Component            Component,
                                            SetVariablesRequest  Request)
        {

            if (Component.Instance is not String instance ||
                !String.Equals(Component.Name, OCPPPeerDeviceModel.Component, StringComparison.OrdinalIgnoreCase) ||
                !ConnectionStore.PeerIdPattern.IsMatch(instance) ||
                node.Connections.Peers.Any(peer => String.Equals(peer.Id, instance, StringComparison.OrdinalIgnoreCase)))
            {
                return null;
            }

            return Request.VariableData.Any(entry => String.Equals(entry.Component.Name, OCPPPeerDeviceModel.Component, StringComparison.OrdinalIgnoreCase) &&
                                                     String.Equals(entry.Component.Instance, instance, StringComparison.OrdinalIgnoreCase) &&
                                                     String.Equals(entry.Variable.Name, "Url", StringComparison.OrdinalIgnoreCase))
                       ? OCPPPeerController.NewInstance(this, instance)
                       : null;

        }

        #endregion

        #region BaseUnitOf(Component)

        /// <summary>
        /// What is set as one with BASE: each peer by itself (existing or newly
        /// added in the same request), and OCPPPeersController by itself.
        /// </summary>
        /// <param name="Component">A component of this source.</param>
        public Object BaseUnitOf(ComponentConfig Component)

            => Component is OCPPPeerController peer
                   ? "peer:" + peer.Peer.ToLowerInvariant()
                   : "peers";

        #endregion

        #region SetVariablesAsync(Entries, DataConsistencyModel, CancellationToken)

        /// <summary>
        /// Set variables of the peers: as one atomic transaction under ACID or
        /// BASE (in dependency order, persisted together or rolled back
        /// completely), or one entry at a time in request order under
        /// IndependentRequests.
        /// </summary>
        public async Task<IReadOnlyList<SetVariableResult>> SetVariablesAsync(IReadOnlyList<SetVariableEntry>  Entries,
                                                                              DataConsistencyModel             DataConsistencyModel,
                                                                              CancellationToken                CancellationToken)
        {

            var atomic = DataConsistencyModel == DataConsistencyModel.ACID ||
                         DataConsistencyModel == DataConsistencyModel.BASE;

            await oneRequestAtATime.WaitAsync(CancellationToken).ConfigureAwait(false);

            try
            {

                if (atomic)
                    return SetVariablesAtomic(Entries);

                var results = new List<SetVariableResult>(Entries.Count);

                foreach (var entry in Entries)
                {

                    var sender = SenderOf(entry.Request);

                    if (!CheckOldAttributeValue(entry, out var casReason, out var casInfo))
                    {
                        results.Add(Result(entry, SetVariableStatus.Rejected, casReason, casInfo));
                        continue;
                    }

                    // OCPPPeersController: the limits of the requests of a sender.
                    if (entry.Component is OCPPPeersController)
                    {

                        var (reasonOfAll, infoOfAll) = WritePeers(entry.Variable.Name, entry.Data.AttributeValue ?? "", sender);

                        results.Add(reasonOfAll is null
                                        ? Result(entry, SetVariableStatus.Accepted)
                                        : Result(entry, SetVariableStatus.Rejected, reasonOfAll, infoOfAll));

                        continue;

                    }

                    var peer = (entry.Component as OCPPPeerController)?.Peer ?? entry.Component.Instance ?? "";

                    var (reason, info) = await Write(peer,
                                                     entry.Variable.Name,
                                                     entry.Data.AttributeValue ?? "",
                                                     sender,
                                                     OCPPVersion.OCPP2_1).ConfigureAwait(false);

                    results.Add(reason is null
                                    ? Result(entry, SetVariableStatus.Accepted)
                                    : Result(entry, SetVariableStatus.Rejected, reason, info));

                }

                return results;

            }
            finally
            {
                oneRequestAtATime.Release();
            }

        }

        #endregion

        #region (private) SetVariablesAtomic(Entries)

        /// <summary>
        /// Apply all given entries as one atomic ConnectionStore transaction in
        /// semantic dependency order: either every entry succeeds and is
        /// persisted together, or the failing entry is Rejected and every other
        /// entry is Rolledback with nothing modified in memory or on disk.
        /// </summary>
        private IReadOnlyList<SetVariableResult> SetVariablesAtomic(IReadOnlyList<SetVariableEntry> Entries)
        {

            var results = new SetVariableResult?[Entries.Count];

            #region Pre-flight: duplicate targets and Remove conflicts

            var keys = new Dictionary<(Boolean IsPeers, String Peer, String Variable), List<Int32>>();

            for (var i = 0; i < Entries.Count; i++)
            {
                var key = TargetKeyOf(Entries[i]);
                if (!keys.TryGetValue(key, out var list))
                    keys[key] = list = [];
                list.Add(i);
            }

            foreach (var duplicate in keys.Values.Where(list => list.Count > 1))
                foreach (var index in duplicate)
                    results[index] = Result(Entries[index],
                                            SetVariableStatus.Rejected,
                                            "InvalidValue",
                                            $"'{Where(Entries[index])}' is set more than once in this request!");

            var removedPeers = new HashSet<String>(StringComparer.OrdinalIgnoreCase);

            for (var i = 0; i < Entries.Count; i++)
            {
                if (Entries[i].Component is not OCPPPeersController &&
                    Entries[i].Variable.Name.Equals("Remove", StringComparison.OrdinalIgnoreCase) &&
                    (Entries[i].Data.AttributeValue ?? "").Trim().Equals("true", StringComparison.OrdinalIgnoreCase))
                {
                    removedPeers.Add(PeerIdOf(Entries[i]));
                }
            }

            foreach (var removedPeer in removedPeers)
            {

                var ofPeer = Enumerable.Range(0, Entries.Count).
                                        Where(i => Entries[i].Component is not OCPPPeersController &&
                                                   String.Equals(PeerIdOf(Entries[i]), removedPeer, StringComparison.OrdinalIgnoreCase)).
                                        ToArray();

                if (ofPeer.Length > 1)
                {
                    foreach (var index in ofPeer)
                        results[index] ??= Result(Entries[index],
                                                  SetVariableStatus.Rejected,
                                                  "InvalidValue",
                                                  $"'{Component}[{removedPeer}]' is taken away by Remove in the same change, and cannot be set as well!");
                }

            }

            if (results.Any(result => result is not null))
            {
                for (var i = 0; i < Entries.Count; i++)
                    results[i] ??= Result(Entries[i],
                                          SetVariableStatus.Rolledback,
                                          "Unspecified",
                                          "Not set, because another entry of the same change could not be!");
                return [.. results.Select(result => result!)];
            }

            #endregion

            // Capture live connection and registration state BEFORE acquiring
            // ConnectionStore.updateLock to avoid lock-order inversion with WWCPNode.
            var connectedEndpoints = node.Connections.Connections.
                                         Select(connection => connection.Id).
                                         Where (node.IsConnectedNow).
                                         ToHashSet(StringComparer.Ordinal);

            var registeredPeers    = node.LiveConnections().
                                         Where (connection => connection.State?.Status == ConnectionStatus.Connected &&
                                                              registrationOf?.Invoke(connection.ConnectionId) is "Accepted").
                                         Select(connection => connection.Peer.Id).
                                         ToHashSet(StringComparer.OrdinalIgnoreCase);

            var moves              = Entries.Any(entry =>
                                         entry.Component is not OCPPPeersController &&
                                         ((entry.Variable.Name.Equals("Role", StringComparison.OrdinalIgnoreCase) &&
                                           (entry.Data.AttributeValue ?? "").Trim().Equals("Primary", StringComparison.OrdinalIgnoreCase)) ||
                                          (entry.Variable.Name.Equals("ConnectionMode", StringComparison.OrdinalIgnoreCase) &&
                                           (entry.Data.AttributeValue ?? "").Trim().Equals("OnDemand", StringComparison.OrdinalIgnoreCase) &&
                                           PeerOf(PeerIdOf(entry))?.Role == PeerRole.Primary)));

            var pendingLogs        = new List<String>();
            var abortedInAction    = false;

            var committed = node.Connections.TryTransaction(
                                () => {

                                    #region 1. Snapshot sender roles & run Compare-and-Swap checks before any mutation

                                    var writersBySender = new Dictionary<String, PeerEntry?>(StringComparer.Ordinal);

                                    for (var i = 0; i < Entries.Count; i++)
                                    {

                                        if (SenderOf(Entries[i].Request) is String sender && !writersBySender.ContainsKey(sender))
                                            writersBySender[sender] = WriterOf(sender)?.Copy();

                                        if (!CheckOldAttributeValue(Entries[i], out var casReason, out var casInfo))
                                            results[i] = Result(Entries[i], SetVariableStatus.Rejected, casReason, casInfo);

                                    }

                                    if (results.Any(result => result is not null))
                                    {
                                        for (var i = 0; i < Entries.Count; i++)
                                            results[i] ??= Result(Entries[i],
                                                                  SetVariableStatus.Rolledback,
                                                                  "Unspecified",
                                                                  "Not set, because another entry of the same change could not be!");
                                        abortedInAction = true;
                                        return false;
                                    }

                                    #endregion

                                    #region 2. Apply every entry in semantic dependency order

                                    var ordered = Enumerable.Range(0, Entries.Count).
                                                             OrderBy(i => PriorityOf(Entries[i])).
                                                             ThenBy (i => i).
                                                             ToArray();

                                    foreach (var index in ordered)
                                    {

                                        var entry          = Entries[index];
                                        var sender         = SenderOf(entry.Request);
                                        var writerSnapshot = sender is not null && writersBySender.TryGetValue(sender, out var w)
                                                                 ? w
                                                                 : null;

                                        (String? ReasonCode, String? AdditionalInfo) outcome =
                                            entry.Component is OCPPPeersController
                                                ? WritePeersCore(entry.Variable.Name,
                                                                 entry.Data.AttributeValue ?? "",
                                                                 sender,
                                                                 pendingLogs.Add,
                                                                 HasWriterOverride: true,
                                                                 WriterOverride:    writerSnapshot)
                                                : WritePeerCore(PeerIdOf(entry),
                                                                entry.Variable.Name,
                                                                entry.Data.AttributeValue ?? "",
                                                                sender,
                                                                OCPPVersion.OCPP2_1,
                                                                connectedEndpoints,
                                                                registeredPeers,
                                                                pendingLogs.Add,
                                                                out _,
                                                                HasWriterOverride: true,
                                                                WriterOverride:    writerSnapshot);

                                        if (outcome.ReasonCode is not null)
                                        {

                                            results[index] = Result(entry,
                                                                    SetVariableStatus.Rejected,
                                                                    outcome.ReasonCode,
                                                                    outcome.AdditionalInfo);

                                            var why = Where(entry);

                                            for (var j = 0; j < Entries.Count; j++)
                                                if (j != index)
                                                    results[j] = Result(Entries[j],
                                                                        SetVariableStatus.Rolledback,
                                                                        "Unspecified",
                                                                        $"Not set, because {why} of the same change could not be!");

                                            abortedInAction = true;
                                            return false;

                                        }

                                    }

                                    #endregion

                                    return true;

                                },
                                out var saveError,
                                moves ? AfterTheResponse : null
                            );

            if (!committed)
            {

                if (abortedInAction)
                    return [.. results.Select(result => result!)];

                for (var i = 0; i < Entries.Count; i++)
                    results[i] = Result(Entries[i],
                                        SetVariableStatus.Rejected,
                                        "InternalError",
                                        $"The peers could not be saved, and nothing of the change was put into effect: {saveError}");

                return [.. results.Select(result => result!)];

            }

            foreach (var sentence in pendingLogs)
                log?.Invoke(sentence);

            for (var i = 0; i < Entries.Count; i++)
                results[i] = Result(Entries[i], SetVariableStatus.Accepted);

            return [.. results.Select(result => result!)];

        }

        #endregion


        #region SetNetworkProfileAsync(Slot, Profile, Sender, CancellationToken = default)

        /// <summary>
        /// The network profile of a configuration slot as a peer: the peer
        /// "slot-&lt;n&gt;" - a successor of kind CSMS, connected to always once it
        /// is enabled, and not enabled - is written where there is none, and its
        /// endpoint changed where there is ("CSMS Migration with EVQI Transport
        /// Extensions", section 11, decided 2026-12-05). Nothing is activated:
        /// NetworkConfigurationPriority and a Reset are not followed. Only the
        /// primary sends it.
        /// </summary>
        /// <returns>Null where it was taken, the reason code and what to say otherwise.</returns>
        public async Task<(String? ReasonCode, String? AdditionalInfo)> SetNetworkProfileAsync(Int32                     Slot,
                                                                                              NetworkConnectionProfile  Profile,
                                                                                              String?                   Sender,
                                                                                              CancellationToken         CancellationToken = default)
        {

            var writer = WriterOf(Sender);

            if (Sender is not null && writer is null)
                return ("SecurityError", $"'{Sender}' is no peer of this node, and sends it no network profile.");

            if (writer is not null && writer.Role != PeerRole.Primary)
                return ("SecurityError", $"A network profile is not sent by '{writer.Id}', {writer.Role.WithArticle()}: only the primary sends one.");

            if (Slot < 0)
                return ("InvalidValue", $"There is no configuration slot {Slot}.");

            var url     = Profile.CentralServiceURL.ToString();
            var scheme  = url.StartsWith("wss://", StringComparison.OrdinalIgnoreCase) ? "wss" :
                          url.StartsWith("ws://",  StringComparison.OrdinalIgnoreCase) ? "ws"  : null;

            if (scheme is null)
                return ("InvalidValue", $"'{url}' is no URL of OCPP over WebSocket.");

            if (Profile.SecurityProfile == SecurityProfiles.SecurityProfile1 && scheme != "ws" ||
                Profile.SecurityProfile is SecurityProfiles.SecurityProfile2 or SecurityProfiles.SecurityProfile3 && scheme != "wss")
                return ("InvalidValue", $"'{url}' is not of {Profile.SecurityProfile}: security profile 1 is ws://, 2 and 3 are wss://.");

            var peerId   = $"slot-{Slot}";
            var version  = Profile.Version == OCPPv2_1.OCPPVersion.OCPP16
                               ? "OCPP16"
                               : "OCPP21";

            await oneRequestAtATime.WaitAsync(CancellationToken);

            try
            {

                var peer   = PeerOf(peerId);
                var isNew  = peer is null;

                if (peer is not null && peer.EndpointIds.Any(node.IsConnectedNow))
                    return ("ReadOnly", $"Configuration slot {Slot} is peer '{peer.Id}', which is connected: how a peer is reached is not changed under a connection. " +
                                        $"Send the profile to another slot, or close this connection first.");

                // Its url first, which adds it where it is new; then what it is
                // signed in with, and the OCPP it speaks.
                var writes = new List<(String Variable, String Value)> {
                                 ("Url", WithoutLogin(url))
                             };

                if (!isNew)
                    writes.Add(("OCPPVersion", version));

                if (Profile.Identity is String identity)
                    writes.Add(("Identity", identity));

                if (Profile.BasicAuthPassword is String password)
                    writes.Add(("BasicAuthPassword", password));

                // Optional encoding policy carried in connectionData.customData
                // ("OCPP over CBOR and Metrological CBOR (mCBOR)", section 5.3).
                String? requestedEncoding = null;

                if (Profile.CustomData is not null &&
                    String.Equals(Profile.CustomData.VendorId.TextId, MessageEncodingDeviceModel.CustomDataVendorId, StringComparison.OrdinalIgnoreCase))
                {

                    var encodingToken = Profile.CustomData["encoding"];

                    if (encodingToken is not null)
                    {

                        if (encodingToken.Type != Newtonsoft.Json.Linq.JTokenType.String)
                            return ("InvalidValue", $"customData.encoding of '{MessageEncodingDeviceModel.CustomDataVendorId}' must be a string.");

                        requestedEncoding = (String?) encodingToken;

                        if (!MessageEncodingController.TryCheckConnection(peerId, "Encoding", requestedEncoding, MessageEncodingDeviceModel.DefaultSupportedEncodings, out var encodingRefusal))
                            return (encodingRefusal.ReasonCode, encodingRefusal.AdditionalInfo);

                    }

                }

                foreach (var (variable, value) in writes)
                {

                    var (reason, info) = await Write(peerId,
                                                     variable,
                                                     value,
                                                     Sender,
                                                     version == "OCPP16" ? OCPPVersion.OCPP1_6 : OCPPVersion.OCPP2_1);

                    if (reason is not null)
                    {

                        // Not left half written.
                        if (isNew && PeerOf(peerId) is not null)
                            node.Connections.TryRemovePeer(peerId, out _);

                        return (reason, info);

                    }

                }

                if (requestedEncoding is not null &&
                    PeerOf(peerId) is PeerEntry savedPeer &&
                    EndpointOf(savedPeer) is ConnectionEntry savedEndpoint)
                {

                    if (!node.Connections.TryUpdateConnection(savedEndpoint.Id,
                                                              savedEndpoint.Description,
                                                              savedEndpoint.URL,
                                                              savedEndpoint.ConnectionType.ToString(),
                                                              savedEndpoint.AutoConnect,
                                                              savedEndpoint.AuthenticationId,
                                                              savedEndpoint.CertificateId,
                                                              out var encodingError,
                                                              OCPPVersion: ConnectionEntry.AsText(savedEndpoint.OCPPVersion),
                                                              Encoding:    requestedEncoding.Trim().ToLowerInvariant()))
                    {

                        if (isNew && PeerOf(peerId) is not null)
                            node.Connections.TryRemovePeer(peerId, out _);

                        return ("InvalidValue", encodingError);

                    }

                }

                log?.Invoke($"The network profile of configuration slot {Slot} is peer '{peerId}' {(isNew ? "now, not enabled yet" : "still, with a new endpoint")}, " +
                            $"as {(writer is not null ? $"peer '{writer.Id}'" : "this node")} sent it over OCPP: {WithoutLogin(url)}.");

                return (null, null);

            }
            finally
            {
                oneRequestAtATime.Release();
            }

        }

        #endregion

        #region (internal) WritePeers(Variable, Value, Sender)

        /// <summary>
        /// Write one variable of OCPPPeersController: how many CloseConnection
        /// and TestConnection requests one sender may make in a minute. Only the
        /// primary and the node itself write them.
        /// </summary>
        internal (String? ReasonCode, String? AdditionalInfo) WritePeers(String   Variable,
                                                                         String   Value,
                                                                         String?  Sender)

            => WritePeersCore(Variable, Value, Sender, sentence => log?.Invoke(sentence));

        private (String? ReasonCode, String? AdditionalInfo) WritePeersCore(String           Variable,
                                                                            String           Value,
                                                                            String?          Sender,
                                                                            Action<String>?  Log,
                                                                            Boolean          HasWriterOverride   = false,
                                                                            PeerEntry?       WriterOverride      = null)
        {

            var where = $"{nameof(OCPPPeersController)}.{Variable}";

            if (!OCPPPeersController.TryCheck(Variable, Value, out var refusal))
                return (refusal.ReasonCode, refusal.AdditionalInfo);

            var writer = HasWriterOverride ? WriterOverride : WriterOf(Sender);

            if (Sender is not null && writer is null)
                return ("SecurityError", $"'{Sender}' is no peer of this node, and writes nothing of its peers.");

            if (writer is not null && writer.Role != PeerRole.Primary)
                return ("SecurityError", $"{where} is not written by '{writer.Id}', {writer.Role.WithArticle()}: only the primary writes it.");

            if (!UInt32.TryParse(Value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var perMinute))
                return ("InvalidValue", $"{where}: '{Value}' is no number of requests.");

            var close = Variable.Equals("CloseConnectionsPerMinute", StringComparison.OrdinalIgnoreCase);

            if (!node.Connections.TrySetConnectionRequestLimits(close ? perMinute : null,
                                                                close ? null      : perMinute,
                                                                out var error))
                return ("InvalidValue", $"{where}: {error}");

            Log?.Invoke($"{where} is {perMinute} now, as {(writer is not null ? $"peer '{writer.Id}'" : "this node")} wrote over OCPP.");
            return (null, null);

        }

        #endregion

        #region (internal) Write(Peer, Variable, Value, Sender, Version)

        /// <summary>
        /// Write one variable of one peer, as OCPP 2.1 and the keys of OCPP 1.6
        /// both do: null where it was written, the reason code and what to say
        /// otherwise.
        /// </summary>
        /// <param name="Peer">The id of the peer.</param>
        /// <param name="Variable">The variable, in any case.</param>
        /// <param name="Value">What it is written as.</param>
        /// <param name="Sender">Who asked, as the network path of the request names it; null for the node itself.</param>
        /// <param name="Version">The OCPP a peer added by its Url speaks: that of the request.</param>
        internal async Task<(String? ReasonCode, String? AdditionalInfo)> Write(String          Peer,
                                                                               String          Variable,
                                                                               String          Value,
                                                                               String?         Sender,
                                                                               OCPPVersion     Version)
        {

            var result = WritePeerCore(Peer,
                                       Variable,
                                       Value,
                                       Sender,
                                       Version,
                                       null,
                                       null,
                                       sentence => log?.Invoke(sentence),
                                       out var deferredChange);

            if (deferredChange is not null)
            {
                var error = await LaterWhereItMoves(true, deferredChange).ConfigureAwait(false);
                return error is null
                           ? (null, null)
                           : ("InvalidValue", $"{Component}[{Peer}].{Variable}: {error}");
            }

            return result;

        }

        /// <summary>
        /// Write one variable of one peer synchronously. When
        /// <paramref name="ConnectedEndpoints"/> is provided (running inside a
        /// <see cref="ConnectionStore.TryTransaction"/>), moving changes execute
        /// immediately inside the transaction and live state is read from the
        /// pre-captured snapshots instead of calling back into WWCPNode.
        /// </summary>
        private (String? ReasonCode, String? AdditionalInfo) WritePeerCore(String                  Peer,
                                                                           String                  Variable,
                                                                           String                  Value,
                                                                           String?                 Sender,
                                                                           OCPPVersion             Version,
                                                                           IReadOnlySet<String>?   ConnectedEndpoints,
                                                                           IReadOnlySet<String>?   RegisteredPeers,
                                                                           Action<String>?         Log,
                                                                           out Func<String?>?      DeferredChange,
                                                                           Boolean                 HasWriterOverride   = false,
                                                                           PeerEntry?              WriterOverride      = null)
        {

            DeferredChange = null;

            var inTransaction = ConnectedEndpoints is not null;
            var variable      = Variable.ToLowerInvariant();
            var where         = $"{Component}[{Peer}].{Variable}";

            if (!OCPPPeerController.TryCheck(Peer, Variable, Value, out var refusal))
                return (refusal.ReasonCode, refusal.AdditionalInfo);

            if (variable is "connected" or "connectionid" or "registrationstatus" or "dialledthrough" or "dnscurrent")
                return ("ReadOnly", $"{where} is read-only.");

            var peer    = PeerOf(Peer);
            var writer  = HasWriterOverride ? WriterOverride : WriterOf(Sender);

            #region Who may write it

            // The node itself, and the primary, everything; a successor the
            // connection mode of the other peers; nobody else anything.
            if (writer is not null && writer.Role != PeerRole.Primary)
            {

                var mayWrite = writer.Role    == PeerRole.Successor &&
                               variable       == "connectionmode"   &&
                               peer           is not null           &&
                               peer.Id        != writer.Id;

                if (!mayWrite)
                    return ("SecurityError", $"{where} is not written by '{writer.Id}', {writer.Role.WithArticle()}: a successor writes the connection mode of the other peers, and only the primary everything else.");

            }

            if (Sender is not null && writer is null)
                return ("SecurityError", $"'{Sender}' is no peer of this node, and writes no peer.");

            #endregion

            var asked = writer is not null ? $"peer '{writer.Id}'" : "this node";

            #region Url of a peer there is not: it is added

            if (peer is null)
            {

                if (variable != "url")
                    return ("NotFound", $"There is no peer '{Peer}': it is added by writing its Url first.");

                if (PeerIds.Count() >= MaxPeers)
                    return ("OutOfRange", $"This node takes {MaxPeers} peers.");

                if (!URL.TryParse(Value.Trim(), out var url))
                    return ("InvalidValue", $"{where}: '{Value}' is no URL.");

                if (!node.Connections.TryAddPeer(Peer,
                                                 I18NString.Create($"Peer '{Peer}', written over OCPP by {asked}"),
                                                 url,
                                                 ConnectionEntry.AsText(Version),
                                                 null,
                                                 out _,
                                                 out var error))
                    return ("InvalidValue", $"{where}: {error}");

                Log?.Invoke($"Peer '{Peer}' was added over OCPP by {asked}: {WithoutLogin(url.ToString())}, a Successor, not enabled yet.");
                return (null, null);

            }

            #endregion

            var endpoint = EndpointOf(peer);

            // How a peer is reached is read-only while its connection is up: a
            // change would close it and open another, and a connection is closed
            // by an explicit command only. Another way to the same back end is
            // another peer, migrated to as any other ("CSMS Migration with EVQI
            // Transport Extensions", section 3.5). Not connected, it may be changed.
            var isConnected = ConnectedEndpoints is not null
                                  ? peer.EndpointIds.Any(ConnectedEndpoints.Contains)
                                  : peer.EndpointIds.Any(node.IsConnectedNow);

            if (variable is "url" or "identity" or "basicauthpassword" or "hostkeypins" or "ocppversion" or "securityprofile" &&
                isConnected)
                return ("ReadOnly", $"{where} is read-only while peer '{peer.Id}' is connected: how a peer is reached is not changed under a connection. " +
                                    $"Write a new peer, test it, enable it, and migrate to it - or close this connection first.");

            switch (variable)
            {

                #region Url, Identity, BasicAuthPassword, SecurityProfile, OCPPVersion: its endpoint

                case "url":
                {

                    if (endpoint is null)
                        return ("NotFound", $"Peer '{Peer}' has no endpoint.");

                    var login = endpoint.URL.Login?.ToString();

                    if (!URL.TryParse(WithLogin(Value.Trim(), login), out var url))
                        return ("InvalidValue", $"{where}: '{Value}' is no URL.");

                    return Said(UpdateEndpoint(endpoint, url, endpoint.AuthenticationId, null), $"The Url of peer '{Peer}' was written over OCPP by {asked}.", Log);

                }

                case "identity":
                {

                    if (endpoint is null)
                        return ("NotFound", $"Peer '{Peer}' has no endpoint.");

                    var identity = Value.Trim();

                    if (!URL.TryParse(WithLogin(WithoutLogin(endpoint.URL.ToString()), identity.Length > 0 ? identity : null), out var url))
                        return ("InvalidValue", $"{where}: '{identity}' makes no URL.");

                    // The credentials sign in as it as well.
                    if (endpoint.AuthenticationId is String authenticationId && identity.Length > 0)
                    {
                        var authDescription = node.Connections.Authentications.FirstOrDefault(a => a.Id == authenticationId)?.Description
                                              ?? I18NString.Create($"Peer '{Peer}', written over OCPP");

                        if (!node.Connections.TryUpdateBasicAuthentication(authenticationId, User_Id.Parse(identity), null, authDescription, out var authError))
                            return ("InvalidValue", $"{where}: {authError}");
                    }

                    return Said(UpdateEndpoint(endpoint, url, endpoint.AuthenticationId, null), $"The identity towards peer '{Peer}' was written over OCPP by {asked}.", Log);

                }

                case "basicauthpassword":
                {

                    if (endpoint is null)
                        return ("NotFound", $"Peer '{Peer}' has no endpoint.");

                    var login = endpoint.URL.Login ??
                                (User_Id.TryParse(node.FileTransferIdentity, out var fileId) ? fileId : (User_Id?) null) ??
                                User_Id.TryParse(Peer);

                    if (!login.HasValue)
                        return ("InvalidValue", $"{where}: set Identity before BasicAuthPassword.");

                    if (endpoint.AuthenticationId is String authenticationId)
                    {
                        var authDescription = node.Connections.Authentications.FirstOrDefault(a => a.Id == authenticationId)?.Description
                                              ?? I18NString.Create($"Peer '{Peer}', written over OCPP");

                        if (!node.Connections.TryUpdateBasicAuthentication(authenticationId, login, Value, authDescription, out var authError))
                            return ("InvalidValue", $"{where}: {authError}");
                    }

                    else
                    {

                        if (!node.Connections.TryAddPasswordAuthentication(login, Value, I18NString.Create($"Peer '{Peer}', written over OCPP"), out var newId, out var authError))
                            return ("InvalidValue", $"{where}: {authError}");

                        if (UpdateEndpoint(endpoint, endpoint.URL, newId, null) is String error)
                        {
                            node.Connections.TryRemoveAuthentication(newId, out _);
                            return ("InvalidValue", $"{where}: {error}");
                        }

                    }

                    Log?.Invoke($"The password towards peer '{Peer}' was written over OCPP by {asked}.");
                    return (null, null);

                }

                case "hostkeypins":
                {

                    if (endpoint is null)
                        return ("NotFound", $"Peer '{Peer}' has no endpoint.");

                    return Said(UpdateEndpoint(endpoint, endpoint.URL, endpoint.AuthenticationId, null, Value.Trim()),
                                $"The host keys of peer '{Peer}' were written over OCPP by {asked}.",
                                Log);

                }

                case "securityprofile":
                {

                    if (endpoint is null)
                        return ("NotFound", $"Peer '{Peer}' has no endpoint.");

                    var profile = SecurityProfileOf(endpoint);

                    return profile == Value.Trim()
                               ? (null, null)
                               : ("InvalidValue", $"{where}: the endpoint of peer '{Peer}' is of security profile {(profile.Length > 0 ? profile : "none")}, as its URL and its client certificate say; write its Url to change it.");

                }

                case "ocppversion":
                {

                    if (endpoint is null)
                        return ("NotFound", $"Peer '{Peer}' has no endpoint.");

                    var version = Value.Trim().Equals("OCPP16", StringComparison.OrdinalIgnoreCase) ? OCPPVersion.OCPP1_6 : OCPPVersion.OCPP2_1;

                    return Said(UpdateEndpoint(endpoint, endpoint.URL, endpoint.AuthenticationId, ConnectionEntry.AsText(version)),
                                $"Peer '{Peer}' speaks {ConnectionEntry.AsText(version)} now, as {asked} wrote over OCPP.",
                                Log);

                }

                #endregion

                #region Role, Kind

                case "role":
                {

                    var roleValue = Value.Trim();

                    String? ChangeRole()
                        => node.Connections.TryUpdatePeer(peer.Id, null, null, roleValue, null, null, out var why) ? null : why;

                    // Outside a transaction, making another peer the primary defers
                    // the mutation so the response can leave the wire first; inside
                    // TryTransaction, the mutation commits synchronously and only
                    // OnConnectionsChanged is delayed by AfterTheResponse.
                    if (!inTransaction && roleValue.Equals("Primary", StringComparison.OrdinalIgnoreCase))
                    {
                        DeferredChange = ChangeRole;
                        return (null, null);
                    }

                    var error = ChangeRole();

                    return error is null
                               ? (null, null)
                               : ("InvalidValue", $"{where}: {error}");

                }

                case "kind":
                    return node.Connections.TryUpdatePeer(peer.Id, null, Value.Trim(), null, null, null, out var kindError)
                               ? (null, null)
                               : ("InvalidValue", $"{where}: {kindError}");

                #endregion

                #region Enabled, ConnectionMode, Remove

                case "enabled":
                {

                    var enabled = Value.Trim().Equals("true", StringComparison.OrdinalIgnoreCase);

                    if (!node.Connections.TrySetPeerEnabled(peer.Id, enabled, out var error))
                        return ("InvalidValue", $"{where}: {error}");

                    Log?.Invoke($"Peer '{Peer}' was {(enabled ? "enabled" : "disabled")} over OCPP by {asked}.");
                    return (null, null);

                }

                case "maytakeover":
                {

                    var mayTakeOver = Value.Trim().Equals("true", StringComparison.OrdinalIgnoreCase);

                    if (!node.Connections.TrySetMayTakeOver(peer.Id, mayTakeOver, out var error))
                        return ("InvalidValue", $"{where}: {error}");

                    Log?.Invoke($"Peer '{Peer}' {(mayTakeOver ? "may" : "may not")} take over now, as {asked} wrote over OCPP.");
                    return (null, null);

                }

                case "connectionmode":
                {

                    var persistent  = Value.Trim().Equals("Persistent", StringComparison.OrdinalIgnoreCase);
                    var takesOver   = !persistent && peer.Role == PeerRole.Primary;

                    if (takesOver)
                    {

                        if (writer is null || writer.Role != PeerRole.Successor)
                            return ("InvalidValue", $"{where}: '{Peer}' is the primary. It is put on demand by a successor, which takes over that way, or after another peer was made the primary.");

                        if (!writer.Enabled)
                            return ("InvalidValue", $"{where}: '{writer.Id}' is not enabled, and takes over nothing.");

                        if (!writer.MayTakeOver)
                            return ("TakeOverNotAllowed", $"{where}: '{writer.Id}' may not take over: the primary said so with {Component}[{writer.Id}].MayTakeOver.");

                        var isRegistered = RegisteredPeers is not null
                                               ? RegisteredPeers.Contains(writer.Id)
                                               : node.LiveConnections().FirstOrDefault(connection => connection.Peer.Id == writer.Id) is LiveConnection itsConnection &&
                                                 itsConnection.State?.Status == ConnectionStatus.Connected &&
                                                 registrationOf?.Invoke(itsConnection.ConnectionId) is "Accepted";

                        if (!isRegistered)
                            return ("NotRegistered", $"{where}: '{writer.Id}' takes over once it is connected and has accepted the BootNotification of this node.");

                    }

                    String? ChangeMode()
                    {

                        if (!node.Connections.TrySetConnectionMode(peer.Id, persistent, writer?.Id, out var why, out var switchover))
                            return why;

                        Log?.Invoke($"Peer '{Peer}' is connected to {(persistent ? "always" : "on demand")} now, as {asked} wrote over OCPP" +
                                    (switchover is not null ? $". {switchover}" : "."));

                        return null;

                    }

                    if (!inTransaction && takesOver)
                    {
                        DeferredChange = ChangeMode;
                        return (null, null);
                    }

                    var error = ChangeMode();

                    return error is null
                               ? (null, null)
                               : ("InvalidValue", $"{where}: {error}");

                }

                #region OnDNSChange, DNSMoveSpread, DNSMoveSettle, DNSMovesPerHour: "dnsChanges"

                case "ondnschange":
                case "dnsmovespread":
                case "dnsmovesettle":
                case "dnsmovesperhour":
                {

                    var text      = Value.Trim();
                    var settings  = peer.DNSChanges;

                    if (variable == "ondnschange")
                    {

                        OnDNSChange? mode = null;

                        if (text.Length > 0)
                        {
                            if (!DNSChangeSettings.TryParseMode(text, out var parsed))
                                return ("InvalidValue", $"{where}: '{text}' is none of Ignore, MoveOnRemoval, MoveToBetter or Reconnect.");
                            mode = parsed;
                        }

                        settings = settings with { Mode = mode };

                    }

                    else
                    {

                        UInt32? number = null;

                        if (text.Length > 0)
                        {
                            if (!UInt32.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed))
                                return ("InvalidValue", $"{where}: '{text}' is no whole number.");
                            number = parsed;
                        }

                        settings = variable switch {
                                       "dnsmovespread"  => settings with { MoveSpread       = number },
                                       "dnsmovesettle"  => settings with { Settle           = number },
                                       _                => settings with { MaxMovesPerHour  = number.HasValue ? (Byte) number.Value : null }
                                   };

                    }

                    if (!node.Connections.TrySetDNSChanges(peer.Id, settings, out var error))
                        return ("InvalidValue", $"{where}: {error}");

                    Log?.Invoke($"How peer '{Peer}' follows DNS changes was written over OCPP by {asked}: {Variable} = '{text}'.");
                    return (null, null);

                }

                #endregion

                case "remove":
                {

                    if (!Value.Trim().Equals("true", StringComparison.OrdinalIgnoreCase))
                        return (null, null);

                    if (!node.Connections.TryRemovePeer(peer.Id, out var error))
                        return ("InvalidValue", $"{where}: {error}");

                    Log?.Invoke($"Peer '{Peer}' was taken away over OCPP by {asked}.");
                    return (null, null);

                }

                #endregion

            }

            return ("NotFound", $"Unknown variable '{Variable}' of component '{Component}'!");

        }

        #endregion


        #region (internal) WriterOf(Sender)

        /// <summary>
        /// The peer a request came from, by the source of its network path: a
        /// line of this node is named "connection-&lt;id&gt;", or by the node it
        /// names; the alias of the back end in charge is the primary. Null for
        /// none, and for no sender at all.
        /// </summary>
        internal PeerEntry? WriterOf(String? Sender)
        {

            if (Sender is null)
                return null;

            if (Sender.StartsWith("connection-", StringComparison.Ordinal))
                return node.Connections.PeerOf(Sender["connection-".Length..]);

            if (Sender is "CSMS" or "CentralSystem")
                return node.Connections.Primaries.GetValueOrDefault(ConnectionUse.OCPP);

            var connections = node.Connections.Connections;

            return connections.FirstOrDefault(connection => !connection.Inbound && connection.RemoteNodeId == Sender) is ConnectionEntry named
                       ? node.Connections.PeerOf(named.Id)
                       : node.Connections.Peers.FirstOrDefault(peer => peer.Id == Sender);

        }

        #endregion

        #region (private) Helpers

        private Boolean IsOCPP(PeerEntry Peer)
            => node.Connections.UseOf(Peer) == ConnectionUse.OCPP;

        private PeerEntry? PeerOf(String Peer)

            => node.Connections.Peers.FirstOrDefault(peer => String.Equals(peer.Id, Peer, StringComparison.OrdinalIgnoreCase) && IsOCPP(peer));

        private ConnectionEntry? EndpointOf(PeerEntry Peer)

            => Peer.EndpointIds.Count > 0
                   ? node.Connections.Connections.FirstOrDefault(connection => connection.Id == Peer.EndpointIds[0])
                   : null;

        private String? UpdateEndpoint(ConnectionEntry  Endpoint,
                                       URL              URL,
                                       String?          AuthenticationId,
                                       String?          Version,
                                       String?          SshHostKey   = null)

            => node.Connections.TryUpdateConnection(Endpoint.Id,
                                                    Endpoint.Description,
                                                    URL,
                                                    Endpoint.ConnectionType.ToString(),
                                                    Endpoint.AutoConnect,
                                                    AuthenticationId,
                                                    Endpoint.CertificateId,
                                                    out var error,
                                                    OCPPVersion: Version ?? ConnectionEntry.AsText(Endpoint.OCPPVersion),
                                                    SshHostKey:  SshHostKey)
                   ? null
                   : error;

        private static (String?, String?) Said(String?          Error,
                                               String           Sentence,
                                               Action<String>?  Log)
        {

            if (Error is not null)
                return ("InvalidValue", Error);

            Log?.Invoke(Sentence);
            return (null, null);

        }

        private Boolean CheckOldAttributeValue(SetVariableEntry  Entry,
                                               out String?       ReasonCode,
                                               out String?       AdditionalInfo)
        {

            ReasonCode     = null;
            AdditionalInfo = null;

            if (Entry.Data.OldAttributeValue is not String believed)
                return true;

            if (Entry.Component is OCPPPeersController)
            {

                if (believed != (PeersValue(Entry.Variable.Name) ?? ""))
                {
                    ReasonCode     = "ValueChanged";
                    AdditionalInfo = $"{nameof(OCPPPeersController)}.{Entry.Variable.Name} is no longer '{believed}'.";
                    return false;
                }

                return true;

            }

            var peer = PeerIdOf(Entry);

            if (Entry.Component is OCPPPeerController { IsNew: true })
            {

                if (believed.Length > 0)
                {
                    ReasonCode     = "ValueChanged";
                    AdditionalInfo = $"{Component}[{peer}].{Entry.Variable.Name} is new, not '{believed}'.";
                    return false;
                }

                return true;

            }

            if (Entry.Variable.Name.Equals("BasicAuthPassword", StringComparison.OrdinalIgnoreCase))
            {

                if (believed != ActualPasswordOf(peer))
                {
                    ReasonCode     = "ValueChanged";
                    AdditionalInfo = $"{Component}[{peer}].{Entry.Variable.Name} does not match the expected value.";
                    return false;
                }

                return true;

            }

            if (believed != (PeerValue(peer, Entry.Variable.Name) ?? ""))
            {
                ReasonCode     = "ValueChanged";
                AdditionalInfo = $"{Component}[{peer}].{Entry.Variable.Name} is no longer '{believed}'.";
                return false;
            }

            return true;

        }

        private String ActualPasswordOf(String Peer)
        {

            if (PeerOf(Peer) is not PeerEntry peer ||
                EndpointOf(peer) is not ConnectionEntry endpoint ||
                endpoint.AuthenticationId is not String authId)
            {
                return "";
            }

            return node.Connections.Authentications.
                       FirstOrDefault(auth => auth.Id == authId)?.Password ?? "";

        }

        private static String PeerIdOf(SetVariableEntry Entry)

            => (Entry.Component as OCPPPeerController)?.Peer ?? Entry.Component.Instance ?? "";

        private static (Boolean IsPeers, String Peer, String Variable) TargetKeyOf(SetVariableEntry Entry)

            => Entry.Component is OCPPPeersController
                   ? (true,  "",                                   Entry.Variable.Name.ToLowerInvariant())
                   : (false, PeerIdOf(Entry).ToLowerInvariant(),   Entry.Variable.Name.ToLowerInvariant());

        private static String Where(SetVariableEntry Entry)

            => Entry.Component is OCPPPeersController
                   ? $"{nameof(OCPPPeersController)}.{Entry.Variable.Name}"
                   : $"{Component}[{PeerIdOf(Entry)}].{Entry.Variable.Name}";

        private static Int32 PriorityOf(SetVariableEntry Entry)
        {

            if (Entry.Component is OCPPPeersController)
                return 0;

            var value = (Entry.Data.AttributeValue ?? "").Trim();

            return Entry.Variable.Name.ToLowerInvariant() switch {
                       "url"               => 1,
                       "identity"          => 2,
                       "basicauthpassword" => 3,
                       "hostkeypins"       => 3,
                       "ocppversion"       => 3,
                       "securityprofile"   => 3,
                       "kind"              => 4,
                       "maytakeover"       => 4,
                       "enabled"           => value.Equals("true",       StringComparison.OrdinalIgnoreCase) ? 5 : 10,
                       "connectionmode"    => value.Equals("Persistent", StringComparison.OrdinalIgnoreCase) ? 6 : 8,
                       "role"              => value.Equals("Primary",    StringComparison.OrdinalIgnoreCase) ? 7 : 9,
                       "remove"            => 11,
                       _                   => 12
                   };

        }

        /// <summary>
        /// Make a change now, or - where it hangs up the connection the request
        /// came over - once its response is on its way.
        /// </summary>
        private static async Task<String?> LaterWhereItMoves(Boolean        Moves,
                                                             Func<String?>  Change)
        {

            if (!Moves)
                return Change();

            await Task.Yield();

            _ = Task.Run(async () => {
                await Task.Delay(AfterTheResponse).ConfigureAwait(false);
                Change();
            });

            return null;

        }

        private static String SecurityProfileOf(ConnectionEntry Endpoint)
        {

            var url = Endpoint.URL.ToString();

            if (url.StartsWith("ws://",  StringComparison.OrdinalIgnoreCase)) return "1";
            if (url.StartsWith("wss://", StringComparison.OrdinalIgnoreCase)) return Endpoint.CertificateId is not null ? "3" : "2";

            return "";

        }

        private static String WithoutLogin(String URL)
        {
            var match = userInfo.Match(URL);
            return match.Success ? match.Groups[1].Value + match.Groups[2].Value : URL;
        }

        private static String WithLogin(String URL, String? Login)
        {
            var match = userInfo.Match(URL);
            return match.Success
                       ? match.Groups[1].Value + (Login is not null ? Login + "@" : "") + match.Groups[2].Value
                       : URL;
        }

        private static String? SenderOf(SetVariablesRequest? Request)

            => Request?.NetworkPath is { Length: > 0 } path
                   ? path.Source.ToString()
                   : null;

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
