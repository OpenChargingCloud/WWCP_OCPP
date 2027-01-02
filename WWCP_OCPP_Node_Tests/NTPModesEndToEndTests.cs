/*
 * Copyright (c) 2014-2027 GraphDefined GmbH <achim.friedland@graphdefined.com>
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

using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using NUnit.Framework;

using Org.BouncyCastle.Asn1.Sec;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.X509;

using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.DNS;
using org.GraphDefined.Vanaheimr.Hermod.SSH;
using org.GraphDefined.Vanaheimr.Norn.NTS;
using org.GraphDefined.Vanaheimr.Norn.NTPv5;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Certificates;
using cloud.charging.open.protocols.WWCP.Node.Configuration;
using cloud.charging.open.protocols.WWCP.Node.TestKit;

using OCPP16       = cloud.charging.open.protocols.OCPPv1_6;
using OCPP21       = cloud.charging.open.protocols.OCPPv2_1;
using BCBigInteger = Org.BouncyCastle.Math.BigInteger;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node.Tests
{

    /// <summary>
    /// The modes of the white paper "Secure Time Synchronization" without NTS,
    /// from the CSMS to the time: NTPSSH (section 10 of "NTS Key Establishment
    /// over SSH"), NTPTLS (section 6, after BSI TR-03109-5) and NTP - each set
    /// through the OCPP Device Model, and the station's next check of the time
    /// answered by a server of Norn's own in that mode, in the versions of NTP
    /// that Versions names.
    /// </summary>
    /// <remarks>
    /// The servers are on the loopback interface. Each serves the one way the
    /// test asks for, and counts what it served: a time over SSH from a server
    /// that answers nothing plain over UDP, NTP over TLS from one whose UDP port
    /// nobody is told, and no key exchange anywhere.
    /// </remarks>
    [TestFixture]
    [NonParallelizable]
    public class NTPModesEndToEndTests
    {

        #region Data

        private static readonly DomainName  tlsName  = DomainName.Parse("ntptls.test");

        private static readonly IPPort      keyPort  = FindFreeTCPPort();
        private static readonly IPPort      sshPort  = FindFreeTCPPort();
        private static readonly IPPort      tlsPort  = FindFreeTCPPort();
        private static readonly IPPort      ntpPort  = FindFreeUDPPort();

        private String      directory  = "";
        private WWCPNode?   node;
        private NTSServer?  server;

        #endregion

        #region SetUp / TearDown

        [SetUp]
        public void SetUp()
        {

            directory = Path.Combine(Path.GetTempPath(), "ntpmodes-" + Guid.NewGuid().ToString("N")[..12]);
            Directory.CreateDirectory(directory);

            var configFile = Path.Combine(directory, WWCPConfigFile.DefaultFileName);

            // A legal group that is never asked, and a local one of one server
            // by NTS over TLS, at a port nobody listens on - until the CSMS
            // says otherwise.
            File.WriteAllText(configFile, $$"""
                { "nts": { "groups": {
                    "legal": { "enabled": false, "servers": [ { "id": "ptb", "hostname": "ptbtime1.example.invalid" } ] },
                    "local": { "enabled": true, "minServers": 1,
                               "servers": [ { "id": "time", "hostname": "127.0.0.1", "ntsKEPort": {{keyPort}}, "ntpPort": {{ntpPort}} } ] }
                } } }
                """);

            // Name servers nobody listens to, which know the name of the smart
            // meter gateway of the test, and nothing else.
            var dns = new DNSClient(IPv4Address.Localhost, IPPort.Parse(9), QueryTimeout: TimeSpan.FromSeconds(1));

            dns.DNSCache.Add      (DNSServiceName.Parse(tlsName.ToString()), new A(tlsName, DNSQueryClasses.IN, TimeSpan.FromHours(1), IPv4Address.Localhost));
            dns.DNSCache.AddNoData(DNSServiceName.Parse(tlsName.ToString()), DNSResourceRecordTypes.AAAA, TimeSpan.FromHours(1));

            node = new WWCPNode(
                       HTTPPort:          TestPorts.Free(),
                       AccountsPath:      Path.Combine(directory, "accounts"),
                       ConfigFile:        new WWCPConfigFile(configFile),
                       CertificatesPath:  Path.Combine(directory, "certificates"),
                       DNSClient:         dns,
                       LogToConsole:      false,
                       BridgeDebugLog:    false
                   );

        }

        [TearDown]
        public async Task TearDown()
        {

            if (server is not null)
                await server.DisposeAsync();

            if (node is not null)
                await node.DisposeAsync();

            try { Directory.Delete(directory, recursive: true); } catch { }

        }

        #endregion


        #region ACSMSSwitchesATimeServerToNTPSSH()

        /// <summary>
        /// Mode NTPSSH, its SSH port and its host key in one SetVariables
        /// request: the next check of the time asks in a channel of NTP over
        /// SSH, signed in as "ntp", and never over UDP - the server answers
        /// nothing plain there, and makes no key exchange.
        /// </summary>
        [Test]
        public async Task ACSMSSwitchesATimeServerToNTPSSH()
        {

            var model      = new NTSDeviceModel(node!, Log: null);
            var clientKey  = model.ClientValue("time", "SSHClientPublicKey");

            server         = await StartOverSSH(clientKey!);

            var hostKey    = SshFingerprint.Sha256(server.SSHHostKeys[0].PublicKeyBlob);

            var before     = await node!.SyncTimeAsync(node.NTSGroupOf("local")!);

            var results    = await Set(model, "time",
                                       ("SSHHostKeyPins", hostKey),
                                       ("SSHPort",        sshPort.ToString()),
                                       ("Mode",           "NTPSSH"));

            var after      = await node.SyncTimeAsync(node.NTSGroupOf("local")!);
            var metrics    = server.Metrics;

            // What has no meaning without a key exchange, or over SSH.
            var keyPort16  = await Set(model, "time", ("NTSKEServerPort", "4460"));
            var aead       = await Set(model, "time", ("AEADAlgorithm",   "AES-SIV-CMAC-256"));
            var udpPort    = await Set(model, "time", ("ServerPort",      ntpPort.ToString()));

            Assert.Multiple(() => {

                Assert.That(before.Value<Boolean>("ok"),                               Is.False, "a server nobody listens for answered");

                Assert.That(results.Select(result => result.AttributeStatus),          Is.All.EqualTo(OCPP21.SetVariableStatus.Accepted),
                            String.Join(" | ", results.Select(result => result.AttributeStatusInfo?.AdditionalInfo)));

                Assert.That(after.Value<Boolean>("ok"),                                Is.True,  after.ToString());
                Assert.That(model.ClientValue("time", "Mode"),                         Is.EqualTo("NTPSSH"));
                Assert.That(model.ClientValue("time", "Versions"),                     Is.EqualTo("v4"));
                Assert.That(model.ClientValue("time", "SSHUserName"),                  Is.EqualTo("ntp"),  "the usual user of NTP over SSH");
                Assert.That(model.ClientValue("time", "SSHHostKeyFingerprint"),        Is.EqualTo(hostKey));
                Assert.That(model.ClientValue("time", "Problem"),                      Is.EqualTo("false"));

                Assert.That(metrics.NTPOverSSHChannelsOpened,                          Is.GreaterThan(0));
                Assert.That(metrics.NTPOverSSHRequestsReceived,                        Is.GreaterThan(0));
                Assert.That(metrics.NTPPlainRequestsIgnored,                           Is.Zero,  "asked over UDP");
                Assert.That(metrics.NTSKEResponsesSent,                                Is.Zero,  "a key exchange");

                Assert.That(keyPort16.Single().AttributeStatus,                        Is.EqualTo(OCPP21.SetVariableStatus.Rejected));
                Assert.That(keyPort16.Single().AttributeStatusInfo?.AdditionalInfo,    Does.Contain("does not apply in the mode NTPSSH"));
                Assert.That(aead.     Single().AttributeStatus,                        Is.EqualTo(OCPP21.SetVariableStatus.Rejected));
                Assert.That(udpPort.  Single().AttributeStatus,                        Is.EqualTo(OCPP21.SetVariableStatus.Rejected));

            });

        }

        #endregion

        #region NTPOverSSHChangesToNTPv5Where_v5v4_SaysSo()

        /// <summary>
        /// Versions "v5,v4" in mode NTPSSH: the first check asks in NTPv4 and
        /// offers NTPv5 inside the channel; the server, which speaks the draft,
        /// echoes the offer, and the next check is NTPv5.
        /// </summary>
        [Test]
        public async Task NTPOverSSHChangesToNTPv5Where_v5v4_SaysSo()
        {

            var model      = new NTSDeviceModel(node!, Log: null);

            server         = await StartOverSSH(model.ClientValue("time", "SSHClientPublicKey")!, NTPv5Support.Draft);

            var results    = await Set(model, "time",
                                       ("SSHHostKeyPins", SshFingerprint.Sha256(server.SSHHostKeys[0].PublicKeyBlob)),
                                       ("SSHPort",        sshPort.ToString()),
                                       ("Versions",       "v5,v4"),
                                       ("Mode",           "NTPSSH"));

            var unasked    = model.ClientValue("time", "NegotiatedVersion");
            var first      = await node!.SyncTimeAsync(node.NTSGroupOf("local")!);
            var afterFirst = server.Metrics;
            var spokeFirst = model.ClientValue("time", "NegotiatedVersion");
            var second     = await node.SyncTimeAsync(node.NTSGroupOf("local")!);
            var afterBoth  = await Settled(served => served.NTPv5ResponsesSent > 0);

            Assert.Multiple(() => {

                Assert.That(results.Select(result => result.AttributeStatus),          Is.All.EqualTo(OCPP21.SetVariableStatus.Accepted),
                            String.Join(" | ", results.Select(result => result.AttributeStatusInfo?.AdditionalInfo)));

                Assert.That(first. Value<Boolean>("ok"),                               Is.True,  first. ToString());
                Assert.That(second.Value<Boolean>("ok"),                               Is.True,  second.ToString());

                Assert.That(model.ClientValue("time", "Versions"),                     Is.EqualTo("v5,v4"));
                Assert.That(afterFirst.NTPv5RequestsReceived,                          Is.Zero,  "NTPv5 before the server said it speaks it");
                Assert.That(afterBoth. NTPv5ResponsesSent,                             Is.GreaterThan(0));

                // The version of its last answer, as without NTS no key exchange agrees on one.
                Assert.That(unasked,                                                   Is.Empty.Or.Null, "a version before an answer");
                Assert.That(spokeFirst,                                                Is.EqualTo("v4"), "NTPv4 offering NTPv5");
                Assert.That(model.ClientValue("time", "NegotiatedVersion"),            Is.EqualTo("v5"), "NTPv5 after the echo");

            });

        }

        #endregion

        #region ACSMSSwitchesATimeServerToNTP()

        /// <summary>
        /// Mode NTP, its port and Versions "v5": the next check asks over UDP
        /// in NTPv5, without a key exchange. A certificate pin has no meaning
        /// in it.
        /// </summary>
        [Test]
        public async Task ACSMSSwitchesATimeServerToNTP()
        {

            var model    = new NTSDeviceModel(node!, Log: null);

            server       = new NTSServer(NTSKEPort:           keyPort,
                                         NTSPort:             ntpPort,
                                         MasterKeysFilePath:  null,
                                         NTSKEOverTLS:        false,
                                         NTPv5:               NTPv5Support.Draft);

            await server.Start();

            var results  = await Set(model, "time",
                                     ("ServerPort",  ntpPort.ToString()),
                                     ("Versions",    "v5"),
                                     ("Mode",        "NTP"));

            var after    = await node!.SyncTimeAsync(node.NTSGroupOf("local")!);
            var metrics  = await Settled(served => served.NTPv5ResponsesSent > 0);

            var pin      = await Set(model, "time", ("CertificatePins", new String('a', 64)));

            Assert.Multiple(() => {

                Assert.That(results.Select(result => result.AttributeStatus),          Is.All.EqualTo(OCPP21.SetVariableStatus.Accepted),
                            String.Join(" | ", results.Select(result => result.AttributeStatusInfo?.AdditionalInfo)));

                Assert.That(after.Value<Boolean>("ok"),                                Is.True,  after.ToString());
                Assert.That(model.ClientValue("time", "Mode"),                         Is.EqualTo("NTP"));
                Assert.That(model.ClientValue("time", "Versions"),                     Is.EqualTo("v5"));
                Assert.That(model.ClientValue("time", "NegotiatedVersion"),            Is.EqualTo("v5"));

                Assert.That(metrics.NTPv5ResponsesSent,                                Is.GreaterThan(0));
                Assert.That(metrics.NTPv5AuthenticatedResponsesSent,                   Is.Zero);
                Assert.That(metrics.NTSKEResponsesSent,                                Is.Zero,  "a key exchange");

                Assert.That(pin.Single().AttributeStatus,                              Is.EqualTo(OCPP21.SetVariableStatus.Rejected));
                Assert.That(pin.Single().AttributeStatusInfo?.AdditionalInfo,          Does.Contain("does not apply in the mode NTP"));

            });

        }

        #endregion

        #region TheLegalGroupNeverAsksInModeNTP()

        /// <summary>
        /// A client of the legal group is never switched to NTP - the white paper
        /// "Secure Time Synchronization", section 3.2.4: "Clients of the legal
        /// group MUST NOT use NTP" - nor to NTPv4, which is no mode at all.
        /// </summary>
        [Test]
        public async Task TheLegalGroupNeverAsksInModeNTP()
        {

            var model    = new NTSDeviceModel(node!, Log: null);

            var ntp      = await Set(model, "ptb", ("Mode", "NTP"));
            var ntpv4    = await Set(model, "ptb", ("Mode", "NTPv4"));
            var local    = await Set(model, "time", ("Mode", "NTP"));

            Assert.Multiple(() => {
                Assert.That(ntp.  Single().AttributeStatus,                            Is.EqualTo(OCPP21.SetVariableStatus.Rejected));
                Assert.That(ntp.  Single().AttributeStatusInfo?.AdditionalInfo,        Does.Contain("never asks a server in mode NTP"));
                Assert.That(ntpv4.Single().AttributeStatus,                            Is.EqualTo(OCPP21.SetVariableStatus.Rejected));
                Assert.That(model.ClientValue("ptb", "Mode"),                          Is.EqualTo("NTS"));
                Assert.That(local.Single().AttributeStatus,                            Is.EqualTo(OCPP21.SetVariableStatus.Accepted), "the local group may");
            });

        }

        #endregion

        #region ACSMSSwitchesATimeServerToNTPTLS()

        /// <summary>
        /// Mode NTPTLS, the name of the smart meter gateway and its port: the
        /// next check asks NTPv4 over TLS, the gateway's certificate judged as
        /// every time server's is - chained to a root the station trusts, for
        /// the name it was asked under. Versions "v5" then asks in NTPv5 behind
        /// its length (section 6.1 of the paper), in the same mode. The verdict
        /// of the handshake, the root its chain ended at and since when the
        /// gateway is believed are read as a CSMS reads them.
        /// </summary>
        [Test]
        public async Task ACSMSSwitchesATimeServerToNTPTLS()
        {

            using var ca    = CA("NTP over TLS Test CA");
            using var key   = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            using var leaf  = Leaf(tlsName.Trimmed, ca, key);

            var parameters  = key.ExportParameters(includePrivateParameters: true);

            server          = new NTSServer(NTSKEPort:           keyPort,
                                            NTSPort:             ntpPort,
                                            MasterKeysFilePath:  null,
                                            TLSCertificate:      new X509CertificateParser().ReadCertificate(leaf.RawData),
                                            TLSPrivateKey:       new ECPrivateKeyParameters("ECDSA", new BCBigInteger(1, parameters.D), SecObjectIdentifiers.SecP256r1),
                                            NTSKEOverTLS:        false,
                                            PlainNTP:            false,
                                            NTPv5:               NTPv5Support.Draft,
                                            NTPOverTLSPort:      tlsPort);

            await server.Start();

            Assert.That(node!.Certificates.Import(System.Text.Encoding.ASCII.GetBytes(ca.ExportCertificatePem()),
                                                  CertificateKind.TLSRoot, null, "NTP over TLS Test CA", out _, out var error),
                        Is.True,
                        error);

            var model    = new NTSDeviceModel(node, Log: null);

            var results  = await Set(model, "time",
                                     ("ServerURL",   tlsName.Trimmed),
                                     ("ServerPort",  tlsPort.ToString()),
                                     ("Mode",        "NTPTLS"));

            var after    = await node.SyncTimeAsync(node.NTSGroupOf("local")!);
            var metrics  = await Settled(served => served.NTPOverTLSResponsesSent > 0);

            var v5       = await Set(model, "time", ("Versions", "v5"));
            var inV5     = await node.SyncTimeAsync(node.NTSGroupOf("local")!);
            var answered = (await Settled(served => served.NTPv5ResponsesSent > metrics.NTPv5ResponsesSent)).NTPv5ResponsesSent;

            Assert.Multiple(() => {

                Assert.That(results.Select(result => result.AttributeStatus),          Is.All.EqualTo(OCPP21.SetVariableStatus.Accepted),
                            String.Join(" | ", results.Select(result => result.AttributeStatusInfo?.AdditionalInfo)));

                Assert.That(after.Value<Boolean>("ok"),                                Is.True,  after.ToString());
                Assert.That(model.ClientValue("time", "Mode"),                         Is.EqualTo("NTPTLS"));
                Assert.That(model.ClientValue("time", "ServerPort"),                   Is.EqualTo(tlsPort.ToString()));
                Assert.That(model.ClientValue("time", "CertificateStatus"),            Is.EqualTo("Accepted"));
                Assert.That(model.ClientValue("time", "RootFingerprint"),              Is.EqualTo(CertificateEntry.ThumbprintOf(ca)));
                Assert.That(model.ClientValue("time", "KnownSince"),                   Does.Match(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d{3}Z$"));
                Assert.That(model.ClientValue("time", "Problem"),                      Is.EqualTo("false"));

                Assert.That(metrics.NTPOverTLSResponsesSent,                           Is.GreaterThan(0));
                Assert.That(metrics.NTSKEResponsesSent,                                Is.Zero,  "a key exchange");

                Assert.That(v5.Single().AttributeStatus,                               Is.EqualTo(OCPP21.SetVariableStatus.Accepted), v5.Single().AttributeStatusInfo?.AdditionalInfo);
                Assert.That(inV5.Value<Boolean>("ok"),                                 Is.True,  inV5.ToString());
                Assert.That(answered,                                                  Is.GreaterThan(metrics.NTPv5ResponsesSent), "no NTPv5 over TLS");

            });

        }

        #endregion

        #region AGatewayWhoseCertificateNoRootVouchesForIsNoTime()

        /// <summary>
        /// The same gateway, without its CA among the station's roots: refused,
        /// and never asked another way instead - Untrusted to a CSMS, which reads
        /// no root it ended at and nothing it was believed with.
        /// </summary>
        [Test]
        public async Task AGatewayWhoseCertificateNoRootVouchesForIsNoTime()
        {

            using var ca    = CA("NTP over TLS Test CA");
            using var key   = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            using var leaf  = Leaf(tlsName.Trimmed, ca, key);

            var parameters  = key.ExportParameters(includePrivateParameters: true);

            server          = new NTSServer(NTSKEPort:           keyPort,
                                            NTSPort:             ntpPort,
                                            MasterKeysFilePath:  null,
                                            TLSCertificate:      new X509CertificateParser().ReadCertificate(leaf.RawData),
                                            TLSPrivateKey:       new ECPrivateKeyParameters("ECDSA", new BCBigInteger(1, parameters.D), SecObjectIdentifiers.SecP256r1),
                                            NTSKEOverTLS:        false,
                                            NTPOverTLSPort:      tlsPort);

            await server.Start();

            var model    = new NTSDeviceModel(node!, Log: null);

            await Set(model, "time",
                      ("ServerURL",   tlsName.Trimmed),
                      ("ServerPort",  tlsPort.ToString()),
                      ("Mode",        "NTPTLS"));

            var after    = await node!.SyncTimeAsync(node.NTSGroupOf("local")!);
            var metrics  = server.Metrics;

            Assert.Multiple(() => {
                Assert.That(after.Value<Boolean>("ok"),                                Is.False, after.ToString());
                Assert.That(metrics.NTPOverTLSResponsesSent,                           Is.Zero);
                Assert.That(metrics.NTPRequestsReceived,                               Is.Zero,  "asked over UDP instead");
                Assert.That(model.ClientValue("time", "CertificateStatus"),            Is.EqualTo("Untrusted"));
                Assert.That(model.ClientValue("time", "Problem"),                      Is.EqualTo("true"));
                Assert.That(model.ClientValue("time", "RootFingerprint"),              Is.EqualTo(""));
                Assert.That(model.ClientValue("time", "KnownSince"),                   Is.EqualTo(""));
            });

        }

        #endregion

        #region AServerSwitchesBetweenTheModesAndLeavesBehindWhatDoesNotApply()

        /// <summary>
        /// From NTSSSH to NTPTLS: what only SSH had goes. The earlier names of the
        /// paper - NTSv4SSH, NTPv4TLS - are no modes any more ("The old values are
        /// no longer accepted", STS 3.2.4). The valuesList offers every mode.
        /// </summary>
        [Test]
        public async Task AServerSwitchesBetweenTheModesAndLeavesBehindWhatDoesNotApply()
        {

            var model   = new NTSDeviceModel(node!, Log: null);

            var ssh     = await Set(model, "time", ("Mode", "NTSSSH"), ("SSHPort", sshPort.ToString()), ("SSHHostCAs", "SHA256:" + new String('A', 43)));
            var nowSSH  = model.ClientValue("time", "Mode");

            var tls     = await Set(model, "time", ("Mode", "NTPTLS"));
            var nowTLS  = model.ClientValue("time", "Mode");

            var earlier = await Set(model, "time", ("Mode", "NTSv4SSH"));

            var mode    = OCPP21.NTPController.AllOf(model).
                                 OfType<OCPP21.NTPClientController>().
                                 First(controller => controller.Instance == "time").
                                 VariableConfigs.
                                 First(variable => variable.Name == "Mode");

            Assert.Multiple(() => {
                Assert.That(ssh.Select(result => result.AttributeStatus),              Is.All.EqualTo(OCPP21.SetVariableStatus.Accepted),
                            String.Join(" | ", ssh.Select(result => result.AttributeStatusInfo?.AdditionalInfo)));
                Assert.That(nowSSH,                                                    Is.EqualTo("NTSSSH"));
                Assert.That(tls.Single().AttributeStatus,                              Is.EqualTo(OCPP21.SetVariableStatus.Accepted), tls.Single().AttributeStatusInfo?.AdditionalInfo);
                Assert.That(nowTLS,                                                    Is.EqualTo("NTPTLS"));
                Assert.That(model.ClientValue("time", "SSHPort"),                      Is.EqualTo(NTSServerSSH.DefaultPort.ToString()), "SSH left behind");
                Assert.That(model.ClientValue("time", "ServerPort"),                   Is.EqualTo("443"), "the port of NTP over TLS");
                Assert.That(earlier.Single().AttributeStatus,                          Is.EqualTo(OCPP21.SetVariableStatus.Rejected), "an earlier name");
                Assert.That(mode.Characteristics?.ValuesList,                  Is.EqualTo(new[] { "NTP", "NTS", "NTSSSH", "NTPTLS", "NTPSSH" }));
            });

        }

        #endregion


        #region ACentralSystemOfOCPP16SwitchesATimeServerToNTPSSH()

        /// <summary>
        /// The same through the configuration keys of OCPP 1.6, one key at a
        /// time: the first server's host key, which puts it over SSH,
        /// "ntp.local.mode" NTPSSH, which keeps it, then the SSH port and
        /// "ntp.local.versions" - read back as the paper writes them; a port
        /// of NTS-KE applies to no server of the group now, and is refused.
        /// </summary>
        [Test]
        public async Task ACentralSystemOfOCPP16SwitchesATimeServerToNTPSSH()
        {

            var model      = new NTSDeviceModel(node!, Log: null);
            OCPP16.CP.IConfigurationKeySource keys = model;

            server         = await StartOverSSH(keys.Get("ntske.sshClientPublicKey")?.Value!, NTPv5Support.Draft);

            var hostKey    = SshFingerprint.Sha256(server.SSHHostKeys[0].PublicKeyBlob);

            var pin        = await keys.ChangeAsync("ntske.local.sshHostKeyPins.1", hostKey,            "CS-16");
            var mode       = await keys.ChangeAsync("ntp.local.mode",               "NTPSSH",           "CS-16");
            var port       = await keys.ChangeAsync("ntske.local.sshPorts",         sshPort.ToString(), "CS-16");
            var versions   = await keys.ChangeAsync("ntp.local.versions",           "v5 v4",            "CS-16");
            var keyPorts   = await keys.ChangeAsync("ntske.local.ports",            "4460",             "CS-16");

            var after      = await node!.SyncTimeAsync(node.NTSGroupOf("local")!);
            var negotiated = keys.Get("ntp.local.negotiatedVersion")?.Value;

            // A list of user names that names none: the user of each server's
            // mode, "ntp" in NTPSSH - not the "ntske" of NTSSSH.
            var users      = await keys.ChangeAsync("ntske.local.sshUserNames",     "",                 "CS-16");
            var again      = await node.SyncTimeAsync(node.NTSGroupOf("local")!);

            Assert.Multiple(() => {

                Assert.That((mode, port, pin, versions),                               Is.EqualTo((OCPP16.ConfigurationStatus.Accepted, OCPP16.ConfigurationStatus.Accepted,
                                                                                                   OCPP16.ConfigurationStatus.Accepted, OCPP16.ConfigurationStatus.Accepted)));
                Assert.That(keyPorts,                                                  Is.EqualTo(OCPP16.ConfigurationStatus.Rejected), "a port of NTS-KE in NTPSSH");

                Assert.That(after.Value<Boolean>("ok"),                                Is.True,  after.ToString());
                Assert.That(keys.Get("ntp.local.mode")?.Value,                         Is.EqualTo("NTPSSH"));
                Assert.That(keys.Get("ntp.local.versions")?.Value,                     Is.EqualTo("v5 v4"));
                Assert.That(keys.Get("ntske.local.sshUserNames")?.Value,               Is.EqualTo("ntp"));
                Assert.That(server.Metrics.NTPOverSSHRequestsReceived,                 Is.GreaterThan(0));
                Assert.That(negotiated,                                                Is.EqualTo("v4"), "NTPv4 offering NTPv5, before the echo");

                Assert.That(users,                                                     Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(model.ClientValue("time", "SSHUserName"),                  Is.EqualTo("ntp"), "the user of NTPSSH");
                Assert.That(again.Value<Boolean>("ok"),                                Is.True,  again.ToString());

            });

        }

        #endregion


        #region (private) Settled(Served)

        /// <summary>
        /// The server's counters once they show what was served, or as they
        /// are after five seconds - for the assertion to judge.
        /// </summary>
        /// <remarks>
        /// The server counts a response after it has sent it, so the station
        /// may have read the answer and finished its check of the time before
        /// the count is in: in a Nightly on Linux, the station had spoken
        /// NTPv5 over SSH and the server had counted no NTPv5 response yet.
        /// Norn's own tests read these counters the same way (Settled.Until).
        /// </remarks>
        private async Task<NTSServerMetrics> Settled(Func<NTSServerMetrics, Boolean> Served)
        {

            var watch    = System.Diagnostics.Stopwatch.StartNew();
            var metrics  = server!.Metrics;

            while (!Served(metrics) && watch.Elapsed < TimeSpan.FromSeconds(5))
            {
                await Task.Delay(10);
                metrics = server.Metrics;
            }

            return metrics;

        }

        #endregion

        #region (private) StartOverSSH(ClientKey, NTPv5 = Disabled)

        /// <summary>
        /// A server of NTP over SSH that lets the station's key in, answers
        /// nothing plain over UDP and makes no key exchange over TLS.
        /// </summary>
        private static async Task<NTSServer> StartOverSSH(String        ClientKey,
                                                          NTPv5Support  NTPv5 = NTPv5Support.Disabled)
        {

            var started = new NTSServer(NTSKEPort:           keyPort,
                                        NTSPort:             ntpPort,
                                        MasterKeysFilePath:  null,
                                        SSHPort:             sshPort,
                                        SSHAuthenticator:    SshUserAuthenticator.ForAuthorizedKeys(SshPublicKey.Parse(ClientKey).Blob),
                                        NTSKEOverTLS:        false,
                                        PlainNTP:            false,
                                        NTPv5:               NTPv5,
                                        NTPOverSSH:          true);

            await started.Start();

            return started;

        }

        #endregion

        #region (private static) Set(Model, Client, params Variables)

        /// <summary>
        /// Variables of a server's NTPClientController, set in one ACID request
        /// as the Device Model hands them over.
        /// </summary>
        private static async Task<OCPP21.SetVariableResult[]> Set(NTSDeviceModel                       Model,
                                                                  String                               Client,
                                                                  params (String Name, String Value)[] Variables)
        {

            OCPP21.ComponentConfig[] components = [ new OCPP21.ClockController(Model), .. OCPP21.NTPController.AllOf(Model) ];

            var request = new OCPP21.CSMS.SetVariablesRequest(
                              Destination:           SourceRouting.To(NetworkingNode_Id.Parse("cs")),
                              VariableData:          [.. Variables.Select(variable => new OCPP21.SetVariableData(
                                                                                          Component:       new OCPP21.Component(Name: "NTPClientController", Instance: Client),
                                                                                          Variable:        new OCPP21.Variable (Name: variable.Name),
                                                                                          AttributeValue:  variable.Value
                                                                                      ))],
                              DataConsistencyModel:  OCPP21.DataConsistencyModel.ACID
                          );

            return [.. await OCPP21.DeviceModel.SetVariablesAsync(request,
                                                                  (name, evse) => components.Where(component => String.Equals(component.Name, name, StringComparison.OrdinalIgnoreCase)),
                                                                  default,
                                                                  Model.NewInstance)];

        }

        #endregion

        #region (private static) CA(Name) / Leaf(Name, Issuer, Key)

        private static X509Certificate2 CA(String Name)
        {

            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

            var request = new CertificateRequest($"CN={Name}", key, HashAlgorithmName.SHA256);

            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
            request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));

            return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(365));

        }

        /// <summary>
        /// A certificate for the given name, as a smart meter gateway's: for TLS
        /// servers and time stamping (BSI TR-03109-5, chapter 7).
        /// </summary>
        private static X509Certificate2 Leaf(String            Name,
                                             X509Certificate2  Issuer,
                                             ECDsa             Key)
        {

            var request = new CertificateRequest($"CN={Name}", Key, HashAlgorithmName.SHA256);
            var names   = new SubjectAlternativeNameBuilder();

            names.AddDnsName(Name);

            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
            request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
            request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([ new Oid("1.3.6.1.5.5.7.3.1"), new Oid("1.3.6.1.5.5.7.3.8") ], false));
            request.CertificateExtensions.Add(names.Build());

            return request.Create(Issuer, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(90), Guid.NewGuid().ToByteArray());

        }

        #endregion

        #region (private static) FindFreeTCPPort() / FindFreeUDPPort()

        private static IPPort FindFreeTCPPort()
        {
            using var listener = new TcpListener(System.Net.IPAddress.Loopback, 0);
            listener.Start();
            return IPPort.Parse(((IPEndPoint) listener.LocalEndpoint).Port);
        }

        private static IPPort FindFreeUDPPort()
        {
            using var udpClient = new UdpClient(new IPEndPoint(System.Net.IPAddress.Loopback, 0));
            return IPPort.Parse(((IPEndPoint) udpClient.Client.LocalEndPoint!).Port);
        }

        #endregion

    }

}
