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

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.Node;

using OCPPv1_6 = cloud.charging.open.protocols.OCPPv1_6;
using OCPPv2_1 = cloud.charging.open.protocols.OCPPv2_1;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// GetDNSSubscriptions and TestDNSPush of the white paper "DNS Push in Operation",
    /// sections 5.2 and 5.3: what a node holds at its name servers, and the test of a
    /// subscription, end to end, whose outcome follows in NotifyDNSPushTestResult to the
    /// CSMS that asked.
    /// </summary>
    /// <remarks>
    /// Answered by <see cref="WWCPNode.DNSSubscriptions"/> and
    /// <see cref="WWCPNode.StartDNSPushTestAsync"/>, as dnsSubscriptions and testDNSPush
    /// of the command line and the JSON API are. What this adds is OCPP's: a name server
    /// named by the id of its DNSServerController - in OCPP 1.6 by its place in the
    /// configuration key dns.servers, counted from 1 -, Rejected with a reason code where
    /// nothing was done, and the log line naming the CSMS that asked (section 5.5).
    /// </remarks>
    public sealed partial class DeviceModelBridge
    {

        #region GetDNSSubscriptions(Request)

        /// <summary>
        /// Answer a GetDNSSubscriptions request of OCPP 2.1.
        /// </summary>
        /// <param name="Request">The GetDNSSubscriptions request.</param>
        public Task<OCPPv2_1.CS.GetDNSSubscriptionsResponse> GetDNSSubscriptions(OCPPv2_1.CSMS.GetDNSSubscriptionsRequest Request)
        {

            Int32? server = null;

            if (Request.ServerId is String serverId)
            {
                if (!TryServerOf(serverId, out var index, out var unknown))
                    return Task.FromResult(OCPPv2_1.CS.GetDNSSubscriptionsResponse.Rejected(Request, DNSQueryRefusals.UnknownServer, unknown));
                server = index;
            }

            node.Log.Info($"'{Request.NetworkPath.Source}' asked this {node.Kind.Name} over OCPP for its DNS subscriptions" +
                          (Request.Name is not null ? $" of '{Request.Name}'" : "") + ".",
                          "dns", "push", "ocpp");

            var result = node.DNSSubscriptions(server, Request.Name, Request.IncludeRecords ?? false);

            if (result.Value<String>("refused") is String reasonCode)
                return Task.FromResult(OCPPv2_1.CS.GetDNSSubscriptionsResponse.Rejected(Request, reasonCode, result.Value<String>("error") ?? reasonCode));

            return Task.FromResult(
                       new OCPPv2_1.CS.GetDNSSubscriptionsResponse(
                           Request,
                           OCPPv2_1.GenericStatus.Accepted,
                           Subscriptions:        Entries(result, "subscriptions").
                                                     Where (entry => entry.Value<String>("serverId") is not null).
                                                     Select(entry => new OCPPv2_1.DNSSubscription(
                                                                         entry.Value<String>("name")      ?? "",
                                                                         entry.Value<String>("type")      ?? "",
                                                                         entry.Value<String>("serverId")!,
                                                                         entry.Value<String>("transport") ?? "",
                                                                         entry.Value<String>("state")     ?? "Pending",
                                                                         TimestampOf(entry, "since"),
                                                                         TimestampOf(entry, "lastPush"),
                                                                         CountOf    (entry, "pushes"),
                                                                         entry.Value<String>("dnssec"),
                                                                         TextsOf    (entry, "usedBy"),
                                                                         entry["records"] is JArray
                                                                             ? RecordsOf(entry).Select(record => new OCPPv2_1.DNSAnswer(record.Name, record.Type, record.TimeToLive, record.Value))
                                                                             : null
                                                                     )).
                                                     ToArray(),
                           Connections:          Entries(result, "connections").
                                                     Select(entry => new OCPPv2_1.DNSFollowingConnection(
                                                                         entry.Value<String>("connectionId") ?? "",
                                                                         entry.Value<String>("onDNSChange")  ?? "",
                                                                         TextsOf(entry, "dialledThrough") ?? [],
                                                                         entry.Value<Boolean>("current"),
                                                                         TimestampOf(entry, "pendingMove"),
                                                                         TimestampOf(entry, "lastMove"),
                                                                         CountOf    (entry, "movesThisHour")
                                                                     )).
                                                     ToArray(),
                           Proxied:              result["proxied"] is JArray
                                                     ? Entries(result, "proxied").
                                                           Select(entry => new OCPPv2_1.DNSProxiedSubscription(
                                                                               entry.Value<String>("name")     ?? "",
                                                                               entry.Value<String>("type")     ?? "",
                                                                               entry.Value<String>("upstream") ?? "",
                                                                               CountOf    (entry, "subscribers"),
                                                                               TimestampOf(entry, "lastChange")
                                                                           )).
                                                           ToArray()
                                                     : null,
                           SerializationFormat:  Request.SerializationFormat
                       )
                   );

        }

        /// <summary>
        /// Answer a GetDNSSubscriptions request of OCPP 1.6: a name server by its place in
        /// dns.servers, counted from 1. A subscription at a push server that is none of
        /// them is left out: 1.6 has no word for it.
        /// </summary>
        /// <param name="Request">The GetDNSSubscriptions request.</param>
        public Task<OCPPv1_6.CP.GetDNSSubscriptionsResponse> GetDNSSubscriptions(OCPPv1_6.CS.GetDNSSubscriptionsRequest Request)
        {

            Int32? server = null;

            if (Request.Server is UInt32 place)
            {
                if (!TryServerOf(place, out var index, out var unknown))
                    return Task.FromResult(OCPPv1_6.CP.GetDNSSubscriptionsResponse.Rejected(Request, DNSQueryRefusals.UnknownServer, unknown));
                server = index;
            }

            node.Log.Info($"'{Request.NetworkPath.Source}' asked this {node.Kind.Name} over OCPP for its DNS subscriptions" +
                          (Request.Name is not null ? $" of '{Request.Name}'" : "") + ".",
                          "dns", "push", "ocpp");

            var result = node.DNSSubscriptions(server, Request.Name, Request.IncludeRecords ?? false);

            if (result.Value<String>("refused") is String reasonCode)
                return Task.FromResult(OCPPv1_6.CP.GetDNSSubscriptionsResponse.Rejected(Request, reasonCode, result.Value<String>("error") ?? reasonCode));

            return Task.FromResult(
                       new OCPPv1_6.CP.GetDNSSubscriptionsResponse(
                           Request,
                           OCPPv1_6.GenericStatus.Accepted,
                           Subscriptions:        Entries(result, "subscriptions").
                                                     Where (entry => entry.Value<Int32?>("server") is not null).
                                                     Select(entry => new OCPPv1_6.DNSSubscription(
                                                                         entry.Value<String>("name")      ?? "",
                                                                         entry.Value<String>("type")      ?? "",
                                                                         (UInt32) entry.Value<Int32>("server") + 1,
                                                                         entry.Value<String>("transport") ?? "",
                                                                         entry.Value<String>("state")     ?? "Pending",
                                                                         TimestampOf(entry, "since"),
                                                                         TimestampOf(entry, "lastPush"),
                                                                         CountOf    (entry, "pushes"),
                                                                         entry.Value<String>("dnssec"),
                                                                         TextsOf    (entry, "usedBy"),
                                                                         entry["records"] is JArray
                                                                             ? RecordsOf(entry).Select(record => new OCPPv1_6.DNSAnswer(record.Name, record.Type, record.TimeToLive, record.Value))
                                                                             : null
                                                                     )).
                                                     ToArray(),
                           Connections:          Entries(result, "connections").
                                                     Select(entry => new OCPPv1_6.DNSFollowingConnection(
                                                                         entry.Value<String>("connectionId") ?? "",
                                                                         entry.Value<String>("onDNSChange")  ?? "",
                                                                         TextsOf(entry, "dialledThrough") ?? [],
                                                                         entry.Value<Boolean>("current"),
                                                                         TimestampOf(entry, "pendingMove"),
                                                                         TimestampOf(entry, "lastMove"),
                                                                         CountOf    (entry, "movesThisHour")
                                                                     )).
                                                     ToArray(),
                           Proxied:              result["proxied"] is JArray
                                                     ? Entries(result, "proxied").
                                                           Select(entry => new OCPPv1_6.DNSProxiedSubscription(
                                                                               entry.Value<String>("name")     ?? "",
                                                                               entry.Value<String>("type")     ?? "",
                                                                               entry.Value<String>("upstream") ?? "",
                                                                               CountOf    (entry, "subscribers"),
                                                                               TimestampOf(entry, "lastChange")
                                                                           )).
                                                           ToArray()
                                                     : null,
                           SerializationFormat:  Request.SerializationFormat
                       )
                   );

        }

        #endregion

        #region TestDNSPush(Request, OCPPNode)

        /// <summary>
        /// Answer a TestDNSPush request of OCPP 2.1 at once, and tell the CSMS that asked
        /// what becomes of it in NotifyDNSPushTestResult.
        /// </summary>
        /// <param name="Request">The TestDNSPush request.</param>
        /// <param name="OCPPNode">The node that sends the notifications.</param>
        public async Task<OCPPv2_1.CS.TestDNSPushResponse> TestDNSPush(OCPPv2_1.CSMS.TestDNSPushRequest            Request,
                                                                      OCPPv2_1.NetworkingNode.INetworkingNode     OCPPNode)
        {

            Int32? server = null;

            if (Request.ServerId is String serverId)
            {
                if (!TryServerOf(serverId, out var index, out var unknown))
                    return OCPPv2_1.CS.TestDNSPushResponse.Rejected(Request, DNSQueryRefusals.UnknownServer, unknown);
                server = index;
            }

            var askedBy  = Request.NetworkPath.Source;
            var started  = await node.StartDNSPushTestAsync(
                                     Request.TestRequestId,
                                     Request.Name,
                                     Request.Expect,
                                     Request.Type,
                                     server,
                                     Request.Timeout,
                                     $"'{askedBy}' over OCPP",
                                     async notification => {

                                         var told = new OCPPv2_1.CS.NotifyDNSPushTestResultRequest(
                                                        Destination:       SourceRouting.To(askedBy),
                                                        TestRequestId:     Request.TestRequestId,
                                                        Stage:             notification.Value<String>("stage") ?? "Completed",
                                                        Outcome:           notification.Value<String>("outcome"),
                                                        ServerId:          notification.Value<String>("serverId"),
                                                        Transport:         notification.Value<String>("transport"),
                                                        SubscribedAt:      TimestampOf(notification, "subscribedAt"),
                                                        ReceivedAt:        TimestampOf(notification, "receivedAt"),
                                                        Records:           notification["records"] is JArray
                                                                               ? RecordsOf(notification).Select(record => new OCPPv2_1.DNSAnswer(record.Name, record.Type, record.TimeToLive, record.Value))
                                                                               : null,
                                                        DNSSEC:            notification.Value<String>("dnssec"),
                                                        Error:             notification.Value<String>("error"),
                                                        RequestId:         OCPPNode.OCPP.NextRequestId,
                                                        RequestTimestamp:  node.TimeProvider.GetUtcNow(),
                                                        RequestTimeout:    OCPPNode.OCPP.DefaultRequestTimeout,
                                                        EventTrackingId:   EventTracking_Id.New,
                                                        NetworkPath:       NetworkPath.Empty
                                                    );

                                         var response = await OCPPNode.OCPP.OUT.NotifyDNSPushTestResult(told);

                                         if (response.Result.ResultCode != ResultCode.OK)
                                             node.Log.Warning($"'{askedBy}' was not told {told.Stage} of the DNS Push test {Request.TestRequestId}: " +
                                                              $"{response.Result.Description ?? response.Result.ResultCode.ToString()}",
                                                              "dns", "push", "ocpp");

                                     }
                                 );

            if (started.Value<String>("refused") is String reasonCode)
                return OCPPv2_1.CS.TestDNSPushResponse.Rejected(Request, reasonCode, started.Value<String>("error") ?? reasonCode);

            return new OCPPv2_1.CS.TestDNSPushResponse(
                       Request,
                       OCPPv2_1.GenericStatus.Accepted,
                       SerializationFormat: Request.SerializationFormat
                   );

        }

        /// <summary>
        /// Answer a TestDNSPush request of OCPP 1.6 at once, and tell the central system
        /// that asked what becomes of it in NotifyDNSPushTestResult.
        /// </summary>
        /// <param name="Request">The TestDNSPush request.</param>
        /// <param name="OCPPNode">The node that sends the notifications.</param>
        public async Task<OCPPv1_6.CP.TestDNSPushResponse> TestDNSPush(OCPPv1_6.CS.TestDNSPushRequest            Request,
                                                                      OCPPv1_6.NetworkingNode.INetworkingNode   OCPPNode)
        {

            Int32? server = null;

            if (Request.Server is UInt32 place)
            {
                if (!TryServerOf(place, out var index, out var unknown))
                    return OCPPv1_6.CP.TestDNSPushResponse.Rejected(Request, DNSQueryRefusals.UnknownServer, unknown);
                server = index;
            }

            var askedBy  = Request.NetworkPath.Source;
            var started  = await node.StartDNSPushTestAsync(
                                     Request.TestRequestId,
                                     Request.Name,
                                     Request.Expect,
                                     Request.Type,
                                     server,
                                     Request.Timeout,
                                     $"'{askedBy}' over OCPP",
                                     async notification => {

                                         var told = new OCPPv1_6.CP.NotifyDNSPushTestResultRequest(
                                                        Destination:       SourceRouting.To(askedBy),
                                                        TestRequestId:     Request.TestRequestId,
                                                        Stage:             notification.Value<String>("stage") ?? "Completed",
                                                        Outcome:           notification.Value<String>("outcome"),
                                                        Server:            notification.Value<Int32?>("server") is Int32 index
                                                                               ? (UInt32) index + 1
                                                                               : null,
                                                        Transport:         notification.Value<String>("transport"),
                                                        SubscribedAt:      TimestampOf(notification, "subscribedAt"),
                                                        ReceivedAt:        TimestampOf(notification, "receivedAt"),
                                                        Records:           notification["records"] is JArray
                                                                               ? RecordsOf(notification).Select(record => new OCPPv1_6.DNSAnswer(record.Name, record.Type, record.TimeToLive, record.Value))
                                                                               : null,
                                                        DNSSEC:            notification.Value<String>("dnssec"),
                                                        Error:             notification.Value<String>("error"),
                                                        RequestId:         OCPPNode.OCPP.NextRequestId,
                                                        RequestTimestamp:  node.TimeProvider.GetUtcNow(),
                                                        RequestTimeout:    OCPPNode.OCPP.DefaultRequestTimeout,
                                                        EventTrackingId:   EventTracking_Id.New,
                                                        NetworkPath:       NetworkPath.Empty
                                                    );

                                         var response = await OCPPNode.OCPP.OUT.NotifyDNSPushTestResult(told);

                                         if (response.Result.ResultCode != ResultCode.OK)
                                             node.Log.Warning($"'{askedBy}' was not told {told.Stage} of the DNS Push test {Request.TestRequestId}: " +
                                                              $"{response.Result.Description ?? response.Result.ResultCode.ToString()}",
                                                              "dns", "push", "ocpp");

                                     }
                                 );

            if (started.Value<String>("refused") is String reasonCode)
                return OCPPv1_6.CP.TestDNSPushResponse.Rejected(Request, reasonCode, started.Value<String>("error") ?? reasonCode);

            return new OCPPv1_6.CP.TestDNSPushResponse(
                       Request,
                       OCPPv1_6.GenericStatus.Accepted,
                       SerializationFormat: Request.SerializationFormat
                   );

        }

        #endregion


        #region (private) TryServerOf(ServerId, ...) / TryServerOf(Place, ...)

        /// <summary>
        /// A name server by the id of its DNSServerController, as its place in the list,
        /// counted from 0.
        /// </summary>
        private Boolean TryServerOf(String       ServerId,
                                    out Int32    Index,
                                    out String   Unknown)
        {

            var ids  = node.DNSServerIds;
            Index    = ids.ToList().FindIndex(id => String.Equals(id, ServerId, StringComparison.OrdinalIgnoreCase));
            Unknown  = ids.Count == 0
                           ? $"This {node.Kind.Name} has no name servers."
                           : $"'{ServerId}' is none of this {node.Kind.Name}'s name servers, which are {String.Join(", ", ids)}.";

            return Index >= 0;

        }

        /// <summary>
        /// A name server by its place in dns.servers, counted from 1, as its place in the
        /// list, counted from 0.
        /// </summary>
        private Boolean TryServerOf(UInt32      Place,
                                    out Int32   Index,
                                    out String  Unknown)
        {

            var count  = node.DNSServerIds.Count;
            Index      = (Int32) Place - 1;
            Unknown    = count == 0
                             ? $"This {node.Kind.Name} has no name servers."
                             : $"This {node.Kind.Name} has no name server number {Place}, only {count}.";

            return Place >= 1 && Place <= count;

        }

        #endregion

        #region (private static) Entries / TextsOf / TimestampOf / CountOf / RecordsOf

        private static IEnumerable<JObject> Entries(JObject JSON, String Key)
            => (JSON[Key] as JArray ?? []).OfType<JObject>();

        private static IEnumerable<String>? TextsOf(JObject JSON, String Key)
            => JSON[Key] is JArray texts
                   ? texts.Select(text => text.ToString()).ToArray()
                   : null;

        private static DateTimeOffset? TimestampOf(JObject JSON, String Key)
            => JSON[Key] is JToken { Type: not JTokenType.Null } token &&
               DateTimeOffset.TryParse(token.Type == JTokenType.Date
                                           ? token.Value<DateTime>().ToUniversalTime().ToString("o", CultureInfo.InvariantCulture)
                                           : token.ToString(),
                                       CultureInfo.InvariantCulture,
                                       DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                                       out var timestamp)
                   ? timestamp
                   : null;

        private static UInt32? CountOf(JObject JSON, String Key)
            => JSON.Value<Int64?>(Key) is Int64 count
                   ? (UInt32) Math.Clamp(count, 0, UInt32.MaxValue)
                   : null;

        private static IEnumerable<QueryDNSRecord> RecordsOf(JObject JSON)
            => Entries(JSON, "records").
                   Select(record => new QueryDNSRecord(record.Value<String>("name")  ?? "",
                                                       record.Value<String>("type")  ?? "",
                                                       TimeSpan.FromSeconds(Math.Max(0, record.Value<Int64>("timeToLive"))),
                                                       record.Value<String>("value") ?? ""));

        #endregion

    }

}
