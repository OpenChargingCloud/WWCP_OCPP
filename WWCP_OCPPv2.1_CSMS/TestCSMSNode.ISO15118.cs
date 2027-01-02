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

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.WebSockets;
using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// What a CSMS does for electric vehicles that speak ISO 15118: it says whether their contracts are
    /// good (C07, M06, M07), gets them new ones (M01, M02), and tells them when to charge (K15 - K20).
    /// </summary>
    /// <remarks>
    /// Without any of the properties below a CSMS does nothing of this, and says so: it answers Failed, and
    /// never Accepted.
    /// </remarks>
    public partial class TestCSMSNode
    {

        #region (class) AVehicle

        /// <summary>
        /// The vehicle of a transaction, and what it was told.
        /// </summary>
        private sealed class AVehicle(ChargingProfile_Id ProfileId)
        {
            public ChargingProfile_Id             ProfileId            { get; }      = ProfileId;
            public EVChargingWish?                Wish                 { get; set; }
            public IReadOnlyList<ChargingSchedule>  Offered            { get; set; } = [];
            public Int32                          Renegotiations       { get; set; }

            /// <summary>
            /// Only the latest wish counts.
            /// </summary>
            public CancellationTokenSource?       Planning             { get; set; }
        }

        #endregion

        #region Data

        /// <summary>
        /// How long to wait for a plan before the charging station is told that it takes longer.
        /// </summary>
        private static readonly TimeSpan  PlanWithin           = TimeSpan.FromSeconds(3);

        /// <summary>
        /// How long a vehicle waits (K15.FR.08, K18.FR.07, K19.FR.08).
        /// </summary>
        private static readonly TimeSpan  VehiclesWait         = TimeSpan.FromSeconds(60);

        /// <summary>
        /// How often a vehicle that does not keep to what it is offered gets another offer.
        /// </summary>
        private const           Int32     MaxRenegotiations    = 3;

        private readonly ConcurrentDictionary<(NetworkingNode_Id, Transaction_Id), AVehicle>  vehicles           = [];
        private readonly ConcurrentDictionary<Object, Func<Task>>                             afterTheResponse   = new (ReferenceEqualityComparer.Instance);
        private          Int64                                                                lastVehicleProfile = 1_000_000;

        #endregion

        #region Properties

        /// <summary>
        /// Who asks the OCSP responders and looks into the revocation lists, for GetCertificateStatus and
        /// GetCertificateChainStatus. Null where nobody does.
        /// </summary>
        public CertificateStatuses?                                                 CertificateStatuses       { get; set; }

        /// <summary>
        /// Who checks the certificates of contracts. Null where nobody does: then no vehicle charges with a
        /// certificate.
        /// </summary>
        public ContractCertificates?                                                ContractCertificates      { get; set; }

        /// <summary>
        /// Who issues contract certificates to vehicles. Null where nobody does.
        /// </summary>
        public IEVContractIssuer?                                                   EVContractIssuer          { get; set; }

        /// <summary>
        /// Who makes the charging schedules for vehicles. Null where nobody does.
        /// </summary>
        public IEVChargingPlanner?                                                  EVChargingPlanner         { get; set; }

        /// <summary>
        /// The ways of energy transfer somebody may use at a charging station, or null when this is not known
        /// (Q01.FR.01, Q01.FR.08). Whoever asks for another one is refused (K18.FR.21, K19.FR.15, Q01.FR.04).
        /// </summary>
        public Func<NetworkingNode_Id, IdToken, IEnumerable<EnergyTransferMode>?>?  AllowedEnergyTransfers    { get; set; }

        #endregion


        #region (private) WireISO15118()

        private void WireISO15118()
        {

            OCPP.OUT.OnNotifyEVChargingNeedsResponseSent     += (timestamp, sender, connection, request, response, runtime, sentMessageResult, ct)
                => VehicleResponseSent(request, sentMessageResult);

            OCPP.OUT.OnNotifyEVChargingScheduleResponseSent  += (timestamp, sender, connection, request, response, runtime, sentMessageResult, ct)
                => VehicleResponseSent(request, sentMessageResult);

            // An operator may send a charging profile itself: then this one is what the vehicle was offered.
            OCPP.IN.OnSetChargingProfileResponseReceived     += (timestamp, sender, connection, request, response, runtime, ct) => {

                if (response.Status == ChargingProfileStatus.Accepted                                    &&
                    request?.ChargingProfile.ChargingProfilePurpose == ChargingProfilePurpose.TxProfile  &&
                    request. ChargingProfile.TransactionId is Transaction_Id transactionId               &&
                    vehicles.TryGetValue((request.DestinationId, transactionId), out var vehicle))
                {
                    lock (vehicle)
                        vehicle.Offered = [.. request.ChargingProfile.ChargingSchedules];
                }

                return Task.CompletedTask;

            };

        }


        private Task VehicleResponseSent(Object?             Request,
                                         SentMessageResults  SentMessageResult)
        {

            if (Request is not null                                       &&
                afterTheResponse.TryRemove(Request, out var send)         &&
                SentMessageResult == SentMessageResults.Success)
            {

                // Not awaited here: this runs while the response is being sent.
                _ = Task.Run(async () => {
                    try
                    {
                        await send();
                    }
                    catch (Exception e)
                    {
                        DebugX.LogException(e, $"What follows the response to a {Request.GetType().Name}");
                    }
                });

            }

            return Task.CompletedTask;

        }

        #endregion


        #region (private) AskForTheStatus(Request, CancellationToken)

        /// <summary>
        /// The status of a certificate, as its OCSP responder says it (M06).
        /// </summary>
        private async Task<GetCertificateStatusResponse> AskForTheStatus(GetCertificateStatusRequest  Request,
                                                                         CancellationToken            CancellationToken)
        {

            if (CertificateStatuses is not CertificateStatuses statuses)
                return new GetCertificateStatusResponse(
                           Request,
                           GetCertificateStatus.Failed,
                           OCSPResult.Empty,
                           new StatusInfo("NotEnabled", "This CSMS does not ask any OCSP responders!")
                       );

            var answer = await statuses.AskOCSP(
                                   Request.OCSPRequestData.ToHashes(),
                                   Request.OCSPRequestData.ResponderURL.ToString(),
                                   CancellationToken
                               );

            // M06.FR.02 - M06.FR.04: also "revoked" is an answer, which the vehicle reads itself.
            return answer.Response is Byte[] response
                       ? new GetCertificateStatusResponse(
                             Request,
                             GetCertificateStatus.Accepted,
                             OCSPResult.Parse(Convert.ToBase64String(response))
                         )
                       : new GetCertificateStatusResponse(
                             Request,
                             GetCertificateStatus.Failed,
                             OCSPResult.Empty,
                             new StatusInfo("OCSPFailed", Shortened(answer.Why))
                         );

        }

        #endregion

        #region (private) AskForTheStatuses(Request, CancellationToken)

        /// <summary>
        /// The statuses of the certificates of a chain (M07).
        /// </summary>
        private async Task<GetCertificateChainStatusResponse> AskForTheStatuses(GetCertificateChainStatusRequest  Request,
                                                                                CancellationToken                 CancellationToken)

            => new (
                   Request,
                   await Task.WhenAll(
                             Request.CertificateStatusRequests.Select(async certificate => {

                                 // M07.FR.02, M07.FR.05
                                 var answer = new RevocationAnswer(RevocationStatus.Failed, Now);

                                 if (CertificateStatuses is CertificateStatuses statuses)
                                     foreach (var url in certificate.URLs)
                                     {

                                         answer = certificate.Source == CertificateStatusSource.CRL
                                                      ? await statuses.AskCRL (certificate.CertificateHashData.ToHashes(), url.ToString(), CancellationToken)
                                                      : await statuses.AskOCSP(certificate.CertificateHashData.ToHashes(), url.ToString(), CancellationToken);

                                         if (answer.Status != RevocationStatus.Failed)
                                             break;

                                     }

                                 return new CertificateStatusInfo(
                                            certificate.CertificateHashData,
                                            certificate.Source,
                                            answer.Status switch {
                                                RevocationStatus.Good     => CertificateStatus.Good,
                                                RevocationStatus.Revoked  => CertificateStatus.Revoked,
                                                RevocationStatus.Unknown  => CertificateStatus.Unknown,
                                                _                         => CertificateStatus.Failed
                                            },
                                            answer.NextUpdate
                                        );

                             })
                         )
               );

        #endregion

        #region (private) IssueAContract(Request, CancellationToken)

        /// <summary>
        /// A vehicle wants a contract certificate (M01, M02).
        /// </summary>
        private async Task<Get15118EVCertificateResponse> IssueAContract(Get15118EVCertificateRequest  Request,
                                                                         CancellationToken             CancellationToken)
        {

            Get15118EVCertificateResponse Failed(String ReasonCode, String? Info)
                => new (
                       Request,
                       ISO15118EVCertificateStatus.Failed,
                       EXIData.Empty,
                       StatusInfo:  new StatusInfo(ReasonCode, Shortened(Info))
                   );

            if (EVContractIssuer is not IEVContractIssuer issuer)
                return Failed("NotEnabled", "This CSMS has no contract certificates!");

            Byte[] exiRequest;

            try
            {
                exiRequest = Convert.FromBase64String(Request.EXIRequest.ToString());
            }
            catch (FormatException)
            {
                return Failed("InvalidEXI", "The exiRequest is not Base64 encoded!");
            }

            try
            {

                var answer = await issuer.Answer(
                                       new EVContractRequest(
                                           Request.NetworkPath.Source,
                                           Request.ISO15118SchemaVersion,
                                           Request.CertificateAction,
                                           exiRequest,
                                           Request.MaximumContractCertificateChains,
                                           [.. Request.PrioritizedEMAIds.Select(emaId => emaId.ToString())]
                                       ),
                                       CancellationToken
                                   );

                return answer.EXIResponse is Byte[] exiResponse
                           ? new Get15118EVCertificateResponse(
                                 Request,
                                 ISO15118EVCertificateStatus.Accepted,
                                 EXIData.Parse(Convert.ToBase64String(exiResponse)),
                                 answer.RemainingContracts
                             )
                           : Failed(answer.ReasonCode ?? "NoContract", answer.AdditionalInfo);

            }
            catch (Exception e)
            {
                DebugX.LogException(e, "A contract certificate for a vehicle");
                return Failed("InternalError", "The contract certificate could not be issued!");
            }

        }

        #endregion

        #region (private) WithItsCertificates(Request, Answer, CancellationToken)

        /// <summary>
        /// Somebody wants to charge with a contract certificate: what counts is the certificate, and then
        /// the contract (C07).
        /// </summary>
        /// <param name="Request">The request.</param>
        /// <param name="Contract">What is known of the contract.</param>
        /// <param name="CancellationToken">A token to cancel this.</param>
        private async Task<AuthorizeResponse> WithItsCertificates(AuthorizeRequest   Request,
                                                                  AuthorizeResponse  Contract,
                                                                  CancellationToken  CancellationToken)
        {

            var hasAChain    = Request.CertificateChain is not null && Request.CertificateChain.IsNotEmpty;
            var hasHashData  = Request.ISO15118CertificateHashData.Any();
            var status       = AuthorizeCertificateStatus.Accepted;

            if (!hasAChain && !hasHashData)
                return With(null, Contract.IdTokenInfo);

            // C07.FR.17: nobody here can check them.
            if (ContractCertificates is not ContractCertificates checks)
                status = AuthorizeCertificateStatus.CertChainError;

            else
            {

                if (hasAChain)
                    status = await checks.Check(Request.IdToken, Request.CertificateChain!, CancellationToken);

                if (hasHashData && status == AuthorizeCertificateStatus.Accepted)
                    status = await checks.Check(Request.ISO15118CertificateHashData, CancellationToken);

            }

            // C07.FR.15 - C07.FR.17
            if (status != AuthorizeCertificateStatus.Accepted)
                return With(
                           status,
                           new IdTokenInfo(
                               status == AuthorizeCertificateStatus.CertificateExpired
                                   ? AuthorizationStatus.Expired
                                   : AuthorizationStatus.Invalid
                           )
                       );

            // C07.FR.13: the certificate is good, but the contract is over.
            return With(
                       Contract.IdTokenInfo.Status == AuthorizationStatus.Blocked ||
                       Contract.IdTokenInfo.Status == AuthorizationStatus.Expired ||
                       Contract.IdTokenInfo.Status == AuthorizationStatus.Invalid ||
                       Contract.IdTokenInfo.Status == AuthorizationStatus.Unknown
                           ? AuthorizeCertificateStatus.ContractCancelled
                           : AuthorizeCertificateStatus.Accepted,
                       Contract.IdTokenInfo
                   );


            AuthorizeResponse With(AuthorizeCertificateStatus?  CertificateStatus,
                                   IdTokenInfo                  IdTokenInfo)

                => new (
                       Request,
                       IdTokenInfo,
                       CertificateStatus,
                       IdTokenInfo.Status == AuthorizationStatus.Accepted
                           ? AllowedEnergyTransfers?.Invoke(Request.NetworkPath.Source, Request.IdToken)   // Q01.FR.01
                           : null,
                       Contract.Tariff,
                       Contract.TransactionLimits
                   );

        }

        #endregion


        #region (private) MakeAPlan(Request)

        /// <summary>
        /// A vehicle has told what it needs (K15, K17 - K20).
        /// </summary>
        private async Task<NotifyEVChargingNeedsResponse> MakeAPlan(NotifyEVChargingNeedsRequest Request)
        {

            var station      = Request.NetworkPath.Source;
            var needs        = Request.ChargingNeeds;

            // Only ISO 15118-20 knows control modes.
            var isEdition20  = needs.ControlMode.HasValue;

            NotifyEVChargingNeedsResponse Answer(NotifyEVChargingNeedsStatus Status, StatusInfo? Info = null)
                => new (Request, Status, Info);

            // K15.FR.04, K18.FR.04, K19.FR.04
            var noProfile    = isEdition20
                                   ? NotifyEVChargingNeedsStatus.NoChargingProfile
                                   : NotifyEVChargingNeedsStatus.Rejected;

            var transaction  = Transactions.Ongoing.
                                   Where (one => one.ChargingStationId == station && one.EVSE?.Id == Request.EVSEId).
                                   MaxBy (one => one.StartedAt);

            #region Q01.FR.04, K18.FR.21, K19.FR.15

            if (transaction?.IdToken is IdToken idToken &&
                AllowedEnergyTransfers?.Invoke(station, idToken) is IEnumerable<EnergyTransferMode> allowed &&
               !allowed.Contains(needs.RequestedEnergyTransferMode))
            {
                return Answer(
                           NotifyEVChargingNeedsStatus.Rejected,
                           new StatusInfo("UnsupportedParam", $"'{needs.RequestedEnergyTransferMode}' is not allowed here!")
                       );
            }

            #endregion

            if (EVChargingPlanner is not IEVChargingPlanner planner)
                return Answer(noProfile);

            if (transaction is null)
                return Answer(noProfile, new StatusInfo("TxNotFound", $"There is no transaction at EVSE {Request.EVSEId}!"));

            foreach (var over in vehicles.Keys.Where(key => !Transactions.TryGet(key.Item1, key.Item2, out var one) || !one.IsOngoing).ToArray())
                vehicles.TryRemove(over, out _);

            var vehicle      = vehicles.GetOrAdd(
                                   (station, transaction.Id),
                                   _ => new AVehicle(ChargingProfile_Id.Parse((UInt64) Interlocked.Increment(ref lastVehicleProfile)))
                               );

            var planning     = new CancellationTokenSource(VehiclesWait);
            EVChargingWish wish;

            lock (vehicle)
            {
                vehicle.Planning?.Cancel();
                vehicle.Planning        = planning;
                vehicle.Renegotiations  = 0;
                vehicle.Wish            = wish = new EVChargingWish(
                                                     station,
                                                     Request.EVSEId,
                                                     transaction,
                                                     needs,
                                                     Request.MaxScheduleTuples,
                                                     IsRenegotiation: vehicle.Offered.Count > 0
                                                 );
            }

            var plan         = Task.Run(() => planner.Plan(wish, planning.Token), planning.Token);

            // K15.FR.05, K18.FR.05, K19.FR.05
            if (await Task.WhenAny(plan, Task.Delay(PlanWithin)) != plan)
            {
                afterTheResponse[Request] = () => Offer(vehicle, wish, plan, planning.Token);
                return Answer(NotifyEVChargingNeedsStatus.Processing);
            }

            if (!plan.IsCompletedSuccessfully || plan.Result.Count == 0)
            {

                if (plan.Exception is not null)
                    DebugX.LogException(plan.Exception, "The charging schedules for a vehicle");

                return Answer(noProfile);

            }

            afterTheResponse[Request] = () => Offer(vehicle, wish, plan, planning.Token);

            return Answer(NotifyEVChargingNeedsStatus.Accepted);

        }

        #endregion

        #region Renegotiate(ChargingStationId, EVSEId)

        /// <summary>
        /// There is more power now, or less: make another plan for a vehicle, and offer it (K16.FR.01).
        /// </summary>
        /// <param name="ChargingStationId">The charging station.</param>
        /// <param name="EVSEId">The EVSE the vehicle is connected to.</param>
        /// <returns>Whether the charging station has taken it.</returns>
        public async Task<Boolean> Renegotiate(NetworkingNode_Id  ChargingStationId,
                                               EVSE_Id            EVSEId)
        {

            var transaction = Transactions.Ongoing.
                                  Where (one => one.ChargingStationId == ChargingStationId && one.EVSE?.Id == EVSEId).
                                  MaxBy (one => one.StartedAt);

            if (EVChargingPlanner is not IEVChargingPlanner planner ||
                transaction is null                                 ||
               !vehicles.TryGetValue((ChargingStationId, transaction.Id), out var vehicle))
            {
                return false;
            }

            var planning = new CancellationTokenSource(VehiclesWait);
            EVChargingWish wish;

            lock (vehicle)
            {

                if (vehicle.Wish is null)
                    return false;

                vehicle.Planning?.Cancel();
                vehicle.Planning        = planning;
                vehicle.Renegotiations  = 0;
                vehicle.Wish            = wish = vehicle.Wish with { IsRenegotiation = true };

            }

            return await Offer(vehicle, wish, Task.Run(() => planner.Plan(wish, planning.Token), planning.Token), planning.Token);

        }

        #endregion

        #region (private) Offer(Vehicle, Wish, Plan, StillWanted)

        /// <summary>
        /// Send the charging schedules for a vehicle (K15.FR.07, K18.FR.07, K19.FR.07).
        /// </summary>
        /// <returns>Whether the charging station has taken them.</returns>
        private async Task<Boolean> Offer(AVehicle                               Vehicle,
                                          EVChargingWish                         Wish,
                                          Task<IReadOnlyList<ChargingSchedule>>  Plan,
                                          CancellationToken                      StillWanted)
        {

            IReadOnlyList<ChargingSchedule> schedules;

            try
            {
                schedules = await Plan.WaitAsync(StillWanted);
            }
            catch (OperationCanceledException)
            {
                return false;
            }

            var maxSchedules  = Wish.Needs.ControlMode == ControlModes.Dynamic ? 1 : 3;

            if (schedules.Count == 0 || StillWanted.IsCancellationRequested)
                return false;

            if (schedules.Count > maxSchedules ||
                schedules.Any(schedule => schedule.ChargingSchedulePeriods.Count() > (Wish.MaxScheduleTuples ?? UInt16.MaxValue)))
            {
                DebugX.Log($"The planner has made {schedules.Count} charging schedule(s) the vehicle at {Wish.ChargingStationId}/{Wish.EVSEId} cannot take!");
                return false;
            }

            lock (Vehicle)
                Vehicle.Offered = schedules;

            var response = await this.SetChargingProfile(
                                     SourceRouting.To(Wish.ChargingStationId),
                                     Wish.EVSEId,
                                     new ChargingProfile(
                                         Vehicle.ProfileId,
                                         0,
                                         ChargingProfilePurpose.TxProfile,
                                         schedules.All(schedule => schedule.StartSchedule.HasValue)
                                             ? ChargingProfileKinds.Absolute
                                             : ChargingProfileKinds.Relative,
                                         schedules,
                                         TransactionId:  Wish.Transaction.Id
                                     )
                                 );

            if (response.Status == ChargingProfileStatus.Accepted)
                return true;

            DebugX.Log($"{Wish.ChargingStationId} does not take the charging schedules for the vehicle at EVSE {Wish.EVSEId}: {response.Status} {response.StatusInfo?.ReasonCode} {response.StatusInfo?.AdditionalInfo}");

            return false;

        }

        #endregion

        #region (private) Judge(Request)

        /// <summary>
        /// A vehicle has made its own charging schedule: it is good when it keeps to the one it was offered
        /// (K15.FR.11, K15.FR.12, K17.FR.11 - K17.FR.13).
        /// </summary>
        private NotifyEVChargingScheduleResponse Judge(NotifyEVChargingScheduleRequest Request)
        {

            var station      = Request.NetworkPath.Source;
            var transaction  = Transactions.Ongoing.
                                   Where (one => one.ChargingStationId == station && one.EVSE?.Id == Request.EVSEId).
                                   MaxBy (one => one.StartedAt);

            // Nothing was offered, so there is nothing it does not keep to.
            if (transaction is null || !vehicles.TryGetValue((station, transaction.Id), out var vehicle))
                return new (Request, GenericStatus.Accepted);

            lock (vehicle)
            {

                if (vehicle.Offered.Count == 0 || vehicle.Wish is not EVChargingWish wish)
                    return new (Request, GenericStatus.Accepted);

                var chosen   = Request.SelectedChargingScheduleId.HasValue
                                   ? vehicle.Offered.Where(schedule => schedule.Id.Value == Request.SelectedChargingScheduleId.Value).ToArray()
                                   : vehicle.Offered;

                var phases   = wish.Needs.RequestedEnergyTransferMode.ToString().StartsWith("DC", StringComparison.Ordinal) ||
                               wish.Needs.RequestedEnergyTransferMode == EnergyTransferMode.AC_SinglePhase
                                   ? (Byte) 1
                                   : wish.Needs.RequestedEnergyTransferMode == EnergyTransferMode.AC_TwoPhases
                                         ? (Byte) 2
                                         : (Byte) 3;

                var whyNot   = $"There is no charging schedule {Request.SelectedChargingScheduleId}!";

                if (chosen.Any(schedule => EVChargingSchedules.IsWithin(Request.ChargingSchedule, schedule, Request.TimeBase, phases, out whyNot)))
                {
                    vehicle.Renegotiations = 0;
                    return new (Request, GenericStatus.Accepted);
                }

                // K15.FR.13, K17.FR.13: another offer, and with it a new negotiation - but not for ever.
                if (EVChargingPlanner is IEVChargingPlanner planner && vehicle.Renegotiations++ < MaxRenegotiations)
                {

                    vehicle.Planning?.Cancel();

                    var planning      = new CancellationTokenSource(VehiclesWait);
                    vehicle.Planning  = planning;
                    vehicle.Wish      = wish with { IsRenegotiation = true };

                    var newWish       = vehicle.Wish;

                    afterTheResponse[Request] = () => Offer(vehicle, newWish, Task.Run(() => planner.Plan(newWish, planning.Token), planning.Token), planning.Token);

                }

                return new (Request, GenericStatus.Rejected, new StatusInfo("OutOfLimits", Shortened(whyNot)));

            }

        }

        #endregion


        #region (private static) Shortened(Text)

        /// <summary>
        /// There is room for 1024 characters.
        /// </summary>
        private static String? Shortened(String? Text)

            => Text?.Length > 1024
                   ? Text[..1024]
                   : Text;

        #endregion

    }

}
