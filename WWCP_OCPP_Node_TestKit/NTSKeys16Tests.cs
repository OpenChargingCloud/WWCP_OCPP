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

using cloud.charging.open.protocols.OCPP.Node;

using OCPP16 = cloud.charging.open.protocols.OCPPv1_6;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node.TestKit
{

    /// <summary>
    /// The configuration keys of OCPP 1.6 for the time servers (Secure Time
    /// Synchronization, section 3.3), as the node's OCPP 1.6 node answers
    /// them: read from the node, and changed as OCPP 2.1 changes them.
    /// </summary>
    /// <remarks>
    /// The node is much the one of NTSDeviceModelWritingTests: a legal
    /// group of four - one given an id, pinned to a root and asked after the
    /// others, one on a port of its own, and the last switched off and on a
    /// port of its own as well - and a local group of one, built and never
    /// started.
    /// </remarks>
        public abstract class NTSKeys16Tests : ABridgeTests
    {

        #region Data

        private const String  ARoot       = "9d2e4f6a8b0c1d3e5f7a9b1c3d5e7f9a0b2c4d6e8f0a1b3c5d7e9f1a2b4c6d8e";
        private const String  APin        = "0f1e2d3c4b5a69788796a5b4c3d2e1f00f1e2d3c4b5a69788796a5b4c3d2e1f0";

        // SHA-256 fingerprints of SSH keys, as ssh-keygen -l writes them.
        private const String  AHostKey    = "SHA256:AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";
        private const String  AHostCA     = "SHA256:BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA";

        private String            directory  = "";
        private IBridgedNode?  station;

        #endregion

        #region SetUp / TearDown

        [SetUp]
        public void AStationWithALegalAndALocalGroup()
        {

            directory  = TestNodes.TemporaryDirectory("nts-keys16");
            station    = Nodes.New(directory, Configuration());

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


        private OCPP16.CP.IConfigurationKeySource Keys
            => station!.OCPPv1_6Node.ConfigurationKeySources.OfType<NTSDeviceModel>().Single();

        private String? Value(String Key)
            => Keys.Get(Key)?.Value;

        private Task<OCPP16.ConfigurationStatus?> Change(String Key, String Value)
            => Keys.ChangeAsync(Key, Value, "CS-16");


        #region TheKeysOfEveryGroupAreReadFromTheNode()

        /// <summary>
        /// Every group has the keys of the paper the node can answer, the legal
        /// group those of legal time as well, and one pair of pin keys per
        /// server; a list is per server in the order of the file, and a key is
        /// found whatever its case and named as the paper writes it.
        /// </summary>
        [Test]
        public void TheKeysOfEveryGroupAreReadFromTheNode()
        {

            var keys = Keys.Keys.ToArray();

            Assert.Multiple(() => {

                Assert.That(keys,  Is.SupersetOf(new[] { "ntp.legal.minServers", "ntp.legal.authority", "ntske.legal.certificatePins.4", "ntp.local.servers",
                                                         "ntske.legal.sshHostKeyPins.4", "ntske.legal.sshHostCAs.4", "ntske.local.sshPorts", "ntske.sshClientPublicKey" }));
                Assert.That(keys,  Has.None.EqualTo("ntske.legal.certificatePins.5").And.None.EqualTo("ntp.local.authority").And.None.EqualTo("ntp.reboot.allowJumps").
                                       And.None.EqualTo("ntske.legal.sshHostKeyPins.5"));

                Assert.That(Value("ntp.legal.servers"),         Is.EqualTo("ptbtime1.example.invalid,ptbtime2.example.invalid,ptbtime3.example.invalid,ptbtime4.example.invalid"));
                Assert.That(Value("ntske.legal.ports"),         Is.EqualTo("4460,4460,4461,4462"));
                Assert.That(Value("ntp.legal.priority"),        Is.EqualTo("1,0,0,0"));
                Assert.That(Value("ntske.legal.onPinMismatch"), Is.EqualTo("Record,Refuse,Refuse,Refuse"));
                Assert.That(Value("ntske.legal.rootPins.1"),    Is.EqualTo(ARoot));
                Assert.That(Value("ntp.legal.minServers"),      Is.EqualTo("2"));
                Assert.That(Value("ntp.legal.mode"),            Is.EqualTo("NTS"));

                Assert.That(Keys.Get("NTP.LEGAL.MINSERVERS")?.Key,  Is.EqualTo("ntp.legal.minServers"));
                Assert.That(Keys.Get("ntp.reboot.allowJumps"),      Is.Null);
                Assert.That(keys,                                   Has.Some.EqualTo("ntp.reboot.noCertTimeCheck"));
                Assert.That(Keys.Get("ntske.legal.rootPins.5"),     Is.Null);
                Assert.That(Keys.Get("ntp.grid.minServers"),        Is.Null,  "a group the station does not have");

            });

        }

        #endregion

        #region AKeyIsChangedAsOCPP21ChangesItsVariable()

        /// <summary>
        /// A key is changed as OCPP 2.1 changes the variable it stands for: in
        /// effect, in the file, named with the central system - and refused
        /// where 2.1 refuses it. minInterval alone sets the one interval.
        /// </summary>
        [Test]
        public async Task AKeyIsChangedAsOCPP21ChangesItsVariable()
        {

            var before    = station!.Node.Log.LastId;

            var three     = await Change("ntp.legal.minServers",  "3");
            var none      = await Change("ntp.legal.minServers",  "0");
            var interval  = await Change("ntp.legal.minInterval", "600");
            var mode      = await Change("ntp.legal.mode",        "NTP");
            var nts       = await Change("ntp.legal.mode",        "nts");

            Assert.Multiple(() => {

                Assert.That((three, none, interval),          Is.EqualTo((OCPP16.ConfigurationStatus.Accepted, OCPP16.ConfigurationStatus.Rejected, OCPP16.ConfigurationStatus.Accepted)));
                Assert.That((mode, nts),                      Is.EqualTo((OCPP16.ConfigurationStatus.Rejected, OCPP16.ConfigurationStatus.Accepted)));

                Assert.That(Value("ntp.legal.minServers"),    Is.EqualTo("3"));
                Assert.That(OnDisk()?["minServers"]?.Value<Int32>(),         Is.EqualTo(3));
                Assert.That(Value("ntp.legal.maxInterval"),   Is.EqualTo("600"),  "the one interval the node checks at");

                Assert.That(station.Node.Log.Recent(100, before, null).Select(entry => entry.Message),
                            Has.Some.Contains("(by ocpp:CS-16)"));

            });

        }

        #endregion

        #region TheVersionsAreAListPerServerOfTheirOwn()

        /// <summary>
        /// "ntp.&lt;group&gt;.versions" is a list per server whose entries are
        /// lists themselves, separated by spaces (STS 3.3.2): each reads "v4" by
        /// default; "v5 v4, v4" has the first server asked in NTPv5 first and the
        /// rest, as a short list has it, in NTPv4 alone, written into the file as
        /// the node writes them; a version twice or one the paper does not have is
        /// refused, as 2.1 refuses it. "ntp.&lt;group&gt;.negotiatedVersion" is
        /// read-only, and empty for a server without a key exchange.
        /// </summary>
        [Test]
        public async Task TheVersionsAreAListPerServerOfTheirOwn()
        {

            var v5          = await Change("ntp.legal.versions",           "v5 V4, v4");
            var read        = Value("ntp.legal.versions");
            var written     = OnDisk()?["servers"]?.Select(server => server is JObject entry && entry["versions"] is JArray versions ? String.Join(",", versions.Values<String>()) : null).ToArray();
            var twice       = await Change("ntp.legal.versions",           "v5 v5");
            var v3          = await Change("ntp.legal.versions",           "v3");
            var back        = await Change("ntp.legal.versions",           "v4");
            var negotiated  = await Change("ntp.legal.negotiatedVersion",  "v4");

            Assert.Multiple(() => {
                Assert.That(v5,                                                    Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(read,                                                  Is.EqualTo("v5 v4,v4,v4,v4"));
                Assert.That(written,                                               Is.EqualTo(new[] { "v5,v4", null, null, null }));
                Assert.That((twice, v3),                                           Is.EqualTo((OCPP16.ConfigurationStatus.Rejected, OCPP16.ConfigurationStatus.Rejected)));
                Assert.That(back,                                                  Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(Value("ntp.legal.versions"),                           Is.EqualTo("v4,v4,v4,v4"));
                Assert.That(Value("ntp.legal.negotiatedVersion"),                  Is.EqualTo(",,,"));
                Assert.That(Keys.Get("ntp.legal.negotiatedVersion")?.AccessRights, Is.EqualTo(OCPP16.AccessRights.ReadOnly));
                Assert.That(Keys.Get("ntp.legal.versions")?.AccessRights,          Is.EqualTo(OCPP16.AccessRights.ReadWrite));
                Assert.That(negotiated,                                            Is.EqualTo(OCPP16.ConfigurationStatus.Rejected));
            });

        }

        #endregion

        #region AListIsReadAsThePaperReadsIt()

        /// <summary>
        /// A list shorter than the servers holds its last value for the rest, an
        /// empty entry is the one before it, and a longer list is refused.
        /// </summary>
        [Test]
        public async Task AListIsReadAsThePaperReadsIt()
        {

            var one     = await Change("ntske.legal.ports", "4470");
            var afterOne = Value("ntske.legal.ports");

            var gaps    = await Change("ntske.legal.ports", "4471,,4472");
            var afterGaps = Value("ntske.legal.ports");

            var longer  = await Change("ntske.legal.ports", "1,2,3,4,5");

            Assert.Multiple(() => {
                Assert.That((one, gaps, longer),  Is.EqualTo((OCPP16.ConfigurationStatus.Accepted, OCPP16.ConfigurationStatus.Accepted, OCPP16.ConfigurationStatus.Rejected)));
                Assert.That(afterOne,             Is.EqualTo("4470,4470,4470,4470"));
                Assert.That(afterGaps,            Is.EqualTo("4471,4471,4472,4472"));
                Assert.That(Value("ntske.legal.ports"),  Is.EqualTo("4471,4471,4472,4472"),  "a refused list changed something");
            });

        }

        #endregion

        #region TheAEADAlgorithmIsAListWhoseEmptyEntryOffersEveryOne()

        /// <summary>
        /// "ntske.&lt;group&gt;.aead" is a list per server like the others, but
        /// for an empty entry: a server whose key exchange offers every
        /// algorithm, not the one before it. Read, a server whose entry names
        /// none reads what its last key exchange agreed on - "" before the
        /// first.
        /// </summary>
        [Test]
        public async Task TheAEADAlgorithmIsAListWhoseEmptyEntryOffersEveryOne()
        {

            var before   = Value("ntske.legal.aead");

            var set      = await Change("ntske.legal.aead", "AES-SIV-CMAC-256,,aes-128-gcm-siv");
            var after    = Value("ntske.legal.aead");
            var written  = OnDisk()?["servers"]?.Select(server => server is JObject entry ? entry.Value<String>("aead") : null).ToArray();

            var other    = await Change("ntske.legal.aead", "AES-256-GCM-SIV");
            var cleared  = await Change("ntske.legal.aead", "");

            Assert.Multiple(() => {

                Assert.That(before,                       Is.EqualTo(",,,"));
                Assert.That(set,                          Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(after,                        Is.EqualTo("AES-SIV-CMAC-256,,AES-128-GCM-SIV,AES-128-GCM-SIV"),  "the last value holds for the rest");
                Assert.That(written,                      Is.EqualTo(new String?[] { "AES-SIV-CMAC-256", null, "AES-128-GCM-SIV", "AES-128-GCM-SIV" }));

                Assert.That(other,                        Is.EqualTo(OCPP16.ConfigurationStatus.Rejected));
                Assert.That(cleared,                      Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(Value("ntske.legal.aead"),    Is.EqualTo(",,,"));

            });

        }

        #endregion

        #region TheDelayAsymmetriesAreListsPerServer()

        /// <summary>
        /// "ntp.&lt;group&gt;.delayAsym" and "delayVarAsym" are lists per
        /// server, "0" where nothing is corrected, the last value holding for
        /// the rest - read and written the same on every machine. An asymmetry
        /// beyond a half is refused, as 2.1 refuses it.
        /// </summary>
        [Test]
        public async Task TheDelayAsymmetriesAreListsPerServer()
        {

            var before   = Value("ntp.legal.delayAsym");

            var set      = await Change("ntp.legal.delayAsym",    "-0.05, 0");
            var after    = Value("ntp.legal.delayAsym");
            var written  = OnDisk()?["servers"]?.Select(server => server is JObject entry ? entry["delayAsymmetryMs"]?.Value<Double>() : null).ToArray();

            var beyond   = await Change("ntp.legal.delayVarAsym", "0.6");
            var halves   = await Change("ntp.legal.delayVarAsym", "+0.5,0,-0.5");

            Assert.Multiple(() => {

                Assert.That(before,                                Is.EqualTo("0,0,0,0"));
                Assert.That(set,                                   Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(after,                                 Is.EqualTo("-0.05,0,0,0"),  "the last value holds for the rest");
                Assert.That(written?[0],                           Is.EqualTo(-0.05).Within(1e-9));
                Assert.That(written?.Skip(1),                      Has.All.Null,  "zero corrects nothing, and is written as nothing");
                Assert.That(beyond,                                Is.EqualTo(OCPP16.ConfigurationStatus.Rejected));
                Assert.That(halves,                                Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(Value("ntp.legal.delayVarAsym"),       Is.EqualTo("0.5,0,-0.5,-0.5"));

            });

        }

        #endregion

        #region TheKeyExchangeServersAreAListWhoseEmptyEntryIsTheServerItself()

        /// <summary>
        /// "ntske.&lt;group&gt;.servers" is a list per server like "aead": an
        /// empty entry is a server that is its own key exchange server, not the
        /// one before it.
        /// </summary>
        [Test]
        public async Task TheKeyExchangeServersAreAListWhoseEmptyEntryIsTheServerItself()
        {

            var before   = Value("ntske.legal.servers");
            var set      = await Change("ntske.legal.servers", "ke.example.invalid,,ke2.example.invalid");
            var after    = Value("ntske.legal.servers");
            var cleared  = await Change("ntske.legal.servers", "");

            Assert.Multiple(() => {
                Assert.That(before,                          Is.EqualTo(",,,"));
                Assert.That(set,                             Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(after,                           Is.EqualTo("ke.example.invalid,,ke2.example.invalid,ke2.example.invalid"),  "the last value holds for the rest");
                Assert.That(cleared,                         Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(Value("ntske.legal.servers"),    Is.EqualTo(",,,"));
            });

        }

        #endregion

        #region SignedResponsesAreTheGroupsInOnePointSix()

        /// <summary>
        /// "ntp.&lt;group&gt;.signedResponses" is the group's: "true" sets every
        /// server's SignedResponses, and reads "true" only where every server is
        /// asked; anything but true or false is refused.
        /// </summary>
        [Test]
        public async Task SignedResponsesAreTheGroupsInOnePointSix()
        {

            var before   = Value("ntp.legal.signedResponses");
            var set      = await Change("ntp.legal.signedResponses", "true");
            var after    = Value("ntp.legal.signedResponses");
            var each     = OnDisk()?["servers"]?.Select(server => server is JObject entry && entry.Value<Boolean>("signedResponses")).ToArray();
            var refused  = await Change("ntp.legal.signedResponses", "yes");
            var cleared  = await Change("ntp.legal.signedResponses", "false");

            Assert.Multiple(() => {
                Assert.That(before,                                 Is.EqualTo("false"));
                Assert.That(set,                                    Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(after,                                  Is.EqualTo("true"));
                Assert.That(each,                                   Has.All.True,  "every server of the group");
                Assert.That(refused,                                Is.EqualTo(OCPP16.ConfigurationStatus.Rejected));
                Assert.That(cleared,                                Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(Value("ntp.legal.signedResponses"),     Is.EqualTo("false"));
            });

        }

        #endregion

        #region NoCertTimeCheckIsEveryServersInOnePointSix()

        /// <summary>
        /// "ntp.reboot.noCertTimeCheck" is every server's
        /// NoCertTimeCheckAfterReboot, of every group: "true" sets it on every
        /// server over TLS, and reads "true" only where every one has it;
        /// anything but true or false is refused.
        /// </summary>
        [Test]
        public async Task NoCertTimeCheckIsEveryServersInOnePointSix()
        {

            var before   = Value("ntp.reboot.noCertTimeCheck");
            var set      = await Change("ntp.reboot.noCertTimeCheck", "true");
            var after    = Value("ntp.reboot.noCertTimeCheck");
            var file     = JObject.Parse(File.ReadAllText(station!.Node.ConfigFile.Path))["nts"]?["groups"];
            var legal    = file?["legal"]?["servers"]?.Select(server => server is JObject entry && entry.Value<Boolean>("noCertTimeCheckAfterReboot")).ToArray();
            var local    = file?["local"]?["servers"]?.Select(server => server is JObject entry && entry.Value<Boolean>("noCertTimeCheckAfterReboot")).ToArray();
            var one      = await Change("ntp.reboot.noCertTimeCheck", "yes");
            var cleared  = await Change("ntp.reboot.noCertTimeCheck", "false");

            Assert.Multiple(() => {
                Assert.That(before,                                  Is.EqualTo("false"));
                Assert.That(set,                                     Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(after,                                   Is.EqualTo("true"));
                Assert.That(legal,                                   Has.All.True,  "every server of the legal group");
                Assert.That(local,                                   Has.All.True,  "every server of the other group");
                Assert.That(one,                                     Is.EqualTo(OCPP16.ConfigurationStatus.Rejected));
                Assert.That(cleared,                                 Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(Value("ntp.reboot.noCertTimeCheck"),     Is.EqualTo("false"));
                Assert.That(Keys.Get("NTP.REBOOT.NOCERTTIMECHECK")?.Key,  Is.EqualTo("ntp.reboot.noCertTimeCheck"));
            });

        }

        #endregion

        #region ThePreflightIsTheGroups()

        /// <summary>
        /// "ntp.&lt;group&gt;.preflight" is the group's Preflight: "" where there
        /// is none, a whole number of seconds set as 2.1 sets it, "" to take it
        /// away again.
        /// </summary>
        [Test]
        public async Task ThePreflightIsTheGroups()
        {

            var before   = Value("ntp.legal.preflight");
            var set      = await Change("ntp.legal.preflight", "60");
            var after    = Value("ntp.legal.preflight");
            var cleared  = await Change("ntp.legal.preflight", "");

            Assert.Multiple(() => {
                Assert.That(before,                          Is.EqualTo(""));
                Assert.That(set,                             Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(after,                           Is.EqualTo("60"));
                Assert.That(cleared,                         Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(Value("ntp.legal.preflight"),    Is.EqualTo(""));
            });

        }

        #endregion

        #region TheRefreshIsAListPerServerInSeconds()

        /// <summary>
        /// "ntske.&lt;group&gt;.minRefresh" and "maxRefresh" are lists per
        /// server in seconds, 43200 and 86400 where nothing sets another, the
        /// last value holding for the rest. A maxRefresh before a server's
        /// minRefresh is refused, as 2.1 refuses it.
        /// </summary>
        [Test]
        public async Task TheRefreshIsAListPerServerInSeconds()
        {

            var min      = Value("ntske.legal.minRefresh");
            var max      = Value("ntske.legal.maxRefresh");

            var set      = await Change("ntske.legal.minRefresh", "3600,7200");
            var after    = Value("ntske.legal.minRefresh");
            var written  = OnDisk()?["servers"]?.Select(server => server is JObject entry ? entry["minRefreshSeconds"]?.Value<Double>() : null).ToArray();

            var crossed  = await Change("ntske.legal.maxRefresh", "1800");

            Assert.Multiple(() => {

                Assert.That(min,                                   Is.EqualTo("43200,43200,43200,43200"));
                Assert.That(max,                                   Is.EqualTo("86400,86400,86400,86400"));
                Assert.That(set,                                   Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(after,                                 Is.EqualTo("3600,7200,7200,7200"),  "the last value holds for the rest");
                Assert.That(written,                               Is.EqualTo(new Double?[] { 3600, 7200, 7200, 7200 }));
                Assert.That(crossed,                               Is.EqualTo(OCPP16.ConfigurationStatus.Rejected));
                Assert.That(Value("ntske.legal.maxRefresh"),       Is.EqualTo("86400,86400,86400,86400"));

            });

        }

        #endregion

        #region ANewServerOffersWhatTheLastOnesEntryNames()

        /// <summary>
        /// A server added by the list of servers offers what the last one's
        /// entry names - and not what its last key exchange agreed on, which
        /// would hold the new server to that one algorithm.
        /// </summary>
        [Test]
        public async Task ANewServerOffersWhatTheLastOnesEntryNames()
        {

            await Change("ntske.legal.aead", ",,,AES-SIV-CMAC-256");

            var grown    = await Change("ntp.legal.servers", "ptbtime1.example.invalid,ptbtime2.example.invalid,ptbtime3.example.invalid,ptbtime4.example.invalid,ptbtime5.example.invalid");

            Assert.Multiple(() => {
                Assert.That(grown,                        Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(Value("ntske.legal.aead"),    Is.EqualTo(",,,AES-SIV-CMAC-256,AES-SIV-CMAC-256"));
            });

        }

        #endregion

        #region TheServersAreRenamedAddedAndTakenAwayByTheirPlaces()

        /// <summary>
        /// The list of servers renames a server at its place - keeping its id
        /// and its pins - adds one at the end with the ports, priority and pin
        /// rules of the last but none of its pins, and takes away the ones
        /// beyond its end.
        /// </summary>
        [Test]
        public async Task TheServersAreRenamedAddedAndTakenAwayByTheirPlaces()
        {

            var idsBefore  = station!.Node.NTSGroups.Single(group => group.IsLegal).ServerIds.ToArray();

            var grown      = await Change("ntp.legal.servers", "ptbtime9.example.invalid,ptbtime2.example.invalid,ptbtime3.example.invalid,ptbtime4.example.invalid,ptbtime5.example.invalid");
            var idsGrown   = station.Node.NTSGroups.Single(group => group.IsLegal).ServerIds.ToArray();
            var newPort    = Value("ntske.legal.ports");
            var pinOfFirst = Value("ntske.legal.rootPins.1");
            var pinOfNew   = Value("ntske.legal.rootPins.5");

            var shrunk     = await Change("ntp.legal.servers", "ptbtime9.example.invalid,ptbtime2.example.invalid");

            Assert.Multiple(() => {

                Assert.That(grown,                         Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(idsGrown[..4],                 Is.EqualTo(idsBefore),  "a server lost its id at its place");
                Assert.That(idsGrown,                      Has.Length.EqualTo(5));
                Assert.That(Value("ntp.legal.servers"),    Is.Not.Null);
                Assert.That(newPort,                       Is.EqualTo("4460,4460,4461,4462,4462"),  "the new server took the last one's port");
                Assert.That(pinOfFirst,                    Is.EqualTo(ARoot),  "the renamed server kept its root pin");
                Assert.That(pinOfNew,                      Is.EqualTo(""),     "the new server took the last one's pins");

                Assert.That(shrunk,                        Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(Value("ntp.legal.servers"),    Is.EqualTo("ptbtime9.example.invalid,ptbtime2.example.invalid"));

            });

        }

        #endregion

        #region TheNthServersPinsAreItsOwn()

        /// <summary>
        /// The pins of the n-th server are that server's: set there and nowhere
        /// else, and a server beyond the list has no key to set.
        /// </summary>
        [Test]
        public async Task TheNthServersPinsAreItsOwn()
        {

            var set     = await Change("ntske.legal.certificatePins.2", APin);
            var beyond  = await Change("ntske.legal.certificatePins.9", APin);

            Assert.Multiple(() => {
                Assert.That(set,                                        Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(Value("ntske.legal.certificatePins.2"),     Is.EqualTo(APin));
                Assert.That(Value("ntske.legal.certificatePins.3"),     Is.EqualTo(""));
                Assert.That(beyond,                                     Is.Null,  "a key the source does not have is not its to answer");
            });

        }

        #endregion


        #region TheModeIsAListPerServerThatTakesNTSSSH()

        /// <summary>
        /// "ntp.&lt;group&gt;.mode" is a list per server that takes NTSSSH as
        /// well, read as one value where every server has the same mode. A
        /// server switched leaves behind what only the other mode has, as in
        /// 2.1, and the servers left as they were keep theirs. Alone it puts no
        /// server over SSH on a connection of its own - one held to nothing -
        /// but switches one over SSH between NTSSSH and NTPSSH.
        /// </summary>
        [Test]
        public async Task TheModeIsAListPerServerThatTakesNTSSSH()
        {

            var before      = Value("ntp.legal.mode");

            var alone       = await Change("ntp.legal.mode", "NTS, NTSSSH");
            var afterAlone  = Value("ntp.legal.mode");

            foreach (var n in new[] { 2, 3, 4 })
                await Change($"ntske.legal.sshHostKeyPins.{n}", AHostKey);

            var mixed       = await Change("ntp.legal.mode", "NTS, NTSSSH");
            var afterMixed  = Value("ntp.legal.mode");
            var ntpOverSSH  = await Change("ntp.legal.mode", "NTS,NTPSSH,NTSSSH");
            var afterNTP    = Value("ntp.legal.mode");
            var pinKept     = Value("ntske.legal.sshHostKeyPins.2");
            var overSSH     = OnDisk()?["servers"]?.Select(server => server is JObject entry && entry["ssh"] is JObject).ToArray();
            var rootOfFirst = Value("ntske.legal.rootPins.1");
            var keyPorts    = OnDisk()?["servers"]?.Select(server => server is JObject entry ? entry["ntsKEPort"]?.Value<Int32>() : null).ToArray();

            var other       = await Change("ntp.legal.mode", "NTSSSH,NTP");
            var back        = await Change("ntp.legal.mode", "nts");

            Assert.Multiple(() => {

                Assert.That(before,                       Is.EqualTo("NTS"));
                Assert.That(alone,                        Is.EqualTo(OCPP16.ConfigurationStatus.Rejected), "servers over SSH held to nothing");
                Assert.That(afterAlone,                   Is.EqualTo("NTS"));
                Assert.That(mixed,                        Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(ntpOverSSH,                   Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(afterNTP,                     Is.EqualTo("NTS,NTPSSH,NTSSSH,NTSSSH"));
                Assert.That(pinKept,                      Is.EqualTo(AHostKey), "its host key, from NTSSSH to NTPSSH");
                Assert.That(afterMixed,                   Is.EqualTo("NTS,NTSSSH,NTSSSH,NTSSSH"),  "the last value holds for the rest");
                Assert.That(overSSH,                      Is.EqualTo(new[] { false, true, true, true }));
                Assert.That(rootOfFirst,                  Is.EqualTo(ARoot),  "the server left over TLS lost its pin");
                Assert.That(keyPorts?.Skip(2),            Has.All.Null,       "a port of NTS-KE over TLS, over SSH");

                Assert.That(other,                        Is.EqualTo(OCPP16.ConfigurationStatus.Rejected));
                Assert.That(back,                         Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(Value("ntp.legal.mode"),      Is.EqualTo("NTS"));
                Assert.That(OnDisk()?["servers"]?.OfType<JObject>().Where(entry => entry["ssh"] is not null), Is.Empty);

            });

        }

        #endregion

        #region TheKeysOfSSHApplyToTheServersOverSSH()

        /// <summary>
        /// A list of SSH is written for the servers over SSH, and a list of TLS
        /// for the servers over TLS, an entry for any other left alone; the
        /// n-th server's certificate pins are refused where it goes over SSH -
        /// but emptied, a key that does not apply changes nothing.
        /// </summary>
        [Test]
        public async Task TheKeysOfSSHApplyToTheServersOverSSH()
        {

            foreach (var n in new[] { 2, 3, 4 })
                await Change($"ntske.legal.sshHostCAs.{n}", AHostCA);

            var port        = await Change("ntske.legal.sshPorts",           "2222");
            var user        = await Change("ntske.legal.sshUserNames",       "time");
            var tlsPorts    = await Change("ntske.legal.ports",              "4470");
            var pin         = await Change("ntske.legal.sshHostKeyPins.2",   AHostKey);
            var emptied     = await Change("ntske.legal.sshHostKeyPins.1",   "");
            var certOfSSH   = await Change("ntske.legal.certificatePins.2",  APin);

            var servers     = OnDisk()?["servers"]?.OfType<JObject>().ToArray() ?? [];

            Assert.Multiple(() => {

                Assert.That((port, user, tlsPorts, pin, emptied), Is.EqualTo((OCPP16.ConfigurationStatus.Accepted, OCPP16.ConfigurationStatus.Accepted, OCPP16.ConfigurationStatus.Accepted,
                                                                              OCPP16.ConfigurationStatus.Accepted, OCPP16.ConfigurationStatus.Accepted)));
                Assert.That(certOfSSH,                            Is.EqualTo(OCPP16.ConfigurationStatus.Rejected));
                Assert.That(Value("ntp.legal.mode"),              Is.EqualTo("NTS,NTSSSH,NTSSSH,NTSSSH"), "emptied, a pin of SSH put a server over SSH");

                Assert.That(Value("ntske.legal.sshPorts"),        Is.EqualTo("22,2222,2222,2222"));
                Assert.That(Value("ntske.legal.sshUserNames"),    Is.EqualTo("ntske,time,time,time"));
                Assert.That(Value("ntske.legal.sshHostKeyPins.2"),Is.EqualTo(AHostKey));
                Assert.That(Value("ntske.legal.sshHostKeyPins.1"),Is.EqualTo(""));

                Assert.That(servers[0]["ntsKEPort"]?.Value<Int32>(),          Is.EqualTo(4470));
                Assert.That(servers[0]["ssh"],                                Is.Null);
                Assert.That(servers.Skip(1).Select(server => server["ntsKEPort"]), Has.All.Null,  "a port of NTS-KE over TLS, over SSH");
                Assert.That(servers[1]["ssh"]?["port"]?.Value<Int32>(),       Is.EqualTo(2222));
                Assert.That(servers[1]["ssh"]?["user"]?.Value<String>(),      Is.EqualTo("time"));
                Assert.That(servers[1]["ssh"]?["hostKeyPins"]?.Values<String>(), Is.EqualTo(new[] { AHostKey }));

            });

        }

        #endregion

        #region AKeyOfSSHIsRefusedWhereNoServerGoesOverSSH()

        /// <summary>
        /// A list of SSH for a group whose servers all go over TLS changes
        /// nothing and is refused: a host key or a CA first, as 2.1 refuses
        /// those variables outside NTSSSH.
        /// </summary>
        [Test]
        public async Task AKeyOfSSHIsRefusedWhereNoServerGoesOverSSH()
        {

            var port    = await Change("ntske.legal.sshPorts",             "2222");
            var user    = await Change("ntske.legal.sshUserNames",         "time");

            Assert.Multiple(() => {
                Assert.That((port, user),  Is.EqualTo((OCPP16.ConfigurationStatus.Rejected, OCPP16.ConfigurationStatus.Rejected)));
                Assert.That(OnDisk()?["servers"]?.OfType<JObject>().Where(entry => entry["ssh"] is not null), Is.Empty);
            });

        }

        #endregion

        #region AHostKeyOrACAPutsAServerOverSSH()

        /// <summary>
        /// A host key or a CA pinned on a server over TLS puts it over SSH on a
        /// connection of its own - NTSSSH where it had NTS - and one on a shared
        /// connection on one of its own; Shared puts a server over TLS over SSH
        /// on the shared connection. A Dedicated for a server over TLS is left
        /// alone (as "DNS-over-SSH", section 7.5, has it for name servers).
        /// </summary>
        [Test]
        public async Task AHostKeyOrACAPutsAServerOverSSH()
        {

            var pinned   = await Change("ntske.legal.sshHostKeyPins.1",  AHostKey);
            var withCA   = await Change("ntske.legal.sshHostCAs.2",      AHostCA);
            var modes    = Value("ntp.legal.mode");
            var shared   = await Change("ntske.legal.sshConnection",     "Dedicated,Shared,Dedicated,Shared");
            var after    = Value("ntske.legal.sshConnection");
            var back     = await Change("ntske.legal.sshHostKeyPins.2",  AHostKey);

            var servers  = OnDisk()?["servers"]?.OfType<JObject>().ToArray() ?? [];

            Assert.Multiple(() => {

                Assert.That((pinned, withCA, shared, back),            Is.EqualTo((OCPP16.ConfigurationStatus.Accepted, OCPP16.ConfigurationStatus.Accepted,
                                                                                   OCPP16.ConfigurationStatus.Accepted, OCPP16.ConfigurationStatus.Accepted)));
                Assert.That(modes,                                     Is.EqualTo("NTSSSH,NTSSSH,NTS,NTS"));
                Assert.That(after,                                     Is.EqualTo("Dedicated,Shared,Dedicated,Shared"));
                Assert.That(Value("ntp.legal.mode"),                   Is.EqualTo("NTSSSH,NTSSSH,NTS,NTSSSH"), "Dedicated for a server over TLS was not left alone");

                Assert.That(servers[0]["ssh"]?["hostKeyPins"]?.Values<String>(),         Is.EqualTo(new[] { AHostKey }));
                Assert.That(servers[0]["rootFingerprint"],                               Is.Null, "the root it was pinned to over TLS");
                Assert.That(servers[1]["ssh"]?["connection"],                            Is.Null, "a host key of its own, on the shared connection");
                Assert.That(servers[1]["ssh"]?["hostKeyPins"]?.Values<String>(),         Is.EqualTo(new[] { AHostKey }));
                Assert.That(servers[3]["ssh"]?.ToString(Newtonsoft.Json.Formatting.None), Is.EqualTo("""{"connection":"shared"}"""));

            });

        }

        #endregion

        #region TheSharedConnectionIsAListPerServer()

        /// <summary>
        /// "ntske.&lt;group&gt;.sshConnection" is a list per server of
        /// Dedicated and Shared. A server on a shared connection loses its pins
        /// and is left alone by the lists of a connection of its own - its port,
        /// its user, what a mismatch comes to.
        /// </summary>
        [Test]
        public async Task TheSharedConnectionIsAListPerServer()
        {

            foreach (var n in new[] { 1, 2, 3, 4 })
                await Change($"ntske.legal.sshHostKeyPins.{n}", AHostKey);

            var shared   = await Change("ntske.legal.sshConnection", "SHARED,dedicated");
            var notBool  = await Change("ntske.legal.sshConnection", "yes");
            var ports    = await Change("ntske.legal.sshPorts",             "2200");
            var record   = await Change("ntske.legal.onPinMismatch",        "Record");

            var servers  = OnDisk()?["servers"]?.OfType<JObject>().ToArray() ?? [];

            Assert.Multiple(() => {

                Assert.That((shared, notBool, ports, record),         Is.EqualTo((OCPP16.ConfigurationStatus.Accepted, OCPP16.ConfigurationStatus.Rejected,
                                                                                  OCPP16.ConfigurationStatus.Accepted, OCPP16.ConfigurationStatus.Accepted)));

                Assert.That(Value("ntske.legal.sshConnection"), Is.EqualTo("Shared,Dedicated,Dedicated,Dedicated"));
                Assert.That(Value("ntske.legal.sshHostKeyPins.1"),     Is.EqualTo(""),  "a pin of its own, on a shared connection");
                Assert.That(Value("ntske.legal.sshPorts"),             Is.EqualTo("22,2200,2200,2200"));
                Assert.That(Value("ntske.legal.onPinMismatch"),        Does.StartWith("Refuse,Record"));

                Assert.That(servers[0]["ssh"]?.ToString(Newtonsoft.Json.Formatting.None), Is.EqualTo("""{"connection":"shared"}"""));
                Assert.That(servers[1]["ssh"]?["port"]?.Value<Int32>(),        Is.EqualTo(2200));

            });

        }

        #endregion

        #region TheClientKeyIsACommonKeyAndReadOnly()

        /// <summary>
        /// "ntske.sshClientPublicKey" is the key the node signs in with at the
        /// SSH servers of its time servers, made at the first read and the same
        /// at every read after it: one for every group, and read-only.
        /// </summary>
        [Test]
        public async Task TheClientKeyIsACommonKeyAndReadOnly()
        {

            var listed   = Keys.Keys.ToArray();
            var key      = Keys.Get("NTSKE.SSHCLIENTPUBLICKEY");
            var again    = Value("ntske.sshClientPublicKey");
            var change   = await Change("ntske.sshClientPublicKey", "ssh-ed25519 AAAAC3NzaC1lZDI1NTE5AAAAIOther other@example");

            Assert.Multiple(() => {
                Assert.That(listed,                Does.Contain("ntske.sshClientPublicKey"));
                Assert.That(key?.Key,              Is.EqualTo("ntske.sshClientPublicKey"),  "named as the paper writes it");
                Assert.That(key?.AccessRights,     Is.EqualTo(OCPP16.AccessRights.ReadOnly));
                Assert.That(key?.Value,            Does.StartWith("ssh-ed25519 "));
                Assert.That(again,                 Is.EqualTo(key?.Value));
                Assert.That(change,                Is.EqualTo(OCPP16.ConfigurationStatus.Rejected));
            });

        }

        #endregion

        #region ANewServerGoesAsTheLastOneGoes()

        /// <summary>
        /// A server added by the list of servers makes its key exchange as the
        /// last one makes it: over SSH, at its port, believing host certificates
        /// of its CAs - but pinned to none of its host keys.
        /// </summary>
        [Test]
        public async Task ANewServerGoesAsTheLastOneGoes()
        {

            await Change("ntske.legal.sshHostKeyPins.4",  AHostKey);
            await Change("ntske.legal.sshPorts",          "2222");
            await Change("ntske.legal.sshHostCAs.4",      AHostCA);

            var grown  = await Change("ntp.legal.servers", "ptbtime1.example.invalid,ptbtime2.example.invalid,ptbtime3.example.invalid,ptbtime4.example.invalid,ptbtime5.example.invalid");

            Assert.Multiple(() => {
                Assert.That(grown,                                 Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(Value("ntp.legal.mode"),               Is.EqualTo("NTS,NTS,NTS,NTSSSH,NTSSSH"));
                Assert.That(Value("ntske.legal.sshPorts"),         Is.EqualTo("22,22,22,2222,2222"));
                Assert.That(Value("ntske.legal.sshHostCAs.5"),     Is.EqualTo(AHostCA));
                Assert.That(Value("ntske.legal.sshHostKeyPins.5"), Is.EqualTo(""),  "the new server took the last one's host key");
            });

        }

        #endregion

        #region ANewServerAfterOneHeldToItsHostKeyGoesOverTLS()

        /// <summary>
        /// A server added after one over SSH held to its host key alone has
        /// nothing to be held to over SSH - it does not take the last one's
        /// host key - and goes over TLS, as a new server goes, until its own
        /// keys say otherwise.
        /// </summary>
        [Test]
        public async Task ANewServerAfterOneHeldToItsHostKeyGoesOverTLS()
        {

            await Change("ntske.legal.sshHostKeyPins.4",  AHostKey);
            await Change("ntske.legal.sshPorts",          "2222");
            await Change("ntske.legal.onPinMismatch",     ",,,Record");

            var grown  = await Change("ntp.legal.servers", "ptbtime1.example.invalid,ptbtime2.example.invalid,ptbtime3.example.invalid,ptbtime4.example.invalid,ptbtime5.example.invalid");
            var fifth  = OnDisk()?["servers"]?[4];

            Assert.Multiple(() => {
                Assert.That(grown,                                 Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(Value("ntp.legal.mode"),               Is.EqualTo("NTS,NTS,NTS,NTSSSH,NTS"));
                Assert.That(fifth?["ssh"],                         Is.Null);
                Assert.That(fifth?["onMismatch"],                  Is.Null, "what a mismatch comes to, with nothing to mismatch");
            });

        }

        #endregion

        #region TheReportingThresholdIsTheCommonKey()

        /// <summary>
        /// "ntp.timeAdjustmentReportingThreshold" is ClockCtrlr's threshold and
        /// so the legal group's: five seconds where nothing says otherwise,
        /// changed as 2.1 changes it, and emptied for never.
        /// </summary>
        [Test]
        public async Task TheReportingThresholdIsTheCommonKey()
        {

            var listed  = Keys.Keys.ToArray();
            var five    = Value("NTP.TIMEADJUSTMENTREPORTINGTHRESHOLD");
            var named   = Keys.Get("NTP.TIMEADJUSTMENTREPORTINGTHRESHOLD")?.Key;

            var nine    = await Change("ntp.timeAdjustmentReportingThreshold", " 9 ");
            var nineOn  = OnDisk()?["offsetReportingThresholdSeconds"]?.Value<Int32>();

            var zero    = await Change("ntp.timeAdjustmentReportingThreshold", "0");
            var never   = await Change("ntp.timeAdjustmentReportingThreshold", "");

            Assert.Multiple(() => {

                Assert.That(listed,  Does.Contain("ntp.timeAdjustmentReportingThreshold"));
                Assert.That(five,    Is.EqualTo("5"));
                Assert.That(named,   Is.EqualTo("ntp.timeAdjustmentReportingThreshold"),  "named as the paper writes it");

                Assert.That(nine,    Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(nineOn,  Is.EqualTo(9));
                Assert.That(zero,    Is.EqualTo(OCPP16.ConfigurationStatus.Rejected));
                Assert.That(never,   Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(Value("ntp.timeAdjustmentReportingThreshold"),  Is.EqualTo(""));
                Assert.That(station!.Node.LegalTime.OffsetReportingThreshold,    Is.Null);

            });

        }

        #endregion


        #region (private) OnDisk()

        private JObject? OnDisk()

            => JObject.Parse(File.ReadAllText(station!.Node.ConfigFile.Path))["nts"]?["groups"]?["legal"] as JObject;

        #endregion

        #region (private static) Configuration()

        private static JObject Configuration()
        {

            var configuration = TestNodes.Offline;

            configuration["nts"] = JObject.Parse($$"""
                                       { "groups": {
                                           "legal": { "enabled": false, "minServers": 2, "checkEverySeconds": 900, "legalTimeAuthority": "PTB",
                                                      "servers": [
                                                          { "id": "ptb-a", "hostname": "ptbtime1.example.invalid", "priority": 1,
                                                            "rootFingerprint": "{{ARoot}}", "onMismatch": "record", "trustOnFirstUse": "certificate" },
                                                          "ptbtime2.example.invalid",
                                                          { "hostname": "ptbtime3.example.invalid", "ntsKEPort": 4461 },
                                                          { "hostname": "ptbtime4.example.invalid", "ntsKEPort": 4462, "enabled": false } ] },
                                           "local": { "enabled": false, "servers": [ "lc1.example.invalid" ] } } }
                                       """);

            return configuration;

        }

        #endregion

    }

}
