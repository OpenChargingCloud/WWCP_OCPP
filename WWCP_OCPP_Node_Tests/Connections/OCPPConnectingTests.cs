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

using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Configuration;
using cloud.charging.open.protocols.WWCP.Node.Connections;
using cloud.charging.open.protocols.WWCP.Node.TestKit;

using ConnectionType = cloud.charging.open.protocols.WWCP.Node.Connections.ConnectionType;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node.Tests.Connections
{

    /// <summary>
    /// What OCPP says of the connections that carry it, no longer the node
    /// (Node-Connections-Concept.md 3.3): it registers before it is sent to,
    /// sends the queue of the node of the connection's version once it is
    /// ready, tells security events to the CSMS, is in charge of the node of a
    /// version the primary does not speak by the oldest connection, names the
    /// primary "CSMS" or "CentralSystem", moves that name with the primary,
    /// names the far end on the wire and leaves whom it does not know over
    /// SSH to the networking node of the version.
    /// </summary>
    [TestFixture]
    public class OCPPConnectingTests
    {

        #region (class) ANode

        /// <summary>
        /// A bare node given OCPP's connecting, as every node of OCPP gives it
        /// itself, which counts what OCPP asks of it.
        /// </summary>
        private sealed class ANode : WWCPNode
        {

            public ARecordingConnecting  Recorder  { get; }

            public List<OCPPVersion>                          Flushed  => Recorder.Flushed;
            public List<(OCPPVersion Version, String Type)>   Queued   => Recorder.Queued;

            public ANode(String Directory)

                : base(AccountsPath:      Path.Combine(Directory, "accounts"),
                       ConfigFile:        new WWCPConfigFile(Path.Combine(Directory, WWCPConfigFile.DefaultFileName)),
                       CertificateKinds:  [],
                       LogToConsole:      false,
                       BridgeDebugLog:    false)

            {

                // Its OCPP nodes are never asked for here.
                Recorder   = new ARecordingConnecting(this);
                SetConnectingOf(ConnectionUse.OCPP, Recorder);

            }

            public void Keeps(ConnectionStore Store)
                => Connections = Store;

            public Task Ready(ConnectionEntry Connection)
                => ReadyToSend(Connection);

            public void Report(ConnectionEntry? Connection, String Type)
                => ReportSecurityEvent(Connection, Type, "what else");

            public NetworkingNode_Id[] AliasesOf(ConnectionEntry Connection)
                => CSMSNamesOf(Connection);

        }

        #endregion

        #region (class) ARecordingConnecting

        /// <summary>
        /// OCPP's connecting, whose OCPP nodes are never asked for here, which
        /// writes down whose queue it sends and whom it tells of a security event.
        /// </summary>
        private sealed class ARecordingConnecting(WWCPNode Node)

            : OCPPConnecting(Node, () => null, () => null!)

        {

            public List<OCPPVersion>                          Flushed  { get; } = [];
            public List<(OCPPVersion Version, String Type)>   Queued   { get; } = [];

            protected override Task FlushOfflineQueueOf(OCPPVersion Version)
            {
                lock (Flushed)
                    Flushed.Add(Version);
                return Task.CompletedTask;
            }

            protected override void QueueSecurityEvent(OCPPVersion Version, String Type, String TechInfo)
            {
                lock (Queued)
                    Queued.Add((Version, Type));
            }

        }

        #endregion

        #region Data

        private String directory = "";

        #endregion

        #region Setup / TearDown

        [SetUp]
        public void Setup()
        {
            directory = Path.Combine(Path.GetTempPath(), "ocpp-connecting-" + Guid.NewGuid().ToString("N")[..12]);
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

        #region (private) AStore() / Add(Store, Description, Type, ...) / PeerIdOf(...) / Of(...)

        private ConnectionStore AStore()

            => new (Path.Combine(directory, ConnectionStore.DefaultDirectoryName),
                    Rules: OCPPConnecting.Rules with {
                               Types = [ .. ConnectionRules.Every, ConnectionType.EMSP ]
                           });

        private static String Add(ConnectionStore  Store,
                                  String           Description,
                                  String           Type,
                                  String?          OCPPVersion   = null,
                                  String?          OCPIVersion   = null)
        {

            Assert.That(Store.TryAddConnection(I18NString.Create(Description), URL.Parse($"ws://127.0.0.1:{TestPorts.Free()}/node01"), Type, true, null, null,
                                               out var id, out var error,
                                               OCPPVersion:  OCPPVersion,
                                               OCPIVersion:  OCPIVersion),
                        Is.True, error);

            return id!;

        }

        private static String PeerIdOf(ConnectionStore Store, String ConnectionId)
            => Store.PeerOf(ConnectionId)!.Id;

        private static ConnectionEntry Of(ConnectionStore Store, String ConnectionId)
            => Store.Connections.Single(connection => connection.Id == ConnectionId);

        #endregion


        #region OCPP_RegistersFirst_AndSaysWhatGoesWithItsConnections()

        /// <summary>
        /// OCPP's connecting says of a connection of OCPP what the node no longer
        /// says of its own: not ready once connected, as it registers first;
        /// what goes with the primary is moved; the far end is named on the
        /// wire; whom a server over SSH does not know is left to the networking
        /// node of the version. A connection of OCPI is said of by the node's
        /// default, which says none of it.
        /// </summary>
        [Test]
        public async Task OCPP_RegistersFirst_AndSaysWhatGoesWithItsConnections()
        {

            await using var node   = new ANode(directory);
            var             store  = AStore();

            node.Keeps(store);

            var csms  = Of(store, Add(store, "The CSMS",        "CSMS"));
            var of16  = Of(store, Add(store, "The CSMS of 1.6", "CSMS", OCPPVersion: "1.6"));
            var emsp  = Of(store, Add(store, "The EMSP",        "EMSP", OCPIVersion: "2.2.1"));

            var ocpp  = node.ConnectingOf(csms);
            var ocpi  = node.ConnectingOf(emsp);

            Assert.Multiple(() => {

                Assert.That(ocpp,                                  Is.InstanceOf<OCPPConnecting>());
                Assert.That(ocpp.ReadyOnceConnected(csms),         Is.False, "OCPP sends before its back end accepted the node");
                Assert.That(ocpp.MovesWithThePrimary,              Is.True,  "the name of the CSMS stays where the primary was");
                Assert.That(ocpp.FarEndNameOf(csms),               Is.EqualTo(NetworkingNode_Id.CSMS),          "the overlay network of OCPP names nobody");
                Assert.That(ocpp.FarEndNameOf(of16),               Is.EqualTo(NetworkingNode_Id.CentralSystem));
                Assert.That(ocpp.LetsInWhomItDoesNotKnowOverSSH,   Is.True,  "a charging station coming over SSH is let go");

                Assert.That(ocpi.ReadyOnceConnected(emsp),         Is.True);
                Assert.That(ocpi.MovesWithThePrimary,              Is.False);
                Assert.That(ocpi.FarEndNameOf(emsp),               Is.Null,  "OCPI has no overlay network");
                Assert.That(ocpi.LetsInWhomItDoesNotKnowOverSSH,   Is.False);

            });

        }

        #endregion

        #region ReadyToSend_AndASecurityEvent_GoToTheNodeOfTheVersion()

        /// <summary>
        /// ReadyToSend over a connection of OCPP sends the queue of the node of
        /// its version, and a security event goes to the node of the
        /// connection's version, or to both where it is the node's own; over a
        /// connection of OCPI neither does anything.
        /// </summary>
        [Test]
        public async Task ReadyToSend_AndASecurityEvent_GoToTheNodeOfTheVersion()
        {

            await using var node   = new ANode(directory);
            var             store  = AStore();

            node.Keeps(store);

            var of16  = Of(store, Add(store, "The CSMS of 1.6", "CSMS", OCPPVersion: "1.6"));
            var emsp  = Of(store, Add(store, "The EMSP",        "EMSP", OCPIVersion: "2.2.1"));

            await node.Ready(of16);
            await node.Ready(emsp);

            node.Report(of16, "InvalidCsmsCertificate");
            node.Report(emsp, "InvalidCsmsCertificate");
            node.Report(null, "StartupOfTheDevice");

            Assert.Multiple(() => {
                Assert.That(node.Flushed,  Is.EqualTo(new[] { OCPPVersion.OCPP1_6 }));
                Assert.That(node.Queued,   Is.EqualTo(new[] {
                                                  (OCPPVersion.OCPP1_6, "InvalidCsmsCertificate"),
                                                  (OCPPVersion.OCPP2_1, "StartupOfTheDevice"),
                                                  (OCPPVersion.OCPP1_6, "StartupOfTheDevice")
                                              }));
            });

        }

        #endregion

        #region ThePrimary_IsWhomTheRoleSays_AndTheNodeOf16ItsOldest()

        /// <summary>
        /// Two back ends of OCPP 2.1: the older is the primary until the newer is
        /// made it - from then on the newer one's connection leads to the back
        /// end in charge, and is reached as the CSMS. A back end of OCPP 1.6 is
        /// in charge of the node of 1.6, which the primary does not speak, by
        /// being its oldest, and is reached as the CentralSystem.
        /// </summary>
        [Test]
        public async Task ThePrimary_IsWhomTheRoleSays_AndTheNodeOf16ItsOldest()
        {

            await using var node   = new ANode(directory);
            var             store  = AStore();

            node.Keeps(store);

            var older  = Add(store, "The older CSMS", "CSMS", OCPPVersion: "2.1");
            var newer  = Add(store, "The newer CSMS", "CSMS", OCPPVersion: "2.1");
            var of16   = Add(store, "The CSMS of 1.6", "CSMS", OCPPVersion: "1.6");

            ConnectionEntry Of(String Id) => store.Connections.Single(connection => connection.Id == Id);

            var before = (Older: node.IsPrimary(Of(older)), Newer: node.IsPrimary(Of(newer)), Of16: node.IsPrimary(Of(of16)));

            Assert.That(store.TryUpdatePeer(PeerIdOf(store, newer), null, null, "Primary", null, null, out var error), Is.True, error);

            Assert.Multiple(() => {

                Assert.That(before,                        Is.EqualTo((true, false, true)));

                Assert.That(node.IsPrimary(Of(older)),     Is.False, "the oldest is still in charge after the switch");
                Assert.That(node.IsPrimary(Of(newer)),     Is.True);
                Assert.That(node.IsPrimary(Of(of16)),      Is.True,  "the node of 1.6 lost its CSMS");

                Assert.That(node.AliasesOf(Of(newer)),     Is.EqualTo(new[] { NetworkingNode_Id.CSMS }));
                Assert.That(node.AliasesOf(Of(older)),     Is.Empty);
                Assert.That(node.AliasesOf(Of(of16)),      Is.EqualTo(new[] { NetworkingNode_Id.CentralSystem }));

            });

        }

        #endregion

        #region APrimaryOfOCPI_IsNoCSMS()

        /// <summary>
        /// A peer of OCPI made the primary leads to the primary of OCPI, and is
        /// reached by no name of OCPP's, OCPP's connecting given or not; nor is
        /// it in charge of anything by being the oldest.
        /// </summary>
        [Test]
        public async Task APrimaryOfOCPI_IsNoCSMS()
        {

            await using var node   = new ANode(directory);
            var             store  = AStore();

            node.Keeps(store);

            var emsp1  = Add(store, "The EMSP",       "EMSP", OCPIVersion: "2.2.1");
            var emsp2  = Add(store, "The other EMSP", "EMSP", OCPIVersion: "2.2.1");

            var before = node.IsPrimary(Of(store, emsp1));

            Assert.That(store.TryUpdatePeer(PeerIdOf(store, emsp2), null, null, "Primary", null, null, out var error), Is.True, error);

            Assert.Multiple(() => {
                Assert.That(before,                                Is.False, "the oldest of OCPI is in charge");
                Assert.That(node.IsPrimary(Of(store, emsp2)),      Is.True);
                Assert.That(node.AliasesOf(Of(store, emsp2)),      Is.Empty);
            });

        }

        #endregion

    }

}
