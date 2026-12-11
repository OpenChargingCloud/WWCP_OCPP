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

using Newtonsoft.Json.Linq;

using NUnit.Framework;

using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.SecureShell;

using cloud.charging.open.protocols.OCPP.Node;

using OCPP16 = cloud.charging.open.protocols.OCPPv1_6;
using OCPP21 = cloud.charging.open.protocols.OCPPv2_1;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node.TestKit
{

    /// <summary>
    /// SSHFP in the OCPP Device Model (white paper "SSH Host Key Fingerprints
    /// in the DNS", sections 8 and 9): the variables SSHFP, SSHFPUpdates and
    /// SSHFPHostKeyPins of a time server, a name server and an SSH peer as a
    /// CSMS reads and sets them, kept by a change of anything else, a server
    /// over SSH held to nothing but the SSHFP records of its name, the keys of
    /// OCPP 1.6, and the security events of replaced host keys.
    /// </summary>
    /// <remarks>
    /// The node has a time server over SSH held to a host key adopted from
    /// SSHFP records, a name server over SSH by its name with one, and an SSH
    /// peer with one. It is built and never started: nothing is looked up.
    /// </remarks>
    public abstract class SSHFPDeviceModelTests : ABridgeTests
    {

        #region Data

        private static readonly String  PinA  = "SHA256:" + new String('A', 43);
        private static readonly String  PinB  = "SHA256:" + new String('B', 43);
        private static readonly String  PinC  = "SHA256:" + new String('C', 43);

        private const String NTPClient   = "NTPClientController";
        private const String DNSServer   = "DNSServerController";
        private const String SSHPeer     = "SSHPeerController";

        private String          directory  = "";
        private IBridgedNode?   station;

        #endregion

        #region SetUp / TearDown

        [SetUp]
        public void ANodeWithHostKeysAdoptedFromSSHFP()
        {

            directory  = TestNodes.TemporaryDirectory("sshfp-device-model");

            var configuration = TestNodes.Offline;

            configuration["nts"] = JObject.Parse($$"""
                                       { "groups": { "local": { "enabled": false, "servers": [
                                           { "id": "t1", "hostname": "time.example",  "ssh": { "sshfp": "any", "sshfpUpdates": "followAndReport", "sshfpHostKeyPins": [ "{{PinA}}" ] } },
                                           { "id": "t2", "hostname": "time2.example" },
                                           { "id": "t3", "hostname": "time3.example.invalid" } ] } } }
                                       """);

            configuration["dns"] = JObject.Parse($$"""
                                       { "servers": [ { "id": "udp", "address": "192.0.2.53", "transport": "UDP" },
                                                      { "id": "ns",  "address": "ns.example", "transport": "SSH", "ssh": { "sshfp": "resolver", "sshfpHostKeyPins": [ "{{PinA}}" ] } } ] }
                                       """);

            configuration["ssh"] = JObject.Parse($$"""
                                       { "peers": [ { "id": "lc", "address": "lc.example", "sshfpUpdates": "keep", "sshfpHostKeyPins": [ "{{PinB}}" ] } ] }
                                       """);

            station    = Nodes.New(directory, configuration);

        }

        [TearDown]
        public async Task TakeItAwayAgain()
        {

            if (station is not null)
                await station.DisposeAsync();

            station = null;

            TestNodes.Remove(directory);

        }

        #endregion


        #region TheVariablesAreReadAsTheNodeSaysThem()

        /// <summary>
        /// The three variables of each kind of client, the defaults DNSSEC and
        /// Follow where its entry says nothing, and no adopted pins.
        /// </summary>
        [Test]
        public void TheVariablesAreReadAsTheNodeSaysThem()
        {

            Assert.Multiple(() => {

                Assert.That(Time("t1", "SSHFP"),               Is.EqualTo("Any"));
                Assert.That(Time("t1", "SSHFPUpdates"),        Is.EqualTo("FollowAndReport"));
                Assert.That(Time("t1", "SSHFPHostKeyPins"),    Is.EqualTo(PinA));
                Assert.That(Time("t1", "Mode"),                Is.EqualTo("NTSSSH"));
                Assert.That(Time("t2", "SSHFP"),               Is.EqualTo("DNSSEC"));
                Assert.That(Time("t2", "SSHFPUpdates"),        Is.EqualTo("Follow"));
                Assert.That(Time("t2", "SSHFPHostKeyPins"),    Is.EqualTo(""));

                Assert.That(Name("ns",  "SSHFP"),              Is.EqualTo("Resolver"));
                Assert.That(Name("ns",  "SSHFPUpdates"),       Is.EqualTo("Follow"));
                Assert.That(Name("ns",  "SSHFPHostKeyPins"),   Is.EqualTo(PinA));
                Assert.That(Name("udp", "SSHFP"),              Is.EqualTo("DNSSEC"));

                Assert.That(Peer("lc",  "SSHFP"),              Is.EqualTo("DNSSEC"));
                Assert.That(Peer("lc",  "SSHFPUpdates"),       Is.EqualTo("Keep"));
                Assert.That(Peer("lc",  "SSHFPHostKeyPins"),   Is.EqualTo(PinB));

            });

        }

        #endregion

        #region AChangeOfAnythingElseKeepsThem()

        /// <summary>
        /// The Device Model writes a server's or a peer's entry anew at every
        /// change: what it says of SSHFP, and the host keys adopted, stay.
        /// </summary>
        [Test]
        public async Task AChangeOfAnythingElseKeepsThem()
        {

            var time  = await Set(null, (NTPClient, "t1", "SSHPort",      "2222"));
            var name  = await Set(null, (DNSServer, "ns", "QueryTimeout", "3"));
            var peer  = await Set(null, (SSHPeer,   "lc", "Port",         "2222"));

            var t1    = Servers("local").Single(server => server.Value<String>("id") == "t1")["ssh"];
            var ns    = (OnDisk()["dns"]?["servers"] as JArray)?.OfType<JObject>().Single(server => server.Value<String>("id") == "ns")["ssh"];
            var lc    = (OnDisk()["ssh"]?["peers"] as JArray)?.OfType<JObject>().Single();

            Assert.Multiple(() => {

                Assert.That(StatusesOf([ .. time, .. name, .. peer ]),   Is.All.EqualTo(OCPP21.SetVariableStatus.Accepted), Said([ .. time, .. name, .. peer ]));

                Assert.That(t1?["sshfp"]?.Value<String>(),               Is.EqualTo("any"));
                Assert.That(t1?["sshfpUpdates"]?.Value<String>(),        Is.EqualTo("followAndReport"));
                Assert.That(t1?["sshfpHostKeyPins"],                     Is.EqualTo(new JArray(PinA)).Using<JToken>(JToken.DeepEquals));
                Assert.That(Time("t1", "SSHPort"),                       Is.EqualTo("2222"));

                Assert.That(ns?["sshfp"]?.Value<String>(),               Is.EqualTo("resolver"));
                Assert.That(ns?["sshfpHostKeyPins"],                     Is.EqualTo(new JArray(PinA)).Using<JToken>(JToken.DeepEquals));

                Assert.That(lc?["sshfpUpdates"]?.Value<String>(),        Is.EqualTo("keep"));
                Assert.That(lc?["sshfpHostKeyPins"],                     Is.EqualTo(new JArray(PinB)).Using<JToken>(JToken.DeepEquals));
                Assert.That(Peer("lc", "Port"),                          Is.EqualTo("2222"));

            });

        }

        #endregion

        #region TheLevelAndTheUpdatesAreSet()

        /// <summary>
        /// A level and an update mode in any case, written as the node writes
        /// them and left out for the default; a value that is none is refused.
        /// </summary>
        [Test]
        public async Task TheLevelAndTheUpdatesAreSet()
        {

            var taken    = await Set(OCPP21.DataConsistencyModel.ACID,
                                     (NTPClient, "t1", "SSHFP",        "dnssec"),
                                     (NTPClient, "t1", "SSHFPUpdates", "Follow"),
                                     (DNSServer, "ns", "SSHFP",        "Any"),
                                     (SSHPeer,   "lc", "SSHFP",        "Resolver"),
                                     (SSHPeer,   "lc", "SSHFPUpdates", "FollowAndReport"));

            var notOne   = await Set(null, (DNSServer, "ns", "SSHFP",        "sometimes"));
            var notOne2  = await Set(null, (SSHPeer,   "lc", "SSHFPUpdates", "never"));

            var t1       = Servers("local").Single(server => server.Value<String>("id") == "t1")["ssh"];
            var lc       = (OnDisk()["ssh"]?["peers"] as JArray)?.OfType<JObject>().Single();

            Assert.Multiple(() => {

                Assert.That(StatusesOf(taken),                           Is.All.EqualTo(OCPP21.SetVariableStatus.Accepted), Said(taken));
                Assert.That(Time("t1", "SSHFP"),                         Is.EqualTo("DNSSEC"));
                Assert.That(Time("t1", "SSHFPUpdates"),                  Is.EqualTo("Follow"));
                Assert.That(t1?["sshfp"],                                Is.Null, "the default is left out");
                Assert.That(t1?["sshfpUpdates"],                         Is.Null, "the default is left out");
                Assert.That(Name("ns", "SSHFP"),                         Is.EqualTo("Any"));
                Assert.That(Peer("lc", "SSHFP"),                         Is.EqualTo("Resolver"));
                Assert.That(Peer("lc", "SSHFPUpdates"),                  Is.EqualTo("FollowAndReport"));
                Assert.That(lc?["sshfp"]?.Value<String>(),               Is.EqualTo("resolver"));
                Assert.That(lc?["sshfpUpdates"]?.Value<String>(),        Is.EqualTo("followAndReport"));

                Assert.That(StatusesOf(notOne),                          Is.EqualTo(new[] { OCPP21.SetVariableStatus.Rejected }));
                Assert.That(StatusesOf(notOne2),                         Is.EqualTo(new[] { OCPP21.SetVariableStatus.Rejected }));
                Assert.That(Name("ns", "SSHFP"),                         Is.EqualTo("Any"));

            });

        }

        #endregion

        #region TheAdoptedHostKeysAreOnlyCleared()

        /// <summary>
        /// The host keys adopted from SSHFP records are the node's to write:
        /// a CSMS clears them, so that the next connection adopts anew, and a
        /// key of its own is refused, saying where it goes. Another address of
        /// a peer clears those of the address before.
        /// </summary>
        [Test]
        public async Task TheAdoptedHostKeysAreOnlyCleared()
        {

            var own      = await Set(null, (NTPClient, "t1", "SSHFPHostKeyPins", PinB));
            var own2     = await Set(null, (DNSServer, "ns", "SSHFPHostKeyPins", PinB));
            var own3     = await Set(null, (SSHPeer,   "lc", "SSHFPHostKeyPins", PinA));

            var cleared  = await Set(OCPP21.DataConsistencyModel.ACID,
                                     (NTPClient, "t1", "SSHFPHostKeyPins", ""),
                                     (DNSServer, "ns", "SSHFPHostKeyPins", ""));

            var moved    = await Set(null, (SSHPeer,   "lc", "Address", "lc2.example"));

            var t1       = Servers("local").Single(server => server.Value<String>("id") == "t1")["ssh"];

            Assert.Multiple(() => {

                Assert.That(StatusesOf([ .. own, .. own2, .. own3 ]),    Is.All.EqualTo(OCPP21.SetVariableStatus.Rejected));
                Assert.That(own[0].AttributeStatusInfo?.AdditionalInfo,  Does.Contain("only cleared"));
                Assert.That(Time("t1", "SSHFPHostKeyPins"),              Is.EqualTo(""));

                Assert.That(StatusesOf(cleared),                         Is.All.EqualTo(OCPP21.SetVariableStatus.Accepted), Said(cleared));
                Assert.That(Name("ns", "SSHFPHostKeyPins"),              Is.EqualTo(""));
                Assert.That(t1?["sshfp"]?.Value<String>(),               Is.EqualTo("any"), "what else it says of SSHFP stays");

                Assert.That(StatusesOf(moved),                           Is.All.EqualTo(OCPP21.SetVariableStatus.Accepted), Said(moved));
                Assert.That(Peer("lc", "SSHFPHostKeyPins"),              Is.EqualTo(""), "the key of lc.example is none of lc2.example's");

            });

        }

        #endregion

        #region AServerHeldToNothingButSSHFPIsDialledByAName()

        /// <summary>
        /// A server over SSH on a connection of its own may be held to nothing
        /// but the SSHFP records of its name: switched to SSH alone, it is
        /// taken where SSHFP is not off and it is dialled by a name that can
        /// have records - not by an address, nor by a name under "invalid" -,
        /// and InvalidSSHHostKeyConfig otherwise. SSHFP Off is refused for a
        /// server held to nothing else.
        /// </summary>
        [Test]
        public async Task AServerHeldToNothingButSSHFPIsDialledByAName()
        {

            var byName     = await Set(null, (NTPClient, "t2", "Mode",      "NTSSSH"));
            var invalid    = await Set(null, (NTPClient, "t3", "Mode",      "NTSSSH"));
            var off        = await Set(null, (NTPClient, "t2", "SSHFP",     "Off"));

            var byAddress  = await Set(null, (DNSServer, "udp", "Transport", "SSH"));
            var newByName  = await Set(OCPP21.DataConsistencyModel.ACID,
                                       ("DNSClientController", null, "Servers",   "udp,ns,ns2"),
                                       (DNSServer,             "ns2", "Address",   "ns2.example"),
                                       (DNSServer,             "ns2", "Transport", "SSH"));

            Assert.Multiple(() => {

                Assert.That(StatusesOf(byName),                          Is.All.EqualTo(OCPP21.SetVariableStatus.Accepted), Said(byName));
                Assert.That(Time("t2", "Mode"),                          Is.EqualTo("NTSSSH"));

                Assert.That(invalid[0].AttributeStatusInfo?.ReasonCode,  Is.EqualTo("InvalidSSHHostKeyConfig"), Said(invalid));
                Assert.That(off[0].AttributeStatusInfo?.ReasonCode,      Is.EqualTo("InvalidSSHHostKeyConfig"), Said(off));
                Assert.That(off[0].AttributeStatusInfo?.AdditionalInfo,  Does.Contain("nor SSHFP records"));
                Assert.That(Time("t2", "SSHFP"),                         Is.EqualTo("DNSSEC"));

                Assert.That(byAddress[0].AttributeStatusInfo?.ReasonCode, Is.EqualTo(DNSDeviceModel.InvalidSSHHostKeyConfig), Said(byAddress));
                Assert.That(StatusesOf(newByName),                       Is.All.EqualTo(OCPP21.SetVariableStatus.Accepted), Said(newByName));
                Assert.That(Name("ns2", "Transport"),                    Is.EqualTo("SSH"));

            });

        }

        #endregion

        #region WhereSSHDoesNotApplyOnlyTheDefaultIsTaken()

        /// <summary>
        /// The variables belong to a client over SSH on a connection of its
        /// own: on another, only the default and the empty value are taken.
        /// </summary>
        [Test]
        public async Task WhereSSHDoesNotApplyOnlyTheDefaultIsTaken()
        {

            var udpLevel    = await Set(null, (DNSServer, "udp", "SSHFP",        "Any"));
            var udpDefault  = await Set(null, (DNSServer, "udp", "SSHFP",        "DNSSEC"));
            var ntsLevel    = await Set(null, (NTPClient, "t3",  "SSHFP",        "Any"));
            var ntsUpdates  = await Set(null, (NTPClient, "t3",  "SSHFPUpdates", "Keep"));

            Assert.Multiple(() => {
                Assert.That(StatusesOf(udpLevel),    Is.EqualTo(new[] { OCPP21.SetVariableStatus.Rejected }), Said(udpLevel));
                Assert.That(StatusesOf(udpDefault),  Is.EqualTo(new[] { OCPP21.SetVariableStatus.Accepted }), Said(udpDefault));
                Assert.That(StatusesOf(ntsLevel),    Is.EqualTo(new[] { OCPP21.SetVariableStatus.Rejected }), Said(ntsLevel));
                Assert.That(StatusesOf(ntsUpdates),  Is.EqualTo(new[] { OCPP21.SetVariableStatus.Rejected }), Said(ntsUpdates));
            });

        }

        #endregion

        #region TheKeysOfOCPP16()

        /// <summary>
        /// The keys of OCPP 1.6: lists per server for the level and the
        /// updates, a key per server for the adopted host keys, a peer's own
        /// keys - read from the node and set as 2.1 sets the variables. A peer
        /// may be added by the URL of a name alone, held to its SSHFP records.
        /// </summary>
        [Test]
        public async Task TheKeysOfOCPP16()
        {

            var dnsKeys   = station!.OCPPv1_6Node.ConfigurationKeySources.OfType<DNSDeviceModel>().Single();
            var ntsKeys   = station .OCPPv1_6Node.ConfigurationKeySources.OfType<NTSDeviceModel>().Single();
            var peerKeys  = station .OCPPv1_6Node.ConfigurationKeySources.OfType<SSHPeerDeviceModel>().Single();

            var read      = (dns:      dnsKeys. Get("dns.sshfp")?.Value,
                             dnsPins:  dnsKeys. Get("dns.sshfpHostKeyPins.2")?.Value,
                             nts:      ntsKeys. Get("ntske.local.sshfp")?.Value,
                             ntsPins:  ntsKeys. Get("ntske.local.sshfpHostKeyPins.1")?.Value,
                             peer:     peerKeys.Get("sshPeer.lc.sshfpUpdates")?.Value);

            var dnsSet    = await dnsKeys. ChangeAsync("dns.sshfp",                      ",any",       "CS-16");
            var ntsSet    = await ntsKeys. ChangeAsync("ntske.local.sshfpUpdates",       "keep",       "CS-16");
            var peerSet   = await peerKeys.ChangeAsync("sshPeer.lc.sshfp",               "off",        "CS-16");
            var cleared   = await dnsKeys. ChangeAsync("dns.sshfpHostKeyPins.2",         "",           "CS-16");
            var notOwn    = await ntsKeys. ChangeAsync("ntske.local.sshfpHostKeyPins.1", PinC,         "CS-16");
            var newPeer   = await peerKeys.ChangeAsync("sshPeers",                       "lc,fs",      "CS-16");
            var fsByName  = await peerKeys.ChangeAsync("sshPeer.fs.url",                 "ssh://cs001@fs.example:2222", "CS-16");
            var byAddr    = await peerKeys.ChangeAsync("sshPeer.ts.url",                 "ssh://10.10.0.7",             "CS-16");

            Assert.Multiple(() => {

                Assert.That(read.dns,                                    Is.EqualTo("DNSSEC,Resolver"));
                Assert.That(read.dnsPins,                                Is.EqualTo(PinA));
                Assert.That(read.nts,                                    Is.EqualTo("Any,DNSSEC,DNSSEC"));
                Assert.That(read.ntsPins,                                Is.EqualTo(PinA));
                Assert.That(read.peer,                                   Is.EqualTo("Keep"));

                Assert.That(dnsSet,                                      Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(Name("ns",  "SSHFP"),                        Is.EqualTo("Any"));
                Assert.That(Name("udp", "SSHFP"),                        Is.EqualTo("DNSSEC"));
                Assert.That(ntsSet,                                      Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(Time("t1",  "SSHFPUpdates"),                 Is.EqualTo("Keep"));
                Assert.That(peerSet,                                     Is.EqualTo(OCPP16.ConfigurationStatus.Rejected), "a peer held to nothing but SSHFP cannot turn it off");
                Assert.That(cleared,                                     Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(Name("ns",  "SSHFPHostKeyPins"),             Is.EqualTo(""));
                Assert.That(notOwn,                                      Is.EqualTo(OCPP16.ConfigurationStatus.Rejected));

                Assert.That(newPeer,                                     Is.EqualTo(OCPP16.ConfigurationStatus.Rejected), "a name alone is no peer");
                Assert.That(fsByName,                                    Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(Peer("fs",  "Address"),                      Is.EqualTo("fs.example"));
                Assert.That(Peer("fs",  "SSHFP"),                        Is.EqualTo("DNSSEC"));
                Assert.That(byAddr,                                      Is.EqualTo(OCPP16.ConfigurationStatus.Rejected), "an address has no SSHFP records");

            });

        }

        #endregion

        #region AReplacedHostKeyIsToldAsTheSecurityEventOfItsKind()

        /// <summary>
        /// A replacement the rules say is told goes to each version that is
        /// connected as the security event of its kind of client, its
        /// techInfo "SSHFP level old -> new"; one they do not say is told -
        /// a first adoption, a replacement at DNSSEC with Follow - is not.
        /// </summary>
        [Test]
        public void AReplacedHostKeyIsToldAsTheSecurityEventOfItsKind()
        {

            Assert.That(station!.TryConnect("ws://127.0.0.1:9/cs", "2.1", out var error), Is.True, error);
            Assert.That(station .TryConnect("ws://127.0.0.1:9/cs", "1.6", out error),     Is.True, error);

            var at = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

            SSHFPPinsChange Change(SSHFPClient Client, String Name, Boolean Report, SSHFPOutcome Outcome = SSHFPOutcome.Followed)

                => new (Client, Name, Name, new SSHFPJudgement(Outcome, [ PinB ], Outcome == SSHFPOutcome.Followed ? [ PinA ] : [], SSHFPLevel.Resolver, Report, "its SSHFP records name it"), at);

            station.Bridge.WhenSSHFPPinsChanged(Change(SSHFPClient.TimeServer, "time.example", true));
            station.Bridge.WhenSSHFPPinsChanged(Change(SSHFPClient.NameServer, "ns.example",   true));
            station.Bridge.WhenSSHFPPinsChanged(Change(SSHFPClient.SSHPeer,    "lc",           true));
            station.Bridge.WhenSSHFPPinsChanged(Change(SSHFPClient.FileServer, "lc",           true));
            station.Bridge.WhenSSHFPPinsChanged(Change(SSHFPClient.TimeServer, "time.example", false));
            station.Bridge.WhenSSHFPPinsChanged(Change(SSHFPClient.NameServer, "ns.example",   false, SSHFPOutcome.Adopted));

            var told21 = Security(station.OCPPv2_1Node.OfflineQueue);
            var told16 = Security(station.OCPPv1_6Node.OfflineQueue);

            Assert.Multiple(() => {

                Assert.That(told21.Select(one => one.Type),  Is.EqualTo(new[] { "TimeServerHostKeyChanged", "NameServerHostKeyChanged", "SSHPeerHostKeyChanged", "FileServerHostKeyChanged" }));
                Assert.That(told16,                          Is.EqualTo(told21));
                Assert.That(told21.Select(one => one.TechInfo), Is.All.EqualTo($"SSHFP resolver {PinA} -> {PinB}"));

                Assert.That(OCPP21.SecurityEventType.CsmsHostKeyChanged.      IsCritical,  Is.False);
                Assert.That(OCPP21.SecurityEventType.SSHPeerHostKeyChanged.   IsCritical,  Is.False);
                Assert.That(OCPP21.SecurityEventType.FileServerHostKeyChanged.IsCritical,  Is.False);
                Assert.That(OCPP16.SecurityEvent.CsmsHostKeyChanged.          IsCritical,  Is.False);

            });

        }

        #endregion


        #region (private) Time / Name / Peer (Id, Variable)

        private String? Time(String Id, String Variable)
            => new NTSDeviceModel(station!.Node).ClientValue(Id, Variable);

        private String? Name(String Id, String Variable)
            => new DNSDeviceModel(station!.Node.DNSConfigurationJSON).ServerValue(Id, Variable);

        private String? Peer(String Id, String Variable)
            => new SSHPeerDeviceModel(station!.Node).PeerValue(Id, Variable);

        #endregion

        #region (private) OnDisk() / Servers(Group)

        private JObject OnDisk()

            => JObject.Parse(File.ReadAllText(station!.Node.ConfigFile.Path));

        private IEnumerable<JObject> Servers(String Group)

            => (OnDisk()["nts"]?["groups"]?[Group]?["servers"] as JArray)?.OfType<JObject>() ?? [];

        #endregion

        #region (private) Set(Model, params Entries)

        /// <summary>
        /// SetVariables as the node's OCPP 2.1 node answers it.
        /// </summary>
        private async Task<OCPP21.SetVariableResult[]> Set(OCPP21.DataConsistencyModel?                                               Model,
                                                           params (String Component, String? Instance, String Variable, String Value)[]  Entries)
        {

            var node    = station!.OCPPv2_1Node;

            var request = new OCPP21.CSMS.SetVariablesRequest(
                              Destination:           SourceRouting.To(node.Id),
                              VariableData:          [.. Entries.Select(entry => new OCPP21.SetVariableData(
                                                                                     Component:       new OCPP21.Component(Name: entry.Component, Instance: entry.Instance),
                                                                                     Variable:        new OCPP21.Variable(Name: entry.Variable),
                                                                                     AttributeValue:  entry.Value
                                                                                 ))],
                              DataConsistencyModel:  Model
                          );

            return [.. await OCPP21.DeviceModel.SetVariablesAsync(request, (name, evse) => node.GetComponentConfigs(name, evse), default, node.NewInstanceOf)];

        }

        #endregion

        #region (private static) StatusesOf(Results) / Said(Results) / Security(Queue)

        private static OCPP21.SetVariableStatus[] StatusesOf(IEnumerable<OCPP21.SetVariableResult> Results)

            => [.. Results.Select(result => result.AttributeStatus)];

        private static String Said(IEnumerable<OCPP21.SetVariableResult> Results)

            => String.Join(" | ", Results.Select(result => $"{result.Component.Name}[{result.Component.Instance}].{result.Variable.Name}: {result.AttributeStatus} {result.AttributeStatusInfo?.ReasonCode} {result.AttributeStatusInfo?.AdditionalInfo}"));

        private static (String Type, String? TechInfo)[] Security(MessageQueue Queue)

            => [.. Queue.Pending.Where (message => message.Kind == "SecurityEventNotification").
                                 Select(message => (message.Payload.Value<String>("type")!, message.Payload.Value<String>("techInfo")))];

        #endregion

    }

}
