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

using cloud.charging.open.protocols.ISO15118_20.CommonMessages;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

using cloud.charging.open.protocols.ISO15118.StateMachines.Iso20;
using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.ISO15118_20.CommonMessages;

using Iso20  = cloud.charging.open.protocols.ISO15118_20.CommonMessages.Generated;
using AC20   = cloud.charging.open.protocols.ISO15118_20.AC;
using DC20   = cloud.charging.open.protocols.ISO15118_20.DC;
using Number = cloud.charging.open.protocols.ISO15118_20.CommonMessages.RationalNumber;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.Vehicles
{

    /// <summary>
    /// What ISO 15118-20 says, in the words of OCPP, and the other way round.
    /// </summary>
    public static class ISO15118_20Conversions
    {

        #region ModesOf(ServiceId) / ServicesFor(Modes)

        /// <summary>
        /// The energy services of ISO 15118-20 know no phases.
        /// </summary>
        /// <param name="ServiceId">An energy service.</param>
        /// <param name="Phases">The number of phases of the EVSE.</param>
        public static IEnumerable<EnergyTransferMode> ModesOf(UInt16  ServiceId,
                                                              Byte    Phases)

            => ServiceId switch {

                   EnergyTransferService.AC      => Phases == 1
                                                        ? [ EnergyTransferMode.AC_SinglePhase ]
                                                        : [ EnergyTransferMode.AC_SinglePhase, EnergyTransferMode.AC_TwoPhases, EnergyTransferMode.AC_ThreePhases ],

                   EnergyTransferService.AC_BPT  => [ EnergyTransferMode.AC_BPT ],
                   EnergyTransferService.DC      => [ EnergyTransferMode.DC     ],
                   EnergyTransferService.DC_BPT  => [ EnergyTransferMode.DC_BPT ],
                   _                             => []

               };

        /// <summary>
        /// The energy services that remain when a vehicle may only use some ways of energy transfer (Q01.FR.02).
        /// </summary>
        /// <param name="ServiceIds">What the station has.</param>
        /// <param name="Allowed">What the vehicle may use, or null when nobody said anything.</param>
        /// <param name="Phases">The number of phases of the EVSE.</param>
        public static IReadOnlyList<UInt16> ServicesFor(IReadOnlyList<UInt16>              ServiceIds,
                                                        IReadOnlyList<EnergyTransferMode>?  Allowed,
                                                        Byte                               Phases)
        {

            if (Allowed is null)
                return ServiceIds;

            var remaining = ServiceIds.Where(id => ModesOf(id, Phases).Intersect(Allowed).Any()).ToArray();

            // A list of services has at least one of them. The CSMS refuses what the vehicle asks for then.
            return remaining.Length > 0
                       ? remaining
                       : ServiceIds;

        }

        #endregion

        #region NeedsOf(Request, Parameters, ServiceId, ...)

        /// <summary>
        /// What a vehicle needs.
        /// </summary>
        /// <param name="Request">What it says about time and energy.</param>
        /// <param name="Parameters">What it says about its battery: an AC_ or a DC_ChargeParameterDiscoveryReq.</param>
        /// <param name="ServiceId">The energy service it has selected.</param>
        /// <param name="ServicesOfTheVehicle">The energy services it knows, or null when it does not say so.</param>
        /// <param name="Phases">The number of phases of the EVSE.</param>
        /// <param name="Pricing">The prices it was promised.</param>
        /// <param name="Now">When it says so: some of its times are relative.</param>
        public static ChargingNeeds NeedsOf(Iso20.ScheduleExchangeReq  Request,
                                            Object?                    Parameters,
                                            UInt16                     ServiceId,
                                            IReadOnlyList<UInt16>?     ServicesOfTheVehicle,
                                            Byte                       Phases,
                                            PricingTypes               Pricing,
                                            DateTimeOffset             Now)
        {

            var dynamic    = Request.Dynamic_SEReqControlMode;
            var scheduled  = Request.Scheduled_SEReqControlMode;
            var ac         = (Parameters as AC20.Generated.AC_ChargeParameterDiscoveryReq)?.AC_CPDReqEnergyTransferMode;
            var dc         = (Parameters as DC20.Generated.DC_ChargeParameterDiscoveryReq)?.DC_CPDReqEnergyTransferMode;
            var acBPT      = ac as AC20.Generated.BPT_AC_CPDReqEnergyTransferModeType;
            var dcBPT      = dc as DC20.Generated.BPT_DC_CPDReqEnergyTransferModeType;

            var requested  = ServiceId switch {
                                 EnergyTransferService.AC_BPT  => EnergyTransferMode.AC_BPT,
                                 EnergyTransferService.DC      => EnergyTransferMode.DC,
                                 EnergyTransferService.DC_BPT  => EnergyTransferMode.DC_BPT,
                                 _                             => Phases == 1
                                                                      ? EnergyTransferMode.AC_SinglePhase
                                                                      : ac?.EVMaximumChargePower_L2 is not null && ac.EVMaximumChargePower_L3 is null
                                                                            ? EnergyTransferMode.AC_TwoPhases
                                                                            : EnergyTransferMode.AC_ThreePhases
                             };

            var leavesIn   = dynamic?.DepartureTime ?? scheduled?.DepartureTime;

            return new (

                       requested,

                       AvailableEnergyTransferModes:  (ServicesOfTheVehicle ?? []).
                                                          SelectMany(id => ModesOf(id, Phases)).
                                                          Append    (requested).
                                                          Distinct  (),

                       ControlMode:                   dynamic is not null
                                                          ? ControlModes.Dynamic
                                                          : ControlModes.Scheduled,

                       MobilityNeedsMode:             OCPPv2_1.MobilityNeedsMode.EVCC,
                       Pricing:                       Pricing,

                       DepartureTime:                 leavesIn is UInt32 seconds && seconds > 0
                                                          ? Now + TimeSpan.FromSeconds(seconds)
                                                          : null,

                       V2XChargingParameters:         new V2XChargingParameters(

                                                          MinChargePower:          W(ac?.EVMinimumChargePower)       ?? W(dc?.EVMinimumChargePower),
                                                          MinChargePower_L2:       W(ac?.EVMinimumChargePower_L2),
                                                          MinChargePower_L3:       W(ac?.EVMinimumChargePower_L3),
                                                          MaxChargePower:          W(ac?.EVMaximumChargePower)       ?? W(dc?.EVMaximumChargePower),
                                                          MaxChargePower_L2:       W(ac?.EVMaximumChargePower_L2),
                                                          MaxChargePower_L3:       W(ac?.EVMaximumChargePower_L3),

                                                          MinDischargePower:       W(acBPT?.EVMinimumDischargePower) ?? W(dcBPT?.EVMinimumDischargePower),
                                                          MinDischargePower_L2:    W(acBPT?.EVMinimumDischargePower_L2),
                                                          MinDischargePower_L3:    W(acBPT?.EVMinimumDischargePower_L3),
                                                          MaxDischargePower:       W(acBPT?.EVMaximumDischargePower) ?? W(dcBPT?.EVMaximumDischargePower),
                                                          MaxDischargePower_L2:    W(acBPT?.EVMaximumDischargePower_L2),
                                                          MaxDischargePower_L3:    W(acBPT?.EVMaximumDischargePower_L3),

                                                          MinChargeCurrent:        A(dc?.   EVMinimumChargeCurrent),
                                                          MaxChargeCurrent:        A(dc?.   EVMaximumChargeCurrent),
                                                          MinDischargeCurrent:     A(dcBPT?.EVMinimumDischargeCurrent),
                                                          MaxDischargeCurrent:     A(dcBPT?.EVMaximumDischargeCurrent),
                                                          MinVoltage:              dc is null ? null : Volt.FromV(DC20.RationalNumber.ToDecimal(dc.EVMinimumVoltage)),
                                                          MaxVoltage:              dc is null ? null : Volt.FromV(DC20.RationalNumber.ToDecimal(dc.EVMaximumVoltage)),

                                                          EVTargetEnergyRequest:   Wh(dynamic?.EVTargetEnergyRequest  ?? scheduled?.EVTargetEnergyRequest),
                                                          EVMinEnergyRequest:      Wh(dynamic?.EVMinimumEnergyRequest ?? scheduled?.EVMinimumEnergyRequest),
                                                          EVMaxEnergyRequest:      Wh(dynamic?.EVMaximumEnergyRequest ?? scheduled?.EVMaximumEnergyRequest),
                                                          EVMinV2XEnergyRequest:   Wh(dynamic?.EVMinimumV2XEnergyRequest),
                                                          EVMaxV2XEnergyRequest:   Wh(dynamic?.EVMaximumV2XEnergyRequest),

                                                          TargetSoC:               (dynamic?.TargetSOC ?? dc?.TargetSOC) is SByte soc and >= 0 and <= 100
                                                                                       ? PercentageByte.Parse((Byte) soc)
                                                                                       : null

                                                      ),

                       EVEnergyOffer:                 OfferOf(scheduled?.EVEnergyOffer)

                   );


            // The power a vehicle gives back is negative in ISO 15118-20, but not in OCPP.
            static Watt?     W (Object? Power)
                => Power switch {
                       AC20.Generated.RationalNumberType power  => Watt.FromW(Math.Abs(AC20.RationalNumber.ToDecimal(power))),
                       DC20.Generated.RationalNumberType power  => Watt.FromW(Math.Abs(DC20.RationalNumber.ToDecimal(power))),
                       _                                        => null
                   };

            static Ampere?   A (DC20.Generated.RationalNumberType? Current)
                => Current is null
                       ? null
                       : Ampere.FromA(Math.Abs(DC20.RationalNumber.ToDecimal(Current)));

            // A battery that is fuller than it should be says how much it wants to get rid of: that is negative.
            static WattHour? Wh(Iso20.RationalNumberType? Energy)
                => Energy is null
                       ? null
                       : WattHour.FromWh(Number.ToDecimal(Energy));

        }

        #endregion

        #region (private) OfferOf(Offer)

        /// <summary>
        /// What a vehicle gives back, and for how much.
        /// </summary>
        private static EVEnergyOffer? OfferOf(Iso20.EVEnergyOfferType? Offer)

            => Offer is null
                   ? null
                   : new EVEnergyOffer(

                         new EVPowerSchedule(
                             TimeOf(Offer.EVPowerSchedule.TimeAnchor),
                             Offer.EVPowerSchedule.EVPowerScheduleEntries.EVPowerScheduleEntry.
                                 Select(entry => new EVPowerScheduleEntry(
                                                     TimeSpan.FromSeconds(entry.Duration),
                                                     Watt.FromW(Number.ToDecimal(entry.Power))
                                                 ))
                         ),

                         new EVAbsolutePriceSchedule(
                             TimeOf(Offer.EVAbsolutePriceSchedule.TimeAnchor),
                             Currency.      Parse(Offer.EVAbsolutePriceSchedule.Currency),
                             PriceAlgorithm.Parse(Offer.EVAbsolutePriceSchedule.PriceAlgorithm),
                             Offer.EVAbsolutePriceSchedule.EVPriceRuleStacks.EVPriceRuleStack.
                                 Select(stack => new EVAbsolutePriceScheduleEntry(
                                                     TimeSpan.FromSeconds(stack.Duration),
                                                     stack.EVPriceRule.Select(rule => new EVPriceRule(
                                                                                          Number.ToDecimal(rule.EnergyFee),
                                                                                          Watt.FromW(Number.ToDecimal(rule.PowerRangeStart))
                                                                                      ))
                                                 ))
                         )

                     );

        #endregion

        #region SchedulesOf(Offers, Now, MaxPower, Pricing)

        /// <summary>
        /// What a vehicle can choose from. It takes three schedules.
        /// </summary>
        /// <param name="Offers">The charging schedules.</param>
        /// <param name="Now">When they are sent.</param>
        /// <param name="MaxPower">What there is where a schedule names no limit.</param>
        /// <param name="Pricing">The prices the vehicle was promised.</param>
        public static (Iso20.Scheduled_SEResControlModeType List, IReadOnlyDictionary<UInt32, ChargingSchedule_Id> Ids)

            SchedulesOf(IReadOnlyList<VehicleOffer>  Offers,
                        DateTimeOffset               Now,
                        Watt                         MaxPower,
                        PricingTypes                 Pricing)

        {

            var offers  = Offers.Take(3).ToArray();
            var fit     = offers.All(offer => offer.Id.Value is >= 1 and <= UInt32.MaxValue) &&
                          offers.Select(offer => offer.Id).Distinct().Count() == offers.Length;

            var ids     = offers.Select((offer, i) => (Id: fit ? (UInt32) offer.Id.Value : (UInt32) (i + 1), offer)).ToArray();

            return (new Iso20.Scheduled_SEResControlModeType(
                        [.. ids.Select(one => new Iso20.ScheduleTupleType(
                                                  one.Id,
                                                  new Iso20.ChargingScheduleType(
                                                      PowerOf       (one.offer.Limits, one.offer.FromTheCSMS?.PowerTolerance, Now, MaxPower),
                                                      PricesOf      (one.offer.FromTheCSMS?.AbsolutePriceSchedule, Pricing),
                                                      PriceLevelsOf (one.offer.FromTheCSMS?.PriceLevelSchedule,    Pricing)
                                                  ),
                                                  DischargingSchedule: null
                                              ))]
                    ),
                    ids.ToDictionary(one => one.Id,
                                     one => one.offer.Id));

        }

        private static Iso20.PowerScheduleType PowerOf(ChargingSchedule  Limits,
                                                       Watt?             Tolerance,
                                                       DateTimeOffset    Now,
                                                       Watt              MaxPower)
        {

            var slots = Slot.Of(Limits, Now, MaxPower);

            return new (
                       (UInt64) Now.ToUnixTimeMilliseconds(),
                       AvailableEnergy:       null,
                       PowerTolerance:        Tolerance.HasValue
                                                  ? Number.Of(ISO15118_2Conversions.AtMost(Tolerance.Value.Value))
                                                  : null,
                       PowerScheduleEntries:  new Iso20.PowerScheduleEntryListType(
                                                  [.. slots.Select(slot => new Iso20.PowerScheduleEntryType(
                                                                               slot.Duration,
                                                                               Number.Of(ISO15118_2Conversions.AtMost(slot.Power)),
                                                                               null,
                                                                               null
                                                                           ))]
                                              )
                   );

        }

        #endregion

        #region PricesOf(Schedule, Pricing) / PriceLevelsOf(Schedule, Pricing)

        /// <summary>
        /// The prices of the CSMS. A vehicle that was promised none gets none.
        /// </summary>
        public static Iso20.AbsolutePriceScheduleType? PricesOf(AbsolutePriceSchedule?  Schedule,
                                                                PricingTypes            Pricing)
        {

            if (Schedule is null || Pricing != PricingTypes.AbsolutePricing)
                return null;

            return new (
                       $"prices{Schedule.Id}",
                       MicrosecondsOf(Schedule.TimeAnchor),
                       UInt32.Parse(Schedule.Id.ToString()),
                       Schedule.Description,
                       Schedule.Currency.ISOCode,
                       Schedule.Language.ToString(),
                       Schedule.PriceAlgorithmId.ToString(),
                       NumberOf(Schedule.MinimumCost),
                       NumberOf(Schedule.MaximumCost),

                       Schedule.TaxRules.Any()
                           ? new Iso20.TaxRuleListType(
                                 [.. Schedule.TaxRules.Select(rule => new Iso20.TaxRuleType(
                                                                          UInt32.Parse(rule.TaxRuleId.ToString()),
                                                                          rule.TaxRuleName,
                                                                          NumberOf(rule.TaxRate)!,
                                                                          rule.TaxIncludedInPrice,
                                                                          rule.AppliesToEnergyFee,
                                                                          rule.AppliesToParkingFee,
                                                                          rule.AppliesToOverstayFee,
                                                                          rule.AppliesToMinimumMaximumCost
                                                                      ))]
                             )
                           : null,

                       new Iso20.PriceRuleStackListType(
                           [.. Schedule.PriceRuleStacks.Select(stack => new Iso20.PriceRuleStackType(
                                   ISO15118_2Conversions.Seconds(stack.Duration),
                                   [.. stack.PriceRules.Select(rule => new Iso20.PriceRuleType(
                                           NumberOf(rule.EnergyFee)!,
                                           NumberOf(rule.ParkingFee),
                                           rule.ParkingFeePeriod is TimeSpan period
                                               ? ISO15118_2Conversions.Seconds(period)
                                               : null,
                                           rule.CarbonDioxideEmission,
                                           rule.RenewableGenerationPercentage is PercentageDouble renewable
                                               ? (Byte) Math.Round(renewable.Value)
                                               : null,
                                           NumberOf(rule.PowerRangeStart)!
                                       ))]
                               ))]
                       ),

                       Schedule.OverstayRules is OverstayRuleList overstay
                           ? new Iso20.OverstayRuleListType(
                                 overstay.OverstayTimeThreshold is TimeSpan threshold
                                     ? ISO15118_2Conversions.Seconds(threshold)
                                     : null,
                                 NumberOf(overstay.OverstayPowerThreshold),
                                 [.. overstay.OverstayRules.Select(rule => new Iso20.OverstayRuleType(
                                                                               rule.Description,
                                                                               ISO15118_2Conversions.Seconds(rule.StartTime),
                                                                               NumberOf(rule.Fee)!,
                                                                               ISO15118_2Conversions.Seconds(rule.Period)
                                                                           ))]
                             )
                           : null,

                       Schedule.AdditionalSelectedServices.Any()
                           ? new Iso20.AdditionalServiceListType(
                                 [.. Schedule.AdditionalSelectedServices.Select(service => new Iso20.AdditionalServiceType(
                                                                                               service.Name,
                                                                                               NumberOf(service.Fee)!
                                                                                           ))]
                             )
                           : null

                   );

        }


        /// <summary>
        /// The price levels of the CSMS. A vehicle that was promised none gets none.
        /// </summary>
        public static Iso20.PriceLevelScheduleType? PriceLevelsOf(PriceLevelSchedule?  Schedule,
                                                                  PricingTypes         Pricing)

            => Schedule is null || Pricing != PricingTypes.PriceLevels
                   ? null
                   : new (
                         $"levels{Schedule.Id}",
                         MicrosecondsOf(Schedule.TimeAnchor),
                         UInt32.Parse(Schedule.Id.ToString()),
                         Schedule.Description,
                         Schedule.NumberOfPriceLevels,
                         new Iso20.PriceLevelScheduleEntryListType(
                             [.. Schedule.PriceLevelScheduleEntries.Select(entry => new Iso20.PriceLevelScheduleEntryType(
                                                                                        ISO15118_2Conversions.Seconds(entry.Duration),
                                                                                        entry.PriceLevel
                                                                                    ))]
                         )
                     );


        private static Iso20.RationalNumberType? NumberOf(OCPPv2_1.RationalNumber? Value)
            => Value is null
                   ? null
                   : new (checked((SByte) Value.Exponent), checked((Int16) Value.Value));

        #endregion

        #region ScheduleOf(Profile, Id)

        /// <summary>
        /// How a vehicle wants to charge.
        /// </summary>
        /// <param name="Profile">What it says.</param>
        /// <param name="Id">The charging schedule it has chosen.</param>
        public static ChargingSchedule ScheduleOf(Iso20.EVPowerProfileType  Profile,
                                                  ChargingSchedule_Id       Id)
        {

            var periods  = new List<ChargingSchedulePeriod>();
            var start    = TimeSpan.Zero;

            foreach (var entry in Profile.EVPowerProfileEntries.EVPowerProfileEntry)
            {

                // Three phases have three numbers where they are not alike.
                var power  = Number.ToDecimal(entry.Power) +
                            (entry.Power_L2 is null ? 0 : Number.ToDecimal(entry.Power_L2)) +
                            (entry.Power_L3 is null ? 0 : Number.ToDecimal(entry.Power_L3));

                periods.Add(new ChargingSchedulePeriod(start, Limit: ChargingRateValue.ParseWatts(power)));
                start     += TimeSpan.FromSeconds(entry.Duration);

            }

            return new (
                       Id,
                       ChargingRateUnits.Watts,
                       periods,
                       StartSchedule:  TimeOf(Profile.TimeAnchor),
                       Duration:       start
                   );

        }

        #endregion

        #region TimeOf(TimeAnchor)

        /// <summary>
        /// A time anchor counts from 1970, but not everybody counts the same: WWCP_ISO15118 sends milliseconds for
        /// what there is and microseconds for the prices, and vehicles were seen with either. A number of this
        /// century can only be one of them.
        /// </summary>
        /// <param name="TimeAnchor">A time anchor.</param>
        public static DateTimeOffset TimeOf(UInt64 TimeAnchor)

            => TimeAnchor switch {
                   > 100_000_000_000_000  => DateTimeOffset.UnixEpoch.AddMicroseconds(TimeAnchor),
                   >     100_000_000_000  => DateTimeOffset.UnixEpoch.AddMilliseconds(TimeAnchor),
                   _                      => DateTimeOffset.UnixEpoch.AddSeconds     (TimeAnchor)
               };

        private static UInt64 MicrosecondsOf(DateTimeOffset Time)
            => (UInt64) (Time - DateTimeOffset.UnixEpoch).TotalMicroseconds;

        #endregion

    }

}
