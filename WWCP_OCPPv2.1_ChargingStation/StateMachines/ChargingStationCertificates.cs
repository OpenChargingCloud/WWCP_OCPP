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

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The certificates a charging station keeps itself, and how it gets new ones (A02, A03, M03 - M05).
    /// </summary>
    /// <remarks>
    /// See <see cref="TestChargingStationNode.KeepsItsCertificates"/>. The owner of a node that has the
    /// keys itself answers through <see cref="TestChargingStationNode.OnSignCertificateTrigger"/> and
    /// <see cref="TestChargingStationNode.OnCertificateSignedByOwner"/>, and wins.
    /// </remarks>
    public sealed class ChargingStationCertificates
    {

        #region Data

        /// <summary>
        /// How often to look whether a certificate expires.
        /// </summary>
        private static readonly TimeSpan                      LookEvery   = TimeSpan.FromHours(1);

        private readonly TestChargingStationNode              station;
        private readonly Lock                                 gate        = new();
        private readonly HashSet<String>                      renewing    = [];
        private readonly ITimer                               looking;
        private          X509Certificate2?                    given;

        #endregion

        #region Properties

        /// <summary>
        /// The certificates themselves.
        /// </summary>
        public OwnCertificates   Kept                      { get; }

        /// <summary>
        /// The identification of the SECC, which is the common name of its certificates for ISO 15118;
        /// or null when this station has none of those.
        /// </summary>
        public String?           SECCId                    { get; }

        /// <summary>
        /// How long to wait for a certificate before it is asked for again. Doubled each time (A02.FR.18).
        /// </summary>
        public TimeSpan          CertSigningWaitMinimum    { get; set; }

        /// <summary>
        /// How often this time is doubled before the station gives up (A02.FR.19).
        /// </summary>
        public UInt16            CertSigningRepeatTimes    { get; set; }

        #endregion

        #region Constructor(s)

        internal ChargingStationCertificates(TestChargingStationNode  ChargingStation,
                                             Boolean                  AdditionalRootCertificateCheck,
                                             TimeSpan                 CertSigningWaitMinimum,
                                             UInt16                   CertSigningRepeatTimes,
                                             UInt16                   MaxCertificates,
                                             String?                  SECCId,
                                             String?                  Directory)
        {

            this.station                 = ChargingStation;
            this.SECCId                  = SECCId;
            this.CertSigningWaitMinimum  = CertSigningWaitMinimum;
            this.CertSigningRepeatTimes  = CertSigningRepeatTimes;

            this.Kept                    = new OwnCertificates(
                                               () => ChargingStation.Now,
                                               ChargingStation.CertificateSources,
                                               InstallCertificateUse.CSMSRootCertificate.       ToString(),
                                               CertificateSigningUse.ChargingStationCertificate.ToString(),
                                               AdditionalRootCertificateCheck,
                                               MaxCertificates,
                                               Directory
                                           );

            this.looking                 = ChargingStation.Clock.CreateTimer(
                                               _ => InTheBackground(RenewWhatExpires),
                                               null,
                                               LookEvery,
                                               LookEvery
                                           );

        }

        #endregion


        #region (internal) Variables()

        /// <summary>
        /// What the SecurityCtrlr says about all this (part 2, 2.2.4, 2.2.6 - 2.2.9).
        /// </summary>
        internal IEnumerable<VariableConfig> Variables()

            => [

                   new VariableConfig(
                       Name:             "CertificateEntries",
                       ValueGetter:      () => Kept.Count.ToString(),
                       Attributes:       new VariableAttribute(Mutability: MutabilityTypes.ReadOnly),
                       Characteristics:  new VariableCharacteristics(DataTypes.Integer, MaxLimit: Kept.MaxCertificates),
                       Description:      I18NString.Create("Amount of certificates currently installed on the charging station.")
                   ),

                   new VariableConfig(
                       Name:             "AdditionalRootCertificateCheck",
                       ValueGetter:      () => Kept.AdditionalRootCertificateCheck ? "true" : "false",
                       Attributes:       new VariableAttribute(Mutability: MutabilityTypes.ReadOnly),
                       Characteristics:  new VariableCharacteristics(DataTypes.Boolean),
                       Description:      I18NString.Create("Whether a new CSMS root certificate replaces the old one, and has to be signed by it.")
                   ),

                   new VariableConfig(
                       Name:             "CertSigningWaitMinimum",
                       ValueGetter:      () => ((Int64) CertSigningWaitMinimum.TotalSeconds).ToString(),
                       ValueSetter:      (newValue, oldValue) => VariableSetters.SetSeconds(newValue, 1, value => CertSigningWaitMinimum = value),
                       Attributes:       new VariableAttribute(Mutability: MutabilityTypes.ReadWrite),
                       Characteristics:  new VariableCharacteristics(DataTypes.Integer, Unit: UnitsOfMeasure.TimeSpan(), MinLimit: 1),
                       Description:      I18NString.Create("How long to wait for a signed certificate before it is asked for again. Doubled after every attempt.")
                   ),

                   new VariableConfig(
                       Name:             "CertSigningRepeatTimes",
                       ValueGetter:      () => CertSigningRepeatTimes.ToString(),
                       ValueSetter:      (newValue, oldValue) => VariableSetters.SetInteger(newValue, 0, MaxRepeatTimes, value => CertSigningRepeatTimes = (UInt16) value),
                       Attributes:       new VariableAttribute(Mutability: MutabilityTypes.ReadWrite),
                       Characteristics:  new VariableCharacteristics(DataTypes.Integer, MinLimit: 0, MaxLimit: MaxRepeatTimes),
                       Description:      I18NString.Create("How often the time to wait for a signed certificate is doubled.")
                   )

               ];

        private const Int64 MaxRepeatTimes = 16;

        #endregion

        #region (internal) UseOf(Trigger) / AskFor(Use)

        /// <summary>
        /// What certificate this trigger asks for, or null where this station has no such thing.
        /// </summary>
        internal CertificateSigningUse? UseOf(MessageTrigger Trigger)

            => Trigger == MessageTrigger.SignChargingStationCertificate                         ? CertificateSigningUse.ChargingStationCertificate :
               Trigger == MessageTrigger.SignV2GCertificate             && SECCId is not null   ? CertificateSigningUse.V2GCertificate             :
               Trigger == MessageTrigger.SignV2G20Certificate           && SECCId is not null   ? CertificateSigningUse.V2G20Certificate           :
                                                                                                  null;

        /// <summary>
        /// Make a new key, and ask the CSMS for its certificate (A02.FR.02 - A02.FR.26).
        /// </summary>
        /// <param name="Use">What the certificate is for.</param>
        /// <param name="Renews">The certificate it shall replace, when the station has noticed itself that it expires.</param>
        internal Task AskFor(CertificateSigningUse  Use,
                             String?                Renews   = null)
        {

            var isForItsCSMS  = Use == CertificateSigningUse.ChargingStationCertificate;

            var asked         = Kept.AskFor(
                                    Use.ToString(),
                                    // A00.FR.511
                                    isForItsCSMS
                                        ? station.SerialNumber ?? station.Id.ToString()
                                        : SECCId!,
                                    station.SecurityCtrlr.OrganizationName,
                                    TypeOfTheRootOf(Use).ToString(),
                                    // ISO 15118-20 wants more than ISO 15118-2 does.
                                    Use == CertificateSigningUse.V2G20Certificate
                                        ? ECCurve.NamedCurves.nistP521
                                        : ECCurve.NamedCurves.nistP256
                                );

            return Ask(asked, Use, Renews);

        }

        private static InstallCertificateUse TypeOfTheRootOf(CertificateSigningUse Use)

            => Use == CertificateSigningUse.ChargingStationCertificate
                   ? InstallCertificateUse.CSMSRootCertificate
                   : InstallCertificateUse.V2GRootCertificate;

        #endregion

        #region (private) Ask(Asked, Use, Renews)

        /// <summary>
        /// Send the request until its certificate comes, and wait longer each time (A02.FR.17 - A02.FR.19).
        /// </summary>
        private async Task Ask(CertificateAskedFor    Asked,
                               CertificateSigningUse  Use,
                               String?                Renews)
        {

            var wasAccepted = false;

            for (var repeats = 0; Kept.IsWaitingFor(Asked); repeats++)
            {

                // A02.FR.13, A02.FR.24, A02.FR.28
                var response = await station.SendCertificateSigningRequest(
                                         Asked.RequestId,
                                         Asked.SigningRequest,
                                         Use,
                                         Use == CertificateSigningUse.ChargingStationCertificate
                                             ? null
                                             : HashOfTheV2GRoot()
                                     );

                if (response.Result.ResultCode == ResultCode.OK)
                {

                    if (response.Status != GenericStatus.Accepted)
                    {
                        Kept.Forget(Asked);
                        break;
                    }

                    wasAccepted = true;

                }

                if (repeats > CertSigningRepeatTimes)
                    break;

                // Not longer than a timer can wait.
                await Task.Delay(
                          TimeSpan.FromMilliseconds(Math.Min(CertSigningWaitMinimum.TotalMilliseconds * Math.Pow(2, repeats), Int32.MaxValue)),
                          station.Clock
                      );

            }

            // Nobody has heard of it: another time.
            if (Renews is not null && !wasAccepted)
                lock (gate)
                    renewing.Remove(Renews);

        }

        private CertificateHashData? HashOfTheV2GRoot()

            => station.CertificateSources.Installed([ InstallCertificateUse.V2GRootCertificate.ToString() ]).
                       Select        (installed => HashDataOf(CertificateHashes.Of(installed.Certificate))).
                       FirstOrDefault();

        private static CertificateHashData HashDataOf(CertificateHashes Hashes)

            => new (
                   HashAlgorithm.Parse(Hashes.HashAlgorithm),
                   Hashes.IssuerNameHash,
                   Hashes.IssuerKeyHash,
                   Hashes.SerialNumber
               );

        #endregion

        #region (internal) Take(Request, AfterTheResponse)

        /// <summary>
        /// Answer a CertificateSigned, and use the certificate when it is good.
        /// </summary>
        /// <param name="Request">The request.</param>
        /// <param name="AfterTheResponse">What to do once it is answered.</param>
        internal CertificateSignedResponse Take(CSMS.CertificateSignedRequest  Request,
                                                Action<Func<Task>>             AfterTheResponse)
        {

            CertificateSignedResponse Rejected(String ReasonCode, String? Why)
                => new (Request, CertificateSignedStatus.Rejected, new StatusInfo(ReasonCode, Why));

            // A02.FR.16
            if (station.SecurityCtrlr.MaxCertificateChainSize is UInt32 max && Request.CertificateChain.TextLength > max)
                return Rejected("TooLargeElement", $"The certificate chain is longer than {max} characters.");

            var isShown          = station.SecurityCtrlr.SecurityProfile == SecurityProfiles.SecurityProfile3;
            var (answer, asked)  = Kept.Take(Request.CertificateChain, Request.SignCertificateRequestId, isShown);

            if (answer.Status != CertificateAnswerStatus.Accepted)
            {

                // A02.FR.07; one that nobody has asked for is only refused (A02.FR.27).
                if (asked is not null)
                    AfterTheResponse(() => station.QueueSecurityEventAsync(
                                               SecurityEventType.InvalidChargingStationCertificate,
                                               $"{asked.Use}: {answer.AdditionalInfo}"
                                           ));

                return Rejected(answer.ReasonCode ?? "InvalidCertificate", answer.AdditionalInfo);

            }

            station.NoteSecurityChange($"There is a new {asked!.Use}.");

            // A02.FR.08
            if (isShown && asked.Use == CertificateSigningUse.ChargingStationCertificate.ToString())
                AfterTheResponse(() => station.NetworkConfigurations.ShowTheNewCertificate());

            // M06.FR.07
            if (asked.Use != CertificateSigningUse.ChargingStationCertificate.ToString() && station.ISO15118 is ChargingStationISO15118 iso15118)
                AfterTheResponse(() => iso15118.RefreshStatuses(All: true));

            return new CertificateSignedResponse(Request, CertificateSignedStatus.Accepted);

        }

        #endregion

        #region (internal) WasStartedWith(Certificate, Roots) / Worked(WithTheNewOne)

        /// <summary>
        /// The station was connected by somebody who has given it a certificate, and certificates to trust.
        /// </summary>
        internal async Task WasStartedWith(X509Certificate2?              Certificate,
                                           IEnumerable<X509Certificate2>  Roots)
        {
            given = Certificate;
            await Kept.TakeOver(Roots);
        }

        /// <summary>
        /// The station is connected, and has shown its certificate.
        /// </summary>
        internal async Task Worked(Boolean WithTheNewOne)
        {
            // A02.FR.29: otherwise the CSMS believes that the new one is in use.
            if (Kept.Worked(WithTheNewOne))
                await station.QueueSecurityEventAsync(
                          SecurityEventType.DiscardedRenewedClientCertificate,
                          "The CSMS could not be reached with the new certificate."
                      );
        }

        #endregion

        #region (internal) RenewWhatExpires()

        /// <summary>
        /// Ask for a new certificate a month before the old one expires (A03.FR.02, A03.FR.03). When
        /// nobody answers this is not done again until the CSMS wants it (A03.FR.19).
        /// </summary>
        internal async Task RenewWhatExpires()
        {

            if (!station.IsAccepted || !station.Connectivity.IsOnline)
                return;

            foreach (var (use, certificate) in Kept.ToBeRenewed(given))
            {

                lock (gate)
                    if (!renewing.Add(certificate.Thumbprint))
                        continue;

                InTheBackground(() => AskFor(CertificateSigningUse.Parse(use), certificate.Thumbprint));

            }

            await Task.CompletedTask;

        }

        private static void InTheBackground(Func<Task> What)

            => _ = Task.Run(async () => {
                       try
                       {
                           await What();
                       }
                       catch (Exception e)
                       {
                           DebugX.LogException(e, nameof(ChargingStationCertificates));
                       }
                   });

        #endregion

        #region (internal) V2GChains() / Delete(Hashes)

        /// <summary>
        /// The certificates for ISO 15118, each with its issuers (M03.FR.05).
        /// </summary>
        internal IEnumerable<CertificateHashDataChain> V2GChains()
        {
            foreach (var (_, own) in Kept.Others)
            {

                var hashes = Kept.HashesOf(own, InstallCertificateUse.V2GRootCertificate.ToString()).
                                  Select  (HashDataOf).
                                  ToArray ();

                yield return new CertificateHashDataChain(
                                 hashes[0],
                                 GetCertificateIdUse.V2GCertificateChain,
                                 hashes.Length > 1 ? hashes.Skip(1) : null
                             );

            }
        }

        /// <summary>
        /// Delete one of the certificates of the station, or say why not; null when it is none of those.
        /// </summary>
        internal CertificateAnswer? Delete(CertificateHashes Hashes)

            // M04.FR.06
            => Kept.IsTheOneItShows(Hashes)
                   ? CertificateAnswer.Failed("InUse", "The certificate of the charging station can not be deleted.")
                   : Kept.Delete(Hashes, InstallCertificateUse.V2GRootCertificate.ToString())
                         ? CertificateAnswer.Accepted
                         : null;

        #endregion

    }

}
