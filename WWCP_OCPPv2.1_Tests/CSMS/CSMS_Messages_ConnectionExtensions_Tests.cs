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

using NUnit.Framework;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.tests.ChargingStation;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.CSMS
{

    /// <summary>
    /// TestConnection, GetConnections and CloseConnection of the white paper
    /// "CSMS Migration", section 5, over a connection: the CSMS asks, the
    /// station answers at once, and tells the outcome of a test afterwards in
    /// a NotifyConnectionTestResult request carrying the CSMS's requestId.
    /// </summary>
    /// <remarks>
    /// The station's processors stand in for a node's peers here, as the
    /// DeviceModelBridge of WWCP_OCPP_Node does in a node.
    /// </remarks>
    [TestFixture]
    public class CSMS_Messages_ConnectionExtensions_Tests : AChargingStationTests
    {

        #region ATestConnectionIsAnsweredAtOnceAndToldAfterwards()

        /// <summary>
        /// Accepted at once, and the outcome of the test arrives at the CSMS
        /// with the requestId it chose, its steps in the order they happened.
        /// </summary>
        [Test]
        public async Task ATestConnectionIsAnsweredAtOnceAndToldAfterwards()
        {

            Assert.That(testCSMS1,         Is.Not.Null);
            Assert.That(chargingStation1,  Is.Not.Null);

            var station  = chargingStation1!;
            var told     = Told(testCSMS1!);
            var asked    = new List<TestConnectionRequest>();

            station.TestConnectionProcessor = (timestamp, sender, connection, request, cancellationToken) => {

                asked.Add(request);

                // Told afterwards, as a node's test is.
                _ = Task.Run(async () => {

                    await Task.Delay(50);

                    await station.NotifyConnectionTestResult(
                              request.ConnectionTestRequestId,
                              DateTimeOffset.UtcNow,
                              new ConnectionTest(
                                  Peer:          request.Peer,
                                  ConnectionId:  request.ConnectionId ?? "8f3c2a1e",
                                  URL:           "wss://ocpp.newcpo.example.net/DE*NEW*E000123",
                                  OK:            true,
                                  Duration:      2.412m,
                                  Steps:         [
                                                     new ConnectionTestStep(0.000m, ConnectionTestStep.Configuration,        ConnectionTestStep.Info,   "OCPP 2.1 to wss://ocpp.newcpo.example.net/DE*NEW*E000123, as 'DE*NEW*E000123' with a password."),
                                                     new ConnectionTestStep(0.088m, ConnectionTestStep.ServerAuthentication, ConnectionTestStep.Notice, "TLSv1.3; the chain ends at a root of the station's connections."),
                                                     new ConnectionTestStep(0.131m, ConnectionTestStep.Probe,                ConnectionTestStep.Notice, "Heartbeat answered: the clocks are 0.4 s apart."),
                                                     new ConnectionTestStep(2.412m, ConnectionTestStep.Close,                ConnectionTestStep.Notice, "Closed. The connection can be made.")
                                                 ],
                                  Subprotocol:   "ocpp2.1",
                                  ServerKeyPin:  "spki:4f2a9c"
                              )
                          );

                });

                return Task.FromResult(TestConnectionResponse.Accepted(request));

            };

            var response      = await testCSMS1!.TestConnection(
                                          Destination:              SourceRouting.To(station.Id),
                                          ConnectionTestRequestId:  17,
                                          Peer:                     "csms-new"
                                      );

            var notification  = await told.Task.WaitAsync(TimeSpan.FromSeconds(10));

            Assert.Multiple(() => {

                Assert.That(response.Result.ResultCode,              Is.EqualTo(ResultCode.OK));
                Assert.That(response.Status,                         Is.EqualTo(GenericStatus.Accepted));

                Assert.That(asked,                                   Has.Count.EqualTo(1));
                Assert.That(asked[0].Peer,                           Is.EqualTo("csms-new"));
                Assert.That(asked[0].ConnectionId,                   Is.Null, "no connection id is the peer's first, and none is sent");

                Assert.That(notification.ConnectionTestRequestId,    Is.EqualTo(17));
                Assert.That(notification.Test.Peer,                  Is.EqualTo("csms-new"));
                Assert.That(notification.Test.ConnectionId,          Is.EqualTo("8f3c2a1e"));
                Assert.That(notification.Test.OK,                    Is.True);
                Assert.That(notification.Test.FailedAt,              Is.Null);
                Assert.That(notification.Test.Subprotocol,           Is.EqualTo("ocpp2.1"));
                Assert.That(notification.Test.ServerKeyPin,          Is.EqualTo("spki:4f2a9c"));
                Assert.That(notification.Test.Steps.Select(step => step.Stage),
                            Is.EqualTo(new[] { "Configuration", "ServerAuthentication", "Probe", "Close" }));

            });

        }

        #endregion

        #region GetConnectionsListsTheConnections()

        /// <summary>
        /// Answered at once with the station's connections, the one the request
        /// came over marked as itself.
        /// </summary>
        [Test]
        public async Task GetConnectionsListsTheConnections()
        {

            Assert.That(testCSMS1,         Is.Not.Null);
            Assert.That(chargingStation1,  Is.Not.Null);

            var station  = chargingStation1!;
            var asked    = new List<GetConnectionsRequest>();
            var since    = new DateTimeOffset(2026, 12, 2, 10, 16, 0, TimeSpan.Zero);

            station.GetConnectionsProcessor = (timestamp, sender, connection, request, cancellationToken) => {

                asked.Add(request);

                return Task.FromResult(
                           GetConnectionsResponse.From(
                               request,
                               [
                                   new ConnectionInfo(
                                       ConnectionId:        "8f3c2a1e",
                                       Direction:           ConnectionInfo.Outbound,
                                       OCPPVersion:         ConnectionInfo.OCPP21,
                                       Enabled:             true,
                                       ConnectionMode:      ConnectionInfo.Persistent,
                                       State:               ConnectionInfo.Connected,
                                       Peer:                "csms-new",
                                       Role:                ConnectionInfo.Primary,
                                       URL:                 "wss://ocpp.newcpo.example.net/DE*NEW*E000123",
                                       Since:               since,
                                       RegistrationStatus:  "Accepted",
                                       Subprotocol:         "ocpp2.1",
                                       Transport:           ConnectionInfo.WebSocket,
                                       Self:                true
                                   ),
                                   new ConnectionInfo(
                                       ConnectionId:        "a1d07b44",
                                       Direction:           ConnectionInfo.Outbound,
                                       OCPPVersion:         ConnectionInfo.OCPP21,
                                       Enabled:             true,
                                       ConnectionMode:      ConnectionInfo.OnDemand,
                                       State:               ConnectionInfo.Standby,
                                       Peer:                "csms-old",
                                       Role:                ConnectionInfo.Service
                                   )
                               ]
                           )
                       );

            };

            var response = await testCSMS1!.GetConnections(
                                     Destination:      SourceRouting.To(station.Id),
                                     IncludeInactive:  true
                                 );

            Assert.Multiple(() => {

                Assert.That(response.Result.ResultCode,                    Is.EqualTo(ResultCode.OK));

                Assert.That(asked.Single().IncludeInactive,                Is.True);

                Assert.That(response.Connections.Select(c => c.ConnectionId),  Is.EqualTo(new[] { "8f3c2a1e", "a1d07b44" }));
                Assert.That(response.Connections.First().Self,             Is.True);
                Assert.That(response.Connections.First().Since,            Is.EqualTo(since));
                Assert.That(response.Connections.First().Role,             Is.EqualTo("Primary"));
                Assert.That(response.Connections.Last(). Self,             Is.Null);
                Assert.That(response.Connections.Last(). State,            Is.EqualTo("Standby"));
                Assert.That(response.Connections.Last(). ConnectionMode,   Is.EqualTo("OnDemand"));

            });

        }

        #endregion

        #region CloseConnectionNamesTheConnectionAndWhy()

        /// <summary>
        /// The connection to close and why reach the station, and its answer
        /// the CSMS.
        /// </summary>
        [Test]
        public async Task CloseConnectionNamesTheConnectionAndWhy()
        {

            Assert.That(testCSMS1,         Is.Not.Null);
            Assert.That(chargingStation1,  Is.Not.Null);

            var station  = chargingStation1!;
            var asked    = new List<CloseConnectionRequest>();

            station.CloseConnectionProcessor = (timestamp, sender, connection, request, cancellationToken) => {
                asked.Add(request);
                return Task.FromResult(CloseConnectionResponse.Accepted(request));
            };

            var response = await testCSMS1!.CloseConnection(
                                     Destination:   SourceRouting.To(station.Id),
                                     ConnectionId:  "a1d07b44",
                                     Reason:        "Migrated to NEWCPO."
                                 );

            Assert.Multiple(() => {
                Assert.That(response.Result.ResultCode,     Is.EqualTo(ResultCode.OK));
                Assert.That(response.Status,                Is.EqualTo(GenericStatus.Accepted));
                Assert.That(asked.Single().ConnectionId,    Is.EqualTo("a1d07b44"));
                Assert.That(asked.Single().Reason,          Is.EqualTo("Migrated to NEWCPO."));
            });

        }

        #endregion

        #region AStationWithNothingToTestListOrCloseSaysSo()

        /// <summary>
        /// A station that is given no processors - no peers - says so, and
        /// nothing follows.
        /// </summary>
        [Test]
        public async Task AStationWithNothingToTestListOrCloseSaysSo()
        {

            Assert.That(testCSMS1,         Is.Not.Null);
            Assert.That(chargingStation1,  Is.Not.Null);

            var station  = chargingStation1!;

            station.TestConnectionProcessor   = null;
            station.GetConnectionsProcessor   = null;
            station.CloseConnectionProcessor  = null;

            var tested  = await testCSMS1!.TestConnection (SourceRouting.To(station.Id), 1, "csms-new");
            var listed  = await testCSMS1. GetConnections (SourceRouting.To(station.Id));
            var closed  = await testCSMS1. CloseConnection(SourceRouting.To(station.Id), "a1d07b44");

            Assert.Multiple(() => {
                Assert.That(tested.Status,                  Is.EqualTo(GenericStatus.Rejected));
                Assert.That(tested.StatusInfo?.ReasonCode,  Is.EqualTo("UnknownPeer"));
                Assert.That(listed.Result.ResultCode,       Is.EqualTo(ResultCode.OK));
                Assert.That(listed.Connections,             Is.Empty);
                Assert.That(closed.Status,                  Is.EqualTo(GenericStatus.Rejected));
                Assert.That(closed.StatusInfo?.ReasonCode,  Is.EqualTo("UnknownConnection"));
            });

        }

        #endregion

        #region TheConnectionExtensionsAreSentAsJSONOnly(SerializationFormat)

        /// <summary>
        /// Asked to send them in another format, the CSMS answers itself with
        /// a formation violation - not with null - and nothing reaches the
        /// station.
        /// </summary>
        [TestCase(SerializationFormats.JSON_UTF8_Binary)]
        [TestCase(SerializationFormats.BinaryCompact)]
        public async Task TheConnectionExtensionsAreSentAsJSONOnly(SerializationFormats SerializationFormat)
        {

            Assert.That(testCSMS1,         Is.Not.Null);
            Assert.That(chargingStation1,  Is.Not.Null);

            var station  = chargingStation1!;

            var tested   = await testCSMS1!.TestConnection (SourceRouting.To(station.Id), 1, "csms-new", SerializationFormat: SerializationFormat);
            var listed   = await testCSMS1. GetConnections (SourceRouting.To(station.Id),                SerializationFormat: SerializationFormat);
            var closed   = await testCSMS1. CloseConnection(SourceRouting.To(station.Id), "a1d07b44",   SerializationFormat: SerializationFormat);

            Assert.Multiple(() => {
                Assert.That(tested,                     Is.Not.Null);
                Assert.That(listed,                     Is.Not.Null);
                Assert.That(closed,                     Is.Not.Null);
                Assert.That(tested?.Status,             Is.EqualTo(GenericStatus.Rejected));
                Assert.That(tested?.Result.ResultCode,  Is.EqualTo(ResultCode.FormationViolation));
                Assert.That(tested?.Result.Description, Does.Contain($"not as {SerializationFormat}"));
                Assert.That(listed?.Result.ResultCode,  Is.EqualTo(ResultCode.FormationViolation));
                Assert.That(closed?.Status,             Is.EqualTo(GenericStatus.Rejected));
                Assert.That(closed?.Result.ResultCode,  Is.EqualTo(ResultCode.FormationViolation));
            });

        }

        #endregion


        #region (private static) Told(CSMS)

        /// <summary>
        /// The first NotifyConnectionTestResult request the CSMS receives.
        /// </summary>
        private static TaskCompletionSource<NotifyConnectionTestResultRequest> Told(TestCSMSNode CSMS)
        {

            var told = new TaskCompletionSource<NotifyConnectionTestResultRequest>(TaskCreationOptions.RunContinuationsAsynchronously);

            CSMS.OCPP.IN.OnNotifyConnectionTestResultRequestReceived += (timestamp, sender, connection, request, cancellationToken) => {
                told.TrySetResult(request);
                return Task.CompletedTask;
            };

            return told;

        }

        #endregion

    }

}
