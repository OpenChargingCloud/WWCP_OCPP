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

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The clock of a charging station that has just that: a clock. Whoever knows more about its
    /// time, a node with time servers for example, adds a component of the same name, and this one
    /// gives way to it.
    /// </summary>
    public class ClockCtrlr : ALogicalComponentConfig
    {

        #region Properties

        /// <summary>
        /// The time zone the station is in. It is universal time where nobody has said so.
        /// </summary>
        public   TimeZoneInfo  TimeZone           { get; private set; }

        /// <summary>
        /// Who is to know of another time zone.
        /// </summary>
        internal Action?       TimeZoneChanged    { get; set; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new clock controller.
        /// </summary>
        /// <param name="Now">The time.</param>
        /// <param name="Source">Who keeps the time, or null for nobody.</param>
        /// <param name="TimeZone">The time zone the station is in: universal time, if nobody says so.</param>
        public ClockCtrlr(Func<DateTimeOffset>  Now,
                          TimeKeeperSource?     Source     = null,
                          TimeZoneInfo?         TimeZone   = null)

            : base(nameof(ClockCtrlr),
                   null,
                   I18NString.Create("Provides a means to configure management of time tracking by the charging station."),
                   null)

        {

            this.TimeZone = TimeZone ?? TimeZoneInfo.Utc;

            #region DateTime

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "DateTime",
                    ValueGetter:      () => Now().ToISO8601(),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.DateTime
                                      ),

                    Description:      I18NString.Create("Contains the current date and time.")

                )
            );

            #endregion

            #region TimeSource

            // There is a choice of one, where nobody keeps the time.
            variableConfigs.Add(
                new VariableConfig(

                    Name:             "TimeSource",
                    ValueGetter:      () => Source is IClockControllerSource source ? source.Value("TimeSource") : "RealTimeClock",

                    ValueSetter:      (newValue, oldValue) => Source is TimeKeeperSource source
                                                                  ? Set(source, "TimeSource", newValue)
                                                                  : newValue == "RealTimeClock"
                                                                        ? ValueSetterResponse.Accepted(newValue)
                                                                        : ValueSetterResponse.Rejected(null, "InvalidValue", $"'{newValue}' is none of the time sources of this charging station!"),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadWrite
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.SequenceList,
                                          ValuesList:  Source?.Keeper.AvailableSources ?? [ "RealTimeClock" ]
                                      ),

                    Description:      I18NString.Create("Via this variable, the charging station provides the CSMS with the option to configure a clock source, if more than one is implemented.")

                )
            );

            #endregion

            #region TimeAdjustmentReportingThreshold

            if (Source is not null)
                variableConfigs.Add(
                    new VariableConfig(

                        Name:             "TimeAdjustmentReportingThreshold",
                        ValueGetter:      () => ((IClockControllerSource) Source).Value("TimeAdjustmentReportingThreshold"),
                        ValueSetter:      (newValue, oldValue) => Set(Source, "TimeAdjustmentReportingThreshold", newValue),

                        Attributes:       new VariableAttribute(
                                              Mutability:  MutabilityTypes.ReadWrite
                                          ),

                        Characteristics:  new VariableCharacteristics(
                                              DataType:    DataTypes.Integer,
                                              Unit:        UnitsOfMeasure.TimeSpan(),
                                              MinLimit:    1,
                                              MaxLimit:    86400
                                          ),

                        Description:      I18NString.Create("When the clock time is adjusted forwards or backwards for more than this number of seconds, a security event 'SettingSystemTime' is sent.")

                    )
                );

            #endregion

            #region TimeZone

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "TimeZone",
                    ValueGetter:      () => this.TimeZone.Id,
                    ValueSetter:      (newValue, oldValue) => {

                                          if (!TryFindTimeZone(newValue, out var timeZone))
                                              return ValueSetterResponse.Rejected(null, "InvalidValue", $"'{newValue}' is no time zone this charging station knows!");

                                          this.TimeZone = timeZone;
                                          TimeZoneChanged?.Invoke();

                                          return ValueSetterResponse.Accepted(newValue);

                                      },

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadWrite
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.String
                                      ),

                    Description:      I18NString.Create("Configured current local time zone in the format: 'Europe/Oslo', 'Asia/Singapore' etc. For display purposes, and for charging schedules in local time.")

                )
            );

            #endregion

        }

        #endregion


        #region (private static) Set(Source, Variable, Value)

        private static ValueSetterResponse Set(TimeKeeperSource  Source,
                                               String            Variable,
                                               String?           Value)
        {

            if (Source.ChangeOfTheClock(Variable, Value ?? "", out var whyNot) is not Action change)
                return ValueSetterResponse.Rejected(null, whyNot?.ReasonCode ?? "InvalidValue", whyNot?.AdditionalInfo);

            change();

            return ValueSetterResponse.Accepted(Value);

        }

        #endregion

        #region (private static) TryFindTimeZone(Text, out TimeZone)

        /// <summary>
        /// The time zone with the given name, or one that is always the same time ahead of the
        /// universal time or behind it, as 'UTC+2:00'.
        /// </summary>
        private static Boolean TryFindTimeZone(String?                                Text,
                                               [NotNullWhen(true)] out TimeZoneInfo?  TimeZone)
        {

            TimeZone = null;

            if (Text is null)
                return false;

            if (TimeZoneInfo.TryFindSystemTimeZoneById(Text, out TimeZone))
                return true;

            var offset = Regex.Match(Text, "^UTC([+-])([0-9]{1,2}):([0-5][0-9])$");

            if (!offset.Success)
                return false;

            var ahead  = new TimeSpan(
                             Int32.Parse(offset.Groups[2].Value, CultureInfo.InvariantCulture),
                             Int32.Parse(offset.Groups[3].Value, CultureInfo.InvariantCulture),
                             0
                         );

            // There is no place on earth with more.
            if (ahead > TimeSpan.FromHours(14))
                return false;

            TimeZone = TimeZoneInfo.CreateCustomTimeZone(
                           Text,
                           offset.Groups[1].Value == "-"
                               ? -ahead
                               :  ahead,
                           Text,
                           Text
                       );

            return true;

        }

        #endregion

    }

}
