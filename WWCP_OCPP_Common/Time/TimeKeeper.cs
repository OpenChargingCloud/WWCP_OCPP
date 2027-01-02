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

using System.Diagnostics;
using System.Security.Cryptography;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod.DNS;
using org.GraphDefined.Vanaheimr.Norn.Monitoring;
using org.GraphDefined.Vanaheimr.Norn.NTP;
using org.GraphDefined.Vanaheimr.Norn.NTS;
using org.GraphDefined.Vanaheimr.Norn.TimeSync;

#endregion

namespace cloud.charging.open.protocols.OCPP
{

    /// <summary>
    /// Keeps the clock of a node right: by time servers, by the time the CSMS tells, or not at all.
    /// </summary>
    /// <remarks>
    /// The sources are tried in their order, and one that has nothing to say gives way to the next:
    /// with "NTP,Heartbeat" the time of the CSMS counts until the time servers have answered for the
    /// first time, and again when they do no longer.
    ///
    /// Only the first group of time servers sets the clock, the legal one if there is one. What the
    /// others say is known, and told to whoever asks.
    /// </remarks>
    public sealed class TimeKeeper : IDisposable
    {

        #region Data

        public const String  NTP             = "NTP";
        public const String  Heartbeat       = "Heartbeat";
        public const String  RealTimeClock   = "RealTimeClock";

        /// <summary>
        /// What a node can take its time from.
        /// </summary>
        public static readonly IReadOnlyList<String> KnownSources = [ Heartbeat, NTP, RealTimeClock ];

        // A CSMS that is there says at least once a day what time it is (G02.FR.07).
        private static readonly TimeSpan  atLeastOnceADay  = TimeSpan.FromHours(25);

        private static readonly TimeSpan  tryAgainAfter    = TimeSpan.FromMinutes(1);

        private readonly DNSClient                      dnsClient;
        private readonly Func<TimeSpan, String, Task>   clockWasSet;
        private readonly SemaphoreSlim                  oneAtATime   = new (1, 1);
        private readonly CancellationTokenSource        isOver       = new ();
        private readonly Lock                           sourcesLock  = new ();
        private readonly List<ITimer>                   timers       = [];
        private          IReadOnlyList<String>          sources      = [ NTP, Heartbeat ];
        private          DateTimeOffset?                heardFromTheCSMS;
        private          Int32                          asked;

        // How far a clock nobody sets drifts at most: 15 microseconds per second (RFC 5905, PHI).
        private const    Double                         driftPerSecond  = 15e-6;

        private          NTSServer?                     served;
        private          FollowedServer?                followed;

        private sealed record FollowedServer(Byte                 Stratum,
                                             ReferenceIdentifier  ReferenceIdentifier,
                                             TimeSpan             RootDelay,
                                             TimeSpan             RootDispersion,
                                             DateTimeOffset       At);

        #endregion

        #region Properties

        /// <summary>
        /// The clock.
        /// </summary>
        public SynchronizedClock                Clock                 { get; }

        /// <summary>
        /// The groups of time servers.
        /// </summary>
        public IReadOnlyList<TimeServerGroup>   Groups                { get; }

        /// <summary>
        /// The one that sets the clock.
        /// </summary>
        public TimeServerGroup?                 TheOneForTheClock
            => Groups.FirstOrDefault(group => group.IsLegal) ?? (Groups.Count > 0 ? Groups[0] : null);

        /// <summary>
        /// Where the time comes from, in the order in which the sources are tried.
        /// </summary>
        public IReadOnlyList<String>            Sources
        {

            get
                => sources;

            set
            {

                if (value.Count == 0 ||
                    value.Distinct().Count() < value.Count ||
                    value.Any(source => !AvailableSources.Contains(source)))
                {
                    throw new ArgumentException($"'{String.Join(',', value)}' are no time sources of this node!", nameof(value));
                }

                sources = [.. value];

            }

        }

        /// <summary>
        /// The sources there are here: without a time server there is no NTP.
        /// </summary>
        public IReadOnlyList<String>            AvailableSources
            => Groups.Count > 0
                   ? KnownSources
                   : [ Heartbeat, RealTimeClock ];

        /// <summary>
        /// What the time was set by last; null as long as nobody has.
        /// </summary>
        public String?                          SetBy                 { get; private set; }

        /// <summary>
        /// When the clock is set by more than this, the CSMS has to know. Null when it does not want to.
        /// </summary>
        public TimeSpan?                        ReportingThreshold    { get; set; } = TimeSpan.FromSeconds(20);

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Keep the given clock right.
        /// </summary>
        /// <param name="Clock">The clock.</param>
        /// <param name="DNSClient">Finds the time servers.</param>
        /// <param name="Groups">The groups of time servers.</param>
        /// <param name="ClockWasSet">Is told when the clock was set by more than the threshold: by how much, and by what source.</param>
        public TimeKeeper(SynchronizedClock             Clock,
                          DNSClient                     DNSClient,
                          IEnumerable<TimeServerGroup>  Groups,
                          Func<TimeSpan, String, Task>  ClockWasSet)
        {

            this.Clock        = Clock;
            this.dnsClient    = DNSClient;
            this.Groups       = [.. Groups];
            this.clockWasSet  = ClockWasSet;

            if (this.Groups.Count == 0)
                sources = [ Heartbeat ];

            var servers = this.Groups.SelectMany(group => group.Servers).Select(server => server.Id).ToArray();

            if (this.Groups.DistinctBy(group => group.Id, StringComparer.OrdinalIgnoreCase).Count() < this.Groups.Count ||
                servers.Distinct(StringComparer.OrdinalIgnoreCase).Count() < servers.Length)
            {
                throw new ArgumentException("Two groups, or two time servers, have the same name!", nameof(Groups));
            }

        }

        #endregion


        #region Start()

        /// <summary>
        /// Ask the time servers now, and from now on again and again.
        /// </summary>
        public void Start()
        {
            foreach (var group in Groups)
            {

                ITimer? timer = null;

                timer = Clock.CreateTimer(
                            async _ => {

                                try
                                {

                                    if (group.Enabled)
                                        await Ask(group, isOver.Token);

                                    // What nobody checks any more gets worse, and is over one day.
                                    else if (group == TheOneForTheClock)
                                        Describe();

                                    timer?.Change(UntilTheNextRound(group), System.Threading.Timeout.InfiniteTimeSpan);

                                }
                                catch (Exception e) when (e is OperationCanceledException or ObjectDisposedException)
                                { }
                                catch (Exception e)
                                {
                                    DebugX.LogException(e, $"The time servers of the group '{group.Id}'");
                                    timer?.Change(group.MinInterval, System.Threading.Timeout.InfiniteTimeSpan);
                                }

                            },
                            null,
                            System.Threading.Timeout.InfiniteTimeSpan,
                            System.Threading.Timeout.InfiniteTimeSpan
                        );

                lock (timers)
                    timers.Add(timer);

                timer.Change(TimeSpan.Zero, System.Threading.Timeout.InfiniteTimeSpan);

            }
        }


        /// <summary>
        /// Not all charging stations at the same time; and sooner when nobody has answered.
        /// </summary>
        private static TimeSpan UntilTheNextRound(TimeServerGroup Group)
        {

            if (Group.ErrorsInARow > 0)
            {
                var soon = tryAgainAfter * Math.Pow(2, Math.Min(Group.ErrorsInARow - 1, 10));
                return soon < Group.MinInterval ? soon : Group.MinInterval;
            }

            var longest = Group.MaxInterval > Group.MinInterval ? Group.MaxInterval : Group.MinInterval;

            return Group.MinInterval + (longest - Group.MinInterval) * Random.Shared.NextDouble();

        }

        #endregion

        #region (private) Ask(Group, CancellationToken)

        /// <summary>
        /// One round of the given group; it sets the clock, if this is up to the group.
        /// </summary>
        private async Task<NetworkTimeRound> Ask(TimeServerGroup    Group,
                                                 CancellationToken  CancellationToken)
        {

            // Two at once would both correct the same error.
            await oneAtATime.WaitAsync(CancellationToken);

            try
            {

                var stopwatch           = Stopwatch.StartNew();
                var before              = Clock.Offset;
                var (verdict, answers)  = await Group.Ask(Clock, dnsClient, CancellationToken);

                if (verdict.IsUsable && verdict.Offset is TimeSpan offset)
                {

                    if (Group == TheOneForTheClock)
                    {

                        // Somebody else may have set it while the servers were asked.
                        offset -= Clock.Offset - before;

                        if (IsUpTo(NTP))
                        {

                            Group.Said(offset, Clock.GetUtcNow());

                            await Set(offset, NTP);

                            Follow(verdict);

                        }
                        else
                        {
                            Group.Said(offset, Clock.GetUtcNow());
                            Describe();
                        }

                    }
                    else
                        Group.Said(offset, Clock.GetUtcNow());

                }
                else
                {

                    Group.SaidNothing();

                    if (Group == TheOneForTheClock)
                        Describe();

                }

                if (verdict.DeviationExceeded)
                    DebugX.Log($"The time servers of the group '{Group.Id}' are {verdict.Spread} apart!");

                var whyNot = Group.IsLegal
                                 ? Group.WhyNotLegalTime(Clock.GetUtcNow())
                                 : null;

                return new NetworkTimeRound(
                           Group:              Group.Id,
                           OK:                 verdict.IsUsable,
                           Duration:           Seconds(stopwatch.Elapsed)!.Value,
                           Answered:           verdict.Answered,
                           Required:           verdict.Required,
                           Clients:            answers.Select(answer => ClientOf(answer.Item1, answer.Item2)),
                           Offset:             Seconds(verdict.Offset),
                           Spread:             Seconds(verdict.Spread),
                           DeviationExceeded:  verdict.IsUsable ? verdict.DeviationExceeded : null,
                           LegalTime:          Group.IsLegal    ? whyNot is null            : null,
                           LegalTimeReason:    whyNot,
                           Error:              verdict.IsUsable ? null                      : verdict.Outcome.ToString(),
                           Agreeing:           verdict.Agreeing
                       );

            }
            finally
            {
                oneAtATime.Release();
            }

        }


        private static NetworkTimeClient ClientOf(TimeServer            Server,
                                                  NTSMeasurementResult  Answer)

            => new (Answer.ServerHostname.Trimmed,
                    TimeSyncVerdict.CanBeTrusted(Answer),
                    Server.Id,
                    Seconds(Answer.NTP?.Success == true ? Answer.NTP.Offset         : null),
                    Seconds(Answer.NTP?.Success == true ? Answer.NTP.RoundTripDelay : null),
                    Error:  WhyNot(Answer));


        private static String? WhyNot(NTSMeasurementResult Answer)

            => TimeSyncVerdict.CanBeTrusted(Answer)
                   ? null
                   : (Answer.ErrorMessage ?? Answer.NTP?.ErrorMessage)?.ToString() ?? "No answer";


        private static Decimal? Seconds(TimeSpan? Time)

            => Time.HasValue
                   ? Math.Round((Decimal) Time.Value.TotalSeconds, 6)
                   : null;

        #endregion

        #region (private) IsUpTo(Source) / Set(By, Source)

        /// <summary>
        /// Whether no source before the given one has something to say.
        /// </summary>
        private Boolean IsUpTo(String Source)
        {

            foreach (var source in sources)
            {

                if (source == Source)
                    return true;

                if (HasSomethingToSay(source))
                    return false;

            }

            return false;

        }


        private Boolean HasSomethingToSay(String Source)

            => Source switch {

                   NTP        => TheOneForTheClock is { Enabled: true, ErrorsInARow: 0, LastCheck: DateTimeOffset lastCheck } group &&
                                 Clock.GetUtcNow() - lastCheck < group.MaxInterval * 2,

                   Heartbeat  => heardFromTheCSMS is DateTimeOffset heard &&
                                 Clock.SteadyNow() - heard     < atLeastOnceADay,

                   // It always has a time, right or wrong.
                   _          => true

               };


        private async Task Set(TimeSpan  By,
                               String    Source)
        {

            Clock.Set(By);
            SetBy = Source;

            foreach (var group in Groups)
                group.ClockWasSet(By);

            // What the CSMS says is good enough for this node, but nothing to pass on.
            if (Source != NTP)
            {
                followed = null;
                Describe();
            }

            if (By.Duration() > ReportingThreshold)
                await clockWasSet(By, Source);

        }

        #endregion


        #region Serves(Server) / (private) Follow(Verdict) / Describe()

        /// <summary>
        /// Others ask this node for the time: its time server says from now on how good its time is,
        /// and that it has none as long as no time server of its own has answered.
        /// </summary>
        /// <param name="Server">The time server of this node. It has to have the same clock.</param>
        public void Serves(NTSServer Server)
        {
            served = Server;
            Describe();
        }


        private void Follow(TimeSyncVerdict Verdict)
        {

            // The best of those that were believed.
            var best = Verdict.Results.
                           Where  (result => TimeSyncVerdict.CanBeTrusted(result) && !Verdict.SetAside.Contains(result)).
                           Select (result => (result.ServerHostname, NTP: result.NTP!)).
                           OrderBy(result => result.NTP.Stratum).
                           ThenBy (result => result.NTP.RoundTripDelay).
                           First  ();

            followed = new FollowedServer(
                           (Byte) Math.Min(best.NTP.Stratum + 1, 15),
                           ReferenceIdentifier.From(MD5.HashData(System.Text.Encoding.UTF8.GetBytes(best.ServerHostname.Trimmed))[..4]),
                           TimeSpan.FromSeconds(best.NTP.RootDelaySeconds)      + best.NTP.RoundTripDelay,
                           TimeSpan.FromSeconds(best.NTP.RootDispersionSeconds) + TimeSpan.FromMilliseconds(1),
                           Clock.GetUtcNow()
                       );

            Describe();

        }


        private void Describe()
        {

            if (served is null)
                return;

            var age = Clock.GetUtcNow() - followed?.At;

            // Nobody who asks takes the time of a server that says this.
            if (followed is null || age > TheOneForTheClock?.LegalTimeMaxAge)
                served.Redescribe(Stratum:              16,
                                  ReferenceIdentifier:  ReferenceIdentifier.From("INIT"),
                                  LeapIndicator:        3);

            else
                served.Redescribe(followed.Stratum,
                                  followed.ReferenceIdentifier,
                                  followed.RootDelay,
                                  followed.RootDispersion + age!.Value.Duration() * driftPerSecond);

        }

        #endregion


        #region TheCSMSSaid(CurrentTime, RoundTrip)

        /// <summary>
        /// The CSMS has told its time, in the response to a BootNotification or to a Heartbeat.
        /// </summary>
        /// <param name="CurrentTime">Its time.</param>
        /// <param name="RoundTrip">How long the request and its response were on their way.</param>
        public async Task TheCSMSSaid(DateTimeOffset  CurrentTime,
                                      TimeSpan        RoundTrip)
        {

            var isUpToIt = IsUpTo(Heartbeat);
            var by       = CurrentTime + RoundTrip / 2 - Clock.GetUtcNow();

            // Many send full seconds only: a clock that is right within one is not made any better.
            var unknown  = RoundTrip / 2 + (CurrentTime.Ticks % TimeSpan.TicksPerSecond == 0
                                                ? TimeSpan.FromSeconds     (1)
                                                : TimeSpan.FromMilliseconds(1));

            if (isUpToIt && by.Duration() > unknown)
                await Set(by, Heartbeat);

            // Not by the clock that was just set.
            heardFromTheCSMS = Clock.SteadyNow();

        }

        #endregion

        #region Synchronize(GroupId, Tell, out WhyNot) / Test(ServerId, Tell, out WhyNot)

        /// <summary>
        /// Ask a group now, and tell what came of it.
        /// </summary>
        /// <param name="GroupId">The group.</param>
        /// <param name="Tell">Is told what came of it.</param>
        /// <returns>Why it is not asked: a reason code, and a text; null when it is.</returns>
        public (String ReasonCode, String Text)? Synchronize(String                        GroupId,
                                                             Func<NetworkTimeRound, Task>  Tell)
        {

            var group = Groups.FirstOrDefault(one => String.Equals(one.Id, GroupId, StringComparison.OrdinalIgnoreCase));

            return group is null
                       ? ("UnknownGroup", $"There is no group '{GroupId}' of time servers here!")
                       : InTheBackground(group, async () => await Tell(await Ask(group, isOver.Token)));

        }


        /// <summary>
        /// Ask one time server now, and tell step by step what came of it. The clock is not set by this.
        /// </summary>
        /// <param name="ServerId">The time server.</param>
        /// <param name="Tell">Is told what came of it.</param>
        /// <returns>Why it is not asked: a reason code, and a text; null when it is.</returns>
        public (String ReasonCode, String Text)? Test(String                      ServerId,
                                                      Func<TimeServerTest, Task>  Tell)
        {

            foreach (var group in Groups)
                foreach (var server in group.Servers)
                    if (String.Equals(server.Id, ServerId, StringComparison.OrdinalIgnoreCase))
                        return InTheBackground(group, async () => await Tell(await Test(group, server)));

            return ("UnknownClient", $"There is no time server '{ServerId}' here!");

        }


        private (String, String)? InTheBackground(TimeServerGroup  Group,
                                                  Func<Task>       What)
        {

            if (!Group.Enabled)
                return ("Disabled", $"The group '{Group.Id}' is switched off!");

            if (Interlocked.CompareExchange(ref asked, 1, 0) != 0)
                return ("Busy", "What was asked for before is not over yet!");

            _ = Task.Run(async () => {
                    try
                    {
                        await What();
                    }
                    catch (OperationCanceledException)
                    { }
                    catch (Exception e)
                    {
                        DebugX.LogException(e, nameof(TimeKeeper));
                    }
                    finally
                    {
                        Interlocked.Exchange(ref asked, 0);
                    }
                });

            return null;

        }


        private async Task<TimeServerTest> Test(TimeServerGroup  Group,
                                                TimeServer       Server)
        {

            var stopwatch  = Stopwatch.StartNew();
            var answer     = await Server.Measure(Guid.NewGuid(), Clock, dnsClient, Group.Timeout, isOver.Token);
            var steps      = new List<TimeServerTestStep>();
            var elapsed    = Seconds(stopwatch.Elapsed)!.Value;
            var isOK       = TimeSyncVerdict.CanBeTrusted(answer);

            void Step(String Stage, String Level, String Text)
                => steps.Add(new TimeServerTestStep(elapsed, Stage, Level, Text));

            if (Server.Keys is not null)
                Step("KeyExchange", "Info", "Another node of this OCPP network was asked for the keys.");

            else if (answer.NTSKE is not null)
                Step("KeyExchange",
                     answer.NTSKE.Success ? "Info" : "Error",
                     answer.NTSKE.Success ? "The time server has handed out keys." : "The time server has handed out no keys.");

            Step("TimeRequest",
                 isOK ? "Info" : "Error",
                 isOK ? $"The clock is {answer.NTP!.Offset.TotalSeconds:0.######} seconds behind." : WhyNot(answer)!);

            return new TimeServerTest(
                       Host:       answer.ServerHostname.Trimmed,
                       OK:         isOK,
                       Duration:   elapsed,
                       Steps:      steps,
                       Client:     Server.Id,
                       FailedAt:   steps.FirstOrDefault(step => step.Level == "Error")?.Stage,
                       Offset:     isOK ? Seconds(answer.NTP!.Offset)         : null,
                       RoundTrip:  isOK ? Seconds(answer.NTP!.RoundTripDelay) : null
                   );

        }

        #endregion


        #region Dispose()

        public void Dispose()
        {

            isOver.Cancel();

            lock (timers)
            {

                foreach (var timer in timers)
                    timer.Dispose();

                timers.Clear();

            }

            foreach (var group in Groups)
                group.Dispose();

        }

        #endregion

    }

}
