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

using org.GraphDefined.Vanaheimr.Hermod.DNS;

using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Certificates;
using cloud.charging.open.protocols.WWCP.Node.Configuration;

using OCPPv1_6 = cloud.charging.open.protocols.OCPPv1_6;
using OCPPv2_1 = cloud.charging.open.protocols.OCPPv2_1;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// What the CSMS is told of the time servers and the name servers without
    /// asking: the security events of the Secure Time Synchronization white
    /// paper (section 3.2.6), of the Secure DNS white paper (section 3.1.4)
    /// and, for name servers over SSH, of the white paper "DNS-over-SSH"
    /// (section 7.4), of the energy meters' certificates (white paper "Secure
    /// Modbus", section 9.3), and the events of the monitors it set (NTS
    /// concept B.12, SecureDNS concept B.11).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Told through the queue of each OCPP node handed last whose version a
    /// connection is configured for, so that an event outlives an outage and,
    /// where the queue is kept on disk, a restart. A node that connects to no CSMS of
    /// a version queues nothing for it. That matters most for the name
    /// servers, since a CSMS connected to by its name is out of reach precisely
    /// while the names do not resolve.
    /// </para>
    /// <para>
    /// A change made through OCPP is the CSMS's own and is not told back, as
    /// B.12 point 7 says; its monitors are asked all the same, because the
    /// node writes a value the way it keeps it, which need not be the way it
    /// was sent - an IPv6 address short, a port written out. The whole of what
    /// changed is in the log; the techInfo of a security event carries as much
    /// of it as fits. A pin learned on first use is a change of the
    /// configuration by "tofu", and told as such, once: not again as the news
    /// of the handshake it was learned at. A server believed again is in the
    /// log alone.
    /// </para>
    /// <para>
    /// SettingSystemTime is told when a check finds the clock at least the
    /// legal group's threshold off, and again only after a check found it
    /// closer (B.4 point 6): the node does not set its clock, so an offset is
    /// the same offset until something else sets it.
    /// </para>
    /// </remarks>
    public sealed partial class DeviceModelBridge
    {

        #region (private) FollowNTSEvents()

        /// <summary>
        /// Tell the CSMS what the node says of its time servers.
        /// </summary>
        private void FollowNTSEvents()
        {

            node.OnNTSGroupChanged += (group, changes, origin) => {
                if (!ChangeOrigin.IsOCPP(origin))
                    TellCSMS("ReconfigurationOfSecurityParameters",
                             $"nts.groups.{group.Id}: {String.Join("; ", changes)} (by {origin ?? "nobody said"})");
                CheckMonitors();
            };

            node.OnNTSGroupAdded   += (group, origin) => {
                if (!ChangeOrigin.IsOCPP(origin))
                    TellCSMS("ReconfigurationOfSecurityParameters", $"nts.groups.{group.Id} added (by {origin ?? "nobody said"})");
                CheckMonitors();
            };

            node.OnNTSGroupRemoved += (group, origin) => {
                if (!ChangeOrigin.IsOCPP(origin))
                    TellCSMS("ReconfigurationOfSecurityParameters", $"nts.groups.{group.Id} removed (by {origin ?? "nobody said"})");
                CheckMonitors();
            };

            node.OnNTSGroupLimited  += WhenNTSGroupLimited;

            node.OnNTSOffsetReached += WhenNTSOffsetReached;

            node.OnServerNews += (judgement, news) => {

                if (judgement.Service != CertificateUsages.NTS)
                    return;

                switch (news)
                {

                    case ServerNews.Refused:
                        TellCSMS("InvalidTimeServerCertificate",
                                 $"{judgement.Server}: {judgement.Outcome}, certificate {judgement.CertificateFingerprint ?? "none"}, root {judgement.RootFingerprint ?? "none"}");
                        break;

                    case ServerNews.Tolerated:
                    case ServerNews.Recorded:
                        TellCSMS("TimeServerPinMismatchTolerated",
                                 $"{judgement.Server}: {judgement.Outcome}, certificate {judgement.CertificateFingerprint ?? "none"}, root {judgement.RootFingerprint ?? "none"}, " +
                                 $"held to {judgement.HeldTo?.Text ?? "nothing"}");
                        break;

                    case ServerNews.CertificateChanged:
                        TellCSMS("TimeServerCertificateChanged",
                                 $"{judgement.Server}: certificate {judgement.Previously?.Certificate} -> {judgement.CertificateFingerprint}, " +
                                 $"root {judgement.Previously?.Root ?? "unknown"} -> {judgement.RootFingerprint ?? "unknown"}");
                        break;

                }

                CheckMonitors();

            };

            node.OnTimeServerSSHNews += WhenTimeServerSSHNews;

        }

        #endregion

        #region (private) FollowDNSEvents()

        /// <summary>
        /// Tell the CSMS what the node says of its name servers.
        /// </summary>
        private void FollowDNSEvents()
        {

            node.OnDNSConfigurationChanged += (changes, origin) => {
                if (!ChangeOrigin.IsOCPP(origin))
                    TellCSMS("ReconfigurationOfSecurityParameters",
                             $"dns: {String.Join("; ", changes)} (by {origin ?? "nobody said"})",
                             CertificateUsages.DNS);
                CheckMonitors();
            };

            node.OnServerNews += (judgement, news) => {

                if (judgement.Service != CertificateUsages.DNS)
                    return;

                switch (news)
                {

                    case ServerNews.Refused:
                        TellCSMS("InvalidNameServerCertificate",
                                 $"{judgement.Server}: {judgement.Outcome}, certificate {judgement.CertificateFingerprint ?? "none"}, root {judgement.RootFingerprint ?? "none"}",
                                 CertificateUsages.DNS);
                        break;

                    case ServerNews.Tolerated:
                    case ServerNews.Recorded:
                        TellCSMS("NameServerPinMismatchTolerated",
                                 $"{judgement.Server}: {judgement.Outcome}, certificate {judgement.CertificateFingerprint ?? "none"}, root {judgement.RootFingerprint ?? "none"}, " +
                                 $"held to {judgement.HeldTo?.Text ?? "nothing"}",
                                 CertificateUsages.DNS);
                        break;

                    case ServerNews.CertificateChanged:
                        TellCSMS("NameServerCertificateChanged",
                                 $"{judgement.Server}: certificate {judgement.Previously?.Certificate} -> {judgement.CertificateFingerprint}, " +
                                 $"root {judgement.Previously?.Root ?? "unknown"} -> {judgement.RootFingerprint ?? "unknown"}",
                                 CertificateUsages.DNS);
                        break;

                }

                CheckMonitors();

            };

            node.OnNameServerSSHNews += WhenNameServerSSHNews;

            node.OnDNSPushRefused    += WhenDNSPushRefused;

        }

        #endregion

        #region (private) FollowSSHFPEvents()

        /// <summary>
        /// Tell the CSMS of host keys adopted from SSHFP records that replace
        /// others, where the rules say it is told (white paper "SSH Host Key
        /// Fingerprints in the DNS", section 8): FollowAndReport, or Follow
        /// below DNSSEC. A first adoption, and a replacement at DNSSEC with
        /// Follow, are in the metrological log alone. One event per kind of
        /// client, its techInfo "SSHFP &lt;level&gt; &lt;old&gt; -&gt; &lt;new&gt;"
        /// (Q3, 2026-12-10); an ssh:// connection's in the protocol of that
        /// connection, as its other host key events.
        /// </summary>
        private void FollowSSHFPEvents()
        {
            node.OnSSHFPPinsChanged += WhenSSHFPPinsChanged;
        }

        #endregion

        #region (internal) WhenSSHFPPinsChanged(Change)

        /// <summary>
        /// Tell the CSMS of a change of host keys adopted from SSHFP records,
        /// where the rules say it is told. Of its own, so that a test can say
        /// it without a name server.
        /// </summary>
        internal void WhenSSHFPPinsChanged(SSHFPPinsChange Change)
        {

            if (!Change.Judgement.Report)
                return;

            switch (Change.Client)
            {

                case SSHFPClient.TimeServer:
                    TellCSMS("TimeServerHostKeyChanged",  Change.TechInfo, CertificateUsages.NTS);
                    break;

                case SSHFPClient.NameServer:
                    TellCSMS("NameServerHostKeyChanged",  Change.TechInfo, CertificateUsages.DNS);
                    break;

                case SSHFPClient.SSHPeer:
                    TellCSMS("SSHPeerHostKeyChanged",     Change.TechInfo, "ssh");
                    break;

                case SSHFPClient.FileServer:
                    TellCSMS("FileServerHostKeyChanged",  Change.TechInfo, "ssh");
                    break;

                case SSHFPClient.Connection:
                    node.SshSecurityEvent(node.Connections.CopyOf(Change.Name), "CsmsHostKeyChanged", Change.TechInfo);
                    break;

            }

        }

        #endregion

        #region (private) FollowMeterEvents()

        /// <summary>
        /// Tell the CSMS what the node says of the certificates of the energy
        /// meters it reads, over Modbus/TLS and over wss://: the security
        /// events of the white paper "Secure Modbus" (section 9.3), as for name
        /// servers and time servers. Each is told once per news: a meter is
        /// read once a second, and the same verdict at the next connection is
        /// not news.
        /// </summary>
        private void FollowMeterEvents()
        {

            node.OnServerNews += (judgement, news) => {

                if (judgement.Service != CertificateUsages.Meter)
                    return;

                var meter = node.DescribeServer(judgement.Service, judgement.Server);

                switch (news)
                {

                    case ServerNews.Refused:
                        TellCSMS("InvalidEnergyMeterCertificate",
                                 $"{meter}: {judgement.Outcome}, certificate {judgement.CertificateFingerprint ?? "none"}, root {judgement.RootFingerprint ?? "none"}",
                                 CertificateUsages.Meter);
                        break;

                    case ServerNews.Tolerated:
                    case ServerNews.Recorded:
                        TellCSMS("EnergyMeterPinMismatchTolerated",
                                 $"{meter}: {judgement.Outcome}, certificate {judgement.CertificateFingerprint ?? "none"}, root {judgement.RootFingerprint ?? "none"}, " +
                                 $"held to {judgement.HeldTo?.Text ?? "nothing"}",
                                 CertificateUsages.Meter);
                        break;

                    case ServerNews.CertificateChanged:
                        TellCSMS("EnergyMeterCertificateChanged",
                                 $"{meter}: certificate {judgement.Previously?.Certificate} -> {judgement.CertificateFingerprint}, " +
                                 $"root {judgement.Previously?.Root ?? "unknown"} -> {judgement.RootFingerprint ?? "unknown"}",
                                 CertificateUsages.Meter);
                        break;

                    // A pin learned on first use changes CertificatePins or
                    // RootPins without a request of the CSMS (section 9.1):
                    // told once, as a change of the configuration by "tofu".
                    case ServerNews.Learned:
                        TellCSMS("ReconfigurationOfSecurityParameters",
                                 $"{meter}: held to its {judgement.Learned.AsText()} " +
                                 $"{(judgement.Learned == TrustOnFirstUse.Root ? judgement.RootFingerprint : judgement.CertificateFingerprint)} from now on (by tofu)",
                                 CertificateUsages.Meter);
                        break;

                }

                CheckMonitors();

            };

        }

        #endregion


        #region (internal) WhenNameServerSSHNews(Server, State, News)

        /// <summary>
        /// An attempt to ask a name server over SSH came to another verdict
        /// than the one before: the security events of the white paper "DNS
        /// over SSH" (section 7.4), each with the server and the host key it
        /// showed.
        /// </summary>
        /// <remarks>
        /// The node says it once per change of the verdict, so this does not
        /// count. A host key nothing vouches for is InvalidNameServerHostKey
        /// whether it was refused or - by OnPinMismatch Record or Accept - used
        /// all the same: used, it is the one thing that says the name server is
        /// whoever answers at that address. Of its own, so that a test can say
        /// it without an SSH server.
        /// </remarks>
        internal void WhenNameServerSSHNews(DNSServerConfig     Server,
                                            NameServerSSHState  State,
                                            NameServerSSHNews   News)
        {

            var server = WWCPNode.NameOf(Server);

            switch (News)
            {

                case NameServerSSHNews.HostKeyRefused:
                    TellCSMS("InvalidNameServerHostKey",
                             $"{server}: {State.Status}, host key {State.HostKey ?? "none"}, refused: {State.Why}",
                             CertificateUsages.DNS);
                    break;

                case NameServerSSHNews.HostKeyTolerated:
                    TellCSMS("InvalidNameServerHostKey",
                             $"{server}: host key {State.HostKey ?? "none"}, used although nothing vouches for it: {State.Why}",
                             CertificateUsages.DNS);
                    break;

                case NameServerSSHNews.HostKeyChanged:
                    TellCSMS("NameServerHostKeyChanged",
                             $"{server}: host key {State.Previously ?? "unknown"} -> {State.HostKey ?? "unknown"}",
                             CertificateUsages.DNS);
                    break;

                case NameServerSSHNews.HostCertificateChanged when State.Certificate is not null:
                    TellCSMS("NameServerHostCertificateChanged",
                             $"{server}: {State.Certificate.TechInfo}",
                             CertificateUsages.DNS);
                    break;

                case NameServerSSHNews.AuthenticationFailed:
                    TellCSMS("NameServerAuthenticationFailed",
                             $"{server}: {State.Why}",
                             CertificateUsages.DNS);
                    break;

                case NameServerSSHNews.WeakAlgorithms:
                    TellCSMS("InvalidSSHAlgorithms",
                             $"{server}: {State.Why}",
                             CertificateUsages.DNS);
                    break;

            }

            CheckMonitors();

        }

        #endregion

        #region (internal) WhenDNSPushRefused(Server, Name, ResponseCode)

        /// <summary>
        /// A name server refused a subscription of the station (REFUSED, NOTAUTH): the
        /// security event DNSPushRefused, once per name server and name - the node tells
        /// it no more often (white paper "DNS Push for OCPP", section 7.3).
        /// </summary>
        internal void WhenDNSPushRefused(DNSServerConfig    Server,
                                         DNSPushName        Name,
                                         DNSResponseCodes?  ResponseCode)
        {

            TellCSMS("DNSPushRefused",
                     $"{WWCPNode.NameOf(Server)}: {Name}, {ResponseCode?.ToString() ?? "refused"}",
                     CertificateUsages.DNS);

            CheckMonitors();

        }

        #endregion

        #region (internal) WhenTimeServerSSHNews(Hostname, Judgement, News)

        /// <summary>
        /// A time server asked over an SSH connection of its own showed a host
        /// key that came to another verdict than the one before, or was
        /// believed with another host key than before, or did not take the
        /// station's key, or does not signal strict KEX: the security events of
        /// the Secure Time Synchronization white paper (section 3.2.6) for SSH,
        /// each with the server, and the host key it showed or why.
        /// </summary>
        /// <remarks>
        /// The node says it once per change of the verdict, so this does not
        /// count. A host key nothing vouches for is InvalidTimeServerHostKey
        /// whether it was refused or - by OnPinMismatch Record or Accept - used
        /// all the same, as for name servers. Of its own, so that a test can say
        /// it without an SSH server.
        /// </remarks>
        internal void WhenTimeServerSSHNews(DomainName                  Hostname,
                                            TimeServerHostKeyJudgement  Judgement,
                                            TimeServerSSHNews           News)
        {

            switch (News)
            {

                case TimeServerSSHNews.HostKeyRefused:
                    TellCSMS("InvalidTimeServerHostKey",
                             $"ssh://{Hostname.Trimmed}: host key {Judgement.Shown}, refused: {Judgement.Why}");
                    break;

                case TimeServerSSHNews.HostKeyTolerated:
                    TellCSMS("InvalidTimeServerHostKey",
                             $"ssh://{Hostname.Trimmed}: host key {Judgement.Shown}, used although nothing vouches for it: {Judgement.Why}");
                    break;

                case TimeServerSSHNews.HostKeyChanged:
                    TellCSMS("TimeServerHostKeyChanged",
                             $"ssh://{Hostname.Trimmed}: host key {Judgement.Previously ?? "unknown"} -> {Judgement.Shown}");
                    break;

                case TimeServerSSHNews.HostCertificateChanged when Judgement.Certificate is not null:
                    TellCSMS("TimeServerHostCertificateChanged",
                             $"ssh://{Hostname.Trimmed}: {Judgement.Certificate.TechInfo}");
                    break;

                case TimeServerSSHNews.AuthenticationFailed:
                    TellCSMS("TimeServerAuthenticationFailed",
                             $"ssh://{Hostname.Trimmed}: {Judgement.Why}");
                    break;

                case TimeServerSSHNews.WeakAlgorithms:
                    TellCSMS("InvalidSSHAlgorithms",
                             $"ssh://{Hostname.Trimmed}: {Judgement.Why}");
                    break;

            }

            CheckMonitors();

        }

        #endregion

        #region (internal) WhenNTSGroupLimited(Group, Limited)

        /// <summary>
        /// The legal group reached MaxErrors, or produced a time again after it.
        /// </summary>
        /// <remarks>
        /// Of its own, so that a test can say it without making a group fail
        /// ten rounds in a row.
        /// </remarks>
        internal void WhenNTSGroupLimited(NTSGroup  Group,
                                          Boolean   Limited)
        {

            if (Group.IsLegal)
                TellCSMS(Limited ? "LegalTimeLimited" : "LegalTimeRestored",
                         Limited ? $"nts.groups.{Group.Id}: {Group.ErrorsInARow} errors in a row"
                                 : $"nts.groups.{Group.Id}: a round produced a time again");

            CheckMonitors();

        }

        #endregion

        #region (internal) WhenNTSOffsetReached(Group, Offset)

        /// <summary>
        /// A check found the clock at least the legal group's threshold off.
        /// </summary>
        /// <remarks>
        /// Of its own, so that a test can say it without a time server whose
        /// clock is off.
        /// </remarks>
        internal void WhenNTSOffsetReached(NTSGroup  Group,
                                           TimeSpan  Offset)
        {
            TellCSMS("SettingSystemTime",
                     $"nts.groups.{Group.Id}: the clock is {Offset.TotalSeconds.ToString("+0.000;-0.000;0.000", CultureInfo.InvariantCulture)} s off, " +
                     $"the threshold is {Group.OffsetReportingThreshold?.TotalSeconds.ToString("0", CultureInfo.InvariantCulture) ?? "none"} s");
        }

        #endregion


        #region (private) TellCSMS(Type, TechInfo, Service = NTS)

        /// <summary>
        /// Queue a security event at each OCPP node handed last whose version a
        /// connection is configured for, and write the whole of it into the
        /// log, tagged with the service it is of: the time servers' or the name
        /// servers'.
        /// </summary>
        private void TellCSMS(String  Type,
                              String  TechInfo,
                              String  Service   = CertificateUsages.NTS)
        {

            var tells2_1 = connectsOCPP2_1();
            var tells1_6 = connectsOCPP1_6();

            if (!tells2_1 && !tells1_6)
                return;

            node.Log.Notice($"Security event {Type} for the CSMS: {TechInfo}", Service, "ocpp", "security");

            OCPPv2_1.IDeviceModelNode?           node2_1;
            OCPPv1_6.CP.IConfigurationKeysNode?  node1_6;

            lock (componentsLock)
            {
                node2_1 = deviceModelNode;
                node1_6 = configurationKeysNode;
            }

            if (tells2_1 && node2_1 is not null)
                Observe(node2_1.QueueSecurityEventAsync(OCPPv2_1.SecurityEventType.Parse(Type), TechInfo), Type);

            if (tells1_6 && node1_6 is not null)
                Observe(node1_6.QueueSecurityEventAsync(OCPPv1_6.SecurityEvent.Parse(Type),     TechInfo), Type);

        }

        #endregion

        #region (private) CheckMonitors()

        /// <summary>
        /// Ask the monitors the CSMS set whether what they watch changed.
        /// </summary>
        private void CheckMonitors()
        {

            OCPPv2_1.IDeviceModelNode? node2_1;

            lock (componentsLock)
            {
                node2_1 = deviceModelNode;
            }

            if (node2_1 is not null && node2_1.VariableMonitors.All.Count > 0)
                Observe(node2_1.CheckMonitorsAsync(), "monitor events");

        }

        #endregion

        #region (private) Observe(Sending, What)

        /// <summary>
        /// Let a sending run on, and write into the log where it failed: it was
        /// queued before, and is tried again.
        /// </summary>
        private void Observe(Task     Sending,
                             String   What)
        {
            Sending.ContinueWith(sending => node.Log.Warning($"Telling the CSMS of {What} failed: {sending.Exception?.GetBaseException().Message}", "ocpp"),
                                 TaskContinuationOptions.OnlyOnFaulted);
        }

        #endregion

    }

}
