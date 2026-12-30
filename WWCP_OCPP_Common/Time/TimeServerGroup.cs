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

using org.GraphDefined.Vanaheimr.Hermod.DNS;
using org.GraphDefined.Vanaheimr.Norn.Monitoring;
using org.GraphDefined.Vanaheimr.Norn.TimeSync;

#endregion

namespace cloud.charging.open.protocols.OCPP
{

    /// <summary>
    /// Time servers that are asked together, and how many of them have to agree: a group of the
    /// white paper "Secure Time Synchronization".
    /// </summary>
    public sealed class TimeServerGroup : IDisposable
    {

        #region Data

        /// <summary>
        /// The group whose time is the legal time.
        /// </summary>
        public const String Legal = "legal";

        #endregion

        #region Properties

        /// <summary>
        /// What it is called in the device model.
        /// </summary>
        public String                      Id                    { get; }

        /// <summary>
        /// Its time servers.
        /// </summary>
        public IReadOnlyList<TimeServer>   Servers               { get; }

        /// <summary>
        /// Whether they are asked.
        /// </summary>
        public Boolean                     Enabled               { get; set; }  = true;

        /// <summary>
        /// How many of one priority have to agree. A single one is believed whatever it says.
        /// </summary>
        public Byte                        MinServers            { get; init; } = 1;

        /// <summary>
        /// What the answers of a round may differ by without a word in the log.
        /// </summary>
        public TimeSpan                    MaxDeviation          { get; init; } = TimeSpan.FromSeconds(60);

        /// <summary>
        /// They are asked again after this time at the earliest...
        /// </summary>
        public TimeSpan                    MinInterval           { get; init; } = TimeSpan.FromMinutes(30);

        /// <summary>
        /// ...and after this one at the latest: not all charging stations at once.
        /// </summary>
        public TimeSpan                    MaxInterval           { get; init; } = TimeSpan.FromMinutes(60);

        /// <summary>
        /// How long an answer may take.
        /// </summary>
        public TimeSpan                    Timeout               { get; init; } = TimeSpan.FromSeconds(5);

        /// <summary>
        /// Who stands behind this time. It is no legal time as long as nobody does.
        /// </summary>
        public String?                     LegalTimeAuthority    { get; init; }

        /// <summary>
        /// How far the clock may have been off and still be legal time.
        /// </summary>
        public TimeSpan                    LegalTimeTolerance    { get; init; } = TimeSpan.FromSeconds(1);

        /// <summary>
        /// How long ago the servers may have been asked for the time to still be legal time.
        /// </summary>
        public TimeSpan                    LegalTimeMaxAge       { get; init; } = TimeSpan.FromHours(24);


        /// <summary>
        /// When they last had an answer they agreed on.
        /// </summary>
        public DateTimeOffset?             LastCheck             { get; private set; }

        /// <summary>
        /// How far the clock is from the time they said last: what was left after it was set.
        /// </summary>
        public TimeSpan?                   LastOffset            { get; private set; }

        /// <summary>
        /// How often in a row there was no such answer.
        /// </summary>
        public Int32                       ErrorsInARow          { get; private set; }

        /// <summary>
        /// Whether this is the group whose time is the legal time.
        /// </summary>
        public Boolean                     IsLegal
            => String.Equals(Id, Legal, StringComparison.OrdinalIgnoreCase);

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new group of time servers.
        /// </summary>
        /// <param name="Id">What it is called in the device model: "legal" for the one whose time is the legal time.</param>
        /// <param name="Servers">Its time servers.</param>
        public TimeServerGroup(String                   Id,
                               IEnumerable<TimeServer>  Servers)
        {

            this.Id       = Id;
            this.Servers  = [.. Servers];

            if (this.Servers.DistinctBy(server => server.Id, StringComparer.OrdinalIgnoreCase).Count() < this.Servers.Count)
                throw new ArgumentException($"Two time servers of the group '{Id}' have the same name!", nameof(Servers));

            // Anybody on the way could say what the legal time is.
            if (IsLegal && this.Servers.Any(server => server.EndPoint.Protection == NTPProtection.None))
                throw new ArgumentException("What a time server says without any authentication is no legal time!", nameof(Servers));

        }

        #endregion


        #region (internal) Ask(Clock, DNSClient, CancellationToken)

        /// <summary>
        /// Ask those with the lowest priority, and the next ones when these have no time.
        /// </summary>
        internal async Task<(TimeSyncVerdict Verdict, IReadOnlyList<(TimeServer, NTSMeasurementResult)> Answers)>

            Ask(TimeProvider       Clock,
                DNSClient          DNSClient,
                CancellationToken  CancellationToken)

        {

            var round    = Guid.NewGuid();
            var asked    = new List<(TimeServer, NTSMeasurementResult)>();
            var verdict  = TimeSyncVerdict.From([], MinServers, MaxDeviation);

            foreach (var band in Servers.
                                     Where  (server => server.EndPoint.Enabled).
                                     GroupBy(server => server.EndPoint.Priority).
                                     OrderBy(band   => band.Key))
            {

                var answers  = await Task.WhenAll(band.Select(async server => (server, await server.Measure(round, Clock, DNSClient, Timeout, CancellationToken))));

                asked.AddRange(answers);
                verdict      = TimeSyncVerdict.From([.. answers.Select(answer => answer.Item2)], MinServers, MaxDeviation);

                if (verdict.IsUsable)
                    break;

            }

            return (verdict, asked);

        }

        #endregion

        #region (internal) ClockWasSet(By)

        /// <summary>
        /// The clock was set, by whomever: it is that much closer to what this group said, or further
        /// away. A clock that somebody else has set shows no legal time only because it once did.
        /// </summary>
        internal void ClockWasSet(TimeSpan By)
        {
            LastCheck  += By;
            LastOffset -= By;
        }

        #endregion

        #region (internal) Said(Offset, At) / SaidNothing()

        internal void Said(TimeSpan        Offset,
                           DateTimeOffset  At)
        {
            LastCheck     = At;
            LastOffset    = Offset;
            ErrorsInARow  = 0;
        }


        internal void SaidNothing()
            => ErrorsInARow++;

        #endregion

        #region WhyNotLegalTime(Now)

        /// <summary>
        /// Why the time is no legal time, in the words of the white paper; null when it is.
        /// </summary>
        public String? WhyNotLegalTime(DateTimeOffset Now)

            => LegalTimeAuthority is null
                   ? "NotClaimed"
                   : !Enabled
                         ? "Disabled"
                         : LastCheck is not DateTimeOffset lastCheck
                               ? "NeverChecked"
                               : Now - lastCheck > LegalTimeMaxAge
                                     ? "Stale"
                                     : LastOffset?.Duration() > LegalTimeTolerance
                                           ? "OffBy"
                                           : null;

        #endregion


        #region Dispose()

        public void Dispose()
        {
            foreach (var server in Servers)
                server.Dispose();
        }

        #endregion

    }

}
