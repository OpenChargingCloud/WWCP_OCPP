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
    /// What every kind of node that makes keys a CSMS asks for by EnrollCertificate shares
    /// (white paper "Certificate Enrollment over OCPP"): the certificate it shows its CSMS,
    /// its signing requests, how long a key waits for its certificate, and what of a
    /// request is read alike.
    /// </summary>
    /// <remarks>
    /// Which types it enrolls and which extensions it understands is the kind's to say - see
    /// <see cref="ICertificateEnrollmentNode"/> -, and so is what the certificate of any other
    /// type is put to use for (<see cref="EnrolledCertificateSigned"/>).
    /// </remarks>
    public abstract partial class OCPPServingNode
    {

        #region Properties

        /// <summary>
        /// How long after its EnrollCertificate was answered the signing request
        /// goes out: long enough for the answer to be on its way first.
        /// </summary>
        public TimeSpan SigningRequestFollowsAfter { get; set; } = TimeSpan.FromMilliseconds(250);

        #endregion


        #region (protected) EnrollItsOwnCertificate(Ask)

        /// <summary>
        /// The node's own client certificate towards its CSMS: as a renewal of
        /// its own (use cases A02/A03 of OCPP 2.1), with the key, the names and the
        /// request id the CSMS asked for - and the connections that showed the
        /// certificate replaced show the new one from their next connect on.
        /// </summary>
        protected CertificateEnrollmentResult EnrollItsOwnCertificate(CertificateEnrollmentAsk Ask)
        {

            if (OwnCertificateType is not OCPPv2_1.CertificateSigningUse certificateType)
                return CertificateEnrollmentResult.Reject(CertificateEnrollment.UnknownCertificateType,
                                                          $"A {NodeNoun} asks for no certificate of its own.");

            if (Ask.Version != OCPPVersion.OCPP2_1)
                return CertificateEnrollmentResult.Reject(CertificateEnrollment.UnknownCertificateType,
                                                          $"This {NodeNoun} shows a {certificateType} on its wss:// connections as OCPP 2.1 only: over OCPP 1.6 it enrolls ModbusTLSClientCertificate.");

            if (!TryAlgorithm(Ask, out var algorithm, out var refused) ||
                !TryKeyUsages(Ask, out var keyUsages, out var extendedKeyUsages, out refused))
                return refused!;

            var candidates = ConnectionsShowingACertificate();

            if (candidates.Length == 0)
                return CertificateEnrollmentResult.Reject(CertificateEnrollment.UnknownCertificateType,
                                                          $"This {NodeNoun} makes no wss:// connection as OCPP 2.1 a certificate could be shown on.");

            // The certificate replaced names the connections; without, those
            // that show the same as the first.
            String? replaces = null;

            if (Ask.Replaces is CertificateHash hash)
            {

                if (IdentityOf(hash, CertificateKind.TLSIdentity) is not CertificateEntry replaced ||
                    !candidates.Any(connection => ShownCertificateOf(connection) == replaced.Id))
                {
                    return CertificateEnrollmentResult.Reject(CertificateEnrollment.UnknownCertificate,
                                                              $"No connection of this {NodeNoun} shows the certificate of serial number {hash.SerialNumber}.");
                }

                replaces = replaced.Id;

            }
            else
                replaces = ShownCertificateOf(candidates[0]);

            var connections = replaces is not null
                                  ? ConnectionsShowing(replaces)
                                  : [ candidates[0].Id ];

            var before   = Certificates.Get(replaces, CertificateKind.TLSIdentity);
            var subject  = WithMoreOf(before?.Subject ?? IdentityOf(candidates[0]) ?? Node21.Id.ToString(), Ask.Subject);
            var target   = replaces ?? $"connection:{candidates[0].Id}";

            if (!OCPPConnecting.Enrollments.CanTake(Ask.CertificateType, target))
                return TooMany();

            if (!Certificates.TryCreateRequest(CertificateKind.TLSIdentity,
                                               subject,
                                               algorithm ?? KeyAlgorithmOf(before),
                                               new CertificateRequestAsks(null, null, keyUsages, extendedKeyUsages, Ask.SubjectAltNames?.DNSNames.Concat(Ask.SubjectAltNames.IPAddresses)),
                                               UsagesOf(before),
                                               null,
                                               out var request,
                                               out var error,
                                               out var notSaved))
            {
                return CertificateEnrollmentResult.Reject(notSaved ? "InternalError" : CertificateEnrollment.InvalidExtension,
                                                          $"No key could be made for '{subject}': {error}");
            }

            // One at a time for what it replaces, as a renewal of its own.
            foreach (var waiting in pendingOwnCertificates.Values.Where(waiting => waiting.Replaces == replaces).ToArray())
                if (pendingOwnCertificates.TryRemove(waiting.KeyId, out _) && !waiting.ByHand)
                    Certificates.TryRemoveRequest(waiting.KeyId, out _, out _);

            if (!KeepWaiting(Ask, target, request.Id))
                return TooMany();

            var pending = new PendingOwnCertificate(request.Id,
                                                        replaces,
                                                        connections,
                                                        Ask.RequestId,
                                                        TimeProvider.GetUtcNow());

            pendingOwnCertificates[pending.KeyId] = pending;

            var csr = request.CSR;

            SendLater(Ask, async () => {

                var response = await Node21.OCPP.OUT.SignCertificate(
                                         new OCPPv2_1.CS.SignCertificateRequest(
                                             SourceRouting.To(NetworkingNode_Id.CSMS),
                                             Ask.RequestId,
                                             csr,
                                             certificateType
                                         )
                                     );

                if (response.Status != OCPPv2_1.GenericStatus.Accepted)
                {
                    GiveUpOn(pending);
                    return $"{OCPPv2_1.GenericStatusExtensions.AsText(response.Status)}{(response.StatusInfo is not null ? $" ({response.StatusInfo.ReasonCode})" : "")}";
                }

                return null;

            });

            Log.Notice($"The CSMS had this {NodeNoun} make the key {request.Id} for its own certificate by EnrollCertificate {Ask.RequestId}" +
                       (replaces is not null ? $", to replace {replaces}" : "") +
                       $". {(connections.Length == 1 ? "The connection goes" : $"{connections.Length} connections go")} on as before until CertificateSigned brings it.",
                       "ocpp", "certificates", "security");

            return CertificateEnrollmentResult.Accept(request.Id);

        }

        #endregion

        #region (protected) SendSigningRequest(Ask, CSR)

        /// <summary>
        /// SignCertificate with the request id and the type of the EnrollCertificate,
        /// over the version of OCPP it came over. Null where the CSMS took it,
        /// otherwise what it said.
        /// </summary>
        protected async Task<String?> SendSigningRequest(CertificateEnrollmentAsk  Ask,
                                                         String                    CSR)
        {

            if (Ask.Version == OCPPVersion.OCPP1_6)
            {

                if (Node16 is not OCPPv1_6.NetworkingNode.AOCPPNetworkingNode node16)
                    return $"this {NodeNoun} speaks no OCPP 1.6";

                // The central system is known to the node of OCPP 1.6 by the id it
                // registered with, not as "CSMS".
                var registration = PrimaryRegistrationOf(node16);

                if (registration is null)
                    return $"no central system has this {NodeNoun}'s OCPP 1.6 node registered";

                var response16 = await node16.OCPP.OUT.SignCertificate(
                                           new OCPPv1_6.CP.SignCertificateRequest(
                                               SourceRouting.To(registration.Destination),
                                               CSR,
                                               RequestId:                 node16.NextRequestId,
                                               RequestTimestamp:          node16.Now,
                                               RequestTimeout:            node16.OCPP.DefaultRequestTimeout,
                                               NetworkPath:               NetworkPath.From(node16.Id),
                                               SignCertificateRequestId:  Ask.RequestId,
                                               CertificateType:           Ask.CertificateType
                                           )
                                       );

                return response16.Status == OCPPv1_6.GenericStatus.Accepted
                           ? null
                           : $"{response16.Status}{(response16.Result is not null ? $" ({response16.Result})" : "")}";

            }

            var response = await Node21.OCPP.OUT.SignCertificate(
                                     new OCPPv2_1.CS.SignCertificateRequest(
                                         SourceRouting.To(NetworkingNode_Id.CSMS),
                                         Ask.RequestId,
                                         CSR,
                                         OCPPv2_1.CertificateSigningUse.Parse(Ask.CertificateType)
                                     )
                                 );

            return response.Status == OCPPv2_1.GenericStatus.Accepted
                       ? null
                       : $"{OCPPv2_1.GenericStatusExtensions.AsText(response.Status)}{(response.StatusInfo is not null ? $" ({response.StatusInfo.ReasonCode})" : "")}";

        }

        #endregion

        #region (protected) SendLater(Ask, Send)

        /// <summary>
        /// Send the signing request of an enrolled key a moment after the answer
        /// went out - and let go of the key where the CSMS does not take it.
        /// </summary>
        protected void SendLater(CertificateEnrollmentAsk  Ask,
                                 Func<Task<String?>>       Send)
        {

            _ = Task.Run(async () => {

                    await Task.Delay(SigningRequestFollowsAfter, TimeProvider);

                    String? said;

                    try
                    {
                        said = await Send();
                    }
                    catch (Exception e)
                    {
                        said = e.Message;
                    }

                    if (said is null)
                        return;

                    if (OCPPConnecting.Enrollments.TryTake(Ask.RequestId, out var pending))
                        ForgetEnrolledKey(pending);

                    Log.Warning($"The signing request of the {Ask.CertificateType} of EnrollCertificate {Ask.RequestId} was not taken: {said}. The key made for it is gone again.",
                                "ocpp", "certificates", "security");

                }, CancellationToken.None);

        }

        #endregion

        #region (protected virtual) ForgetEnrolledKey(Pending)

        /// <summary>
        /// Let go of the key of an enrollment that gets no certificate: its
        /// signing request, unless the kind of node keeps the key elsewhere.
        /// </summary>
        protected virtual void ForgetEnrolledKey(PendingEnrollment Pending)
        {
            pendingOwnCertificates.TryRemove(Pending.KeyId, out _);
            Certificates.TryRemoveRequest(Pending.KeyId, out _, out _);
        }

        #endregion

        #region (protected) KeepWaiting(Ask, Target, KeyId) / TooMany() / LetGoOfExpiredEnrollments()

        /// <summary>
        /// Keep the key waiting for its certificate - in place of one that waits for
        /// the same - and let go of what is no longer waited for.
        /// </summary>
        protected Boolean KeepWaiting(CertificateEnrollmentAsk  Ask,
                                      String                    Target,
                                      String                    KeyId)
        {

            if (!OCPPConnecting.Enrollments.TryAdd(new PendingEnrollment(Ask.RequestId,
                                                                         Ask.CertificateType,
                                                                         Target,
                                                                         KeyId,
                                                                         Ask,
                                                                         TimeProvider.GetUtcNow()),
                                                   out var replaced,
                                                   out var expired))
            {
                return false;
            }

            foreach (var gone in expired.Append(replaced).OfType<PendingEnrollment>())
                LetGoOf(gone);

            return true;

        }

        protected CertificateEnrollmentResult TooMany()

            => CertificateEnrollmentResult.Reject(CertificateEnrollment.TooManyPendingRequests,
                                                  $"This {NodeNoun} keeps {CertificateEnrollment.MaxPendingEnrollments} keys waiting for their certificates already.");

        protected void LetGoOfExpiredEnrollments()
        {
            foreach (var gone in OCPPConnecting.Enrollments.Expire())
                LetGoOf(gone);
        }

        private void LetGoOf(PendingEnrollment Gone)
        {

            ForgetEnrolledKey(Gone);

            Log.Info($"The key {Gone.KeyId} of EnrollCertificate {Gone.RequestId} no longer waits for its certificate.", "ocpp", "certificates", "security");

        }

        #endregion

        #region (protected) TryAlgorithm(Ask, ...) / TryKeyUsages(Ask, ...)

        protected Boolean TryAlgorithm(CertificateEnrollmentAsk          Ask,
                                       out String?                       Algorithm,
                                       out CertificateEnrollmentResult?  Refused)
        {

            Algorithm  = null;
            Refused    = null;

            if (Ask.KeyAlgorithm is null)
                return true;

            if (KeyAlgorithm.Find(Ask.KeyAlgorithm) is not KeyAlgorithm found)
            {
                Refused = CertificateEnrollmentResult.Reject(CertificateEnrollment.KeyAlgorithmNotSupported,
                                                             $"This {NodeNoun} makes no key '{Ask.KeyAlgorithm}': {String.Join(", ", KeyAlgorithm.All.Select(one => one.Id))}.");
                return false;
            }

            Algorithm = found.Id;
            return true;

        }

        protected static Boolean TryKeyUsages(CertificateEnrollmentAsk          Ask,
                                              out IReadOnlyList<String>?        KeyUsages,
                                              out IReadOnlyList<String>?        ExtendedKeyUsages,
                                              out CertificateEnrollmentResult?  Refused)
        {

            KeyUsages          = null;
            ExtendedKeyUsages  = null;
            Refused            = null;

            if (Ask.Extension(CertificateEnrollment.KeyUsage) is not EnrollmentExtension usage)
                return true;

            KeyUsages          = usage.Texts("keyUsages");
            ExtendedKeyUsages  = usage.Texts("extendedKeyUsages");

            if (KeyUsages is null || ExtendedKeyUsages is null)
            {
                Refused = CertificateEnrollmentResult.Reject(CertificateEnrollment.InvalidExtension,
                                                             "The key usages and extended key usages are arrays of texts.");
                return false;
            }

            return true;

        }

        #endregion

        #region (protected) IdentityOf(Hash, Kind)

        /// <summary>
        /// The identity of the given kind a certificate hash names: by its serial
        /// number, which is unique per issuer, and the hash of its issuer's name.
        /// </summary>
        protected CertificateEntry? IdentityOf(CertificateHash  Hash,
                                               CertificateKind  Kind)
        {

            static String Plain(String Hex)
                => Hex.Replace(":", "").TrimStart('0').ToUpperInvariant();

            return Certificates.ByKind(Kind).
                                FirstOrDefault(entry => Plain(entry.SerialNumber) == Plain(Hash.SerialNumber));

        }

        #endregion

        #region (protected static) DistinguishedName(Subject) / WithMoreOf(Subject, Asked)

        /// <summary>
        /// The distinguished name of the given attributes, as the store reads one.
        /// </summary>
        protected static String DistinguishedName(CertificateSubject Subject)

            => String.Join(", ", Parts(Subject));

        /// <summary>
        /// The node's own subject, with what the CSMS may add to it: the
        /// organizational unit, the country and the serial number.
        /// </summary>
        protected static String WithMoreOf(String               Own,
                                           CertificateSubject?  Asked)
        {

            var parts = Parts(new CertificateSubject(null, null, Asked?.OrganizationalUnitName, Asked?.CountryName, Asked?.SerialNumber)).ToArray();

            if (parts.Length == 0)
                return Own;

            var own = Own.Contains('=')
                          ? Own
                          : $"CN={Escaped(Own)}";

            return String.Join(", ", parts.Prepend(own));

        }

        private static IEnumerable<String> Parts(CertificateSubject Subject)
        {
            if (Subject.CommonName             is String cn) yield return $"CN={Escaped(cn)}";
            if (Subject.OrganizationalUnitName is String ou) yield return $"OU={Escaped(ou)}";
            if (Subject.OrganizationName       is String o)  yield return $"O={Escaped(o)}";
            if (Subject.CountryName            is String c)  yield return $"C={Escaped(c)}";
            if (Subject.SerialNumber           is String sn) yield return $"SERIALNUMBER={Escaped(sn)}";
        }

        private static String Escaped(String Text)

            => String.Concat(Text.Select(character => character is ',' or '+' or '"' or '\\' or '<' or '>' or ';' or '='
                                                         ? "\\" + character
                                                         : character.ToString()));

        #endregion

    }

}
