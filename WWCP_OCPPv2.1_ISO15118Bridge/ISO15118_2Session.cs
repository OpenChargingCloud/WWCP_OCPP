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

using System.Security.Cryptography.X509Certificates;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

using cloud.charging.open.protocols.ISO15118_2;
using cloud.charging.open.protocols.ISO15118_2.Generated;
using cloud.charging.open.protocols.ISO15118.EXI.Dispatch;
using cloud.charging.open.protocols.ISO15118.Framing;
using cloud.charging.open.protocols.ISO15118.Session;
using cloud.charging.open.protocols.ISO15118.StateMachines;
using cloud.charging.open.protocols.ISO15118.StateMachines.Iso2;

using cloud.charging.open.protocols.OCPPv2_1.CS;

using Iso2 = cloud.charging.open.protocols.ISO15118_2.Generated;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.Vehicles
{

    /// <summary>
    /// A session with a vehicle by ISO 15118-2.
    /// </summary>
    internal sealed class ISO15118_2Session : AVehicleSession
    {

        #region (class) SECC

        /// <summary>
        /// The state machine of WWCP_ISO15118. What it cannot know, it asks for.
        /// </summary>
        private sealed class SECC(PowerMode     Mode,
                                  TimeProvider  Clock) : Secc2(Mode,
                                                               TimeSpan.MaxValue,   // The session looks at the time itself: a vehicle also comes back late when it had to wait for an answer.
                                                               Clock)
        {

            /// <summary>
            /// Whether the vehicle may charge.
            /// </summary>
            public Func<AuthorizationResType>?  IsAuthorized         { get; set; }

            /// <summary>
            /// What it can choose from.
            /// </summary>
            public SAScheduleListType?          Schedules            { get; set; }

            /// <summary>
            /// Whether it has asked for a contract certificate, at the right time.
            /// </summary>
            public Boolean                      WantsAContract       { get; set; }


            protected override BodyBaseType Authorize(AuthorizationReqType Request)
            {
                base.Authorize(Request);
                return IsAuthorized!();
            }

            protected override SAScheduleListType OfferedSchedules()
                => Schedules ?? base.OfferedSchedules();

            protected override (CertificateInstallationResType Response, SignatureType Signature)

                IssueContract(CertificateInstallationReqType Request, X509Certificate2? Receiver)
            {
                WantsAContract = true;
                return (NoNewContract(ResponseCode.FAILED_NoCertificateAvailable), null!);
            }

            protected override (CertificateUpdateResType Response, SignatureType Signature)

                RenewContract(CertificateUpdateReqType Request, X509Certificate2? Receiver)
            {
                WantsAContract = true;
                return (NoUpdatedContract(ResponseCode.FAILED_NoCertificateAvailable), null!);
            }

        }

        #endregion

        #region Data

        private static readonly ISO15118SchemaVersion             schemaVersion    = ISO15118SchemaVersion.Parse(VehicleSessions.ISO15118_2);

        private readonly PowerMode                                mode;
        private readonly SECC                                     secc;

        private Boolean                                           hasAContract;
        private PaymentDetailsReqType?                            contract;
        private Task<ContractAnswer>?                             authorization;

        /// <summary>
        /// It is its turn to say what it needs.
        /// </summary>
        private Boolean                                           mayNegotiate;
        private Task<IReadOnlyList<VehicleOffer>>?                offers;
        private IReadOnlyDictionary<Byte, ChargingSchedule_Id>    offered          = new Dictionary<Byte, ChargingSchedule_Id>();
        private DateTimeOffset                                    offeredAt;

        /// <summary>
        /// The station has refused something, and the vehicle must not go on.
        /// </summary>
        private String?                                           refusal;

        #endregion

        #region Constructor(s)

        public ISO15118_2Session(VehicleSessions        Sessions,
                                 EVSE_Id                EVSEId,
                                 Stream                 Stream,
                                 PowerMode              Mode,
                                 String                 Protocol,
                                 IReadOnlyList<String>  ProtocolsSupported,
                                 ResumableSession?      Before)

            : base(Sessions, EVSEId, Stream, Protocol, ProtocolsSupported)

        {

            this.mode  = Mode;
            this.secc  = new SECC(Mode, Sessions.Clock) {
                             OfferCertificateService  = Station.Settings.ContractCertificateInstallationEnabled == true,
                             IsAuthorized             = IsAuthorized
                         };

            // The CSMS may have changed its mind during the pause: the offer of before does not count any more.
            secc.OfferResume(Before is null ? null : Before with { Iso2Terms = null });

        }

        #endregion


        #region Run(CancellationToken)

        public override async Task<VehicleSessionResult> Run(CancellationToken CancellationToken)
        {

            while (!secc.IsDone)
            {

                var (frame, _) = await Read(Sessions.SequenceTimeout, CancellationToken);

                if (!V2GTPDispatcher.TryDecode(frame, out _, out var message, out var error) ||
                    message is not V2G_Message request)
                {
                    throw new SessionAborted($"The vehicle has sent something else than ISO 15118-2: {error ?? message?.GetType().Name}");
                }

                var response = await Answer(request, frame[8..]);

                if (!response.TryEncode(buffer, out var length))
                    throw new InvalidOperationException($"{response.Body.BodyElement?.GetType().Name} can not be encoded!");

                await V2GTPStream.WriteFrameAsync(Stream, MessageSet.Iso15118_2, buffer.AsMemory(0, length), CancellationToken);

                if (refusal is not null)
                    return Result(VehicleSessionEnds.Refused, refusal);

            }

            if (secc.SequenceErrorAt is not null)
                return Result(VehicleSessionEnds.Broken, $"{secc.SequenceErrorAt} came at the wrong time!");

            Paused = secc.PausedSession;

            return Result(
                       secc.Paused
                           ? VehicleSessionEnds.Paused
                           : VehicleSessionEnds.Stopped
                   );

        }

        #endregion

        #region (private) Answer(Request, EXI)

        private async Task<V2G_Message> Answer(V2G_Message  Request,
                                               Byte[]       EXI)
        {

            var body = Request.Body.BodyElement;

            // Whatever this is about, it is not this session.
            if (body is not SessionSetupReqType && !Request.Header.SessionID.AsSpan().SequenceEqual(secc.SessionId))
                return secc.Handle(Request);

            switch (body)
            {

                case SessionSetupReqType setup:

                    var isSetUp = secc.Handle(Request);
                    Connected(Convert.ToHexString(setup.EVCCID));

                    return With<SessionSetupResType>(isSetUp, response => response with { EVSEID = ISOEVSEId });


                case ServiceDiscoveryReqType:

                    return With<ServiceDiscoveryResType>(secc.Handle(Request), response => response with {
                               PaymentOptionList  = Station.Settings.PnCEnabled == true
                                                        ? response.PaymentOptionList
                                                        : new PaymentOptionListType([ PaymentOption.ExternalPayment ]),
                               ChargeService      = response.ChargeService with {
                                                        SupportedEnergyTransferMode = new SupportedEnergyTransferModeType(EnergyTransferModes)
                                                    }
                           });


                case PaymentServiceSelectionReqType selection:

                    hasAContract = selection.SelectedPaymentOption == PaymentOption.Contract;

                    return hasAContract && Station.Settings.PnCEnabled != true
                               ? Reply(new PaymentServiceSelectionResType(ResponseCode.FAILED_PaymentSelectionInvalid))
                               : secc.Handle(Request);


                case CertificateInstallationReqType or CertificateUpdateReqType:
                    return await NewContract(Request, EXI);


                case PaymentDetailsReqType details:
                    contract = details;
                    return secc.Handle(Request);


                case AuthorizationReqType:

                    var authorized = secc.Handle(Request);

                    // The state machine asks once more when the answer has come in the meantime.
                    if (authorization is not null &&
                        authorized.Body.BodyElement is AuthorizationResType { EVSEProcessing: not EVSEProcessing.Finished } &&
                        await IsReady(authorization, Sessions.AnswerWithin))
                    {
                        authorized = secc.Handle(Request);
                    }

                    if (authorized.Body.BodyElement is AuthorizationResType { EVSEProcessing: EVSEProcessing.Finished } answer)
                    {

                        mayNegotiate = answer.ResponseCode < ResponseCode.FAILED;

                        if (!mayNegotiate)
                            refusal  = $"The vehicle may not charge: {answer.ResponseCode}";

                    }

                    return authorized;


                case ChargeParameterDiscoveryReqType discovery when mayNegotiate:
                    return await Offer(Request, discovery);


                case PowerDeliveryReqType delivery:
                    return await Deliver(Request, delivery);


                case ChargingStatusReqType:

                    if (!Station.MayCharge(EVSEId))
                        secc.StopCharging();

                    return With<ChargingStatusResType>(secc.Handle(Request), response => response with {
                               EVSEID          = ISOEVSEId,
                               EVSEMaxCurrent  = Station.AllowedPowerAt(EVSEId) is Watt allowed
                                                     ? CurrentOf(allowed)
                                                     : null,
                               AC_EVSEStatus   = response.AC_EVSEStatus with { EVSENotification = NotificationOf(response.AC_EVSEStatus.EVSENotification) }
                           });


                case CurrentDemandReqType:

                    if (!Station.MayCharge(EVSEId))
                        secc.StopCharging();

                    secc.DcRunningMaxAmps = Station.AllowedPowerAt(EVSEId) is Watt limit
                                                ? (Double) (limit.Value / DCVoltage)
                                                : null;

                    return With<CurrentDemandResType>(secc.Handle(Request), response => response with {
                               EVSEID         = ISOEVSEId,
                               DC_EVSEStatus  = response.DC_EVSEStatus with { EVSENotification = NotificationOf(response.DC_EVSEStatus.EVSENotification) }
                           });


                case SessionStopReqType:

                    var stopped = secc.Handle(Request);

                    HasPower(false);

                    if (!secc.Paused)
                        Then(() => Station.SessionEnded(EVSEId));

                    return stopped;


                default:
                    return secc.Handle(Request);

            }

        }

        #endregion


        #region (private) IsAuthorized()

        private AuthorizationResType IsAuthorized()
        {

            if (authorization is null)
            {

                if (hasAContract)
                {

                    // Whoever has no key for the certificate has seen it somewhere.
                    if (secc.PnCAuth is not { ChallengeOk: true } || contract is null)
                        return new AuthorizationResType(ResponseCode.FAILED_ChallengeInvalid, EVSEProcessing.Finished);

                    if (secc.PnCAuth is not { DigestOk: true, SignatureOk: true })
                        return new AuthorizationResType(ResponseCode.FAILED_SignatureError,   EVSEProcessing.Finished);

                }

                authorization = hasAContract
                                    ? Contract(contract!.ContractSignatureCertChain.Certificate,
                                               contract. ContractSignatureCertChain.SubCertificates?.Certificate,
                                               contract. EMAID)
                                    : Somebody();

            }

            if (!authorization.IsCompleted)
                return new AuthorizationResType(
                           ResponseCode.OK,
                           hasAContract
                               ? EVSEProcessing.Ongoing
                               : EVSEProcessing.Ongoing_WaitingForCustomerInteraction
                       );

            var answer = authorization.GetAwaiter().GetResult();

            return new AuthorizationResType(
                       answer.IsAccepted
                           ? ResponseCode.OK
                           : CodeOf(answer.CertificateStatus),
                       EVSEProcessing.Finished
                   );

        }


        private static ResponseCode CodeOf(AuthorizeCertificateStatus? Status)
        {

            if (Status == AuthorizeCertificateStatus.SignatureError)          return ResponseCode.FAILED_SignatureError;
            if (Status == AuthorizeCertificateStatus.CertificateExpired)      return ResponseCode.FAILED_CertificateExpired;
            if (Status == AuthorizeCertificateStatus.CertificateRevoked)      return ResponseCode.FAILED_CertificateRevoked;
            if (Status == AuthorizeCertificateStatus.NoCertificateAvailable)  return ResponseCode.FAILED_NoCertificateAvailable;
            if (Status == AuthorizeCertificateStatus.CertChainError)          return ResponseCode.FAILED_CertChainError;
            if (Status == AuthorizeCertificateStatus.ContractCancelled)       return ResponseCode.FAILED_ContractCanceled;

            return ResponseCode.FAILED;

        }

        #endregion

        #region (private) NewContract(Request, EXI)

        private async Task<V2G_Message> NewContract(V2G_Message  Request,
                                                    Byte[]       EXI)
        {

            var nothing = secc.Handle(Request);

            if (!secc.WantsAContract)
                return nothing;

            secc.WantsAContract = false;

            var asked   = Station.AskForAContract(
                              schemaVersion,
                              Request.Body.BodyElement is CertificateUpdateReqType
                                  ? CertificateAction.Update
                                  : CertificateAction.Install,
                              EXI,
                              CancellationToken: WhileItLasts
                          );

            if (!await IsReady(asked, Sessions.ContractWithin) || await asked is not NewContract answer)
                return nothing;

            try
            {

                // The elements that were signed, and the signature in the header, stay what they are: only the session is this one.
                if (Iso2Codec.DecodeAny(answer.EXIResponse, out _) is V2G_Message message &&
                    message.Body.BodyElement?.GetType() == nothing.Body.BodyElement?.GetType())
                {
                    return message with {
                               Header = nothing.Header with { Signature = message.Header.Signature }
                           };
                }

            }
            catch (Exception e)
            {
                DebugX.LogException(e, "The contract certificate for a vehicle");
            }

            return nothing;

        }


        private static CertificateInstallationResType NoNewContract(ResponseCode Code)
            => new (Code, new CertificateChainType(null, [], null), new CertificateChainType("id1", [], null), new ContractSignatureEncryptedPrivateKeyType("id2", []), new DiffieHellmanPublickeyType("id3", []), new EMAIDType("id4", ""));

        private static CertificateUpdateResType NoUpdatedContract(ResponseCode Code)
            => new (Code, new CertificateChainType(null, [], null), new CertificateChainType("id1", [], null), new ContractSignatureEncryptedPrivateKeyType("id2", []), new DiffieHellmanPublickeyType("id3", []), new EMAIDType("id4", ""), null);

        #endregion

        #region (private) Offer(Request, Discovery)

        /// <summary>
        /// What the vehicle can choose from (K15, K16, K17). While the CSMS thinks about it, the vehicle asks again.
        /// </summary>
        private async Task<V2G_Message> Offer(V2G_Message                      Request,
                                              ChargeParameterDiscoveryReqType  Discovery)
        {

            offers ??= Station.AskFor(
                           EVSEId,
                           ISO15118_2Conversions.NeedsOf(Discovery, Now),
                           Discovery.MaxEntriesSAScheduleTuple,
                           WhileItLasts
                       );

            if (!await IsReady(offers, Sessions.AnswerWithin))
                return Reply(new ChargeParameterDiscoveryResType(ResponseCode.OK, EVSEProcessing.Ongoing, null, EVSEParameters()));

            offeredAt                = Now;
            (secc.Schedules, offered) = ISO15118_2Conversions.SchedulesOf(await offers, offeredAt, Station.PowerAt(EVSEId));

            offers                   = null;
            mayNegotiate             = false;

            return With<ChargeParameterDiscoveryResType>(secc.Handle(Request), response => response with { EVSEChargeParameter = EVSEParameters() });

        }

        #endregion

        #region (private) Deliver(Request, Delivery)

        private async Task<V2G_Message> Deliver(V2G_Message           Request,
                                                PowerDeliveryReqType  Delivery)
        {

            var response = secc.Handle(Request);

            if (response.Body.BodyElement is not PowerDeliveryResType { ResponseCode: ResponseCode.OK } answer)
                return response;

            switch (Delivery.ChargeProgress)
            {

                case ChargeProgress.Start:

                    var id      = offered[Delivery.SAScheduleTupleID];
                    var whyNot  = await Choose(id, ISO15118_2Conversions.ScheduleOf(Delivery.ChargingProfile, id, offeredAt), offeredAt);

                    if (whyNot is not null)
                    {
                        refusal = whyNot;
                        return Reply(answer with { ResponseCode = ResponseCode.FAILED_ChargingProfileInvalid });
                    }

                    HasPower(true);
                    break;


                // It goes on charging while it negotiates.
                case ChargeProgress.Renegotiate:
                    mayNegotiate = true;
                    break;


                case ChargeProgress.Stop:
                    HasPower(false);
                    break;

            }

            return response;

        }

        #endregion


        #region (private) What there is at this EVSE

        /// <summary>
        /// What the state machine of WWCP_ISO15118 says a DC charger has.
        /// </summary>
        private const Decimal DCVoltage = 400;

        private String ISOEVSEId
            => Station.Settings.EvseId ?? "ZZ00000";   // "Not available"

        private Iso2.EnergyTransferMode[] EnergyTransferModes

            => mode == PowerMode.Dc
                   ? [ Iso2.EnergyTransferMode.DC_extended ]
                   : Station.PhasesAt(EVSEId) == 1
                         ? [ Iso2.EnergyTransferMode.AC_single_phase_core ]
                         : [ Iso2.EnergyTransferMode.AC_three_phase_core, Iso2.EnergyTransferMode.AC_single_phase_core ];

        private PhysicalValueType CurrentOf(Watt Power)
            => PhysicalValue.Of(Math.Floor(Power.Value / (EVChargingSchedules.Voltage * Math.Max(Station.PhasesAt(EVSEId), (Byte) 1)) * 10) / 10, UnitSymbol.A);

        private EVSEChargeParameterType EVSEParameters()
        {

            var power = Station.PowerAt(EVSEId);

            return mode == PowerMode.Dc

                       ? new DC_EVSEChargeParameterType(
                             new DC_EVSEStatusType(0, EVSENotification.None, IsolationLevel.Valid, DC_EVSEStatusCode.EVSE_Ready),
                             EVSEMaximumCurrentLimit:         PhysicalValue.Of(200, UnitSymbol.A),
                             EVSEMaximumPowerLimit:           PhysicalValue.Of(ISO15118_2Conversions.AtMost(power.Value), UnitSymbol.W),
                             EVSEMaximumVoltageLimit:         PhysicalValue.Of(500, UnitSymbol.V),
                             EVSEMinimumCurrentLimit:         PhysicalValue.Of(0,   UnitSymbol.A),
                             EVSEMinimumVoltageLimit:         PhysicalValue.Of(200, UnitSymbol.V),
                             EVSECurrentRegulationTolerance:  null,
                             EVSEPeakCurrentRipple:           PhysicalValue.Of(1,   UnitSymbol.A),
                             EVSEEnergyToBeDelivered:         null
                         )

                       : new AC_EVSEChargeParameterType(
                             new AC_EVSEStatusType(0, EVSENotification.None, RCD: false),
                             PhysicalValue.Of(EVChargingSchedules.Voltage, UnitSymbol.V),
                             CurrentOf(power)
                         );

        }

        /// <summary>
        /// That it is over is more important than anything else.
        /// </summary>
        private EVSENotification NotificationOf(EVSENotification Notification)

            => Notification != EVSENotification.None || !ShallRenegotiate
                   ? Notification
                   : EVSENotification.ReNegotiation;

        #endregion

        #region (private) Reply(Body) / With(Message, Change)

        private V2G_Message Reply(BodyBaseType Body)
            => new (new MessageHeaderType(secc.SessionId, null, null), new BodyType(Body));

        /// <summary>
        /// A refusal stays what it is.
        /// </summary>
        private static V2G_Message With<TResponse>(V2G_Message                 Message,
                                                   Func<TResponse, TResponse>  Change)

            where TResponse : BodyBaseType

            => Message.Body.BodyElement is TResponse response
                   ? Message with { Body = new BodyType(Change(response)) }
                   : Message;

        #endregion

    }

}
