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

using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

#endregion

namespace cloud.charging.open.protocols.OCPP
{

    #region CertificatePathProblems

    /// <summary>
    /// What is wrong with a chain of certificates.
    /// </summary>
    public enum CertificatePathProblems
    {

        /// <summary>
        /// Nothing.
        /// </summary>
        None,

        /// <summary>
        /// Nobody here knows the certificate it goes back to.
        /// </summary>
        UnknownRoot,

        /// <summary>
        /// One of them is not valid any more, or not yet.
        /// </summary>
        Expired,

        /// <summary>
        /// A signature is wrong, or a certificate may not be used in this way.
        /// </summary>
        Invalid

    }

    #endregion

    #region CertificatePath

    /// <summary>
    /// The way from a certificate to one that is trusted.
    /// </summary>
    /// <param name="Problem">What is wrong with it.</param>
    /// <param name="Certificates">The certificates from the first one to the root, as far as there is a way.</param>
    /// <param name="Why">What is wrong with it, in words.</param>
    public sealed record CertificatePath(CertificatePathProblems          Problem,
                                         IReadOnlyList<X509Certificate2>  Certificates,
                                         String?                          Why   = null)
    {

        /// <summary>
        /// Whether the first certificate can be trusted, as far as nobody has revoked it.
        /// </summary>
        public Boolean IsValid
            => Problem == CertificatePathProblems.None;

    }

    #endregion


    /// <summary>
    /// The certificates of vehicles: whether they can be trusted, how OCPP names them, and where to ask
    /// whether they were revoked (C07).
    /// </summary>
    /// <remarks>
    /// Only the given roots count, and never those of the operating system: a contract of an
    /// authority for web sites is none.
    /// </remarks>
    public static class VehicleCertificates
    {

        #region Check(Certificate, Others, Roots, Now)

        /// <summary>
        /// Look for the way from a certificate to one that is trusted.
        /// </summary>
        /// <param name="Certificate">The certificate.</param>
        /// <param name="Others">The certificates that came with it.</param>
        /// <param name="Roots">The certificates that are trusted.</param>
        /// <param name="Now">The time.</param>
        /// <remarks>
        /// Windows can be told to trust nothing but these roots, but then it needs a tenth of a second for every
        /// chain, and builds one after the other: a CSMS with many vehicles has no time for this. So it looks for
        /// the way only, and whether the certificate at its end is one of the roots is decided here. That the
        /// operating system may trust it as well does not count.
        /// </remarks>
        public static CertificatePath Check(X509Certificate2               Certificate,
                                            IEnumerable<X509Certificate2>  Others,
                                            IEnumerable<X509Certificate2>  Roots,
                                            DateTimeOffset                 Now)
        {

            using var chain                              = new X509Chain();
            // Whether somebody has revoked them is asked by the CSMS, and nobody else.
            chain.ChainPolicy.RevocationMode             = X509RevocationMode.NoCheck;
            chain.ChainPolicy.DisableCertificateDownloads = true;
            chain.ChainPolicy.VerificationTime           = Now.LocalDateTime;
            chain.ChainPolicy.VerificationTimeIgnored    = false;

            var roots    = Roots.ToArray();

            foreach (var other in Others.Concat(roots))
                chain.ChainPolicy.ExtraStore.Add(other);

            chain.Build(Certificate);

            var path     = chain.ChainElements.Select(element => X509CertificateLoader.LoadCertificate(element.Certificate.RawData)).ToArray();
            var flags    = chain.ChainStatus.Aggregate(X509ChainStatusFlags.NoError, (all, status) => all | status.Status);

            if ((flags & X509ChainStatusFlags.PartialChain) == X509ChainStatusFlags.NoError)
            {

                var isTrusted = path.Length > 0 && roots.Any(root => root.RawData.AsSpan().SequenceEqual(path[^1].RawData));

                flags = isTrusted
                            ? flags & ~X509ChainStatusFlags.UntrustedRoot
                            : flags |  X509ChainStatusFlags.UntrustedRoot;

            }

            if (flags == X509ChainStatusFlags.NoError)
                return new (CertificatePathProblems.None, path);

            var why      = String.Join(" ", chain.ChainStatus.Select(status => status.StatusInformation.Trim()));

            // A wrong signature is worse than a root nobody knows, and this one is worse than the time.
            const X509ChainStatusFlags unknown = X509ChainStatusFlags.UntrustedRoot | X509ChainStatusFlags.PartialChain;

            return new (
                       (flags & ~(unknown | X509ChainStatusFlags.NotTimeValid)) != X509ChainStatusFlags.NoError
                           ? CertificatePathProblems.Invalid
                           : (flags & unknown) != X509ChainStatusFlags.NoError
                                 ? CertificatePathProblems.UnknownRoot
                                 : CertificatePathProblems.Expired,
                       path,
                       why
                   );

        }

        #endregion

        #region HashesOf(Path, HashAlgorithm = "SHA256")

        /// <summary>
        /// What names the certificates of this path but the root, whose responder there is to ask about them.
        /// </summary>
        /// <param name="Path">The certificates, each followed by its issuer.</param>
        /// <param name="HashAlgorithm">The hash algorithm.</param>
        public static IEnumerable<(X509Certificate2 Certificate, CertificateHashes Hashes, String? Responder)> HashesOf(IReadOnlyList<X509Certificate2>  Path,
                                                                                                                       String                           HashAlgorithm   = "SHA256")
        {
            for (var i = 0; i < Path.Count - 1; i++)
                yield return (Path[i],
                              CertificateHashes.Of(Path[i], HashAlgorithm, Path[i + 1]),
                              ResponderOf(Path[i]));
        }

        #endregion

        #region ResponderOf(Certificate)

        /// <summary>
        /// The OCSP responder of a certificate, or null when it names none.
        /// </summary>
        /// <param name="Certificate">The certificate.</param>
        public static String? ResponderOf(X509Certificate2 Certificate)
        {
            try
            {

                return Certificate.Extensions.
                           Where         (extension => extension.Oid?.Value == "1.3.6.1.5.5.7.1.1").
                           SelectMany    (extension => new X509AuthorityInformationAccessExtension(extension.RawData, extension.Critical).EnumerateOcspUris()).
                           FirstOrDefault();

            }
            catch (CryptographicException)
            {
                return null;
            }
        }

        #endregion

        #region CommonNameOf(Certificate) / IsForContract(Certificate, EMAId)

        /// <summary>
        /// The common name of a certificate.
        /// </summary>
        /// <param name="Certificate">The certificate.</param>
        public static String? CommonNameOf(X509Certificate2 Certificate)
        {
            try
            {

                return Certificate.SubjectName.EnumerateRelativeDistinguishedNames().
                           Where (name => !name.HasMultipleElements && name.GetSingleElementType().Value == "2.5.4.3").
                           Select(name => name.GetSingleElementValue()).
                           FirstOrDefault();

            }
            catch (CryptographicException)
            {
                return null;
            }
        }


        /// <summary>
        /// Whether this is the certificate of the given contract: ISO 15118 has its identification as the
        /// common name. Hyphens and the case of the letters do not matter, and neither does the check digit
        /// one of the two may leave out.
        /// </summary>
        /// <param name="Certificate">The certificate.</param>
        /// <param name="EMAId">The identification of the contract.</param>
        public static Boolean IsForContract(X509Certificate2  Certificate,
                                            String            EMAId)
        {

            const Int32 withoutCheckDigit = 14;

            static String Plain(String Text)
                => String.Concat(Text.Where(Char.IsAsciiLetterOrDigit)).ToUpperInvariant();

            if (CommonNameOf(Certificate) is not String commonName)
                return false;

            var one    = Plain(commonName);
            var other  = Plain(EMAId);

            return one.Length >= withoutCheckDigit &&
                   (one == other ||
                   (one.  Length == withoutCheckDigit && other.Length == withoutCheckDigit + 1 && other.StartsWith(one)) ||
                   (other.Length == withoutCheckDigit && one.  Length == withoutCheckDigit + 1 && one.  StartsWith(other)));

        }

        #endregion

    }

}
