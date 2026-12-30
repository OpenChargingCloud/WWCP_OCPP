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

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// What a <see cref="TimeKeeper"/> says about itself in the device model: the ClockCtrlr of
    /// part 2, 2.1.25 - 2.1.33, and the controllers of the white paper "Secure Time Synchronization".
    /// </summary>
    /// <remarks>
    /// A CSMS can choose the time sources, switch groups and time servers on and off, and say what
    /// it wants to be told. Whom the node believes is not up to it: this is what keeps the time
    /// right when somebody else has got hold of the CSMS.
    /// </remarks>
    /// <param name="Keeper">Keeps the time.</param>
    public sealed class TimeKeeperSource(TimeKeeper Keeper) : IClockControllerSource,
                                                              INTPControllerSource,
                                                              ISetVariablesSource
    {

        #region Properties

        /// <summary>
        /// Keeps the time.
        /// </summary>
        public TimeKeeper Keeper { get; } = Keeper;

        #endregion


        #region ClockCtrlr

        IEnumerable<String> IClockControllerSource.Variables
            => [ "DateTime", "TimeAdjustmentReportingThreshold", "TimeSource" ];

        IEnumerable<String> IClockControllerSource.WritableVariables
            => [ "TimeAdjustmentReportingThreshold", "TimeSource" ];

        String? IClockControllerSource.Value(String   Variable,
                                             String?  Instance)

            => Variable switch {
                   "DateTime"                          => Keeper.Clock.GetUtcNow().ToISO8601(),
                   "TimeAdjustmentReportingThreshold"  => Text(Keeper.ReportingThreshold) ?? "",
                   "TimeSource"                        => String.Join(',', Keeper.Sources),
                   _                                   => null
               };

        #endregion

        #region NTPController

        public IEnumerable<String> ControllerVariables

            => Keeper.Groups.Any(group => group.IsLegal)
                   ? [ "LegalTime", "LegalTimeReason" ]
                   : [];

        public String? ControllerValue(String Variable)
        {

            var whyNot = Keeper.Groups.FirstOrDefault(group => group.IsLegal)?.WhyNotLegalTime(Keeper.Clock.GetUtcNow());

            return Variable switch {
                       "LegalTime"        => Text(whyNot is null),
                       "LegalTimeReason"  => whyNot ?? "",
                       _                  => null
                   };

        }

        #endregion

        #region NTPClientGroupController

        public IEnumerable<String> Groups
            => Keeper.Groups.Select(group => group.Id);

        public IEnumerable<String> GroupVariables

            => [ "Enabled", "MinServers", "MaxDeviation", "MinInterval", "MaxInterval", "Timeout", "ErrorsInARow",
                 "LastCheck", "LastOffset", "LegalTimeAuthority", "LegalTimeTolerance", "LegalTimeMaxAge" ];

        public IEnumerable<String> WritableGroupVariables
            => [ "Enabled" ];

        public String? GroupValue(String  Group,
                                  String  Variable)

            => GroupOf(Group) is TimeServerGroup group
                   ? Variable switch {
                         "Enabled"             => Text(group.Enabled),
                         "MinServers"          => group.MinServers.  ToString(CultureInfo.InvariantCulture),
                         "MaxDeviation"        => Text(group.MaxDeviation),
                         "MinInterval"         => Text(group.MinInterval),
                         "MaxInterval"         => Text(group.MaxInterval),
                         "Timeout"             => Text(group.Timeout),
                         "ErrorsInARow"        => group.ErrorsInARow.ToString(CultureInfo.InvariantCulture),
                         "LastCheck"           => group.LastCheck?.ToISO8601() ?? "",
                         "LastOffset"          => Text(group.LastOffset)       ?? "",
                         "LegalTimeAuthority"  => group.LegalTimeAuthority     ?? "",
                         "LegalTimeTolerance"  => Text(group.LegalTimeTolerance),
                         "LegalTimeMaxAge"     => Text(group.LegalTimeMaxAge),
                         _                     => null
                     }
                   : null;

        #endregion

        #region NTPClientController

        public IEnumerable<String> ClientsOf(String Group)

            => GroupOf(Group)?.Servers.Select(server => server.Id) ?? [];

        public IEnumerable<String> ClientVariables
            => [ "Enabled", "ServerURL", "ServerPort", "Mode", "Priority" ];

        public IEnumerable<String> WritableClientVariables
            => [ "Enabled" ];

        public String? ClientValue(String  Client,
                                   String  Variable)

            => ServerOf(Client) is TimeServer server
                   ? Variable switch {

                         "Enabled"     => Text(server.EndPoint.Enabled),
                         "Priority"    => server.EndPoint.Priority.ToString(CultureInfo.InvariantCulture),
                         "Mode"        => server.Mode,

                         // Where it is, only the node with its keys knows: it says so each time.
                         "ServerURL"   => server.Keys is null ? server.EndPoint.Hostname.Trimmed    : "",
                         "ServerPort"  => server.Keys is null ? server.EndPoint.NTPPort. ToString() : "",

                         _             => null

                     }
                   : null;

        #endregion


        #region BaseUnitOf(Component) / SetVariablesAsync(Entries, DataConsistencyModel, CancellationToken)

        /// <summary>
        /// All of this is about one clock.
        /// </summary>
        public Object BaseUnitOf(ComponentConfig Component)
            => this;


        /// <summary>
        /// Take over what the CSMS has written: every value was checked by its type before.
        /// </summary>
        public Task<IReadOnlyList<SetVariableResult>> SetVariablesAsync(IReadOnlyList<SetVariableEntry>  Entries,
                                                                        DataConsistencyModel             DataConsistencyModel,
                                                                        CancellationToken                CancellationToken)
        {

            var changes = Entries.Select(entry => (Entry: entry, Change: ChangeOf(entry, out var whyNot), WhyNot: whyNot)).ToArray();

            // All of them, or none.
            var isRefused = DataConsistencyModel == DataConsistencyModel.ACID &&
                            changes.Any(change => change.Change is null);

            var results = new List<SetVariableResult>();

            foreach (var (entry, change, whyNot) in changes)
            {

                if (change is not null && !isRefused)
                    change();

                results.Add(
                    new SetVariableResult(
                        change is not null && !isRefused
                            ? SetVariableStatus.Accepted
                            : SetVariableStatus.Rejected,
                        entry.Data.Component,
                        entry.Data.Variable,
                        entry.Data.AttributeType,
                        whyNot ?? (isRefused
                                       ? new StatusInfo("InvalidValue", "Another value of this request can not be set!")
                                       : null)
                    )
                );

            }

            return Task.FromResult<IReadOnlyList<SetVariableResult>>(results);

        }


        private Action? ChangeOf(SetVariableEntry  Entry,
                                 out StatusInfo?   WhyNot)
        {

            WhyNot         = null;

            var value      = Entry.Data.AttributeValue ?? "";
            var instance   = Entry.Component.Instance;
            var isEnabled  = String.Equals(value, "true", StringComparison.OrdinalIgnoreCase);

            switch (Entry.Component.Name, Entry.Variable.Name)
            {

                case (ClockController.ComponentName, _):
                    return ChangeOfTheClock(Entry.Variable.Name, value, out WhyNot);

                case (nameof(NTPClientGroupController), "Enabled") when GroupOf(instance) is TimeServerGroup group:
                    if (IsOneOf(value, out WhyNot))
                        return () => group.Enabled = isEnabled;
                    return null;

                case (nameof(NTPClientController), "Enabled") when ServerOf(instance) is TimeServer server:
                    if (IsOneOf(value, out WhyNot))
                        return () => server.EndPoint.Enabled = isEnabled;
                    return null;

                default:
                    WhyNot = new StatusInfo("ReadOnly", $"'{Entry.Variable.Name}' can not be set!");
                    return null;

            }

        }


        private static Boolean IsOneOf(String Value, out StatusInfo? WhyNot)
        {

            WhyNot = String.Equals(Value, "true",  StringComparison.OrdinalIgnoreCase) ||
                     String.Equals(Value, "false", StringComparison.OrdinalIgnoreCase)
                         ? null
                         : new StatusInfo("InvalidValue", $"'{Value}' is neither true nor false!");

            return WhyNot is null;

        }

        #endregion

        #region ChangeOfTheClock(Variable, Value, out WhyNot)

        /// <summary>
        /// What it takes to give a variable of the ClockCtrlr this value, or why it can not have it.
        /// </summary>
        /// <param name="Variable">TimeSource, or TimeAdjustmentReportingThreshold.</param>
        /// <param name="Value">The value.</param>
        /// <param name="WhyNot">Why it can not have it.</param>
        public Action? ChangeOfTheClock(String           Variable,
                                        String           Value,
                                        out StatusInfo?  WhyNot)
        {

            WhyNot = null;

            switch (Variable)
            {

                case "TimeSource":

                    var sources = Value.Split(',', StringSplitOptions.TrimEntries).
                                        Select (source => Keeper.AvailableSources.FirstOrDefault(known => String.Equals(known, source, StringComparison.OrdinalIgnoreCase))).
                                        ToArray();

                    if (sources.All(source => source is not null) && sources.Distinct().Count() == sources.Length)
                        return () => Keeper.Sources = sources!;

                    WhyNot = new StatusInfo("InvalidValue", $"The time sources are {String.Join(", ", Keeper.AvailableSources)}, each of them once at most!");
                    return null;


                case "TimeAdjustmentReportingThreshold":

                    if (Value.Length == 0)
                        return () => Keeper.ReportingThreshold = null;

                    if (Int32.TryParse(Value, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) && seconds is >= 1 and <= 86400)
                        return () => Keeper.ReportingThreshold = TimeSpan.FromSeconds(seconds);

                    WhyNot = new StatusInfo("InvalidValue", "It takes 1 to 86400 seconds, or nothing at all!");
                    return null;


                default:
                    WhyNot = new StatusInfo("ReadOnly", $"'{Variable}' can not be set!");
                    return null;

            }

        }

        #endregion

        #region Components()

        /// <summary>
        /// What there is to say about the time servers; nothing where there are none.
        /// </summary>
        public IEnumerable<ComponentConfig> Components()

            => Keeper.Groups.Count == 0
                   ? []
                   : [
                         new NTPController(this),
                         .. Keeper.Groups.Select    (group => new NTPClientGroupController(this, group.Id)),
                         .. Keeper.Groups.SelectMany(group => group.Servers.Select(server => new NTPClientController(this, group.Id, server.Id)))
                     ];

        #endregion


        #region (private) GroupOf(Id) / ServerOf(Id) / Text(Value)

        private TimeServerGroup? GroupOf(String? Id)
            => Keeper.Groups.FirstOrDefault(group => String.Equals(group.Id, Id, StringComparison.OrdinalIgnoreCase));

        private TimeServer? ServerOf(String? Id)
            => Keeper.Groups.SelectMany(group => group.Servers).FirstOrDefault(server => String.Equals(server.Id, Id, StringComparison.OrdinalIgnoreCase));


        private static String Text(Boolean Value)
            => Value ? "true" : "false";

        private static String? Text(TimeSpan? Value)
            => Value.HasValue
                   ? Math.Round((Decimal) Value.Value.TotalSeconds, 6).ToString("0.######", CultureInfo.InvariantCulture)
                   : null;

        #endregion

    }

}
