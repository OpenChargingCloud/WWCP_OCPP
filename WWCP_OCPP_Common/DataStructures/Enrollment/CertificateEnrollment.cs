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

namespace cloud.charging.open.protocols.OCPP
{

    /// <summary>
    /// The words of EnrollCertificate - a CSMS has a node make a key that never
    /// leaves it and ask for its certificate (white paper "Certificate
    /// Enrollment over OCPP").
    /// </summary>
    /// <remarks>
    /// Shared by OCPP 1.6 and 2.1: the certificate types are the values of
    /// CertificateSigningUseEnumType, the reason codes those of the response's
    /// statusInfo, and the contexts the JSON-LD names of the extensions.
    /// </remarks>
    public static class CertificateEnrollment
    {

        #region Certificate types

        /// <summary>
        /// A charging station's client certificate towards its CSMS (OCPP 2.0.1).
        /// </summary>
        public const String ChargingStationCertificate         = "ChargingStationCertificate";

        /// <summary>
        /// A local controller's client certificate towards its CSMS.
        /// </summary>
        public const String LocalControllerCertificate         = "LocalControllerCertificate";

        /// <summary>
        /// A certificate of the SECC for ISO 15118-2 (OCPP 2.0.1).
        /// </summary>
        public const String V2GCertificate                     = "V2GCertificate";

        /// <summary>
        /// A certificate of the SECC for ISO 15118-20 (OCPP 2.1).
        /// </summary>
        public const String V2G20Certificate                   = "V2G20Certificate";

        /// <summary>
        /// A client certificate with a SunSpec role, shown to the meters read over
        /// Modbus/TLS (white paper "Secure Modbus", section 9.4).
        /// </summary>
        public const String ModbusTLSClientCertificate         = "ModbusTLSClientCertificate";

        /// <summary>
        /// A client certificate shown to another service.
        /// </summary>
        public const String ClientCertificate                  = "ClientCertificate";

        /// <summary>
        /// A certificate of one of the node's servers.
        /// </summary>
        public const String ServerCertificate                  = "ServerCertificate";

        /// <summary>
        /// A certificate of a key for ECDH-ES (white paper "EVQI Transport", section 6.8).
        /// </summary>
        public const String KeyAgreementCertificate            = "KeyAgreementCertificate";

        /// <summary>
        /// An SSH client key of the purpose Station or NTS (white paper "OCPP over SSH").
        /// </summary>
        public const String SSHKey                             = "SSHKey";

        /// <summary>
        /// A client certificate shown to log file servers over https:// or ftps://.
        /// </summary>
        public const String LogUploadClientCertificate         = "LogUploadClientCertificate";

        /// <summary>
        /// A client certificate shown to firmware servers over https:// or ftps://.
        /// </summary>
        public const String FirmwareDownloadClientCertificate  = "FirmwareDownloadClientCertificate";

        /// <summary>
        /// A client certificate shown to the name servers the node asks over TLS (white
        /// paper "DNS Push for OCPP", section 7.5).
        /// </summary>
        public const String DNSClientCertificate               = "DNSClientCertificate";

        /// <summary>
        /// The SSH key of a login at a file server the node uploads logs to over sftp://.
        /// </summary>
        public const String LogUploadSSHKey                    = "LogUploadSSHKey";

        /// <summary>
        /// The SSH key of a login at a file server the node downloads firmware from over sftp://.
        /// </summary>
        public const String FirmwareDownloadSSHKey             = "FirmwareDownloadSSHKey";

        /// <summary>
        /// Every certificate type of the white paper, in its order.
        /// </summary>
        public static IReadOnlyList<String> CertificateTypes { get; } = [

            ChargingStationCertificate,
            V2GCertificate,
            V2G20Certificate,
            ModbusTLSClientCertificate,
            ClientCertificate,
            ServerCertificate,
            KeyAgreementCertificate,
            SSHKey,
            LogUploadClientCertificate,
            FirmwareDownloadClientCertificate,
            LogUploadSSHKey,
            FirmwareDownloadSSHKey,
            DNSClientCertificate,
            LocalControllerCertificate

        ];

        /// <summary>
        /// Whether a certificate type is for an SSH key, answered with SignSSHKey
        /// rather than SignCertificate.
        /// </summary>
        /// <param name="CertificateType">A certificate type.</param>
        public static Boolean IsSSHKey(String CertificateType)

            => CertificateType == SSHKey          ||
               CertificateType == LogUploadSSHKey ||
               CertificateType == FirmwareDownloadSSHKey;

        #endregion

        #region Reason codes

        /// <summary>
        /// The node does not enroll certificates of this type.
        /// </summary>
        public const String UnknownCertificateType    = "UnknownCertificateType";

        /// <summary>
        /// The node cannot make, or must not use, a key of this kind for this type.
        /// </summary>
        public const String KeyAlgorithmNotSupported  = "KeyAlgorithmNotSupported";

        /// <summary>
        /// A critical extension whose context the node does not understand.
        /// </summary>
        public const String UnknownExtension          = "UnknownExtension";

        /// <summary>
        /// An extension the node understands, with a value it cannot accept.
        /// </summary>
        public const String InvalidExtension          = "InvalidExtension";

        /// <summary>
        /// A subject or a name the node must not claim.
        /// </summary>
        public const String SubjectNotAllowed         = "SubjectNotAllowed";

        /// <summary>
        /// The certificate to be replaced is none of this type on the node.
        /// </summary>
        public const String UnknownCertificate        = "UnknownCertificate";

        /// <summary>
        /// The node keeps as many keys waiting for their certificates as it may.
        /// </summary>
        public const String TooManyPendingRequests    = "TooManyPendingRequests";

        /// <summary>
        /// A key in a secure element was asked for, and there is none.
        /// </summary>
        public const String NoSecureKeyStorage        = "NoSecureKeyStorage";

        /// <summary>
        /// CertificateSigned: the certificate lacks what was asked for and its type requires.
        /// </summary>
        public const String MissingExtension          = "MissingExtension";

        /// <summary>
        /// CertificateSigned: no key of this node waits under the request id.
        /// </summary>
        public const String UnknownRequest            = "UnknownRequest";

        #endregion

        #region Extension contexts

        /// <summary>
        /// Where the contexts of the extensions of the white paper live.
        /// </summary>
        public const String ContextBase   = "https://open.charging.cloud/context/pki/";

        /// <summary>
        /// The SunSpec role, the EVSEs and the use of a ModbusTLSClientCertificate.
        /// </summary>
        public const String ModbusTLS     = ContextBase + "modbus-tls";

        /// <summary>
        /// The listeners and ports of a ServerCertificate.
        /// </summary>
        public const String Server        = ContextBase + "server";

        /// <summary>
        /// The service and the connections of a ClientCertificate.
        /// </summary>
        public const String Client        = ContextBase + "client";

        /// <summary>
        /// Whether the key has to be made in a secure element.
        /// </summary>
        public const String KeyStorage    = ContextBase + "key-storage";

        /// <summary>
        /// Key usages and extended key usages beyond what the type brings.
        /// </summary>
        public const String KeyUsage      = ContextBase + "key-usage";

        /// <summary>
        /// The certificate policy of a KeyAgreementCertificate.
        /// </summary>
        public const String KeyAgreement  = ContextBase + "key-agreement";

        /// <summary>
        /// The purpose of an SSHKey.
        /// </summary>
        public const String SSH           = ContextBase + "ssh";

        /// <summary>
        /// The hosts of a log or firmware client certificate, or the peer and
        /// login of a log or firmware SSH key.
        /// </summary>
        public const String FileServer    = ContextBase + "file-server";

        /// <summary>
        /// The name servers a client certificate is shown to, by their ids.
        /// </summary>
        public const String NameServer    = ContextBase + "name-server";

        #endregion

        #region Limits

        /// <summary>
        /// The most keys a node keeps waiting for their certificates (section 8.3).
        /// </summary>
        public const Byte MaxPendingEnrollments = 8;

        /// <summary>
        /// How long a key waits for its certificate before it is discarded (section 8.3).
        /// </summary>
        public static readonly TimeSpan PendingFor = TimeSpan.FromDays(7);

        #endregion

    }

}
