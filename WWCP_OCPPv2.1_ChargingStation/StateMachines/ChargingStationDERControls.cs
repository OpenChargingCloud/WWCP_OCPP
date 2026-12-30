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

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    #region (class) InstalledDERControl

    /// <summary>
    /// A DER control the CSMS has set.
    /// </summary>
    public sealed class InstalledDERControl
    {

        #region Properties

        /// <summary>
        /// What the CSMS has set: this has exactly the one control that belongs to its type.
        /// </summary>
        public SetDERControlRequest        Setting         { get; }

        /// <summary>
        /// The identification of this control.
        /// </summary>
        public DERControl_Id               Id
            => Setting.ControlId;

        /// <summary>
        /// The type of this control.
        /// </summary>
        public DERControlType              ControlType     { get; }

        /// <summary>
        /// Whether this control counts whenever no scheduled one does.
        /// </summary>
        public Boolean                     IsDefault
            => Setting.IsDefault;

        /// <summary>
        /// The priority: the lower this number, the more important is this control.
        /// </summary>
        public Byte                        Priority        { get; }

        /// <summary>
        /// When a scheduled control begins, or null when it began at once.
        /// </summary>
        public DateTimeOffset?             StartTime       { get; }

        /// <summary>
        /// When a scheduled control ends, or null when it does not.
        /// </summary>
        public DateTimeOffset?             EndTime         { get; internal set; }

        /// <summary>
        /// Whether another control has taken the place of this one, for good.
        /// </summary>
        public Boolean                     IsSuperseded    { get; internal set; }

        /// <summary>
        /// Whether a scheduled control has begun.
        /// </summary>
        public Boolean                     HasStarted      { get; internal set; }

        /// <summary>
        /// Whether this is a scheduled control that is executed now.
        /// </summary>
        public Boolean                     IsActive
            => HasStarted && !IsSuperseded;

        /// <summary>
        /// The controls whose place this one took when it began.
        /// </summary>
        public IReadOnlyList<DERControl_Id>  SupersededIds   { get; internal set; } = [];

        #endregion

        #region Constructor(s)

        internal InstalledDERControl(SetDERControlRequest  Setting,
                                     DateTimeOffset        Since,
                                     DateTimeOffset?       EndTime   = null)
        {

            this.Setting      = Setting;
            this.ControlType  = Setting.ControlType!.Value;

            var (priority, startTime, duration) = TimesOf(Setting);

            this.Priority     = priority;
            this.StartTime    = startTime;
            this.EndTime      = EndTime ?? (startTime ?? Since) + duration;

        }

        #endregion


        #region (internal, static) TimesOf(Setting)

        /// <summary>
        /// The priority of a control, and when it counts. "EnterService" and "Gradients" know no times.
        /// </summary>
        internal static (Byte Priority, DateTimeOffset? StartTime, TimeSpan? Duration) TimesOf(SetDERControlRequest Setting)

            => Setting switch {
                   { Curve:                     { } curve    } => (curve.   Priority, curve.   StartTime, curve.   Duration),
                   { FixedPowerFactorAbsorbing: { } absorbed } => (absorbed.Priority, absorbed.StartTime, absorbed.Duration),
                   { FixedPowerFactorInjecting: { } injected } => (injected.Priority, injected.StartTime, injected.Duration),
                   { FixedVAR:                  { } fixedVAR } => (fixedVAR.Priority, fixedVAR.StartTime, fixedVAR.Duration),
                   { FrequencyDroop:            { } droop    } => (droop.   Priority, droop.   StartTime, droop.   Duration),
                   { LimitMaxDischarge:         { } limit    } => (limit.   Priority, limit.   StartTime, limit.   Duration),
                   { EnterService:              { } service  } => (service. Priority, null,               null),
                   { Gradient:                  { } gradient } => (gradient.Priority, null,               null),
                   _                                           => (Byte.MaxValue,     null,               null)
               };

        #endregion

    }

    #endregion


    /// <summary>
    /// The DER controls of a charging station (R04), and what the CSMS is told of them (R05).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Which types of controls there are is up to the EVSEs: see <see cref="DCDERCtrlr"/> and
    /// <see cref="ACDERCtrlr"/>. Without any of these the station supports none.
    /// </para>
    /// <para>
    /// For every type there is at most one control that is executed: the scheduled one that is
    /// active, or else the default one. The part 2 leaves open what happens to controls of the same
    /// priority: here the newer one is preferred, and scheduled ones that do not overlap stay both.
    /// A new default control of less importance than the current one is superseded at once, as it is
    /// written for scheduled ones (R04.FR.08).
    /// </para>
    /// <para>
    /// This knows which control counts, not what the grid does: whoever drives the inverter reads
    /// <see cref="InEffect"/>, and says when a control takes over (<see cref="IChargingStationSimulator.DERControlTakesOver"/>).
    /// </para>
    /// </remarks>
    public sealed class ChargingStationDERControls : IDisposable
    {

        #region (record) Alarm

        private sealed record Alarm(DERControlType      ControlType,
                                    GridEventFaultType  Fault);

        #endregion

        #region Data

        /// <summary>
        /// The number of controls in one report, and of superseded controls in one message.
        /// </summary>
        public const Int32 AtOnce = 24;

        private readonly TestChargingStationNode    station;
        private readonly Lock                       gate        = new();
        private readonly List<InstalledDERControl>  installed   = [];

        private readonly UntoldNews                 news;
        private          ITimer?                    timer;
        private          Alarm?                     alarm;
        private          Boolean                    isDisposed;

        #endregion

        #region Properties

        /// <summary>
        /// All controls, in the order they were set.
        /// </summary>
        public IReadOnlyList<InstalledDERControl>  All
        {
            get
            {
                lock (gate)
                    return [.. installed];
            }
        }

        /// <summary>
        /// The controls that are executed now: at most one of every type.
        /// </summary>
        public IReadOnlyList<InstalledDERControl>  InEffect
        {
            get
            {
                lock (gate)
                    return [.. installed.Select  (control => control.ControlType).
                                         Distinct().
                                         Select  (ExecutedOf).
                                         OfType<InstalledDERControl>()];
            }
        }

        /// <summary>
        /// The types of controls at least one EVSE supports.
        /// </summary>
        public IEnumerable<DERControlType>         Supported

            => station.EVSEs.SelectMany(evse => evse.GetComponentConfigs<ADERCtrlr>(nameof(DCDERCtrlr)).
                                         Concat(evse.GetComponentConfigs<ADERCtrlr>(nameof(ACDERCtrlr)))).
                             SelectMany(controller => controller.ModesSupported).
                             Distinct  ();

        #endregion

        #region Constructor(s)

        internal ChargingStationDERControls(TestChargingStationNode ChargingStation)
        {
            this.station  = ChargingStation;
            this.news     = new UntoldNews(ChargingStation);
        }

        #endregion


        #region (internal) Set(Setting)

        /// <summary>
        /// Set a control. One of the same identification is replaced.
        /// </summary>
        /// <returns>What to answer, and which controls are superseded: older ones, or this one.</returns>
        internal (DERControlStatus Status, StatusInfo? Reason, IReadOnlyList<DERControl_Id> SupersededIds) Set(SetDERControlRequest Setting)
        {

            // R04.FR.01
            if (Setting.ControlType is not DERControlType controlType || !Supported.Contains(controlType))
                return (DERControlStatus.NotSupported, null, []);

            var now = station.Now;

            if (WhyNot(Setting, controlType, now) is StatusInfo reason)
                return (DERControlStatus.Rejected, reason, []);

            var control = new InstalledDERControl(Setting, now);
            var ids     = new List<DERControl_Id>();

            lock (gate)
            {

                // Whatever is over by now is no obstacle.
                StartAndEnd(now);

                installed.RemoveAll(other => other.Id == control.Id);

                var others = installed.Where(other => other.ControlType == controlType       &&
                                                      other.IsDefault   == control.IsDefault &&
                                                     !other.IsSuperseded).
                                       ToArray();

                // R04.FR.08
                if (others.Any(other => other.Priority < control.Priority && (other.IsDefault || other.HasStarted)))
                {
                    control.IsSuperseded = true;
                    ids.Add(control.Id);
                }

                // R04.FR.03, R04.FR.06 - and one that is active stays so until this one begins (R04.FR.07).
                else
                    foreach (var other in others)
                        if (!other.HasStarted &&
                            (other.Priority >  control.Priority ||
                             other.Priority == control.Priority && (control.IsDefault || Overlap(other, control, now))))
                        {
                            other.IsSuperseded = true;
                            ids.Add(other.Id);
                        }

                installed.Add(control);

            }

            station.Memory?.Save();

            return (DERControlStatus.Accepted, null, [.. ids.Take(AtOnce)]);

        }

        #endregion

        #region (private, static) WhyNot(Setting, ControlType, Now)

        /// <summary>
        /// Why a control of a supported type cannot be set, or null when it can.
        /// </summary>
        private static StatusInfo? WhyNot(SetDERControlRequest  Setting,
                                          DERControlType        ControlType,
                                          DateTimeOffset        Now)
        {

            #region R04.FR.16, R04.FR.17: exactly the field that belongs to the type

            var given     = new Object?[] {
                                Setting.Curve,         Setting.EnterService,   Setting.FixedPowerFactorAbsorbing, Setting.FixedPowerFactorInjecting,
                                Setting.FixedVAR,      Setting.FrequencyDroop, Setting.Gradient,                  Setting.LimitMaxDischarge
                            }.OfType<Object>().ToArray();

            Object? wanted =

                  ControlType == DERControlType.EnterService       ? Setting.EnterService
                : ControlType == DERControlType.FixedPFAbsorb      ? Setting.FixedPowerFactorAbsorbing
                : ControlType == DERControlType.FixedPFInject      ? Setting.FixedPowerFactorInjecting
                : ControlType == DERControlType.FixedVar           ? Setting.FixedVAR
                : ControlType == DERControlType.FreqDroop          ? Setting.FrequencyDroop
                : ControlType == DERControlType.Gradients          ? Setting.Gradient
                : ControlType == DERControlType.LimitMaxDischarge  ? Setting.LimitMaxDischarge
                :                                                    Setting.Curve;

            if (wanted is null)
                return new StatusInfo("MissingParam",       $"A control of the type '{ControlType}' needs the field that belongs to it.");

            if (given.Length > 1)
                return new StatusInfo("InvalidCombination", $"Only the field that belongs to '{ControlType}' is allowed.");

            #endregion

            #region R04.FR.13, R04.FR.15: when it counts

            var (_, startTime, duration) = InstalledDERControl.TimesOf(Setting);

            if (Setting.IsDefault && (startTime.HasValue || duration.HasValue))
                return new StatusInfo("InvalidCombination", "A default control has neither a start time nor a duration.");

            if (!Setting.IsDefault && (ControlType == DERControlType.EnterService || ControlType == DERControlType.Gradients))
                return new StatusInfo("InvalidCombination", $"'{ControlType}' is a default control only.");

            if ((startTime ?? Now) + duration <= Now)
                return new StatusInfo("InvalidValue",       "This control is over already.");

            #endregion

            #region R04.FR.50 - R04.FR.56: the unit of a curve

            if (Setting.Curve is DERCurve curve && !UnitsOf(ControlType).Contains(curve.YUnit))
                return new StatusInfo("InvalidValue",       $"The unit of a '{ControlType}' curve is not '{curve.YUnit}', but {String.Join(" or ", UnitsOf(ControlType).Select(unit => $"'{unit}'"))}.");

            if (Setting.LimitMaxDischarge?.PowerMonitoringMustTrip is DERCurve mustTrip && mustTrip.YUnit != DERUnit.Not_Applicable)
                return new StatusInfo("InvalidValue",       $"The unit of 'powerMonitoringMustTrip' is not '{mustTrip.YUnit}', but '{DERUnit.Not_Applicable}'.");

            #endregion

            return null;

        }

        private static DERUnit[] UnitsOf(DERControlType ControlType)

            => ControlType == DERControlType.FreqWatt || ControlType == DERControlType.VoltWatt
                   ? [ DERUnit.PctMaxW,   DERUnit.PctWAvail   ]
             : ControlType == DERControlType.VoltVar  || ControlType == DERControlType.WattVar
                   ? [ DERUnit.PctMaxVar, DERUnit.PctVarAvail ]
             :       [ DERUnit.Not_Applicable ];

        #endregion

        #region (private, static) Overlap(One, Other, Now) / IsPreferred(One, Other)

        private static Boolean Overlap(InstalledDERControl  One,
                                       InstalledDERControl  Other,
                                       DateTimeOffset       Now)

            => (One.  StartTime ?? Now) < (Other.EndTime ?? DateTimeOffset.MaxValue) &&
               (Other.StartTime ?? Now) < (One.  EndTime ?? DateTimeOffset.MaxValue);

        /// <summary>
        /// The more important one is preferred, and the newer one of two that are equal.
        /// </summary>
        private Boolean IsPreferred(InstalledDERControl  One,
                                    InstalledDERControl  Other)

            => One.Priority != Other.Priority
                   ? One.Priority           < Other.Priority
                   : installed.IndexOf(One) > installed.IndexOf(Other);

        #endregion

        #region (private) ExecutedOf(ControlType)

        /// <summary>
        /// The control of a type that is executed now (R04.FR.09, R04.FR.11).
        /// </summary>
        private InstalledDERControl? ExecutedOf(DERControlType ControlType)

            => installed.FirstOrDefault(control => control.ControlType == ControlType && control.IsActive) ??
               installed.FirstOrDefault(control => control.ControlType == ControlType && control.IsDefault && !control.IsSuperseded);

        #endregion

        #region (internal) Clear(Request)

        /// <summary>
        /// Remove controls. One that another one has taken the place of does not come back.
        /// </summary>
        internal DERControlStatus Clear(ClearDERControlRequest Request)
        {

            var everything = Request.ControlId is null && Request.ControlType is null;

            // R04.FR.43
            if (Request.ControlId is null && Request.ControlType.HasValue && !Supported.Contains(Request.ControlType.Value))
                return DERControlStatus.NotSupported;

            Int32 cleared;

            lock (gate)
            {

                StartAndEnd(station.Now);

                cleared = installed.RemoveAll(control => Matches(control, Request.IsDefault, Request.ControlType, Request.ControlId));

            }

            if (cleared > 0)
                station.Memory?.Save();

            // R04.FR.41, R04.FR.42, R04.FR.44
            return cleared > 0 || everything
                       ? DERControlStatus.Accepted
                       : DERControlStatus.NotFound;

        }

        #endregion

        #region (internal) Find(Request)

        /// <summary>
        /// The controls the CSMS asks for.
        /// </summary>
        internal (DERControlStatus Status, IReadOnlyList<InstalledDERControl> Controls) Find(GetDERControlRequest Request)
        {

            // R04.FR.36
            if (Request.ControlType.HasValue && !Supported.Contains(Request.ControlType.Value))
                return (DERControlStatus.NotSupported, []);

            InstalledDERControl[] found;

            lock (gate)
            {

                StartAndEnd(station.Now);

                found = [.. installed.Where(control => Matches(control, Request.IsDefault, Request.ControlType, Request.ControlId))];

            }

            return (found.Length > 0
                        ? DERControlStatus.Accepted
                        : DERControlStatus.NotFound,
                    found);

        }

        private static Boolean Matches(InstalledDERControl  Control,
                                       Boolean?             IsDefault,
                                       DERControlType?      ControlType,
                                       DERControl_Id?       ControlId)

            => (IsDefault   is null || Control.IsDefault   == IsDefault)   &&
               (ControlType is null || Control.ControlType == ControlType) &&
               (ControlId   is null || Control.Id          == ControlId);

        #endregion

        #region (internal) Report(RequestId, Controls)

        /// <summary>
        /// Send the controls the CSMS has asked for (R04.FR.31, R04.FR.32).
        /// </summary>
        internal async Task Report(Int32                               RequestId,
                                   IReadOnlyList<InstalledDERControl>  Controls)
        {

            for (var i = 0; i < Controls.Count; i += AtOnce)
            {

                var some = Controls.Skip(i).Take(AtOnce).ToArray();

                IEnumerable<DERControlReport<T>> Those<T>(Func<SetDERControlRequest, T?> Of)
                    where T : class

                    => some.Where (control => Of(control.Setting) is not null).
                            Select(control => {

                                // These two are always default controls, and their reports do not say so.
                                var isDefaultOnly = typeof(T) == typeof(DEREnterService) || typeof(T) == typeof(DERGradient);

                                return new DERControlReport<T>(
                                           control.Id,
                                           Of(control.Setting)!,
                                           typeof(T) == typeof(DERCurve) ? control.ControlType : null,
                                           isDefaultOnly                 ? null                : control.IsDefault,
                                           isDefaultOnly                 ? null                : control.IsSuperseded
                                       );

                            }).
                            ToArray();

                await station.ReportDERControl(
                          GetDERControlRequestId:      RequestId,
                          Curves:                      Those(setting => setting.Curve),
                          EnterServices:               Those(setting => setting.EnterService),
                          FixedPowerFactorsAbsorbing:  Those(setting => setting.FixedPowerFactorAbsorbing),
                          FixedPowerFactorsInjecting:  Those(setting => setting.FixedPowerFactorInjecting),
                          FixedVARs:                   Those(setting => setting.FixedVAR),
                          FrequencyDroops:             Those(setting => setting.FrequencyDroop),
                          Gradients:                   Those(setting => setting.Gradient),
                          LimitMaxDischarges:          Those(setting => setting.LimitMaxDischarge),
                          ToBeContinued:               i + AtOnce < Controls.Count
                      );

            }

        }

        #endregion


        #region (private) StartAndEnd(Now)

        /// <summary>
        /// Begin and end the scheduled controls whose time has come, and note down what the CSMS is
        /// to be told of it.
        /// </summary>
        /// <returns>Whether anything has changed.</returns>
        private Boolean StartAndEnd(DateTimeOffset Now)
        {

            var hasChanged = false;

            #region R04.FR.10, R04.FR.22

            foreach (var control in installed.Where(control => control.EndTime <= Now).ToArray())
            {

                hasChanged = true;
                installed.Remove(control);

                if (control.IsActive)
                    TellOf(control, Started: false, Now);

            }

            #endregion

            #region R04.FR.20, R04.FR.21

            // Of those that begin at the same time only the preferred one does.
            foreach (var control in installed.Where(control => !control.IsDefault && !control.HasStarted && !control.IsSuperseded &&
                                                              (control.StartTime ?? Now) <= Now).
                                              Order(Comparer<InstalledDERControl>.Create((one, other) => ReferenceEquals(one, other) ? 0
                                                                                                             : IsPreferred(one, other) ? -1 : 1)).
                                              ToArray())
            {

                hasChanged  = true;

                var active  = installed.FirstOrDefault(other => other.ControlType == control.ControlType && other.IsActive);

                if (active is not null && IsPreferred(active, control))
                {
                    control.IsSuperseded = true;
                    continue;
                }

                if (active is not null)
                {
                    active. IsSuperseded   = true;
                    control.SupersededIds  = [ active.Id ];
                }

                control.HasStarted = true;

                TellOf(control, Started: true, Now);

            }

            #endregion

            return hasChanged;

        }

        private void TellOf(InstalledDERControl  Control,
                            Boolean              Started,
                            DateTimeOffset       Now)
        {

            var ids = Control.SupersededIds;

            news.Add(async () => (await station.NotifyDERStartStop(
                                                  Control.Id,
                                                  Now,
                                                  Started,
                                                  ids
                                              )).Result);

        }

        #endregion

        #region (internal) ClockWasSet(By)

        /// <summary>
        /// The clock was wrong. A control that began at once, for some time, has this time left still;
        /// what begins at a certain time was always meant by the right clock.
        /// </summary>
        internal void ClockWasSet(TimeSpan By)
        {
            lock (gate)
                foreach (var control in installed.Where(control => control.StartTime is null))
                    control.EndTime += By;
        }

        #endregion

        #region (internal) Update()

        /// <summary>
        /// The controls or the time have changed, or the CSMS can be told again.
        /// </summary>
        internal async Task Update()
        {

            Boolean hasChanged;

            lock (gate)
            {

                if (isDisposed)
                    return;

                var now     = station.Now;
                hasChanged  = StartAndEnd(now);

                // R05.FR.02: what is not executed any more does not influence anything.
                if (alarm is not null && ExecutedOf(alarm.ControlType) is null)
                {
                    TellOfAlarm(alarm, HasEnded: true, now, null);
                    alarm = null;
                }

                WaitForTheNext(now);

            }

            if (hasChanged)
                station.Memory?.Save();

            await news.Tell();

        }

        private void WaitForTheNext(DateTimeOffset Now)
        {

            timer?.Dispose();
            timer = null;

            var next = installed.Where     (control => !control.IsDefault).
                                 SelectMany(control => new[] { control.HasStarted || control.IsSuperseded ? null : control.StartTime, control.EndTime }).
                                 Min       ();

            if (next is null)
                return;

            var wait = next.Value - Now;

            // A timer may be somewhat early, and there is a longest time it can wait.
            timer    = station.Clock.CreateTimer(
                           _ => InTheBackground(Update),
                           null,
                           wait > TimeSpan.FromHours(1)
                               ? TimeSpan.FromHours(1)
                               : wait < TimeSpan.FromMilliseconds(1)
                                     ? TimeSpan.FromMilliseconds(1)
                                     : wait,
                           Timeout.InfiniteTimeSpan
                       );

        }

        #endregion

        #region (internal) TakesOver(ControlType, Fault, ExtraInfo) / Releases()

        /// <summary>
        /// A control influences what flows to or from an EV now, because of a fault of the grid (R05).
        /// </summary>
        /// <returns>Whether this is news: there is such a control, and it did not do so before.</returns>
        internal async Task<Boolean> TakesOver(DERControlType      ControlType,
                                               GridEventFaultType  Fault,
                                               String?             ExtraInfo)
        {

            var takesOver = new Alarm(ControlType, Fault);

            lock (gate)
            {

                if (alarm == takesOver || ExecutedOf(ControlType) is null)
                    return false;

                // R05.FR.03, R05.FR.04: there is one alarm, and it is another control that causes it.
                alarm = takesOver;
                TellOfAlarm(takesOver, HasEnded: false, station.Now, ExtraInfo);

            }

            await news.Tell();

            return true;

        }

        /// <summary>
        /// No control influences anything any more (R05.FR.02).
        /// </summary>
        internal async Task<Boolean> Releases()
        {

            lock (gate)
            {

                if (alarm is null)
                    return false;

                TellOfAlarm(alarm, HasEnded: true, station.Now, null);
                alarm = null;

            }

            await news.Tell();

            return true;

        }

        private void TellOfAlarm(Alarm           Alarm,
                                 Boolean         HasEnded,
                                 DateTimeOffset  Now,
                                 String?         ExtraInfo)

            => news.Add(async () => (await station.NotifyDERAlarm(
                                                     Alarm.ControlType,
                                                     Now,
                                                     Alarm.Fault,
                                                     HasEnded,
                                                     ExtraInfo
                                                 )).Result);

        #endregion


        #region (internal) ToJSON() / Restore(JSON)

        /// <summary>
        /// The controls outlive a loss of power (R01.FR.02).
        /// </summary>
        internal JArray ToJSON()
        {
            lock (gate)
                return new JArray(installed.Select(control => new JObject(
                                                                  new JProperty("setting",        control.Setting.ToJSON()),
                                                                  new JProperty("isSuperseded",   control.IsSuperseded),
                                                                  new JProperty("hasStarted",     control.HasStarted),
                                                                  new JProperty("endTime",        control.EndTime?.ToString("o")),
                                                                  new JProperty("supersededIds",  new JArray(control.SupersededIds.Select(id => id.ToString())))
                                                              )));
        }

        internal void Restore(IEnumerable<JObject> JSON)
        {

            foreach (var json in JSON)
            {

                if (json["setting"] is not JObject settingJSON ||
                   !SetDERControlRequest.TryParse(settingJSON,
                                                  Request_Id.NewRandom(),
                                                  SourceRouting.To(station.Id),
                                                  NetworkPath.Empty,
                                                  out var setting,
                                                  out var errorResponse))
                {
                    DebugX.Log($"Charging station '{station.Id}': This DER control cannot be restored: {json}");
                    continue;
                }

                var control = new InstalledDERControl(
                                  setting,
                                  station.Now,
                                  json["endTime"] is JValue { Type: not JTokenType.Null } endTime ? ChargingStationMemory.TimeOf(endTime) : null
                              ) {
                                  IsSuperseded   = json["isSuperseded"]?. Value<Boolean>() == true,
                                  HasStarted     = json["hasStarted"]?.   Value<Boolean>() == true,
                                  SupersededIds  = [.. json["supersededIds"]?.Values<String>().Select(id => DERControl_Id.Parse(id!)) ?? []]
                              };

                lock (gate)
                    installed.Add(control);

            }

        }

        #endregion

        #region (private) InTheBackground(What)

        private void InTheBackground(Func<Task> What)

            => _ = Task.Run(async () => {
                       try
                       {
                           await What();
                       }
                       catch (Exception e)
                       {
                           DebugX.LogException(e, $"Charging station '{station.Id}': its DER controls");
                       }
                   });

        #endregion

        #region Dispose()

        /// <summary>
        /// Begin and end nothing any more.
        /// </summary>
        public void Dispose()
        {
            lock (gate)
            {
                isDisposed = true;
                timer?.Dispose();
                timer = null;
            }
        }

        #endregion

    }

}
