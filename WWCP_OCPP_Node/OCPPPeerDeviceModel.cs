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
    /// OCPP has no atomic SetVariables, and a peer is written one variable at a
    /// time: its Url adds it - disabled, so that a peer written half is never
    /// connected to -, and Enabled activates it once it is whole and tested.
    /// A request with ACID or BASE is refused here: the peers are set one entry
    /// at a time ("Safe and Secure Device Model Updates" would matter much for
    /// them; section 4.4 of the paper).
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

            var endpoint  = EndpointOf(peer);
            var live      = node.LiveConnections().FirstOrDefault(connection => connection.Peer.Id == peer.Id);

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
                       "connected"           => live?.State?.Status == ConnectionStatus.Connected ? "true" : "false",
                       "connectionid"        => live?.ConnectionId ?? "",
                       "registrationstatus"  => (live is not null ? registrationOf?.Invoke(live.ConnectionId) : null) ?? "NotAsked",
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

        #region SetVariablesAsync(Entries, DataConsistencyModel, CancellationToken)

        /// <summary>
        /// Set variables of the peers, one entry at a time, in the order of the
        /// request.
        /// </summary>
        public async Task<IReadOnlyList<SetVariableResult>> SetVariablesAsync(IReadOnlyList<SetVariableEntry>  Entries,
                                                                              DataConsistencyModel             DataConsistencyModel,
                                                                              CancellationToken                CancellationToken)
        {

            var results = new List<SetVariableResult>(Entries.Count);

            if (DataConsistencyModel == DataConsistencyModel.ACID ||
                DataConsistencyModel == DataConsistencyModel.BASE)
            {

                foreach (var entry in Entries)
                    results.Add(Result(entry, SetVariableStatus.Rejected, "UnsupportedRequest",
                                       $"{Component} is set one entry at a time: a peer is added disabled by its Url, and enabled once it is whole. " +
                                       $"Send the request with the data consistency model IndependentRequests."));

                return results;

            }

            await oneRequestAtATime.WaitAsync(CancellationToken);

            try
            {

                foreach (var entry in Entries)
                {

                    var sender  = SenderOf(entry.Request);

                    // OCPPPeersController: the limits of the requests of a sender.
                    if (entry.Component is OCPPPeersController)
                    {

                        if (entry.Data.OldAttributeValue is String believedOfAll &&
                            believedOfAll != (PeersValue(entry.Variable.Name) ?? ""))
                        {
                            results.Add(Result(entry, SetVariableStatus.Rejected, "ValueChanged", $"{nameof(OCPPPeersController)}.{entry.Variable.Name} is no longer '{believedOfAll}'."));
                            continue;
                        }

                        var (reasonOfAll, infoOfAll) = WritePeers(entry.Variable.Name, entry.Data.AttributeValue ?? "", sender);

                        results.Add(reasonOfAll is null
                                        ? Result(entry, SetVariableStatus.Accepted)
                                        : Result(entry, SetVariableStatus.Rejected, reasonOfAll, infoOfAll));

                        continue;

                    }

                    var peer    = (entry.Component as OCPPPeerController)?.Peer ?? entry.Component.Instance ?? "";

                    // Set only where it still is what the sender believes it to be.
                    if (entry.Data.OldAttributeValue is String believed &&
                        !(entry.Component is OCPPPeerController { IsNew: true }) &&
                        believed != (PeerValue(peer, entry.Variable.Name) ?? ""))
                    {
                        results.Add(Result(entry, SetVariableStatus.Rejected, "ValueChanged", $"{Component}[{peer}].{entry.Variable.Name} is no longer '{believed}'."));
                        continue;
                    }

                    var (reason, info) = await Write(peer,
                                                     entry.Variable.Name,
                                                     entry.Data.AttributeValue ?? "",
                                                     sender,
                                                     OCPPVersion.OCPP2_1);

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
        {

            var where = $"{nameof(OCPPPeersController)}.{Variable}";

            if (!OCPPPeersController.TryCheck(Variable, Value, out var refusal))
                return (refusal.ReasonCode, refusal.AdditionalInfo);

            var writer = WriterOf(Sender);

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

            log?.Invoke($"{where} is {perMinute} now, as {(writer is not null ? $"peer '{writer.Id}'" : "this node")} wrote over OCPP.");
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

            var variable  = Variable.ToLowerInvariant();
            var where     = $"{Component}[{Peer}].{Variable}";

            if (!OCPPPeerController.TryCheck(Peer, Variable, Value, out var refusal))
                return (refusal.ReasonCode, refusal.AdditionalInfo);

            if (variable is "connected" or "connectionid" or "registrationstatus" or "dialledthrough" or "dnscurrent")
                return ("ReadOnly", $"{where} is read-only.");

            var peer    = PeerOf(Peer);
            var writer  = WriterOf(Sender);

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

                log?.Invoke($"Peer '{Peer}' was added over OCPP by {asked}: {WithoutLogin(url.ToString())}, a Successor, not enabled yet.");
                return (null, null);

            }

            #endregion

            var endpoint = EndpointOf(peer);

            // How a peer is reached is read-only while its connection is up: a
            // change would close it and open another, and a connection is closed
            // by an explicit command only. Another way to the same back end is
            // another peer, migrated to as any other ("CSMS Migration with EVQI
            // Transport Extensions", section 3.5). Not connected, it may be changed.
            if (variable is "url" or "identity" or "basicauthpassword" or "hostkeypins" or "ocppversion" or "securityprofile" &&
                peer.EndpointIds.Any(node.IsConnectedNow))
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

                    return Said(UpdateEndpoint(endpoint, url, endpoint.AuthenticationId, null), $"The Url of peer '{Peer}' was written over OCPP by {asked}.");

                }

                case "identity":
                {

                    if (endpoint is null)
                        return ("NotFound", $"Peer '{Peer}' has no endpoint.");

                    var identity = Value.Trim();

                    if (!URL.TryParse(WithLogin(WithoutLogin(endpoint.URL.ToString()), identity.Length > 0 ? identity : null), out var url))
                        return ("InvalidValue", $"{where}: '{identity}' makes no URL.");

                    // The credentials sign in as it as well.
                    if (endpoint.AuthenticationId is String authenticationId && identity.Length > 0 &&
                        !node.Connections.TryUpdateBasicAuthentication(authenticationId, User_Id.Parse(identity), null, null, out var authError))
                        return ("InvalidValue", $"{where}: {authError}");

                    return Said(UpdateEndpoint(endpoint, url, endpoint.AuthenticationId, null), $"The identity towards peer '{Peer}' was written over OCPP by {asked}.");

                }

                case "basicauthpassword":
                {

                    if (endpoint is null)
                        return ("NotFound", $"Peer '{Peer}' has no endpoint.");

                    var login = endpoint.URL.Login ?? User_Id.Parse(node.FileTransferIdentity);

                    if (endpoint.AuthenticationId is String authenticationId)
                    {
                        if (!node.Connections.TryUpdateBasicAuthentication(authenticationId, login, Value, null, out var authError))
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

                    log?.Invoke($"The password towards peer '{Peer}' was written over OCPP by {asked}.");
                    return (null, null);

                }

                case "hostkeypins":
                {

                    if (endpoint is null)
                        return ("NotFound", $"Peer '{Peer}' has no endpoint.");

                    return Said(UpdateEndpoint(endpoint, endpoint.URL, endpoint.AuthenticationId, null, Value.Trim()),
                                $"The host keys of peer '{Peer}' were written over OCPP by {asked}.");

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
                                $"Peer '{Peer}' speaks {ConnectionEntry.AsText(version)} now, as {asked} wrote over OCPP.");

                }

                #endregion

                #region Role, Kind

                case "role":
                {

                    // Making another one the primary hangs up and connects anew the
                    // connection the request came over: once its response is on its way.
                    var error = await LaterWhereItMoves(Value.Trim().Equals("Primary", StringComparison.OrdinalIgnoreCase),
                                                        () => node.Connections.TryUpdatePeer(peer.Id, null, null, Value.Trim(), null, null, out var why) ? null : why);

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

                    log?.Invoke($"Peer '{Peer}' was {(enabled ? "enabled" : "disabled")} over OCPP by {asked}.");
                    return (null, null);

                }

                case "maytakeover":
                {

                    var mayTakeOver = Value.Trim().Equals("true", StringComparison.OrdinalIgnoreCase);

                    if (!node.Connections.TrySetMayTakeOver(peer.Id, mayTakeOver, out var error))
                        return ("InvalidValue", $"{where}: {error}");

                    log?.Invoke($"Peer '{Peer}' {(mayTakeOver ? "may" : "may not")} take over now, as {asked} wrote over OCPP.");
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

                        if (node.LiveConnections().FirstOrDefault(connection => connection.Peer.Id == writer.Id) is not LiveConnection itsConnection ||
                            itsConnection.State?.Status != ConnectionStatus.Connected ||
                            registrationOf?.Invoke(itsConnection.ConnectionId) is not "Accepted")
                        {
                            return ("NotRegistered", $"{where}: '{writer.Id}' takes over once it is connected and has accepted the BootNotification of this node.");
                        }

                    }

                    // A switchover connects anew the lines whose names change - the
                    // one this request came over among them -: once the response is
                    // on its way. Every check that can refuse it was made above.
                    var error = await LaterWhereItMoves(takesOver,
                                                        () => {

                                                            if (!node.Connections.TrySetConnectionMode(peer.Id, persistent, writer?.Id, out var why, out var switchover))
                                                                return why;

                                                            log?.Invoke($"Peer '{Peer}' is connected to {(persistent ? "always" : "on demand")} now, as {asked} wrote over OCPP" +
                                                                        (switchover is not null ? $". {switchover}" : "."));

                                                            return null;

                                                        });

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

                    log?.Invoke($"How peer '{Peer}' follows DNS changes was written over OCPP by {asked}: {Variable} = '{text}'.");
                    return (null, null);

                }

                #endregion

                case "remove":
                {

                    if (!Value.Trim().Equals("true", StringComparison.OrdinalIgnoreCase))
                        return (null, null);

                    if (!node.Connections.TryRemovePeer(peer.Id, out var error))
                        return ("InvalidValue", $"{where}: {error}");

                    log?.Invoke($"Peer '{Peer}' was taken away over OCPP by {asked}.");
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

        private (String?, String?) Said(String? Error, String Sentence)
        {

            if (Error is not null)
                return ("InvalidValue", Error);

            log?.Invoke(Sentence);
            return (null, null);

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
