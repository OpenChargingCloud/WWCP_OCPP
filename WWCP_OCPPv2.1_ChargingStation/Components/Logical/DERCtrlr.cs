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
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The nameplate of the inverter of an EVSE (2.18.1).
    /// </summary>
    /// <param name="MaxW">The active power rating at unity power factor.</param>
    /// <param name="OverExcitedW">The active power rating at the over-excited power factor.</param>
    /// <param name="OverExcitedPF">The over-excited power factor.</param>
    /// <param name="UnderExcitedW">The active power rating at the under-excited power factor.</param>
    /// <param name="UnderExcitedPF">The under-excited power factor.</param>
    /// <param name="MaxVA">The maximum apparent power rating.</param>
    /// <param name="MaxVar">The maximum injected reactive power rating.</param>
    /// <param name="MaxVarNeg">The maximum absorbed reactive power rating.</param>
    /// <param name="MaxChargeRateW">The maximum active power charge rating.</param>
    /// <param name="MaxChargeRateVA">The maximum apparent power charge rating.</param>
    /// <param name="Manufacturer">The manufacturer of the inverter.</param>
    /// <param name="Model">The model of the inverter.</param>
    /// <param name="SwVersion">The software version of the inverter.</param>
    /// <param name="HwVersion">The hardware version of the inverter.</param>
    /// <param name="ReactiveSusceptance">The reactive susceptance that remains connected in the cease to energize and trip state.</param>
    /// <param name="SerialNumber">The optional serial number of the inverter.</param>
    /// <param name="VNom">The optional nominal AC voltage rating.</param>
    /// <param name="MaxV">The optional maximum AC voltage rating.</param>
    /// <param name="MinV">The optional minimum AC voltage rating.</param>
    public sealed record DCInverter(Watt                MaxW,
                                    Watt                OverExcitedW,
                                    Decimal             OverExcitedPF,
                                    Watt                UnderExcitedW,
                                    Decimal             UnderExcitedPF,
                                    VoltAmpere          MaxVA,
                                    VoltAmpereReactive  MaxVar,
                                    VoltAmpereReactive  MaxVarNeg,
                                    Watt                MaxChargeRateW,
                                    VoltAmpere          MaxChargeRateVA,
                                    String              Manufacturer,
                                    String              Model,
                                    String              SwVersion,
                                    String              HwVersion,
                                    Siemens             ReactiveSusceptance,
                                    String?             SerialNumber   = null,
                                    Volt?               VNom           = null,
                                    Volt?               MaxV           = null,
                                    Volt?               MinV           = null);


    /// <summary>
    /// What an EVSE can do for the grid as a distributed energy resource. A charging station whose
    /// EVSEs have no such component supports no DER control at all.
    /// </summary>
    public abstract class ADERCtrlr : ComponentConfig
    {

        #region Properties

        /// <summary>
        /// The types of DER controls this EVSE supports.
        /// </summary>
        public IReadOnlyList<DERControlType>  ModesSupported    { get; }

        #endregion

        #region Constructor(s)

        protected ADERCtrlr(String                       Name,
                            EVSE_Id                      EVSEId,
                            IEnumerable<DERControlType>  ModesSupported,
                            String                       Description)

            : base(Name,
                   EVSE:         new EVSE(EVSEId),
                   Description:  I18NString.Create(Description))

        {

            this.ModesSupported = [.. ModesSupported.Distinct()];

            Add("ModesSupported",
                DataTypes.MemberList,
                String.Join(",", this.ModesSupported),
                "Support for each control mode function.",
                ValuesList: this.ModesSupported.Select(mode => mode.ToString()));

        }

        #endregion


        #region (protected) Add(Name, DataType, Value, Description, Unit = null, ValuesList = null)

        /// <summary>
        /// Add a variable that never changes.
        /// </summary>
        protected void Add(String                Name,
                           DataTypes             DataType,
                           String                Value,
                           String                Description,
                           UnitsOfMeasure?       Unit         = null,
                           IEnumerable<String>?  ValuesList   = null)

            => variableConfigs.Add(
                   new VariableConfig(

                       Name:             Name,
                       ValueGetter:      () => Value,

                       Attributes:       new VariableAttribute(
                                             Mutability:  MutabilityTypes.ReadOnly
                                         ),

                       Characteristics:  new VariableCharacteristics(
                                             DataType:    DataType,
                                             Unit:        Unit,
                                             ValuesList:  ValuesList
                                         ),

                       Description:      I18NString.Create(Description)

                   )
               );

        #endregion

    }


    /// <summary>
    /// The DER capabilities of the DC inverter of an EVSE (2.18.1).
    /// </summary>
    public sealed class DCDERCtrlr : ADERCtrlr
    {

        #region Properties

        /// <summary>
        /// The nameplate of the inverter.
        /// </summary>
        public DCInverter  Inverter    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create the DER capabilities of the DC inverter of an EVSE.
        /// </summary>
        /// <param name="EVSEId">The EVSE.</param>
        /// <param name="Inverter">The nameplate of its inverter.</param>
        /// <param name="ModesSupported">The types of DER controls it supports.</param>
        public DCDERCtrlr(EVSE_Id                      EVSEId,
                          DCInverter                   Inverter,
                          IEnumerable<DERControlType>  ModesSupported)

            : base(nameof(DCDERCtrlr),
                   EVSEId,
                   ModesSupported,
                   "The DER capabilities of the DC inverter of the EVSE.")

        {

            this.Inverter = Inverter;

            void AddNumber(String Name, Decimal? Value, UnitsOfMeasure? Unit, String Description)
            {
                if (Value.HasValue)
                    Add(Name,
                        DataTypes.Decimal,
                        Value.Value.ToString(CultureInfo.InvariantCulture),
                        Description,
                        Unit);
            }

            void AddText  (String Name, String? Value, String Description)
            {
                if (Value is not null)
                    Add(Name, DataTypes.String, Value, Description);
            }

            AddNumber("MaxW",                   Inverter.MaxW.               Value,  UnitsOfMeasure.Watts(),       "Active power rating in watts at unity power factor.");
            AddNumber("OverExcitedW",           Inverter.OverExcitedW.       Value,  UnitsOfMeasure.Watts(),       "Active power rating in watts at specified over-excited power factor.");
            AddNumber("OverExcitedPF",          Inverter.OverExcitedPF,              null,                         "Over-excited power factor.");
            AddNumber("UnderExcitedW",          Inverter.UnderExcitedW.      Value,  UnitsOfMeasure.Watts(),       "Active power rating in watts at specified under-excited power factor.");
            AddNumber("UnderExcitedPF",         Inverter.UnderExcitedPF,             null,                         "Under-excited power factor.");
            AddNumber("MaxVA",                  Inverter.MaxVA.              Value,  UnitsOfMeasure.VoltAmpere(),  "Maximum apparent power rating in voltamperes.");
            AddNumber("MaxVar",                 Inverter.MaxVar.             Value,  UnitsOfMeasure.var(),         "Maximum injected reactive power rating in vars.");
            AddNumber("MaxVarNeg",              Inverter.MaxVarNeg.          Value,  UnitsOfMeasure.var(),         "Maximum absorbed reactive power rating in vars.");
            AddNumber("MaxChargeRateW",         Inverter.MaxChargeRateW.     Value,  UnitsOfMeasure.Watts(),       "Maximum active power charge rating in watts.");
            AddNumber("MaxChargeRateVA",        Inverter.MaxChargeRateVA.    Value,  UnitsOfMeasure.VoltAmpere(),  "Maximum apparent power charge rating in voltamperes.");
            AddNumber("VNom",                   Inverter.VNom?.              Value,  UnitsOfMeasure.Voltage(),     "Nominal AC voltage rating in rms volts.");
            AddNumber("MaxV",                   Inverter.MaxV?.              Value,  UnitsOfMeasure.Voltage(),     "Maximum AC voltage rating in rms volts.");
            AddNumber("MinV",                   Inverter.MinV?.              Value,  UnitsOfMeasure.Voltage(),     "Minimum AC voltage rating in rms volts.");
            AddText  ("InverterManufacturer",   Inverter.Manufacturer,                       "Manufacturer of inverter.");
            AddText  ("InverterModel",          Inverter.Model,                              "Model of inverter.");
            AddText  ("InverterSerialNumber",   Inverter.SerialNumber,                       "Serial number of inverter.");
            AddText  ("InverterSwVersion",      Inverter.SwVersion,                          "Software version of inverter.");
            AddText  ("InverterHwVersion",      Inverter.HwVersion,                          "Hardware version of inverter.");
            AddNumber("ReactiveSusceptance",    Inverter.ReactiveSusceptance.Value,  null,                         "Reactive susceptance that remains connected to the electrical power system in the cease to energize and trip state.");

        }

        #endregion

    }


    /// <summary>
    /// The DER capabilities an EVSE can emulate by controlling the inverter of the EV (2.18.2).
    /// </summary>
    /// <param name="EVSEId">The EVSE.</param>
    /// <param name="ModesSupported">The types of DER controls it supports.</param>
    public sealed class ACDERCtrlr(EVSE_Id                      EVSEId,
                                   IEnumerable<DERControlType>  ModesSupported)

        : ADERCtrlr(nameof(ACDERCtrlr),
                    EVSEId,
                    ModesSupported,
                    "The DER capabilities that the EVSE can emulate by using ISO 15118-20 messages to control the inverter in the EV.");

}
