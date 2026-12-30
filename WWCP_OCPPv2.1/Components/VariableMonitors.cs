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

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// A monitor a CSMS set on a variable, and what it compares the variable
    /// with.
    /// </summary>
    public sealed class VariableMonitor
    {

        #region Properties

        public VariableMonitoring_Id  Id            { get; }
        public Component              Component     { get; }
        public Variable               Variable      { get; }
        public MonitorType            Type          { get; }
        public Decimal                Value         { get; }
        public Severities             Severity      { get; }
        public Boolean                Transaction   { get; }

        /// <summary>
        /// The value a delta is measured from: the variable's when the monitor
        /// was set, and since then when it last told of a change.
        /// </summary>
        public String?                Reference     { get; internal set; }

        /// <summary>
        /// Whether a threshold is crossed now, and was told so.
        /// </summary>
        public Boolean                Tripped       { get; internal set; }

        /// <summary>
        /// Whose monitor this is: the CSMS's, or one the charging station came with.
        /// </summary>
        public EventNotificationType  Origin        { get; }

        /// <summary>
        /// How often the periodic event stream of this monitor is to be sent, or null where it tells
        /// of its events one by one (N11).
        /// </summary>
        public PeriodicEventStreamParameters?  Stream  { get; set; }

        /// <summary>
        /// When a periodic monitor tells of its variable the next time.
        /// </summary>
        public DateTimeOffset?        Due           { get; internal set; }

        /// <summary>
        /// Whether this monitor has not read its variable yet: what it reads first is no change.
        /// </summary>
        internal Boolean              IsNew         { get; set; }

        /// <summary>
        /// Whether somebody wrote the variable since the monitor last told of it: all there is to
        /// know about a variable that cannot be read.
        /// </summary>
        internal Boolean              WasWritten    { get; set; }

        internal Boolean              IsPeriodic
            => Type == MonitorType.Periodic ||
               Type == MonitorType.PeriodicClockAligned;

        #endregion

        #region Constructor(s)

        public VariableMonitor(VariableMonitoring_Id   Id,
                               Component               Component,
                               Variable                Variable,
                               MonitorType             Type,
                               Decimal                 Value,
                               Severities              Severity,
                               Boolean                 Transaction,
                               String?                 Reference,
                               EventNotificationType?  Origin   = null)
        {
            this.Id           = Id;
            this.Component    = Component;
            this.Variable     = Variable;
            this.Type         = Type;
            this.Value        = Value;
            this.Severity     = Severity;
            this.Transaction  = Transaction;
            this.Reference    = Reference;
            this.Origin       = Origin ?? EventNotificationType.CustomMonitor;
        }

        #endregion


        #region (internal) IsBeyond(Number)

        /// <summary>
        /// Whether a number is beyond the threshold of this monitor.
        /// </summary>
        internal Boolean IsBeyond(Decimal Number)

            => Type == MonitorType.UpperThreshold
                   ? Number > Value
                   : Number < Value;

        #endregion

        #region (internal) GoOn(Now)

        /// <summary>
        /// Wait for the next time to tell of the variable. Times that were missed are not made up for.
        /// </summary>
        internal void GoOn(DateTimeOffset Now)
        {

            var interval  = TimeSpan.FromSeconds((Double) Value);

            if (Type == MonitorType.Periodic)
            {
                var due   = Due ?? Now;
                Due       = due + interval * (Math.Floor((Now - due) / interval) + 1);
                return;
            }

            // N08.FR.07
            Due = AlignedClock.Next(Now, interval);

        }

        #endregion

        #region ToVariableMonitoring()

        /// <summary>
        /// The monitor as a NotifyMonitoringReport says it.
        /// </summary>
        public VariableMonitoring ToVariableMonitoring()

            => new (Id, Transaction, Value, Type, Severity, Origin);

        #endregion

    }


    /// <summary>
    /// The monitors a CSMS set on the variables of a charging station
    /// (OCPP 2.1 N04, N05, N06), and the events they make of a change.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A monitor is set on a variable whose characteristics say it supports
    /// monitoring. A threshold is for a number, and a TargetDelta for a variable
    /// with a target, of which there is none here.
    /// </para>
    /// <para>
    /// Beside those of the CSMS there may be monitors the charging station came
    /// with: hard-wired ones, which stay as they are, and preconfigured ones,
    /// which the CSMS may replace, clear and bring back (N03).
    /// </para>
    /// <para>
    /// The monitors do not watch anything themselves. Whoever knows that a
    /// value may have changed asks <see cref="Check"/>, which reads every
    /// monitored variable, compares it with what its monitor saw last, and
    /// answers the events to send - so that a value read live from somewhere
    /// else, as the time servers' are, is monitored without a copy of it.
    /// </para>
    /// <para>
    /// A periodic monitor is due at a certain time, see <see cref="NextDue"/>:
    /// whoever has a clock asks again then.
    /// </para>
    /// <para>
    /// Kept in memory. Who wants to have the monitors of the CSMS after a
    /// restart as well (N07.FR.12), writes <see cref="ToJSON"/> down.
    /// </para>
    /// </remarks>
    public sealed class VariableMonitors
    {

        #region Data

        private readonly Lock                   gate      = new();
        private readonly List<VariableMonitor>  monitors  = [];

        /// <summary>
        /// The monitors the charging station came with that can be changed: each as it was.
        /// </summary>
        private readonly List<VariableMonitor>  preconfigured  = [];

        private          UInt64                 lastId;

        #endregion

        #region Properties

        /// <summary>
        /// The least severe monitor whose events are sent: all of them by
        /// default (SetMonitoringLevel).
        /// </summary>
        public Severities  Level    { get; private set; } = Severities.Debug;

        /// <summary>
        /// Which monitors there are, as the CSMS said last (SetMonitoringBase).
        /// </summary>
        public MonitoringBase  Base    { get; private set; } = MonitoringBase.All;

        /// <summary>
        /// When a periodic monitor is due the next time, or null where there is none.
        /// </summary>
        public DateTimeOffset? NextDue
        {
            get
            {
                lock (gate)
                    return monitors.Min(monitor => monitor.Due);
            }
        }

        /// <summary>
        /// Every monitor there is.
        /// </summary>
        public IReadOnlyList<VariableMonitor> All
        {
            get
            {
                lock (gate)
                    return [.. monitors];
            }
        }

        #endregion


        #region Set(Request, ComponentConfigs, SignaturePolicy)

        /// <summary>
        /// Set the monitors of the given SetVariableMonitoring request, each
        /// decided by itself: a monitor changes what the station does with
        /// its variable, so one on a variable the signers of the request may
        /// not edit is "Rejected" with the reason code "NotAuthorized" (white
        /// paper "Signed OCPP Messages and Signer Roles", section 5.2).
        /// </summary>
        /// <param name="Request">A SetVariableMonitoring request whose signatures are verified.</param>
        /// <param name="ComponentConfigs">The components of the station.</param>
        /// <param name="SignaturePolicy">The node's signature policy.</param>
        /// <param name="Now">What time it is, for the periodic monitors.</param>
        public IReadOnlyList<SetMonitoringResult> Set(SetVariableMonitoringRequest   Request,
                                                      ComponentConfigLookupDelegate  ComponentConfigs,
                                                      SignaturePolicy                SignaturePolicy,
                                                      DateTimeOffset?                Now   = null)

            => [.. Request.MonitoringData.SelectMany(data =>
                       SignaturePolicy.DecideVariable(
                           Request,
                           data.Component.Name,
                           data.Variable. Name,
                           data.Component.Instance,
                           (Int32?) data.Component.EVSE?.Id.Value,
                           "edit",
                           out var reason
                       )
                           ? Set([ data ], ComponentConfigs, Now)
                           : [
                                 new SetMonitoringResult(
                                     SetMonitoringStatus.Rejected,
                                     data.MonitorType,
                                     data.Severity,
                                     data.Component,
                                     data.Variable,
                                     data.VariableMonitoringId,
                                     new StatusInfo("NotAuthorized", reason)
                                 )
                             ])];

        #endregion

        #region Set(MonitoringData, ComponentConfigs, Now = null)

        /// <summary>
        /// Set the monitors of a SetVariableMonitoring request, each on its own.
        /// </summary>
        /// <param name="MonitoringData">The monitors asked for.</param>
        /// <param name="ComponentConfigs">The components of the station.</param>
        /// <param name="Now">What time it is, for the periodic monitors: where null, they begin at the next <see cref="Check"/>.</param>
        public IReadOnlyList<SetMonitoringResult> Set(IEnumerable<SetMonitoringData>  MonitoringData,
                                                      ComponentConfigLookupDelegate   ComponentConfigs,
                                                      DateTimeOffset?                 Now   = null)
        {

            var results = new List<SetMonitoringResult>();

            lock (gate)
            {
                foreach (var data in MonitoringData)
                {

                    var (status, info) = Check(data, ComponentConfigs, out var reference);
                    var id             = data.VariableMonitoringId;

                    if (status == SetMonitoringStatus.Accepted)
                    {

                        var replaced = id is VariableMonitoring_Id given
                                           ? monitors.First(monitor => monitor.Id == given)
                                           : null;

                        id ??= VariableMonitoring_Id.Parse(++lastId);

                        var monitor  = new VariableMonitor(id.Value, data.Component, data.Variable, data.MonitorType, data.Value,
                                                           data.Severity, data.Transaction ?? false, reference) {
                                           Stream = StreamOf(data)
                                       };

                        // A threshold that is not exceeded any more only because it was moved is told as
                        // cleared, and one that still is, once more (N07.FR.10).
                        monitor.Tripped = replaced?.Tripped == true &&
                                          Number(reference) is Decimal number &&
                                         !monitor.IsBeyond(number);

                        if (monitor.IsPeriodic && Now.HasValue)
                            monitor.GoOn(Now.Value);

                        if (replaced is not null)
                            monitors[monitors.IndexOf(replaced)] = monitor;
                        else
                            monitors.Add(monitor);

                    }

                    results.Add(new SetMonitoringResult(status, data.MonitorType, data.Severity, data.Component, data.Variable, id, info));

                }
            }

            return results;

        }

        #endregion

        #region Preconfigure(MonitoringData) / HardWire(MonitoringData)

        /// <summary>
        /// Come with a monitor the CSMS may replace, clear and bring back.
        /// </summary>
        /// <param name="MonitoringData">The monitor. The station gives it its id.</param>
        /// <returns>The id of this monitor.</returns>
        public VariableMonitoring_Id Preconfigure(SetMonitoringData MonitoringData)
        {
            lock (gate)
            {

                var monitor = ComeWith(MonitoringData, EventNotificationType.PreconfiguredMonitor);

                preconfigured.Add(monitor);

                if (Base != MonitoringBase.HardWiredOnly)
                    monitors.Add(Again(monitor));

                return monitor.Id;

            }
        }

        /// <summary>
        /// Come with a monitor nobody may change.
        /// </summary>
        /// <param name="MonitoringData">The monitor. The station gives it its id.</param>
        /// <returns>The id of this monitor.</returns>
        public VariableMonitoring_Id HardWire(SetMonitoringData MonitoringData)
        {
            lock (gate)
            {

                var monitor = ComeWith(MonitoringData, EventNotificationType.HardWiredMonitor);

                monitors.Add(monitor);

                return monitor.Id;

            }
        }

        private VariableMonitor ComeWith(SetMonitoringData      Data,
                                         EventNotificationType  Origin)

            => new (VariableMonitoring_Id.Parse(++lastId), Data.Component, Data.Variable, Data.MonitorType, Data.Value,
                    Data.Severity, Data.Transaction ?? false, null, Origin) {
                   IsNew   = true,
                   Stream  = StreamOf(Data)
               };

        /// <summary>
        /// A preconfigured monitor as it was before the CSMS changed anything.
        /// </summary>
        private static VariableMonitor Again(VariableMonitor Monitor)

            => new (Monitor.Id, Monitor.Component, Monitor.Variable, Monitor.Type, Monitor.Value,
                    Monitor.Severity, Monitor.Transaction, null, Monitor.Origin) {
                   IsNew   = true,
                   Stream  = Monitor.Stream
               };

        #endregion

        #region Clear(Ids)

        /// <summary>
        /// Clear the monitors of a ClearVariableMonitoring request. Nobody is told that a threshold
        /// is not exceeded any more because its monitor is gone (N07.FR.11).
        /// </summary>
        public IReadOnlyList<ClearMonitoringResult> Clear(IEnumerable<VariableMonitoring_Id> Ids)
        {
            lock (gate)
                return [.. Ids.Select(id => {

                               var monitor = monitors.FirstOrDefault(candidate => candidate.Id == id);

                               if (monitor is null)
                                   return new ClearMonitoringResult(ClearMonitoringStatus.NotFound, id);

                               if (monitor.Origin == EventNotificationType.HardWiredMonitor)
                                   return new ClearMonitoringResult(
                                              ClearMonitoringStatus.Rejected,
                                              id,
                                              new StatusInfo("ReadOnly", $"Monitor {id} is hard-wired.")
                                          );

                               monitors.Remove(monitor);

                               return new ClearMonitoringResult(ClearMonitoringStatus.Accepted, id);

                           })];
        }

        #endregion

        #region SetLevel(Severity) / SetBase(MonitoringBase)

        /// <summary>
        /// Send the events of the monitors of this severity and the more severe
        /// ones from now on (SetMonitoringLevel).
        /// </summary>
        public void SetLevel(Severities Severity)
        {
            Level = Severity;
        }

        /// <summary>
        /// Keep every monitor (All), all but those of the CSMS (FactoryDefault), or
        /// only what is hard-wired (HardWiredOnly). Preconfigured monitors that
        /// were cleared or switched off are back with the first two, and those
        /// the CSMS replaced with the second.
        /// </summary>
        /// <returns>Whether this is one of the three.</returns>
        public Boolean SetBase(MonitoringBase Base)
        {

            if (Base != MonitoringBase.All            &&
                Base != MonitoringBase.FactoryDefault &&
                Base != MonitoringBase.HardWiredOnly)
            {
                return false;
            }

            lock (gate)
            {

                this.Base = Base;

                if (Base != MonitoringBase.All)
                    monitors.RemoveAll(monitor => monitor.Origin == EventNotificationType.CustomMonitor ||
                                                 (monitor.Origin == EventNotificationType.PreconfiguredMonitor && Base == MonitoringBase.HardWiredOnly));

                if (Base != MonitoringBase.HardWiredOnly)
                    foreach (var monitor in preconfigured)
                        if (!monitors.Any(other => other.Id == monitor.Id))
                            monitors.Add(Again(monitor));

            }

            return true;

        }

        #endregion

        #region Written(Component, Variable)

        /// <summary>
        /// Say that somebody wrote a variable. This is all a monitor of a variable that cannot be
        /// read ever hears of it.
        /// </summary>
        public void Written(Component  Component,
                            Variable   Variable)
        {
            lock (gate)
                foreach (var monitor in monitors)
                    if (Key(monitor.Component) == Key(Component) &&
                        Key(monitor.Variable)  == Key(Variable))
                    {
                        monitor.WasWritten = true;
                    }
        }

        #endregion

        #region Report(Criteria, ComponentVariables)

        /// <summary>
        /// The monitors a GetMonitoringReport asks for: of the kinds its criteria
        /// name and on the components and variables it names - all of them
        /// where it names none - one entry per monitored variable.
        /// </summary>
        public IReadOnlyList<MonitoringData> Report(IEnumerable<MonitoringCriterion>  Criteria,
                                                    IEnumerable<ComponentVariable>   ComponentVariables)
        {

            var criteria  = Criteria.ToArray();
            var named     = ComponentVariables.ToArray();

            lock (gate)
                return [.. monitors.Where   (monitor => criteria.Length == 0 || criteria.Any(criterion => Meets(monitor, criterion))).
                                    Where   (monitor => named.   Length == 0 || named.   Any(cv        => Names(cv, monitor))).
                                    GroupBy (monitor => (Key(monitor.Component), Key(monitor.Variable))).
                                    Select  (group   => new MonitoringData(group.First().Component,
                                                                           group.First().Variable,
                                                                           [.. group.Select(monitor => monitor.ToVariableMonitoring())]))];

        }

        #endregion

        #region (internal) ClockWasSet(By, IsCorrection, Now)

        /// <summary>
        /// It is another time now. Who waits for some seconds goes on to wait for them, and who waits
        /// for the clock looks at it anew.
        /// </summary>
        /// <param name="By">By how much the clock was set.</param>
        /// <param name="IsCorrection">Whether it was wrong before. If not, this time has passed.</param>
        /// <param name="Now">What time it is now.</param>
        internal void ClockWasSet(TimeSpan By, Boolean IsCorrection, DateTimeOffset Now)
        {
            lock (gate)
                foreach (var monitor in monitors.Where(monitor => monitor.Due.HasValue))
                {

                    if (monitor.Type != MonitorType.Periodic)
                        monitor.GoOn(Now);

                    else if (IsCorrection || By < TimeSpan.Zero)
                        monitor.Due += By;

                }
        }

        #endregion

        #region Check(ComponentConfigs, Now, Which = null, UpTo = null, TransactionAt = null)

        /// <summary>
        /// Read every monitored variable - those the filter lets through, where
        /// one is given - and answer the events their monitors make of what
        /// changed since they saw it last, and of what is due.
        /// </summary>
        /// <remarks>
        /// A delta of a number is told where it moved by more than the monitor's
        /// value from where it was last told of, and of anything else at every
        /// change. A threshold is told when it is crossed, and once more,
        /// cleared, when it is crossed back. A monitor less severe than
        /// <see cref="Level"/> moves on with the value, and tells nothing. A
        /// variable that is not there any more tells nothing either. Of one that
        /// cannot be read only that it was written is told, and no value
        /// (N07.FR.07).
        /// </remarks>
        /// <param name="ComponentConfigs">The components of the station.</param>
        /// <param name="Now">When the values were read.</param>
        /// <param name="Which">Which monitored variables to read; all where null.</param>
        /// <param name="UpTo">The least severe monitor to ask now; all where null. The others are asked later, and tell then what became of their variable meanwhile (N07, remarks).</param>
        /// <param name="TransactionAt">The transaction under way at a component, for the monitors that are only active during one; they always are where null.</param>
        public IReadOnlyList<EventData> Check(ComponentConfigLookupDelegate             ComponentConfigs,
                                              DateTimeOffset                            Now,
                                              Func<Component, Variable, Boolean>?       Which           = null,
                                              Int32?                                    UpTo            = null,
                                              Func<Component, Transaction_Id?>?         TransactionAt   = null)
        {

            var events = new List<EventData>();

            lock (gate)
            {
                foreach (var monitor in monitors)
                {

                    if (Which is not null && !Which(monitor.Component, monitor.Variable))
                        continue;

                    var isDue = false;

                    if (monitor.IsPeriodic)
                    {

                        isDue = monitor.Due <= Now;

                        if (isDue || monitor.Due is null)
                            monitor.GoOn(Now);

                    }

                    if (monitor.Severity.AsNumber() > UpTo)
                        continue;

                    if (!DeviceModel.TryFind(monitor.Component, monitor.Variable, ComponentConfigs, out _, out var variableConfig, out _))
                        continue;

                    var isReadable    = IsReadable(variableConfig);
                    var value         = isReadable ? variableConfig.Value ?? "" : "";
                    var told          = monitor.Severity.AsNumber() <= Level.AsNumber();
                    var trigger       = EventTriggers.Delta;
                    var transactionId = monitor.Transaction
                                            ? TransactionAt?.Invoke(monitor.Component)
                                            : null;
                    Boolean? cleared  = null;

                    // It begins anew with the next transaction.
                    if (monitor.Transaction && TransactionAt is not null && transactionId is null)
                    {
                        monitor.Reference   = isReadable ? value : null;
                        monitor.Tripped     = false;
                        monitor.IsNew       = false;
                        monitor.WasWritten  = false;
                        continue;
                    }

                    if (monitor.IsPeriodic)
                    {

                        if (!isDue)
                            continue;

                        trigger = EventTriggers.Periodic;

                    }

                    else if (monitor.Type == MonitorType.Delta)
                    {

                        var moved           = isReadable
                                                  ? !monitor.IsNew && Moved(monitor.Reference, value, monitor.Value)
                                                  : monitor.WasWritten;

                        monitor.WasWritten  = false;

                        if (moved || monitor.IsNew)
                            monitor.Reference = isReadable ? value : null;

                        monitor.IsNew       = false;

                        if (!moved)
                            continue;

                    }

                    else
                    {

                        if (Number(value) is not Decimal number)
                            continue;

                        var beyond = monitor.IsBeyond(number);

                        if (beyond == monitor.Tripped)
                            continue;

                        monitor.Tripped = beyond;
                        trigger         = EventTriggers.Alerting;
                        cleared         = beyond ? null : true;

                    }

                    if (told)
                        events.Add(new EventData(
                                       EventId:                Event_Id.NewRandom,
                                       Timestamp:              Now,
                                       Trigger:                trigger,
                                       ActualValue:            value.Length > MaxActualValueLength ? value[..MaxActualValueLength] : value,
                                       EventNotificationType:  monitor.Origin,
                                       Component:              monitor.Component,
                                       Variable:               monitor.Variable,
                                       Severity:               monitor.Severity,
                                       Cleared:                cleared,
                                       TransactionId:          transactionId,
                                       VariableMonitoringId:   monitor.Id
                                   ));

                }
            }

            return events;

        }

        /// <summary>
        /// The longest actual value an event carries (OCPP 2.1, EventDataType).
        /// </summary>
        public const Int32 MaxActualValueLength = 2500;

        /// <summary>
        /// The longest interval of a periodic monitor, in seconds: 30 days.
        /// </summary>
        public const Int32 MaxInterval = 30 * 24 * 60 * 60;

        #endregion


        #region ToJSON() / Restore(JSON, ComponentConfigs)

        /// <summary>
        /// What the CSMS has set, with what its monitors have seen last (N07.FR.12, N07.FR.13).
        /// </summary>
        public JObject ToJSON()
        {
            lock (gate)
                return new JObject(
                           new JProperty("base",      Base.ToString()),
                           new JProperty("level",     Level.AsNumber()),
                           new JProperty("lastId",    lastId),
                           new JProperty("monitors",  new JArray(monitors.
                                                                     Where (monitor => monitor.Origin == EventNotificationType.CustomMonitor).
                                                                     Select(monitor => JSONObject.Create(

                                                                                 new JProperty("id",           monitor.Id.Value),
                                                                                 new JProperty("component",    monitor.Component.ToJSON()),
                                                                                 new JProperty("variable",     monitor.Variable. ToJSON()),
                                                                                 new JProperty("type",         monitor.Type.     ToString()),
                                                                                 new JProperty("value",        monitor.Value),
                                                                                 new JProperty("severity",     monitor.Severity. AsNumber()),
                                                                                 new JProperty("transaction",  monitor.Transaction),
                                                                                 new JProperty("tripped",      monitor.Tripped),

                                                                           monitor.Reference is not null
                                                                               ? new JProperty("reference",    monitor.Reference)
                                                                               : null,

                                                                           monitor.Stream is not null
                                                                               ? new JProperty("stream",       monitor.Stream.ToJSON())
                                                                               : null

                                                                     ))))
                       );
        }

        /// <summary>
        /// Have again what was written down. A monitor whose variable is not there any more, or is
        /// not to be monitored any more, is gone (N04, remarks).
        /// </summary>
        /// <param name="JSON">What was written down.</param>
        /// <param name="ComponentConfigs">The components of the station.</param>
        public void Restore(JObject                        JSON,
                            ComponentConfigLookupDelegate  ComponentConfigs)
        {
            lock (gate)
            {

                // What the station came with again, may have taken an id.
                var taken = lastId;

                lastId = Math.Max(lastId, JSON["lastId"]?.Value<UInt64>() ?? 0);

                if (JSON["level"]?.Value<Byte>() is Byte level && SeveritiesExtensions.TryParse(level, out var severity))
                    Level = severity;

                if (JSON["base"]?.Value<String>() is String monitoringBase)
                    SetBase(MonitoringBase.Parse(monitoringBase));

                foreach (var json in (JSON["monitors"] as JArray ?? []).OfType<JObject>())
                {

                    if (json["component"] is not JObject componentJSON || !Component.TryParse(componentJSON, out var component, out _)     ||
                        json["variable"]  is not JObject variableJSON  || !Variable. TryParse(variableJSON,  out var variable,  out _)     ||
                       !SeveritiesExtensions.TryParse(json["severity"]?.Value<Byte>() ?? Byte.MaxValue,      out var itsSeverity)          ||
                       !DeviceModel.TryFind(component, variable, ComponentConfigs, out _, out var variableConfig, out _)                   ||
                        variableConfig.Characteristics?.SupportsMonitoring != true)
                    {
                        continue;
                    }

                    var id       = json["id"]!.Value<UInt64>();
                    var replaced = preconfigured.Any(monitor => monitor.Id.Value == id && Key(monitor.Component) == Key(component) && Key(monitor.Variable) == Key(variable));

                    if (replaced)
                        monitors.RemoveAll(monitor => monitor.Id.Value == id);

                    else if (id <= taken)
                        id = ++lastId;

                    monitors.Add(new VariableMonitor(
                                     VariableMonitoring_Id.Parse(id),
                                     component,
                                     variable,
                                     MonitorType.Parse(json["type"]!.Value<String>()!),
                                     json["value"]!.      AsDecimal(),
                                     itsSeverity,
                                     json["transaction"]?.Value<Boolean>() ?? false,
                                     json["reference"]?.  Value<String>()
                                 ) {
                                     Tripped  = json["tripped"]?.Value<Boolean>() ?? false,
                                     Stream   = json["stream"] is JObject stream
                                                    ? PeriodicEventStreamParameters.Parse(stream)
                                                    : null
                                 });

                }

            }
        }

        #endregion

        #region (private) Check(Data, ComponentConfigs, out Reference)

        /// <summary>
        /// Whether a monitor may be set as asked, and why not - with the value
        /// it starts from.
        /// </summary>
        private (SetMonitoringStatus Status, StatusInfo? Info) Check(SetMonitoringData              Data,
                                                                     ComponentConfigLookupDelegate  ComponentConfigs,
                                                                     out String?                    Reference)
        {

            Reference = null;

            if (!DeviceModel.TryFind(Data.Component, Data.Variable, ComponentConfigs, out var componentConfig, out var variableConfig, out var notFound))
                return (componentConfig is null ? SetMonitoringStatus.UnknownComponent : SetMonitoringStatus.UnknownVariable, notFound);

            if (variableConfig.Characteristics?.SupportsMonitoring != true)
                return (SetMonitoringStatus.Rejected,
                        new StatusInfo("UnsupportedParam", $"'{Data.Variable.Name}' of '{Data.Component.Name}' cannot be monitored."));

            if (IsReadable(variableConfig))
                Reference = variableConfig.Value;

            var isThreshold  = Data.MonitorType == MonitorType.UpperThreshold ||
                               Data.MonitorType == MonitorType.LowerThreshold;

            var isPeriodic   = Data.MonitorType == MonitorType.Periodic ||
                               Data.MonitorType == MonitorType.PeriodicClockAligned;

            var isNumeric    = variableConfig.Characteristics.DataType == DataTypes.Integer ||
                               variableConfig.Characteristics.DataType == DataTypes.Decimal ||
                               Number(Reference).HasValue;

            // N04.FR.05
            if (Data.MonitorType != MonitorType.Delta && !isThreshold && !isPeriodic)
                return (SetMonitoringStatus.UnsupportedMonitorType,
                        new StatusInfo("UnsupportedParam", $"Monitors of the kind {Data.MonitorType} are not supported: '{Data.Variable.Name}' has no target."));

            if (isThreshold && !isNumeric)
                return (SetMonitoringStatus.UnsupportedMonitorType,
                        new StatusInfo("UnsupportedParam", $"A threshold is for a number, and '{Data.Variable.Name}' is none."));

            // N04.FR.06
            if (isThreshold && (Data.Value < variableConfig.Characteristics.MinLimit ||
                                Data.Value > variableConfig.Characteristics.MaxLimit))
            {
                return (SetMonitoringStatus.Rejected,
                        new StatusInfo("ValueOutOfRange", $"'{Data.Variable.Name}' never gets there."));
            }

            // N04.FR.14
            if (Data.Value < 0 && Data.MonitorType == MonitorType.Delta)
                return (SetMonitoringStatus.Rejected,
                        new StatusInfo("ValueOutOfRange", "A delta is not negative."));

            if (isPeriodic && (Data.Value < 1 || Data.Value > MaxInterval))
                return (SetMonitoringStatus.Rejected,
                        new StatusInfo("ValueOutOfRange", $"An interval is between 1 and {MaxInterval} seconds."));

            if (WhyNot(Data.PeriodicEventStreamParameters) is StatusInfo whyNot)
                return (SetMonitoringStatus.Rejected, whyNot);

            if (Data.VariableMonitoringId is VariableMonitoring_Id id)
            {

                // N04.FR.13
                if (monitors.FirstOrDefault(monitor => monitor.Id == id) is not VariableMonitor replaced)
                    return (SetMonitoringStatus.Rejected,
                            new StatusInfo("NotFound", $"No monitor {id} to replace: the station gives a new monitor its id."));

                // N04.FR.18
                if (replaced.Origin == EventNotificationType.HardWiredMonitor)
                    return (SetMonitoringStatus.Rejected,
                            new StatusInfo("ReadOnly", $"Monitor {id} is hard-wired."));

                // N04.FR.16
                if (Key(replaced.Component) != Key(Data.Component) ||
                    Key(replaced.Variable)  != Key(Data.Variable))
                {
                    return (SetMonitoringStatus.Rejected,
                            new StatusInfo("InvalidValue", $"Monitor {id} is one of '{replaced.Variable.Name}' of '{replaced.Component.Name}'."));
                }

            }

            if (monitors.Any(monitor => monitor.Id       != Data.VariableMonitoringId &&
                                        monitor.Type     == Data.MonitorType          &&
                                        monitor.Severity == Data.Severity             &&
                                        Key(monitor.Component) == Key(Data.Component) &&
                                        Key(monitor.Variable)  == Key(Data.Variable)))
            {
                return (SetMonitoringStatus.Duplicate, null);
            }

            return (SetMonitoringStatus.Accepted, null);

        }

        #endregion

        #region (static) WhyNot(Parameters) / (private static) StreamOf(Data)

        /// <summary>
        /// The number of values a periodic event stream collects at most.
        /// </summary>
        public const Int32 MaxStreamValues = 1000;

        /// <summary>
        /// Why there cannot be a periodic event stream like this, or null.
        /// </summary>
        public static StatusInfo? WhyNot(PeriodicEventStreamParameters? Parameters)
        {

            if (Parameters is null)
                return null;

            // N11.FR.09: it would never be sent.
            if (!(Parameters.MaxTime  > TimeSpan.Zero) &&
                !(Parameters.MaxItems > 0))
            {
                return new StatusInfo("MissingParam", "A periodic event stream needs an interval, a number of values, or both.");
            }

            if (Parameters.MaxItems > MaxStreamValues)
                return new StatusInfo("ValueOutOfRange", $"A periodic event stream sends at most {MaxStreamValues} values at once.");

            return null;

        }

        /// <summary>
        /// The stream of a monitor that can have one: a stream says neither whether a threshold was
        /// exceeded, nor whether it is not any more.
        /// </summary>
        private static PeriodicEventStreamParameters? StreamOf(SetMonitoringData Data)

            => Data.MonitorType == MonitorType.UpperThreshold ||
               Data.MonitorType == MonitorType.LowerThreshold
                   ? null
                   : Data.PeriodicEventStreamParameters;

        #endregion

        #region (private static) Moved(Reference, Value, Delta) / Meets / Names / Key

        /// <summary>
        /// Whether a value moved from the one a delta is measured from: by more
        /// than the delta, for numbers (N07.FR.18); at all, for anything else.
        /// </summary>
        private static Boolean Moved(String?  Reference,
                                     String   Value,
                                     Decimal  Delta)
        {

            if (Number(Reference) is Decimal before &&
                Number(Value)     is Decimal now)
            {
                return Math.Abs(now - before) > Delta;
            }

            return !String.Equals(Reference ?? "", Value, StringComparison.Ordinal);

        }

        private static Boolean Meets(VariableMonitor      Monitor,
                                     MonitoringCriterion  Criterion)

            => Criterion switch {
                   MonitoringCriterion.ThresholdMonitoring  => Monitor.Type == MonitorType.UpperThreshold || Monitor.Type == MonitorType.LowerThreshold,
                   MonitoringCriterion.DeltaMonitoring      => Monitor.Type == MonitorType.Delta          || Monitor.Type == MonitorType.TargetDelta || Monitor.Type == MonitorType.TargetDeltaRelative,
                   MonitoringCriterion.PeriodicMonitoring   => Monitor.IsPeriodic,
                   _                                        => false
               };

        /// <summary>
        /// Whether a component and variable of a request name a monitor's: the
        /// same component, any instance, EVSE and connector of it where none is
        /// named, and any variable of it where none is named (N02.FR.14 - N02.FR.20).
        /// </summary>
        private static Boolean Names(ComponentVariable  Named,
                                     VariableMonitor    Monitor)

            => String.Equals(Named.Component.Name, Monitor.Component.Name, StringComparison.OrdinalIgnoreCase)                    &&
               (Named.Component.EVSE is null ||
                   Named.Component.EVSE.Id == Monitor.Component.EVSE?.Id &&
                   (Named.Component.EVSE.ConnectorId is null || Named.Component.EVSE.ConnectorId == Monitor.Component.EVSE.ConnectorId)) &&
               (Named.Component.Instance is null || ComponentConfigStore.SameInstance(Named.Component.Instance, Monitor.Component.Instance)) &&
               (Named.Variable is null ||
                   String.Equals(Named.Variable.Name, Monitor.Variable.Name, StringComparison.OrdinalIgnoreCase) &&
                   (Named.Variable.Instance is null || ComponentConfigStore.SameInstance(Named.Variable.Instance, Monitor.Variable.Instance)));

        private static Decimal? Number(String? Text)

            => Decimal.TryParse(Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
                   ? number
                   : null;

        /// <summary>
        /// Whether the CSMS may know the value of a variable.
        /// </summary>
        private static Boolean IsReadable(VariableConfig VariableConfig)

            => !VariableConfig.IsSecret &&
                VariableConfig.Attributes?.Mutability != MutabilityTypes.WriteOnly;

        private static String Key(Component Component)
            => $"{Component.Name.ToLowerInvariant()}|{Component.Instance?.ToLowerInvariant()}|{Component.EVSE?.Id}|{Component.EVSE?.ConnectorId}";

        private static String Key(Variable Variable)
            => $"{Variable.Name.ToLowerInvariant()}|{Variable.Instance?.ToLowerInvariant()}";

        #endregion

    }

}
