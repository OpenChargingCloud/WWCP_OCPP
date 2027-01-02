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
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.ISO15118.StateMachines.Iso2;
using cloud.charging.open.protocols.ISO15118.StateMachines.Iso20;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;

using Iso2          = cloud.charging.open.protocols.ISO15118_2.Generated;
using Iso2Keys      = cloud.charging.open.protocols.ISO15118.StateMachines.Iso2.ContractProvisioning;
using Iso2Signature = cloud.charging.open.protocols.ISO15118_2.V2GSignature;

using Iso20         = cloud.charging.open.protocols.ISO15118_20.CommonMessages.Generated;
using Iso20Keys     = cloud.charging.open.protocols.ISO15118.StateMachines.Iso20.ContractProvisioning;
using Iso20Signature = cloud.charging.open.protocols.ISO15118_20.CommonMessages.V2GSignature;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.Vehicles
{

    #region ContractAuthority

    /// <summary>
    /// Who issues contract certificates, and who hands them out.
    /// </summary>
    /// <param name="Issuer">The CA of the e-mobility provider, with its private key.</param>
    /// <param name="AboveTheIssuer">The CAs between it and the root, but not the root.</param>
    /// <param name="Provisioner">The certificate of the provisioning service (CPS), with its private key. The vehicle checks its signature.</param>
    /// <param name="AboveTheProvisioner">The CAs between it and the root, but not the root.</param>
    public sealed record ContractAuthority(X509Certificate2                 Issuer,
                                           IReadOnlyList<X509Certificate2>  AboveTheIssuer,
                                           X509Certificate2                 Provisioner,
                                           IReadOnlyList<X509Certificate2>  AboveTheProvisioner);

    #endregion


    /// <summary>
    /// A certificate provisioning service for contract certificates (M01, M02): it issues them itself, for
    /// ISO 15118-2 and for ISO 15118-20.
    /// </summary>
    /// <remarks>
    /// This is for tests, and for an e-mobility provider that runs its own CSMS. An operator who works with
    /// many providers wants another <see cref="IEVContractIssuer"/>, that asks a contract certificate pool.
    /// Whether the certificate of a vehicle was revoked by its manufacturer is not checked here.
    /// </remarks>
    /// <param name="ContractsOf">The contracts of a vehicle, by its provisioning certificate identification (PCID), the most important one first.</param>
    /// <param name="Clock">An optional clock.</param>
    public sealed class ContractCertificateIssuer(Func<String, CancellationToken, Task<IReadOnlyList<String>>>  ContractsOf,
                                                  TimeProvider?                                                Clock   = null) : IEVContractIssuer
    {

        #region Data

        private static readonly TimeSpan  forgetAfter   = TimeSpan.FromMinutes(10);

        private readonly TimeProvider     clock         = Clock ?? TimeProvider.System;

        /// <summary>
        /// The contracts a vehicle got already within its session: it asks once for each of them.
        /// </summary>
        private readonly ConcurrentDictionary<String, (DateTimeOffset Since, HashSet<String> Contracts)>  handedOut = [];

        #endregion

        #region Properties

        /// <summary>
        /// Who issues contract certificates of ISO 15118-2: with keys on P-256.
        /// </summary>
        public ContractAuthority?          Edition2         { get; set; }

        /// <summary>
        /// Who issues contract certificates of ISO 15118-20: with keys on P-521.
        /// </summary>
        public ContractAuthority?          Edition20        { get; set; }

        /// <summary>
        /// The roots of the manufacturers. A vehicle whose certificate does not come from one of them gets nothing.
        /// </summary>
        public X509Certificate2Collection  OEMRoots         { get; } = [];

        /// <summary>
        /// The CAs below them: in ISO 15118-2 a vehicle sends its own certificate only.
        /// </summary>
        public X509Certificate2Collection  OEMSubCAs        { get; } = [];

        /// <summary>
        /// The roots of the contract certificates that can be renewed.
        /// </summary>
        public X509Certificate2Collection  MORoots          { get; } = [];

        /// <summary>
        /// For how long a contract certificate is valid.
        /// </summary>
        public TimeSpan                    ValidFor         { get; set; } = TimeSpan.FromDays(2 * 365);

        /// <summary>
        /// Who knows whether a contract certificate was revoked.
        /// </summary>
        public Uri?                        OCSPResponder    { get; set; }

        #endregion


        #region Answer(Request, CancellationToken = default)

        /// <inheritdoc/>
        public async Task<EVContractAnswer> Answer(EVContractRequest  Request,
                                                   CancellationToken  CancellationToken   = default)
        {

            Object message;

            try
            {
                message = Request.SchemaVersion.ToString().StartsWith("urn:iso:15118:2:", StringComparison.Ordinal)
                              ? Iso2. Iso2Codec.          DecodeAny(Request.EXIRequest, out _)
                              : Iso20.CommonMessagesCodec.DecodeAny(Request.EXIRequest, out _);
            }
            catch (Exception e)
            {
                return Refused("InvalidEXI", e.Message);
            }

            return message switch {

                       Iso2.V2G_Message { Body.BodyElement: Iso2.CertificateInstallationReqType install } it when Request.Action == CertificateAction.Install
                           => await Install(it, install, CancellationToken),

                       Iso2.V2G_Message { Body.BodyElement: Iso2.CertificateUpdateReqType       update  } it when Request.Action == CertificateAction.Update
                           => Renew(it, update),

                       Iso20.CertificateInstallationReq install when Request.Action == CertificateAction.Install
                           => await Install(Request, install, CancellationToken),

                       _   => Refused("InvalidEXI", $"This is a {message.GetType().Name}, and does not belong to '{Request.Action}'!")

                   };

        }

        private static EVContractAnswer Refused(String ReasonCode, String AdditionalInfo)
            => new (null, null, ReasonCode, AdditionalInfo);

        #endregion


        #region (private) Install(Message, Request) / Renew(Message, Request)     ISO 15118-2

        private async Task<EVContractAnswer> Install(Iso2.V2G_Message                     Message,
                                                     Iso2.CertificateInstallationReqType  Request,
                                                     CancellationToken                    CancellationToken)
        {

            if (Edition2 is null)
                return Refused("NotEnabled", "There are no contracts for ISO 15118-2!");

            using var vehicle = Load(Request.OEMProvisioningCert);

            if (vehicle is null || !Comes(vehicle, [], OEMRoots))
                return Refused("CertChainError", "The certificate of the vehicle does not come from a known manufacturer!");

            var fragment = new Byte[8192];

            if (!Iso2.Iso2Codec.EncodeFragment_CertificateInstallationReq(Request, fragment, out var length) ||
                !IsSigned(Message.Header.Signature, fragment.AsSpan(0, length), vehicle))
            {
                return Refused("SignatureError", "The vehicle has not signed this!");
            }

            var contracts = await ContractsOf(Iso20Keys.PcidOf(vehicle), CancellationToken);

            return contracts.Count == 0
                       ? Refused("NoContract", "There is no contract for this vehicle!")
                       : Answer2(Edition2, Message, vehicle, contracts[0], IsUpdate: false);

        }


        private EVContractAnswer Renew(Iso2.V2G_Message               Message,
                                       Iso2.CertificateUpdateReqType  Request)
        {

            if (Edition2 is null)
                return Refused("NotEnabled", "There are no contracts for ISO 15118-2!");

            using var contract = Load(Request.ContractSignatureCertChain.Certificate);

            if (contract is null || !Comes(contract, Request.ContractSignatureCertChain.SubCertificates?.Certificate ?? [], MORoots))
                return Refused("CertChainError", "The contract certificate is none of ours!");

            var fragment = new Byte[8192];

            if (!Iso2.Iso2Codec.EncodeFragment_CertificateUpdateReq(Request, fragment, out var length) ||
                !IsSigned(Message.Header.Signature, fragment.AsSpan(0, length), contract))
            {
                return Refused("SignatureError", "The vehicle has not signed this!");
            }

            // Otherwise everybody who has a contract could get the one of somebody else.
            return Compact(Iso20Keys.PcidOf(contract)) == Compact(Request.EMAID)
                       ? Answer2(Edition2, Message, contract, Request.EMAID, IsUpdate: true)
                       : Refused("NoContract", "The certificate is for another contract!");

        }


        private EVContractAnswer Answer2(ContractAuthority  Authority,
                                         Iso2.V2G_Message   Message,
                                         X509Certificate2   Receiver,
                                         String             Contract,
                                         Boolean            IsUpdate)
        {

            using var receiver     = Receiver.GetECDiffieHellmanPublicKey();

            if (receiver?.KeySize != 256)
                return Refused("CertChainError", "ISO 15118-2 needs a certificate with a key on P-256!");

            // 14 or 15 characters: there is no place for the separators.
            var emaId              = Compact(Contract);

            using var key          = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            using var certificate  = Issue(Authority.Issuer, emaId, key, HashAlgorithmName.SHA256);
            var (dhKey, wrapped)   = Iso2Keys.EncryptContractKey(receiver.PublicKey, key);

            var provisioner        = new Iso2.CertificateChainType(null,  Authority.Provisioner.RawData, new Iso2.SubCertificatesType([.. Authority.AboveTheProvisioner.Select(one => one.RawData)]));
            var chain              = new Iso2.CertificateChainType("id1", certificate.RawData,           new Iso2.SubCertificatesType([.. Authority.AboveTheIssuer.Prepend(Authority.Issuer).Select(one => one.RawData)]));
            var itsKey             = new Iso2.ContractSignatureEncryptedPrivateKeyType("id2", wrapped);
            var publicKey          = new Iso2.DiffieHellmanPublickeyType              ("id3", dhKey);
            var itsEMAId           = new Iso2.EMAIDType                               ("id4", emaId);

            if (provisioner.SubCertificates!.Certificate.Count == 0)
                provisioner        = provisioner with { SubCertificates = null };

            var buffer             = new Byte[8192];
            Int32 length;

            // All four, or somebody in between could change what was not signed.
            var references         = new List<(String, Byte[])> {
                                         ("id1", Iso2Signature.Digest(buffer.AsSpan(0, Encoded(Iso2.Iso2Codec.EncodeFragment_ContractSignatureCertChain          (chain,     buffer, out length), length)))),
                                         ("id2", Iso2Signature.Digest(buffer.AsSpan(0, Encoded(Iso2.Iso2Codec.EncodeFragment_ContractSignatureEncryptedPrivateKey(itsKey,    buffer, out length), length)))),
                                         ("id3", Iso2Signature.Digest(buffer.AsSpan(0, Encoded(Iso2.Iso2Codec.EncodeFragment_DHpublickey                         (publicKey, buffer, out length), length)))),
                                         ("id4", Iso2Signature.Digest(buffer.AsSpan(0, Encoded(Iso2.Iso2Codec.EncodeFragment_eMAID                               (itsEMAId,  buffer, out length), length))))
                                     };

            using var signer       = PrivateKeyOf(Authority.Provisioner);
            var signature          = XmlDsigInterop2.Sign(Iso2Signature.BuildSignedInfo(references, includeExiTransform: true), signer);

            var response           = new Iso2.V2G_Message(
                                         new Iso2.MessageHeaderType(Message.Header.SessionID, null, signature),
                                         new Iso2.BodyType(
                                             IsUpdate
                                                 ? new Iso2.CertificateUpdateResType      (Iso2.ResponseCode.OK, provisioner, chain, itsKey, publicKey, itsEMAId, RetryCounter: null)
                                                 : new Iso2.CertificateInstallationResType(Iso2.ResponseCode.OK, provisioner, chain, itsKey, publicKey, itsEMAId)
                                         )
                                     );

            var exi                = new Byte[16384];

            return new EVContractAnswer(exi[..Encoded(Iso2.Iso2Codec.TryEncode(response, exi, out length), length)]);

        }


        private static Boolean IsSigned(Iso2.SignatureType?  Signature,
                                        ReadOnlySpan<Byte>   Fragment,
                                        X509Certificate2     Signer)
        {

            using var key = Signer.GetECDsaPublicKey();

            return key is not null                                  &&
                   Signature?.SignedInfo.Reference.Count == 1       &&
                   Iso2Signature.VerifyReference(Signature.SignedInfo.Reference[0], Fragment) &&
                  (Iso2Signature.  Verify                 (Signature.SignedInfo, Signature.SignatureValue.Value, key) ||
                   XmlDsigInterop2.VerifyStandaloneXmldsig(Signature.SignedInfo, Signature.SignatureValue.Value, key));

        }

        #endregion

        #region (private) Install(ContractRequest, Request)                       ISO 15118-20

        private async Task<EVContractAnswer> Install(EVContractRequest                 ContractRequest,
                                                     Iso20.CertificateInstallationReq  Request,
                                                     CancellationToken                 CancellationToken)
        {

            if (Edition20 is null)
                return Refused("NotEnabled", "There are no contracts for ISO 15118-20!");

            var itsChain           = Request.OEMProvisioningCertificateChain;
            using var vehicle      = Load(itsChain.Certificate);

            if (vehicle is null || !Comes(vehicle, itsChain.SubCertificates?.Certificate ?? [], OEMRoots))
                return Refused("CertChainError", "The certificate of the vehicle does not come from a known manufacturer!");

            var fragment           = new Byte[16384];

            if (!Iso20.CommonMessagesCodec.EncodeFragment_OEMProvisioningCertificateChain(itsChain, fragment, out var length) ||
                !IsSigned(Request.Header.Signature, fragment.AsSpan(0, length), vehicle))
            {
                return Refused("SignatureError", "The vehicle has not signed this!");
            }

            using var receiver     = vehicle.GetECDiffieHellmanPublicKey();

            if (receiver?.KeySize != 521)
                return Refused("CertChainError", "ISO 15118-20 needs a certificate with a key on P-521!");

            #region Which contract is next?

            var pcid               = Iso20Keys.PcidOf(vehicle);
            var wanted             = ContractRequest.PrioritizedEMAIds.Select(Compact).ToList();

            var contracts          = (await ContractsOf(pcid, CancellationToken)).
                                         Select ((contract, i) => (contract, i, rank: wanted.IndexOf(Compact(contract)))).
                                         OrderBy(one => one.rank < 0 ? Int32.MaxValue : one.rank).
                                         ThenBy (one => one.i).
                                         Select (one => one.contract).
                                         Take   ((Int32) Math.Min(ContractRequest.MaximumContractCertificateChains ?? Request.MaximumContractCertificateChains, 255)).
                                         ToArray();

            var now                = clock.GetUtcNow();

            foreach (var old in handedOut.Where(one => now - one.Value.Since > forgetAfter))
                handedOut.TryRemove(old);

            var given              = handedOut.GetOrAdd(
                                         $"{ContractRequest.ChargingStationId}/{Convert.ToHexString(Request.Header.SessionID)}/{pcid}",
                                         _ => (now, [])
                                     ).Contracts;

            String? next;
            UInt32  remaining;

            lock (given)
            {

                next       = contracts.FirstOrDefault(contract => !given.Contains(contract));

                if (next is not null)
                    given.Add(next);

                remaining  = (UInt32) contracts.Count(contract => !given.Contains(contract));

            }

            if (next is null)
                return Refused("NoContract", "There is no contract for this vehicle!");

            #endregion

            using var key          = ECDsa.Create(ECCurve.NamedCurves.nistP521);
            using var certificate  = Issue(Edition20.Issuer, next, key, HashAlgorithmName.SHA512);
            var (dhKey, wrapped)   = Iso20Keys.EncryptContractKey(receiver.PublicKey, key, pcid, certificate);

            var data               = new Iso20.SignedInstallationDataType(
                                         "sid1",
                                         new Iso20.ContractCertificateChainType(
                                             certificate.RawData,
                                             new Iso20.SubCertificatesType([.. Edition20.AboveTheIssuer.Prepend(Edition20.Issuer).Select(one => one.RawData)])
                                         ),
                                         Iso20.EcdhCurve.SECP521,
                                         dhKey,
                                         SECP521_EncryptedPrivateKey:  wrapped,
                                         X448_EncryptedPrivateKey:     null,
                                         TPM_EncryptedPrivateKey:      null
                                     );

            var buffer             = new Byte[16384];
            var itsLength          = Encoded(Iso20.CommonMessagesCodec.EncodeFragment_SignedInstallationData(data, buffer, out length), length);

            using var signer       = PrivateKeyOf(Edition20.Provisioner);

            var response           = new Iso20.CertificateInstallationRes(
                                         new Iso20.MessageHeaderType(
                                             Request.Header.SessionID,
                                             (UInt64) now.ToUnixTimeSeconds(),
                                             XmlDsigInteropSign.Sign("sid1", buffer.AsSpan(0, itsLength), signer, XmlDsigSuite.Iso20)
                                         ),
                                         Iso20.ResponseCode.OK,
                                         Iso20.Processing.Finished,
                                         new Iso20.CertificateChainType(
                                             Edition20.Provisioner.RawData,
                                             Edition20.AboveTheProvisioner.Count == 0
                                                 ? null
                                                 : new Iso20.SubCertificatesType([.. Edition20.AboveTheProvisioner.Select(one => one.RawData)])
                                         ),
                                         data,
                                         (Byte) remaining
                                     );

            return new EVContractAnswer(
                       buffer[..Encoded(Iso20.CommonMessagesCodec.TryEncode(response, buffer, out length), length)],
                       remaining
                   );

        }


        private static Boolean IsSigned(Iso20.SignatureType?  Signature,
                                        ReadOnlySpan<Byte>    Fragment,
                                        X509Certificate2      Signer)
        {

            using var key = Signer.GetECDsaPublicKey();

            return key is not null                                  &&
                   Signature?.SignedInfo.Reference.Count == 1       &&
                   Iso20Signature.VerifyReference(Signature.SignedInfo.Reference[0], Fragment) &&
                  (Iso20Signature.      Verify                 (Signature.SignedInfo, Signature.SignatureValue.Value, key) ||
                   XmlDsigInteropVerify.VerifyStandaloneXmldsig(Signature.SignedInfo, Signature.SignatureValue.Value, key, HashAlgorithmName.SHA512));

        }

        #endregion


        #region (private) Issue(Issuer, Contract, Key, Hash)

        private X509Certificate2 Issue(X509Certificate2   Issuer,
                                       String             Contract,
                                       ECDsa              Key,
                                       HashAlgorithmName  Hash)
        {

            var name      = new X500DistinguishedNameBuilder();
            name.AddCommonName(Contract);
            name.AddDomainComponent("MO");

            var request   = new CertificateRequest(name.Build(), Key, Hash);

            request.CertificateExtensions.Add(new X509BasicConstraintsExtension       (false, false, 0, true));
            request.CertificateExtensions.Add(new X509KeyUsageExtension               (X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.NonRepudiation | X509KeyUsageFlags.KeyEncipherment | X509KeyUsageFlags.KeyAgreement, true));
            request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension   (request.PublicKey, X509SubjectKeyIdentifierHashAlgorithm.ShortSha1, false));   // It is part of what the private key is sealed with.
            request.CertificateExtensions.Add(X509AuthorityKeyIdentifierExtension.CreateFromCertificate(Issuer, true, false));

            if (OCSPResponder is not null)
                request.CertificateExtensions.Add(new X509AuthorityInformationAccessExtension([ OCSPResponder.ToString() ], null));

            var now       = clock.GetUtcNow();
            var until     = now + ValidFor;
            var issuerEnd = new DateTimeOffset(Issuer.NotAfter.ToUniversalTime());

            using var key = PrivateKeyOf(Issuer);

            return request.Create(
                       Issuer.SubjectName,
                       X509SignatureGenerator.CreateForECDsa(key),
                       now.AddMinutes(-5),
                       until < issuerEnd ? until : issuerEnd,
                       [ 0x01, .. RandomNumberGenerator.GetBytes(15) ]
                   );

        }

        #endregion

        #region (private) Comes(Certificate, SubCAs, Roots)

        private Boolean Comes(X509Certificate2            Certificate,
                              IEnumerable<Byte[]>         SubCAs,
                              X509Certificate2Collection  Roots)

            => VehicleCertificates.Check(
                   Certificate,
                   [.. SubCAs.Select(Load).OfType<X509Certificate2>(), .. OEMSubCAs],
                   Roots,
                   clock.GetUtcNow()
               ).IsValid;

        #endregion

        #region (private static) Load(...) / PrivateKeyOf(...) / Compact(...) / Encoded(...)

        private static X509Certificate2? Load(Byte[] Certificate)
        {
            try
            {
                return X509CertificateLoader.LoadCertificate(Certificate);
            }
            catch (CryptographicException)
            {
                return null;
            }
        }

        private static ECDsa PrivateKeyOf(X509Certificate2 Certificate)
            => Certificate.GetECDsaPrivateKey() ?? throw new InvalidOperationException($"There is no private key for '{Certificate.Subject}'!");

        /// <summary>
        /// The separators within the identification of a contract mean nothing.
        /// </summary>
        private static String Compact(String Contract)
            => new ([.. Contract.Where(Char.IsAsciiLetterOrDigit).Select(Char.ToUpperInvariant)]);

        private static Int32 Encoded(Boolean IsOk, Int32 Length)
            => IsOk
                   ? Length
                   : throw new InvalidOperationException("The contract certificate can not be encoded!");

        #endregion

    }

}
