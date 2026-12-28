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

        #region Constructor(s)

        /// <summary>
        /// Create a new clock controller.
        /// </summary>
        /// <param name="Now">The time.</param>
        public ClockCtrlr(Func<DateTimeOffset> Now)

            : base(nameof(ClockCtrlr),
                   null,
                   I18NString.Create("Provides a means to configure management of time tracking by the charging station."),
                   null)

        {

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

            // There is a choice of one.
            variableConfigs.Add(
                new VariableConfig(

                    Name:             "TimeSource",
                    ValueGetter:      () => "RealTimeClock",

                    ValueSetter:      (newValue, oldValue) => newValue == "RealTimeClock"
                                                                  ? ValueSetterResponse.Accepted(newValue)
                                                                  : ValueSetterResponse.Rejected(null, "InvalidValue", $"'{newValue}' is none of the time sources of this charging station!"),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadWrite
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.SequenceList,
                                          ValuesList:  [ "RealTimeClock" ]
                                      ),

                    Description:      I18NString.Create("Via this variable, the charging station provides the CSMS with the option to configure a clock source, if more than one is implemented.")

                )
            );

            #endregion

        }

        #endregion

    }

}
