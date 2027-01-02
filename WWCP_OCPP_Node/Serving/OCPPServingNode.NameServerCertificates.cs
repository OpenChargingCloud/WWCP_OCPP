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

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.DNS;
using org.GraphDefined.Vanaheimr.Hermod.PKI;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Certificates;
using cloud.charging.open.protocols.WWCP.Node.Connections;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// The certificates a node shows its name servers over TLS and nobody else (white
    /// paper "DNS Push for OCPP", section 7.5): a DNSClientCertificate, asked for by the
    /// node before the one it shows runs out, or enrolled by its CSMS. The same for a
    /// charging station and a local controller.
    /// </summary>
    /// <remarks>
    /// <para>
    /// An identity a connection to a CSMS shows as well is the node's own, and its name
    /// servers follow its renewal - see OCPPServingNode.OwnCertificate.cs. One that only
    /// name servers are shown would run out without anybody asking.
    /// </para>
    /// <para>
    /// A name server is shown the new certificate once it answers a question asked with
    /// it, and the one before until then: a CSMS that has it signed by a CA the name
    /// server does not accept costs the node nothing.
    /// </para>
    /// <para>
    /// What a key is to replace is said in its label, which its certificate keeps: so it
    /// is known after a restart as well, whether the certificate had come by then or not.
    /// Relabelled, it is an identity as any other, and chosen on the DNS page.
    /// </para>
    /// </remarks>
    public abstract partial class OCPPServingNode
    {

        #region Data

        /// <summary>
        /// How the label of a key says which identity its certificate is to replace
        /// at the name servers.
        /// </summary>
        private const String ReplacesAtNameServers = CertificateEnrollment.DNSClientCertificate + ", replaces ";

        private ITimer?   certificatesTimer;
        private TimeSpan  certificatesAreLookedAtEvery = TimeSpan.FromHours(1);

        // One look at a time: a connection may come up while the timer ticks.
        private Int32     certificatesAreLookedAt;

        #endregion

        #region Properties

        /// <summary>
        /// How often this node looks whether a certificate it shows is to be
        /// renewed while its connections stand - it asks for each once per
        /// <see cref="RenewsAtMostEvery"/> at most.
        /// </summary>
        public TimeSpan CertificatesAreLookedAtEvery
        {
            get => certificatesAreLookedAtEvery;
            set
            {
                certificatesAreLookedAtEvery = value;
                certificatesTimer?.Change(value, value);
            }
        }

        #endregion

        #region (protected) StartLookingAtCertificates() / StopLookingAtCertificates()

        /// <summary>
        /// Look at the certificates this node shows from time to time: a
        /// connection may stand for longer than the certificate it was made with is
        /// good for.
        /// </summary>
        protected void StartLookingAtCertificates()
        {

            StopLookingAtCertificates();

            certificatesTimer = TimeProvider.CreateTimer(_ => {
                                                             if (IsConnectedAsOCPP21)
                                                                 _ = RenewCertificatesIfDue();
                                                         },
                                                         null,
                                                         certificatesAreLookedAtEvery,
                                                         certificatesAreLookedAtEvery);

        }

        protected void StopLookingAtCertificates()
        {
            certificatesTimer?.Dispose();
            certificatesTimer = null;
        }

        #endregion

        #region (private) IsConnectedAsOCPP21

        /// <summary>
        /// Whether there is a CSMS to ask for a certificate right now.
        /// </summary>
        private Boolean IsConnectedAsOCPP21

            => Connections.Connections.Any(connection => connection.OCPPVersion == OCPPVersion.OCPP2_1                &&
                                                         AsksForItsCertificateOver(connection)                        &&
                                                         ConnectionStates.TryGetValue(connection.Id, out var state)   &&
                                                         state.Status == ConnectionStatus.Connected);

        #endregion

        #region (protected) RenewCertificatesIfDue(Connection = null)

        /// <summary>
        /// Ask for the next certificate of whatever this node shows its CSMS or its
        /// name servers that runs out within <see cref="RenewsDaysBefore"/> days.
        /// </summary>
        /// <param name="Connection">The connection that just came up, where one did.</param>
        protected async Task RenewCertificatesIfDue(ConnectionEntry? Connection = null)
        {

            if (OwnCertificateType is null)
                return;

            if (Interlocked.Exchange(ref certificatesAreLookedAt, 1) == 1)
                return;

            try
            {

                await RenewItsOwnCertificateIfDue();

                if (Connection?.OCPPVersion == OCPPVersion.OCPP2_1 && AsksForItsCertificateOver(Connection) || IsConnectedAsOCPP21)
                    await RenewNameServerCertificatesIfDue();

            }
            finally
            {
                Interlocked.Exchange(ref certificatesAreLookedAt, 0);
            }

        }

        #endregion

        #region (private) RenewNameServerCertificatesIfDue()

        /// <summary>
        /// Ask for the next certificate where one that only name servers are shown runs
        /// out within <see cref="RenewsDaysBefore"/> days, and none is here or waited
        /// for yet.
        /// </summary>
        private async Task RenewNameServerCertificatesIfDue()
        {

            try
            {

                var now = TimeProvider.GetUtcNow();

                foreach (var id in IdentitiesNameServersAreShown().
                                       Except(ConnectionsShowingACertificate().Select(ShownCertificateOf).OfType<String>(),
                                              StringComparer.OrdinalIgnoreCase).
                                       ToArray())
                {

                    if (Certificates.Get(id, CertificateKind.TLSIdentity) is not { } shown      ||
                        shown.NotAfter - now > TimeSpan.FromDays(RenewsDaysBefore)              ||
                        FollowsAtNameServers(shown, now) is { } follows &&
                        follows.NotAfter - now > TimeSpan.FromDays(RenewsDaysBefore)            ||
                        Certificates.Requests.Any(waiting => ReplacedAtNameServers(waiting.Label) == id &&
                                                             now - waiting.CreatedAt < CertificateEnrollment.PendingFor) ||
                        renewalAskedAt.TryGetValue(id, out var askedAt) && now - askedAt < RenewsAtMostEvery)
                    {
                        continue;
                    }

                    renewalAskedAt[id] = now;

                    await AskForANameServerCertificate(shown,
                                                       shown.NotAfter <= now
                                                           ? $"the certificate its name servers are shown ran out on {shown.NotAfter:yyyy-MM-dd}"
                                                           : $"the certificate its name servers are shown runs out on {shown.NotAfter:yyyy-MM-dd}, within {RenewsDaysBefore} days");

                }

            }
            catch (Exception e)
            {
                Log.Warning($"Whether a certificate the name servers of this {NodeNoun} are shown is to be renewed could not be looked at: {e.Message}", "ocpp", "dns", "certificates");
            }

        }

        #endregion

        #region (private) AskForANameServerCertificate(Shown, Why)

        /// <summary>
        /// Make a new key and ask the CSMS for its certificate in SignCertificate, as a
        /// DNSClientCertificate. The name servers go on being shown what they are shown
        /// until CertificateSigned brings it.
        /// </summary>
        private async Task AskForANameServerCertificate(CertificateEntry  Shown,
                                                        String            Why)
        {

            // One at a time for what it replaces, as for the node's own.
            foreach (var waiting in Certificates.Requests.Where(request => ReplacedAtNameServers(request.Label) == Shown.Id).ToArray())
            {
                pendingOwnCertificates.TryRemove(waiting.Id, out _);
                Certificates.TryRemoveRequest(waiting.Id, out _, out _);
            }

            var label = ReplacesAtNameServers + Shown.Id;

            if (!Certificates.TryCreateRequest(CertificateKind.TLSIdentity, Shown.Subject, KeyAlgorithmOf(Shown), null, [ CertificateUsages.DNS ], label, out var request, out var error, out _) &&
                !Certificates.TryCreateRequest(CertificateKind.TLSIdentity, Shown.Subject, null,                  null, [ CertificateUsages.DNS ], label, out request,     out error,     out _))
            {
                Log.Warning($"No certificate for the name servers could be asked for, as {Why}: no key could be made for '{Shown.Subject}': {error}", "ocpp", "dns", "certificates", "security");
                return;
            }

            await SendNameServerRequest(request!, Shown.Id, Why, ByHand: false);

        }

        #endregion

        #region (private) SendNameServerRequest(Key, Replaces, Why, ByHand)

        /// <summary>
        /// Send the signing request of a key for the name servers to the CSMS. A key the
        /// station made by itself is let go of where it is not accepted.
        /// </summary>
        private async Task<(Boolean Accepted, String Said)> SendNameServerRequest(SigningRequest  Key,
                                                                                  String?         Replaces,
                                                                                  String          Why,
                                                                                  Boolean         ByHand)
        {

            var pending = new PendingOwnCertificate(Key.Id,
                                                        Replaces,
                                                        [],
                                                        Interlocked.Increment(ref signCertificateRequestIds),
                                                        TimeProvider.GetUtcNow(),
                                                        ByHand);

            pendingOwnCertificates[Key.Id] = pending;

            String said;

            try
            {

                var response = await Node21.OCPP.OUT.SignCertificate(
                                         new OCPPv2_1.CS.SignCertificateRequest(
                                             SourceRouting.To(NetworkingNode_Id.CSMS),
                                             pending.RequestId,
                                             Key.CSR,
                                             OCPPv2_1.CertificateSigningUse.DNSClientCertificate
                                         )
                                     );

                if (response.Status == OCPPv2_1.GenericStatus.Accepted)
                {

                    Log.Notice($"A certificate for the name servers of this {NodeNoun} was asked for in SignCertificate, as {Why}: the CSMS accepted the request for the key {Key.Id}" +
                               (Replaces is not null ? $", which replaces {Replaces}" : "") +
                                ". They are shown what they are shown now until CertificateSigned brings it.",
                               "ocpp", "dns", "certificates", "security");

                    return (true, "The CSMS accepted the request. Its certificate comes in CertificateSigned.");

                }

                said = $"The CSMS answered {OCPPv2_1.GenericStatusExtensions.AsText(response.Status)}" +
                       (response.StatusInfo is not null ? $" ({response.StatusInfo.ReasonCode}{(response.StatusInfo.AdditionalInfo is not null ? ": " + response.StatusInfo.AdditionalInfo : "")})" : "") +
                       $" to SignCertificate of a {CertificateEnrollment.DNSClientCertificate}.";

            }
            catch (Exception e)
            {
                said = e.Message;
            }

            GiveUpOn(pending);

            Log.Warning($"A certificate for the name servers of this {NodeNoun} was asked for, as {Why}, and not promised: {said} The key {(ByHand ? "is kept" : "made for it is gone again")}.",
                        "ocpp", "dns", "certificates", "security");

            return (false, said);

        }

        #endregion

        #region (private) IdentitiesNameServersAreShown()

        /// <summary>
        /// The ids of the TLS identities the entries of the name servers name.
        /// </summary>
        private IEnumerable<String> IdentitiesNameServersAreShown()

            => DNSServers.Select  (NameServerClientCertificateOf).
                          OfType  <String>().
                          Distinct(StringComparer.OrdinalIgnoreCase);

        #endregion

        #region (private static) IsForNameServers(Label) / ReplacedAtNameServers(Label)

        /// <summary>
        /// Whether a key, or an identity, is one for name servers alone, by its label.
        /// </summary>
        private static Boolean IsForNameServers(String? Label)
            => Label?.StartsWith(CertificateEnrollment.DNSClientCertificate, StringComparison.Ordinal) == true;

        /// <summary>
        /// The id of the identity a key for name servers is to replace there, by its
        /// label; null where it names none.
        /// </summary>
        private static String? ReplacedAtNameServers(String? Label)
            => Label?.StartsWith(ReplacesAtNameServers, StringComparison.Ordinal) == true
                   ? Label[ReplacesAtNameServers.Length..].Trim()
                   : null;

        #endregion

        #region (private) FollowsAtNameServers(Shown, Now)

        /// <summary>
        /// The identity that was made to replace the given one at the name servers - or
        /// to replace the one that was -, where it is here, switched on, valid, and good
        /// for longer.
        /// </summary>
        private CertificateEntry? FollowsAtNameServers(CertificateEntry  Shown,
                                                       DateTimeOffset    Now)
        {

            var identities  = Certificates.ByKind(CertificateKind.TLSIdentity);
            var replaced    = new HashSet<String>(StringComparer.OrdinalIgnoreCase) { Shown.Id };
            var follows     = new List<CertificateEntry>();

            while (identities.Where(identity => !replaced.Contains(identity.Id) &&
                                                ReplacedAtNameServers(identity.Label) is String before &&
                                                replaced.Contains(before)).
                              ToArray() is { Length: > 0 } next)
            {
                follows.AddRange(next);
                replaced.UnionWith(next.Select(identity => identity.Id));
            }

            return follows.Where(identity => identity.IsUsableAt(Now) && identity.NotAfter > Shown.NotAfter).
                           MaxBy(identity => identity.NotAfter);

        }

        #endregion

        #region (private) IsOfAKeyForNameServers(Chain)

        /// <summary>
        /// Whether a certificate that is brought is for a key for name servers: one that
        /// waits for its certificate, or one that has it already.
        /// </summary>
        private Boolean IsOfAKeyForNameServers(IEnumerable<X509Certificate2?> Chain)
        {

            foreach (var certificate in Chain.OfType<X509Certificate2>())
            {

                var pin = KeyPin.FromSubjectPublicKeyInfo(certificate.PublicKey.ExportSubjectPublicKeyInfo());

                if (IsForNameServers(Certificates.Request(pin.ToHex()[..CertificateEntry.IdLength])?.Label) ||
                    Certificates.ByKind(CertificateKind.TLSIdentity).Any(identity => identity.KeyPin == pin && IsForNameServers(identity.Label)))
                    return true;

            }

            return false;

        }

        #endregion

        #region (protected static) IsNoTLSClients(Certificate)

        /// <summary>
        /// Whether a certificate says what it is for, and that this is not to be shown
        /// by a TLS client.
        /// </summary>
        protected static Boolean IsNoTLSClients(X509Certificate2 Certificate)

            => Certificate.Extensions.OfType<X509EnhancedKeyUsageExtension>().FirstOrDefault() is X509EnhancedKeyUsageExtension usages &&
              !usages.EnhancedKeyUsages.Cast<Oid>().Any(oid => oid.Value == "1.3.6.1.5.5.7.3.2");

        #endregion

        #region (private) NameServerCertificateSigned(Request)

        /// <summary>
        /// The CSMS brings the certificate of a key for the name servers this node asked
        /// with by itself: each of them is shown it once it lets it in.
        /// </summary>
        private OCPPv2_1.CS.CertificateSignedResponse NameServerCertificateSigned(OCPPv2_1.CSMS.CertificateSignedRequest Request)
        {

            OCPPv2_1.CS.CertificateSignedResponse Rejected(String ReasonCode, String Why)
            {
                Log.Warning($"A CertificateSigned for the name servers of this {NodeNoun} was rejected ({ReasonCode}): {Why}", "ocpp", "dns", "certificates", "security");
                return new OCPPv2_1.CS.CertificateSignedResponse(Request,
                                                                 OCPPv2_1.CertificateSignedStatus.Rejected,
                                                                 new OCPPv2_1.StatusInfo(ReasonCode, Why.Length > 1024 ? Why[..1024] : Why));
            }

            var chain = Request.CertificateChain.Select(certificate => certificate.Parsed).ToArray();

            if (chain.Length == 0 || chain.Any(certificate => certificate is null))
                return Rejected("InvalidCertificate", "The certificate chain holds something that is no PEM encoded X.509 certificate.");

            if (!IsOfAKeyForNameServers(chain))
                return Rejected("InvalidCertificate", $"The certificate is not that of a key this {NodeNoun} made for a {CertificateEnrollment.DNSClientCertificate}.");

            if (Request.CertificateType is OCPPv2_1.CertificateSigningUse type && type != OCPPv2_1.CertificateSigningUse.DNSClientCertificate)
                return Rejected("InvalidCertificate", $"The certificate is that of a key for a {CertificateEnrollment.DNSClientCertificate}, not for a {type}.");

            if (IsNoTLSClients(chain[0]!))
                return Rejected(CertificateEnrollment.MissingExtension,
                                $"The certificate does not say it is a TLS client's (clientAuth), and a {CertificateEnrollment.DNSClientCertificate} was asked for.");

            if (!Certificates.TryAnswerRequest(String.Join("\n", chain.Select(certificate => certificate!.ExportCertificatePem())),
                                               out var identity, out var keyId, out var warnings, out var error, out var notSaved))
                return Rejected(notSaved ? "InternalError" : "InvalidCertificate", error);

            if (keyId is not null)
                pendingOwnCertificates.TryRemove(keyId, out _);

            foreach (var done in OCPPConnecting.Enrollments.All.Where(waiting => waiting.KeyId == keyId))
                OCPPConnecting.Enrollments.Remove(done);

            if (identity is null)
                Log.Warning($"CertificateSigned brought the certificate of the key {keyId}, which this {NodeNoun} cannot show: {String.Join(" ", warnings)}",
                            "ocpp", "dns", "certificates", "security");

            else
            {

                var follow = ReplacedAtNameServers(identity.Label) is String before &&
                             ShowNameServersInstead(before, identity.Id, ChangeOrigin.Renewal);

                Log.Notice($"CertificateSigned brought a certificate for the name servers of this {NodeNoun}: the identity '{identity.Id}'" +
                           (warnings.Count > 0 ? $" ({String.Join(" ", warnings)})" : "") +
                           (follow
                                ? ". Each is shown it once it lets it in."
                                : ". No name server is shown what it replaces: it is chosen on the DNS page."),
                           "ocpp", "dns", "certificates", "security");

            }

            return new OCPPv2_1.CS.CertificateSignedResponse(Request, OCPPv2_1.CertificateSignedStatus.Accepted);

        }

        #endregion

        #region (protected) EnrollNameServerCertificate(Ask)

        /// <summary>
        /// A client certificate for this node's name servers over TLS (white paper
        /// "Certificate Enrollment over OCPP", section 6.4): those the extension
        /// "name-server" names, or those that are shown the certificate it replaces, or
        /// those that are shown one at all, are shown it, each once it lets it in.
        /// </summary>
        protected CertificateEnrollmentResult EnrollNameServerCertificate(CertificateEnrollmentAsk Ask)
        {

            CertificateEnrollmentResult Invalid(String Why)
                => CertificateEnrollmentResult.Reject(CertificateEnrollment.InvalidExtension, Why);

            if (!TryNameServersOf(Ask, out var named, out var why))
                return Invalid(why);

            if (!TryAlgorithm(Ask, out var algorithm, out var refused) ||
                !TryKeyUsages(Ask, out var keyUsages, out var extendedKeyUsages, out refused))
                return refused!;

            CertificateEntry? before;

            if (Ask.Replaces is CertificateHash hash)
            {

                before = IdentityOf(hash, CertificateKind.TLSIdentity);

                if (before is null || !IdentitiesNameServersAreShown().Contains(before.Id, StringComparer.OrdinalIgnoreCase))
                    return CertificateEnrollmentResult.Reject(CertificateEnrollment.UnknownCertificate,
                                                              $"No name server of this {NodeNoun} is shown the certificate of serial number {hash.SerialNumber}.");

            }

            else
            {

                var shown = (named.Count > 0
                                 ? named.Select(NameServerClientCertificateOf).OfType<String>().Distinct(StringComparer.OrdinalIgnoreCase)
                                 : IdentitiesNameServersAreShown()).ToArray();

                if (named.Count == 0 && shown.Length != 1)
                    return Invalid(shown.Length == 0
                                       ? $"No name server of this {NodeNoun} is shown a certificate: the extension '{CertificateEnrollment.NameServer}' says which are to be."
                                       : $"The name servers of this {NodeNoun} are shown {shown.Length} certificates: 'replaces', or the extension '{CertificateEnrollment.NameServer}', says which is meant.");

                before = shown.Length == 1
                             ? Certificates.Get(shown[0], CertificateKind.TLSIdentity)
                             : null;

            }

            var target = $"nameservers:{(named.Count > 0 ? String.Join(",", named.Select(NameServerIdOf).Order(StringComparer.OrdinalIgnoreCase)) : before?.Id)}";

            if (!OCPPConnecting.Enrollments.CanTake(Ask.CertificateType, target))
                return TooMany();

            // Which one it replaces is kept in its label only where every name server that is
            // shown that one is to be shown the new one: it is what is gone by after a restart.
            var replaces = before is not null &&
                           (named.Count == 0 || DNSServers.Where(server => String.Equals(NameServerClientCertificateOf(server), before.Id, StringComparison.OrdinalIgnoreCase)).
                                                           All  (named.Contains))
                               ? before.Id
                               : null;

            var subject  = WithMoreOf(before?.Subject ?? Node21.Id.ToString(), Ask.Subject);

            if (!Certificates.TryCreateRequest(CertificateKind.TLSIdentity,
                                               subject,
                                               algorithm ?? KeyAlgorithmOf(before),
                                               new CertificateRequestAsks(null, null, keyUsages, extendedKeyUsages),
                                               [ CertificateUsages.DNS ],
                                               replaces is not null
                                                   ? ReplacesAtNameServers + replaces
                                                   : $"{Ask.CertificateType} (EnrollCertificate {Ask.RequestId})",
                                               out var request,
                                               out var error,
                                               out var notSaved))
            {
                return CertificateEnrollmentResult.Reject(notSaved ? "InternalError" : CertificateEnrollment.InvalidExtension,
                                                          $"No key could be made for '{subject}': {error}");
            }

            // One the node asked with by itself, for the same.
            if (replaces is not null)
                foreach (var waiting in Certificates.Requests.Where(one => one.Id != request.Id && ReplacedAtNameServers(one.Label) == replaces &&
                                                                           pendingOwnCertificates.TryGetValue(one.Id, out var asked) && !asked.ByHand).ToArray())
                {
                    pendingOwnCertificates.TryRemove(waiting.Id, out _);
                    Certificates.TryRemoveRequest(waiting.Id, out _, out _);
                }

            if (!KeepWaiting(Ask, target, request.Id))
            {
                Certificates.TryRemoveRequest(request.Id, out _, out _);
                return TooMany();
            }

            SendLater(Ask, () => SendSigningRequest(Ask, request.CSR));

            Log.Notice($"The CSMS had this {NodeNoun} make the key {request.Id} of a client certificate for its name servers by EnrollCertificate {Ask.RequestId}: " +
                       (named.Count > 0
                            ? $"{String.Join(", ", named.Select(NameServerIdOf))} {(named.Count == 1 ? "is" : "are")} shown it"
                            : $"those that are shown {before?.Id} are shown it instead") +
                        ", each once it lets it in.",
                       "ocpp", "dns", "certificates", "security");

            return CertificateEnrollmentResult.Accept(request.Id);

        }

        #endregion

        #region (protected) NameServersTake(Pending, Identity)

        /// <summary>
        /// The certificate of a DNSClientCertificate a CSMS enrolled came: the name servers
        /// it is for are shown it, each once it lets it in.
        /// </summary>
        protected void NameServersTake(PendingEnrollment  Pending,
                                       CertificateEntry   Identity)
        {

            var origin = ChangeOrigin.OCPP("CSMS");

            // As they are now: a name server may have been taken out since it was asked.
            var asked  = Pending.Ask.Extension(CertificateEnrollment.NameServer)?.Texts("servers") ?? [];

            var follow = asked.Count > 0
                             ? ShowNameServers(DNSServers.Where(server => asked.Contains(NameServerIdOf(server), StringComparer.OrdinalIgnoreCase)), Identity.Id, origin)
                             : ReplacedAtNameServers(Identity.Label) is String before && ShowNameServersInstead(before, Identity.Id, origin);

            if (!follow)
                Log.Warning($"The identity '{Identity.Id}' enrolled by EnrollCertificate {Pending.RequestId} is shown to no name server: those it was for are gone, or are shown another one by now. It is chosen on the DNS page.",
                            "ocpp", "dns", "certificates", "security");

        }

        #endregion

        #region (private) TryNameServersOf(Ask, out Servers, out Why) / NameServerIdOf(Server)

        /// <summary>
        /// The name servers the extension "name-server" names; none where it names none.
        /// </summary>
        private Boolean TryNameServersOf(CertificateEnrollmentAsk            Ask,
                                         out IReadOnlyList<DNSServerConfig>  Servers,
                                         out String                          Why)
        {

            Servers  = [];
            Why      = "";

            if (Ask.Extension(CertificateEnrollment.NameServer) is not EnrollmentExtension extension)
                return true;

            if (extension.Texts("servers") is not { Count: > 0 } ids)
            {
                Why = "The servers of the extension 'name-server' are an array of the ids of name servers.";
                return false;
            }

            var servers  = DNSServers;
            var known    = DNSServerIds;
            var named    = new List<DNSServerConfig>();

            foreach (var id in ids)
            {

                var index = known.ToList().FindIndex(one => String.Equals(one, id, StringComparison.OrdinalIgnoreCase));

                if (index < 0 || index >= servers.Count)
                {
                    Why = $"'{id}' is none of this {NodeNoun}'s name servers{(known.Count > 0 ? $", which are {String.Join(", ", known)}" : "")}.";
                    return false;
                }

                if (servers[index].Transport != DNSTransport.TLS)
                {
                    Why = $"The name server '{id}' is not asked over TLS: it is shown no certificate.";
                    return false;
                }

                if (!named.Contains(servers[index]))
                    named.Add(servers[index]);

            }

            Servers = named;

            return true;

        }

        /// <summary>
        /// The id a CSMS knows the given name server by.
        /// </summary>
        private String NameServerIdOf(DNSServerConfig Server)
            => DNSServerIds.ElementAtOrDefault(DNSServers.ToList().IndexOf(Server)) ?? Server.ToString();

        #endregion

    }

}
