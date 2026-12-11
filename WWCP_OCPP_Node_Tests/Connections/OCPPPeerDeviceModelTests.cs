/*
 * Copyright (c) 2014-2026 GraphDefined GmbH <achim.friedland@graphdefined.com>
 * This file is part of WWCP OCPP <https://github.com/OpenChargingCloud/WWCP_OCPP>
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *     http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

#region Usings

using NUnit.Framework;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Configuration;
using cloud.charging.open.protocols.WWCP.Node.Connections;
using cloud.charging.open.protocols.WWCP.Node.TestKit;

using cloud.charging.open.protocols.OCPPv2_1;

using OCPPVersion = cloud.charging.open.protocols.WWCP.Node.Connections.OCPPVersion;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node.Tests.Connections
{

    /// <summary>
    /// The peers of a node as OCPPPeerController says them: who may write
    /// them, and how a refusal names the writer.
    /// </summary>
    [TestFixture]
    public class OCPPPeerDeviceModelTests
    {

        #region (class) ANode

        /// <summary>
        /// A bare node given OCPP's connecting and the store of the test.
        /// </summary>
        private sealed class ANode : WWCPNode
        {

            public ANode(String Directory, TimeProvider? Clock = null)

                : base(AccountsPath:      Path.Combine(Directory, "accounts"),
                       ConfigFile:        new WWCPConfigFile(Path.Combine(Directory, WWCPConfigFile.DefaultFileName)),
                       CertificateKinds:  [],
                       LogToConsole:      false,
                       BridgeDebugLog:    false,
                       TimeProvider:      Clock)

            {
                SetConnectingOf(ConnectionUse.OCPP, new OCPPConnecting(this, () => null, () => null!));
            }

            public void Keeps(ConnectionStore Store)
                => Connections = Store;

        }

        #endregion

        #region Data

        private String directory = "";

        #endregion

        #region Setup / TearDown

        [SetUp]
        public void Setup()
        {
            directory = Path.Combine(Path.GetTempPath(), "ocpp-peer-model-" + Guid.NewGuid().ToString("N")[..12]);
            Directory.CreateDirectory(directory);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (Directory.Exists(directory))
                    Directory.Delete(directory, recursive: true);
            }
            catch
            { }
        }

        #endregion

        #region (private) Add(Store, Description)

        private static String Add(ConnectionStore Store, String Description)
        {

            Assert.That(Store.TryAddConnection(I18NString.Create(Description), URL.Parse($"ws://127.0.0.1:{TestPorts.Free()}/node01"), "CSMS", true, null, null,
                                               out var id, out var error,
                                               OCPPVersion: "2.1"),
                        Is.True, error);

            return id!;

        }

        #endregion


        #region AWriterThatMayNot_IsNamedWithTheArticleOfItsRole()

        /// <summary>
        /// Neither an observer nor a successor may switch the primary off; the
        /// refusal names the writer with the article its role takes - it said
        /// "a Observer".
        /// </summary>
        [Test]
        public async Task AWriterThatMayNot_IsNamedWithTheArticleOfItsRole()
        {

            await using var node   = new ANode(directory);
            var             store  = new ConnectionStore(Path.Combine(directory, ConnectionStore.DefaultDirectoryName), Rules: OCPPConnecting.Rules);

            node.Keeps(store);

            var primary    = Add(store, "The CSMS");
            var watcher    = Add(store, "A watcher");
            var heir       = Add(store, "An heir");

            String PeerOf(String ConnectionId) => store.PeerOf(ConnectionId)!.Id;

            Assert.That(store.TryUpdatePeer(PeerOf(watcher), null, null, "Observer",  null, null, out var error), Is.True, error);
            Assert.That(store.TryUpdatePeer(PeerOf(heir),    null, null, "Successor", null, null, out error),     Is.True, error);

            var model          = new OCPPPeerDeviceModel(node);
            var byTheWatcher   = await model.Write(PeerOf(primary), "Enabled", "false", $"connection-{watcher}", OCPPVersion.OCPP2_1);
            var byTheHeir      = await model.Write(PeerOf(primary), "Enabled", "false", $"connection-{heir}",    OCPPVersion.OCPP2_1);

            Assert.Multiple(() => {

                Assert.That(byTheWatcher.ReasonCode,      Is.EqualTo("SecurityError"));
                Assert.That(byTheWatcher.AdditionalInfo,  Does.Contain($"'{PeerOf(watcher)}', an Observer:"));

                Assert.That(byTheHeir.ReasonCode,         Is.EqualTo("SecurityError"));
                Assert.That(byTheHeir.AdditionalInfo,     Does.Contain($"'{PeerOf(heir)}', a Successor:"));

            });

        }

        #endregion


        #region (private) Peers()

        /// <summary>
        /// A node with a primary, an observer and an heir - a successor -, and
        /// the peers of it as OCPP says them.
        /// </summary>
        private (ANode Node, ConnectionStore Store, OCPPPeerDeviceModel Model, String Primary, String Watcher, String Heir) Peers(TimeProvider? Clock = null)
        {

            var node   = new ANode(directory, Clock);
            var store  = new ConnectionStore(Path.Combine(directory, ConnectionStore.DefaultDirectoryName), Rules: OCPPConnecting.Rules);

            node.Keeps(store);

            var primary  = Add(store, "The CSMS");
            var watcher  = Add(store, "A watcher");
            var heir     = Add(store, "An heir");

            Assert.That(store.TryUpdatePeer(store.PeerOf(watcher)!.Id, null, null, "Observer",  null, null, out var error), Is.True, error);
            Assert.That(store.TryUpdatePeer(store.PeerOf(heir)!.   Id, null, null, "Successor", null, null, out error),     Is.True, error);

            return (node, store, new OCPPPeerDeviceModel(node), primary, watcher, heir);

        }

        #endregion


        #region AnHeirThePrimarySaidMayNotTakeOver_IsRefusedWithTakeOverNotAllowed()

        /// <summary>
        /// May an heir take over is the primary's to say: told it may not, it
        /// is refused with TakeOverNotAllowed - before it is asked whether it is
        /// registered -, and the primary stays the primary. The heir says nothing
        /// of it itself, and what was said is kept.
        /// </summary>
        [Test]
        public async Task AnHeirThePrimarySaidMayNotTakeOver_IsRefusedWithTakeOverNotAllowed()
        {

            var (node, store, model, primary, _, heir) = Peers();

            await using var _node = node;

            var primaryId  = store.PeerOf(primary)!.Id;
            var heirId     = store.PeerOf(heir)!.Id;

            Assert.That(model.PeerValue(heirId, "MayTakeOver"), Is.EqualTo("true"));

            var byItself   = await model.Write(heirId, "MayTakeOver", "true",  $"connection-{heir}",    OCPPVersion.OCPP2_1);
            var byPrimary  = await model.Write(heirId, "MayTakeOver", "false", $"connection-{primary}", OCPPVersion.OCPP2_1);
            var takeOver   = await model.Write(primaryId, "ConnectionMode", "OnDemand", $"connection-{heir}", OCPPVersion.OCPP2_1);

            Assert.Multiple(() => {

                Assert.That(byItself.ReasonCode,               Is.EqualTo("SecurityError"));
                Assert.That(byPrimary.ReasonCode,              Is.Null, byPrimary.AdditionalInfo);
                Assert.That(model.PeerValue(heirId, "MayTakeOver"), Is.EqualTo("false"));

                Assert.That(takeOver.ReasonCode,               Is.EqualTo("TakeOverNotAllowed"));
                Assert.That(store.PeerOf(primary)!.Role,       Is.EqualTo(PeerRole.Primary));
                Assert.That(store.IsPersistent(store.PeerOf(primary)!), Is.True);

                // Nor does the store let it, asked directly.
                Assert.That(store.TrySetConnectionMode(primaryId, false, heirId, out var why, out _), Is.False);
                Assert.That(why, Does.Contain("may not take over"));

            });

            var again = new ConnectionStore(Path.Combine(directory, ConnectionStore.DefaultDirectoryName), Rules: OCPPConnecting.Rules);

            Assert.That(again.Peers.First(peer => peer.Id == heirId).MayTakeOver, Is.False, "what the primary said is kept");

        }

        #endregion

        #region HowAPeerFollowsDNSChanges_IsReadAndWritten_In21And16()

        /// <summary>
        /// OnDNSChange, DNSMoveSpread, DNSMoveSettle and DNSMovesPerHour of a peer (white
        /// paper "DNS Push in Operation", section 3.1): what is in effect is read - the mode
        /// of its kind, the node's spread - where nothing is said; written by the primary
        /// they are kept in peers.json, "" gives the default back, what is out of range is
        /// refused, and DialledThrough and DNSCurrent are read only. The same as keys of
        /// OCPP 1.6, MultiHoming.&lt;peer&gt;.*.
        /// </summary>
        [Test]
        public async Task HowAPeerFollowsDNSChanges_IsReadAndWritten_In21And16()
        {

            var (node, store, model, primary, _, heir) = Peers();

            await using var _node = node;

            var heirId     = store.PeerOf(heir)!.Id;
            var by         = $"connection-{primary}";

            var before     = (Mode:     model.PeerValue(heirId, "OnDNSChange"),
                              Spread:   model.PeerValue(heirId, "DNSMoveSpread"),
                              Settle:   model.PeerValue(heirId, "DNSMoveSettle"),
                              PerHour:  model.PeerValue(heirId, "DNSMovesPerHour"),
                              Through:  model.PeerValue(heirId, "DialledThrough"),
                              Current:  model.PeerValue(heirId, "DNSCurrent"));

            var mode       = await model.Write(heirId, "OnDNSChange",     "Reconnect", by, OCPPVersion.OCPP2_1);
            var spread     = await model.Write(heirId, "DNSMoveSpread",   "30",        by, OCPPVersion.OCPP2_1);
            var perHour    = await model.Write(heirId, "DNSMovesPerHour", "0",         by, OCPPVersion.OCPP2_1);
            var wrongMode  = await model.Write(heirId, "OnDNSChange",     "Follow",    by, OCPPVersion.OCPP2_1);
            var tooMany    = await model.Write(heirId, "DNSMovesPerHour", "61",        by, OCPPVersion.OCPP2_1);
            var through    = await model.Write(heirId, "DialledThrough",  "elsewhere", by, OCPPVersion.OCPP2_1);
            var written    = store.Peers.Single(peer => peer.Id == heirId).DNSChanges;
            var backAgain  = await model.Write(heirId, "DNSMoveSpread",   "",          by, OCPPVersion.OCPP2_1);

            var settle16   = await model.ChangeAsync($"MultiHoming.{heirId}.DNSMoveSettle", "120",   by);
            var current16  = await model.ChangeAsync($"MultiHoming.{heirId}.DNSCurrent",    "false", by);

            Assert.Multiple(() => {

                Assert.That(before.Mode,          Is.EqualTo("MoveOnRemoval"), "the mode of a CSMS");
                Assert.That(before.Spread,        Is.EqualTo(((UInt32) node.DNSPushMoveSpread.TotalSeconds).ToString()), "the node's spread");
                Assert.That(before.Settle,        Is.EqualTo("300"));
                Assert.That(before.PerHour,       Is.EqualTo("3"));
                Assert.That(before.Through,       Is.EqualTo(""), "not connected");
                Assert.That(before.Current,       Is.EqualTo("true"));

                Assert.That(mode.ReasonCode,      Is.Null, mode.AdditionalInfo);
                Assert.That(spread.ReasonCode,    Is.Null, spread.AdditionalInfo);
                Assert.That(perHour.ReasonCode,   Is.Null, perHour.AdditionalInfo);
                Assert.That(wrongMode.ReasonCode, Is.Not.Null);
                Assert.That(tooMany.ReasonCode,   Is.Not.Null);
                Assert.That(through.ReasonCode,   Is.Not.Null, "DialledThrough is read only");

                Assert.That(written,              Is.EqualTo(new DNSChangeSettings(OnDNSChange.Reconnect, 30, null, 0)));
                Assert.That(backAgain.ReasonCode, Is.Null, backAgain.AdditionalInfo);

                Assert.That(settle16,             Is.EqualTo(cloud.charging.open.protocols.OCPPv1_6.ConfigurationStatus.Accepted));
                Assert.That(current16,            Is.EqualTo(cloud.charging.open.protocols.OCPPv1_6.ConfigurationStatus.Rejected), "DNSCurrent is read only");

                Assert.That(model.Get($"MultiHoming.{heirId}.OnDNSChange")?.Value,      Is.EqualTo("Reconnect"));
                Assert.That(model.Get($"MultiHoming.{heirId}.DNSMoveSettle")?.Value,    Is.EqualTo("120"));
                Assert.That(model.Get($"MultiHoming.{heirId}.DialledThrough")?.AccessRights, Is.EqualTo(cloud.charging.open.protocols.OCPPv1_6.AccessRights.ReadOnly));

            });

            var again = new ConnectionStore(Path.Combine(directory, ConnectionStore.DefaultDirectoryName), Rules: OCPPConnecting.Rules);

            Assert.That(again.Peers.Single(peer => peer.Id == heirId).DNSChanges,
                        Is.EqualTo(new DNSChangeSettings(OnDNSChange.Reconnect, null, 120, 0)),
                        "kept, the spread given back to the node's");

        }

        #endregion

        #region TheLimitsOfConnectionRequests_AreWrittenByThePrimaryAlone_AndKept()

        /// <summary>
        /// How many CloseConnection and TestConnection requests one sender may
        /// make a minute: 3 and 5 unless the primary says otherwise, which
        /// nobody else does; kept, in OCPP 2.1 and 1.6 alike.
        /// </summary>
        [Test]
        public async Task TheLimitsOfConnectionRequests_AreWrittenByThePrimaryAlone_AndKept()
        {

            var (node, store, model, primary, watcher, heir) = Peers();

            await using var _node = node;

            Assert.Multiple(() => {
                Assert.That(model.PeersValue("CloseConnectionsPerMinute"), Is.EqualTo("3"));
                Assert.That(model.PeersValue("TestConnectionsPerMinute"),  Is.EqualTo("5"));
            });

            var byTheWatcher  = model.WritePeers("CloseConnectionsPerMinute", "100", $"connection-{watcher}");
            var byTheHeir     = model.WritePeers("TestConnectionsPerMinute",  "100", $"connection-{heir}");
            var noNumber      = model.WritePeers("TestConnectionsPerMinute",  "many", $"connection-{primary}");
            var close         = model.WritePeers("CloseConnectionsPerMinute", "0",   $"connection-{primary}");
            var test16        = await model.ChangeAsync("MultiHoming.TestConnectionsPerMinute", "7", $"connection-{primary}");
            var test16ByHeir  = await model.ChangeAsync("MultiHoming.TestConnectionsPerMinute", "9", $"connection-{heir}");

            Assert.Multiple(() => {

                Assert.That(byTheWatcher.ReasonCode,  Is.EqualTo("SecurityError"));
                Assert.That(byTheHeir.ReasonCode,     Is.EqualTo("SecurityError"));
                Assert.That(noNumber.ReasonCode,      Is.Not.Null);
                Assert.That(close.ReasonCode,         Is.Null, close.AdditionalInfo);
                Assert.That(test16,                   Is.EqualTo(cloud.charging.open.protocols.OCPPv1_6.ConfigurationStatus.Accepted));
                Assert.That(test16ByHeir,             Is.EqualTo(cloud.charging.open.protocols.OCPPv1_6.ConfigurationStatus.Rejected));

                Assert.That(store.CloseConnectionsPerMinute,  Is.EqualTo(0));
                Assert.That(store.TestConnectionsPerMinute,   Is.EqualTo(7));
                Assert.That(model.Get("MultiHoming.TestConnectionsPerMinute")?.Value, Is.EqualTo("7"));

            });

            var again = new ConnectionStore(Path.Combine(directory, ConnectionStore.DefaultDirectoryName), Rules: OCPPConnecting.Rules);

            Assert.Multiple(() => {
                Assert.That(again.CloseConnectionsPerMinute,  Is.EqualTo(0));
                Assert.That(again.TestConnectionsPerMinute,   Is.EqualTo(7));
            });

        }

        #endregion

        #region TestConnectionsBeyondTheLimit_AreRateLimited_PerSender_ForAMinute()

        /// <summary>
        /// One TestConnection a minute: the second of the primary in that minute
        /// is refused with RateLimited without a test, the first of the heir is
        /// not - each sender is counted by itself -, and a minute later the
        /// primary asks again. Where none is taken, none is.
        /// </summary>
        [Test]
        public async Task TestConnectionsBeyondTheLimit_AreRateLimited_PerSender_ForAMinute()
        {

            var clock = Serving.TestClock.At(2026, 12, 5);

            var (node, store, _, primary, _, heir) = Peers(clock);

            await using var _node = node;

            var bridge     = new DeviceModelBridge(node, () => [], () => false, () => false);
            var primaryId  = store.PeerOf(primary)!.Id;
            var heirId     = store.PeerOf(heir)!.Id;

            Assert.That(store.TrySetConnectionRequestLimits(null, 1, out var error), Is.True, error);

            async Task<String?> Ask(String Sender)
            {

                var response = await bridge.TestConnection(new cloud.charging.open.protocols.OCPPv2_1.CSMS.TestConnectionRequest(
                                                               SourceRouting.To(NetworkingNode_Id.Parse("node01")),
                                                               1,
                                                               primaryId,
                                                               NetworkPath: NetworkPath.From(NetworkingNode_Id.Parse(Sender))
                                                           ),
                                                           null);

                return response.Status.ToString() == "Accepted" ? null : response.StatusInfo?.ReasonCode;

            }

            var first        = await Ask(primaryId);
            var second       = await Ask(primaryId);
            var ofTheHeir    = await Ask(heirId);

            clock.Advance(TimeSpan.FromSeconds(61));

            var aMinuteLater = await Ask(primaryId);

            Assert.That(store.TrySetConnectionRequestLimits(null, 0, out error), Is.True, error);
            clock.Advance(TimeSpan.FromSeconds(61));

            var noneTaken    = await Ask(heirId);

            Assert.Multiple(() => {
                Assert.That(first,         Is.Null);
                Assert.That(second,        Is.EqualTo("RateLimited"));
                Assert.That(ofTheHeir,     Is.Not.EqualTo("RateLimited"));
                Assert.That(aMinuteLater,  Is.Not.EqualTo("RateLimited"));
                Assert.That(noneTaken,     Is.EqualTo("RateLimited"));
            });

        }

        #endregion

        #region ANetworkProfileOfAnUnusedSlot_IsADisabledSuccessor_AndOfAUsedOneChangesIt()

        /// <summary>
        /// SetNetworkProfile of a configuration slot no peer is of writes the
        /// peer "slot-&lt;n&gt;": a successor of kind CSMS, connected to always once
        /// it is enabled, and not enabled. Sent again, it changes its endpoint.
        /// Only the primary sends one, and a profile whose security profile its
        /// URL is not of is refused.
        /// </summary>
        [Test]
        public async Task ANetworkProfileOfAnUnusedSlot_IsADisabledSuccessor_AndOfAUsedOneChangesIt()
        {

            var (node, store, model, primary, _, heir) = Peers();

            await using var _node = node;

            static NetworkConnectionProfile ProfileOf(String URL, SecurityProfiles SecurityProfile, String? Identity = null)

                => new (cloud.charging.open.protocols.OCPPv2_1.OCPPVersion.OCPP21,
                        TransportProtocols.JSON,
                        org.GraphDefined.Vanaheimr.Hermod.HTTP.URL.Parse(URL),
                        TimeSpan.FromSeconds(30),
                        SecurityProfile,
                        NetworkInterface.Wired0,
                        Identity: Identity);

            var byTheHeir    = await model.SetNetworkProfileAsync(2, ProfileOf("ws://127.0.0.1:1/ocpp", SecurityProfiles.SecurityProfile1), $"connection-{heir}");
            var notOfIt      = await model.SetNetworkProfileAsync(2, ProfileOf("ws://127.0.0.1:1/ocpp", SecurityProfiles.SecurityProfile2), $"connection-{primary}");

            Assert.Multiple(() => {
                Assert.That(byTheHeir.ReasonCode,  Is.EqualTo("SecurityError"));
                Assert.That(notOfIt.ReasonCode,    Is.EqualTo("InvalidValue"));
                Assert.That(store.Peers.Any(peer => peer.Id == "slot-2"), Is.False, "nothing is left of a refused profile");
            });

            var written      = await model.SetNetworkProfileAsync(2, ProfileOf("ws://127.0.0.1:1/ocpp", SecurityProfiles.SecurityProfile1, "node01"), $"connection-{primary}");
            var slot         = store.Peers.FirstOrDefault(peer => peer.Id == "slot-2");

            Assert.Multiple(() => {

                Assert.That(written.ReasonCode,            Is.Null, written.AdditionalInfo);
                Assert.That(slot,                          Is.Not.Null);
                Assert.That(slot!.Role,                    Is.EqualTo(PeerRole.Successor));
                Assert.That(slot.Kind,                     Is.EqualTo(PeerKind.CSMS));
                Assert.That(slot.Enabled,                  Is.False);
                Assert.That(store.IsPersistent(slot),      Is.True);
                Assert.That(model.PeerValue("slot-2", "Url"),       Is.EqualTo("ws://127.0.0.1:1/ocpp"));
                Assert.That(model.PeerValue("slot-2", "Identity"),  Is.EqualTo("node01"));

            });

            var changed      = await model.SetNetworkProfileAsync(2, ProfileOf("ws://127.0.0.1:2/ocpp", SecurityProfiles.SecurityProfile1), $"connection-{primary}");

            Assert.Multiple(() => {
                Assert.That(changed.ReasonCode,                     Is.Null, changed.AdditionalInfo);
                Assert.That(store.Peers.Count(peer => peer.Id.StartsWith("slot-")), Is.EqualTo(1));
                Assert.That(model.PeerValue("slot-2", "Url"),       Is.EqualTo("ws://127.0.0.1:2/ocpp"));
                Assert.That(store.Peers.First(peer => peer.Id == "slot-2").Enabled, Is.False, "nothing is activated");
            });

        }

        #endregion

        #region (private) SetVariablesAsync(Model, Store, DataConsistencyModel, Sender, Entries)

        private static async Task<IReadOnlyList<SetVariableResult>> SetVariablesAsync(OCPPPeerDeviceModel                   Model,
                                                                                      ConnectionStore                       Store,
                                                                                      DataConsistencyModel?                 DataConsistencyModel,
                                                                                      String?                               Sender,
                                                                                      params SetVariableData[]              Entries)
        {

            var request = new cloud.charging.open.protocols.OCPPv2_1.CSMS.SetVariablesRequest(
                              Destination:           SourceRouting.To(NetworkingNode_Id.Parse("node01")),
                              VariableData:          Entries,
                              DataConsistencyModel:  DataConsistencyModel,
                              NetworkPath:           Sender is not null
                                                         ? NetworkPath.From(NetworkingNode_Id.Parse(Sender))
                                                         : null
                          );

            IEnumerable<ComponentConfig> Lookup(String Name, EVSE? EVSE)
            {

                if (EVSE is not null)
                    return [];

                if (String.Equals(Name, nameof(OCPPPeersController), StringComparison.OrdinalIgnoreCase))
                    return [ new OCPPPeersController(Model) ];

                if (String.Equals(Name, nameof(OCPPPeerController), StringComparison.OrdinalIgnoreCase))
                    return [.. Model.PeerIds.Select(id => new OCPPPeerController(Model, id)) ];

                return [];

            }

            return await DeviceModel.SetVariablesAsync(request, Lookup, default, Model.NewInstance);

        }

        private static SetVariableData Entry(String   Peer,
                                             String   Variable,
                                             String   Value,
                                             String?  OldValue   = null)

            => new (Component:          new Component(nameof(OCPPPeerController), Peer),
                    Variable:           new Variable (Variable),
                    AttributeValue:     Value,
                    OldAttributeValue:  OldValue);

        #endregion


        #region ACID_CreatesAnEnabledPeerWithCredentialsInAnyOrder_AsOneChange()

        /// <summary>
        /// With ACID, a new peer is created enabled with its identity, password,
        /// version and security profile in one request, regardless of array
        /// order: persisted together, announced once, and kept across reload.
        /// </summary>
        [Test]
        public async Task ACID_CreatesAnEnabledPeerWithCredentialsInAnyOrder_AsOneChange()
        {

            var (node, store, model, primary, _, _) = Peers();

            await using var _node = node;

            var notifications = 0;
            store.OnConnectionsChanged += () => Interlocked.Increment(ref notifications);

            var results = await SetVariablesAsync(
                                    model,
                                    store,
                                    DataConsistencyModel.ACID,
                                    $"connection-{primary}",
                                    Entry("csms-new", "Enabled",           "true"),
                                    Entry("csms-new", "BasicAuthPassword", "super-secret-password-42"),
                                    Entry("csms-new", "Identity",          "cs-001"),
                                    Entry("csms-new", "SecurityProfile",   "2"),
                                    Entry("csms-new", "OCPPVersion",       "OCPP21"),
                                    Entry("csms-new", "Url",               "wss://new.example.com/ocpp/cs-001")
                                );

            await Task.Delay(50);

            var peer      = store.Peers.FirstOrDefault(p => p.Id == "csms-new");
            var endpoint  = peer is not null ? store.Connections.FirstOrDefault(c => c.Id == peer.EndpointIds[0]) : null;
            var auth      = endpoint?.AuthenticationId is String authId
                                ? store.Authentications.FirstOrDefault(a => a.Id == authId)
                                : null;

            Assert.Multiple(() => {

                Assert.That(results.Select(r => r.AttributeStatus), Is.All.EqualTo(SetVariableStatus.Accepted));
                Assert.That(notifications,                          Is.EqualTo(1), "committed as one change");

                Assert.That(peer,                                   Is.Not.Null);
                Assert.That(peer!.Enabled,                          Is.True);
                Assert.That(peer.Role,                              Is.EqualTo(PeerRole.Successor));
                Assert.That(model.PeerValue("csms-new", "Url"),     Is.EqualTo("wss://new.example.com/ocpp/cs-001"));
                Assert.That(model.PeerValue("csms-new", "Identity"), Is.EqualTo("cs-001"));
                Assert.That(auth,                                   Is.Not.Null);
                Assert.That(auth!.Login?.ToString(),                Is.EqualTo("cs-001"));
                Assert.That(auth.Password,                          Is.EqualTo("super-secret-password-42"));

            });

            var reloaded = new ConnectionStore(Path.Combine(directory, ConnectionStore.DefaultDirectoryName), Rules: OCPPConnecting.Rules);

            Assert.Multiple(() => {
                Assert.That(reloaded.Peers.Any(p => p.Id == "csms-new" && p.Enabled),                      Is.True);
                Assert.That(reloaded.Authentications.Any(a => a.Password == "super-secret-password-42"),   Is.True);
            });

        }

        #endregion

        #region ACID_RollsBackPeerAndCredentialsCompletelyWhenOneEntryFails()

        /// <summary>
        /// When one entry of an ACID peer creation fails (SecurityProfile 2 on
        /// a ws:// URL), the failing entry is Rejected, every sibling is
        /// Rolledback, no peer or authentication entry is left behind, and no
        /// OnConnectionsChanged notification is fired.
        /// </summary>
        [Test]
        public async Task ACID_RollsBackPeerAndCredentialsCompletelyWhenOneEntryFails()
        {

            var (node, store, model, primary, _, _) = Peers();

            await using var _node = node;

            var peersBefore   = store.Peers.Count;
            var authsBefore   = store.Authentications.Count;
            var notifications = 0;

            store.OnConnectionsChanged += () => Interlocked.Increment(ref notifications);

            var results = await SetVariablesAsync(
                                    model,
                                    store,
                                    DataConsistencyModel.ACID,
                                    $"connection-{primary}",
                                    Entry("csms-bad", "Url",               "ws://127.0.0.1:9000/ocpp"),
                                    Entry("csms-bad", "Identity",          "cs-001"),
                                    Entry("csms-bad", "BasicAuthPassword", "orphan-secret-123456"),
                                    Entry("csms-bad", "SecurityProfile",   "2"),
                                    Entry("csms-bad", "Enabled",           "true")
                                );

            await Task.Delay(50);

            Assert.Multiple(() => {

                Assert.That(results[0].AttributeStatus,                  Is.EqualTo(SetVariableStatus.Rolledback));
                Assert.That(results[1].AttributeStatus,                  Is.EqualTo(SetVariableStatus.Rolledback));
                Assert.That(results[2].AttributeStatus,                  Is.EqualTo(SetVariableStatus.Rolledback));
                Assert.That(results[3].AttributeStatus,                  Is.EqualTo(SetVariableStatus.Rejected));
                Assert.That(results[3].AttributeStatusInfo?.ReasonCode,  Is.EqualTo("InvalidValue"));
                Assert.That(results[4].AttributeStatus,                  Is.EqualTo(SetVariableStatus.Rolledback));

                Assert.That(store.Peers.Count,                           Is.EqualTo(peersBefore));
                Assert.That(store.Authentications.Count,                 Is.EqualTo(authsBefore), "no orphan credentials left behind");
                Assert.That(notifications,                               Is.EqualTo(0), "rolled back transaction announces nothing");

            });

            var reloaded = new ConnectionStore(Path.Combine(directory, ConnectionStore.DefaultDirectoryName), Rules: OCPPConnecting.Rules);

            Assert.Multiple(() => {
                Assert.That(reloaded.Peers.Any(p => p.Id == "csms-bad"),                                 Is.False);
                Assert.That(reloaded.Authentications.Any(a => a.Password == "orphan-secret-123456"),     Is.False);
            });

        }

        #endregion

        #region ACID_RotatesUrlAndCredentialsWithCAS_AndRedactsPassword()

        /// <summary>
        /// Rotating a disconnected peer's URL and password atomically with
        /// OldAttributeValue rejects a wrong password guess with ValueChanged
        /// without leaking the current password, rolls back the URL, and
        /// commits both together once the expected password matches.
        /// </summary>
        [Test]
        public async Task ACID_RotatesUrlAndCredentialsWithCAS_AndRedactsPassword()
        {

            var (node, store, model, primary, _, _) = Peers();

            await using var _node = node;

            var created = await SetVariablesAsync(
                                    model,
                                    store,
                                    DataConsistencyModel.ACID,
                                    $"connection-{primary}",
                                    Entry("csms-rot", "Url",               "wss://old.example.com/ocpp/cs-01"),
                                    Entry("csms-rot", "Identity",          "cs-01"),
                                    Entry("csms-rot", "BasicAuthPassword", "old-secret-password-1234")
                                );

            Assert.That(created.Select(r => r.AttributeStatus), Is.All.EqualTo(SetVariableStatus.Accepted));

            var wrongCas = await SetVariablesAsync(
                                     model,
                                     store,
                                     DataConsistencyModel.ACID,
                                     $"connection-{primary}",
                                     Entry("csms-rot", "Url",               "wss://new.example.com/ocpp/cs-01", OldValue: "wss://old.example.com/ocpp/cs-01"),
                                     Entry("csms-rot", "BasicAuthPassword", "new-secret-password-5678",         OldValue: "wrong-guess")
                                 );

            Assert.Multiple(() => {
                Assert.That(wrongCas[0].AttributeStatus,                      Is.EqualTo(SetVariableStatus.Rolledback));
                Assert.That(wrongCas[1].AttributeStatus,                      Is.EqualTo(SetVariableStatus.Rejected));
                Assert.That(wrongCas[1].AttributeStatusInfo?.ReasonCode,      Is.EqualTo("ValueChanged"));
                Assert.That(wrongCas[1].AttributeStatusInfo?.AdditionalInfo,  Does.Not.Contain("old-secret-password-1234"));
                Assert.That(model.PeerValue("csms-rot", "Url"),               Is.EqualTo("wss://old.example.com/ocpp/cs-01"));
            });

            var rightCas = await SetVariablesAsync(
                                     model,
                                     store,
                                     DataConsistencyModel.ACID,
                                     $"connection-{primary}",
                                     Entry("csms-rot", "Url",               "wss://new.example.com/ocpp/cs-01", OldValue: "wss://old.example.com/ocpp/cs-01"),
                                     Entry("csms-rot", "BasicAuthPassword", "new-secret-password-5678",         OldValue: "old-secret-password-1234")
                                 );

            var endpoint = store.Connections.First(c => c.Id == store.Peers.First(p => p.Id == "csms-rot").EndpointIds[0]);
            var auth     = store.Authentications.First(a => a.Id == endpoint.AuthenticationId);

            Assert.Multiple(() => {
                Assert.That(rightCas.Select(r => r.AttributeStatus),  Is.All.EqualTo(SetVariableStatus.Accepted));
                Assert.That(model.PeerValue("csms-rot", "Url"),       Is.EqualTo("wss://new.example.com/ocpp/cs-01"));
                Assert.That(auth.Password,                            Is.EqualTo("new-secret-password-5678"));
            });

        }

        #endregion

        #region ACID_PromotesNewPrimaryAndRemovesOldPrimaryInOneRequest()

        /// <summary>
        /// Dependency ordering inside ACID promotes the successor to Primary
        /// before removing the former primary, even when Remove comes first in
        /// the request; removing and editing the same peer in one ACID change
        /// is rejected.
        /// </summary>
        [Test]
        public async Task ACID_PromotesNewPrimaryAndRemovesOldPrimaryInOneRequest()
        {

            var (node, store, model, primary, _, heir) = Peers();

            await using var _node = node;

            var primaryId = store.PeerOf(primary)!.Id;
            var heirId    = store.PeerOf(heir)!.Id;

            var conflicting = await SetVariablesAsync(
                                        model,
                                        store,
                                        DataConsistencyModel.ACID,
                                        $"connection-{primary}",
                                        Entry(heirId, "Remove",  "true"),
                                        Entry(heirId, "Enabled", "false")
                                    );

            Assert.Multiple(() => {
                Assert.That(conflicting.Select(r => r.AttributeStatus),                  Is.All.EqualTo(SetVariableStatus.Rejected));
                Assert.That(conflicting.Select(r => r.AttributeStatusInfo?.ReasonCode),  Is.All.EqualTo("InvalidValue"));
                Assert.That(store.Peers.Any(p => p.Id == heirId),                        Is.True);
            });

            var handover = await SetVariablesAsync(
                                     model,
                                     store,
                                     DataConsistencyModel.ACID,
                                     $"connection-{primary}",
                                     Entry(primaryId, "Remove", "true"),
                                     Entry(heirId,    "Role",   "Primary")
                                 );

            Assert.Multiple(() => {
                Assert.That(handover.Select(r => r.AttributeStatus),             Is.All.EqualTo(SetVariableStatus.Accepted));
                Assert.That(store.Peers.Any(p => p.Id == primaryId),             Is.False);
                Assert.That(store.Peers.First(p => p.Id == heirId).Role,         Is.EqualTo(PeerRole.Primary));
            });

        }

        #endregion

        #region BASE_AppliesEachPeerAsItsOwnAtomicUnit()

        /// <summary>
        /// With BASE, each peer is its own atomic unit: one new peer with valid
        /// credentials is committed enabled while another peer with an invalid
        /// security profile is rolled back without affecting the first.
        /// </summary>
        [Test]
        public async Task BASE_AppliesEachPeerAsItsOwnAtomicUnit()
        {

            var (node, store, model, primary, _, _) = Peers();

            await using var _node = node;

            var results = await SetVariablesAsync(
                                    model,
                                    store,
                                    DataConsistencyModel.BASE,
                                    $"connection-{primary}",
                                    Entry("csms-good", "Enabled",           "true"),
                                    Entry("csms-good", "Url",               "wss://good.example.com/ocpp/cs-01"),
                                    Entry("csms-good", "BasicAuthPassword", "good-secret-password-999"),
                                    Entry("csms-bad",  "Url",               "ws://127.0.0.1:9001/ocpp"),
                                    Entry("csms-bad",  "SecurityProfile",   "3")
                                );

            Assert.Multiple(() => {

                Assert.That(results[0].AttributeStatus,                  Is.EqualTo(SetVariableStatus.Accepted));
                Assert.That(results[1].AttributeStatus,                  Is.EqualTo(SetVariableStatus.Accepted));
                Assert.That(results[2].AttributeStatus,                  Is.EqualTo(SetVariableStatus.Accepted));
                Assert.That(results[3].AttributeStatus,                  Is.EqualTo(SetVariableStatus.Rolledback));
                Assert.That(results[4].AttributeStatus,                  Is.EqualTo(SetVariableStatus.Rejected));
                Assert.That(results[4].AttributeStatusInfo?.ReasonCode,  Is.EqualTo("InvalidValue"));

                Assert.That(store.Peers.Any(p => p.Id == "csms-good" && p.Enabled), Is.True);
                Assert.That(store.Peers.Any(p => p.Id == "csms-bad"),               Is.False);

            });

        }

        #endregion

    }

}
