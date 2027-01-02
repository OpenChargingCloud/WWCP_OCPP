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

using cloud.charging.open.protocols.ISO15118_2;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

using cloud.charging.open.protocols.OCPPv2_1.CS;

using Iso2 = cloud.charging.open.protocols.ISO15118_2.Generated;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.Vehicles
{

    /// <summary>
    /// What ISO 15118-2 says, in the words of OCPP, and the other way round.
    /// </summary>
    public static class ISO15118_2Conversions
    {

        #region NeedsOf(Request, Now)

        /// <summary>
        /// What a vehicle needs.
        /// </summary>
        /// <param name="Request">What it says.</param>
        /// <param name="Now">When it says so: its times are relative.</param>
        public static ChargingNeeds NeedsOf(Iso2.ChargeParameterDiscoveryReqType  Request,
                                            DateTimeOffset                        Now)
        {

            var ac = Request.EVChargeParameter as Iso2.AC_EVChargeParameterType;
            var dc = Request.EVChargeParameter as Iso2.DC_EVChargeParameterType;

            return new (

                       Request.RequestedEnergyTransferMode switch {
                           Iso2.EnergyTransferMode.AC_single_phase_core  => EnergyTransferMode.AC_SinglePhase,
                           Iso2.EnergyTransferMode.AC_three_phase_core   => EnergyTransferMode.AC_ThreePhases,
                           _                                             => EnergyTransferMode.DC
                       },

                       // 0 means as soon as possible, and is not a time to leave.
                       DepartureTime:         Request.EVChargeParameter.DepartureTime is UInt32 seconds && seconds > 0
                                                  ? Now + TimeSpan.FromSeconds(seconds)
                                                  : null,

                       ACChargingParameters:  ac is null
                                                  ? null
                                                  : new ACChargingParameters(
                                                        WattHour.FromWh(ac.EAmount.     ToDecimal()),
                                                        Ampere.  FromA (ac.EVMinCurrent.ToDecimal()),
                                                        Ampere.  FromA (ac.EVMaxCurrent.ToDecimal()),
                                                        Volt.    FromV (ac.EVMaxVoltage.ToDecimal())
                                                    ),

                       DCChargingParameters:  dc is null
                                                  ? null
                                                  : new DCChargingParameters(
                                                        Ampere.  FromA (dc.EVMaximumCurrentLimit.ToDecimal()),
                                                        Volt.    FromV (dc.EVMaximumVoltageLimit.ToDecimal()),
                                                        dc.EVEnergyRequest    is null ? null : WattHour.FromWh(dc.EVEnergyRequest.   ToDecimal()),
                                                        dc.EVMaximumPowerLimit is null ? null : Watt.   FromW (dc.EVMaximumPowerLimit.ToDecimal()),
                                                        Percent(dc.DC_EVStatus.EVRESSSOC),
                                                        dc.EVEnergyCapacity   is null ? null : WattHour.FromWh(dc.EVEnergyCapacity.  ToDecimal()),
                                                        Percent(dc.FullSOC),
                                                        Percent(dc.BulkSOC)
                                                    )

                   );

        }

        private static PercentageByte? Percent(SByte? Value)
            => Value is >= 0 and <= 100
                   ? PercentageByte.Parse((Byte) Value.Value)
                   : null;

        #endregion

        #region SchedulesOf(Offers, Now, MaxPower)

        /// <summary>
        /// What a vehicle can choose from. It takes three schedules, and gives them numbers up to 255: where those
        /// of OCPP are none of them, they are counted.
        /// </summary>
        /// <param name="Offers">The charging schedules.</param>
        /// <param name="Now">The times are relative to this.</param>
        /// <param name="MaxPower">What there is where a schedule names no limit.</param>
        public static (Iso2.SAScheduleListType List, IReadOnlyDictionary<Byte, ChargingSchedule_Id> Ids)

            SchedulesOf(IReadOnlyList<VehicleOffer>  Offers,
                        DateTimeOffset               Now,
                        Watt                         MaxPower)

        {

            var offers  = Offers.Take(3).ToArray();
            var fit     = offers.All(offer => offer.Id.Value is >= 1 and <= 255) &&
                          offers.Select(offer => offer.Id).Distinct().Count() == offers.Length;

            var ids     = offers.Select((offer, i) => (Id: fit ? (Byte) offer.Id.Value : (Byte) (i + 1), offer)).ToArray();

            return (new Iso2.SAScheduleListType([.. ids.Select(one => new Iso2.SAScheduleTupleType(
                                                                          one.Id,
                                                                          PMaxOf  (one.offer.Limits, Now, MaxPower),
                                                                          TariffOf(one.offer.FromTheCSMS, one.Id, Now)
                                                                      ))]),
                    ids.ToDictionary(one => one.Id,
                                     one => one.offer.Id));

        }

        #endregion

        #region (private) PMaxOf(Limits, Now, MaxPower)

        private static Iso2.PMaxScheduleType PMaxOf(ChargingSchedule  Limits,
                                                    DateTimeOffset    Now,
                                                    Watt              MaxPower)
        {

            var slots = Slot.Of(Limits, Now, MaxPower);

            // Where the last one ends has to be said; the others end where the next one begins.
            return new ([.. slots.Select((slot, i) => new Iso2.PMaxScheduleEntryType(
                                                          new Iso2.RelativeTimeIntervalType(
                                                              slot.Start,
                                                              i == slots.Count - 1
                                                                  ? slot.Duration
                                                                  : null
                                                          ),
                                                          PhysicalValue.Of(AtMost(slot.Power), Iso2.UnitSymbol.W)
                                                      ))]);

        }

        /// <summary>
        /// A number of ISO 15118 has 15 bits and a power of ten: what does not fit is rounded down, as a limit is a limit.
        /// </summary>
        internal static Decimal AtMost(Decimal Power)
        {

            var unit = 1m;

            while (Power / unit > Int16.MaxValue)
                unit *= 10;

            return Math.Floor(Power / unit) * unit;

        }

        #endregion

        #region (private) TariffOf(Schedule, Id, Now)

        private static Iso2.SalesTariffType? TariffOf(ChargingSchedule?  Schedule,
                                                      Byte               Id,
                                                      DateTimeOffset     Now)
        {

            if (Schedule?.SalesTariff is not SalesTariff tariff)
                return null;

            var since    = Schedule.StartSchedule is DateTimeOffset start && start < Now
                               ? Now - start
                               : TimeSpan.Zero;

            var entries  = tariff.SalesTariffEntries.
                               OrderBy(entry => entry.RelativeTimeInterval.Start).
                               ToArray();

            return new (

                       $"tariff{Id}",
                       Id,
                       tariff.Description is String description
                           ? description[..Math.Min(description.Length, 32)]
                           : null,
                       tariff.NumEPriceLevels is UInt16 levels
                           ? (Byte) Math.Min(levels, (UInt16) 255)
                           : null,

                       [.. entries.
                               Where ((_, i) => i == entries.Length - 1 || entries[i + 1].RelativeTimeInterval.Start > since).
                               Select(entry  => new Iso2.SalesTariffEntryType(

                                                    new Iso2.RelativeTimeIntervalType(
                                                        Seconds(entry.RelativeTimeInterval.Start - since),
                                                        entry.RelativeTimeInterval.Duration is TimeSpan duration
                                                            ? Seconds(duration - (since > entry.RelativeTimeInterval.Start
                                                                                      ? since - entry.RelativeTimeInterval.Start
                                                                                      : TimeSpan.Zero))
                                                            : null
                                                    ),

                                                    entry.EPriceLevel is UInt32 level
                                                        ? (Byte) Math.Min(level, 255U)
                                                        : null,

                                                    [.. entry.ConsumptionCosts.Take(3).Select(cost => new Iso2.ConsumptionCostType(
                                                                                                          PhysicalValue.Of(cost.StartValue, Iso2.UnitSymbol.W),
                                                                                                          [.. cost.Costs.Take(3).Select(CostOf)]
                                                                                                      ))]

                                                ))]

                   );

        }

        private static Iso2.CostType CostOf(Cost Cost)

            => new (
                   Cost.CostKind switch {
                       CostKinds.CarbonDioxideEmission          => Iso2.CostKind.CarbonDioxideEmission,
                       CostKinds.RenewableGenerationPercentage  => Iso2.CostKind.RenewableGenerationPercentage,
                       _                                        => Iso2.CostKind.relativePricePercentage
                   },
                   Cost.Amount,
                   (SByte?) Cost.AmountMultiplier
               );

        internal static UInt32 Seconds(TimeSpan Time)
            => (UInt32) Math.Max(0, Math.Round(Time.TotalSeconds));

        #endregion

        #region ScheduleOf(Profile, Id, StartsAt)

        /// <summary>
        /// How a vehicle wants to charge, or null when it does not say so.
        /// </summary>
        /// <param name="Profile">What it says.</param>
        /// <param name="Id">The charging schedule it has chosen.</param>
        /// <param name="StartsAt">Its times are relative to this.</param>
        public static ChargingSchedule? ScheduleOf(Iso2.ChargingProfileType?  Profile,
                                                   ChargingSchedule_Id        Id,
                                                   DateTimeOffset             StartsAt)

            => Profile is null || Profile.ProfileEntry.Count == 0
                   ? null
                   : new ChargingSchedule(
                         Id,
                         ChargingRateUnits.Watts,
                         Profile.ProfileEntry.Select(entry => new ChargingSchedulePeriod(
                                                                  TimeSpan.FromSeconds(entry.ChargingProfileEntryStart),
                                                                  entry.ChargingProfileEntryMaxNumberOfPhasesInUse is >= 1 and <= 3
                                                                      ? (Byte) entry.ChargingProfileEntryMaxNumberOfPhasesInUse.Value
                                                                      : null,
                                                                  Limit:  ChargingRateValue.ParseWatts(entry.ChargingProfileEntryMaxPower.ToDecimal())
                                                              )),
                         StartSchedule:  StartsAt
                     );

        #endregion

    }


    #region (internal) Slot

    /// <summary>
    /// A part of a charging schedule, from now on.
    /// </summary>
    /// <param name="Start">In how many seconds it begins.</param>
    /// <param name="Duration">For how many seconds.</param>
    /// <param name="Power">How much there is, in watts.</param>
    internal readonly record struct Slot(UInt32   Start,
                                         UInt32   Duration,
                                         Decimal  Power)
    {

        /// <summary>
        /// Without what is over already, and without what is over before a second has passed.
        /// </summary>
        public static IReadOnlyList<Slot> Of(ChargingSchedule  Schedule,
                                             DateTimeOffset    Now,
                                             Watt              MaxPower)
        {

            var periods  = Schedule.ChargingSchedulePeriods.OrderBy(period => period.StartPeriod).ToArray();
            var since    = Now - (Schedule.StartSchedule ?? Now);
            var ends     = (Schedule.Duration ?? TimeSpan.FromHours(24)) - since;
            var slots    = new List<Slot>();

            for (var i = 0; i < periods.Length; i++)
            {

                var start  = ISO15118_2Conversions.Seconds(periods[i].StartPeriod - since);
                var end    = ISO15118_2Conversions.Seconds(i < periods.Length - 1
                                                               ? periods[i + 1].StartPeriod - since
                                                               : ends);

                if (end > start)
                    slots.Add(new Slot(start, end - start, (periods[i].Limit ?? periods[i].Setpoint)?.Value ?? MaxPower.Value));

            }

            return slots.Count > 0
                       ? slots
                       : [ new Slot(0, 1, 0) ];

        }

    }

    #endregion

}
