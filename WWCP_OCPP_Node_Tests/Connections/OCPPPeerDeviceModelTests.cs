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

using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Configuration;
using cloud.charging.open.protocols.WWCP.Node.Connections;
using cloud.charging.open.protocols.WWCP.Node.TestKit;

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

            public ANode(String Directory)

                : base(AccountsPath:      Path.Combine(Directory, "accounts"),
                       ConfigFile:        new WWCPConfigFile(Path.Combine(Directory, WWCPConfigFile.DefaultFileName)),
                       CertificateKinds:  [],
                       LogToConsole:      false,
                       BridgeDebugLog:    false)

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

    }

}
