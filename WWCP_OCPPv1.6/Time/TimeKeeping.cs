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

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.Messaging;
using org.GraphDefined.Vanaheimr.Hermod.DNS;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv1_6.CP;
using cloud.charging.open.protocols.OCPPv1_6.CS;
using cloud.charging.open.protocols.OCPPv1_6.NetworkingNode;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6
{

    /// <summary>
    /// A <see cref="TimeKeeper"/> within a node: it hears what the central system says about the time, tells
    /// it when the clock was set, and asks the time servers when the central system wants it to.
    /// </summary>
    public sealed class TimeKeeping
    {

        #region Data

        // Longer than any response takes on its way out.
        private static readonly TimeSpan  untilTheResponseIsOut  = TimeSpan.FromSeconds(30);

        private readonly AOCPPNetworkingNode                                 node;
        private readonly ConcurrentDictionary<Object, TaskCompletionSource>  responses  = new (ReferenceEqualityComparer.Instance);

        // When the CSMS was asked for the time. The clock may be set until it has answered.
        private readonly ConditionalWeakTable<Object, Stopwatch>             sentAt     = [];

        #endregion

        #region Properties

        /// <summary>
        /// Keeps the time.
        /// </summary>
        public TimeKeeper  Keeper    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Keep the time of a node.
        /// </summary>
        /// <param name="Node">The node. Its clock has to be a <see cref="SynchronizedClock"/>.</param>
        /// <param name="Groups">Its time servers.</param>
        /// <param name="ComesFromItsCSMS">Whether something came over the connection to the central system of this node.</param>
        /// <param name="QueueSecurityEvent">Tells the central system about a security event.</param>
        public TimeKeeping(AOCPPNetworkingNode                    Node,
                           IEnumerable<TimeServerGroup>           Groups,
                           Func<IMessageConnection?, Boolean>     ComesFromItsCSMS,
                           Func<SecurityEvent, String, Task>  QueueSecurityEvent)
        {

            if (Node.Clock is not SynchronizedClock clock)
                throw new ArgumentException($"The clock of '{Node.Id}' can not be set: give a {nameof(SynchronizedClock)} to its constructor!", nameof(Node));

            this.node    = Node;

            this.Keeper  = new TimeKeeper(
                               clock,
                               Node.DNSClient as DNSClient ?? new DNSClient(),
                               Groups,
                               (by, source) => QueueSecurityEvent(
                                                   SecurityEvent.SettingSystemTime,
                                                   String.Create(CultureInfo.InvariantCulture, $"The clock was set by {by.TotalSeconds:+0.###;-0.###} seconds ({source}).")
                                               )
                           );

            #region What time is it?

            Node.OCPP.OUT.OnBootNotificationRequestSent     += (timestamp, sender, connection, request, sent, ct) => ItIsSent(request);
            Node.OCPP.OUT.OnHeartbeatRequestSent            += (timestamp, sender, connection, request, sent, ct) => ItIsSent(request);

            Node.OCPP.IN.OnBootNotificationResponseReceived += (timestamp, sender, connection, request, response, runtime, ct) =>

                response.Result.ResultCode == ResultCode.OK     &&
                response.Status != RegistrationStatus.Rejected  &&
                ComesFromItsCSMS(connection)
                    ? Keeper.TheCSMSSaid(response.CurrentTime, SinceItWasSent(request))
                    : Task.CompletedTask;

            Node.OCPP.IN.OnHeartbeatResponseReceived        += (timestamp, sender, connection, request, response, runtime, ct) =>

                response.Result.ResultCode == ResultCode.OK     &&
                ComesFromItsCSMS(connection)
                    ? Keeper.TheCSMSSaid(response.CurrentTime, SinceItWasSent(request))
                    : Task.CompletedTask;

            #endregion

            #region What was asked for is told after the response

            Node.OCPP.OUT.OnSyncNetworkTimeResponseSent += (timestamp, sender, connection, request, response, runtime, sent, ct) => IsOut(request, sent);
            Node.OCPP.OUT.OnTestTimeServerResponseSent  += (timestamp, sender, connection, request, response, runtime, sent, ct) => IsOut(request, sent);

            #endregion

        }

        #endregion


        #region (private) ItIsSent(Request) / SinceItWasSent(Request)

        private Task ItIsSent(Object Request)
        {
            sentAt.AddOrUpdate(Request, Stopwatch.StartNew());
            return Task.CompletedTask;
        }

        private TimeSpan SinceItWasSent(Object Request)

            => sentAt.TryGetValue(Request, out var stopwatch)
                   ? stopwatch.Elapsed
                   : TimeSpan.Zero;

        #endregion


        #region SyncNetworkTime(Request) / TestTimeServer(Request)

        /// <summary>
        /// Ask a group of time servers now, and tell the central system what came of it.
        /// </summary>
        public Task<SyncNetworkTimeResponse> SyncNetworkTime(SyncNetworkTimeRequest Request)
        {

            var isOut   = Expect(Request);

            var whyNot  = Keeper.Synchronize(
                              Request.GroupOrLegal,
                              round => Tell(isOut, Request.NetworkPath.Source, Request.NetworkTimeRequestId, Round: WithoutClientIds(round))
                          );

            return Task.FromResult(
                       whyNot is null
                           ? SyncNetworkTimeResponse.Accepted(Request)
                           : SyncNetworkTimeResponse.Rejected(Request, whyNot.Value.ReasonCode, whyNot.Value.Text)
                   );

        }

        /// <summary>
        /// Ask one time server now, and tell the central system what came of it.
        /// </summary>
        public Task<TestTimeServerResponse> TestTimeServer(TestTimeServerRequest Request)
        {

            // It is named by its group and its host name: OCPP 1.6 has no device model with other names for it.
            var group   = Keeper.Groups. FirstOrDefault(one => String.Equals(one.Id, Request.GroupOrLegal, StringComparison.OrdinalIgnoreCase));
            var server  = group?.Servers.FirstOrDefault(one => String.Equals(one.Id,                        Request.Server, StringComparison.OrdinalIgnoreCase) ||
                                                              String.Equals(one.EndPoint.Hostname.Trimmed, Request.Server, StringComparison.OrdinalIgnoreCase));

            if (group is null)
                return Task.FromResult(TestTimeServerResponse.Rejected(Request, "UnknownGroup",  $"There is no group '{Request.GroupOrLegal}' of time servers here!"));

            if (server is null)
                return Task.FromResult(TestTimeServerResponse.Rejected(Request, "UnknownServer", $"There is no time server '{Request.Server}' in the group '{group.Id}'!"));

            var isOut   = Expect(Request);

            var whyNot  = Keeper.Test(
                              server.Id,
                              test => Tell(isOut, Request.NetworkPath.Source, Request.NetworkTimeRequestId, Test: WithoutClientId(test))
                          );

            return Task.FromResult(
                       whyNot is null
                           ? TestTimeServerResponse.Accepted(Request)
                           : TestTimeServerResponse.Rejected(Request, whyNot.Value.ReasonCode, whyNot.Value.Text)
                   );

        }

        #endregion

        #region (private, static) WithoutClientIds(Round) / WithoutClientId(Test)

        // The names of the time servers are those of the device model, which OCPP 1.6 does not have.

        private static NetworkTimeRound WithoutClientIds(NetworkTimeRound Round)

            => new (Round.Group,
                    Round.OK,
                    Round.Duration,
                    Round.Answered,
                    Round.Required,
                    Round.Clients.Select(client => new NetworkTimeClient(
                                                       client.Host,
                                                       client.OK,
                                                       null,
                                                       client.Offset,
                                                       client.RoundTrip,
                                                       client.KeyExchange,
                                                       client.Preflight,
                                                       client.SignedResponse,
                                                       client.Error
                                                   )),
                    Round.Offset,
                    Round.Spread,
                    Round.DeviationExceeded,
                    Round.LegalTime,
                    Round.LegalTimeReason,
                    Round.Error,
                    Round.Agreeing);


        private static TimeServerTest WithoutClientId(TimeServerTest Test)

            => new (Host:       Test.Host,
                    OK:         Test.OK,
                    Duration:   Test.Duration,
                    Steps:      Test.Steps,
                    FailedAt:   Test.FailedAt,
                    Offset:     Test.Offset,
                    RoundTrip:  Test.RoundTrip);

        #endregion

        #region (private) Expect(Request) / IsOut(Request, Sent) / Tell(...)

        private Task Expect(Object Request)
        {
            var isOut           = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            responses[Request]  = isOut;
            return isOut.Task;
        }

        private Task IsOut(Object              Request,
                           SentMessageResults  Sent)
        {

            if (responses.TryRemove(Request, out var isOut))
            {
                if (Sent == SentMessageResults.Success)
                    isOut.TrySetResult();
                else
                    isOut.TrySetCanceled();
            }

            return Task.CompletedTask;

        }

        private async Task Tell(Task                IsOut,
                                NetworkingNode_Id   WhoAsked,
                                Int32               NetworkTimeRequestId,
                                NetworkTimeRound?   Round   = null,
                                TimeServerTest?     Test    = null)
        {

            await IsOut.WaitAsync(untilTheResponseIsOut);

            await node.OCPP.OUT.NotifyNetworkTimeResult(
                      new NotifyNetworkTimeResultRequest(
                          Destination:           SourceRouting.To(WhoAsked),
                          NetworkTimeRequestId:  NetworkTimeRequestId,
                          GeneratedAt:           node.Now,
                          Round:                 Round,
                          Test:                  Test,
                          RequestId:             node.OCPP.NextRequestId,
                          RequestTimestamp:      node.Now,
                          RequestTimeout:        node.OCPP.DefaultRequestTimeout,
                          NetworkPath:           NetworkPath.From(node.Id)
                      )
                  );

        }

        #endregion

    }

}
