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

using System.Globalization;
using System.Text;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

#endregion

namespace cloud.charging.open.protocols.OCPP
{

    /// <summary>
    /// What a charging station or a charge point notes down about itself: the diagnostics and the
    /// security log its back end can ask for with GetLog and GetDiagnostics. It is kept in memory.
    /// </summary>
    /// <remarks>
    /// No identification token, password or key is ever noted down here: the log goes to whatever
    /// place the back end names, and nobody is forgotten in it (OCPP 2.1, N10).
    /// </remarks>
    /// <param name="Now">What time it is.</param>
    /// <param name="MaxEntries">How many entries are kept of each kind, the newest.</param>
    public sealed class StationLog(Func<DateTimeOffset>  Now,
                                   Int32                 MaxEntries   = StationLog.DefaultMaxEntries)
    {

        #region (record) Entry

        /// <summary>
        /// An entry of the log.
        /// </summary>
        /// <param name="Timestamp">When it happened.</param>
        /// <param name="IsSecurity">Whether it is a security event.</param>
        /// <param name="Message">What happened.</param>
        public sealed record Entry(DateTimeOffset  Timestamp,
                                   Boolean         IsSecurity,
                                   String          Message)
        {

            /// <summary>
            /// The entry as a line of a log file.
            /// </summary>
            public String AsLine()

                => new JObject(
                       new JProperty("timestamp",  Timestamp.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture)),
                       new JProperty("kind",       IsSecurity ? "security" : "diagnostics"),
                       new JProperty("message",    Message)
                   ).ToString(Formatting.None);

        }

        #endregion

        #region Data

        /// <summary>
        /// How many entries are kept of each kind, unless somebody wants another number.
        /// </summary>
        public const Int32 DefaultMaxEntries = 2000;

        // Many messages must not push out the security events.
        private readonly Queue<Entry>  diagnostics   = [];
        private readonly Queue<Entry>  security      = [];
        private readonly Lock          entriesLock   = new();

        #endregion

        #region Add(Message, Timestamp = null) / AddSecurityEvent(Type, TechInfo = null, Timestamp = null)

        /// <summary>
        /// Note down what happened.
        /// </summary>
        /// <param name="Message">What happened.</param>
        /// <param name="Timestamp">When it happened; now where null.</param>
        public void Add(String           Message,
                        DateTimeOffset?  Timestamp   = null)

            => Add(diagnostics, new Entry(Timestamp ?? Now(), false, Message));

        /// <summary>
        /// Note down a security event.
        /// </summary>
        /// <param name="Type">What happened.</param>
        /// <param name="TechInfo">What a technician needs to know of it.</param>
        /// <param name="Timestamp">When it happened; now where null.</param>
        public void AddSecurityEvent(String           Type,
                                     String?          TechInfo    = null,
                                     DateTimeOffset?  Timestamp   = null)

            => Add(security, new Entry(Timestamp ?? Now(), true, TechInfo is null ? Type : $"{Type}: {TechInfo}"));


        private void Add(Queue<Entry>  Entries,
                         Entry         Entry)
        {
            lock (entriesLock)
            {

                Entries.Enqueue(Entry);

                while (Entries.Count > MaxEntries)
                    Entries.Dequeue();

            }
        }

        #endregion

        #region Entries(OnlySecurity, Oldest = null, Latest = null) / FileOf(Entries) / FileNameOf(Who, What, RequestId, Timestamp)

        /// <summary>
        /// The entries of the given time, the oldest first. The diagnostics include the security events.
        /// </summary>
        /// <param name="OnlySecurity">Whether only the security events are asked for.</param>
        /// <param name="Oldest">The time of the oldest entry asked for.</param>
        /// <param name="Latest">The time of the latest entry asked for.</param>
        public IReadOnlyList<Entry> Entries(Boolean          OnlySecurity,
                                            DateTimeOffset?  Oldest   = null,
                                            DateTimeOffset?  Latest   = null)
        {

            Entry[] entries;

            lock (entriesLock)
            {
                entries = OnlySecurity
                              ? [ .. security ]
                              : [ .. diagnostics, .. security ];
            }

            return [ .. entries.Where  (entry => (Oldest is null || entry.Timestamp >= Oldest) &&
                                                 (Latest is null || entry.Timestamp <= Latest)).
                                OrderBy(entry => entry.Timestamp) ];

        }

        /// <summary>
        /// The given entries as a file: one JSON object per line.
        /// </summary>
        public static Byte[] FileOf(IEnumerable<Entry> Entries)

            => Encoding.UTF8.GetBytes(String.Concat(Entries.Select(entry => entry.AsLine() + "\n")));

        /// <summary>
        /// The name of a log file, which no other one has.
        /// </summary>
        /// <param name="Who">Whose log it is.</param>
        /// <param name="What">What is in it.</param>
        /// <param name="RequestId">The identification of the request that asked for it, where it has one.</param>
        /// <param name="Timestamp">When it was asked for.</param>
        public static String FileNameOf(String          Who,
                                        String          What,
                                        Int32?          RequestId,
                                        DateTimeOffset  Timestamp)

            => String.Concat(
                   new String([ .. Who.Select(character => Char.IsAsciiLetterOrDigit(character) || character is '-' or '_' or '.' ? character : '_') ]),
                   "-", What,
                   RequestId.HasValue
                       ? "-" + RequestId.Value.ToString(CultureInfo.InvariantCulture)
                       : "",
                   "-", Timestamp.ToUniversalTime().ToString("yyyyMMdd'T'HHmmssfff'Z'", CultureInfo.InvariantCulture),
                   ".jsonl"
               );

        #endregion

    }

}
