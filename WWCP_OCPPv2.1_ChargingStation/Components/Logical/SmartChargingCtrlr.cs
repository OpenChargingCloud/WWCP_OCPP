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

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// The smart charging of a charging station: what it can do, and what the CSMS wants of it
    /// (part 2, 2.10).
    /// </summary>
    /// <remarks>
    /// A variable nobody gives a value is not there. The number of installed charging profiles is
    /// one of the station, see <see cref="ChargingStationSmartCharging"/>.
    /// </remarks>
    public class SmartChargingCtrlr : ALogicalComponentConfig
    {

        #region (class) Features

        /// <summary>
        /// What was added to charging profiles with OCPP 2.1, and need not be supported.
        /// </summary>
        public class Features
        {

            /// <summary>
            /// Charging profiles whose limit is changed without a new profile (K28).
            /// </summary>
            public Boolean DynamicProfiles       { get; set; }

            /// <summary>
            /// Charging profiles that do not count any more when the station is offline for long (K01.FR.101).
            /// </summary>
            public Boolean MaxOfflineDuration    { get; set; }

            /// <summary>
            /// Schedules in local time (K01.FR.90).
            /// </summary>
            public Boolean UseLocalTime          { get; set; }

            /// <summary>
            /// Periods that begin a bit later than they should, and not all at once (K01.FR.92).
            /// </summary>
            public Boolean RandomizedDelay       { get; set; }

            /// <summary>
            /// Another limit for a battery that is nearly full (K01.FR.100).
            /// </summary>
            public Boolean LimitAtSoC            { get; set; }

            /// <summary>
            /// EVSEs that sleep while nothing is charged (Q10).
            /// </summary>
            public Boolean EvseSleep             { get; set; }

        }

        #endregion

        #region Properties

        /// <summary>
        /// Whether smart charging is enabled.
        /// </summary>
        public Boolean?                             Enabled                                 { get; set; }

        /// <summary>
        /// Whether smart charging is supported.
        /// </summary>
        public Boolean?                             Available                               { get; set; }

        /// <summary>
        /// If defined and true, this EVSE supports the selection of which phase to use for 1 phase AC charging.
        /// </summary>
        public Boolean?                             ACPhaseSwitchingSupported               { get; set; }

        /// <summary>
        /// The highest stack level of a charging profile. The lowest one is 0.
        /// </summary>
        [Mandatory]
        public UInt16                               ProfileStackLevel                       { get; set; }

        /// <summary>
        /// The supported quantities for use in a charging schedule.
        /// </summary>
        [Mandatory]
        public IEnumerable<ChargingRateUnits>       RateUnit                                { get; set; }

        /// <summary>
        /// The maximum number of periods of a charging schedule.
        /// </summary>
        [Mandatory]
        public UInt16                               PeriodsPerSchedule                      { get; set; }

        /// <summary>
        /// Whether the charging station responds to external control signals that influence charging.
        /// </summary>
        public Boolean?                             ExternalControlSignalsEnabled           { get; set; }

        /// <summary>
        /// Whether what an external system wants is no charging profile of its own, and only counts
        /// where a profile of the CSMS leaves the limit to it (K29.FR.03).
        /// </summary>
        public Boolean?                             ExternalConstraintsProfileDisallowed    { get; set; }

        /// <summary>
        /// Whether the CSMS is told the limit an external system has set, and not only that there is one.
        /// </summary>
        public Boolean?                             NotifyChargingLimitWithSchedules        { get; set; }

        /// <summary>
        /// If defined and true, this charging station supports switching from 3 to 1 phase during a transaction.
        /// </summary>
        public Boolean?                             Phases3to1                              { get; set; }

        /// <summary>
        /// The maximum number of charging profiles that can be installed at any time.
        /// </summary>
        [Mandatory]
        public UInt16                               Entries                                 { get; set; }

        /// <summary>
        /// The CSMS is not told of a change that is smaller than this percentage.
        /// </summary>
        [Mandatory]
        public Percentage                           LimitChangeSignificance                 { get; set; }

        /// <summary>
        /// The highest identification of a charging profile an external system has set, or null
        /// where there is no such border between them and those of the CSMS (K01.FR.80 - K01.FR.82).
        /// </summary>
        public UInt32?                              MaxExternalConstraintsId                { get; set; }

        /// <summary>
        /// Which of the charging profile purposes PriorityCharging and LocalGeneration are supported.
        /// </summary>
        public IEnumerable<ChargingProfilePurpose>  SupportedAdditionalPurposes             { get; set; }

        /// <summary>
        /// What was added to charging profiles with OCPP 2.1 and is supported here.
        /// </summary>
        public Features                             SupportsFeature                         { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new smart charging controller.
        /// </summary>
        /// <param name="RateUnit">The supported quantities for use in a charging schedule.</param>
        /// <param name="PeriodsPerSchedule">The maximum number of periods of a charging schedule.</param>
        /// <param name="ProfileStackLevel">The highest stack level of a charging profile.</param>
        /// <param name="Entries">The maximum number of charging profiles that can be installed at any time.</param>
        /// <param name="LimitChangeSignificance">The CSMS is not told of a change that is smaller than this percentage.</param>
        ///
        /// <param name="Enabled">Whether smart charging is enabled.</param>
        /// <param name="Available">Whether smart charging is supported.</param>
        /// <param name="ACPhaseSwitchingSupported">Whether the phase to use for 1 phase AC charging can be selected.</param>
        /// <param name="ExternalControlSignalsEnabled">Whether the charging station responds to external control signals that influence charging.</param>
        /// <param name="NotifyChargingLimitWithSchedules">Whether the CSMS is told the limit an external system has set, and not only that there is one.</param>
        /// <param name="Phases3to1">Whether this charging station supports switching from 3 to 1 phase during a transaction.</param>
        ///
        /// <param name="Instance">The optional case insensitive name of the instance in case the component exists as multiple instances.</param>
        /// <param name="CustomData">An optional custom data object to allow to store any kind of customer specific data.</param>
        ///
        /// <param name="ExternalConstraintsProfileDisallowed">Whether what an external system wants only counts where a profile of the CSMS leaves the limit to it.</param>
        /// <param name="MaxExternalConstraintsId">The highest identification of a charging profile an external system has set.</param>
        /// <param name="SupportedAdditionalPurposes">Which of the charging profile purposes PriorityCharging and LocalGeneration are supported.</param>
        /// <param name="SupportsFeature">What was added to charging profiles with OCPP 2.1 and is supported here.</param>
        /// <param name="Installed">How many charging profiles are installed now.</param>
        public SmartChargingCtrlr(IEnumerable<ChargingRateUnits>        RateUnit,
                                  UInt16                                PeriodsPerSchedule,
                                  UInt16                                ProfileStackLevel,
                                  UInt16                                Entries,
                                  Percentage                            LimitChangeSignificance,

                                  Boolean?                              Enabled                                = null,
                                  Boolean?                              Available                              = null,
                                  Boolean?                              ACPhaseSwitchingSupported              = null,
                                  Boolean?                              ExternalControlSignalsEnabled          = null,
                                  Boolean?                              NotifyChargingLimitWithSchedules       = null,
                                  Boolean?                              Phases3to1                             = null,

                                  String?                               Instance                               = null,
                                  CustomData?                           CustomData                             = null,

                                  Boolean?                              ExternalConstraintsProfileDisallowed   = null,
                                  UInt32?                               MaxExternalConstraintsId               = null,
                                  IEnumerable<ChargingProfilePurpose>?  SupportedAdditionalPurposes            = null,
                                  Features?                             SupportsFeature                        = null,
                                  Func<Int32>?                          Installed                              = null)

            : base(nameof(SmartChargingCtrlr),
                   Instance,
                   I18NString.Create("Logical Component responsible for configuration relating to smart charging."),
                   CustomData)

        {

            this.Enabled                               = Enabled;
            this.Available                             = Available;
            this.ACPhaseSwitchingSupported             = ACPhaseSwitchingSupported;
            this.ProfileStackLevel                     = ProfileStackLevel;
            this.RateUnit                              = RateUnit;
            this.PeriodsPerSchedule                    = PeriodsPerSchedule;
            this.ExternalControlSignalsEnabled         = ExternalControlSignalsEnabled;
            this.ExternalConstraintsProfileDisallowed  = ExternalConstraintsProfileDisallowed;
            this.NotifyChargingLimitWithSchedules      = NotifyChargingLimitWithSchedules;
            this.Phases3to1                            = Phases3to1;
            this.Entries                               = Entries;
            this.LimitChangeSignificance               = LimitChangeSignificance;
            this.MaxExternalConstraintsId              = MaxExternalConstraintsId;
            this.SupportedAdditionalPurposes           = SupportedAdditionalPurposes ?? [];
            this.SupportsFeature                       = SupportsFeature             ?? new Features();

            #region What it can do

            Add("Available",
                () => this.Available,
                "Whether Smart Charging is supported.");

            Add("ACPhaseSwitchingSupported",
                () => this.ACPhaseSwitchingSupported,
                "If defined and true, this EVSE supports the selection of which phase to use for 1 phase AC charging.");

            Add("Phases3to1",
                () => this.Phases3to1,
                "If defined and true, this charging station supports switching from 3 to 1 phase during a transaction.");

            Add("ProfileStackLevel",
                DataTypes.Integer,
                () => this.ProfileStackLevel.ToString(CultureInfo.InvariantCulture),
                "Maximum acceptable value for stackLevel in a ChargingProfile. The lowest stackLevel is 0.");

            Add("RateUnit",
                DataTypes.MemberList,
                () => String.Join(",", this.RateUnit.Select(unit => unit.AsText())),
                "A list of supported quantities for use in a ChargingSchedule.",
                ValuesList: [ "A", "W" ]);

            Add("PeriodsPerSchedule",
                DataTypes.Integer,
                () => this.PeriodsPerSchedule.ToString(CultureInfo.InvariantCulture),
                "Maximum number of periods that may be defined per ChargingSchedule.");

            Add("Entries",
                DataTypes.Integer,
                () => (Installed?.Invoke() ?? 0).ToString(CultureInfo.InvariantCulture),
                "Amount of Charging profiles currently installed on the Charging Station.",
                Instance: "ChargingProfiles",
                MaxLimit: this.Entries);

            Add("SupportedAdditionalPurposes",
                DataTypes.MemberList,
                () => String.Join(",", this.SupportedAdditionalPurposes),
                "The additional ChargingProfilePurposes of OCPP 2.1 that are supported by the Charging Station.",
                ValuesList: [ ChargingProfilePurpose.PriorityCharging.ToString(), ChargingProfilePurpose.LocalGeneration.ToString() ]);

            foreach (var (name, isSupported) in new (String, Func<Boolean>)[] {
                                                    ("DynamicProfiles",     () => this.SupportsFeature.DynamicProfiles),
                                                    ("MaxOfflineDuration",  () => this.SupportsFeature.MaxOfflineDuration),
                                                    ("UseLocalTime",        () => this.SupportsFeature.UseLocalTime),
                                                    ("RandomizedDelay",     () => this.SupportsFeature.RandomizedDelay),
                                                    ("LimitAtSoC",          () => this.SupportsFeature.LimitAtSoC),
                                                    ("EvseSleep",           () => this.SupportsFeature.EvseSleep)
                                                })
            {
                Add("SupportsFeature",
                    DataTypes.Boolean,
                    () => isSupported() ? "true" : "false",
                    $"Whether the Charging Station supports the feature {name} of charging profiles.",
                    Instance: name);
            }

            #endregion

            #region What the CSMS wants

            Add("Enabled",
                () => this.Enabled,
                "Whether Smart Charging is enabled.",
                value => this.Enabled = value);

            Add("ExternalControlSignalsEnabled",
                () => this.ExternalControlSignalsEnabled,
                "Indicates whether a Charging Station is able to respond to external control signals that influence charging.",
                value => this.ExternalControlSignalsEnabled = value);

            Add("ExternalConstraintsProfileDisallowed",
                () => this.ExternalConstraintsProfileDisallowed,
                "Whether an external system may not submit limits to be represented as a ChargingStationExternalConstraints charging profile.",
                value => this.ExternalConstraintsProfileDisallowed = value);

            Add("NotifyChargingLimitWithSchedules",
                () => this.NotifyChargingLimitWithSchedules,
                "Indicates if the Charging Station should include the externally set charging limit/schedule in the message when it sends a NotifyChargingLimitRequest message.",
                value => this.NotifyChargingLimitWithSchedules = value);

            Add("LimitChangeSignificance",
                DataTypes.Decimal,
                () => this.LimitChangeSignificance.Value.ToString(CultureInfo.InvariantCulture),
                "If at the Charging Station side a change in the limit in a ChargingProfile is lower than this percentage, the Charging Station MAY skip sending a NotifyChargingLimitRequest or a TransactionEventRequest message to the CSMS.",
                Setter:  (newValue, oldValue) => {

                             if (!Decimal.TryParse(newValue, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var percentage) || percentage > 100)
                                 return ValueSetterResponse.Rejected(null, "InvalidValue", $"'{newValue}' is no percentage!");

                             this.LimitChangeSignificance = Percentage.Parse(percentage);

                             return ValueSetterResponse.Accepted(percentage.ToString(CultureInfo.InvariantCulture));

                         });

            Add("MaxExternalConstraintsId",
                DataTypes.Integer,
                () => this.MaxExternalConstraintsId?.ToString(CultureInfo.InvariantCulture) ?? "",
                "The highest value that a charging profile id of a ChargingStationExternalConstraints profile in the Charging Station can have.",
                Setter:  (newValue, oldValue) => VariableSetters.SetInteger(newValue, 0, Int32.MaxValue, value => this.MaxExternalConstraintsId = (UInt32) value));

            #endregion

        }

        #endregion


        #region (private) Add(...)

        private void Add(String            Name,
                         Func<Boolean?>    Value,
                         String            Description,
                         Action<Boolean>?  Set   = null)
        {

            // Without a value the variable is not there.
            if (Value() is null && Set is null)
                return;

            Add(Name,
                DataTypes.Boolean,
                () => Value() == true ? "true" : "false",
                Description,
                Setter:  Set is null
                             ? null
                             : (newValue, oldValue) => VariableSetters.SetBoolean(newValue, Set));

        }


        private void Add(String                                        Name,
                         DataTypes                                     DataType,
                         Func<String?>                                 Value,
                         String                                        Description,
                         String?                                       Instance     = null,
                         IEnumerable<String>?                          ValuesList   = null,
                         Decimal?                                      MaxLimit     = null,
                         Func<String?, String?, ValueSetterResponse>?  Setter       = null)

            => variableConfigs.Add(
                   new VariableConfig(

                       Name:             Name,
                       ValueGetter:      Value,
                       ValueSetter:      Setter,
                       Instance:         Instance,

                       Attributes:       new VariableAttribute(
                                             Mutability:   Setter is null
                                                               ? MutabilityTypes.ReadOnly
                                                               : MutabilityTypes.ReadWrite
                                         ),

                       Characteristics:  new VariableCharacteristics(
                                             DataType:     DataType,
                                             MaxLimit:     MaxLimit,
                                             ValuesList:   ValuesList
                                         ),

                       Description:      I18NString.Create(Description)

                   )
               );

        #endregion

    }

}
