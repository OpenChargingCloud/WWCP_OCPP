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

using System.Globalization;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;

using ResultCode    = cloud.charging.open.protocols.OCPP.ResultCode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.SSH;
using cloud.charging.open.protocols.WWCP.WebSockets;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// What a charging station tells its CSMS of itself: the events of the
    /// monitors the CSMS set, and security events - kept in a queue until the
    /// CSMS took them.
    /// </summary>
    public abstract partial class AChargingStationNode : cloud.charging.open.protocols.OCPP.NetworkingNode.IPeerQueuesNode
    {

        #region Data

        /// <summary>
        /// The longest techInfo of a security event (OCPP 2.1,
        /// SecurityEventNotificationRequest): a longer one is cut there - the
        /// whole of it belongs in the station's own log.
        /// </summary>
        public const Int32 MaxTechInfoLength = 255;

        /// <summary>
        /// The longest type of a security event.
        /// </summary>
        public const Int32 MaxSecurityEventTypeLength = 50;

        private const String securityEventKind = "SecurityEventNotification";

        /// <summary>
        /// The requests a violation of the signature policy was told of: one
        /// security event per request, however many of its entries were refused.
        /// </summary>
        private readonly System.Runtime.CompilerServices.ConditionalWeakTable<ISignableMessage, Object> violationsTold = [];

        /// <summary>
        /// The security event that tells a back end how many messages waiting for it were let go.
        /// </summary>
        public  const String QueueOverflow     = "QueueOverflow";
        private const String notifyEventKind   = "NotifyEvent";

        private          PeerQueues?    queues;
        private          DateTimeOffset nextMonitorsCheck;

        private readonly Object         periodicMonitorsLock  = new();
        private          ITimer?        periodicMonitors;
        private          Boolean        hasForgottenThem;

        #endregion

        #region Properties

        /// <summary>
        /// What this node notes down about itself: its security log, and its diagnostics.
        /// </summary>
        public StationLog StationLog
            => stationLog ?? Interlocked.CompareExchange(ref stationLog, new StationLog(() => Now), null) ?? stationLog;

        private StationLog? stationLog;

        /// <summary>
        /// The monitors the CSMS set on this station's variables.
        /// </summary>
        /// <remarks>
        /// Settable, so that a node built anew for the same station - after its
        /// EVSEs changed - keeps the monitors of the one before.
        /// </remarks>
        public VariableMonitors  VariableMonitors      { get; set; } = new();

        /// <summary>
        /// The security events and monitor events not yet taken by the CSMS: in
        /// memory, unless a queue kept in a file is given.
        /// </summary>
        public MessageQueue      OfflineQueue          { get; set; } = new();

        /// <summary>
        /// How long to wait before the queue is tried again after the CSMS did
        /// not take a message.
        /// </summary>
        public TimeSpan          OfflineQueueRetry
        {
            get => Queues.Retry;
            set => Queues.Retry = value;
        }

        /// <summary>
        /// Whether what the queue holds waits rather than goes: queued all the
        /// same, and sent by <see cref="FlushOfflineQueueAsync"/> once this is
        /// false again.
        /// </summary>
        /// <remarks>
        /// For a station whose CSMS has not accepted its BootNotification yet,
        /// and which may tell it nothing else until then.
        /// </remarks>
        public Boolean           HoldOfflineQueue
        {
            get => Queues.IsHeld(Queues.Primary);
            set => Queues.Hold  (Queues.Primary, value);
        }

        /// <summary>
        /// How often the node reads the variables its monitors watch by itself,
        /// beside whenever it is told one may have changed: a value read live
        /// changes without anybody saying so.
        /// </summary>
        public TimeSpan          MonitorsCheckEvery    { get; set; } = TimeSpan.FromSeconds(10);

        /// <summary>
        /// After how many attempts in a row refused because another connection
        /// of this station's identity is alive - a WebSocket upgrade answered
        /// 409, an SSH HELLO refused with "connection-exists" - the CSMS is told
        /// so with the security event "DuplicateIdentity", once it can be
        /// reached (white paper "EVQI Transport", section 12.6). Zero tells it
        /// never.
        /// </summary>
        public UInt32            DuplicateRefusalsToTell  { get; set; } = 3;

        #endregion


        #region CheckMonitorsAsync(Which = null)

        /// <summary>
        /// Read every monitored variable - those the filter lets through, where
        /// one is given - and send the events their monitors make of what
        /// changed: through the queue, so that none is lost while the CSMS is
        /// out of reach. Answers how many there were.
        /// </summary>
        /// <param name="Which">Which monitored variables to read; all where null.</param>
        public async Task<Int32> CheckMonitorsAsync(Func<Component, Variable, Boolean>? Which = null)
        {

            var events = VariableMonitors.Check(
                             (name, evse) => GetComponentConfigs(name, evse),
                             Now,
                             Which,
                             MonitorsAskedNow,
                             TransactionsAtComponents
                         );

            MonitorsChecked();
            WaitForPeriodicMonitors();

            var oneByOne = IntoStreams(events);

            if (oneByOne.Count > 0)
                await QueueEventsAsync(oneByOne);

            return events.Count;

        }

        #endregion

        #region (protected virtual) MonitorsAskedNow / TransactionsAtComponents / MonitorsChecked() / IntoStreams(Events)

        /// <summary>
        /// The number of the least severe monitor to ask now, or null for all of them. The others
        /// tell later what became of their variable meanwhile.
        /// </summary>
        protected virtual Int32?                             MonitorsAskedNow
            => null;

        /// <summary>
        /// The transaction under way at a component, for the monitors that are active during one
        /// only, or null where this node does not know: they are always active then.
        /// </summary>
        protected virtual Func<Component, Transaction_Id?>?  TransactionsAtComponents
            => null;

        /// <summary>
        /// The monitors have read their variables.
        /// </summary>
        protected virtual void MonitorsChecked()
        { }

        /// <summary>
        /// Take the events whose monitor has a periodic event stream.
        /// </summary>
        /// <returns>The events to tell of with a NotifyEvent: all of them where this node has no streams.</returns>
        protected virtual IReadOnlyList<EventData> IntoStreams(IReadOnlyList<EventData> Events)
            => Events;

        #endregion

        #region (private) WaitForPeriodicMonitors()

        /// <summary>
        /// Check the monitors again once a periodic one is due.
        /// </summary>
        private void WaitForPeriodicMonitors()
        {
            lock (periodicMonitorsLock)
            {

                periodicMonitors?.Dispose();
                periodicMonitors = null;

                if (hasForgottenThem || VariableMonitors.NextDue is not DateTimeOffset due)
                    return;

                var wait = due - Now;

                periodicMonitors = Clock.CreateTimer(
                                       _ => _ = Task.Run(async () => {
                                           try
                                           {
                                               await CheckMonitorsAsync();
                                           }
                                           catch (Exception e)
                                           {
                                               DebugX.LogException(e, $"Charging station '{Id}': checking its periodic monitors");
                                           }
                                       }),
                                       null,
                                       wait > TimeSpan.Zero ? wait : TimeSpan.Zero,
                                       Timeout.InfiniteTimeSpan
                                   );

            }
        }

        #endregion

        #region (internal) MonitorsHaveAnotherTime(By, IsCorrection)

        /// <summary>
        /// The clock was set: wait anew for the monitors that go by it.
        /// </summary>
        internal void MonitorsHaveAnotherTime(TimeSpan By, Boolean IsCorrection)
        {
            VariableMonitors.ClockWasSet(By, IsCorrection, Now);
            WaitForPeriodicMonitors();
        }

        #endregion

        #region (internal) ForgetPeriodicMonitors()

        /// <summary>
        /// Wait for no periodic monitor any more.
        /// </summary>
        internal void ForgetPeriodicMonitors()
        {
            lock (periodicMonitorsLock)
            {
                periodicMonitors?.Dispose();
                periodicMonitors  = null;
                hasForgottenThem  = true;
            }
        }

        #endregion

        #region VariableChanged(Component, Variable = null)

        /// <summary>
        /// Say that a variable of a component - or any of its variables, where
        /// none is named - may have changed: its monitors are asked.
        /// </summary>
        /// <param name="Component">The component, with its instance.</param>
        /// <param name="Variable">The variable, or null for every one of the component.</param>
        public Task<Int32> VariableChanged(Component  Component,
                                           Variable?  Variable = null)

            => CheckMonitorsAsync((component, variable) => SameComponent(component, Component) &&
                                                           (Variable is null || SameVariable(variable, Variable)));

        #endregion


        #region (private) Queues

        /// <summary>
        /// A queue for each destination this node tells things to: the one of its
        /// CSMS is <see cref="OfflineQueue"/>.
        /// </summary>
        private PeerQueues Queues

            => LazyInitializer.EnsureInitialized(
                   ref queues,
                   () => new PeerQueues(
                             DefaultNextHopNetworkingNodeId,
                             () => OfflineQueue,
                             TrySendAsync,
                             TellOfOverflowAsync,
                             Clock.SteadyClock()
                         )
               );

        #endregion

        #region OfflineQueueFor(Destination) / HoldOfflineQueueFor(Destination, Held)

        /// <summary>
        /// The queue of what waits for the given destination: <see cref="OfflineQueue"/>
        /// for the CSMS, and one of its own for any other back end - a successor,
        /// during a migration - bounded by <see cref="PeerQueues.SecondaryMaxMessages"/>
        /// and <see cref="PeerQueues.SecondaryMaxAge"/>.
        /// </summary>
        /// <param name="Destination">Where its messages go.</param>
        public MessageQueue OfflineQueueFor(NetworkingNode_Id Destination)
            => Queues.QueueFor(Destination);

        /// <summary>
        /// Let what is queued for the given destination wait, or go again: for a
        /// back end that has not accepted this station yet. For the CSMS, as
        /// <see cref="HoldOfflineQueue"/>.
        /// </summary>
        /// <param name="Destination">Where its messages go.</param>
        /// <param name="Held">Whether they wait.</param>
        public void HoldOfflineQueueFor(NetworkingNode_Id  Destination,
                                        Boolean            Held)

            => Queues.Hold(Destination, Held);

        #endregion

        #region QueueGate / DropQueued(Which)

        /// <summary>
        /// Asked before a message is queued for a destination other than the
        /// CSMS - a back end that is not the primary -, with that destination,
        /// what the message is sent as and what it says: a sentence, why that
        /// back end may not have it, keeps it out of its queue; null lets it in.
        /// So a queue only ever holds what its back end may be sent
        /// (Node-Connections-Concept.md, section 3.6.4). A gate that fails keeps
        /// it out, rather than let in what it was there to stop.
        /// </summary>
        public Func<NetworkingNode_Id, String, JObject, String?>? QueueGate { get; set; }

        /// <summary>
        /// Take out of the queues of the back ends but the CSMS what the given
        /// test says may go no longer - for a back end whose rights shrank -,
        /// answering what was taken out of which queue.
        /// </summary>
        /// <param name="Which">Whether the given message, queued for the given destination, goes.</param>
        public IReadOnlyList<(NetworkingNode_Id Destination, QueuedMessage Message)> DropQueued(Func<NetworkingNode_Id, QueuedMessage, Boolean> Which)
        {

            var dropped = new List<(NetworkingNode_Id Destination, QueuedMessage Message)>();

            foreach (var destination in Queues.Destinations.Where(destination => destination != Queues.Primary).ToArray())
            {

                var queue = Queues.QueueFor(destination);

                foreach (var message in queue.Pending)
                    if (Which(destination, message))
                    {
                        queue.Remove(message);
                        dropped.Add((destination, message));
                    }

            }

            return dropped;

        }

        /// <summary>
        /// Whether the given message may be queued for the given destination -
        /// see <see cref="QueueGate"/>; the CSMS's queue takes everything.
        /// </summary>
        private Boolean MayQueue(NetworkingNode_Id  Destination,
                                 String             Kind,
                                 JObject            Payload)
        {

            if (Destination == Queues.Primary || QueueGate is not Func<NetworkingNode_Id, String, JObject, String?> gate)
                return true;

            String? why;

            try
            {
                why = gate(Destination, Kind, Payload);
            }
            catch (Exception e)
            {
                why = $"the queue gate failed: {e.Message}";
            }

            if (why is null)
                return true;

            DebugX.Log($"'{Id}': a {Kind} is not queued for '{Destination}': {why}");

            return false;

        }

        #endregion

        #region (private) TellOfPolicyViolation(Violation)

        /// <summary>
        /// Tell the CSMS of a request that was not signed as the signature
        /// policy wants it, refused or executed all the same: a security event
        /// of the kind of the violation, whose techInfo names the action and
        /// the reason (white paper "Signed OCPP Messages and Signer Roles",
        /// section 5.4). A request is told of once.
        /// </summary>
        private void TellOfPolicyViolation(PolicyViolation Violation)
        {

            // What a connection may not carry is no fault of a signature, and section 5.4
            // names no security event for it: whoever asked is told with the SecurityError.
            if (Violation.Kind == PolicyViolationKinds.ConnectionNotAuthorized)
                return;

            if (!violationsTold.TryAdd(Violation.Message, Violation))
                return;

            var type = Violation.Kind switch {
                           PolicyViolationKinds.SignatureMissing     => SecurityEventType.MessageSignatureMissing,
                           PolicyViolationKinds.SignatureInvalid     => SecurityEventType.MessageSignatureInvalid,
                           PolicyViolationKinds.SignerUnknown        => SecurityEventType.MessageSignerUnknown,
                           PolicyViolationKinds.Replayed             => SecurityEventType.MessageReplayed,
                           PolicyViolationKinds.SignatureExpired     => SecurityEventType.MessageSignatureExpired,
                           _                                         => SecurityEventType.MessageSignerNotAuthorized
                       };

            try
            {

                _ = QueueSecurityEventAsync(
                        type,
                        $"{Violation.Action}{(Violation.Refused ? "" : ", executed all the same")}: {Violation.Reason}"
                    ).ContinueWith(
                        task => DebugX.LogException(task.Exception!, $"Charging station '{Id}': telling of a '{type}'"),
                        TaskContinuationOptions.OnlyOnFaulted
                    );

            }
            catch (Exception e)
            {
                DebugX.LogException(e, $"Charging station '{Id}': telling of a '{type}'");
            }

        }

        #endregion

        #region (private) TellOfRoleTableChange(Change)

        /// <summary>
        /// Tell the CSMS that the signer roles or the signature policy of
        /// this station were changed, over the network or at the station
        /// itself: the security event "RoleTableChanged", whose techInfo says
        /// what was changed, of which role, and to which version (white paper
        /// "Signed OCPP Messages and Signer Roles", section 5.4).
        /// </summary>
        private void TellOfRoleTableChange(SignerRoleTableChange Change)
        {

            var techInfo = Change.Change switch {
                               SignerRoleTableChanges.RoleAdded            => $"The role '{Change.Role}' got its keys, version {Change.Version}",
                               SignerRoleTableChanges.RoleUpdated          => $"The role '{Change.Role}' got other keys, version {Change.Version}",
                               SignerRoleTableChanges.RoleDeleted          => $"The role '{Change.Role}' lost its keys, version {Change.Version}",
                               SignerRoleTableChanges.FirstOwnerInstalled  => $"The first owner: the role '{Change.Role}' got its keys, version {Change.Version}",
                               SignerRoleTableChanges.TableReset           => "The keys of every role and the signature policy were forgotten",
                               SignerRoleTableChanges.PolicySet            => $"The signature policy was set, version {Change.Version}",
                               _                                           => Change.Change.ToString()
                           } + (Change.Locally ? ", at the station itself" : "");

            try
            {

                _ = QueueSecurityEventAsync(
                        SecurityEventType.RoleTableChanged,
                        techInfo
                    ).ContinueWith(
                        task => DebugX.LogException(task.Exception!, $"Charging station '{Id}': telling of a '{SecurityEventType.RoleTableChanged}'"),
                        TaskContinuationOptions.OnlyOnFaulted
                    );

            }
            catch (Exception e)
            {
                DebugX.LogException(e, $"Charging station '{Id}': telling of a '{SecurityEventType.RoleTableChanged}'");
            }

        }

        #endregion

        #region (protected override) WireWebSocketClient(WebSocketClient) / UnwireWebSocketClient(WebSocketClient)

        /// <summary>
        /// Hear what the server of a WebSocket client of this station says of
        /// another connection of the station's identity.
        /// </summary>
        /// <param name="WebSocketClient">The WebSocket client.</param>
        protected override void WireWebSocketClient(IWWCPWebSocketClient WebSocketClient)
        {

            base.WireWebSocketClient(WebSocketClient);

            if (WebSocketClient is WebSocketClient client)
                client.OnDuplicateSignal += TellOfDuplicateSignal;

        }

        /// <summary>
        /// No longer hear the server of a WebSocket client this station let go of.
        /// </summary>
        /// <param name="WebSocketClient">The WebSocket client.</param>
        protected override void UnwireWebSocketClient(IWWCPWebSocketClient WebSocketClient)
        {

            if (WebSocketClient is WebSocketClient client)
                client.OnDuplicateSignal -= TellOfDuplicateSignal;

            base.UnwireWebSocketClient(WebSocketClient);

        }

        #endregion

        #region (protected override) WireSshClient(SshClient) / UnwireSshClient(SshClient)

        /// <summary>
        /// Hear what the server of an SSH client of this station says of
        /// another connection of the station's identity.
        /// </summary>
        /// <param name="SshClient">The SSH client.</param>
        protected override void WireSshClient(WWCPSshClient SshClient)
        {

            base.WireSshClient(SshClient);

            SshClient.OnDuplicateSignal += TellOfDuplicateSignal;

        }

        /// <summary>
        /// No longer hear the server of an SSH client this station let go of.
        /// </summary>
        /// <param name="SshClient">The SSH client.</param>
        protected override void UnwireSshClient(WWCPSshClient SshClient)
        {

            SshClient.OnDuplicateSignal -= TellOfDuplicateSignal;

            base.UnwireSshClient(SshClient);

        }

        #endregion

        #region (private) TellOfDuplicateSignal(...)

        private Task TellOfDuplicateSignal(DateTimeOffset            Timestamp,
                                           WebSocketClient           Client,
                                           WebSocketDuplicateSignal  Signal,
                                           UInt32                    RefusalsInARow,
                                           TimeSpan?                 NextAttemptIn,
                                           CancellationToken         CancellationToken)

            => TellOfDuplicateSignal(Timestamp,
                                     Client.RemoteURL.ToString(),
                                     "upgrade answered 409",
                                     Signal,
                                     RefusalsInARow,
                                     NextAttemptIn);

        private Task TellOfDuplicateSignal(DateTimeOffset            Timestamp,
                                           WWCPSshClient             Client,
                                           WebSocketDuplicateSignal  Signal,
                                           UInt32                    RefusalsInARow,
                                           TimeSpan?                 NextAttemptIn,
                                           CancellationToken         CancellationToken)

            => TellOfDuplicateSignal(Timestamp,
                                     Client.TransportDescription,
                                     "HELLO refused with \"connection-exists\"",
                                     Signal,
                                     RefusalsInARow,
                                     NextAttemptIn);


        /// <summary>
        /// Tell the CSMS, once it can be reached, that another connection of
        /// this station's identity took the place of the station's own - closed
        /// with 4000, the security event "ConnectionSuperseded" - or keeps the
        /// station out - refused for the <see cref="DuplicateRefusalsToTell"/>th
        /// time in a row, the security event "DuplicateIdentity" (white paper
        /// "EVQI Transport", section 12.6). A 4001 is not told: the station's
        /// own connection did not answer the server's probe, which is a network
        /// problem.
        /// </summary>
        /// <remarks>
        /// Either is what a stolen password looks like from the station - or a
        /// copy of the station, or a path that changed without the server
        /// noticing, which the server's probe tells apart. The station cannot
        /// tell which; the CSMS sees the other connection's address.
        /// </remarks>
        /// <param name="Timestamp">When the station heard of it.</param>
        /// <param name="Where">The server, as the transport names it.</param>
        /// <param name="Refused">How the transport refuses: "upgrade answered 409", "HELLO refused with "connection-exists"".</param>
        /// <param name="Signal">What the server said.</param>
        /// <param name="RefusalsInARow">How many attempts in a row were refused since the last connection.</param>
        /// <param name="NextAttemptIn">When the station tries again; null where it does not.</param>
        private Task TellOfDuplicateSignal(DateTimeOffset            Timestamp,
                                           String                    Where,
                                           String                    Refused,
                                           WebSocketDuplicateSignal  Signal,
                                           UInt32                    RefusalsInARow,
                                           TimeSpan?                 NextAttemptIn)
        {

            var nextAttempt = NextAttemptIn is TimeSpan nextAttemptIn
                                  ? $"next attempt in {nextAttemptIn.TotalSeconds:F0} s"
                                  : "no next attempt";

            (SecurityEventType Type, String TechInfo)? told = Signal switch {

                WebSocketDuplicateSignal.Superseded
                    => (SecurityEventType.ConnectionSuperseded,
                        $"{Where}: closed with 4000, a newer connection of this identity took its place; {nextAttempt}"),

                WebSocketDuplicateSignal.Refused when DuplicateRefusalsToTell > 0 &&
                                                      RefusalsInARow == DuplicateRefusalsToTell
                    => (SecurityEventType.DuplicateIdentity,
                        $"{Where}: {Refused} {RefusalsInARow} times in a row, another connection of this identity is alive; {nextAttempt}"),

                _   => null

            };

            if (told is not (SecurityEventType type, String techInfo))
                return Task.CompletedTask;

            try
            {

                _ = QueueSecurityEventAsync(
                        type,
                        techInfo,
                        Timestamp
                    ).ContinueWith(
                        task => DebugX.LogException(task.Exception!, $"Charging station '{Id}': telling of a '{type}'"),
                        TaskContinuationOptions.OnlyOnFaulted
                    );

            }
            catch (Exception e)
            {
                DebugX.LogException(e, $"Charging station '{Id}': telling of a '{type}'");
            }

            return Task.CompletedTask;

        }

        #endregion

        #region QueueSecurityEventAsync(Type, TechInfo = null, Timestamp = null, Destination = null)

        /// <summary>
        /// Send a security event, kept until the CSMS took it.
        /// </summary>
        /// <param name="Type">What happened.</param>
        /// <param name="TechInfo">What a technician needs to know of it: cut at <see cref="MaxTechInfoLength"/> characters.</param>
        /// <param name="Timestamp">When it happened; now where null.</param>
        /// <param name="Destination">Whom to tell; the CSMS where null.</param>
        public Task QueueSecurityEventAsync(SecurityEventType    Type,
                                            String?              TechInfo      = null,
                                            DateTimeOffset?      Timestamp     = null,
                                            NetworkingNode_Id?   Destination   = null)
        {

            if (Type.Text.Length > MaxSecurityEventTypeLength)
                throw new ArgumentException($"The type of a security event has at most {MaxSecurityEventTypeLength} characters.", nameof(Type));

            var payload = new JObject(
                              new JProperty("type",       Type.Text),
                              new JProperty("timestamp",  (Timestamp ?? Now).ToString("o"))
                          );

            if (TechInfo is not null)
                payload["techInfo"] = TechInfo.Length > MaxTechInfoLength ? TechInfo[..MaxTechInfoLength] : TechInfo;

            StationLog.AddSecurityEvent(Type.ToString(), TechInfo, Timestamp);

            if (MayQueue(Destination ?? Queues.Primary, securityEventKind, payload))
                Queues.QueueFor(Destination ?? Queues.Primary).Enqueue(securityEventKind, payload, Class: QueuedMessageClass.Evidence);

            return FlushOfflineQueueAsync(Destination);

        }

        #endregion

        #region QueueEventsAsync(EventData, Destination = null)

        /// <summary>
        /// Send events in one NotifyEvent, kept until the CSMS took it - or let
        /// go first, where the queue is full, before any security event.
        /// </summary>
        public Task QueueEventsAsync(IEnumerable<EventData>  EventData,
                                     NetworkingNode_Id?       Destination   = null)
        {

            var events = EventData.ToArray();

            if (events.Length == 0)
                return Task.CompletedTask;

            var notification = new JObject(new JProperty("eventData", new JArray(events.Select(eventData => eventData.ToJSON()))));

            if (MayQueue(Destination ?? Queues.Primary, notifyEventKind, notification))
                Queues.QueueFor(Destination ?? Queues.Primary).Enqueue(notifyEventKind, notification, Class: QueuedMessageClass.Ordinary);

            return FlushOfflineQueueAsync(Destination);

        }

        #endregion

        #region SendQueued / QueueAsync(Kind, Payload, Class, Destination = null)

        /// <summary>
        /// Sends a queued message of a kind this node does not send by itself -
        /// what the station it belongs to queued with <see cref="QueueAsync"/>,
        /// such as its transactions -, answering whether its destination took
        /// it. Where none is given, such a message goes as taken, as one of a
        /// kind nobody sends any more.
        /// </summary>
        public Func<QueuedMessage, NetworkingNode_Id, Task<Boolean>>? SendQueued { get; set; }

        /// <summary>
        /// Queue a message of a kind this node does not send by itself, to be
        /// sent by <see cref="SendQueued"/>: held, tried again and kept by its
        /// class where the queue is full, as everything else the queue holds.
        /// </summary>
        /// <param name="Kind">What it is sent as.</param>
        /// <param name="Payload">What it says.</param>
        /// <param name="Class">What it is worth where the queue is full.</param>
        /// <param name="Destination">Whom to tell; the CSMS where null.</param>
        public Task QueueAsync(String              Kind,
                               JObject             Payload,
                               QueuedMessageClass  Class,
                               NetworkingNode_Id?  Destination   = null)
        {

            if (Kind is securityEventKind or notifyEventKind)
                throw new ArgumentException($"'{Kind}' is a kind this node sends by itself.", nameof(Kind));

            if (MayQueue(Destination ?? Queues.Primary, Kind, Payload))
                Queues.QueueFor(Destination ?? Queues.Primary).Enqueue(Kind, Payload, Class);

            return FlushOfflineQueueAsync(Destination);

        }

        #endregion

        #region FlushOfflineQueueAsync(Destination = null)

        /// <summary>
        /// Send what waits for the given destination - the CSMS where null -
        /// oldest first, until it does not take a message, which is tried again
        /// after <see cref="OfflineQueueRetry"/>. A back end that lost messages of
        /// its queue for room or for age is told how many first. Answers how many
        /// were taken.
        /// </summary>
        /// <param name="Destination">Whom to tell; the CSMS where null.</param>
        public Task<Int32> FlushOfflineQueueAsync(NetworkingNode_Id? Destination = null)

            => Queues.FlushAsync(Destination ?? Queues.Primary);

        #endregion


        #region (private) RetryOfflineQueue()

        /// <summary>
        /// Try the queues again, at the node's maintenance, where something waits
        /// in one and its time to be tried again has come.
        /// </summary>
        private void RetryOfflineQueue()
        {

            foreach (var destination in Queues.DueForRetry())
                _ = Task.Run(async () => {
                        try
                        {
                            await FlushOfflineQueueAsync(destination);
                        }
                        catch (Exception e)
                        {
                            DebugX.LogException(e, $"Charging station '{Id}': the offline queue of '{destination}'");
                        }
                    });

        }

        #endregion

        #region (private) CheckMonitorsInTime()

        /// <summary>
        /// Read the monitored variables at the node's maintenance, where there
        /// are monitors and it is time.
        /// </summary>
        private void CheckMonitorsInTime()
        {

            if (Clock.SteadyNow() < nextMonitorsCheck || VariableMonitors.All.Count == 0)
                return;

            nextMonitorsCheck = Clock.SteadyNow() + MonitorsCheckEvery;

            _ = Task.Run(async () => {
                    try
                    {
                        await CheckMonitorsAsync();
                    }
                    catch (Exception e)
                    {
                        DebugX.LogException(e, $"Charging station '{Id}': checking its monitors");
                    }
                });

        }

        #endregion

        #region (private) TrySendAsync(Message)

        /// <summary>
        /// Send one message of the queue, answering whether the CSMS took it.
        /// A message of a kind nobody sends any more counts as taken, and goes.
        /// </summary>
        private async Task<Boolean> TrySendAsync(QueuedMessage      Message,
                                                 NetworkingNode_Id  Destination)
        {

            try
            {

                switch (Message.Kind)
                {

                    case securityEventKind:
                        var security = await this.SendSecurityEventNotification(
                                                 SecurityEventType.Parse(Message.Payload.Value<String>("type") ?? ""),
                                                 DateTimeOffset.Parse(Message.Payload.Value<String>("timestamp") ?? "", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                                                 Message.Payload.Value<String>("techInfo"),
                                                 Destination: SourceRouting.To(Destination)
                                             );
                        return security.Result.ResultCode == ResultCode.OK;

                    case notifyEventKind:
                        var notify   = await this.NotifyEvent(
                                                 Now,
                                                 0,
                                                 [.. (Message.Payload["eventData"] as JArray ?? []).OfType<JObject>().Select(json => OCPPv2_1.EventData.Parse(json))],
                                                 Destination: SourceRouting.To(Destination)
                                             );
                        return notify.Result.ResultCode == ResultCode.OK;

                    default:
                        return SendQueued is null || await SendQueued(Message, Destination);

                }

            }
            catch (Exception e)
            {
                DebugX.LogException(e, $"Charging station '{Id}': sending a queued {Message.Kind}");
                return false;
            }

        }

        #endregion

        #region (private) TellOfOverflowAsync(Dropped, Destination)

        /// <summary>
        /// Tell the given destination how many messages of its queue were let go,
        /// for room or for age, with a security event "QueueOverflow" - answering
        /// whether it took it.
        /// </summary>
        private async Task<Boolean> TellOfOverflowAsync(Int64              Dropped,
                                                        NetworkingNode_Id  Destination)
        {

            try
            {

                var response = await this.SendSecurityEventNotification(
                                         SecurityEventType.Parse(QueueOverflow),
                                         Now,
                                         $"{Dropped} message(s) waiting for this back end were let go, for room or for age, while it could not be reached.",
                                         Destination: SourceRouting.To(Destination)
                                     );

                return response.Result.ResultCode == ResultCode.OK;

            }
            catch (Exception e)
            {
                DebugX.LogException(e, $"Charging station '{Id}': telling '{Destination}' of messages let go");
                return false;
            }

        }

        #endregion

        #region (private static) SameComponent(A, B) / SameVariable(A, B)

        private static Boolean SameComponent(Component A, Component B)

            => String.Equals(A.Name, B.Name, StringComparison.OrdinalIgnoreCase) &&
               ComponentConfigStore.SameInstance(A.Instance, B.Instance)        &&
               A.EVSE?.Id == B.EVSE?.Id;

        private static Boolean SameVariable(Variable A, Variable B)

            => String.Equals(A.Name, B.Name, StringComparison.OrdinalIgnoreCase) &&
               ComponentConfigStore.SameInstance(A.Instance, B.Instance);

        #endregion

    }

}
