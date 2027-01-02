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
using System.Security.Cryptography.X509Certificates;

using Org.BouncyCastle.Asn1;
using Org.BouncyCastle.Asn1.Ocsp;
using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.Math;
using Org.BouncyCastle.Ocsp;
using Org.BouncyCastle.X509;

using X509Certificate = Org.BouncyCastle.X509.X509Certificate;

#endregion

namespace cloud.charging.open.protocols.OCPP
{

    #region RevocationStatus

    /// <summary>
    /// What is known about the revocation of a certificate.
    /// </summary>
    public enum RevocationStatus
    {

        /// <summary>
        /// Its issuer has not revoked it.
        /// </summary>
        Good,

        /// <summary>
        /// Its issuer has revoked it.
        /// </summary>
        Revoked,

        /// <summary>
        /// Its issuer does not know it.
        /// </summary>
        Unknown,

        /// <summary>
        /// Nobody could be asked, or whoever answered is not its issuer.
        /// </summary>
        Failed

    }

    #endregion

    #region RevocationAnswer

    /// <summary>
    /// What was found out about the revocation of a certificate.
    /// </summary>
    /// <param name="Status">Whether it is revoked.</param>
    /// <param name="NextUpdate">Until when this may be relied on.</param>
    /// <param name="Response">The OCSP response as it came, DER encoded.</param>
    /// <param name="Issuer">The certificate of its issuer, where the answer has shown which one this is.</param>
    /// <param name="Why">Why nothing is known.</param>
    public sealed record RevocationAnswer(RevocationStatus   Status,
                                          DateTimeOffset     NextUpdate,
                                          Byte[]?            Response   = null,
                                          X509Certificate2?  Issuer     = null,
                                          String?            Why        = null);

    #endregion


    /// <summary>
    /// Asks the OCSP responders and the revocation lists of a PKI, for a CSMS whose charging stations
    /// cannot (C07, M06, M07).
    /// </summary>
    /// <remarks>
    /// OCPP names a certificate by the hashes of its issuer. The issuer itself is in the answer of its
    /// responder, or is one of the certificates known here: only then the answer can be verified, and
    /// what cannot be verified is <see cref="RevocationStatus.Failed"/>.
    ///
    /// The addresses come from certificates a vehicle has shown. See <see cref="MayAsk"/>.
    /// </remarks>
    /// <param name="Now">The time.</param>
    /// <param name="Roots">The certificates that are trusted.</param>
    public sealed class CertificateStatuses(Func<DateTimeOffset>                 Now,
                                            Func<IEnumerable<X509Certificate2>>  Roots)
    {

        #region Data

        /// <summary>
        /// How long a status may be relied on at most (M06.FR.10, M07.FR.09).
        /// </summary>
        public static readonly TimeSpan   MaxAge            = TimeSpan.FromDays(7);

        /// <summary>
        /// Clocks differ.
        /// </summary>
        private static readonly TimeSpan  Tolerance         = TimeSpan.FromMinutes(5);

        /// <summary>
        /// The largest answer that is read.
        /// </summary>
        public const            Int32     MaxAnswerLength   = 10 * 1024 * 1024;

        private const           Int32     MaxCached         = 10_000;

        private const           Int32     MaxIntermediates  = 8;

        private static readonly HttpClient httpClient       = new (new SocketsHttpHandler {
                                                                       AllowAutoRedirect         = false,
                                                                       PooledConnectionLifetime  = TimeSpan.FromMinutes(5)
                                                                   }) {
                                                                  Timeout                       = System.Threading.Timeout.InfiniteTimeSpan,
                                                                  MaxResponseContentBufferSize  = MaxAnswerLength
                                                              };

        private readonly ConcurrentDictionary<String, RevocationAnswer>  cache = new (StringComparer.OrdinalIgnoreCase);

        #endregion

        #region Properties

        /// <summary>
        /// The certificates between a root and the others that are known in advance. They are not trusted,
        /// but help to find the way to a root.
        /// </summary>
        public Func<IEnumerable<X509Certificate2>>  Intermediates    { get; init; } = () => [];

        /// <summary>
        /// Whether to ask at this address. All of http and https by default: an operator that wants its CSMS
        /// to reach the responders of some PKIs only, says so here.
        /// </summary>
        public Func<Uri, Boolean>                   MayAsk           { get; init; } = uri => true;

        /// <summary>
        /// How long to wait for an answer. A vehicle waits a minute at most.
        /// </summary>
        public TimeSpan                             Timeout          { get; init; } = TimeSpan.FromSeconds(10);

        #endregion


        #region AskOCSP(Hashes, URL, CancellationToken = default)

        /// <summary>
        /// Ask an OCSP responder about a certificate, unless its last answer is still good.
        /// </summary>
        /// <param name="Hashes">What names the certificate.</param>
        /// <param name="URL">The address of the responder.</param>
        /// <param name="CancellationToken">An optional token to cancel this.</param>
        public Task<RevocationAnswer> AskOCSP(CertificateHashes  Hashes,
                                              String             URL,
                                              CancellationToken  CancellationToken   = default)

            => FromTheCacheOr(
                   $"OCSP {Hashes.HashAlgorithm} {Hashes.IssuerNameHash} {Hashes.IssuerKeyHash} {Hashes.SerialNumber.TrimStart('0')}",
                   async () => {

                       var id        = CertificateIdOf(Hashes);
                       var request   = new OcspReq(
                                           new OcspRequest(
                                               new TbsRequest(
                                                   null,
                                                   new DerSequence(new Request(id.ToAsn1Object(), null)),
                                                   (X509Extensions?) null
                                               ),
                                               null
                                           )
                                       ).GetEncoded();

                       var response  = await Fetch(URL, request, CancellationToken);

                       return Read(response, Hashes);

                   }
               );

        #endregion

        #region AskCRL (Hashes, URL, CancellationToken = default)

        /// <summary>
        /// Look for a certificate in the revocation list of its issuer (M07.FR.04 - M07.FR.07).
        /// </summary>
        /// <param name="Hashes">What names the certificate.</param>
        /// <param name="URL">The address of the revocation list.</param>
        /// <param name="CancellationToken">An optional token to cancel this.</param>
        public Task<RevocationAnswer> AskCRL(CertificateHashes  Hashes,
                                             String             URL,
                                             CancellationToken  CancellationToken   = default)

            => FromTheCacheOr(
                   $"CRL {Hashes.HashAlgorithm} {Hashes.IssuerNameHash} {Hashes.IssuerKeyHash} {Hashes.SerialNumber.TrimStart('0')}",
                   async () => {

                       var list    = new X509Crl(await Fetch(URL, null, CancellationToken));

                       // A list of somebody else says nothing about this certificate.
                       var issuer  = TrustedIssuer(Hashes, [])
                                         ?? throw new InvalidDataException("The issuer of the certificate is not known.");

                       list.Verify(PublicKeyOf(issuer));

                       var now     = Now();

                       if (list.ThisUpdate.ToUniversalTime() > (now + Tolerance).UtcDateTime ||
                           list.NextUpdate?.ToUniversalTime() < now.UtcDateTime)
                       {
                           throw new InvalidDataException("The revocation list is not of today.");
                       }

                       return new RevocationAnswer(
                                  list.GetRevokedCertificate(new BigInteger(Hashes.SerialNumber, 16)) is null
                                      ? RevocationStatus.Good
                                      : RevocationStatus.Revoked,
                                  UntilWhen(list.NextUpdate),
                                  Issuer: issuer
                              );

                   }
               );

        #endregion

        #region (static) TryRead(Response, Hashes, out RevocationAnswer)

        /// <summary>
        /// Read what an OCSP response says about a certificate, without a look at who has signed it: whoever
        /// only passes it on, as a charging station does to a vehicle, leaves this to the one it is for.
        /// </summary>
        /// <param name="Response">The OCSP response, DER encoded.</param>
        /// <param name="Hashes">What names the certificate.</param>
        /// <param name="Status">What it says.</param>
        /// <param name="NextUpdate">Until when, where it says this.</param>
        public static Boolean TryRead(Byte[]                Response,
                                      CertificateHashes     Hashes,
                                      out RevocationStatus  Status,
                                      out DateTimeOffset?   NextUpdate)
        {

            Status      = RevocationStatus.Failed;
            NextUpdate  = null;

            try
            {

                var answer  = Find(BasicResponseOf(Response), Hashes);

                Status      = StatusOf(answer);
                NextUpdate  = answer.NextUpdate is DateTime nextUpdate
                                  ? new DateTimeOffset(nextUpdate.ToUniversalTime())
                                  : null;

                return true;

            }
            catch
            {
                return false;
            }

        }

        #endregion


        #region (private) FromTheCacheOr(Key, Ask)

        private async Task<RevocationAnswer> FromTheCacheOr(String                        Key,
                                                            Func<Task<RevocationAnswer>>  Ask)
        {

            var now = Now();

            if (cache.TryGetValue(Key, out var known))
            {

                if (known.NextUpdate > now)
                    return known;

                cache.TryRemove(Key, out _);

            }

            RevocationAnswer answer;

            try
            {
                answer = await Ask();
            }
            catch (Exception e)
            {
                // The next one may have more luck: this is not remembered.
                return new RevocationAnswer(RevocationStatus.Failed, now, Why: e.Message);
            }

            if (answer.NextUpdate > now)
            {

                if (cache.Count >= MaxCached)
                    foreach (var (key, one) in cache.OrderBy(entry => entry.Value.NextUpdate).Take(MaxCached / 10))
                        cache.TryRemove(key, out _);

                cache[Key] = answer;

            }

            return answer;

        }

        #endregion

        #region (private) Fetch(URL, Request, CancellationToken)

        private async Task<Byte[]> Fetch(String             URL,
                                         Byte[]?            Request,
                                         CancellationToken  CancellationToken)
        {

            if (!Uri.TryCreate(URL, UriKind.Absolute, out var uri) ||
               (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new InvalidDataException("This is no address of http or https.");
            }

            if (!MayAsk(uri))
                throw new InvalidDataException("Nobody at this address is asked.");

            using var waiting  = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken);
            waiting.CancelAfter(Timeout);

            using var request  = new HttpRequestMessage(Request is null ? HttpMethod.Get : HttpMethod.Post, uri);

            if (Request is not null)
            {
                request.Content = new ByteArrayContent(Request);
                request.Content.Headers.ContentType = new ("application/ocsp-request");
                request.Headers.Accept.Add(new ("application/ocsp-response"));
            }

            using var response = await httpClient.SendAsync(request, waiting.Token);

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadAsByteArrayAsync(waiting.Token);

        }

        #endregion

        #region (private) Read(Response, Hashes)

        /// <summary>
        /// Read an OCSP response, and verify it (RFC 6960, 3.2).
        /// </summary>
        private RevocationAnswer Read(Byte[]             Response,
                                      CertificateHashes  Hashes)
        {

            var response   = BasicResponseOf(Response);
            var answer     = Find(response, Hashes);
            var now        = Now();

            if (answer.ThisUpdate.ToUniversalTime() > (now + Tolerance).UtcDateTime ||
                answer.NextUpdate?.ToUniversalTime() < now.UtcDateTime)
            {
                throw new InvalidDataException("The OCSP response is not of today.");
            }

            var sent       = response.GetCerts();
            var issuer     = TrustedIssuer(Hashes, sent)
                                 ?? throw new InvalidDataException("The issuer of the certificate is not known, or not trusted.");
            var itsKey     = PublicKeyOf(issuer);

            // Either the issuer has signed it itself, or somebody it has given a certificate for this.
            var isSigned   = response.Verify(itsKey) ||
                             sent.Any(certificate => IsAResponderOf(certificate, itsKey, now) &&
                                                     response.Verify(certificate.GetPublicKey()));

            if (!isSigned)
                throw new InvalidDataException("The OCSP response is not signed by the issuer of the certificate.");

            return new RevocationAnswer(
                       StatusOf(answer),
                       UntilWhen(answer.NextUpdate),
                       Response,
                       issuer
                   );

        }


        private static Boolean IsAResponderOf(X509Certificate                                  Certificate,
                                              Org.BouncyCastle.Crypto.AsymmetricKeyParameter  KeyOfTheIssuer,
                                              DateTimeOffset                                   Now)
        {

            if (Certificate.GetExtendedKeyUsage()?.Contains(KeyPurposeID.id_kp_OCSPSigning) != true ||
               !Certificate.IsValid(Now.UtcDateTime))
            {
                return false;
            }

            try
            {
                Certificate.Verify(KeyOfTheIssuer);
                return true;
            }
            catch (Exception)
            {
                return false;
            }

        }


        private static BasicOcspResp BasicResponseOf(Byte[] Response)
        {

            var response = new OcspResp(Response);

            return response.Status == OcspRespStatus.Successful && response.GetResponseObject() is BasicOcspResp basic
                       ? basic
                       : throw new InvalidDataException($"The OCSP responder has not answered the question: {response.Status}.");

        }


        private static SingleResp Find(BasicOcspResp      Response,
                                       CertificateHashes  Hashes)

            => Response.Responses.FirstOrDefault(single => Hashes.IsTheSameAs(HashesOf(single.GetCertID())))
                   ?? throw new InvalidDataException("The OCSP response is about another certificate.");


        private static RevocationStatus StatusOf(SingleResp Answer)

            => Answer.GetCertStatus() switch {
                   null           => RevocationStatus.Good,
                   RevokedStatus  => RevocationStatus.Revoked,
                   _              => RevocationStatus.Unknown
               };


        private DateTimeOffset UntilWhen(DateTime? NextUpdate)
        {

            var latest = Now() + MaxAge;

            // Without this there is something newer at any time.
            if (NextUpdate is not DateTime nextUpdate)
                return Now();

            var stated = new DateTimeOffset(nextUpdate.ToUniversalTime());

            return stated < latest
                       ? stated
                       : latest;

        }

        #endregion

        #region (private) TrustedIssuer(Hashes, Sent)

        /// <summary>
        /// The certificate of the issuer, where there is a way from it to a certificate that is trusted.
        /// </summary>
        private X509Certificate2? TrustedIssuer(CertificateHashes             Hashes,
                                                IEnumerable<X509Certificate>  Sent)
        {

            var roots    = Roots().ToArray();
            var between  = Intermediates().
                               Concat(Sent.Take(MaxIntermediates).Select(certificate => X509CertificateLoader.LoadCertificate(certificate.GetEncoded()))).
                               ToArray();

            return roots.Concat(between).
                         FirstOrDefault(certificate => Hashes.IsIssuedBy(certificate) &&
                                                       VehicleCertificates.Check(certificate, between, roots, Now()).IsValid);

        }

        #endregion

        #region (private static) CertificateIdOf(Hashes) / HashesOf(CertificateId) / PublicKeyOf(Certificate)

        private static readonly (String Name, DerObjectIdentifier Id)[] hashAlgorithms = [
            ("SHA256",  Org.BouncyCastle.Asn1.Nist.NistObjectIdentifiers.IdSha256),
            ("SHA384",  Org.BouncyCastle.Asn1.Nist.NistObjectIdentifiers.IdSha384),
            ("SHA512",  Org.BouncyCastle.Asn1.Nist.NistObjectIdentifiers.IdSha512)
        ];


        private static CertificateID CertificateIdOf(CertificateHashes Hashes)
        {

            var algorithm = hashAlgorithms.FirstOrDefault(one => String.Equals(one.Name, Hashes.HashAlgorithm, StringComparison.OrdinalIgnoreCase)).Id
                                ?? throw new InvalidDataException($"'{Hashes.HashAlgorithm}' is no hash algorithm OCPP names a certificate with.");

            return new CertificateID(
                       new CertID(
                           new AlgorithmIdentifier(algorithm, DerNull.Instance),
                           new DerOctetString(Convert.FromHexString(Hashes.IssuerNameHash)),
                           new DerOctetString(Convert.FromHexString(Hashes.IssuerKeyHash)),
                           new DerInteger    (new BigInteger(Hashes.SerialNumber, 16))
                       )
                   );

        }


        private static CertificateHashes HashesOf(CertificateID Id)

            => new (
                   hashAlgorithms.FirstOrDefault(one => one.Id.Equals(Id.ToAsn1Object().HashAlgorithm.Algorithm)).Name ?? "",
                   Convert.ToHexString(Id.GetIssuerNameHash()),
                   Convert.ToHexString(Id.GetIssuerKeyHash()),
                   Id.SerialNumber.ToString(16)
               );


        private static Org.BouncyCastle.Crypto.AsymmetricKeyParameter PublicKeyOf(X509Certificate2 Certificate)
            => new X509Certificate(Certificate.RawData).GetPublicKey();

        #endregion

    }

}
