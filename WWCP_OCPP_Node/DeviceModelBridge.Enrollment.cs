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

using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Connections;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using OCPPv1_6 = cloud.charging.open.protocols.OCPPv1_6;
using OCPPv2_1 = cloud.charging.open.protocols.OCPPv2_1;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// EnrollCertificate of the white paper "Certificate Enrollment over OCPP"
    /// (CertificateEnrollment/README.md): a CSMS has the node make a key that
    /// never leaves it and ask for its certificate.
    /// </summary>
    /// <remarks>
    /// Answered by <see cref="ICertificateEnrollmentNode.EnrollCertificateAsync"/>
    /// of the node. What this adds is what every node checks alike, before a key
    /// is made: a certificate type the node enrolls (UnknownCertificateType), no
    /// critical extension it does not understand (UnknownExtension), and no
    /// subject it must not claim (SubjectNotAllowed). A node that makes no keys -
    /// one that does not implement ICertificateEnrollmentNode - answers
    /// UnknownCertificateType to every type.
    /// </remarks>
    public sealed partial class DeviceModelBridge
    {

        #region (private) ServeEnrollment(Node) / ServeEnrollment(ChargePoint)

        /// <summary>
        /// Answer EnrollCertificate on the given node of OCPP 2.1, where it asks.
        /// </summary>
        private void ServeEnrollment(OCPPv2_1.IDeviceModelNode Node)
        {
            if (Node is OCPPv2_1.IEnrollCertificateNode enrollNode)
                enrollNode.EnrollCertificateProcessor = async (timestamp, sender, connection, request, cancellationToken) => {

                    var result = await EnrollCertificate(
                                           new CertificateEnrollmentAsk(
                                               request.EnrollCertificateRequestId,
                                               request.CertificateType.ToString(),
                                               request.KeyAlgorithm,
                                               request.Subject,
                                               request.SubjectAltNames,
                                               HashOf(request.Replaces),
                                               HashOf(request.HashRootCertificate),
                                               [.. request.Extensions],
                                               OCPPVersion.OCPP2_1,
                                               AskedBy(request.NetworkPath)
                                           ),
                                           cancellationToken
                                       );

                    return result.Accepted
                               ? new OCPPv2_1.CS.EnrollCertificateResponse(request,
                                                                           OCPPv2_1.GenericStatus.Accepted,
                                                                           IdentityId: result.IdentityId)
                               : new OCPPv2_1.CS.EnrollCertificateResponse(request,
                                                                           OCPPv2_1.GenericStatus.Rejected,
                                                                           new OCPPv2_1.StatusInfo(result.ReasonCode ?? CertificateEnrollment.UnknownCertificateType,
                                                                                                   AtMost1024(result.Why)));

                };
        }

        /// <summary>
        /// Answer EnrollCertificate on the given node of OCPP 1.6, where it asks.
        /// </summary>
        private void ServeEnrollment(OCPPv1_6.CP.IConfigurationKeysNode ChargePoint)
        {
            if (ChargePoint is OCPPv1_6.IEnrollCertificateNode enrollNode)
                enrollNode.EnrollCertificateProcessor = async (timestamp, sender, connection, request, cancellationToken) => {

                    var result = await EnrollCertificate(
                                           new CertificateEnrollmentAsk(
                                               request.EnrollCertificateRequestId,
                                               request.CertificateType,
                                               request.KeyAlgorithm,
                                               request.Subject,
                                               request.SubjectAltNames,
                                               HashOf(request.Replaces),
                                               HashOf(request.HashRootCertificate),
                                               [.. request.Extensions],
                                               OCPPVersion.OCPP1_6,
                                               AskedBy(request.NetworkPath)
                                           ),
                                           cancellationToken
                                       );

                    return result.Accepted
                               ? new OCPPv1_6.CP.EnrollCertificateResponse(request,
                                                                           OCPPv1_6.GenericStatus.Accepted,
                                                                           IdentityId: result.IdentityId)
                               : new OCPPv1_6.CP.EnrollCertificateResponse(request,
                                                                           OCPPv1_6.GenericStatus.Rejected,
                                                                           new OCPPv1_6.NetworkTimeStatusInfo(result.ReasonCode ?? CertificateEnrollment.UnknownCertificateType,
                                                                                                              AtMost1024(result.Why)));

                };
        }

        #endregion

        #region (private) ShowEnrollment(Node)

        /// <summary>
        /// The variables of SecurityCtrlr that say what a CSMS may have the node
        /// make (section 7.4): read from the node at every read, read only - added
        /// to the SecurityCtrlr the node has, or in one of their own where it has
        /// none.
        /// </summary>
        private void ShowEnrollment(OCPPv2_1.IDeviceModelNode Node)
        {

            if (node is not ICertificateEnrollmentNode enrolling)
                return;

            var variables = EnrollmentVariables(enrolling);
            var security  = Node.GetComponentConfigs(SecurityCtrlr).
                                 FirstOrDefault(component => component.Instance is null);

            if (security is not null)
                security.AddVariableConfigs(variables);

            else
                Node.AddComponent(new OCPPv2_1.ComponentConfig(SecurityCtrlr,
                                                               VariableConfigs:  variables,
                                                               Description:      org.GraphDefined.Vanaheimr.Illias.I18NString.Create("What a CSMS may have this node make by EnrollCertificate.")));

        }

        /// <summary>
        /// The name of the component of OCPP 2.1 the variables are of.
        /// </summary>
        public const String SecurityCtrlr = "SecurityCtrlr";

        /// <summary>
        /// The variables of certificate enrollment, as SecurityCtrlr has them.
        /// </summary>
        public static IReadOnlyList<OCPPv2_1.VariableConfig> EnrollmentVariables(ICertificateEnrollmentNode Node)

            => [
                   ReadOnly("EnrollableCertificateTypes",  OCPPv2_1.DataTypes.MemberList,    () => String.Join(",", Node.EnrollableCertificateTypes),
                            "The certificateTypes this node makes keys for by EnrollCertificate."),
                   ReadOnly("EnrollableKeyAlgorithms",     OCPPv2_1.DataTypes.MemberList,    () => String.Join(",", Node.EnrollableKeyAlgorithms),
                            "The key algorithms this node makes keys of."),
                   ReadOnly("EnrollmentExtensions",        OCPPv2_1.DataTypes.SequenceList,  () => String.Join(",", Node.EnrollmentExtensions),
                            "The @contexts of the extensions of EnrollCertificate this node understands."),
                   ReadOnly("MaxPendingEnrollments",       OCPPv2_1.DataTypes.Integer,       () => CertificateEnrollment.MaxPendingEnrollments.ToString(),
                            "The most keys made by EnrollCertificate that wait for their certificates at once.")
               ];

        private static OCPPv2_1.VariableConfig ReadOnly(String               Name,
                                                        OCPPv2_1.DataTypes   DataType,
                                                        Func<String>         Value,
                                                        String               Description)

            => new (Name:             Name,
                    ValueGetter:      Value,
                    Attributes:       new OCPPv2_1.VariableAttribute(Mutability: OCPPv2_1.MutabilityTypes.ReadOnly),
                    Characteristics:  new OCPPv2_1.VariableCharacteristics(DataType: DataType),
                    Description:      org.GraphDefined.Vanaheimr.Illias.I18NString.Create(Description));

        #endregion

        #region (class)   EnrollmentKeys16

        /// <summary>
        /// The keys security.enrollableCertificateTypes, security.enrollableKeyAlgorithms,
        /// security.enrollmentExtensions and security.maxPendingEnrollments of OCPP 1.6:
        /// what SecurityCtrlr says of certificate enrollment to OCPP 2.1, read only.
        /// </summary>
        public sealed class EnrollmentKeys16(ICertificateEnrollmentNode Node) : OCPPv1_6.CP.IConfigurationKeySource
        {

            public const String CertificateTypesKey  = "security.enrollableCertificateTypes";
            public const String KeyAlgorithmsKey     = "security.enrollableKeyAlgorithms";
            public const String ExtensionsKey        = "security.enrollmentExtensions";
            public const String MaxPendingKey        = "security.maxPendingEnrollments";

            public IEnumerable<String> Keys
                => [ CertificateTypesKey, KeyAlgorithmsKey, ExtensionsKey, MaxPendingKey ];

            private String? Value(String Key)

                => Key.ToLowerInvariant() switch {
                       "security.enrollablecertificatetypes"  => String.Join(",", Node.EnrollableCertificateTypes),
                       "security.enrollablekeyalgorithms"     => String.Join(",", Node.EnrollableKeyAlgorithms),
                       "security.enrollmentextensions"        => String.Join(",", Node.EnrollmentExtensions),
                       "security.maxpendingenrollments"       => CertificateEnrollment.MaxPendingEnrollments.ToString(),
                       _                                      => null
                   };

            public OCPPv1_6.ConfigurationKey? Get(String Key)

                => Value(Key) is String value
                       ? new OCPPv1_6.ConfigurationKey(Keys.First(key => String.Equals(key, Key, StringComparison.OrdinalIgnoreCase)),
                                                       OCPPv1_6.AccessRights.ReadOnly,
                                                       value.Length > 500 ? value[..500] : value)
                       : null;

            public Task<OCPPv1_6.ConfigurationStatus?> ChangeAsync(String             Key,
                                                                   String             Value,
                                                                   String?            Sender,
                                                                   CancellationToken  CancellationToken = default)

                => Task.FromResult<OCPPv1_6.ConfigurationStatus?>(
                       this.Value(Key) is null
                           ? null
                           : OCPPv1_6.ConfigurationStatus.Rejected
                   );

        }

        #endregion

        #region (private) EnrollCertificate(Ask, CancellationToken)

        /// <summary>
        /// What both versions share: the checks every node makes alike, then the node.
        /// </summary>
        private async Task<CertificateEnrollmentResult> EnrollCertificate(CertificateEnrollmentAsk  Ask,
                                                                          CancellationToken         CancellationToken)
        {

            var refused = Refusal(Ask, node as ICertificateEnrollmentNode, node.Kind.Name);

            if (refused is not null)
            {

                node.Log.Warning($"'{Ask.AskedBy}' asked this {node.Kind.Name} over OCPP to enroll a {Ask.CertificateType} (request {Ask.RequestId}): " +
                                 $"refused with {refused.ReasonCode}. {refused.Why}",
                                 "ocpp", "certificates", "security");

                return refused;

            }

            node.Log.Info($"'{Ask.AskedBy}' asked this {node.Kind.Name} over OCPP to enroll a {Ask.CertificateType} (request {Ask.RequestId}).",
                          "ocpp", "certificates", "security");

            return await ((ICertificateEnrollmentNode) node).EnrollCertificateAsync(Ask, CancellationToken);

        }

        #endregion

        #region (static)  Refusal(Ask, Node, NodeNoun)

        /// <summary>
        /// Why every node alike refuses the given EnrollCertificate, or null
        /// where the node is to be asked (white paper "Certificate Enrollment
        /// over OCPP", sections 3.3 and 8.2).
        /// </summary>
        /// <param name="Ask">The EnrollCertificate.</param>
        /// <param name="Node">The node, where it makes keys.</param>
        /// <param name="NodeNoun">What the node is called in a sentence.</param>
        public static CertificateEnrollmentResult? Refusal(CertificateEnrollmentAsk     Ask,
                                                           ICertificateEnrollmentNode?  Node,
                                                           String                       NodeNoun)
        {

            if (Node is null || !Node.EnrollableCertificateTypes.Contains(Ask.CertificateType, StringComparer.Ordinal))
                return CertificateEnrollmentResult.Reject(
                           CertificateEnrollment.UnknownCertificateType,
                           Node is null || Node.EnrollableCertificateTypes.Count == 0
                               ? $"This {NodeNoun} enrolls no certificates."
                               : $"This {NodeNoun} enrolls no {Ask.CertificateType}; it enrolls {String.Join(", ", Node.EnrollableCertificateTypes)}."
                       );

            foreach (var extension in Ask.Extensions)
                if (extension.Critical && !Node.UnderstandsExtension(Ask.CertificateType, extension.Context))
                    return CertificateEnrollmentResult.Reject(
                               CertificateEnrollment.UnknownExtension,
                               $"The critical extension '{extension.Context}' means nothing to this {NodeNoun} for a {Ask.CertificateType}."
                           );

            // Who the node is towards its CSMS and its file servers is its own
            // identity: a CSMS may add names, never set the name it goes by.
            if (Ask.Subject is CertificateSubject subject &&
                (subject.CommonName is not null || subject.OrganizationName is not null) &&
                OwnSubject(Ask.CertificateType))
            {
                return CertificateEnrollmentResult.Reject(
                           CertificateEnrollment.SubjectNotAllowed,
                           $"The common name and the organization of a {Ask.CertificateType} are this {NodeNoun}'s own; a CSMS does not set them."
                       );
            }

            if (CertificateEnrollment.IsSSHKey(Ask.CertificateType) &&
                (Ask.Subject is not null || Ask.SubjectAltNames is not null || Ask.HashRootCertificate is not null))
            {
                return CertificateEnrollmentResult.Reject(
                           CertificateEnrollment.InvalidExtension,
                           $"An {Ask.CertificateType} is an SSH key: it has no subject, no names and no root."
                       );
            }

            return null;

        }

        /// <summary>
        /// Whether the common name and the organization of a certificate type are
        /// the node's own: its client certificates towards its CSMS, its file servers
        /// and its name servers, which know the node by them.
        /// </summary>
        /// <param name="CertificateType">A certificate type.</param>
        public static Boolean OwnSubject(String CertificateType)

            => CertificateType == CertificateEnrollment.ChargingStationCertificate        ||
               CertificateType == CertificateEnrollment.LocalControllerCertificate        ||
               CertificateType == CertificateEnrollment.LogUploadClientCertificate        ||
               CertificateType == CertificateEnrollment.FirmwareDownloadClientCertificate ||
               CertificateType == CertificateEnrollment.DNSClientCertificate;

        #endregion

        #region (private static) HashOf(...), AskedBy(NetworkPath), AtMost1024(Text)

        private static CertificateHash? HashOf(OCPPv2_1.CertificateHashData? Hash)

            => Hash is null
                   ? null
                   : new CertificateHash(Hash.HashAlgorithm.ToString(),
                                         Hash.IssuerNameHash,
                                         Hash.IssuerPublicKeyHash,
                                         Hash.SerialNumber);

        private static CertificateHash? HashOf(OCPPv1_6.CertificateHashData? Hash)

            => Hash is null
                   ? null
                   : new CertificateHash(Hash.HashAlgorithm.ToString(),
                                         Hash.IssuerNameHash,
                                         Hash.IssuerPublicKeyHash,
                                         Hash.SerialNumber);

        private static String AskedBy(NetworkPath? NetworkPath)

            => ChangeOrigin.OCPP(NetworkPath is { Length: > 0 } path
                                     ? path.Source.ToString()
                                     : "CSMS");

        private static String AtMost1024(String? Text)

            => Text is null
                   ? ""
                   : Text.Length > 1024 ? Text[..1024] : Text;

        #endregion

    }

}
