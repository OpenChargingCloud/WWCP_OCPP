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

using cloud.charging.open.protocols.OCPPv2_1.CSMS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// When the monitors of a charging station are asked, and what it comes with (N07, N08).
    /// </summary>
    public partial class TestChargingStationNode
    {

        #region Properties

        /// <summary>
        /// The MonitoringCtrlr of this node.
        /// </summary>
        public MonitoringCtrlr              MonitoringSettings    { get; }

        /// <summary>
        /// The periodic event streams of this node.
        /// </summary>
        public ChargingStationEventStreams  EventStreams          { get; }

        /// <summary>
        /// The monitors that are not asked now: all of them while monitoring is off or the CSMS has
        /// not accepted the station, and while the station is offline those that are not severe
        /// enough to wait for it (N07.FR.04, N08.FR.03).
        /// </summary>
        protected override Int32? MonitorsAskedNow

            => MonitoringSettings.Enabled == false || (Simulator.HasBooted && !IsAccepted)
                   ? -1
                   : Connectivity.IsOnline
                         ? null
                         : MonitoringSettings.OfflineQueuingSeverity;

        /// <summary>
        /// Only the node that charges itself knows when a transaction is under way.
        /// </summary>
        protected override Func<Component, Transaction_Id?>? TransactionsAtComponents

            => Simulator.HasBooted
                   ? component => EVSEs.Where (evse => evse.IsCharging && (component.EVSE is null || component.EVSE.Id == evse.Id)).
                                        Select(evse => evse.TransactionId).
                                        FirstOrDefault()
                   : null;

        #endregion


        #region (protected override) IntoStreams(Events)

        /// <inheritdoc/>
        protected override IReadOnlyList<EventData> IntoStreams(IReadOnlyList<EventData> Events)
            => EventStreams.Take(Events);

        #endregion

        #region (protected override) MonitorsChecked()

        /// <inheritdoc/>
        protected override void MonitorsChecked()
            => Memory?.Save();

        #endregion

        #region (internal) TellOfMonitors()

        /// <summary>
        /// Something has changed: ask the monitors at once, and do not wait for the maintenance.
        /// </summary>
        internal async Task TellOfMonitors()
        {

            if (VariableMonitors.All.Count == 0)
                return;

            try
            {
                await CheckMonitorsAsync();
            }
            catch (Exception e)
            {
                DebugX.LogException(e, $"Charging station '{Id}': checking its monitors");
            }

        }

        #endregion

        #region (private) MonitorsChanged()

        /// <summary>
        /// The CSMS has changed the monitors: open and close their event streams. A threshold may be
        /// exceeded already, and a periodic monitor needs its clock.
        /// </summary>
        private async Task MonitorsChanged()
        {
            await EventStreams.Update();
            await TellOfMonitors();
        }

        #endregion

        #region (private) WireEventStreams()

        private void WireEventStreams()
        {

            OCPP.IN.OnAdjustPeriodicEventStream += (timestamp,
                                                    sender,
                                                    connection,
                                                    request,
                                                    ct) => {

                var reason = EventStreams.Adjust(request.StreamId, request.Parameters);

                if (reason is null)
                {
                    Memory?.Save();
                    AfterTheResponse(request, EventStreams.Update);
                }

                return Task.FromResult(
                           new AdjustPeriodicEventStreamResponse(
                               request,
                               reason is null
                                   ? GenericStatus.Accepted
                                   : GenericStatus.Rejected,
                               reason
                           )
                       );

            };

            OCPP.OUT.OnAdjustPeriodicEventStreamResponseSent += (timestamp,
                                                                 sender,
                                                                 connection,
                                                                 request,
                                                                 response,
                                                                 runtime,
                                                                 sentMessageResult,
                                                                 ct) => ResponseSent(request, sentMessageResult);

            OCPP.IN.OnGetPeriodicEventStreams += (timestamp,
                                                  sender,
                                                  connection,
                                                  request,
                                                  ct)

                => Task.FromResult(
                       new GetPeriodicEventStreamsResponse(
                           request,
                           ConstantStreamData:  EventStreams.Open
                       )
                   );

            OCPP.OUT.OnSetMonitoringBaseResponseSent       += (timestamp, sender, connection, request, response, runtime, sentMessageResult, ct)
                => ResponseSent(request, sentMessageResult);

            OCPP.OUT.OnClearVariableMonitoringResponseSent += (timestamp, sender, connection, request, response, runtime, sentMessageResult, ct)
                => ResponseSent(request, sentMessageResult);

        }

        #endregion

        #region (internal) HardWireMonitors()

        /// <summary>
        /// The CSMS hears of every fault of a connector, whether it wants to or not.
        /// </summary>
        internal void HardWireMonitors()
        {

            if (VariableMonitors.All.Any(monitor => monitor.Origin == EventNotificationType.HardWiredMonitor))
                return;

            foreach (var evse in EVSEs.OrderBy(evse => evse.Id))
                foreach (var connector in evse.Connectors.OrderBy(connector => connector.Id))
                    VariableMonitors.HardWire(
                        new SetMonitoringData(
                            Value:         1,
                            MonitorType:   MonitorType.Delta,
                            Severity:      Severities.Critical,
                            Component:     new Component("Connector", EVSE: new EVSE(evse.Id, connector.Id)),
                            Variable:      new Variable ("Problem")
                        )
                    );

        }

        #endregion

    }

}
