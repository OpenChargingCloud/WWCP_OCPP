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

using System.Security.Cryptography.X509Certificates;

using cloud.charging.open.protocols.OCPP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// Whether the contract certificate of an electric vehicle is good, for a CSMS that is asked with an
    /// Authorize (C07).
    /// </summary>
    /// <remarks>
    /// What could not be checked is no good: a vehicle whose certificates nobody could ask about is told
    /// CertChainError (C07.FR.17).
    /// </remarks>
    /// <param name="Statuses">Who asks the OCSP responders.</param>
    /// <param name="Roots">The certificates contracts go back to.</param>
    /// <param name="Now">The time.</param>
    public sealed class ContractCertificates(CertificateStatuses                  Statuses,
                                             Func<IEnumerable<X509Certificate2>>  Roots,
                                             Func<DateTimeOffset>                 Now)
    {

        #region Data

        /// <summary>
        /// A contract certificate, two certificates of its provider, and a root: some more, to be generous.
        /// </summary>
        private const Int32 MaxCertificates = 8;

        #endregion

        #region Properties

        /// <summary>
        /// Who asks the OCSP responders.
        /// </summary>
        public CertificateStatuses  Statuses                       { get; } = Statuses;

        /// <summary>
        /// Whether a certificate that names no OCSP responder is good nevertheless. It is not by default.
        /// </summary>
        public Boolean              AcceptsWithoutAResponder       { get; init; }

        #endregion


        #region Check(IdToken, Chain, CancellationToken = default)

        /// <summary>
        /// Check the certificates of a contract the charging station could not check itself (C07.FR.06).
        /// </summary>
        /// <param name="IdToken">The contract the vehicle claims to have.</param>
        /// <param name="Chain">Its certificate, followed by those of its issuers.</param>
        /// <param name="CancellationToken">An optional token to cancel this.</param>
        public async Task<AuthorizeCertificateStatus> Check(IdToken            IdToken,
                                                            CertificateChain   Chain,
                                                            CancellationToken  CancellationToken   = default)
        {

            X509Certificate2[] certificates;

            try
            {
                certificates = [.. Chain.Take(MaxCertificates + 1).Select(one => one.Parsed ?? throw new InvalidDataException())];
            }
            catch (Exception)
            {
                return AuthorizeCertificateStatus.CertChainError;
            }

            if (certificates.Length is 0 or > MaxCertificates)
                return AuthorizeCertificateStatus.CertChainError;

            // Somebody else's contract is no reason to charge.
            if (!VehicleCertificates.IsForContract(certificates[0], IdToken.Value))
                return AuthorizeCertificateStatus.CertChainError;

            var path = VehicleCertificates.Check(certificates[0], certificates.Skip(1), Roots(), Now());

            if (!path.IsValid)
                return path.Problem == CertificatePathProblems.Expired
                           ? AuthorizeCertificateStatus.CertificateExpired   // C07.FR.15
                           : AuthorizeCertificateStatus.CertChainError;      // C07.FR.17

            return await Ask(
                             VehicleCertificates.HashesOf(path.Certificates).Select(one => (one.Hashes, one.Responder)),
                             CancellationToken
                         );

        }

        #endregion

        #region Check(HashData,       CancellationToken = default)

        /// <summary>
        /// Ask about the certificates of a contract the charging station has checked itself (C07.FR.05).
        /// </summary>
        /// <param name="HashData">What names them.</param>
        /// <param name="CancellationToken">An optional token to cancel this.</param>
        public Task<AuthorizeCertificateStatus> Check(IEnumerable<OCSPRequestData>  HashData,
                                                      CancellationToken             CancellationToken   = default)

            => Ask(
                   HashData.Take(MaxCertificates).Select(one => (one.ToHashes(), (String?) one.ResponderURL.ToString())),
                   CancellationToken
               );

        #endregion

        #region (private) Ask(Certificates, CancellationToken)

        private async Task<AuthorizeCertificateStatus> Ask(IEnumerable<(CertificateHashes Hashes, String? Responder)>  Certificates,
                                                           CancellationToken                                           CancellationToken)
        {

            // The vehicle waits: all of them are asked at once.
            var answers = await Task.WhenAll(
                                    Certificates.Select(async one => one.Responder is null
                                                                         ? AcceptsWithoutAResponder
                                                                               ? RevocationStatus.Good
                                                                               : RevocationStatus.Failed
                                                                         : (await Statuses.AskOCSP(one.Hashes, one.Responder, CancellationToken)).Status)
                                );

            // C07.FR.16, before C07.FR.17
            return answers.Contains(RevocationStatus.Revoked)
                       ? AuthorizeCertificateStatus.CertificateRevoked
                       : answers.Length > 0 && answers.All(status => status == RevocationStatus.Good)
                             ? AuthorizeCertificateStatus.Accepted
                             : AuthorizeCertificateStatus.CertChainError;

        }

        #endregion

    }


    /// <summary>
    /// The names of certificates, in the words of OCPP and in those of <see cref="CertificateStatuses"/>.
    /// </summary>
    public static class CertificateHashesExtensions
    {

        /// <summary>
        /// What names this certificate.
        /// </summary>
        public static CertificateHashes ToHashes(this OCSPRequestData Certificate)
            => new (Certificate.HashAlgorithm.ToString(), Certificate.IssuerNameHash, Certificate.IssuerKeyHash, Certificate.SerialNumber);

        /// <summary>
        /// What names this certificate.
        /// </summary>
        public static CertificateHashes ToHashes(this CertificateHashData Certificate)
            => new (Certificate.HashAlgorithm.ToString(), Certificate.IssuerNameHash, Certificate.IssuerPublicKeyHash, Certificate.SerialNumber);

    }

}
