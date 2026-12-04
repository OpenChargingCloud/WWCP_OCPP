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

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv1_6.CP;
using cloud.charging.open.protocols.OCPPv1_6.CS;
using cloud.charging.open.protocols.OCPPv1_6.tests.ChargePoint;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.tests.CentralSystem
{

    /// <summary>
    /// TestConnection, GetConnections and CloseConnection of OCPP 1.6 (CSMS
    /// Migration, section 5) over a connection: answered at once, with a
    /// reason where nothing is there, and a test told afterwards.
    /// </summary>
    [TestFixture]
    public class CS_Messages_ConnectionExtensions_Tests : AChargePointTests
    {

        #region ATestConnectionIsToldAfterwards()

        /// <summary>
        /// The peer and the endpoint reach the charge point, and the outcome
        /// of the test the central system.
        /// </summary>
        [Test]
        public async Task ATestConnectionIsToldAfterwards()
        {

            Assert.That(testCentralSystem01,  Is.Not.Null);
            Assert.That(chargePoint1,         Is.Not.Null);

            var chargePoint  = chargePoint1!;
            var told         = new TaskCompletionSource<CP.NotifyConnectionTestResultRequest>(TaskCreationOptions.RunContinuationsAsynchronously);
            var asked        = new List<CS.TestConnectionRequest>();
            CS.NotifyConnectionTestResultResponse? sent = null;

            testCentralSystem01!.OCPP.IN.OnNotifyConnectionTestResultRequestReceived += (timestamp, sender, connection, request, ct) => {
                told.TrySetResult(request);
                return Task.CompletedTask;
            };

            chargePoint.TestConnectionProcessor = (timestamp, sender, connection, request, ct) => {

                asked.Add(request);

                _ = Task.Run(async () => {

                    await Task.Delay(50);

                    sent = await chargePoint.NotifyConnectionTestResult(
                               request.ConnectionTestRequestId,
                               DateTimeOffset.UtcNow,
                               new ConnectionTest(
                                   Peer:          request.Peer,
                                   ConnectionId:  request.ConnectionId ?? "8f3c2a1e",
                                   URL:           "wss://ocpp.newcpo.example.net/cp001",
                                   OK:            false,
                                   Duration:      0.031m,
                                   Steps:         [
                                                      new ConnectionTestStep(0.000m, ConnectionTestStep.Configuration, ConnectionTestStep.Info,  "OCPP 1.6 to wss://ocpp.newcpo.example.net/cp001."),
                                                      new ConnectionTestStep(0.031m, ConnectionTestStep.Connection,    ConnectionTestStep.Error, "The TCP connection to ocpp.newcpo.example.net:443 was refused.")
                                                  ],
                                   FailedAt:      ConnectionTestStep.Connection
                               )
                           );

                });

                return Task.FromResult(CP.TestConnectionResponse.Accepted(request));

            };

            var response      = await testCentralSystem01.TestConnection(
                                          Destination:              SourceRouting.To(chargePoint.Id),
                                          ConnectionTestRequestId:  4713,
                                          Peer:                     "csms-new",
                                          ConnectionId:             "8f3c2a1e"
                                      );

            if (await Task.WhenAny(told.Task, Task.Delay(TimeSpan.FromSeconds(10))) != told.Task)
                Assert.Fail($"The central system was told nothing; the charge point's sending came back with: {sent?.Result}");

            var notification  = await told.Task;

            Assert.Multiple(() => {

                Assert.That(response.Result.ResultCode,              Is.EqualTo(ResultCode.OK));
                Assert.That(response.Status,                         Is.EqualTo(GenericStatus.Accepted));

                Assert.That(asked.Single().Peer,                     Is.EqualTo("csms-new"));
                Assert.That(asked.Single().ConnectionId,             Is.EqualTo("8f3c2a1e"));

                Assert.That(notification.ConnectionTestRequestId,    Is.EqualTo(4713));
                Assert.That(notification.Test.OK,                    Is.False);
                Assert.That(notification.Test.FailedAt,              Is.EqualTo("Connection"));
                Assert.That(notification.Test.Steps.Last().Level,    Is.EqualTo("Error"));

            });

        }

        #endregion

        #region GetConnectionsAndCloseConnectionAreAnswered()

        /// <summary>
        /// The connections a processor lists reach the central system, and so
        /// does the answer to a CloseConnection.
        /// </summary>
        [Test]
        public async Task GetConnectionsAndCloseConnectionAreAnswered()
        {

            Assert.That(testCentralSystem01,  Is.Not.Null);
            Assert.That(chargePoint1,         Is.Not.Null);

            var chargePoint  = chargePoint1!;
            var closing      = new List<CS.CloseConnectionRequest>();

            chargePoint.GetConnectionsProcessor = (timestamp, sender, connection, request, ct)

                => Task.FromResult(
                       CP.GetConnectionsResponse.From(
                           request,
                           [
                               new ConnectionInfo(
                                   ConnectionId:    "a1d07b44",
                                   Direction:       ConnectionInfo.Outbound,
                                   OCPPVersion:     ConnectionInfo.OCPP16,
                                   Enabled:         true,
                                   ConnectionMode:  ConnectionInfo.OnDemand,
                                   State:           ConnectionInfo.Connected,
                                   Peer:            "csms-old",
                                   Transport:       ConnectionInfo.SSH,
                                   Self:            true
                               )
                           ]
                       )
                   );

            chargePoint.CloseConnectionProcessor = (timestamp, sender, connection, request, ct) => {
                closing.Add(request);
                return Task.FromResult(CP.CloseConnectionResponse.Rejected(request, "SecurityError", "Not yours to close."));
            };

            var listed  = await testCentralSystem01!.GetConnections (SourceRouting.To(chargePoint.Id));
            var closed  = await testCentralSystem01. CloseConnection(SourceRouting.To(chargePoint.Id), "a1d07b44", "Migrated.");

            Assert.Multiple(() => {

                Assert.That(listed.Result.ResultCode,                     Is.EqualTo(ResultCode.OK));
                Assert.That(listed.Connections.Single().ConnectionId,     Is.EqualTo("a1d07b44"));
                Assert.That(listed.Connections.Single().Transport,        Is.EqualTo("SSH"));
                Assert.That(listed.Connections.Single().Self,             Is.True);

                Assert.That(closing.Single().Reason,                      Is.EqualTo("Migrated."));
                Assert.That(closed.Status,                                Is.EqualTo(GenericStatus.Rejected));
                Assert.That(closed.StatusInfo?.ReasonCode,                Is.EqualTo("SecurityError"));

            });

        }

        #endregion

        #region AChargePointWithNothingToTestListOrCloseSaysSo()

        /// <summary>
        /// A charge point given no processors says why - with a status info,
        /// which responses of OCPP 1.6 otherwise lack.
        /// </summary>
        [Test]
        public async Task AChargePointWithNothingToTestListOrCloseSaysSo()
        {

            Assert.That(testCentralSystem01,  Is.Not.Null);
            Assert.That(chargePoint1,         Is.Not.Null);

            chargePoint1!.TestConnectionProcessor   = null;
            chargePoint1. GetConnectionsProcessor   = null;
            chargePoint1. CloseConnectionProcessor  = null;

            var tested  = await testCentralSystem01!.TestConnection (SourceRouting.To(chargePoint1.Id), 2, "csms-new");
            var listed  = await testCentralSystem01. GetConnections (SourceRouting.To(chargePoint1.Id), true);
            var closed  = await testCentralSystem01. CloseConnection(SourceRouting.To(chargePoint1.Id), "a1d07b44");

            Assert.Multiple(() => {
                Assert.That(tested.Status,                  Is.EqualTo(GenericStatus.Rejected));
                Assert.That(tested.StatusInfo?.ReasonCode,  Is.EqualTo("UnknownPeer"));
                Assert.That(listed.Connections,             Is.Empty);
                Assert.That(closed.Status,                  Is.EqualTo(GenericStatus.Rejected));
                Assert.That(closed.StatusInfo?.ReasonCode,  Is.EqualTo("UnknownConnection"));
            });

        }

        #endregion

        #region TheConnectionExtensionsAreSentAsJSONOnly(SerializationFormat)

        /// <summary>
        /// Asked to send them in another format, the central system answers
        /// itself with a formation violation - not with null - and nothing
        /// reaches the charge point.
        /// </summary>
        [TestCase(SerializationFormats.JSON_UTF8_Binary)]
        [TestCase(SerializationFormats.BinaryCompact)]
        public async Task TheConnectionExtensionsAreSentAsJSONOnly(SerializationFormats SerializationFormat)
        {

            Assert.That(testCentralSystem01,  Is.Not.Null);
            Assert.That(chargePoint1,         Is.Not.Null);

            var chargePoint  = chargePoint1!;

            var tested   = await testCentralSystem01!.TestConnection (SourceRouting.To(chargePoint.Id), 1, "csms-new", SerializationFormat: SerializationFormat);
            var listed   = await testCentralSystem01. GetConnections (SourceRouting.To(chargePoint.Id),                SerializationFormat: SerializationFormat);
            var closed   = await testCentralSystem01. CloseConnection(SourceRouting.To(chargePoint.Id), "a1d07b44",   SerializationFormat: SerializationFormat);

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

    }

}
