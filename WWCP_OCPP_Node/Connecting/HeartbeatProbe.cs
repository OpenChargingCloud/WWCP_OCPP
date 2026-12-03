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

using Newtonsoft.Json.Linq;

using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Connections;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// What a connection test asks in OCPP: a Heartbeat - the one request that
    /// is the same in OCPP 1.6 and 2.x, asks nothing of the back end but the
    /// time, and changes nothing there; a BootNotification would register a
    /// node that is only being tried.
    /// </summary>
    /// <remarks>
    /// Said of every connection of OCPP by <see cref="OCPPConnecting.Probe(ConnectionEntry)"/>.
    /// </remarks>
    public sealed class HeartbeatProbe() : ConnectionProbe("Heartbeat")
    {

        #region (protected override) SayOfTheResult(Answer, Took_ms, Said, AnsweredAt, Step)

        /// <summary>
        /// What a Heartbeat is answered with: the time of the back end, which
        /// says how far this node's clock is from it.
        /// </summary>
        protected override void SayOfTheResult(JArray                  Answer,
                                               Int64                   Took_ms,
                                               String                  Said,
                                               DateTimeOffset          AnsweredAt,
                                               Action<String, String>  Step)
        {

            var theirs = Answer.Count > 2 && Answer[2] is JObject payload &&
                         payload["currentTime"] is JValue { Value: not null } currentTime
                             ? currentTime.Type == JTokenType.Date
                                   ? new DateTimeOffset(currentTime.Value<DateTime>().ToUniversalTime())
                                   : DateTimeOffset.TryParse(currentTime.Value<String>(),
                                                             CultureInfo.InvariantCulture,
                                                             DateTimeStyles.AssumeUniversal |
                                                             DateTimeStyles.AdjustToUniversal,
                                                             out var parsed)
                                         ? parsed
                                         : (DateTimeOffset?) null
                             : null;

            Step("notice", $"Answered after {Took_ms} ms: {Said}" +
                           (theirs is { } time
                                ? $" Its clock says {time.UtcDateTime:yyyy-MM-ddTHH:mm:ss.fffZ}, " +
                                  $"{Math.Abs((Int64) (time - AnsweredAt).TotalMilliseconds)} ms " +
                                  $"{(time >= AnsweredAt ? "ahead of" : "behind")} this {NodeNoun}'s."
                                : ""));

        }

        #endregion

        #region (protected override) SayOfTheError(Answer, Took_ms, Said, Step)

        /// <summary>
        /// A back end that has not accepted a BootNotification of this node may
        /// answer anything else with a CALLERROR (OCPP 2.x: SecurityError).
        /// </summary>
        protected override void SayOfTheError(JArray                  Answer,
                                              Int64                   Took_ms,
                                              String                  Said,
                                              Action<String, String>  Step)

            => Step("warning", $"Answered after {Took_ms} ms, with an error: {Said} OCPP is spoken here. A back end answers so " +
                                "where it does not take the request - one that has not accepted a BootNotification of this " +
                               $"{NodeNoun} yet may.");

        #endregion

    }

}
