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

using cloud.charging.open.protocols.WWCP.Node.Connections;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// A node that makes keys for the certificates a CSMS asks it to enroll:
    /// EnrollCertificate of the white paper "Certificate Enrollment over OCPP"
    /// (Whitepapers/CertificateEnrollment/README.md).
    /// </summary>
    /// <remarks>
    /// <para>
    /// WWCP_OCPP holds no key: which keys a node has, where a certificate is
    /// put to use - a meter, a listener, a file server - and how the signing
    /// request goes out are the node's. So the bridge checks what every node
    /// checks alike - the certificate type, the critical extensions, the
    /// subject - and leaves the rest to the node, as it leaves QueryModbus.
    /// </para>
    /// <para>
    /// Accepted means the key is made: the node sends SignCertificate - or
    /// SignSSHKey for an SSH key - with the request id of the EnrollCertificate
    /// after its answer went out.
    /// </para>
    /// </remarks>
    public interface ICertificateEnrollmentNode
    {

        /// <summary>
        /// The certificate types the node makes keys for, as
        /// SecurityCtrlr.EnrollableCertificateTypes lists them (section 7.4).
        /// </summary>
        IReadOnlyList<String> EnrollableCertificateTypes { get; }

        /// <summary>
        /// The key algorithms the node makes keys of, as
        /// SecurityCtrlr.EnrollableKeyAlgorithms lists them (sections 3.4 and 7.4).
        /// </summary>
        IReadOnlyList<String> EnrollableKeyAlgorithms { get; }

        /// <summary>
        /// The JSON-LD contexts of the extensions the node understands for any
        /// certificate type, as SecurityCtrlr.EnrollmentExtensions lists them
        /// (section 7.4).
        /// </summary>
        IReadOnlyList<String> EnrollmentExtensions { get; }

        /// <summary>
        /// Whether the node understands the extension of the given context for
        /// the given certificate type. A critical extension it does not
        /// understand is refused with UnknownExtension before the node is asked.
        /// </summary>
        /// <param name="CertificateType">A certificate type of <see cref="EnrollableCertificateTypes"/>.</param>
        /// <param name="Context">The JSON-LD context of the extension.</param>
        Boolean UnderstandsExtension(String CertificateType,
                                     String Context);

        /// <summary>
        /// Make the key the CSMS asks for, and say so - or why not.
        /// </summary>
        /// <param name="Ask">What the CSMS asks for.</param>
        /// <param name="CancellationToken">To give up.</param>
        Task<CertificateEnrollmentResult> EnrollCertificateAsync(CertificateEnrollmentAsk  Ask,
                                                                 CancellationToken         CancellationToken   = default);

    }


    /// <summary>
    /// A certificate named by its issuer and serial number, as OCPP names one
    /// in CertificateHashDataType.
    /// </summary>
    /// <param name="HashAlgorithm">The hash algorithm of the two hashes: SHA256, SHA384 or SHA512.</param>
    /// <param name="IssuerNameHash">The hash of the issuer's distinguished name, hexadecimal.</param>
    /// <param name="IssuerKeyHash">The hash of the issuer's public key, hexadecimal.</param>
    /// <param name="SerialNumber">The serial number, hexadecimal.</param>
    public sealed record CertificateHash(String  HashAlgorithm,
                                         String  IssuerNameHash,
                                         String  IssuerKeyHash,
                                         String  SerialNumber);


    /// <summary>
    /// One EnrollCertificate, as OCPP 1.6 and 2.1 alike ask it.
    /// </summary>
    /// <param name="RequestId">The request id, which the signing request and the certificate carry.</param>
    /// <param name="CertificateType">The certificate type.</param>
    /// <param name="KeyAlgorithm">The kind of key, or null for the node's usual one.</param>
    /// <param name="Subject">The subject the CSMS asks for, or null.</param>
    /// <param name="SubjectAltNames">The names and addresses the CSMS asks for, or null.</param>
    /// <param name="Replaces">The certificate the new one replaces, or null.</param>
    /// <param name="HashRootCertificate">The root the certificate is to chain up to, or null.</param>
    /// <param name="Extensions">The extensions of the use case.</param>
    /// <param name="Version">The version of OCPP the request came over, which the signing request goes back over.</param>
    /// <param name="AskedBy">Who asked, as a change is written down: "ocpp:&lt;source&gt;".</param>
    public sealed record CertificateEnrollmentAsk(Int32                               RequestId,
                                                  String                              CertificateType,
                                                  String?                             KeyAlgorithm,
                                                  CertificateSubject?                 Subject,
                                                  SubjectAltNames?                    SubjectAltNames,
                                                  CertificateHash?                    Replaces,
                                                  CertificateHash?                    HashRootCertificate,
                                                  IReadOnlyList<EnrollmentExtension>  Extensions,
                                                  OCPPVersion                         Version,
                                                  String                              AskedBy)
    {

        /// <summary>
        /// The extension of the given context, or null.
        /// </summary>
        /// <param name="Context">A JSON-LD context, e.g. CertificateEnrollment.ModbusTLS.</param>
        public EnrollmentExtension? Extension(String Context)

            => Extensions.FirstOrDefault(extension => extension.Context == Context);

    }


    /// <summary>
    /// What came of an EnrollCertificate: the key made, with the identity it is
    /// kept as, or a reason code of section 3.3 and a sentence.
    /// </summary>
    /// <param name="Accepted">Whether the key is made and its signing request follows.</param>
    /// <param name="IdentityId">What the node keeps the key as, for the CSMS to name it by; null where there is nothing to say.</param>
    /// <param name="ReasonCode">Why not: a reason code of CertificateEnrollment.</param>
    /// <param name="Why">Why not, in a sentence.</param>
    public sealed record CertificateEnrollmentResult(Boolean  Accepted,
                                                     String?  IdentityId,
                                                     String?  ReasonCode,
                                                     String?  Why)
    {

        /// <summary>
        /// The key is made, and its signing request follows.
        /// </summary>
        /// <param name="IdentityId">What the node keeps the key as.</param>
        public static CertificateEnrollmentResult Accept(String? IdentityId)
            => new (true, IdentityId, null, null);

        /// <summary>
        /// No key is made.
        /// </summary>
        /// <param name="ReasonCode">A reason code of CertificateEnrollment.</param>
        /// <param name="Why">Why, in a sentence.</param>
        public static CertificateEnrollmentResult Reject(String ReasonCode, String Why)
            => new (false, null, ReasonCode, Why);

    }

}
