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

using org.GraphDefined.Vanaheimr.Illias;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// How batteries are swapped (2.19).
    /// </summary>
    public sealed class BatterySwapCtrlr : ALogicalComponentConfig
    {

        #region Properties

        /// <summary>
        /// The state of charge in percent a battery needs before somebody may have it.
        /// </summary>
        public Byte      TargetSoC      { get; private set; }

        /// <summary>
        /// The state of charge in percent up to which a battery is charged. It is never below <see cref="TargetSoC"/>.
        /// </summary>
        public Byte      MaxSoC         { get; private set; }

        /// <summary>
        /// The token of the transactions that charge the batteries, or null for none.
        /// </summary>
        public String?   IdToken        { get; private set; }

        /// <summary>
        /// The time for inserting the old batteries, once somebody is authorized.
        /// </summary>
        public TimeSpan  InTimeout      { get; private set; }

        /// <summary>
        /// The time for taking the new batteries.
        /// </summary>
        public TimeSpan  OutTimeout     { get; private set; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Say how batteries are swapped.
        /// </summary>
        /// <param name="TargetSoC">The state of charge in percent a battery needs before somebody may have it.</param>
        /// <param name="MaxSoC">The state of charge in percent up to which a battery is charged.</param>
        /// <param name="InTimeout">The time for inserting the old batteries.</param>
        /// <param name="OutTimeout">The time for taking the new batteries.</param>
        /// <param name="IdToken">The token of the transactions that charge the batteries, or null for none.</param>
        /// <param name="HasChanged">Called whenever the CSMS has changed one of the states of charge.</param>
        public BatterySwapCtrlr(Byte      TargetSoC,
                                Byte      MaxSoC,
                                TimeSpan  InTimeout,
                                TimeSpan  OutTimeout,
                                String?   IdToken      = null,
                                Action?   HasChanged   = null)

            : base(nameof(BatterySwapCtrlr),
                   null,
                   I18NString.Create("Logical Component responsible for configuration relating to swapping batteries."),
                   null)

        {

            if (MaxSoC > 100)
                throw new ArgumentException("A battery cannot be more than full!",                         nameof(MaxSoC));

            // S04.FR.10
            if (TargetSoC > MaxSoC)
                throw new ArgumentException("The target must not be above the maximum state of charge!",   nameof(TargetSoC));

            this.TargetSoC   = TargetSoC;
            this.MaxSoC      = MaxSoC;
            this.InTimeout   = InTimeout;
            this.OutTimeout  = OutTimeout;
            this.IdToken     = IdToken;

            void Add(String                                    Name,
                     String?                                   Instance,
                     DataTypes                                 DataType,
                     Func<String?>                             Get,
                     Func<String?, String?, ValueSetterResponse>?  Set,
                     String                                    Description,
                     UnitsOfMeasure?                           Unit         = null,
                     IEnumerable<String>?                      ValuesList   = null)

                => variableConfigs.Add(
                       new VariableConfig(

                           Name:             Name,
                           Instance:         Instance,
                           ValueGetter:      Get,
                           ValueSetter:      Set is null
                                                 ? null
                                                 : (newValue, oldValue) => Set(newValue, oldValue),

                           Attributes:       new VariableAttribute(
                                                 Mutability:  Set is null
                                                                  ? MutabilityTypes.ReadOnly
                                                                  : MutabilityTypes.ReadWrite
                                             ),

                           Characteristics:  new VariableCharacteristics(
                                                 DataType:    DataType,
                                                 Unit:        Unit,
                                                 ValuesList:  ValuesList
                                             ),

                           Description:      I18NString.Create(Description)

                       )
                   );


            Add("Available",  null,   DataTypes.Boolean,
                () => "true",
                null,
                "Whether batteries can be swapped.");

            Add("TargetSoc",  null,   DataTypes.Integer,
                () => this.TargetSoC.ToString(),
                (newValue, _) => VariableSetters.SetInteger(newValue, 0, this.MaxSoC,    value => { this.TargetSoC = (Byte) value; HasChanged?.Invoke(); }),
                "The state of charge that a battery must have in order to be eligible for swapping.",
                UnitsOfMeasure.Percent());

            Add("MaxSoc",     null,   DataTypes.Integer,
                () => this.MaxSoC.ToString(),
                (newValue, _) => VariableSetters.SetInteger(newValue, this.TargetSoC, 100, value => { this.MaxSoC  = (Byte) value; HasChanged?.Invoke(); }),
                "The maximum state of charge that a battery will be charged to.",
                UnitsOfMeasure.Percent());

            Add("IdToken",    null,   DataTypes.String,
                () => this.IdToken ?? "",
                (newValue, _) => {

                    if (newValue?.Length > 255)
                        return ValueSetterResponse.Rejected(null, "TooLong", "An idToken has at most 255 characters!");

                    this.IdToken = newValue.IsNullOrEmpty() ? null : newValue;
                    return ValueSetterResponse.Accepted(newValue ?? "");

                },
                "The idToken that is used for charging transactions of swap batteries.");

            Add("Timeout",    "In",   DataTypes.Integer,
                () => ((Int64) this.InTimeout. TotalSeconds).ToString(),
                (newValue, _) => VariableSetters.SetSeconds(newValue, 1, value => this.InTimeout  = value),
                "Timeout in seconds in which a set of batteries must be inserted after successful authorization.",
                UnitsOfMeasure.TimeSpan());

            Add("Timeout",    "Out",  DataTypes.Integer,
                () => ((Int64) this.OutTimeout.TotalSeconds).ToString(),
                (newValue, _) => VariableSetters.SetSeconds(newValue, 1, value => this.OutTimeout = value),
                "Timeout in seconds in which the set of batteries that is offered by the charging station must be removed.",
                UnitsOfMeasure.TimeSpan());

            Add("SwapOrder",  null,   DataTypes.OptionList,
                () => "In-Out",
                null,
                "The order in which swapping needs to be done.",
                ValuesList: [ "In-Out", "Out-In" ]);

        }

        #endregion

    }


    /// <summary>
    /// The battery in a slot of a battery swap station (2.19.7 - 2.19.9).
    /// </summary>
    public sealed class BatteryCartridge : ComponentConfig
    {

        /// <summary>
        /// Describe the battery in a slot.
        /// </summary>
        /// <param name="EVSEId">The slot.</param>
        /// <param name="Battery">The battery that is there now, or null.</param>
        public BatteryCartridge(EVSE_Id         EVSEId,
                                Func<Battery?>  Battery)

            : base(nameof(BatteryCartridge),
                   EVSE:         new EVSE(EVSEId),
                   Description:  I18NString.Create("The battery that is inserted at the EVSE."))

        {

            void Add(String Name, DataTypes DataType, Func<String?> Get, String Description, UnitsOfMeasure? Unit = null)

                => variableConfigs.Add(
                       new VariableConfig(
                           Name:             Name,
                           ValueGetter:      Get,
                           Attributes:       new VariableAttribute      (Mutability:  MutabilityTypes.ReadOnly),
                           Characteristics:  new VariableCharacteristics(DataType:    DataType,
                                                                         Unit:        Unit),
                           Description:      I18NString.Create(Description)
                       )
                   );

            Add("Available",  DataTypes.Boolean,  () => Battery() is null ? "false" : "true",  "Whether a battery cartridge is present in the battery slot.");
            Add("SoC",        DataTypes.Integer,  () => Battery()?.SoC.ToString(),             "The current state of charge as a percentage from 0..100.", UnitsOfMeasure.Percent());
            Add("SoH",        DataTypes.Integer,  () => Battery()?.SoH.ToString(),             "The current state of health as a value from 0..100.");

        }

    }

}
