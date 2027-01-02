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

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

using cloud.charging.open.protocols.ISO15118_20.CommonMessages.Generated;
using cloud.charging.open.protocols.ISO15118.EXI.Dispatch;
using cloud.charging.open.protocols.ISO15118.Framing;
using cloud.charging.open.protocols.ISO15118.Session;
using cloud.charging.open.protocols.ISO15118.StateMachines;
using cloud.charging.open.protocols.ISO15118.StateMachines.Iso20;

using cloud.charging.open.protocols.OCPPv2_1.CS;

using Object = System.Object;
using AC20 = cloud.charging.open.protocols.ISO15118_20.AC;
using DC20 = cloud.charging.open.protocols.ISO15118_20.DC;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.Vehicles
{

    /// <summary>
    /// A session with a vehicle by ISO 15118-20.
    /// </summary>
    internal sealed class ISO15118_20Session : AVehicleSession
    {

        #region (interface) ISECC

        /// <summary>
        /// The state machines of WWCP_ISO15118 for alternating and for direct current. What they cannot know,
        /// they ask for.
        /// </summary>
        private interface ISECC
        {

            /// <summary>
            /// Whether the vehicle may charge.
            /// </summary>
            Func<AuthorizationReq, AuthorizationRes>?  IsAuthorized             { get; set; }

            /// <summary>
            /// The energy services the vehicle may use.
            /// </summary>
            Func<IReadOnlyList<UInt16>, IReadOnlyList<UInt16>>?  Services       { get; set; }

            Boolean                                    ExpectsAuthorization     { get; }
            Boolean                                    ExpectsScheduleExchange  { get; }

            /// <summary>
            /// The header of a response.
            /// </summary>
            MessageHeaderType Header();

            Int32 Encode(MessageSet Set, Object Message, Byte[] Buffer);

        }

        private sealed class SECCForAC(TimeProvider Clock) : Secc20Ac(TimeSpan.MaxValue, Clock), ISECC
        {

            public Func<AuthorizationReq, AuthorizationRes>?            IsAuthorized    { get; set; }
            public Func<IReadOnlyList<UInt16>, IReadOnlyList<UInt16>>?  Services        { get; set; }

            public Boolean ExpectsAuthorization
                => Phase == Phase20.Authorization;

            public Boolean ExpectsScheduleExchange
                => Phase == Phase20.ScheduleExchange;

            protected override IReadOnlyList<UInt16> EnergyServiceIds
                => Services?.Invoke(base.EnergyServiceIds) ?? base.EnergyServiceIds;

            protected override AuthorizationRes Auth(AuthorizationReq Request)
            {
                base.Auth(Request);
                return IsAuthorized!(Request);
            }

            public MessageHeaderType Header()
                => SessionCtx.ToCommonHeader();

            public Int32 Encode(MessageSet Set, Object Message, Byte[] Buffer)
                => EncodeAny(Set, Message, Buffer);

        }

        private sealed class SECCForDC(TimeProvider Clock) : Secc20Dc(TimeSpan.MaxValue, Clock), ISECC
        {

            public Func<AuthorizationReq, AuthorizationRes>?            IsAuthorized    { get; set; }
            public Func<IReadOnlyList<UInt16>, IReadOnlyList<UInt16>>?  Services        { get; set; }

            public Boolean ExpectsAuthorization
                => Phase == Phase20.Authorization;

            public Boolean ExpectsScheduleExchange
                => Phase == Phase20.ScheduleExchange;

            protected override IReadOnlyList<UInt16> EnergyServiceIds
                => Services?.Invoke(base.EnergyServiceIds) ?? base.EnergyServiceIds;

            protected override AuthorizationRes Auth(AuthorizationReq Request)
            {
                base.Auth(Request);
                return IsAuthorized!(Request);
            }

            public MessageHeaderType Header()
                => SessionCtx.ToCommonHeader();

            public Int32 Encode(MessageSet Set, Object Message, Byte[] Buffer)
                => EncodeAny(Set, Message, Buffer);

        }

        #endregion

        #region Data

        /// <summary>
        /// What the state machine of WWCP_ISO15118 says a DC charger has.
        /// </summary>
        private const Decimal                                       DCVoltage        = 400;

        private static readonly ISO15118SchemaVersion               schemaVersion    = ISO15118SchemaVersion.Parse("urn:iso:std:iso:15118:-20:CommonMessages");

        private readonly Secc20Base                                 secc;
        private readonly ISECC                                      its;

        private Task<ContractAnswer>?                               authorization;
        private Task<NewContract?>?                                 installation;

        /// <summary>
        /// What the vehicle has said about its battery.
        /// </summary>
        private Object?                                             parameters;
        private Task<IReadOnlyList<VehicleOffer>>?                  offers;
        private IReadOnlyDictionary<UInt32, ChargingSchedule_Id>    offered          = new Dictionary<UInt32, ChargingSchedule_Id>();
        private Boolean                                             isCharging;

        /// <summary>
        /// The vehicle may use other ways of energy transfer than before (Q01.FR.07).
        /// </summary>
        private Boolean                                             otherServices;

        /// <summary>
        /// The station has refused something, and the vehicle must not go on.
        /// </summary>
        private String?                                             refusal;

        /// <summary>
        /// Why the vehicle may not charge. It can try something else, and most of them just leave.
        /// </summary>
        private String?                                             notAuthorized;

        #endregion

        #region Constructor(s)

        public ISO15118_20Session(VehicleSessions        Sessions,
                                  EVSE_Id                EVSEId,
                                  Stream                 Stream,
                                  PowerMode              Mode,
                                  String                 Protocol,
                                  IReadOnlyList<String>  ProtocolsSupported,
                                  ResumableSession?      Before)

            : base(Sessions, EVSEId, Stream, Protocol, ProtocolsSupported)

        {

            // The session looks at the time itself: a vehicle also comes back late when it had to wait for an answer.
            this.secc  = Mode == PowerMode.Dc
                             ? new SECCForDC(Sessions.Clock) { ChargeLoopSequenceTimeout = TimeSpan.MaxValue }
                             : new SECCForAC(Sessions.Clock) { ChargeLoopSequenceTimeout = TimeSpan.MaxValue };

            this.its   = (ISECC) secc;

            its.IsAuthorized               = IsAuthorized;
            its.Services                   = services => ISO15118_20Conversions.ServicesFor(
                                                             services,
                                                             Station.VehicleAt(EVSEId)?.AllowedEnergyTransfers,
                                                             Station.PhasesAt(EVSEId)
                                                         );

            secc.OfferPlugAndCharge        = Station.Settings.PnCEnabled == true;
            secc.PreferDynamicControlMode  = Sessions.PrefersDynamicMode;
            secc.VehicleLeafCertificate    = SessionBinding20.PeerLeafOf(Stream);
            secc.OfferResume(Before);

            Station.OnServiceRenegotiationWanted += OtherServices;

        }

        #endregion


        #region (private) OtherServices(Vehicle) / DisposeAsync()

        private Task OtherServices(ConnectedVehicle Vehicle)
        {

            if (Vehicle.EVSEId == EVSEId)
                otherServices = true;

            return Task.CompletedTask;

        }

        public override ValueTask DisposeAsync()
        {
            Station.OnServiceRenegotiationWanted -= OtherServices;
            return base.DisposeAsync();
        }

        #endregion

        #region Run(CancellationToken)

        public override async Task<VehicleSessionResult> Run(CancellationToken CancellationToken)
        {

            while (!secc.IsDone)
            {

                Byte[] frame;

                try
                {
                    (frame, _)  = await Read(
                                            isCharging
                                                ? Sessions.ChargeLoopTimeout
                                                : Sessions.SequenceTimeout,
                                            CancellationToken
                                        );
                }
                catch (Exception) when (notAuthorized is not null && !CancellationToken.IsCancellationRequested)
                {
                    break;
                }

                if (!V2GTPDispatcher.TryDecode(frame, out var set, out var request, out var error) || request is null)
                    throw new SessionAborted($"The vehicle has sent something that is not ISO 15118-20: {error}");

                var (answerSet, response) = await Answer(set, request, frame[8..]);

                var length = its.Encode(answerSet, response, buffer);

                await V2GTPStream.WriteFrameAsync(Stream, answerSet, buffer.AsMemory(0, length), CancellationToken);

                if (refusal is not null)
                    return Result(VehicleSessionEnds.Refused, refusal);

            }

            if (notAuthorized is not null)
                return Result(VehicleSessionEnds.Refused, notAuthorized);

            if (secc.SequenceErrorAt is not null)
                return Result(VehicleSessionEnds.Broken,  $"{secc.SequenceErrorAt} came at the wrong time!");

            if (secc.UnknownSessionAt is not null)
                return Result(VehicleSessionEnds.Broken,  $"{secc.UnknownSessionAt} was for another session!");

            Paused = secc.PausedSession;

            return Result(
                       secc.Paused
                           ? VehicleSessionEnds.Paused
                           : VehicleSessionEnds.Stopped,
                       secc.EvTerminationExplanation ?? secc.EvTerminationCode
                   );

        }

        #endregion

        #region (private) Answer(Set, Request, EXI)

        private async Task<(MessageSet Set, Object Response)> Answer(MessageSet  Set,
                                                                     Object      Request,
                                                                     Byte[]      EXI)
        {

            // Whatever this is about, it is not this session.
            if (Request is V2GRequestType { Header: var header } and not SessionSetupReq &&
               !header.SessionID.AsSpan().SequenceEqual(secc.SessionId))
            {
                return secc.Handle(Set, Request);
            }

            switch (Request)
            {

                case SessionSetupReq setup:

                    var isSetUp = secc.Handle(Set, Request);
                    Connected(setup.EVCCID);

                    return With<SessionSetupRes>(isSetUp, response => response with { EVSEID = Station.Settings.EvseId ?? "ZZ00000" });   // "Not available"


                case CertificateInstallationReq installation when its.ExpectsAuthorization:
                    return (Set, await NewContract(installation, EXI));


                case AuthorizationReq:
                    return await Authorize(Set, Request);


                case ServiceDetailReq:
                    return With<ServiceDetailRes>(secc.Handle(Set, Request), response => response with {
                               ServiceParameterList = new ServiceParameterListType(
                                                          [.. response.ServiceParameterList.ParameterSet.Select(set => set with {
                                                                  Parameter = [.. set.Parameter.Select(WhatThereIs)]
                                                              })]
                                                      )
                           });


                case AC20.Generated.AC_ChargeParameterDiscoveryReq:

                    parameters = Request;

                    return With<AC20.Generated.AC_ChargeParameterDiscoveryRes>(secc.Handle(Set, Request), response => response with {
                               AC_CPDResEnergyTransferMode = response.AC_CPDResEnergyTransferMode with {
                                                                 EVSEMaximumChargePower = AC20.RationalNumber.Of(ISO15118_2Conversions.AtMost(Station.PowerAt(EVSEId).Value))
                                                             }
                           });


                case DC20.Generated.DC_ChargeParameterDiscoveryReq:

                    parameters = Request;

                    return With<DC20.Generated.DC_ChargeParameterDiscoveryRes>(secc.Handle(Set, Request), response => response with {
                               DC_CPDResEnergyTransferMode = response.DC_CPDResEnergyTransferMode with {
                                                                 EVSEMaximumChargePower = DC20.RationalNumber.Of(ISO15118_2Conversions.AtMost(Station.PowerAt(EVSEId).Value))
                                                             }
                           });


                case ScheduleExchangeReq exchange when its.ExpectsScheduleExchange:
                    return await Offer(Set, exchange);


                case PowerDeliveryReq delivery:
                    return await Deliver(Set, delivery);


                case AC20.Generated.AC_ChargeLoopReq:
                    return With<AC20.Generated.AC_ChargeLoopRes>(secc.Handle(Set, Request), Controlled);


                case DC20.Generated.DC_ChargeLoopReq:

                    ((Secc20Dc) secc).CurrentLimit_A = Station.AllowedPowerAt(EVSEId) is Watt limit
                                                           ? (Double) (limit.Value / DCVoltage)
                                                           : null;

                    return With<DC20.Generated.DC_ChargeLoopRes>(secc.Handle(Set, Request), Controlled);


                case SessionStopReq stop:

                    var stopped = secc.Handle(Set, Request);

                    isCharging  = false;
                    HasPower(false);

                    // It begins anew with what it may use, but it is the same transaction.
                    if (stop.ChargingSession == ChargingSession.ServiceRenegotiation)
                        otherServices = false;

                    else if (!secc.Paused)
                        Then(() => Station.SessionEnded(EVSEId));

                    return stopped;


                default:
                    return secc.Handle(Set, Request);

            }

        }

        #endregion


        #region (private) Authorize(Set, Request) / IsAuthorized(Request)

        private async Task<(MessageSet Set, Object Response)> Authorize(MessageSet  Set,
                                                                        Object      Request)
        {

            var response = secc.Handle(Set, Request);

            // The state machine asks once more when the answer has come in the meantime.
            if (authorization is not null &&
                response.Response is AuthorizationRes { EVSEProcessing: not Processing.Finished } &&
                await IsReady(authorization, Sessions.AnswerWithin))
            {
                response = secc.Handle(Set, Request);
            }

            // The vehicle may try it with another contract, or somebody with a card.
            if (response.Response is AuthorizationRes { EVSEProcessing: Processing.Finished } answer)
            {

                authorization  = null;
                notAuthorized  = answer.ResponseCode.ToString().StartsWith("OK", StringComparison.Ordinal)
                                     ? null
                                     : $"The vehicle may not charge: {answer.ResponseCode}";

            }

            return response;

        }

        private AuthorizationRes IsAuthorized(AuthorizationReq Request)
        {

            var contract = Request.PnC_AReqAuthorizationMode;

            if (authorization is null)
            {

                if (contract is not null)
                {

                    if (Station.Settings.PnCEnabled != true)
                        return Finished(ResponseCode.WARNING_AuthorizationSelectionInvalid);

                    // Whoever has no key for the certificate has seen it somewhere.
                    if (secc.PnCAuth is not { ChallengeOk: true })
                        return Finished(ResponseCode.WARNING_ChallengeInvalid);

                    if (secc.PnCAuth is not { DigestOk: true, SignatureOk: true })
                        return Finished(ResponseCode.FAILED_SignatureError);

                }

                authorization = contract is not null
                                    ? Contract(contract.ContractCertificateChain.Certificate,
                                               contract.ContractCertificateChain.SubCertificates.Certificate,
                                               null)
                                    : Somebody();

            }

            if (!authorization.IsCompleted)
                return new AuthorizationRes(
                           its.Header(),
                           ResponseCode.OK,
                           contract is not null
                               ? Processing.Ongoing
                               : Processing.Ongoing_WaitingForCustomerInteraction
                       );

            var answer = authorization.GetAwaiter().GetResult();

            return Finished(
                       answer.IsAccepted
                           ? ResponseCode.OK
                           : CodeOf(answer)
                   );

            AuthorizationRes Finished(ResponseCode Code)
                => new (its.Header(), Code, Processing.Finished);

        }


        private static ResponseCode CodeOf(ContractAnswer Answer)
        {

            if (Answer.CertificateStatus == AuthorizeCertificateStatus.CertificateExpired)      return ResponseCode.WARNING_CertificateExpired;
            if (Answer.CertificateStatus == AuthorizeCertificateStatus.CertificateRevoked)      return ResponseCode.WARNING_CertificateRevoked;
            if (Answer.CertificateStatus == AuthorizeCertificateStatus.NoCertificateAvailable)  return ResponseCode.WARNING_NoCertificateAvailable;
            if (Answer.CertificateStatus == AuthorizeCertificateStatus.CertChainError ||
                Answer.CertificateStatus == AuthorizeCertificateStatus.SignatureError)          return ResponseCode.WARNING_CertificateValidationError;

            return ResponseCode.WARNING_GeneralPnCAuthorizationError;

        }

        #endregion

        #region (private) NewContract(Request, EXI)

        /// <summary>
        /// A contract certificate for the vehicle (M01). It gets one after the other, and hears how many there still are.
        /// </summary>
        private async Task<CertificateInstallationRes> NewContract(CertificateInstallationReq  Request,
                                                                   Byte[]                      EXI)
        {

            installation ??= Station.AskForAContract(
                                 schemaVersion,
                                 CertificateAction.Install,
                                 EXI,
                                 Request.MaximumContractCertificateChains,
                                 Request.PrioritizedEMAIDs?.EMAID.Select(text => EMA_Id.TryParse(text)).OfType<EMA_Id>(),
                                 WhileItLasts
                             );

            if (!await IsReady(installation, Sessions.ContractWithin))
                return Nothing(ResponseCode.OK, Processing.Ongoing);

            var answer    = await installation;
            installation  = null;

            try
            {

                // The element that was signed, and its signature in the header, stay what they are: only the session is this one.
                if (answer is not null &&
                    CommonMessagesCodec.DecodeAny(answer.EXIResponse, out _) is CertificateInstallationRes response)
                {
                    return response with {
                               Header                              = its.Header() with { Signature = response.Header.Signature },
                               RemainingContractCertificateChains  = (Byte) Math.Min(answer.RemainingContracts ?? response.RemainingContractCertificateChains, 255)   // M01.FR.05
                           };
                }

            }
            catch (Exception e)
            {
                DebugX.LogException(e, "The contract certificate for a vehicle");
            }

            return Nothing(ResponseCode.WARNING_NoCertificateAvailable, Processing.Finished);

            CertificateInstallationRes Nothing(ResponseCode Code, Processing Processing)
                => new (
                       its.Header(),
                       Code,
                       Processing,
                       new CertificateChainType([], null),
                       new SignedInstallationDataType(
                           "none",
                           new ContractCertificateChainType([], new SubCertificatesType([[]])),
                           EcdhCurve.SECP521,
                           [],
                           [],
                           null,
                           null
                       ),
                       0
                   );

        }

        #endregion

        #region (private) Offer(Set, Request)

        /// <summary>
        /// What the vehicle can choose from (K18), or that it is told what to do (K19). While the CSMS thinks about
        /// it, the vehicle asks again.
        /// </summary>
        private async Task<(MessageSet Set, Object Response)> Offer(MessageSet           Set,
                                                                    ScheduleExchangeReq  Request)
        {

            var isDynamic = Request.Dynamic_SEReqControlMode is not null;

            offers ??= Station.AskFor(
                           EVSEId,
                           ISO15118_20Conversions.NeedsOf(
                               Request,
                               parameters,
                               secc.SelectedEnergyServiceId,
                               secc.SupportedServiceIdsRequestedByEv,
                               Station.PhasesAt(EVSEId),
                               Sessions.Pricing,
                               Now
                           ),
                           Request.MaximumSupportingPoints,
                           WhileItLasts
                       );

            if (!await IsReady(offers, Sessions.AnswerWithin))
                return (Set, Response(ResponseCode.OK, Processing.Ongoing, []));

            var chosen  = await offers;
            offers      = null;

            // K18.FR.22, K19.FR.16: the CSMS does not want this.
            if (chosen.Count == 0)
            {
                refusal = "The CSMS has rejected what the vehicle needs!";
                return (Set, Response(ResponseCode.FAILED, Processing.Finished, []));
            }

            // The state machine has to know that this step is done; what it would have offered itself does not matter.
            var step = secc.Handle(Set, Request);

            return step.Response is ScheduleExchangeRes { ResponseCode: < ResponseCode.FAILED }
                       ? (Set, Response(ResponseCode.OK, Processing.Finished, chosen))
                       : step;


            ScheduleExchangeRes Response(ResponseCode                 Code,
                                         Processing                   Processing,
                                         IReadOnlyList<VehicleOffer>  Offers)
            {

                if (isDynamic)
                {

                    var plan = Offers.FirstOrDefault()?.FromTheCSMS;

                    offered  = Offers.Take(1).ToDictionary(_ => 1U, offer => offer.Id);

                    return new (its.Header(), Code, Processing, null,
                                new Dynamic_SEResControlModeType(
                                    Request.Dynamic_SEReqControlMode!.DepartureTime,
                                    null,
                                    null,
                                    ISO15118_20Conversions.PricesOf     (plan?.AbsolutePriceSchedule, Sessions.Pricing),
                                    ISO15118_20Conversions.PriceLevelsOf(plan?.PriceLevelSchedule,    Sessions.Pricing)
                                ),
                                null);

                }

                // A list has at least one schedule: before there is one it says that there is no power.
                if (Offers.Count == 0)
                    return new (its.Header(), Code, Processing, null, null, new Scheduled_SEResControlModeType([
                                    new ScheduleTupleType(
                                        1,
                                        new ChargingScheduleType(
                                            new PowerScheduleType(
                                                (UInt64) Now.ToUnixTimeMilliseconds(),
                                                null,
                                                null,
                                                new PowerScheduleEntryListType([ new PowerScheduleEntryType(1, new RationalNumberType(0, 0), null, null) ])
                                            ),
                                            null,
                                            null
                                        ),
                                        null
                                    )
                                ]));

                (var list, offered) = ISO15118_20Conversions.SchedulesOf(Offers, Now, Station.PowerAt(EVSEId), Sessions.Pricing);

                return new (its.Header(), Code, Processing, null, null, list);

            }

        }

        #endregion

        #region (private) Deliver(Set, Request)

        private async Task<(MessageSet Set, Object Response)> Deliver(MessageSet        Set,
                                                                      PowerDeliveryReq  Request)
        {

            var step = secc.Handle(Set, Request);

            if (step.Response is not PowerDeliveryRes { ResponseCode: < ResponseCode.FAILED } response)
                return step;

            if (Request.ChargeProgress == ChargeProgress.Stop)
            {
                isCharging = false;
                HasPower(false);
            }

            // It may ask more than once until it is ready itself.
            if (Request.ChargeProgress != ChargeProgress.Start || Request.EVProcessing != Processing.Finished || isCharging)
                return step;


            var profile    = Request.EVPowerProfile;
            var selection  = profile?.Scheduled_EVPPTControlMode;
            var tupleId    = selection?.SelectedScheduleTupleID ?? offered.Keys.FirstOrDefault();

            // After a pause there is nothing new to choose from.
            if (offered.Count > 0)
            {

                if (!offered.TryGetValue(tupleId, out var id))
                    return Refused(ResponseCode.FAILED_ScheduleSelectionInvalid, $"There is no charging schedule {tupleId}!");

                var schedule  = selection is not null
                                    ? ISO15118_20Conversions.ScheduleOf(profile!, id)
                                    : null;

                var whyNot    = await Choose(
                                          id,
                                          schedule,
                                          schedule?.StartSchedule ?? Now,
                                          selection?.PowerToleranceAcceptance is PowerToleranceAcceptance acceptance
                                              ? acceptance == PowerToleranceAcceptance.PowerToleranceConfirmed
                                              : null
                                      );

                if (whyNot is not null)
                    return Refused(ResponseCode.FAILED_EVPowerProfileInvalid, whyNot);

            }

            isCharging = true;
            HasPower(true);

            return step;


            (MessageSet, Object) Refused(ResponseCode Code, String Reason)
            {
                refusal = Reason;
                return (Set, response with { ResponseCode = Code });
            }

        }

        #endregion

        #region (private) Controlled(Response)

        /// <summary>
        /// What a vehicle hears while it charges: that it is over, that there is something else for it, and in
        /// the dynamic control mode how much there is (K19).
        /// </summary>
        private AC20.Generated.AC_ChargeLoopRes Controlled(AC20.Generated.AC_ChargeLoopRes Response)

            => Response with {

                   EVSEStatus        = !Station.MayCharge(EVSEId)
                                           ? new AC20.Generated.EVSEStatusType(0, AC20.Generated.EvseNotification.Terminate)
                                           : otherServices || ShallRenegotiate
                                                 ? new AC20.Generated.EVSEStatusType(0, AC20.Generated.EvseNotification.ServiceRenegotiation)
                                                 : Response.EVSEStatus,

                   CLResControlMode  = Response.CLResControlMode is AC20.Generated.Dynamic_AC_CLResControlModeType dynamic
                                           ? dynamic with {
                                                 EVSETargetActivePower = AC20.RationalNumber.Of(PowerNow)
                                             }
                                           : Response.CLResControlMode

               };

        /// <inheritdoc cref="Controlled(AC20.Generated.AC_ChargeLoopRes)"/>
        private DC20.Generated.DC_ChargeLoopRes Controlled(DC20.Generated.DC_ChargeLoopRes Response)

            => Response with {

                   EVSEStatus        = !Station.MayCharge(EVSEId)
                                           ? new DC20.Generated.EVSEStatusType(0, DC20.Generated.EvseNotification.Terminate)
                                           : otherServices || ShallRenegotiate
                                                 ? new DC20.Generated.EVSEStatusType(0, DC20.Generated.EvseNotification.ServiceRenegotiation)
                                                 : Response.EVSEStatus,

                   CLResControlMode  = Response.CLResControlMode is DC20.Generated.Dynamic_DC_CLResControlModeType dynamic
                                           ? dynamic with {
                                                 EVSEMaximumChargePower = DC20.RationalNumber.Of(PowerNow)
                                             }
                                           : Response.CLResControlMode

               };

        private Decimal PowerNow

            => Station.MayCharge(EVSEId)
                   ? ISO15118_2Conversions.AtMost((Station.AllowedPowerAt(EVSEId) ?? Station.PowerAt(EVSEId)).Value)
                   : 0;

        #endregion

        #region (private) WhatThereIs(Parameter)

        /// <summary>
        /// The state machine says that there is one phase, and no prices.
        /// </summary>
        private ParameterType WhatThereIs(ParameterType Parameter)

            => Parameter.Name switch {

                   "Connector" when secc is Secc20Ac  => Parameter with { IntValue = Station.PhasesAt(EVSEId) == 1 ? 1 : 2 },

                   "Pricing"                          => Parameter with { IntValue = Sessions.Pricing switch {
                                                                                         PricingTypes.AbsolutePricing  => 1,
                                                                                         PricingTypes.PriceLevels      => 2,
                                                                                         _                             => 0
                                                                                     } },
                   _                                  => Parameter

               };

        #endregion

        #region (private) With(Message, Change)

        /// <summary>
        /// A refusal in another set of messages stays what it is.
        /// </summary>
        private static (MessageSet Set, Object Response) With<TResponse>((MessageSet Set, Object Response)  Message,
                                                                         Func<TResponse, TResponse>         Change)

            => Message.Response is TResponse response
                   ? (Message.Set, Change(response)!)
                   : Message;

        #endregion

    }

}
