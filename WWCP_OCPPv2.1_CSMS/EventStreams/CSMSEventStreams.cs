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

using System.Collections.Concurrent;

using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// The periodic event streams the charging stations of a CSMS have opened, and the monitors they
    /// belong to (N11 - N15).
    /// </summary>
    /// <remarks>
    /// The values of a stream say neither what was monitored nor how severe it is. A CSMS knows this
    /// from the monitors it has set, and from the monitoring reports it asked for.
    /// </remarks>
    public sealed class CSMSEventStreams
    {

        #region Data

        private sealed record Monitor(Component Component, Variable Variable, Severities Severity, EventNotificationType Origin);

        private readonly ConcurrentDictionary<(NetworkingNode_Id, VariableMonitoring_Id),  Monitor>             monitors   = [];
        private readonly ConcurrentDictionary<(NetworkingNode_Id, PeriodicEventStream_Id), ConstantStreamData>  streams    = [];

        #endregion


        #region OpenAt(ChargingStationId)

        /// <summary>
        /// The streams a charging station has opened and not closed again.
        /// </summary>
        public IEnumerable<ConstantStreamData> OpenAt(NetworkingNode_Id ChargingStationId)

            => [.. streams.Where  (stream => stream.Key.Item1 == ChargingStationId).
                           Select (stream => stream.Value).
                           OrderBy(stream => stream.Id)];

        #endregion

        #region EventsOf(ChargingStationId, Message)

        /// <summary>
        /// The events a charging station would have sent one by one without a stream (N15.FR.03).
        /// </summary>
        /// <returns>Nothing for a stream that is not open, or whose monitor this CSMS does not know.</returns>
        public IReadOnlyList<EventData> EventsOf(NetworkingNode_Id                 ChargingStationId,
                                                 NotifyPeriodicEventStreamMessage  Message)
        {

            if (!streams. TryGetValue((ChargingStationId, Message.Id),                  out var stream) ||
                !monitors.TryGetValue((ChargingStationId, stream.VariableMonitoringId), out var monitor))
            {
                return [];
            }

            // The station never tells the ids of these events, and never hears of them.
            return [.. Message.StreamDataElements.Select(element => new EventData(
                                                                        EventId:                Event_Id.NewRandom,
                                                                        Timestamp:              Message.BaseTime + element.TimeOffset,
                                                                        Trigger:                EventTriggers.Periodic,
                                                                        ActualValue:            element.Values,
                                                                        EventNotificationType:  monitor.Origin,
                                                                        Component:              monitor.Component,
                                                                        Variable:               monitor.Variable,
                                                                        Severity:               monitor.Severity,
                                                                        VariableMonitoringId:   stream.VariableMonitoringId
                                                                    ))];

        }

        #endregion


        #region (internal) Open(...) / Close(...) / Forget(...)

        internal void Open(NetworkingNode_Id   ChargingStationId,
                           ConstantStreamData  Stream)
            => streams[(ChargingStationId, Stream.Id)] = Stream;

        internal void Close(NetworkingNode_Id       ChargingStationId,
                            PeriodicEventStream_Id  StreamId)
            => streams.TryRemove((ChargingStationId, StreamId), out _);

        /// <summary>
        /// A charging station has booted: it opens its streams once more. Its monitors are still there.
        /// </summary>
        internal void Forget(NetworkingNode_Id ChargingStationId)
        {
            foreach (var stream in streams.Keys.Where(key => key.Item1 == ChargingStationId))
                streams.TryRemove(stream, out _);
        }

        #endregion

        #region (internal) Know(...)

        /// <summary>
        /// A charging station has set monitors.
        /// </summary>
        internal void Know(NetworkingNode_Id                 ChargingStationId,
                           IEnumerable<SetMonitoringResult>  Results)
        {
            foreach (var result in Results)
                if (result.Status == SetMonitoringStatus.Accepted && result.VariableMonitoringId.HasValue)
                    monitors[(ChargingStationId, result.VariableMonitoringId.Value)] = new Monitor(
                                                                                           result.Component,
                                                                                           result.Variable,
                                                                                           result.Severity,
                                                                                           EventNotificationType.CustomMonitor
                                                                                       );
        }

        /// <summary>
        /// A charging station has reported monitors.
        /// </summary>
        internal void Know(NetworkingNode_Id            ChargingStationId,
                           IEnumerable<MonitoringData>  Reported)
        {
            foreach (var data in Reported)
                foreach (var monitor in data.VariableMonitorings)
                    monitors[(ChargingStationId, monitor.Id)] = new Monitor(
                                                                    data.Component,
                                                                    data.Variable,
                                                                    monitor.Severity,
                                                                    monitor.EventNotificationType
                                                                );
        }

        #endregion

    }

}
