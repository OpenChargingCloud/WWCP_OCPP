/*
 * Copyright (c) 2014-2027 GraphDefined GmbH <achim.friedland@graphdefined.com>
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
using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Configuration;
using cloud.charging.open.protocols.WWCP.Node.Connections;
using cloud.charging.open.protocols.WWCP.Node.TestKit;
using cloud.charging.open.protocols.WWCP.WebSockets;

using cloud.charging.open.protocols.OCPPv2_1;
using OCPP16 = cloud.charging.open.protocols.OCPPv1_6;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node.Tests.Connections
{

    /// <summary>
    /// Tests for MessageEncodingController (OCPP 2.1), MessageEncoding.* configuration
    /// keys (OCPP 1.6), global EnabledEncodings enforcement in OCPPConnecting, and
    /// SetNetworkProfile customData ("cloud.charging.open.encoding").
    /// </summary>
    [TestFixture]
    public class MessageEncodingDeviceModelTests
    {

        #region (class) ANode

        private sealed class ANode : WWCPNode
        {

            public OCPPConnecting OCPP { get; }

            public ANode(String Directory)

                : base(AccountsPath:      Path.Combine(Directory, "accounts"),
                       ConfigFile:        new WWCPConfigFile(Path.Combine(Directory, WWCPConfigFile.DefaultFileName)),
                       CertificateKinds:  [],
                       LogToConsole:      false,
                       BridgeDebugLog:    false)

            {
                OCPP = new OCPPConnecting(this, () => null, () => null!);
                SetConnectingOf(ConnectionUse.OCPP, OCPP);
            }

            public void Keeps(ConnectionStore Store)
                => Connections = Store;

        }

        #endregion

        #region Data / Setup / TearDown

        private String directory = "";

        [SetUp]
        public void Setup()
        {
            directory = Path.Combine(Path.GetTempPath(), "ocpp-encoding-model-" + Guid.NewGuid().ToString("N")[..12]);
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

        #region Helpers

        private (ANode Node, ConnectionStore Store, String ConnectionId) CreateNodeWithConnection(String OCPPVersion = "2.1",
                                                                                                  String Encoding    = "json")
        {

            var node  = new ANode(directory);
            var store = new ConnectionStore(Path.Combine(directory, ConnectionStore.DefaultDirectoryName), Rules: OCPPConnecting.Rules);

            Assert.That(store.TryAddConnection(I18NString.Create("Primary CSMS"),
                                               URL.Parse($"ws://127.0.0.1:{TestPorts.Free()}/cs001"),
                                               "CSMS",
                                               true,
                                               null,
                                               null,
                                               out var id,
                                               out var error,
                                               OCPPVersion: OCPPVersion,
                                               Encoding:    Encoding),
                        Is.True,
                        error);

            node.Keeps(store);

            return (node, store, id!);

        }

        private static async Task<IReadOnlyList<SetVariableResult>> SetVariablesAsync(MessageEncodingDeviceModel  Model,
                                                                                      DataConsistencyModel        Consistency,
                                                                                      params SetVariableData[]    Entries)
        {

            var request = new OCPPv2_1.CSMS.SetVariablesRequest(
                              Destination:           SourceRouting.To(NetworkingNode_Id.Parse("cs001")),
                              VariableData:          Entries,
                              DataConsistencyModel:  Consistency
                          );

            IEnumerable<ComponentConfig> Lookup(String Name, EVSE? EVSE)
            {

                if (EVSE is not null || !String.Equals(Name, nameof(MessageEncodingController), StringComparison.OrdinalIgnoreCase))
                    return [];

                return [
                    new MessageEncodingController(Model),
                    .. Model.Connections.Select(id => new MessageEncodingController(Model, id))
                ];

            }

            return await DeviceModel.SetVariablesAsync(request, Lookup, CancellationToken.None);

        }

        private static SetVariableData NodeEntry(String Variable, String Value, String? OldValue = null, String? VariableInstance = null)

            => new (Component:          new Component(nameof(MessageEncodingController)),
                    Variable:           new Variable (Variable, VariableInstance),
                    AttributeValue:     Value,
                    OldAttributeValue:  OldValue);

        private static SetVariableData ConnectionEntryData(String ConnectionId, String Variable, String Value, String? OldValue = null)

            => new (Component:          new Component(nameof(MessageEncodingController), ConnectionId),
                    Variable:           new Variable (Variable),
                    AttributeValue:     Value,
                    OldAttributeValue:  OldValue);

        #endregion


        #region JSONOnlyNode_IsStrictlyEncodingAgnostic_AndEmitsNoCBORVariables()

        /// <summary>
        /// A JSON-only node exposes MessageEncodingController without any CBOR-specific
        /// variable instances and rejects attempts to enable or select CBOR.
        /// </summary>
        [Test]
        public async Task JSONOnlyNode_IsStrictlyEncodingAgnostic_AndEmitsNoCBORVariables()
        {

            var (node, _, connectionId) = CreateNodeWithConnection(OCPPVersion: "1.6", Encoding: "json");
            await using var _node = node;

            var model = new MessageEncodingDeviceModel(node,
                                                       SupportedEncodings:    [ "JSON" ],
                                                       SupportedSubprotocols: [ "ocpp1.6" ]);

            var nodeController = new MessageEncodingController(model);
            var connController = new MessageEncodingController(model, connectionId);

            Assert.Multiple(() => {

                Assert.That(model.NodeValue("SupportedEncodings"),       Is.EqualTo("JSON"));
                Assert.That(model.NodeValue("EnabledEncodings"),         Is.EqualTo("JSON"));
                Assert.That(model.NodeValue("SupportedSubprotocols"),    Is.EqualTo("ocpp1.6"));
                Assert.That(model.NodeValue("Profiles",      "JSON"),    Is.EqualTo(MessageEncodingDeviceModel.DefaultJSONProfiles));
                Assert.That(model.NodeValue("Profiles",      "CBOR"),    Is.Null);
                Assert.That(model.NodeValue("SupportedTags", "CBOR"),    Is.Null);

                // Node-wide component has Profiles[JSON], but no CBOR variable instances at all.
                Assert.That(nodeController.VariableConfigs.Any(v => v.Name == "Profiles"      && v.Instance == "JSON"), Is.True);
                Assert.That(nodeController.VariableConfigs.Any(v => v.Instance == "CBOR"),                              Is.False);

                // Connection Encoding OptionList only offers JSON and Auto.
                var encodingVar = connController.VariableConfigs.Single(v => v.Name == "Encoding");
                Assert.That(encodingVar.Characteristics?.ValuesList, Is.EquivalentTo(new[] { "JSON", "Auto" }));

                // OCPP 1.6 mirror reports ocpp1.6 and exposes no CBOR keys.
                Assert.That(model.Get(MessageEncodingDeviceModel.SupportedSubprotocolsKey16)?.Value, Is.EqualTo("ocpp1.6"));
                Assert.That(model.Get("MessageEncoding.Profiles.CBOR"),                              Is.Null);
                Assert.That(model.Get("MessageEncoding.SupportedTags.CBOR"),                         Is.Null);

            });

            var results = await SetVariablesAsync(model,
                                                  DataConsistencyModel.IndependentRequests,
                                                  NodeEntry          ("EnabledEncodings", "CBOR"),
                                                  ConnectionEntryData(connectionId, "Encoding", "CBOR"));

            Assert.Multiple(() => {
                Assert.That(results[0].AttributeStatus,            Is.EqualTo(SetVariableStatus.Rejected));
                Assert.That(results[0].AttributeStatusInfo?.ReasonCode, Is.EqualTo("InvalidValue"));
                Assert.That(results[1].AttributeStatus,            Is.EqualTo(SetVariableStatus.Rejected));
                Assert.That(results[1].AttributeStatusInfo?.ReasonCode, Is.EqualTo("InvalidValue"));
            });

        }

        #endregion

        #region DefaultNode_ExposesJSONAndCBORCapabilities_AndPerConnectionPolicies()

        /// <summary>
        /// A standard WWCP_OCPP node advertises both JSON and CBOR, exposes CBOR profiles
        /// and tags under variable instance "CBOR", and allows each connection to choose
        /// its own encoding independently.
        /// </summary>
        [Test]
        public async Task DefaultNode_ExposesJSONAndCBORCapabilities_AndPerConnectionPolicies()
        {

            var (node, store, conn1) = CreateNodeWithConnection(OCPPVersion: "2.1", Encoding: "json");
            await using var _node = node;

            Assert.That(store.TryAddConnection(I18NString.Create("Backup CSMS"),
                                               URL.Parse($"ws://127.0.0.1:{TestPorts.Free()}/cs001"),
                                               "CSMSBackup",
                                               true,
                                               null,
                                               null,
                                               out var conn2,
                                               out var error,
                                               OCPPVersion: "2.1",
                                               Encoding:    "auto"),
                        Is.True,
                        error);

            var model          = new MessageEncodingDeviceModel(node);
            var nodeController = new MessageEncodingController(model);

            Assert.Multiple(() => {
                Assert.That(model.NodeValue("SupportedEncodings"),    Is.EqualTo("JSON,CBOR"));
                Assert.That(model.NodeValue("EnabledEncodings"),      Is.EqualTo("JSON,CBOR"));
                Assert.That(model.NodeValue("SupportedSubprotocols"), Is.EqualTo("ocpp2.1cbor,ocpp2.1,ocpp2.0.1,ocpp1.6cbor,ocpp1.6"));
                Assert.That(model.NodeValue("Profiles",      "CBOR"), Is.EqualTo("Deterministic,mCBOR/1.0,KeyDict/1.0"));
                Assert.That(model.NodeValue("SupportedTags", "CBOR"), Is.EqualTo("1,4,18,98,44252"));
                Assert.That(nodeController.VariableConfigs.Any(v => v.Name == "Profiles"      && v.Instance == "CBOR"), Is.True);
                Assert.That(nodeController.VariableConfigs.Any(v => v.Name == "SupportedTags" && v.Instance == "CBOR"), Is.True);
                Assert.That(model.ConnectionValue(conn1,  "Encoding"), Is.EqualTo("JSON"));
                Assert.That(model.ConnectionValue(conn2!, "Encoding"), Is.EqualTo("Auto"));
            });

            // Change conn1 to CBOR and conn2 to JSON independently.
            var results = await SetVariablesAsync(model,
                                                  DataConsistencyModel.IndependentRequests,
                                                  ConnectionEntryData(conn1,  "Encoding", "CBOR"),
                                                  ConnectionEntryData(conn2!, "Encoding", "JSON"));

            Assert.Multiple(() => {
                Assert.That(results[0].AttributeStatus, Is.EqualTo(SetVariableStatus.Accepted));
                Assert.That(results[1].AttributeStatus, Is.EqualTo(SetVariableStatus.Accepted));
                Assert.That(model.ConnectionValue(conn1,  "Encoding"), Is.EqualTo("CBOR"));
                Assert.That(model.ConnectionValue(conn2!, "Encoding"), Is.EqualTo("JSON"));
                Assert.That(store.Connections.Single(c => c.Id == conn1). Encoding, Is.EqualTo(MessageEncodings.CBOR));
                Assert.That(store.Connections.Single(c => c.Id == conn2!).Encoding, Is.EqualTo(MessageEncodings.JSON));
            });

        }

        #endregion

        #region EnabledEncodings_EnforcesFailClosedInOCPPConnecting()

        /// <summary>
        /// Disabling CBOR in MessageEncodingController.EnabledEncodings causes Auto
        /// connections to offer JSON only, while CBOR-pinned connections offer nothing
        /// (fail-closed, never silently downgrading to JSON).
        /// </summary>
        [Test]
        public async Task EnabledEncodings_EnforcesFailClosedInOCPPConnecting()
        {

            var (node, store, connCbor) = CreateNodeWithConnection(OCPPVersion: "2.1", Encoding: "cbor");
            await using var _node = node;

            Assert.That(store.TryAddConnection(I18NString.Create("Auto CSMS"),
                                               URL.Parse($"ws://127.0.0.1:{TestPorts.Free()}/cs001"),
                                               "CSMSBackup",
                                               true,
                                               null,
                                               null,
                                               out var connAuto,
                                               out var error,
                                               OCPPVersion: "2.1",
                                               Encoding:    "auto"),
                        Is.True,
                        error);

            var bridge = new DeviceModelBridge(node, () => [], () => true, () => false);

            var cborEntry = store.Connections.Single(c => c.Id == connCbor);
            var autoEntry = store.Connections.Single(c => c.Id == connAuto!);

            Assert.That(node.OCPP.SubProtocolsOf(cborEntry), Is.EqualTo(new[] { "ocpp2.1cbor" }));
            Assert.That(node.OCPP.SubProtocolsOf(autoEntry), Is.EqualTo(new[] { "ocpp2.1cbor", "ocpp2.1", "ocpp2.0.1" }));

            // Disable CBOR globally via SetVariables.
            var results = await SetVariablesAsync(bridge.MessageEncoding,
                                                  DataConsistencyModel.ACID,
                                                  NodeEntry("EnabledEncodings", "JSON"));

            Assert.That(results[0].AttributeStatus, Is.EqualTo(SetVariableStatus.Accepted));
            Assert.That(bridge.MessageEncoding.EnabledEncodings, Is.EqualTo(new[] { "JSON" }));

            // Auto falls back to JSON; CBOR-only fails closed with an empty offer.
            Assert.That(node.OCPP.SubProtocolsOf(autoEntry), Is.EqualTo(new[] { "ocpp2.1", "ocpp2.0.1" }));
            Assert.That(node.OCPP.SubProtocolsOf(cborEntry), Is.Empty);

        }

        #endregion

        #region ACID_RejectsAllEntriesWhenOneFails_AndChecksOldAttributeValue()

        [Test]
        public async Task ACID_RejectsAllEntriesWhenOneFails_AndChecksOldAttributeValue()
        {

            var (node, _, connId) = CreateNodeWithConnection(OCPPVersion: "2.1", Encoding: "json");
            await using var _node = node;

            var model = new MessageEncodingDeviceModel(node);

            var acidResults = await SetVariablesAsync(model,
                                                      DataConsistencyModel.ACID,
                                                      NodeEntry          ("EnabledEncodings", "JSON"),
                                                      ConnectionEntryData(connId, "Encoding", "Protobuf"));

            Assert.Multiple(() => {
                Assert.That(acidResults[0].AttributeStatus,                 Is.EqualTo(SetVariableStatus.Rejected));
                Assert.That(acidResults[0].AttributeStatusInfo?.ReasonCode, Is.EqualTo("NotExecuted"));
                Assert.That(acidResults[1].AttributeStatus,                 Is.EqualTo(SetVariableStatus.Rejected));
                Assert.That(acidResults[1].AttributeStatusInfo?.ReasonCode, Is.EqualTo("InvalidValue"));
                Assert.That(model.NodeValue("EnabledEncodings"),            Is.EqualTo("JSON,CBOR"));
            });

            var staleResults = await SetVariablesAsync(model,
                                                       DataConsistencyModel.IndependentRequests,
                                                       ConnectionEntryData(connId, "Encoding", "CBOR", OldValue: "Auto"));

            Assert.Multiple(() => {
                Assert.That(staleResults[0].AttributeStatus,                 Is.EqualTo(SetVariableStatus.Rejected));
                Assert.That(staleResults[0].AttributeStatusInfo?.ReasonCode, Is.EqualTo("ValueChanged"));
                Assert.That(model.ConnectionValue(connId, "Encoding"),       Is.EqualTo("JSON"));
            });

        }

        #endregion

        #region OCPP16ConfigurationKeys_ReadAndWriteEncodingSettings()

        [Test]
        public async Task OCPP16ConfigurationKeys_ReadAndWriteEncodingSettings()
        {

            var (node, store, connId) = CreateNodeWithConnection(OCPPVersion: "1.6", Encoding: "json");
            await using var _node = node;

            var model = new MessageEncodingDeviceModel(node);

            Assert.Multiple(() => {
                Assert.That(model.Get(MessageEncodingDeviceModel.SupportedEncodingsKey16)?.Value,    Is.EqualTo("JSON,CBOR"));
                Assert.That(model.Get(MessageEncodingDeviceModel.SupportedSubprotocolsKey16)?.Value, Is.EqualTo("ocpp1.6cbor,ocpp1.6"));
                Assert.That(model.Get(MessageEncodingDeviceModel.EncodingKey16)?.Value,              Is.EqualTo("JSON"));
                Assert.That(model.Get("MessageEncoding.Profiles.CBOR")?.Value,                       Is.EqualTo("Deterministic,mCBOR/1.0,KeyDict/1.0"));
                Assert.That(model.Get("MessageEncoding.SupportedTags.CBOR")?.Value,                  Is.EqualTo("1,4,18,98,44252"));
            });

            Assert.That(await model.ChangeAsync(MessageEncodingDeviceModel.EncodingKey16,           "CBOR", null), Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
            Assert.That(await model.ChangeAsync(MessageEncodingDeviceModel.EnabledEncodingsKey16,   "JSON", null), Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
            Assert.That(await model.ChangeAsync(MessageEncodingDeviceModel.SupportedEncodingsKey16, "JSON", null), Is.EqualTo(OCPP16.ConfigurationStatus.Rejected));
            Assert.That(await model.ChangeAsync(MessageEncodingDeviceModel.EncodingKey16,           "XML",  null), Is.EqualTo(OCPP16.ConfigurationStatus.Rejected));

            Assert.That(store.Connections.Single(c => c.Id == connId).Encoding,      Is.EqualTo(MessageEncodings.CBOR));
            Assert.That(model.Get(MessageEncodingDeviceModel.EnabledEncodingsKey16)?.Value, Is.EqualTo("JSON"));

        }

        #endregion

        #region SetNetworkProfile_CustomDataConfiguresSlotEncoding()

        /// <summary>
        /// SetNetworkProfile carrying customData with vendorId "cloud.charging.open.encoding"
        /// configures the new slot's wire encoding atomically, and rejects invalid values
        /// without leaving a half-written peer behind.
        /// </summary>
        [Test]
        public async Task SetNetworkProfile_CustomDataConfiguresSlotEncoding()
        {

            var (node, store, _) = CreateNodeWithConnection(OCPPVersion: "2.1", Encoding: "json");
            await using var _node = node;

            var peers = new OCPPPeerDeviceModel(node);

            var validProfile = new NetworkConnectionProfile(
                                   Version:            OCPPv2_1.OCPPVersion.OCPP21,
                                   Transport:          TransportProtocols.JSON,
                                   CentralServiceURL:  URL.Parse($"wss://127.0.0.1:{TestPorts.Free()}/cs001"),
                                   MessageTimeout:     TimeSpan.FromSeconds(30),
                                   SecurityProfile:    SecurityProfiles.SecurityProfile3,
                                   NetworkInterface:   NetworkInterface.Wired0,
                                   CustomData:         CustomData.Parse(JObject.Parse("""{ "vendorId": "cloud.charging.open.encoding", "encoding": "CBOR" }"""))
                               );

            var (reason, info) = await peers.SetNetworkProfileAsync(2, validProfile, null);

            Assert.That(reason, Is.Null, info);

            var slotPeer     = store.Peers.Single(p => p.Id == "slot-2");
            var slotEndpoint = store.Connections.Single(c => c.Id == slotPeer.EndpointIds[0]);

            Assert.That(slotEndpoint.Encoding, Is.EqualTo(MessageEncodings.CBOR));

            var invalidProfile = new NetworkConnectionProfile(
                                     Version:            OCPPv2_1.OCPPVersion.OCPP21,
                                     Transport:          TransportProtocols.JSON,
                                     CentralServiceURL:  URL.Parse($"wss://127.0.0.1:{TestPorts.Free()}/cs001"),
                                     MessageTimeout:     TimeSpan.FromSeconds(30),
                                     SecurityProfile:    SecurityProfiles.SecurityProfile3,
                                     NetworkInterface:   NetworkInterface.Wired0,
                                     CustomData:         CustomData.Parse(JObject.Parse("""{ "vendorId": "cloud.charging.open.encoding", "encoding": "YAML" }"""))
                                 );

            var (badReason, _) = await peers.SetNetworkProfileAsync(3, invalidProfile, null);

            Assert.That(badReason, Is.EqualTo("InvalidValue"));
            Assert.That(store.Peers.Any(p => p.Id == "slot-3"), Is.False);

        }

        #endregion

    }

}
