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
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The periodic event streams of a charging station (N11 - N15): what the monitors with such a
    /// stream tell is collected, and sent as a list of values that nobody has to confirm.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A stream is opened once its monitor is set and the CSMS can be told, and closed once this
    /// monitor is gone or was replaced. Where the CSMS does not want it, its monitor tells of its
    /// events with a NotifyEvent, as any other.
    /// </para>
    /// <para>
    /// Only periodic and delta monitors have a stream: it carries a value and a time, and does not
    /// say whether a threshold was exceeded or cleared.
    /// </para>
    /// <para>
    /// The values of a station that is offline wait for the connection, the latest
    /// <see cref="MaxValues"/> of them. A station that boots opens its streams once more.
    /// </para>
    /// </remarks>
    public sealed class ChargingStationEventStreams : IDisposable
    {

        #region (class) EventStream

        private enum States
        {

            /// <summary>
            /// The CSMS was not asked yet, or did not answer yet.
            /// </summary>
            New,

            Open,

            /// <summary>
            /// The CSMS does not want this stream (N11.FR.07).
            /// </summary>
            Refused

        }

        private sealed class EventStream(PeriodicEventStream_Id         Id,
                                         VariableMonitor                Monitor,
                                         PeriodicEventStreamParameters  Parameters)
        {

            public PeriodicEventStream_Id         Id           { get; }      = Id;
            public VariableMonitor                Monitor      { get; }      = Monitor;
            public PeriodicEventStreamParameters  Parameters   { get; set; } = Parameters;
            public States                         State        { get; set; } = States.New;

            /// <summary>
            /// What was not sent yet.
            /// </summary>
            public List<EventData>                Values       { get; }      = [];

            /// <summary>
            /// When to send what there is, or null where only the number of values counts.
            /// </summary>
            public DateTimeOffset?                Due          { get; set; }

            public ITimer?                        Timer        { get; set; }

            public ConstantStreamData             ConstantData
                => new (Id, Parameters, Monitor.Id);

        }

        #endregion

        #region Data

        /// <summary>
        /// The number of values a stream keeps at most, and sends at most in one message.
        /// </summary>
        public const Int32 MaxValues = VariableMonitors.MaxStreamValues;

        private readonly TestChargingStationNode  station;
        private readonly Lock                     gate      = new();
        private readonly List<EventStream>        streams   = [];

        /// <summary>
        /// One message after the other: otherwise a stream might be closed before its last values are
        /// sent, or opened twice.
        /// </summary>
        private readonly SemaphoreSlim            sending   = new (1, 1);

        private          UInt64                   lastId;
        private          UInt32                   boots;
        private          Boolean                  isDisposed;

        #endregion

        #region Properties

        /// <summary>
        /// The streams that are open now (N12).
        /// </summary>
        public IReadOnlyList<ConstantStreamData> Open
        {
            get
            {
                lock (gate)
                    return [.. streams.Where (stream => stream.State == States.Open).
                                       Select(stream => stream.ConstantData)];
            }
        }

        #endregion

        #region Constructor(s)

        internal ChargingStationEventStreams(TestChargingStationNode ChargingStation)
        {
            this.station = ChargingStation;
        }

        #endregion


        #region (internal) Update()

        /// <summary>
        /// The monitors have changed, or the CSMS can be told again: close the streams nobody needs
        /// any more, open those that are missing, and send what waits in the others.
        /// </summary>
        internal async Task Update()
        {

            if (isDisposed || !HasStreams() || !CanBeTold())
                return;

            await sending.WaitAsync();

            try
            {

                var monitors = station.VariableMonitors.All.
                                   Where(monitor => monitor.Stream is not null).
                                   ToHashSet<VariableMonitor>(ReferenceEqualityComparer.Instance);

                #region Close what is not needed any more

                EventStream[] closed;

                lock (gate)
                    closed = [.. streams.Where(stream => !monitors.Contains(stream.Monitor))];

                foreach (var stream in closed)
                {

                    if (stream.State == States.Open)
                    {

                        // N13.FR.03
                        await Send(stream, Everything: true);

                        if (!CanBeTold())
                            return;

                        await station.ClosePeriodicEventStream(stream.Id);

                    }

                    lock (gate)
                    {
                        Stop(stream);
                        streams.Remove(stream);
                    }

                    // What came in while the CSMS was told (N13.FR.04).
                    await TellAsEvents(stream);

                }

                #endregion

                #region Open what is missing, and send what waits

                foreach (var monitor in monitors.OrderBy(monitor => monitor.Id))
                {

                    EventStream? stream;

                    lock (gate)
                    {

                        stream = streams.FirstOrDefault(stream => ReferenceEquals(stream.Monitor, monitor));

                        if (stream is null &&
                            streams.Count(stream => stream.State != States.Refused) < station.MonitoringSettings.MaxPeriodicEventStreams)
                        {
                            stream = new EventStream(PeriodicEventStream_Id.Parse(++lastId), monitor, monitor.Stream!);
                            streams.Add(stream);
                        }

                    }

                    if (stream?.State == States.New)
                        await Ask(stream);

                    else if (stream?.State == States.Open)
                        await Send(stream, Everything: stream.Due <= station.Now);

                }

                #endregion

            }
            finally
            {
                sending.Release();
            }

        }

        #endregion

        #region (internal) Take(Events)

        /// <summary>
        /// Keep the events whose monitor has a stream.
        /// </summary>
        /// <returns>The events to tell of with a NotifyEvent.</returns>
        internal IReadOnlyList<EventData> Take(IReadOnlyList<EventData> Events)
        {

            var others = new List<EventData>();
            var full   = false;

            lock (gate)
            {
                foreach (var one in Events)
                {

                    var stream = streams.FirstOrDefault(stream => stream.State      != States.Refused &&
                                                                  stream.Monitor.Id == one.VariableMonitoringId);

                    if (stream is null)
                    {
                        others.Add(one);
                        continue;
                    }

                    stream.Values.Add(one);

                    if (stream.Values.Count > MaxValues)
                        stream.Values.RemoveAt(0);

                    full |= IsFull(stream);

                }
            }

            if (full)
                InTheBackground(() => SendAll(Due: false));

            return others;

        }

        #endregion

        #region (internal) Adjust(StreamId, Parameters)

        /// <summary>
        /// Send what a stream collects at other times from now on (N14).
        /// </summary>
        /// <returns>Why not, or null.</returns>
        internal StatusInfo? Adjust(PeriodicEventStream_Id         StreamId,
                                    PeriodicEventStreamParameters  Parameters)
        {

            if (VariableMonitors.WhyNot(Parameters) is StatusInfo reason)
                return reason;

            lock (gate)
            {

                var stream = streams.FirstOrDefault(stream => stream.Id == StreamId && stream.State == States.Open);

                if (stream is null)
                    return new StatusInfo("NotFound", $"No periodic event stream {StreamId} is open.");

                stream.Parameters      = Parameters;
                stream.Monitor.Stream  = Parameters;

                Restart(stream);

            }

            return null;

        }

        #endregion

        #region (internal) WillBoot()

        /// <summary>
        /// The station boots: it asks for all its streams once more afterwards.
        /// </summary>
        internal void WillBoot()
        {
            lock (gate)
            {

                boots++;

                foreach (var stream in streams)
                {
                    Stop(stream);
                    stream.State = States.New;
                }

            }
        }

        #endregion


        #region (private) HasStreams() / CanBeTold()

        private Boolean HasStreams()
        {

            lock (gate)
                if (streams.Count > 0)
                    return true;

            return station.VariableMonitors.All.Any(monitor => monitor.Stream is not null);

        }

        private Boolean CanBeTold()
            => station.Connectivity.IsOnline && station.IsAccepted;

        #endregion

        #region (private) Ask(Stream)

        /// <summary>
        /// Ask the CSMS whether it wants this stream.
        /// </summary>
        private async Task Ask(EventStream Stream)
        {

            var thisBoot  = Volatile.Read(ref boots);
            var response  = await station.OpenPeriodicEventStream(Stream.ConstantData);
            var isWanted  = response.Result.ResultCode == ResultCode.OK &&
                            response.Status            == GenericStatus.Accepted;

            // It is asked again once it can be reached again.
            if (!isWanted && !CanBeTold())
                return;

            lock (gate)
            {

                if (thisBoot != boots)
                    return;

                Stream.State = isWanted
                                   ? States.Open
                                   : States.Refused;

                if (isWanted)
                    Restart(Stream);

            }

            if (isWanted)
                await Send(Stream, Everything: false);
            else
                await TellAsEvents(Stream);

        }

        #endregion

        #region (private) TellAsEvents(Stream)

        /// <summary>
        /// Tell of what a stream has collected with a NotifyEvent.
        /// </summary>
        private async Task TellAsEvents(EventStream Stream)
        {

            EventData[] events;

            lock (gate)
            {
                events = [.. Stream.Values];
                Stream.Values.Clear();
            }

            if (events.Length > 0)
                await station.QueueEventsAsync(events);

        }

        #endregion

        #region (private) SendAll(Due)

        /// <summary>
        /// Send what the streams have collected: of those whose time has come, or of those that have
        /// enough of it.
        /// </summary>
        private async Task SendAll(Boolean Due)
        {

            await sending.WaitAsync();

            try
            {

                EventStream[] open;

                lock (gate)
                    open = [.. streams.Where(stream => stream.State == States.Open &&
                                                       (Due
                                                            ? stream.Due <= station.Now
                                                            : IsFull(stream)))];

                foreach (var stream in open)
                    await Send(stream, Everything: Due);

            }
            finally
            {
                sending.Release();
            }

        }

        #endregion

        #region (private) Send(Stream, Everything)

        /// <summary>
        /// Send the values of a stream, no more at once than wanted (N15.FR.07).
        /// </summary>
        /// <param name="Everything">Whether to send a last message with fewer values than wanted as well.</param>
        private async Task Send(EventStream  Stream,
                                Boolean      Everything)
        {

            while (CanBeTold())
            {

                EventData[]  values;
                Int32        pending;

                lock (gate)
                {

                    if (Stream.Values.Count == 0 || !(Everything || IsFull(Stream)))
                        return;

                    values   = [.. Stream.Values.Take(AtOnce(Stream))];
                    pending  = Stream.Values.Count - values.Length;

                }

                // N15.FR.09
                var baseTime  = values[0].Timestamp;
                var result    = await station.NotifyPeriodicEventStream(
                                          Stream.Id,
                                          (UInt32) pending,
                                          baseTime,
                                          values.Select(value => new StreamDataElement(
                                                                     value.Timestamp - baseTime,
                                                                     value.ActualValue
                                                                 ))
                                      );

                // It stays for the next time.
                if (result.Result != SentMessageResults.Success)
                    return;

                lock (gate)
                {

                    // Not by their number: the oldest ones may be gone meanwhile.
                    var sent = values.ToHashSet<EventData>(ReferenceEqualityComparer.Instance);
                    Stream.Values.RemoveAll(sent.Contains);

                    // The interval is one since the last message, whatever caused it.
                    if (!Everything)
                        Restart(Stream);

                }

            }

        }

        private static Int32 AtOnce(EventStream Stream)
            => Stream.Parameters.MaxItems is UInt32 atOnce and > 0
                   ? (Int32) Math.Min(atOnce, MaxValues)
                   : MaxValues;

        /// <summary>
        /// Whether as many values are there as are to be sent at once (N15.FR.08).
        /// </summary>
        private static Boolean IsFull(EventStream Stream)
            => Stream.Parameters.MaxItems > 0 &&
               Stream.Values.Count >= Stream.Parameters.MaxItems;

        #endregion

        #region (internal) ClockWasSet(By, IsCorrection)

        /// <summary>
        /// It is another time now. An interval does not get any longer or shorter when the clock was
        /// wrong; otherwise what is due meanwhile is sent now.
        /// </summary>
        internal void ClockWasSet(TimeSpan By, Boolean IsCorrection)
        {
            lock (gate)
                foreach (var stream in streams)
                {

                    if (IsCorrection)
                        stream.Due += By;

                    Wait(stream);

                }
        }

        #endregion

        #region (private) Restart(Stream) / Wait(Stream) / IsDue(Stream) / Stop(Stream)

        /// <summary>
        /// An interval begins now (N15.FR.06).
        /// </summary>
        private void Restart(EventStream Stream)
        {

            Stop(Stream);

            if (Stream.Parameters.MaxTime > TimeSpan.Zero)
            {
                Stream.Due = station.Now + Stream.Parameters.MaxTime.Value;
                Wait(Stream);
            }

        }

        private void Wait(EventStream Stream)
        {

            Stream.Timer?.Dispose();
            Stream.Timer = null;

            if (isDisposed || Stream.Due is not DateTimeOffset due)
                return;

            var wait      = due - station.Now;

            // A timer may be somewhat early, and there is a longest time it can wait.
            Stream.Timer  = station.Clock.CreateTimer(
                                _ => InTheBackground(() => IsDue(Stream)),
                                null,
                                wait < TimeSpan.FromMilliseconds(1)
                                    ? TimeSpan.FromMilliseconds(1)
                                    : wait > TimeSpan.FromHours(1)
                                          ? TimeSpan.FromHours(1)
                                          : wait,
                                Timeout.InfiniteTimeSpan
                            );

        }

        private async Task IsDue(EventStream Stream)
        {

            var isDue = false;

            lock (gate)
                isDue = Stream.Due <= station.Now;

            // A value that is due at this very moment belongs into this message.
            if (isDue)
            {
                await station.TellOfMonitors();
                await SendAll(Due: true);
            }

            lock (gate)
            {

                // Meanwhile it may have begun anew, or the stream may be closed.
                if (Stream.State != States.Open || !streams.Contains(Stream))
                    return;

                if (isDue && Stream.Due <= station.Now && Stream.Parameters.MaxTime is TimeSpan interval && interval > TimeSpan.Zero)
                    Stream.Due += interval * (Math.Floor((station.Now - Stream.Due.Value) / interval) + 1);

                Wait(Stream);

            }

        }

        private static void Stop(EventStream Stream)
        {
            Stream.Timer?.Dispose();
            Stream.Timer  = null;
            Stream.Due    = null;
        }

        #endregion

        #region (private) InTheBackground(What)

        private void InTheBackground(Func<Task> What)
            => _ = Task.Run(async () => {
                       try
                       {
                           if (!isDisposed)
                               await What();
                       }
                       catch (Exception e)
                       {
                           DebugX.LogException(e, $"Charging station '{station.Id}': its periodic event streams");
                       }
                   });

        #endregion


        #region Dispose()

        /// <summary>
        /// Send nothing any more.
        /// </summary>
        public void Dispose()
        {
            lock (gate)
            {

                isDisposed = true;

                foreach (var stream in streams)
                    Stop(stream);

            }
        }

        #endregion

    }

}
