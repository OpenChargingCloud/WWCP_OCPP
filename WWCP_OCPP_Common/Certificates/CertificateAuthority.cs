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

using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Operators;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Math;
using Org.BouncyCastle.OpenSsl;
using Org.BouncyCastle.Pkcs;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.Utilities;
using Org.BouncyCastle.X509;

#endregion

namespace cloud.charging.open.protocols.OCPP
{

    /// <summary>
    /// A small certificate authority: it signs what a charging station asks for in a SignCertificate.
    /// </summary>
    /// <remarks>
    /// "The CSMS SHOULD NOT sign the certificate itself" (A02.FR.04): this is what a CSMS does nobody has
    /// given a better one, and is for tests and for small installations.
    /// </remarks>
    /// <param name="KeyPair">Its key pair: an RSA or an elliptic one.</param>
    /// <param name="Certificate">Its certificate.</param>
    public sealed class CertificateAuthority(AsymmetricCipherKeyPair  KeyPair,
                                             X509Certificate          Certificate)
    {

        #region (static) TryParse(CSR, out Request, out Error)

        /// <summary>
        /// Read a certificate signing request, and verify that whoever made it has the key it is about.
        /// </summary>
        /// <param name="CSR">The certificate signing request, in PEM.</param>
        /// <param name="Request">The certificate signing request.</param>
        /// <param name="Error">What is wrong with it.</param>
        public static Boolean TryParse(String                           CSR,
                                       out Pkcs10CertificationRequest?  Request,
                                       out String?                      Error)
        {

            Request  = null;
            Error    = null;

            try
            {

                using var reader  = new StringReader(CSR);
                Request           = new PemReader(reader).ReadObject() as Pkcs10CertificationRequest;

                if (Request is null)
                    Error = "The certificate signing request could not be parsed!";

                else if (!Request.Verify())
                    Error = "The certificate signing request could not be verified!";

            }
            catch (Exception e)
            {
                Error = "The certificate signing request could not be parsed: " + e.Message;
            }

            return Error is null;

        }

        #endregion

        #region (static) CommonNameOf(Request)

        /// <summary>
        /// Whom a certificate is asked for.
        /// </summary>
        /// <param name="Request">A certificate signing request.</param>
        public static String? CommonNameOf(Pkcs10CertificationRequest Request)

            => Request.GetCertificationRequestInfo().Subject.GetValueList(X509Name.CN).FirstOrDefault();

        #endregion


        #region Sign(Request, Now, IsATLSClient = true)

        /// <summary>
        /// Sign a certificate signing request, for three months.
        /// </summary>
        /// <param name="Request">The certificate signing request.</param>
        /// <param name="Now">The current time.</param>
        /// <param name="IsATLSClient">Whether the certificate is for a TLS client: a charging station that connects to its CSMS.</param>
        /// <returns>The certificate, followed by its issuer when that is no root, which has to be known already.</returns>
        public CertificateChain Sign(Pkcs10CertificationRequest  Request,
                                     DateTimeOffset              Now,
                                     Boolean                     IsATLSClient   = true)
        {

            var secureRandom  = new SecureRandom();
            var generator     = new X509V3CertificateGenerator();

            generator.SetIssuerDN    (Certificate.SubjectDN);
            generator.SetSubjectDN   (Request.GetCertificationRequestInfo().Subject);
            generator.SetPublicKey   (Request.GetPublicKey());
            generator.SetSerialNumber(BigIntegers.CreateRandomInRange(BigInteger.One, BigInteger.ValueOf(Int64.MaxValue), secureRandom));
            generator.SetNotBefore   (Now.AddDays  (-1).UtcDateTime);
            generator.SetNotAfter    (Now.AddMonths(3). UtcDateTime);

            generator.AddExtension   (X509Extensions.KeyUsage,
                                      critical: true,
                                      new KeyUsage(
                                          KeyUsage.NonRepudiation |
                                          KeyUsage.DigitalSignature |
                                          (Request.GetPublicKey() is ECPublicKeyParameters
                                               ? KeyUsage.KeyAgreement
                                               : KeyUsage.KeyEncipherment)
                                      ));

            if (IsATLSClient)
                generator.AddExtension(X509Extensions.ExtendedKeyUsage,
                                       critical: true,
                                       new ExtendedKeyUsage(KeyPurposeID.id_kp_clientAuth));

            var certificate   = generator.Generate(
                                    new Asn1SignatureFactory(
                                        SignatureAlgorithm,
                                        KeyPair.Private,
                                        secureRandom
                                    )
                                );

            // "The order of the bundle follows the certificate chain, starting from the leaf certificate."
            return Certificate.SubjectDN.Equivalent(Certificate.IssuerDN)
                       ? CertificateChain.From(certificate)
                       : CertificateChain.From(certificate, Certificate);

        }

        #endregion

        #region (private) SignatureAlgorithm

        private String SignatureAlgorithm

            => KeyPair.Private switch {
                   ECPrivateKeyParameters { Parameters.Curve.FieldSize: > 384 }  => "SHA512WITHECDSA",
                   ECPrivateKeyParameters { Parameters.Curve.FieldSize: > 256 }  => "SHA384WITHECDSA",
                   ECPrivateKeyParameters                                        => "SHA256WITHECDSA",
                   _                                                             => "SHA256WithRSAEncryption"
               };

        #endregion

    }

}
