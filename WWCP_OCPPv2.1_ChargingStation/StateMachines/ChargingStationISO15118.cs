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

using System.Collections.Concurrent;
using System.Security.Cryptography.X509Certificates;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// What a <see cref="TestChargingStationNode"/> tells its CSMS of vehicles that speak ISO 15118, and
    /// these of the CSMS: contracts (C07), new contract certificates (M01, M02), the status of its own
    /// certificates (M06), and when to charge (K15 - K20).
    /// </summary>
    /// <remarks>
    /// This knows no message of ISO 15118. Whoever has a vehicle at the cable - a SECC, or a test - calls
    /// <see cref="Connected"/>, <see cref="PresentContract"/>, <see cref="AskFor"/>, <see cref="Choose"/> and
    /// <see cref="SessionEnded"/>, and hears by the events below when the vehicle has to do something.
    ///
    /// There is no discharging: a vehicle that can do so only charges.
    /// </remarks>
    public sealed partial class ChargingStationISO15118 : IDisposable
    {

        #region Data

        /// <summary>
        /// How long to plan for when a vehicle does not say when it leaves.
        /// </summary>
        private static readonly TimeSpan                             defaultDuration   = TimeSpan.FromHours(24);

        private readonly TestChargingStationNode                     station;

        private readonly ConcurrentDictionary<EVSE_Id, ConnectedVehicle>  vehicles      = [];

        #endregion

        #region Properties

        /// <summary>
        /// What the station can do, and what the CSMS wants of it.
        /// </summary>
        public ISO15118Ctrlr                  Settings             { get; }

        /// <summary>
        /// The clock of the station.
        /// </summary>
        public TimeProvider                   Clock
            => station.Clock;

        /// <summary>
        /// How long a vehicle waits for its charging profile. It gives up after a minute.
        /// </summary>
        public TimeSpan                       WaitForAProfile      { get; set; } = TimeSpan.FromSeconds(50);

        /// <summary>
        /// The vehicles that are there.
        /// </summary>
        public IEnumerable<ConnectedVehicle>  Vehicles
            => vehicles.Values;

        private Boolean                       IsOnline
            => station.OCPP.IsConnectedTo(SourceRouting.CSMS);

        #endregion

        #region Events

        /// <summary>
        /// There is something else for a vehicle than it was offered: it has to negotiate anew, and gets it
        /// by <see cref="AskFor"/> (K16.FR.02).
        /// </summary>
        public event Func<ConnectedVehicle, Task>?  OnRenegotiationWanted;

        /// <summary>
        /// A vehicle may use other ways of energy transfer than before (Q02.FR.06).
        /// </summary>
        public event Func<ConnectedVehicle, Task>?  OnServiceRenegotiationWanted;

        #endregion

        #region Constructor(s)

        internal ChargingStationISO15118(TestChargingStationNode  ChargingStation,
                                         IEnumerable<String>      Protocols,
                                         Boolean                  ContractValidationOffline,
                                         Boolean                  CentralContractValidationAllowed)
        {

            this.station   = ChargingStation;

            this.Settings  = new ISO15118Ctrlr(
                                 Enabled:                                  true,
                                 PnCEnabled:                               true,
                                 ContractValidationOffline:                ContractValidationOffline,
                                 CentralContractValidationAllowed:         CentralContractValidationAllowed,
                                 ContractCertificateInstallationEnabled:   true,
                                 V2GCertificateInstallationEnabled:        ChargingStation.Certificates?.SECCId is not null
                                                                               ? true
                                                                               : null,
                                 SeccId:                                   ChargingStation.Certificates?.SECCId,
                                 ProtocolSupported:                        Protocols
                             );

            this.looking   = ChargingStation.Clock.CreateTimer(
                                 _ => InTheBackground(() => RefreshStatuses()),
                                 null,
                                 LookEvery,
                                 LookEvery
                             );

        }

        #endregion


        #region VehicleAt(EVSEId)

        /// <summary>
        /// The vehicle at an EVSE, or null when there is none that speaks ISO 15118.
        /// </summary>
        public ConnectedVehicle? VehicleAt(EVSE_Id EVSEId)
            => vehicles.GetValueOrDefault(EVSEId);

        #endregion

        #region PhasesAt(EVSEId) / PowerAt(EVSEId) / AllowedPowerAt(EVSEId) / MayCharge(EVSEId)

        /// <summary>
        /// The number of phases of the given EVSE. 0 means direct current.
        /// </summary>
        /// <param name="EVSEId">The EVSE.</param>
        public Byte PhasesAt(EVSE_Id EVSEId)

            => station.TryGetEVSE(EVSEId, out var evse)
                   ? ChargingInfrastructure.PhasesOf(evse)
                   : (Byte) 0;

        /// <summary>
        /// What the given EVSE can deliver.
        /// </summary>
        /// <param name="EVSEId">The EVSE.</param>
        public Watt PowerAt(EVSE_Id EVSEId)

            => Watt.FromW(
                   station.TryGetEVSE(EVSEId, out var evse)
                       ? ChargingInfrastructure.MaxPowerOf(evse)
                       : 0
               );

        /// <summary>
        /// What the given EVSE may deliver right now, or null when nobody limits it.
        /// </summary>
        /// <param name="EVSEId">The EVSE.</param>
        public Watt? AllowedPowerAt(EVSE_Id EVSEId)

            => station.TryGetEVSE(EVSEId, out var evse)
                   ? evse.AllowedPower
                   : null;

        /// <summary>
        /// Whether somebody may charge at the given EVSE, however this was found out.
        /// </summary>
        /// <param name="EVSEId">The EVSE.</param>
        public Boolean MayCharge(EVSE_Id EVSEId)

            => station.Transactions.IsAuthorized(EVSEId);

        #endregion

        #region Connected(EVSEId, VehicleId, ProtocolAgreed, ProtocolsSupported = null)

        /// <summary>
        /// A vehicle has begun to speak.
        /// </summary>
        /// <param name="EVSEId">The EVSE.</param>
        /// <param name="VehicleId">Its EVCCID.</param>
        /// <param name="ProtocolAgreed">The version of ISO 15118: "&lt;uri&gt;,&lt;major&gt;,&lt;minor&gt;".</param>
        /// <param name="ProtocolsSupported">The versions it knows, the one it likes best first.</param>
        /// <returns>The vehicle, or null when ISO 15118 is switched off or there is no such EVSE.</returns>
        public ConnectedVehicle? Connected(EVSE_Id               EVSEId,
                                           String?               VehicleId,
                                           String?               ProtocolAgreed,
                                           IEnumerable<String>?  ProtocolsSupported   = null)
        {

            if (Settings.Enabled != true || !station.TryGetEVSE(EVSEId, out _))
                return null;

            // After a pause it is the same one, with the same transaction.
            var vehicle = vehicles.GetOrAdd(EVSEId, id => new ConnectedVehicle(id));

            if (vehicle.VehicleId is not null && vehicle.VehicleId != VehicleId)
                vehicles[EVSEId] = vehicle = new ConnectedVehicle(EVSEId);

            vehicle.VehicleId           = VehicleId;
            vehicle.ProtocolAgreed      = ProtocolAgreed;
            vehicle.ProtocolsSupported  = ProtocolsSupported?.Take(20).ToArray() ?? [];

            return vehicle;

        }

        #endregion

        #region (internal) Follow(EVSE, Machine)

        /// <summary>
        /// Something happened at an EVSE, and this may be the end of a vehicle's stay or of its transaction.
        /// </summary>
        internal void Follow(ChargingStationEVSE      EVSE,
                             TransactionStateMachine  Machine)
        {

            if (!Machine.Facts.IsEVConnected)
            {
                if (vehicles.TryRemove(EVSE.Id, out var gone))
                    gone.WaitsForAProfile?.TrySetResult();
            }

        }

        #endregion


        #region PresentContract(EVSEId, Certificates, EMAId = null, CancellationToken = default)

        /// <summary>
        /// A vehicle wants to charge with its contract certificate (C07).
        /// </summary>
        /// <remarks>
        /// That the vehicle has the private key of the certificate was checked by whoever speaks with it.
        /// </remarks>
        /// <param name="EVSEId">The EVSE.</param>
        /// <param name="Certificates">The contract certificate, followed by those of its issuers.</param>
        /// <param name="EMAId">The contract the vehicle says it has, or null when it does not say this.</param>
        /// <param name="CancellationToken">An optional token to cancel this.</param>
        public async Task<ContractAnswer> PresentContract(EVSE_Id                          EVSEId,
                                                          IReadOnlyList<X509Certificate2>  Certificates,
                                                          String?                          EMAId               = null,
                                                          CancellationToken                CancellationToken   = default)
        {

            if (Settings.Enabled != true || Settings.PnCEnabled != true || !station.TryGetEVSE(EVSEId, out var evse))
                return new ContractAnswer(null);

            // Somebody has paid with a card, or this is the vehicle after a pause.
            if (station.Transactions.IsAuthorized(EVSEId))
                return new ContractAnswer(AuthorizationStatus.Accepted);

            if (Certificates.Count == 0)
                return new ContractAnswer(null, AuthorizeCertificateStatus.NoCertificateAvailable);

            var contractId   = VehicleCertificates.CommonNameOf(Certificates[0]);

            if (contractId is null || (EMAId is not null && !VehicleCertificates.IsForContract(Certificates[0], EMAId)))
                return new ContractAnswer(AuthorizationStatus.Invalid, AuthorizeCertificateStatus.CertChainError);

            // Q01.FR.02: the CSMS may want to know which vehicle this is. ISO 15118-2 has only a MAC address for it.
            var vehicle      = VehicleAt(EVSEId);
            var idToken      = new IdToken(
                                   contractId,
                                   IdTokenType.eMAID,
                                   vehicle?.VehicleId is String vehicleId && vehicle.SpeaksEdition20
                                       ? [ new AdditionalInfo(vehicleId, "EVCCID") ]
                                       : null
                               );
            var checks       = VehicleCertificates.Check(
                                   Certificates[0],
                                   Certificates.Skip(1),
                                   Roots(),
                                   station.Now
                               );

            AuthorizeCertificateStatus? certificateStatus = null;

            var status       = await station.Simulator.PresentContract(
                                         evse,
                                         idToken,
                                         async () => {

                                             var (idTokenInfo, itsStatus) = await Authorize(idToken, Certificates, checks, EVSEId, CancellationToken);

                                             certificateStatus = itsStatus;

                                             return idTokenInfo;

                                         },
                                         CancellationToken
                                     );

            return new ContractAnswer(status, certificateStatus);

        }

        #endregion

        #region (private) Authorize(IdToken, Certificates, Path, EVSEId, CancellationToken)

        private async Task<(IdTokenInfo?, AuthorizeCertificateStatus?)> Authorize(IdToken                          IdToken,
                                                                                  IReadOnlyList<X509Certificate2>  Certificates,
                                                                                  CertificatePath                  Path,
                                                                                  EVSE_Id                          EVSEId,
                                                                                  CancellationToken                CancellationToken)
        {

            #region Nobody has to be asked about this one

            if (Path.Problem == CertificatePathProblems.Expired)
                return (new IdTokenInfo(AuthorizationStatus.Expired), AuthorizeCertificateStatus.CertificateExpired);

            if (Path.Problem == CertificatePathProblems.Invalid)
                return (new IdTokenInfo(AuthorizationStatus.Invalid), AuthorizeCertificateStatus.CertChainError);

            #endregion

            if (IsOnline && station.Authorization.Settings.DisableRemoteAuthorization != true)
            {

                // C07.FR.06: only the CSMS may know the root.
                if (!Path.IsValid && Settings.CentralContractValidationAllowed != true)
                    return (new IdTokenInfo(AuthorizationStatus.Invalid), AuthorizeCertificateStatus.CertChainError);

                // C07.FR.02: it asks whether they were revoked.
                var hashData      = Path.IsValid
                                        ? VehicleCertificates.HashesOf(Path.Certificates).
                                              Where (one => one.Responder is not null).
                                              Select(one => HashDataOf(one.Hashes, one.Responder!)).
                                              OfType<OCSPRequestData>().
                                              Take  (4).
                                              ToArray()
                                        : [];

                // Not all of them say where: the CSMS has to find out itself.
                var sendsThem     = !Path.IsValid ||
                                    (hashData.Length < Path.Certificates.Count - 1 && Settings.CentralContractValidationAllowed == true);

                using var waiting = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken, station.Connectivity.WhileConnected);

                var response      = await station.Authorize(
                                              IdToken:                      IdToken,
                                              CertificateChain:             sendsThem
                                                                                ? CertificateChain.Parse(String.Join('\n', Certificates.Select(one => one.ExportCertificatePem())))
                                                                                : null,
                                              ISO15118CertificateHashData:  sendsThem
                                                                                ? null
                                                                                : hashData,
                                              CancellationToken:            waiting.Token
                                          );

                if (response.Result.ResultCode == ResultCode.OK)
                {

                    var certificateStatus = response.CertificateStatus;

                    // What a wrong certificate says is nothing about the contract it names.
                    if (certificateStatus is null                                ||
                        certificateStatus == AuthorizeCertificateStatus.Accepted ||
                        certificateStatus == AuthorizeCertificateStatus.ContractCancelled)
                    {

                        station.Authorization.TheCSMSSaid(IdToken, response.IdTokenInfo);

                        // I08.FR.04
                        station.Tariffs?.TheCSMSSaid(
                            IdToken,
                            response.IdTokenInfo.Status == AuthorizationStatus.Accepted
                                ? response.Tariff
                                : null
                        );

                    }

                    if (response.AllowedEnergyTransfers.Any() && VehicleAt(EVSEId) is ConnectedVehicle vehicle)
                        vehicle.AllowedEnergyTransfers = [.. response.AllowedEnergyTransfers];

                    // Both have to be good.
                    return response.IdTokenInfo.Status == AuthorizationStatus.Accepted &&
                           certificateStatus.HasValue                                  &&
                           certificateStatus != AuthorizeCertificateStatus.Accepted

                               ? (new IdTokenInfo(AuthorizationStatus.Invalid), certificateStatus)
                               : (response.IdTokenInfo,                         certificateStatus);

                }

                // It was asked, and has no answer. This is not the same as being offline.
                if (IsOnline)
                    return (null, null);

            }

            // C07.FR.07
            if (Settings.ContractValidationOffline != true)
                return (null, null);

            // C07.FR.08: nobody can say whether it was revoked, and the CSMS wants it to charge nevertheless.
            return Path.IsValid
                       ? (station.Authorization.AuthorizeAlone(IdToken), AuthorizeCertificateStatus.Accepted)   // C07.FR.09 - C07.FR.12
                       : (new IdTokenInfo(AuthorizationStatus.Invalid),  AuthorizeCertificateStatus.CertChainError);

        }


        /// <summary>
        /// The certificates contracts go back to.
        /// </summary>
        private IEnumerable<X509Certificate2> Roots()

            => station.CertificateSources.
                   Installed([
                       InstallCertificateUse.V2GRootCertificate.ToString(),
                       InstallCertificateUse.MORootCertificate. ToString()
                   ]).
                   Select(installed => installed.Certificate);


        private static OCSPRequestData? HashDataOf(CertificateHashes  Hashes,
                                                   String             Responder)

            => URL.TryParse(Responder, out var url)
                   ? new OCSPRequestData(
                         HashAlgorithm.Parse(Hashes.HashAlgorithm),
                         Hashes.IssuerNameHash,
                         Hashes.IssuerKeyHash,
                         Hashes.SerialNumber,
                         url
                     )
                   : null;

        #endregion

        #region AskForAContract(SchemaVersion, Action, EXIRequest, MaximumContractCertificateChains = null, ...)

        /// <summary>
        /// A vehicle wants a contract certificate: ask the CSMS for it (M01, M02).
        /// </summary>
        /// <param name="SchemaVersion">The version of ISO 15118, by the namespace of its messages.</param>
        /// <param name="Action">Whether this is its first one, or in place of another.</param>
        /// <param name="EXIRequest">The request of the vehicle, as it came.</param>
        /// <param name="MaximumContractCertificateChains">How many it can take. Only in ISO 15118-20 (M01.FR.02, M01.FR.03).</param>
        /// <param name="PrioritizedEMAIds">The contracts it would like to have first. Only in ISO 15118-20.</param>
        /// <param name="CancellationToken">An optional token to cancel this.</param>
        /// <returns>The response for the vehicle, or null when there is none.</returns>
        public async Task<NewContract?> AskForAContract(ISO15118SchemaVersion  SchemaVersion,
                                                        CertificateAction      Action,
                                                        Byte[]                 EXIRequest,
                                                        UInt32?                MaximumContractCertificateChains   = null,
                                                        IEnumerable<EMA_Id>?   PrioritizedEMAIds                  = null,
                                                        CancellationToken      CancellationToken                  = default)
        {

            if (Settings.Enabled != true || Settings.ContractCertificateInstallationEnabled != true || !IsOnline)
                return null;

            using var waiting  = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken, station.Connectivity.WhileConnected);

            var response       = await station.Get15118EVCertificate(
                                           SchemaVersion,
                                           Action,
                                           EXIData.Parse(Convert.ToBase64String(EXIRequest)),
                                           MaximumContractCertificateChains,
                                           PrioritizedEMAIds,
                                           CancellationToken:  waiting.Token
                                       );

            if (response.Result.ResultCode != ResultCode.OK || response.Status != ISO15118EVCertificateStatus.Accepted)
                return null;

            try
            {
                return new NewContract(
                           Convert.FromBase64String(response.EXIResponse.ToString()),
                           response.RemainingContracts
                       );
            }
            catch (FormatException)
            {
                DebugX.Log("The CSMS has sent a contract certificate that is not Base64 encoded!");
                return null;
            }

        }

        #endregion


        #region SessionEnded(EVSEId)

        /// <summary>
        /// The vehicle has ended its session, and does not come back: it is charged no more (TC_E_46). A pause
        /// is none of this.
        /// </summary>
        /// <param name="EVSEId">The EVSE.</param>
        public async Task SessionEnded(EVSE_Id EVSEId)
        {

            if (!station.TryGetEVSE(EVSEId, out var evse))
                return;

            if (VehicleAt(EVSEId) is ConnectedVehicle vehicle)
            {
                vehicle.WaitsForAProfile?.TrySetResult();
                vehicle.Needs             = null;
                vehicle.UntoldNeeds       = null;
                vehicle.Choice            = null;
                vehicle.Offers            = [];
                vehicle.ShallRenegotiate  = false;
                vehicle.IsNegotiating     = false;
            }

            await station.Simulator.StoppedByEV(evse);

        }

        #endregion

        #region (internal) MayUse(TransactionId, EnergyTransferModes)

        /// <summary>
        /// The CSMS says which ways of energy transfer a vehicle may use (Q02.FR.06).
        /// </summary>
        /// <returns>What to do once the CSMS has its answer; or null when there is no such transaction.</returns>
        internal Func<Task>? MayUse(Transaction_Id                   TransactionId,
                                    IEnumerable<EnergyTransferMode>  EnergyTransferModes)
        {

            var evse = station.EVSEs.FirstOrDefault(one => one.IsCharging && one.TransactionId == TransactionId);

            if (evse is null || VehicleAt(evse.Id) is not ConnectedVehicle vehicle)
                return null;

            var allowed    = EnergyTransferModes.Distinct().ToArray();
            var isChanged  = vehicle.AllowedEnergyTransfers is null ||
                            !vehicle.AllowedEnergyTransfers.ToHashSet().SetEquals(allowed);

            vehicle.AllowedEnergyTransfers = allowed;

            return () => isChanged
                             ? Raise(OnServiceRenegotiationWanted, vehicle)
                             : Task.CompletedTask;

        }

        #endregion


        #region (private static) Raise(Event, Vehicle) / InTheBackground(What)

        private static async Task Raise(Func<ConnectedVehicle, Task>?  Event,
                                        ConnectedVehicle               Vehicle)
        {
            foreach (var handler in Event?.GetInvocationList().Cast<Func<ConnectedVehicle, Task>>() ?? [])
            {
                try
                {
                    await handler(Vehicle);
                }
                catch (Exception e)
                {
                    DebugX.LogException(e, nameof(ChargingStationISO15118));
                }
            }
        }


        private static void InTheBackground(Func<Task> What)

            => _ = Task.Run(async () => {
                       try
                       {
                           await What();
                       }
                       catch (Exception e)
                       {
                           DebugX.LogException(e, nameof(ChargingStationISO15118));
                       }
                   });

        #endregion

        #region Dispose()

        /// <inheritdoc/>
        public void Dispose()
            => looking.Dispose();

        #endregion

    }

}
