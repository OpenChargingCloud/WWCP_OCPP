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

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// What a transaction costs, by the tariff that was agreed upon (I07, I08, I11, I12).
    /// </summary>
    /// <remarks>
    /// It knows neither a network nor a clock: whoever has a transaction tells it what has
    /// changed, and when. In between everything stays as it was, and the energy flows evenly.
    ///
    /// Therefore it does not matter how late somebody looks at the clock: a price that ends at
    /// 18:00 ends at 18:00, and one for the first 30 seconds is paid for 30 seconds (I12.FR.31).
    ///
    /// Charging time is the time the EV is charging, idle time all the rest. The tariff counts
    /// from when somebody is authorized: nobody pays for what was before.
    /// </remarks>
    public class TransactionCosts
    {

        #region (private class) Period

        /// <summary>
        /// A time during which the same prices were used (I12.FR.35).
        /// </summary>
        private sealed class Period(DateTimeOffset      Start,
                                    Tariff?             Tariff,
                                    TariffEnergyPrice?  EnergyPrice,
                                    TariffTimePrice?    ChargingTimePrice,
                                    TariffTimePrice?    IdleTimePrice)
        {

            public DateTimeOffset      Start                { get; } = Start;
            public Tariff?             Tariff               { get; } = Tariff;
            public TariffEnergyPrice?  EnergyPrice          { get; } = EnergyPrice;
            public TariffTimePrice?    ChargingTimePrice    { get; } = ChargingTimePrice;
            public TariffTimePrice?    IdleTimePrice        { get; } = IdleTimePrice;

            // What was used...
            public Decimal             Energy               { get; set; }
            public TimeSpan            ChargingTime         { get; set; }
            public TimeSpan            IdleTime             { get; set; }

            // ...and what is to be paid: nothing more, once the maximum is reached.
            public Decimal             EnergyToPay          { get; set; }
            public Decimal             ChargingMinutesToPay { get; set; }
            public Decimal             IdleMinutesToPay     { get; set; }

            public Decimal?            MinPower             { get; set; }
            public Decimal?            MaxPower             { get; set; }
            public Decimal?            MinCurrent           { get; set; }
            public Decimal?            MaxCurrent           { get; set; }

            public Boolean IsEmpty
                => Energy == 0 && ChargingTime == TimeSpan.Zero && IdleTime == TimeSpan.Zero;

            public Boolean Uses(Tariff?             Tariff,
                                TariffEnergyPrice?  EnergyPrice,
                                TariffTimePrice?    ChargingTimePrice,
                                TariffTimePrice?    IdleTimePrice)

                => ReferenceEquals(this.Tariff,             Tariff)            &&
                   ReferenceEquals(this.EnergyPrice,        EnergyPrice)       &&
                   ReferenceEquals(this.ChargingTimePrice,  ChargingTimePrice) &&
                   ReferenceEquals(this.IdleTimePrice,      IdleTimePrice);

        }

        #endregion

        #region (private record) Moment

        /// <summary>
        /// All the conditions of a price may ask for.
        /// </summary>
        private readonly record struct Moment(DateTime  LocalTime,
                                              Decimal   Energy,
                                              Decimal?  Power,
                                              Decimal?  Current,
                                              TimeSpan  Time,
                                              TimeSpan  ChargingTime,
                                              TimeSpan  IdleTime,
                                              Boolean   IsOver);

        #endregion


        #region Data

        // More than any currency has, and still a number somebody can read.
        private const    Int32             decimals    = 6;

        private readonly List<Period>      periods     = [];
        private readonly TimeZoneInfo      timeZone;
        private readonly EVSEKinds?        evseKind;
        private readonly String?           paymentBrand;
        private readonly String?           paymentRecognition;
        private readonly TimeSpan?         reservationTime;

        private readonly TariffFixedPrice? fixedPrice;
        private readonly TariffFixedPrice? reservationFixedPrice;
        private readonly TariffTimePrice?  reservationTimePrice;
        private readonly Tariff?           tariffAtTheStart;

        // How it is since 'last'.
        private DateTimeOffset             last;
        private Decimal                    meterReading;
        private Boolean                    isCharging;
        private Decimal?                   power;
        private Decimal?                   current;

        private Decimal                    energy;
        private TimeSpan                   chargingTime;
        private TimeSpan                   idleTime;
        private TimeSpan                   idleSince;

        #endregion

        #region Properties

        /// <summary>
        /// The tariff that is used, or null while there is none.
        /// </summary>
        public Tariff?   Tariff            { get; private set; }

        /// <summary>
        /// Whether the maximum cost of the tariff is reached: nothing more is to be paid (I12.FR.39).
        /// </summary>
        public Boolean   IsMaximumReached  { get; private set; }

        /// <summary>
        /// Why the costs cannot be calculated, or null when they can (I12.FR.14).
        /// </summary>
        public String?   Failure           { get; private set; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Somebody is authorized for a transaction.
        /// </summary>
        /// <param name="Tariff">The tariff, or null when there is none yet.</param>
        /// <param name="Start">When the tariff begins to count: the start of the transaction, or when somebody was authorized during it.</param>
        /// <param name="MeterReading">The energy meter in Wh.</param>
        /// <param name="TimeZone">The time zone of the station: UTC, when nobody says so.</param>
        /// <param name="EVSEKind">Whether this is an AC or a DC EVSE.</param>
        /// <param name="PaymentBrand">The brand of the payment, for ad hoc payments.</param>
        /// <param name="PaymentRecognition">The kind of the payment, for ad hoc payments.</param>
        /// <param name="ReservationTime">How long the EVSE was reserved before, when a reservation was used (I12.FR.07).</param>
        public TransactionCosts(Tariff?         Tariff,
                                DateTimeOffset  Start,
                                Decimal         MeterReading,
                                TimeZoneInfo?   TimeZone             = null,
                                EVSEKinds?      EVSEKind             = null,
                                String?         PaymentBrand         = null,
                                String?         PaymentRecognition   = null,
                                TimeSpan?       ReservationTime      = null)
        {

            this.Tariff              = Tariff;
            this.last                = Start;
            this.meterReading        = MeterReading;
            this.timeZone            = TimeZone ?? TimeZoneInfo.Utc;
            this.evseKind            = EVSEKind;
            this.paymentBrand        = PaymentBrand;
            this.paymentRecognition  = PaymentRecognition;
            this.reservationTime     = ReservationTime;

            // I12.FR.06, I12.FR.30: once, at the start.
            var now                  = MomentAt(Start, 0);

            this.tariffAtTheStart    = Tariff;
            this.fixedPrice          = Tariff?.FixedFee?.Prices.FirstOrDefault(price => Applies(price.Conditions, now));

            if (ReservationTime.HasValue)
            {
                this.reservationFixedPrice  = Tariff?.ReservationFixed?.Prices.FirstOrDefault(price => Applies(price.Conditions, now));
                this.reservationTimePrice   = Tariff?.ReservationTime?. Prices.FirstOrDefault(price => Applies(price.Conditions, now));
            }

            UsePricesFor(now, Start);
            PayUpToTheMaximum(0, 0, 0);

        }

        #endregion


        #region Continue(Timestamp, MeterReading, IsCharging, Power = null, Current = null)

        /// <summary>
        /// This is how it is now. Until now, it was as it has been told before.
        /// </summary>
        /// <param name="Timestamp">Now.</param>
        /// <param name="MeterReading">The energy meter in Wh.</param>
        /// <param name="IsCharging">Whether the EV is charging from now on.</param>
        /// <param name="Power">The power in W from now on: when it is unknown, it is what the energy says.</param>
        /// <param name="Current">The current in A from now on, as the sum of all phases.</param>
        public void Continue(DateTimeOffset  Timestamp,
                             Decimal         MeterReading,
                             Boolean         IsCharging,
                             Decimal?        Power     = null,
                             Decimal?        Current   = null)
        {

            AdvanceTo(Timestamp, MeterReading);

            if (IsCharging)
                idleSince  = TimeSpan.Zero;

            isCharging     = IsCharging;
            power          = Power;
            current        = Current;

        }

        #endregion

        #region ChangeTariff(Tariff)

        /// <summary>
        /// Another tariff from now on, which is when it was continued last. Nothing of it counts
        /// for what was before (I11.FR.08), and a fixed fee is a matter of the start (I12.FR.30).
        /// It has a maximum of its own, or none.
        /// </summary>
        /// <param name="Tariff">The new tariff.</param>
        public void ChangeTariff(Tariff Tariff)
        {
            this.Tariff       = Tariff;
            IsMaximumReached  = false;
        }

        #endregion

        #region ClockWasSet(By)

        /// <summary>
        /// The clock was set. This is no time that has passed.
        /// </summary>
        /// <param name="By">By how much.</param>
        public void ClockWasSet(TimeSpan By)
        {
            last += By;
        }

        #endregion

        #region Report(IsTheEnd = false)

        /// <summary>
        /// What it costs so far, or in the end.
        /// </summary>
        /// <param name="IsTheEnd">Whether this is the end of the transaction: with all of its charging periods, and at least the minimum cost.</param>
        /// <returns>Null, as long as there was no tariff.</returns>
        public CostDetails? Report(Boolean IsTheEnd = false)
        {

            if (Tariff is null)
                return null;

            var totalCost   = CostsSoFar(Tariff);

            // I12.FR.38
            if (IsTheEnd && !IsMaximumReached && Tariff.MinCost is Price minCost && IsBelow(totalCost.Total, minCost))
            {

                var minimum = Complete(minCost);

                totalCost   = new TotalCost(
                                  Tariff.Currency,
                                  TariffCosts.MinCost,
                                  Total:  new Price(minimum.ExcludingTaxes, minimum.IncludingTaxes),
                                  Fixed:  minimum
                              );

            }

            return new CostDetails(

                       totalCost,

                       new TotalUsage(
                           WattHour.FromWh(Rounded(energy)),
                           chargingTime,
                           idleTime,
                           reservationTime
                       ),

                       // I12.FR.02
                       IsTheEnd
                           ? periods.Select(ToChargingPeriod)
                           : null,

                       Failure is not null
                           ? true
                           : null,

                       Failure

                   );

        }

        #endregion


        #region (private) AdvanceTo(Timestamp, MeterReading)

        private void AdvanceTo(DateTimeOffset  Timestamp,
                               Decimal         MeterReading)
        {

            // Nobody gets time back.
            var duration       = Timestamp > last
                                     ? Timestamp - last
                                     : TimeSpan.Zero;

            var consumed       = MeterReading - meterReading;

            if (duration > TimeSpan.Zero || consumed != 0)
            {

                // Without a power meter, the energy meter knows it.
                if (power is null)
                    power      = duration > TimeSpan.Zero
                                     ? consumed / ((Decimal) duration.Ticks / TimeSpan.TicksPerHour)
                                     : null;

                var from       = last;
                var before     = energy;
                var passed     = TimeSpan.Zero;
                var used       = 0m;

                foreach (var cut in CutsWithin(from, duration, before, consumed).Append(1m).Order().Distinct().ToArray())
                {

                    var until      = cut == 1 ? duration : TimeSpan.FromTicks((Int64) Math.Round(duration.Ticks * cut));
                    var usedUntil  = cut == 1 ? consumed : Math.Round(consumed * cut, 12);

                    if (until == passed && usedUntil == used)
                        continue;

                    // In the middle there is no doubt on which side of a limit it is.
                    var half       = (until - passed) / 2;

                    UsePricesFor(
                        MomentAt(from + passed + half, before + (used + usedUntil) / 2, half, IsOver: true),
                        from + passed
                    );

                    Use(until - passed, usedUntil - used);

                    passed         = until;
                    used           = usedUntil;

                }

                // No rounding remains.
                energy         = before + consumed;

            }

            if (Timestamp > last)
                last           = Timestamp;

            meterReading       = MeterReading;

        }

        #endregion

        #region (private) Use(Duration, Energy) / PayUpToTheMaximum(Energy, ChargingMinutes, IdleMinutes)

        private void Use(TimeSpan  Duration,
                         Decimal   Energy)
        {

            var period   = periods[^1];
            var minutes  = (Decimal) Duration.Ticks / TimeSpan.TicksPerMinute;

            period.Energy            += Energy;
            energy                   += Energy;

            if (isCharging)
            {
                period.ChargingTime  += Duration;
                chargingTime         += Duration;
            }
            else
            {
                period.IdleTime      += Duration;
                idleTime             += Duration;
                idleSince            += Duration;
            }

            period.MinPower           = Lower (period.MinPower,   power);
            period.MaxPower           = Higher(period.MaxPower,   power);
            period.MinCurrent         = Lower (period.MinCurrent, current);
            period.MaxCurrent         = Higher(period.MaxCurrent, current);

            PayUpToTheMaximum(
                Energy,
                isCharging ? minutes : 0,
                isCharging ? 0       : minutes
            );

        }


        /// <summary>
        /// All of this is to be paid, or as much of it as fits below the maximum (I12.FR.39).
        /// </summary>
        private void PayUpToTheMaximum(Decimal  Energy,
                                       Decimal  ChargingMinutes,
                                       Decimal  IdleMinutes)
        {

            if (IsMaximumReached)
                return;

            var period  = periods[^1];
            var share   = 1m;

            if (Tariff?.MaxCost is Price maxCost)
            {

                var before                    = ExactTotal();

                period.EnergyToPay           += Energy;
                period.ChargingMinutesToPay  += ChargingMinutes;
                period.IdleMinutesToPay      += IdleMinutes;

                var after                     = ExactTotal();

                period.EnergyToPay           -= Energy;
                period.ChargingMinutesToPay  -= ChargingMinutes;
                period.IdleMinutesToPay      -= IdleMinutes;

                foreach (var (maximum, was, would) in new[] {
                                                          (maxCost.ExcludingTaxes, before.ExcludingTaxes, after.ExcludingTaxes),
                                                          (maxCost.IncludingTaxes, before.IncludingTaxes, after.IncludingTaxes)
                                                      })
                {
                    if (maximum.HasValue && would >= maximum)
                    {

                        IsMaximumReached = true;

                        share = Math.Min(
                                    share,
                                    would > was
                                        ? Math.Clamp((maximum.Value - was!.Value) / (would.Value - was.Value), 0, 1)
                                        : 0
                                );

                    }
                }

            }

            period.EnergyToPay           += Energy          * share;
            period.ChargingMinutesToPay  += ChargingMinutes * share;
            period.IdleMinutesToPay      += IdleMinutes     * share;

        }

        #endregion

        #region (private) UsePricesFor(Moment, Start)

        /// <summary>
        /// The first price of each list whose conditions are met (I12.FR.33, I12.FR.34). When these
        /// are others than before, another charging period begins (I12.FR.35, I12.FR.36).
        /// </summary>
        private void UsePricesFor(Moment          Moment,
                                  DateTimeOffset  Start)
        {

            var energyPrice        = Tariff?.Energy?.      Prices.FirstOrDefault(price => Applies(price.Conditions, Moment));
            var chargingTimePrice  = Tariff?.ChargingTime?.Prices.FirstOrDefault(price => Applies(price.Conditions, Moment));
            var idleTimePrice      = Tariff?.IdleTime?.    Prices.FirstOrDefault(price => Applies(price.Conditions, Moment));

            if (periods.Count > 0)
            {

                if (periods[^1].Uses(Tariff, energyPrice, chargingTimePrice, idleTimePrice))
                    return;

                // Nothing has happened in it.
                if (periods[^1].IsEmpty)
                {
                    Start = periods[^1].Start;
                    periods.RemoveAt(periods.Count - 1);
                }

            }

            periods.Add(new Period(Start, Tariff, energyPrice, chargingTimePrice, idleTimePrice));

        }

        #endregion

        #region (private) MomentAt(Timestamp, Energy, Since)

        /// <param name="Since">How long it is since the last thing that was counted.</param>
        /// <param name="IsOver">Whether this is over, and everything about it is known.</param>
        private Moment MomentAt(DateTimeOffset  Timestamp,
                                Decimal         Energy,
                                TimeSpan        Since    = default,
                                Boolean         IsOver   = false)

            => new (
                   TimeZoneInfo.ConvertTime(Timestamp, timeZone).DateTime,
                   Energy,
                   power,
                   current,
                   chargingTime + idleTime + Since,
                   chargingTime + (isCharging ? Since         : TimeSpan.Zero),
                   isCharging   ? TimeSpan.Zero : idleSince + Since,
                   IsOver
               );

        #endregion

        #region (private) Applies(Conditions, Moment)

        /// <summary>
        /// Whether all the conditions of a price are met.
        /// </summary>
        private Boolean Applies(TariffConditions?  Conditions,
                                Moment             Moment)
        {

            if (Conditions is null)
                return true;

            if (Conditions.EVSEKind.HasValue           && Conditions.EVSEKind != evseKind ||
                Conditions.PaymentBrand       is not null && !String.Equals(Conditions.PaymentBrand,       paymentBrand,       StringComparison.OrdinalIgnoreCase) ||
                Conditions.PaymentRecognition is not null && !String.Equals(Conditions.PaymentRecognition, paymentRecognition, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var today  = DateOnly.FromDateTime(Moment.LocalTime);
            var time   = TimeOnly.FromDateTime(Moment.LocalTime);

            if (today <  Conditions.ValidFrom ||
                today >= Conditions.ValidTo)
            {
                return false;
            }

            var start  = Conditions.StartTimeOfDay ?? TimeOnly.MinValue;
            var end    = Conditions.EndTimeOfDay   ?? TimeOnly.MinValue;   // 00:00 is the end of the day.
            var day    = today.DayOfWeek;

            if (end > start || end == TimeOnly.MinValue)
            {
                if (time < start || end != TimeOnly.MinValue && time >= end)
                    return false;
            }

            // It lasts into the next day: "Friday, 22:00 to 06:00" includes the morning of Saturday.
            else if (time < end)
                day    = today.AddDays(-1).DayOfWeek;

            else if (time < start)
                return false;

            if (Conditions.DaysOfWeek.Any() && !Conditions.DaysOfWeek.Contains(day))
                return false;

            if (!IsWithin(Moment.Time,          Conditions.MinTime,          Conditions.MaxTime)         ||
                !IsWithin(Moment.ChargingTime,  Conditions.MinChargingTime,  Conditions.MaxChargingTime) ||
                !IsWithin(Moment.IdleTime,      Conditions.MinIdleTime,      Conditions.MaxIdleTime)     ||
                !IsWithin(Moment.Energy,        Conditions.MinEnergy?.Value, Conditions.MaxEnergy?.Value))
            {
                return false;
            }

            return IsKnownToBeWithin("power",   Moment, Moment.Power,   Conditions.MinPower?.  Value, Conditions.MaxPower?.  Value) &&
                   IsKnownToBeWithin("current", Moment, Moment.Current, Conditions.MinCurrent?.Value, Conditions.MaxCurrent?.Value);

        }


        private static Boolean IsWithin(TimeSpan   Value,
                                        TimeSpan?  Min,
                                        TimeSpan?  Max)

            => !(Value < Min) && !(Value >= Max);


        /// <summary>
        /// Min is closest to zero, and max is furthest from it: both are negative for an EV that discharges.
        /// </summary>
        private static Boolean IsWithin(Decimal   Value,
                                        Decimal?  Min,
                                        Decimal?  Max)

            => Min < 0 || Max < 0
                   ? Value < 0 && !(-Value < -Min) && !(-Value >= -Max)
                   : !(Value < Min) && !(Value >= Max);


        private Boolean IsKnownToBeWithin(String    Name,
                                          Moment    Moment,
                                          Decimal?  Value,
                                          Decimal?  Min,
                                          Decimal?  Max)
        {

            if (Min is null && Max is null)
                return true;

            // Who does not charge, has none.
            Value ??= isCharging ? null : 0;

            if (Value.HasValue)
                return IsWithin(Value.Value, Min, Max);

            // While it goes on, this may become known.
            if (Moment.IsOver)
                Failure ??= $"The price depends on the {Name}, which is unknown!";

            return false;

        }

        #endregion

        #region (private) CutsWithin(From, Duration, Before, Consumed)

        /// <summary>
        /// When another price may begin, as shares of the duration: at a time of day, after a
        /// certain time, or with a certain energy. Only power and current come without warning.
        /// </summary>
        private IEnumerable<Decimal> CutsWithin(DateTimeOffset  From,
                                                TimeSpan        Duration,
                                                Decimal         Before,
                                                Decimal         Consumed)
        {

            var conditions = new[] {
                                 Tariff?.Energy?.      Prices.Select(price => price.Conditions),
                                 Tariff?.ChargingTime?.Prices.Select(price => price.Conditions),
                                 Tariff?.IdleTime?.    Prices.Select(price => price.Conditions)
                             }.
                             Where     (list      => list is not null).
                             SelectMany(list      => list!).
                             OfType<TariffConditions>().
                             ToArray();

            var cuts       = new List<Decimal>();

            void After(TimeSpan? Time)
            {
                if (Time > TimeSpan.Zero && Time < Duration)
                    cuts.Add((Decimal) Time.Value.Ticks / Duration.Ticks);
            }

            foreach (var condition in conditions)
            {

                After(condition.MinTime - chargingTime - idleTime);
                After(condition.MaxTime - chargingTime - idleTime);

                if (isCharging)
                {
                    After(condition.MinChargingTime - chargingTime);
                    After(condition.MaxChargingTime - chargingTime);
                }
                else
                {
                    After(condition.MinIdleTime     - idleSince);
                    After(condition.MaxIdleTime     - idleSince);
                }

                if (Consumed != 0)
                    foreach (var limit in new[] { condition.MinEnergy?.Value, condition.MaxEnergy?.Value })
                        if ((limit - Before) / Consumed is Decimal share && share > 0 && share < 1)
                            cuts.Add(share);

            }

            if (Duration > TimeSpan.Zero && conditions.Any(HasACalendar))
                foreach (var change in ChangesOfTheDay(From, From + Duration, conditions))
                    After(change - From);

            return cuts;

        }


        private static Boolean HasACalendar(TariffConditions Conditions)

            => Conditions.ValidFrom.     HasValue ||
               Conditions.ValidTo.       HasValue ||
               Conditions.StartTimeOfDay.HasValue ||
               Conditions.EndTimeOfDay.  HasValue ||
               Conditions.DaysOfWeek.    Any();


        /// <summary>
        /// Midnight, the times of day of the conditions, and when daylight saving time begins or
        /// ends. A time that comes twice that day is there twice (I12.FR.37).
        /// </summary>
        private IEnumerable<DateTimeOffset> ChangesOfTheDay(DateTimeOffset                 From,
                                                            DateTimeOffset                 To,
                                                            IEnumerable<TariffConditions>  Conditions)
        {

            var times  = Conditions.SelectMany(condition => new[] { condition.StartTimeOfDay, condition.EndTimeOfDay }).
                                    OfType<TimeOnly>().
                                    Append    (TimeOnly.MinValue).
                                    Distinct  ().
                                    ToArray   ();

            var last   = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(To, timeZone).DateTime);

            for (var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(From, timeZone).DateTime); day <= last; day = day.AddDays(1))
                foreach (var time in times)
                {

                    var local = day.ToDateTime(time);

                    if (timeZone.IsInvalidTime(local))
                        continue;

                    foreach (var offset in timeZone.IsAmbiguousTime(local)
                                               ? timeZone.GetAmbiguousTimeOffsets(local)
                                               : [ timeZone.GetUtcOffset(local) ])
                    {
                        yield return new DateTimeOffset(local, offset);
                    }

                }

            for (var from = From; from < To; from += TimeSpan.FromDays(1))
            {

                var earlier = from;
                var later   = from + TimeSpan.FromDays(1) < To ? from + TimeSpan.FromDays(1) : To;

                if (timeZone.GetUtcOffset(earlier) == timeZone.GetUtcOffset(later))
                    continue;

                while (later - earlier > TimeSpan.FromTicks(1))
                {

                    var middle = earlier + (later - earlier) / 2;

                    if (timeZone.GetUtcOffset(middle) == timeZone.GetUtcOffset(from))
                        earlier = middle;
                    else
                        later   = middle;

                }

                yield return later;

            }

        }

        #endregion

        #region (private) CostsSoFar(Tariff) / ExactTotal()

        private IEnumerable<Tariff> Tariffs
            => periods.Select(period => period.Tariff).Append(Tariff).OfType<Tariff>().Distinct(ReferenceEqualityComparer.Instance).Cast<Tariff>();


        /// <summary>
        /// The sum of something in all periods, each with the taxes of its own tariff.
        /// </summary>
        private Price? CostOf(Func<Tariff, IEnumerable<TaxRate>?>  TaxRatesOf,
                              Func<Period, Decimal>                AmountOf,
                              Boolean                              IsExact)
        {

            var taxed      = Tariffs.Where(tariff => TaxRatesOf(tariff) is not null).ToArray();

            // What the tariff has no price for, is no part of the costs.
            if (taxed.Length == 0)
                return null;

            var excluding  = 0m;
            var including  = 0m;

            foreach (var period in periods)
            {

                if (period.Tariff is null || TaxRatesOf(period.Tariff) is not IEnumerable<TaxRate> taxRates)
                    continue;

                var amount  = AmountOf(period);
                excluding  += amount;
                including  += amount * TaxFactor(taxRates);

            }

            return IsExact
                       ? new Price(excluding, including)
                       : new Price(Rounded(excluding), Rounded(including), taxed.SelectMany(tariff => TaxRatesOf(tariff)!));

        }

        private Price? FixedCostOf(Decimal?               Amount,
                                   IEnumerable<TaxRate>?  TaxRates,
                                   Boolean                IsExact)

            => Amount is null
                   ? null
                   : IsExact
                         ? new Price(Amount, Amount * TaxFactor(TaxRates ?? []))
                         : new Price(Rounded(Amount.Value), Rounded(Amount.Value * TaxFactor(TaxRates ?? [])), TaxRates);


        private Price? Fixed           (Boolean IsExact) => FixedCostOf(fixedPrice?.PriceFixed,            tariffAtTheStart?.FixedFee?.        TaxRates, IsExact);
        private Price? ReservationFixed(Boolean IsExact) => FixedCostOf(reservationFixedPrice?.PriceFixed, tariffAtTheStart?.ReservationFixed?.TaxRates, IsExact);
        private Price? ReservationTime (Boolean IsExact) => FixedCostOf(reservationTimePrice?.PriceMinute * (Decimal?) reservationTime?.Ticks / TimeSpan.TicksPerMinute,
                                                                        tariffAtTheStart?.ReservationTime?.TaxRates, IsExact);

        private Price? Energy          (Boolean IsExact) => CostOf(tariff => tariff.Energy?.      TaxRates, period => period.EnergyToPay / 1000    * (period.EnergyPrice?.      PriceKWh    ?? 0), IsExact);
        private Price? ChargingTime    (Boolean IsExact) => CostOf(tariff => tariff.ChargingTime?.TaxRates, period => period.ChargingMinutesToPay  * (period.ChargingTimePrice?.PriceMinute ?? 0), IsExact);
        private Price? IdleTime        (Boolean IsExact) => CostOf(tariff => tariff.IdleTime?.    TaxRates, period => period.IdleMinutesToPay      * (period.IdleTimePrice?.    PriceMinute ?? 0), IsExact);


        private Price ExactTotal()
            => Sum([ Fixed(true), Energy(true), ChargingTime(true), IdleTime(true), ReservationTime(true), ReservationFixed(true) ]);


        private TotalCost CostsSoFar(Tariff Tariff)
        {

            var fixedCost         = Fixed           (false);
            var energyCost        = Energy          (false);
            var chargingTimeCost  = ChargingTime    (false);
            var idleTimeCost      = IdleTime        (false);
            var reservationTime   = ReservationTime (false);
            var reservationFixed  = ReservationFixed(false);

            return new TotalCost(
                       Tariff.Currency,
                       IsMaximumReached
                           ? TariffCosts.MaxCost
                           : TariffCosts.NormalCost,
                       // I12.FR.17
                       Sum([ fixedCost, energyCost, chargingTimeCost, idleTimeCost, reservationTime, reservationFixed ]),
                       fixedCost,
                       energyCost,
                       chargingTimeCost,
                       idleTimeCost,
                       reservationTime,
                       reservationFixed
                   );

        }


        private static Price Sum(IEnumerable<Price?> Prices)

            => new (
                   Prices.Sum(price => price?.ExcludingTaxes ?? 0),
                   Prices.Sum(price => price?.IncludingTaxes ?? 0)
               );

        #endregion

        #region (private) ToChargingPeriod(Period)

        private static ChargingPeriod ToChargingPeriod(Period Period)
        {

            var tariff      = Period.Tariff;
            var dimensions  = new List<CostDimension>();

            void Add(Boolean IsRelevant, CostDimensions Type, Decimal? Volume)
            {
                if (IsRelevant && Volume.HasValue)
                    dimensions.Add(new CostDimension(Type, Rounded(Volume.Value)));
            }

            Boolean DependsOn(Func<TariffConditions, Boolean> Condition)

                => tariff?.Energy?.      Prices.Any(price => price.Conditions is not null && Condition(price.Conditions)) == true ||
                   tariff?.ChargingTime?.Prices.Any(price => price.Conditions is not null && Condition(price.Conditions)) == true ||
                   tariff?.IdleTime?.    Prices.Any(price => price.Conditions is not null && Condition(price.Conditions)) == true;

            var hasPower    = DependsOn(conditions => conditions.MinPower.  HasValue || conditions.MaxPower.  HasValue);
            var hasCurrent  = DependsOn(conditions => conditions.MinCurrent.HasValue || conditions.MaxCurrent.HasValue);

            Add(tariff?.Energy       is not null, CostDimensions.Energy,        Period.Energy);
            Add(tariff?.ChargingTime is not null, CostDimensions.ChargingTime,  (Decimal) Period.ChargingTime.Ticks / TimeSpan.TicksPerSecond);
            Add(tariff?.IdleTime     is not null, CostDimensions.IdleTime,      (Decimal) Period.IdleTime.    Ticks / TimeSpan.TicksPerSecond);
            Add(hasPower,                         CostDimensions.MinPower,      Period.MinPower);
            Add(hasPower,                         CostDimensions.MaxPower,      Period.MaxPower);
            Add(hasCurrent,                       CostDimensions.MinCurrent,    Period.MinCurrent);
            Add(hasCurrent,                       CostDimensions.MaxCurrent,    Period.MaxCurrent);

            return new ChargingPeriod(
                       Period.Start,
                       dimensions,
                       tariff?.Id   // I12.FR.04
                   );

        }

        #endregion

        #region (private static) Rounded(Value)

        /// <summary>
        /// Without any zeros at the end.
        /// </summary>
        private static Decimal Rounded(Decimal Value)
            => Math.Round(Value, decimals) / 1.0000000000000000000000000000m;

        #endregion

        #region (private static) TaxFactor(TaxRates) / Complete(Price) / IsBelow(Total, Price) / Lower(...) / Higher(...)

        /// <summary>
        /// Taxes of the same stack level are added, and the taxes of the next level are paid on
        /// top of them (I12.FR.13).
        /// </summary>
        private static Decimal TaxFactor(IEnumerable<TaxRate> TaxRates)

            => TaxRates.GroupBy  (taxRate => taxRate.Stack ?? 0).
                        Aggregate(1m, (factor, level) => factor * (1 + level.Sum(taxRate => taxRate.Tax.Value) / 100));


        /// <summary>
        /// A price with and without its taxes, whichever of both was given.
        /// </summary>
        private static Price Complete(Price Price)
        {

            var factor = TaxFactor(Price.TaxRates);

            return new Price(
                       Price.ExcludingTaxes ?? Rounded((Price.IncludingTaxes ?? 0) / factor),
                       Price.IncludingTaxes ?? Rounded((Price.ExcludingTaxes ?? 0) * factor),
                       Price.TaxRates
                   );

        }

        private static Boolean IsBelow(Price  Total,
                                       Price  Limit)

            => Total.ExcludingTaxes < Limit.ExcludingTaxes ||
               Total.IncludingTaxes < Limit.IncludingTaxes;


        private static Decimal? Lower (Decimal? One, Decimal? TheOther)
            => One is null || TheOther < One ? TheOther : One;

        private static Decimal? Higher(Decimal? One, Decimal? TheOther)
            => One is null || TheOther > One ? TheOther : One;

        #endregion

    }

}
