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

namespace cloud.charging.open.protocols.OCPP
{

    #region (record) ChargingPlanPeriod / PlannedLimit / ChargingSupply

    /// <summary>
    /// A period of a charging plan.
    /// </summary>
    /// <param name="Start">When it begins, since the plan began. It ends when the next one begins.</param>
    /// <param name="Limit">The most power, or the most current per phase. Null where the plan leaves this to somebody else.</param>
    /// <param name="Phases">The number of phases to use at most, where the plan says so.</param>
    /// <param name="OperationMode">The operation mode, where the plan says so.</param>
    public sealed record ChargingPlanPeriod(TimeSpan  Start,
                                            Decimal?  Limit,
                                            Byte?     Phases          = null,
                                            String?   OperationMode   = null);


    /// <summary>
    /// What several charging plans allow together at one moment.
    /// </summary>
    /// <param name="Limit">The most power, or the most current per phase.</param>
    /// <param name="Phases">The number of phases in use, or 0 for direct current.</param>
    /// <param name="OperationMode">The operation mode, where the plan of the transaction says so.</param>
    public sealed record PlannedLimit(Decimal   Limit,
                                      Byte      Phases,
                                      String?   OperationMode   = null);


    /// <summary>
    /// What an EVSE is connected to: what is needed to turn a power into a current, and back.
    /// </summary>
    /// <param name="Phases">The number of alternating current phases, or 0 for direct current.</param>
    /// <param name="Voltage">The nominal voltage of a phase, or of the direct current.</param>
    /// <param name="MaxPower">The most power the EVSE can provide.</param>
    public sealed record ChargingSupply(Byte     Phases,
                                        Decimal  Voltage,
                                        Decimal  MaxPower)
    {

        /// <summary>
        /// The nominal voltage of a phase in most of the world.
        /// </summary>
        public const Decimal ACVoltage  = 230;

        /// <summary>
        /// The nominal voltage of a direct current EVSE. No plan for one should ask for amperes.
        /// </summary>
        public const Decimal DCVoltage  = 400;

        /// <summary>
        /// The most power, or the most current per phase, the EVSE can provide.
        /// </summary>
        /// <param name="InWatts">Whether to say this as a power.</param>
        /// <param name="PhasesInUse">The phases in use, where these are not all there are.</param>
        public Decimal MaxLimit(Boolean  InWatts,
                                Byte?    PhasesInUse   = null)

            => Convert(MaxPower, true, InWatts, Phases, PhasesInUse ?? Phases);


        /// <summary>
        /// Turn a power into a current per phase, or back (OCPP 2.1, K01.FR.49 - K01.FR.51).
        /// </summary>
        /// <remarks>
        /// A power is meant for a number of phases, 3 where nobody says so, and becomes less where
        /// fewer are in use: the current of each of them stays the same.
        /// </remarks>
        /// <param name="Limit">The limit.</param>
        /// <param name="FromWatts">Whether it is a power now.</param>
        /// <param name="ToWatts">Whether it shall be one.</param>
        /// <param name="PhasesOfTheLimit">The phases a power is meant for.</param>
        /// <param name="PhasesInUse">The phases a current flows through.</param>
        public Decimal Convert(Decimal  Limit,
                               Boolean  FromWatts,
                               Boolean  ToWatts,
                               Byte?    PhasesOfTheLimit,
                               Byte     PhasesInUse)
        {

            if (Phases == 0)
                return FromWatts == ToWatts
                           ? Limit
                           : FromWatts
                                 ? Limit / Voltage
                                 : Limit * Voltage;

            var meantFor  = Math.Max(PhasesOfTheLimit ?? 3, (Byte) 1);
            var inUse     = Math.Clamp(PhasesInUse, (Byte) 1, Phases);

            return (FromWatts, ToWatts) switch {
                       (false, false)  => Limit,
                       (false, true)   => Limit * (Voltage * inUse),
                       (true,  false)  => Limit / (Voltage * meantFor),
                       (true,  true)   => meantFor == inUse
                                              ? Limit
                                              : Limit * inUse / meantFor
                   };

        }

    }

    #endregion


    #region (class) ChargingPlan

    /// <summary>
    /// A charging profile as a plan: which limit it sets at which time. This is the same for all
    /// versions of OCPP, and knows nothing about messages.
    /// </summary>
    /// <param name="Id">The identification of the charging profile.</param>
    /// <param name="StackLevel">Where more than one plan of a kind has something to say, the highest one is right.</param>
    /// <param name="InWatts">Whether its limits are a power. Otherwise they are a current per phase.</param>
    /// <param name="Periods">Its periods.</param>
    public sealed class ChargingPlan(Int64                              Id,
                                     UInt32                             StackLevel,
                                     Boolean                            InWatts,
                                     IReadOnlyList<ChargingPlanPeriod>  Periods)
    {

        #region Data

        // The clocks may be changed twice within this time, but not within a month.
        private static readonly TimeSpan farAway = TimeSpan.FromDays(30);

        #endregion

        #region Properties

        /// <summary>
        /// The identification of the charging profile.
        /// </summary>
        public Int64                              Id            { get; }       = Id;

        /// <summary>
        /// Where more than one plan of a kind has something to say, the highest one is right.
        /// </summary>
        public UInt32                             StackLevel    { get; }       = StackLevel;

        /// <summary>
        /// Whether its limits are a power. Otherwise they are a current per phase.
        /// </summary>
        public Boolean                            InWatts       { get; }       = InWatts;

        /// <summary>
        /// Its periods. Where the next one begins before this one it is as if this one were not there,
        /// which can happen to random delays (OCPP 2.1, K01.FR.96).
        /// </summary>
        public IReadOnlyList<ChargingPlanPeriod>  Periods       { get; }       = Periods;

        /// <summary>
        /// When the plan begins. Null for one that always has.
        /// </summary>
        public DateTimeOffset?                    Start         { get; init; }

        /// <summary>
        /// How long it lasts. Null for as long as nobody says otherwise.
        /// </summary>
        public TimeSpan?                          Duration      { get; init; }

        /// <summary>
        /// After which time it begins again. Null for never.
        /// </summary>
        public TimeSpan?                          Recurrence    { get; init; }

        /// <summary>
        /// Before this time it does not count.
        /// </summary>
        public DateTimeOffset?                    ValidFrom     { get; init; }

        /// <summary>
        /// From this time on it does not count any more.
        /// </summary>
        public DateTimeOffset?                    ValidTo       { get; init; }

        /// <summary>
        /// No limit is higher than this one, whatever the periods say.
        /// </summary>
        public Decimal?                           Cap           { get; init; }

        /// <summary>
        /// Where the start is a local time, and the plan follows the local clock: how far this is ahead
        /// of the universal time at a given moment (OCPP 2.1, K01.FR.90, K01.FR.91).
        /// </summary>
        public Func<DateTimeOffset, TimeSpan>?    LocalClock    { get; init; }

        #endregion


        #region (private) ElapsedAt(Time)

        /// <summary>
        /// How long the plan runs already at the given time: negative before it begins. With a
        /// recurrence this is since it began last.
        /// </summary>
        private TimeSpan ElapsedAt(DateTimeOffset Time)
        {

            if (!Start.HasValue)
                return TimeSpan.Zero;

            var elapsed = LocalClock is null
                              ? Time - Start.Value
                              // Whatever time zone there is, it does not count.
                              : Time.UtcDateTime + LocalClock(Time) - DateTime.SpecifyKind(Start.Value.DateTime, DateTimeKind.Utc);

            return elapsed > TimeSpan.Zero && Recurrence is TimeSpan recurrence && recurrence > TimeSpan.Zero
                       ? TimeSpan.FromTicks(elapsed.Ticks % recurrence.Ticks)
                       : elapsed;

        }

        #endregion

        #region At(Time)

        /// <summary>
        /// The period of the given time, or null where the plan has nothing to say about it.
        /// </summary>
        public ChargingPlanPeriod? At(DateTimeOffset Time)
        {

            if (Time < ValidFrom || Time >= ValidTo)
                return null;

            var elapsed = ElapsedAt(Time);

            if (elapsed < TimeSpan.Zero || elapsed >= Duration)
                return null;

            var period  = Periods.LastOrDefault(period => period.Start <= elapsed);

            return period?.Limit > Cap
                       ? period with { Limit = Cap }
                       : period;

        }

        #endregion

        #region NextChangeAfter(Time)

        /// <summary>
        /// Before this time the plan says nothing new. It need not do so then. Null for never.
        /// </summary>
        public DateTimeOffset? NextChangeAfter(DateTimeOffset Time)
        {

            var changes = new List<DateTimeOffset>();

            if (ValidFrom > Time)
                changes.Add(ValidFrom.Value);

            if (ValidTo   > Time)
                changes.Add(ValidTo.  Value);

            if (Start.HasValue)
            {

                var elapsed     = ElapsedAt(Time);
                var boundaries  = new[] { TimeSpan.Zero, Duration, Recurrence }.
                                      OfType<TimeSpan>().
                                      Concat(Periods.Select(period => period.Start)).
                                      Where (boundary => boundary > elapsed).
                                      ToArray();

                if (boundaries.Length > 0)
                    changes.Add(Later(Time, boundaries.Min() - elapsed));

                // The local clock may be changed before that.
                else if (LocalClock is not null && Recurrence.HasValue)
                    changes.Add(Later(Time, farAway));

            }

            return changes.Count > 0
                       ? changes.Min()
                       : null;

        }


        /// <summary>
        /// The time after the given one, or when the local clock is changed in between.
        /// </summary>
        private DateTimeOffset Later(DateTimeOffset  Time,
                                     TimeSpan        After)
        {

            if (LocalClock is null)
                return Time + After;

            var before  = Time;
            var after   = Time + (After < farAway ? After : farAway);
            var offset  = LocalClock(before);

            if (LocalClock(after) == offset)
                return after;

            while (after - before > TimeSpan.FromSeconds(1))
            {

                var between = before + (after - before) / 2;

                if (LocalClock(between) == offset)
                    before  = between;
                else
                    after   = between;

            }

            // Clocks are changed at a full second.
            return new DateTimeOffset(after.Ticks - after.Ticks % TimeSpan.TicksPerSecond, after.Offset);

        }

        #endregion

    }

    #endregion

    #region (class) ChargingPlans

    /// <summary>
    /// All charging plans that have something to say about an EVSE, or about a whole charging station.
    /// </summary>
    /// <param name="Purposes">Of every purpose the lowest limit counts. A purpose may have alternatives, as the profile of a transaction and the default one: the first one with something to say is right.</param>
    /// <param name="Additional">What there is on top, as with a local generation of power.</param>
    public sealed class ChargingPlans(IReadOnlyList<IReadOnlyList<IReadOnlyCollection<ChargingPlan>>>  Purposes,
                                      IReadOnlyList<IReadOnlyCollection<ChargingPlan>>?                Additional   = null)
    {

        #region Properties

        /// <summary>
        /// Of every purpose the lowest limit counts, and of its alternatives the first one with
        /// something to say.
        /// </summary>
        public IReadOnlyList<IReadOnlyList<IReadOnlyCollection<ChargingPlan>>>  Purposes      { get; } = Purposes;

        /// <summary>
        /// What there is on top.
        /// </summary>
        public IReadOnlyList<IReadOnlyCollection<ChargingPlan>>                 Additional    { get; } = Additional ?? [];

        #endregion

        #region (static) Leading(Plans, Time)

        /// <summary>
        /// Of all plans with something to say about the given time the one with the highest stack level.
        /// </summary>
        public static (ChargingPlan Plan, ChargingPlanPeriod Period)? Leading(IEnumerable<ChargingPlan>  Plans,
                                                                              DateTimeOffset             Time)
        {

            foreach (var plan in Plans.OrderByDescending(plan => plan.StackLevel))
                if (plan.At(Time) is ChargingPlanPeriod period)
                    return (plan, period);

            return null;

        }

        #endregion

        #region LimitAt(Time, InWatts, Supply)

        /// <summary>
        /// What is allowed at the given time (OCPP 2.1, SC.01, K01.FR.140), and never more than the
        /// supply can provide.
        /// </summary>
        /// <param name="Time">The time.</param>
        /// <param name="InWatts">Whether to say this as a power. Otherwise this is a current per phase.</param>
        /// <param name="Supply">What the EVSE is connected to.</param>
        public PlannedLimit LimitAt(DateTimeOffset  Time,
                                    Boolean         InWatts,
                                    ChargingSupply  Supply)
        {

            var leading     = Purposes.Select(alternatives => alternatives.Select        (plans => Leading(plans, Time)).
                                                                           FirstOrDefault(found => found.HasValue)).
                                       ToArray();

            var all         = leading.OfType<(ChargingPlan Plan, ChargingPlanPeriod Period)>().ToArray();

            var phases      = all.Select(one => one.Period.Phases).Min();
            var inUse       = Math.Min(phases ?? Supply.Phases, Supply.Phases);

            Decimal? AsAsked((ChargingPlan Plan, ChargingPlanPeriod Period) One)

                => One.Period.Limit is Decimal limit
                       ? Supply.Convert(limit, One.Plan.InWatts, InWatts, One.Period.Phases, inUse)
                       : null;

            var limit       = all.Select(AsAsked).Min();
            var most        = Supply.MaxLimit(InWatts, inUse);

            if (limit.HasValue)
                foreach (var plans in Additional)
                    if (Leading(plans, Time) is (ChargingPlan, ChargingPlanPeriod) additional)
                        limit += AsAsked(additional) ?? 0;

            return new PlannedLimit(
                       limit < most ? limit.Value : most,
                       inUse,
                       leading.FirstOrDefault()?.Period.OperationMode
                   );

        }

        #endregion

        #region NextChangeAfter(Time)

        /// <summary>
        /// Before this time nothing changes. Null for never.
        /// </summary>
        public DateTimeOffset? NextChangeAfter(DateTimeOffset Time)

            => Purposes.SelectMany(alternatives => alternatives).
                        SelectMany(plans        => plans).
                        Concat    (Additional.SelectMany(plans => plans)).
                        Select    (plan         => plan.NextChangeAfter(Time)).
                        Min();

        #endregion

        #region (static) Composite(From, Duration, LimitAt, NextChangeAfter)

        /// <summary>
        /// The periods of a composite schedule: a new one wherever the limit changes.
        /// </summary>
        /// <param name="From">When it begins.</param>
        /// <param name="Duration">How long it is.</param>
        /// <param name="LimitAt">The limit at a given time.</param>
        /// <param name="NextChangeAfter">When this may be another one.</param>
        public static IReadOnlyList<ChargingPlanPeriod> Composite(DateTimeOffset                          From,
                                                                  TimeSpan                                Duration,
                                                                  Func<DateTimeOffset, PlannedLimit>      LimitAt,
                                                                  Func<DateTimeOffset, DateTimeOffset?>   NextChangeAfter)
        {

            var periods  = new List<ChargingPlanPeriod>();
            var end      = From + Duration;

            for (DateTimeOffset? time = From; time < end || periods.Count == 0; time = NextChangeAfter(time!.Value))
            {

                var limit   = LimitAt(time!.Value);
                var period  = new ChargingPlanPeriod(time.Value - From, limit.Limit, limit.Phases, limit.OperationMode);

                if (periods.Count == 0 || periods[^1] with { Start = period.Start } != period)
                    periods.Add(period);

            }

            return periods;

        }

        #endregion

        #region (static) Rounded(Periods, Duration)

        /// <summary>
        /// The periods as they can be sent: they begin at a full second, and their limits have one
        /// digit after the decimal point, and are never higher than before.
        /// </summary>
        /// <param name="Periods">The periods.</param>
        /// <param name="Duration">How long all of them are together.</param>
        public static IReadOnlyList<ChargingPlanPeriod> Rounded(IEnumerable<ChargingPlanPeriod>  Periods,
                                                                TimeSpan                         Duration)
        {

            var rounded = new List<ChargingPlanPeriod>();

            foreach (var period in Periods)
            {

                var next = period with {
                               Start = TimeSpan.FromSeconds(Math.Round(period.Start.TotalSeconds)),
                               Limit = period.Limit.HasValue
                                           ? Math.Floor(period.Limit.Value * 10) / 10
                                           : null
                           };

                if (next.Start >= Duration && rounded.Count > 0)
                    break;

                // Of two within the same second the last one stays.
                if (rounded.Count > 0 && rounded[^1].Start == next.Start)
                    rounded.RemoveAt(rounded.Count - 1);

                if (rounded.Count == 0 || rounded[^1] with { Start = next.Start } != next)
                    rounded.Add(next);

            }

            return rounded;

        }

        #endregion

        #region (static) Share(Total, Wanted)

        /// <summary>
        /// Share a power among all that want some: whoever wants less than an equal share gets it,
        /// and the others share what is left.
        /// </summary>
        /// <param name="Total">The power there is.</param>
        /// <param name="Wanted">What everybody wants.</param>
        /// <returns>What everybody gets, and what nobody wants.</returns>
        public static (IReadOnlyDictionary<TId, Decimal> Shares, Decimal Left) Share<TId>(Decimal                            Total,
                                                                                          IReadOnlyDictionary<TId, Decimal>  Wanted)

            where TId : notnull

        {

            var shares  = new Dictionary<TId, Decimal>();
            var left    = Total;

            foreach (var (id, power) in Wanted.OrderBy(one => one.Value))
            {
                shares[id]  = Math.Min(power, left / (Wanted.Count - shares.Count));
                left       -= shares[id];
            }

            return (shares, left);

        }

        #endregion

    }

    #endregion

}
