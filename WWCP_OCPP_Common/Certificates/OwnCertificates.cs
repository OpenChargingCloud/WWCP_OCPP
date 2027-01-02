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

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

#endregion

namespace cloud.charging.open.protocols.OCPP
{

    /// <summary>
    /// A certificate a charging station has the private key of.
    /// </summary>
    public sealed class OwnCertificate
    {

        #region Data

        private readonly Byte[] privateKey;

        #endregion

        #region Properties

        /// <summary>
        /// The certificate, with its private key.
        /// </summary>
        public X509Certificate2                 Certificate    { get; }

        /// <summary>
        /// The certificate authorities between it and its root, the one that issued it first.
        /// </summary>
        public IReadOnlyList<X509Certificate2>  Issuers        { get; }

        /// <summary>
        /// The certificate and its issuers: what is shown to the other side of a TLS connection.
        /// </summary>
        public X509Certificate2[]               Chain
            => [ Certificate, .. Issuers ];

        #endregion

        #region Constructor(s)

        /// <param name="Certificate">The certificate, without its private key.</param>
        /// <param name="Issuers">The certificate authorities between it and its root.</param>
        /// <param name="PrivateKey">Its private key, in PKCS#8.</param>
        internal OwnCertificate(X509Certificate2               Certificate,
                                IEnumerable<X509Certificate2>  Issuers,
                                Byte[]                         PrivateKey)
        {

            using var key       = ECDsa.Create();
            key.ImportPkcs8PrivateKey(PrivateKey, out _);

            // Windows does not use a private key for TLS that is in the memory only: out to PKCS#12
            // and in again.
            using var together  = Certificate.CopyWithPrivateKey(key);

            this.Certificate    = X509CertificateLoader.LoadPkcs12(together.Export(X509ContentType.Pfx), null);
            this.Issuers        = [.. Issuers];
            this.privateKey     = PrivateKey;

        }

        #endregion


        #region (internal) ToJSON() / (static) TryParse(JSON)

        internal JObject ToJSON()

            => new (
                   new JProperty("certificate",  Certificate.ExportCertificatePem()),
                   new JProperty("issuers",      new JArray(Issuers.Select(issuer => issuer.ExportCertificatePem()))),
                   new JProperty("privateKey",   Convert.ToBase64String(privateKey))
               );

        internal static OwnCertificate? TryParse(JToken? JSON)
        {

            if (JSON is not JObject json)
                return null;

            try
            {
                return new OwnCertificate(
                           X509Certificate2.CreateFromPem(json["certificate"]!.Value<String>()!),
                           [.. (json["issuers"] as JArray ?? []).Select(issuer => X509Certificate2.CreateFromPem(issuer.Value<String>()!))],
                           Convert.FromBase64String(json["privateKey"]!.Value<String>()!)
                       );
            }
            catch (Exception e)
            {
                DebugX.LogException(e, "A certificate of this charging station can not be read");
                return null;
            }

        }

        #endregion

    }


    /// <summary>
    /// A certificate a charging station has asked for: the key is there, the certificate is not.
    /// </summary>
    public sealed class CertificateAskedFor
    {

        #region Properties

        /// <summary>
        /// The identification of the request.
        /// </summary>
        public Int32     RequestId           { get; }

        /// <summary>
        /// What the certificate is for, by its OCPP name.
        /// </summary>
        public String    Use                 { get; }

        /// <summary>
        /// The certificate signing request, in PEM.
        /// </summary>
        public String    SigningRequest      { get; }

        /// <summary>
        /// The common name that was asked for.
        /// </summary>
        public String    CommonName          { get; }

        /// <summary>
        /// The type of the root certificates it has to come from, by its OCPP name.
        /// </summary>
        public String    TypeOfItsRoot       { get; }

        /// <summary>
        /// The public key, as a certificate has it.
        /// </summary>
        internal Byte[]  PublicKey           { get; }

        internal Byte[]  PrivateKey          { get; }

        #endregion

        #region Constructor(s)

        internal CertificateAskedFor(Int32    RequestId,
                                     String   Use,
                                     String   CommonName,
                                     String   Organization,
                                     String   TypeOfItsRoot,
                                     ECCurve  Curve)
        {

            using var key       = ECDsa.Create(Curve);

            // A00.FR.509, A00.FR.511
            var subject         = new X500DistinguishedNameBuilder();
            subject.AddOrganizationName(Organization);
            subject.AddCommonName      (CommonName);

            // A00.FR.505, A00.FR.512
            var request         = new CertificateRequest(subject.Build(), key, HashAlgorithmName.SHA256);
            request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));

            this.RequestId      = RequestId;
            this.Use            = Use;
            this.CommonName     = CommonName;
            this.TypeOfItsRoot  = TypeOfItsRoot;
            this.SigningRequest = request.CreateSigningRequestPem();
            this.PublicKey      = request.PublicKey.EncodedKeyValue.RawData;
            this.PrivateKey     = key.ExportPkcs8PrivateKey();

        }

        #endregion

    }


    /// <summary>
    /// The certificates a charging station keeps itself, for both OCPP versions: its own ones with
    /// their private keys (use cases A02 and A03), and whom it trusts (M05).
    /// </summary>
    /// <remarks>
    /// A private key leaves the station neither through OCPP nor in any other way (A02.FR.05). When
    /// there is a directory for the certificates the keys are in there as they are: it is up to the
    /// operating system to let nobody else read it.
    /// </remarks>
    public sealed class OwnCertificates
    {

        #region Data

        private readonly Lock                                gate      = new();
        private readonly Func<DateTimeOffset>                now;
        private readonly CertificateSources                  sources;
        private readonly String                              typeOfTheRoots;
        private readonly String                              mainUse;
        private readonly JSONFile?                           file;

        private readonly List<CertificateAskedFor>           askedFor  = [];
        private readonly Dictionary<String, OwnCertificate>  others    = [];
        private          OwnCertificate?                     inUse;
        private          OwnCertificate?                     renewed;
        private          String?                             fallbackRoot;
        private          Int32                               lastRequestId;

        #endregion

        #region Properties

        /// <summary>
        /// Whether a new root certificate has to be signed by the one it replaces (M05.FR.09 - M05.FR.16).
        /// </summary>
        public Boolean          AdditionalRootCertificateCheck    { get; }

        /// <summary>
        /// The largest number of certificates that can be installed (M05.FR.06).
        /// </summary>
        public Int32            MaxCertificates                   { get; }

        /// <summary>
        /// The certificate the station shows, where it was given one since it started.
        /// </summary>
        public OwnCertificate?  InUse
        {
            get
            {
                lock (gate)
                    return inUse;
            }
        }

        /// <summary>
        /// A new certificate that has not been shown successfully yet.
        /// </summary>
        public OwnCertificate?  Renewed
        {
            get
            {
                lock (gate)
                    return renewed;
            }
        }

        /// <summary>
        /// Whether there is a new certificate, or a new root, that has not worked yet: the next boot
        /// is an occasion to try it.
        /// </summary>
        public Boolean          HasSomethingNew
        {
            get
            {
                lock (gate)
                    return renewed is not null || FallbackRoot() is not null;
            }
        }

        /// <summary>
        /// The number of certificates that are installed.
        /// </summary>
        public Int32            Count
        {
            get
            {

                var roots = sources.Installed([]).Count;

                lock (gate)
                    return roots + others.Count + (inUse is null ? 0 : 1) + (renewed is null ? 0 : 1);

            }
        }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// The certificates a charging station keeps itself.
        /// </summary>
        /// <param name="Now">The time of the charging station.</param>
        /// <param name="Sources">Its root certificates.</param>
        /// <param name="TypeOfTheRoots">The type of the root certificates of its CSMS, by its OCPP name.</param>
        /// <param name="MainUse">What the certificate it shows to its CSMS is for, by its OCPP name.</param>
        /// <param name="AdditionalRootCertificateCheck">Whether a new root certificate has to be signed by the one it replaces.</param>
        /// <param name="MaxCertificates">The largest number of certificates that can be installed.</param>
        /// <param name="Directory">Where to keep them, or null for the memory of this process.</param>
        public OwnCertificates(Func<DateTimeOffset>  Now,
                               CertificateSources    Sources,
                               String                TypeOfTheRoots,
                               String                MainUse,
                               Boolean               AdditionalRootCertificateCheck,
                               Int32                 MaxCertificates,
                               String?               Directory   = null)
        {

            this.now                             = Now;
            this.sources                         = Sources;
            this.typeOfTheRoots                  = TypeOfTheRoots;
            this.mainUse                         = MainUse;
            this.AdditionalRootCertificateCheck  = AdditionalRootCertificateCheck;
            this.MaxCertificates                 = MaxCertificates;

            // Not the numbers of the last time: an answer to one of those is none of ours any more.
            this.lastRequestId                   = RandomNumberGenerator.GetInt32(1, 1_000_000_000);

            if (Directory is not null)
            {
                this.file = new JSONFile(Path.Combine(Directory, "certificates.json"));
                Restore();
            }

        }

        #endregion


        #region AskFor(Use, CommonName, Organization, TypeOfItsRoot, Curve)

        /// <summary>
        /// Make a new key, and a request to have it signed (A02.FR.02, A02.FR.03). What was asked for
        /// the same use before is of no interest any more.
        /// </summary>
        /// <param name="Use">What the certificate is for, by its OCPP name.</param>
        /// <param name="CommonName">Its common name: the serial number of the station, or the SECC identification.</param>
        /// <param name="Organization">The organization it belongs to.</param>
        /// <param name="TypeOfItsRoot">The type of the root certificates it has to come from, by its OCPP name.</param>
        /// <param name="Curve">The elliptic curve of the key.</param>
        public CertificateAskedFor AskFor(String   Use,
                                          String   CommonName,
                                          String   Organization,
                                          String   TypeOfItsRoot,
                                          ECCurve  Curve)
        {

            var asked = new CertificateAskedFor(
                            Interlocked.Increment(ref lastRequestId),
                            Use,
                            CommonName,
                            Organization,
                            TypeOfItsRoot,
                            Curve
                        );

            lock (gate)
            {
                askedFor.RemoveAll(before => before.Use == Use);
                askedFor.Add(asked);
            }

            return asked;

        }

        #endregion

        #region IsWaitingFor(Asked) / Forget(Asked)

        /// <summary>
        /// Whether this certificate is still to come.
        /// </summary>
        public Boolean IsWaitingFor(CertificateAskedFor Asked)
        {
            lock (gate)
                return askedFor.Contains(Asked);
        }

        /// <summary>
        /// This certificate will not come.
        /// </summary>
        public void Forget(CertificateAskedFor Asked)
        {
            lock (gate)
                askedFor.Remove(Asked);
        }

        #endregion

        #region Take(Chain, RequestId, WillBeShown)

        /// <summary>
        /// Here is a certificate the station has asked for.
        /// </summary>
        /// <param name="Chain">The certificate and its issuers.</param>
        /// <param name="RequestId">The identification of the request it is the answer to, where the other side says so.</param>
        /// <param name="WillBeShown">Whether the station shows such a certificate to its CSMS right now: then it has to work there before the old one is discarded.</param>
        /// <returns>What to answer, and what was asked for: null where nothing was.</returns>
        public (CertificateAnswer Answer, CertificateAskedFor? Asked) Take(CertificateChain  Chain,
                                                                           Int32?            RequestId,
                                                                           Boolean           WillBeShown)
        {

            var chain  = Chain.Select(certificate => certificate.Parsed).ToArray();
            var key    = chain.FirstOrDefault()?.PublicKey.EncodedKeyValue.RawData;

            lock (gate)
            {

                // A02.FR.27
                var asked = RequestId.HasValue
                                ? askedFor.FirstOrDefault(asked => asked.RequestId == RequestId)
                                : askedFor.FirstOrDefault(asked => key is not null && asked.PublicKey.AsSpan().SequenceEqual(key))
                                      ?? askedFor.LastOrDefault();

                if (asked is null)
                    return (CertificateAnswer.Rejected("NotFound", "Nobody here has asked for this certificate."), null);

                // Whatever comes of it: this was the answer (A02.FR.20).
                askedFor.Remove(asked);

                if (WhatIsWrongWith(chain, asked) is String wrong)
                    return (CertificateAnswer.Rejected("InvalidCertificate", wrong), asked);

                var own   = new OwnCertificate(
                                chain[0]!,
                                chain.Skip(1).OfType<X509Certificate2>().Where(issuer => !IsARoot(issuer)),
                                asked.PrivateKey
                            );

                if (asked.Use != mainUse)
                    others[asked.Use]  = own;

                else if (WillBeShown)
                    renewed            = own;

                else
                {
                    inUse              = own;
                    renewed            = null;
                }

                Save();

                return (CertificateAnswer.Accepted, asked);

            }

        }

        #endregion

        #region (private) WhatIsWrongWith(Chain, Asked) / IsARoot(Certificate)

        /// <summary>
        /// Why this is not the certificate that was asked for, or null where it is (A02.FR.06).
        /// </summary>
        private String? WhatIsWrongWith(X509Certificate2?[]  Chain,
                                        CertificateAskedFor  Asked)
        {

            if (Chain.Length == 0 || Chain.Any(certificate => certificate is null))
                return "This is no chain of PEM encoded X.509 certificates.";

            var certificate = Chain[0]!;

            if (!certificate.PublicKey.EncodedKeyValue.RawData.AsSpan().SequenceEqual(Asked.PublicKey))
                return "The certificate is for another key.";

            if (WhenIsItValid(certificate) is String when)
                return when;

            // A00.FR.507
            if (certificate.SerialNumber.Trim('0').Length == 0)
                return "The certificate has no serial number.";

            // A00.FR.508, A00.FR.511
            if (certificate.GetNameInfo(X509NameType.SimpleName, false) != Asked.CommonName)
                return $"The common name of the certificate is not '{Asked.CommonName}'.";

            if (!certificate.SubjectName.EnumerateRelativeDistinguishedNames().Any(name => !name.HasMultipleElements && name.GetSingleElementType().Value == "2.5.4.10"))
                return "The certificate names no organization.";

            #region Where it comes from

            var roots = sources.Installed([ Asked.TypeOfItsRoot ]).Select(installed => installed.Certificate).ToArray();

            if (roots.Length == 0)
                return $"There is no {Asked.TypeOfItsRoot} the certificate could come from.";

            using var chain = new X509Chain();

            chain.ChainPolicy.TrustMode                    = X509ChainTrustMode.CustomRootTrust;
            chain.ChainPolicy.RevocationMode               = X509RevocationMode.NoCheck;
            chain.ChainPolicy.DisableCertificateDownloads  = true;
            chain.ChainPolicy.VerificationTime             = now().LocalDateTime;
            chain.ChainPolicy.CustomTrustStore.AddRange(roots);
            chain.ChainPolicy.ExtraStore.      AddRange(Chain.Skip(1).OfType<X509Certificate2>().ToArray());

            if (!chain.Build(certificate) && !EndsAtATrustedOne(chain))
                return $"The certificate does not come from a {Asked.TypeOfItsRoot}: {String.Join(", ", chain.ChainStatus.Select(status => status.Status))}.";

            #endregion

            return null;

        }

        /// <summary>
        /// Whether the only thing wrong with this chain is that it ends too early, and it does so at
        /// a certificate that is trusted. That is what becomes of a root certificate that was signed by the
        /// one it replaces (M05.FR.10): .NET takes only those that have signed themselves for a root.
        /// </summary>
        /// <param name="Chain">A chain that was built, and is not valid.</param>
        public static Boolean EndsAtATrustedOne(X509Chain Chain)

            => Chain.ChainPolicy.TrustMode == X509ChainTrustMode.CustomRootTrust                    &&
               Chain.ChainStatus.Length > 0                                                         &&
               Chain.ChainStatus.All(status => status.Status == X509ChainStatusFlags.PartialChain)  &&
               Chain.ChainElements.Skip(1).LastOrDefault()?.Certificate is X509Certificate2 last    &&
               Chain.ChainPolicy.CustomTrustStore.Any(trusted => trusted.RawData.AsSpan().SequenceEqual(last.RawData));

        private static Boolean IsARoot(X509Certificate2 Certificate)
            => Certificate.SubjectName.RawData.AsSpan().SequenceEqual(Certificate.IssuerName.RawData);

        private String? WhenIsItValid(X509Certificate2 Certificate)

            => now() < Certificate.NotBefore
                   ? $"The certificate is not valid before {Certificate.NotBefore.ToUniversalTime():o}."
                   : now() > Certificate.NotAfter
                         ? $"The certificate has expired at {Certificate.NotAfter.ToUniversalTime():o}."
                         : null;

        #endregion


        #region Worked(WithTheNewOne) / HasAValidOne

        /// <summary>
        /// The station has connected to its CSMS, and has shown a certificate: the other one is
        /// discarded (A02.FR.10).
        /// </summary>
        /// <param name="WithTheNewOne">Whether it was the new certificate.</param>
        /// <returns>Whether a new certificate was discarded.</returns>
        public Boolean Worked(Boolean WithTheNewOne)
        {
            lock (gate)
            {

                if (renewed is null)
                    return false;

                if (WithTheNewOne)
                    inUse = renewed;

                renewed = null;
                Save();

                return !WithTheNewOne;

            }
        }

        /// <summary>
        /// Whether there is a certificate the station could show now (A05.FR.03).
        /// </summary>
        public Boolean HasAValidOne
        {
            get
            {
                lock (gate)
                    return (renewed ?? inUse) is OwnCertificate own && WhenIsItValid(own.Certificate) is null;
            }
        }

        #endregion

        #region ToBeRenewed(Given = null)

        /// <summary>
        /// The certificates that expire within a month (A03.FR.02), each with its use.
        /// </summary>
        /// <param name="Given">The certificate the station was started with, which it shows as long as it has no other one.</param>
        public IEnumerable<(String Use, X509Certificate2 Certificate)> ToBeRenewed(X509Certificate2? Given = null)
        {

            (String Use, X509Certificate2 Certificate)[] all;

            lock (gate)
                all = [.. others.Select(other => (other.Key, other.Value.Certificate)),
                       .. (renewed ?? inUse)?.Certificate is X509Certificate2 own
                              ? new[] { (mainUse, own) }
                              : Given is not null
                                    ? new[] { (mainUse, Given) }
                                    : [] ];

            return all.Where(one => {

                var from = new DateTimeOffset(one.Certificate.NotBefore);
                var due  = new DateTimeOffset(one.Certificate.NotAfter).AddMonths(-1);

                // One that is made for less than a month would be renewed all the time.
                if (due <= from)
                    due  = from + (one.Certificate.NotAfter - one.Certificate.NotBefore) * 2 / 3;

                return now() >= due;

            }).ToArray();

        }

        #endregion

        #region Others / HashesOf(Own, TypeOfItsRoot) / IsTheOneItShows(Hashes) / Delete(Hashes, TypeOfItsRoot)

        /// <summary>
        /// The certificates that are not shown to the CSMS, each with its use: those of ISO 15118.
        /// </summary>
        public IReadOnlyList<(String Use, OwnCertificate Certificate)> Others
        {
            get
            {
                lock (gate)
                    return [.. others.Select(other => (other.Key, other.Value))];
            }
        }

        /// <summary>
        /// The hashes OCPP names a certificate and its issuers by, each with the key of its issuer.
        /// </summary>
        /// <param name="Own">The certificate.</param>
        /// <param name="TypeOfItsRoot">The type of its root, by its OCPP name.</param>
        public IReadOnlyList<CertificateHashes> HashesOf(OwnCertificate  Own,
                                                         String          TypeOfItsRoot,
                                                         String          HashAlgorithm   = "SHA256")
        {

            var roots  = sources.Installed([ TypeOfItsRoot ]).Select(installed => installed.Certificate).ToArray();
            var chain  = Own.Chain;

            return [.. chain.Select((certificate, index) => CertificateHashes.Of(
                                                                certificate,
                                                                HashAlgorithm,
                                                                chain.Skip(index + 1).Concat(roots).
                                                                      FirstOrDefault(issuer => issuer.SubjectName.RawData.AsSpan().SequenceEqual(certificate.IssuerName.RawData))
                                                            ))];

        }

        /// <summary>
        /// Whether these are the hashes of the certificate the station shows to its CSMS: that one is
        /// not deleted (M04.FR.06).
        /// </summary>
        public Boolean IsTheOneItShows(CertificateHashes Hashes)
        {

            OwnCertificate[] own;

            lock (gate)
                own = [.. new[] { inUse, renewed }.OfType<OwnCertificate>()];

            return own.Any(one => Is(one, typeOfTheRoots, Hashes));

        }

        /// <summary>
        /// Delete another certificate of the station, together with its issuers (M04.FR.02, M04.FR.08).
        /// </summary>
        /// <param name="Hashes">The hashes of the certificate.</param>
        /// <param name="TypeOfItsRoot">The type of its root, by its OCPP name.</param>
        public Boolean Delete(CertificateHashes  Hashes,
                              String             TypeOfItsRoot)
        {

            foreach (var (use, own) in Others)
                if (Is(own, TypeOfItsRoot, Hashes))
                {
                    lock (gate)
                    {
                        others.Remove(use);
                        Save();
                    }
                    return true;
                }

            return false;

        }

        private Boolean Is(OwnCertificate     Own,
                           String             TypeOfItsRoot,
                           CertificateHashes  Hashes)

            => Hashes.Names(Own.Certificate) ||
               HashesOf(Own, TypeOfItsRoot, Hashes.HashAlgorithm)[0].IsTheSameAs(Hashes);

        #endregion


        #region InstallAsync(CertificateType, CertificateGroup, Certificate, Sender, CancellationToken = default)

        /// <summary>
        /// Install a root certificate, when it is good for one.
        /// </summary>
        /// <param name="CertificateType">The type, by its OCPP name.</param>
        /// <param name="CertificateGroup">The group of the type, or null.</param>
        /// <param name="Certificate">The certificate as it was sent.</param>
        /// <param name="Sender">Who sent it.</param>
        /// <param name="CancellationToken">To give up.</param>
        public async Task<CertificateAnswer> InstallAsync(String             CertificateType,
                                                          String?            CertificateGroup,
                                                          Certificate        Certificate,
                                                          String?            Sender,
                                                          CancellationToken  CancellationToken   = default)
        {

            // Whoever keeps certificates of this type decides about them.
            if (Certificate.Parsed is not X509Certificate2 parsed ||
                !ReferenceEquals(sources.For(CertificateType), sources.Default))
            {
                return await sources.InstallAsync(CertificateType, CertificateGroup, Certificate, Sender, CancellationToken);
            }

            // M05.FR.07
            if (WhenIsItValid(parsed) is String when)
                return CertificateAnswer.Rejected("InvalidCertificate", when);

            if (parsed.Extensions.OfType<X509BasicConstraintsExtension>().FirstOrDefault()?.CertificateAuthority != true)
                return CertificateAnswer.Rejected("InvalidCertificate", "This is no certificate of a certificate authority.");

            var before    = sources.Installed([ CertificateType ]).Select(installed => installed.Certificate).ToArray();
            var isThere   = before.Any(certificate => certificate.RawData.AsSpan().SequenceEqual(parsed.RawData));
            var replaces  = !isThere && AdditionalRootCertificateCheck && before.Length > 0 &&
                             String.Equals(CertificateType, typeOfTheRoots, StringComparison.OrdinalIgnoreCase);

            X509Certificate2?  old      = null;
            X509Certificate2?  dropped  = null;

            if (replaces)
            {

                // As long as the last new one has not worked the old one is the one in use.
                lock (gate)
                    old  = FallbackRoot();

                if (old is not null)
                    dropped  = before.FirstOrDefault(certificate => certificate.Thumbprint != old.Thumbprint);

                old     ??= before.FirstOrDefault(certificate => IsSignedBy(parsed, certificate));

                // M05.FR.10, M05.FR.11
                if (old is null || !IsSignedBy(parsed, old))
                    return CertificateAnswer.Rejected("InvalidCertificate", $"The new {CertificateType} is not signed by the one it replaces.");

            }

            // M05.FR.06
            if (!isThere && dropped is null && Count >= MaxCertificates)
                return CertificateAnswer.Rejected("OutOfStorage", $"There are {MaxCertificates} certificates already.");

            var answer    = await sources.InstallAsync(CertificateType, CertificateGroup, Certificate, Sender, CancellationToken);

            if (answer.Status == CertificateAnswerStatus.Accepted)
            {

                // M05.FR.12
                if (old is not null)
                {

                    lock (gate)
                        fallbackRoot = old.Thumbprint;

                    if (dropped is not null)
                        await sources.Default.DeleteAsync(CertificateHashes.Of(dropped), Sender, CancellationToken);

                }

                lock (gate)
                    Save();

            }

            return answer;

        }

        #endregion

        #region (private static) IsSignedBy(Certificate, Issuer)

        private static Boolean IsSignedBy(X509Certificate2  Certificate,
                                          X509Certificate2  Issuer)
        {

            if (!Certificate.IssuerName.RawData.AsSpan().SequenceEqual(Issuer.SubjectName.RawData))
                return false;

            try
            {

                var parser = new Org.BouncyCastle.X509.X509CertificateParser();

                parser.ReadCertificate(Certificate.RawData).Verify(parser.ReadCertificate(Issuer.RawData).GetPublicKey());

                return true;

            }
            catch (Exception)
            {
                return false;
            }

        }

        #endregion

        #region Roots / RootsToTry(ItIsTheSameCSMS) / RootsWorked(Roots) / TakeOver(Roots)

        /// <summary>
        /// The root certificates of the CSMS that are valid now.
        /// </summary>
        public X509Certificate2[] Roots

            => [.. sources.Installed([ typeOfTheRoots ]).
                           Select   (installed   => installed.Certificate).
                           Where    (certificate => WhenIsItValid(certificate) is null)];

        /// <summary>
        /// Which root certificates to trust, the first ones first: an old one that was replaced only
        /// when the CSMS is still the one it was good for (M05.FR.14 - M05.FR.16).
        /// </summary>
        /// <param name="ItIsTheSameCSMS">Whether the station was connected there the last time.</param>
        public X509Certificate2[][] RootsToTry(Boolean ItIsTheSameCSMS)
        {

            var roots = Roots;

            X509Certificate2? old;

            lock (gate)
                old = FallbackRoot();

            if (old is null || !roots.Any(root => root.Thumbprint == old.Thumbprint))
                return [ roots ];

            var others = roots.Where(root => root.Thumbprint != old.Thumbprint).ToArray();

            return ItIsTheSameCSMS || others.Length == 0
                       ? [ others, [ old ] ]
                       : [ others ];

        }

        /// <summary>
        /// The certificate of the CSMS was checked against these root certificates, and was fine: when
        /// the old one was not needed it goes (M05.FR.13).
        /// </summary>
        public async Task RootsWorked(X509Certificate2[] Roots)
        {

            X509Certificate2? old;

            lock (gate)
            {

                old = FallbackRoot();

                if (old is null || Roots.Length == 0 || Roots.Any(root => root.Thumbprint == old.Thumbprint))
                    return;

                fallbackRoot = null;

            }

            await sources.Default.DeleteAsync(CertificateHashes.Of(old), null);

            lock (gate)
                Save();

        }

        /// <summary>
        /// The station was started with these root certificates: as long as it has none of its own
        /// they are what the CSMS can list, replace and delete.
        /// </summary>
        public async Task TakeOver(IEnumerable<X509Certificate2> Roots)
        {

            if (!ReferenceEquals(sources.For(typeOfTheRoots), sources.Default) ||
                 sources.Installed([ typeOfTheRoots ]).Count > 0)
            {
                return;
            }

            foreach (var root in Roots)
                await sources.Default.InstallAsync(typeOfTheRoots, null, root, null);

            lock (gate)
                Save();

        }

        private X509Certificate2? FallbackRoot()

            => fallbackRoot is null
                   ? null
                   : sources.Installed([ typeOfTheRoots ]).
                             Select   (installed => installed.Certificate).
                             FirstOrDefault(certificate => certificate.Thumbprint == fallbackRoot);

        #endregion


        #region Save() / (private) Restore()

        /// <summary>
        /// Something has changed.
        /// </summary>
        public void Save()

            => file?.Write(() => JSONObject.Create(

                   new JProperty("roots",         new JArray(sources.Default.CertificateTypes.
                                                                     SelectMany(type => sources.Default.Installed(type).
                                                                                                Select(certificate => new JObject(
                                                                                                                          new JProperty("type",         type),
                                                                                                                          new JProperty("certificate",  certificate.ExportCertificatePem())
                                                                                                                      ))))),

                   fallbackRoot is not null
                       ? new JProperty("fallbackRoot",  fallbackRoot)
                       : null,

                   inUse is not null
                       ? new JProperty("inUse",         inUse.  ToJSON())
                       : null,

                   renewed is not null
                       ? new JProperty("renewed",       renewed.ToJSON())
                       : null,

                   new JProperty("others",        new JObject(others.Select(other => new JProperty(other.Key, other.Value.ToJSON()))))

               ));

        private void Restore()
        {

            if (file?.Read() is not JObject json)
                return;

            foreach (var root in (json["roots"] as JArray ?? []).OfType<JObject>())
            {
                try
                {
                    // In the memory: this does not wait for anything.
                    _ = sources.Default.InstallAsync(
                            root["type"]!.Value<String>()!,
                            null,
                            X509Certificate2.CreateFromPem(root["certificate"]!.Value<String>()!),
                            null
                        );
                }
                catch (Exception e)
                {
                    DebugX.LogException(e, "A root certificate of this charging station can not be read");
                }
            }

            fallbackRoot  = json["fallbackRoot"]?.Value<String>();
            inUse         = OwnCertificate.TryParse(json["inUse"]);
            renewed       = OwnCertificate.TryParse(json["renewed"]);

            foreach (var other in (json["others"] as JObject)?.Properties() ?? [])
                if (OwnCertificate.TryParse(other.Value) is OwnCertificate own)
                    others[other.Name] = own;

        }

        #endregion

    }

}
