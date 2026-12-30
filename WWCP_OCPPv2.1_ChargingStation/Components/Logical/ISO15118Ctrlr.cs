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

using cloud.charging.open.protocols.WWCP;

using static cloud.charging.open.protocols.OCPPv2_1.VariableSetters;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// Communicates with an EV to exchange information and control charging using the ISO 15118 protocol.
    /// </summary>
    /// <remarks>
    /// It has the variables it was given a value for, and no others: whoever does not know what a
    /// variable means does not offer it.
    /// </remarks>
    public class ISO15118Ctrlr : ALogicalComponentConfig
    {

        #region Properties

        /// <summary>
        /// ISO 15118 controller enabled.
        /// </summary>
        public Boolean?             Enabled                                  { get; set; }

        /// <summary>
        /// Connected.
        /// </summary>
        public Boolean?             Active                                   { get; set; }

        /// <summary>
        /// ISO 15118 communication session aborted.
        /// </summary>
        public Boolean?             Tripped                                  { get; set; }

        /// <summary>
        /// ISO 15118 communication session ended.
        /// </summary>
        public Boolean?             Complete                                 { get; set; }

        /// <summary>
        /// ISO 15118 controller fault.
        /// </summary>
        public Boolean?             Problem                                  { get; set; }

        /// <summary>
        /// Start self-test by setting to true.
        /// </summary>
        public Boolean?             SelftestActiveSet                        { get; set; }

        /// <summary>
        /// Self-test running when reported as true.
        /// </summary>
        public Boolean?             SelftestActive                           { get; set; }

        /// <summary>
        /// Supports validation of a contract certificate when offline.
        /// </summary>
        public Boolean?             ContractValidationOffline                { get; set; }

        /// <summary>
        /// Contract certificates can be validated by the CSMS.
        /// </summary>
        public Boolean?             CentralContractValidationAllowed         { get; set; }

        /// <summary>
        /// The name of the EVSE in the string format as required by ISO 15118 and IEC 63119-2.
        /// </summary>
        public String?              EvseId                                   { get; set; }

        /// <summary>
        /// If this variable is true, then ISO 15118 plug and charge is enabled.
        /// If this variable is false, then the Charging Station won’t initiate ISO 15118 CSRs.
        /// </summary>
        public Boolean?             PnCEnabled                               { get; set; }

        /// <summary>
        /// Whether the station asks for its own certificates for ISO 15118 by itself.
        /// </summary>
        public Boolean?             V2GCertificateInstallationEnabled        { get; set; }

        /// <summary>
        /// Whether an EV can ask for a contract certificate here.
        /// </summary>
        public Boolean?             ContractCertificateInstallationEnabled   { get; set; }

        /// <summary>
        /// The identification of the SECC: the common name of its certificates.
        /// </summary>
        public String?              SeccId                                   { get; set; }

        /// <summary>
        /// The versions of ISO 15118 the station speaks, the one it likes best first:
        /// "&lt;uri&gt;,&lt;major&gt;,&lt;minor&gt;".
        /// </summary>
        public IEnumerable<String>  ProtocolSupported                        { get; set; }

        /// <summary>
        /// A string with the following comma-separated items: “<uri>,<major>,<minor>”.
        /// This is the protocol uri and version information that was agreed upon between EV and EVSE in the supportedAppProtocolReq handshake from ISO 15118.
        /// Example: "urn:iso:15118:2:2013:MsgDef,2,0"
        /// </summary>
        public String?              ProtocolAgreed                           { get; set; }

        /// <summary>
        /// A string with the following comma-separated items: “<uri>,<major>,<minor>”.
        /// This is information from the supportedAppProtocolReq message from ISO 15118.
        /// Example: "urn:iso:15118:2:2013:MsgDef,2,0"
        /// </summary>
        public String?              ProtocolSupportedByEV                    { get; set; }

        /// <summary>
        /// If this variable is true, then Charging Station shall request a metering receipt from EV before sending a fiscal meter value to CSMS.
        /// </summary>
        public Boolean?             RequestMeteringReceipt                   { get; set; }

        /// <summary>
        /// MaxEntriesSAScheduleType (15118-2) or MaximumSupportingPoints (15118-20) Number of allowed schedule periods.
        /// </summary>
        public UInt32?              MaxScheduleEntries                       { get; set; }

        /// <summary>
        /// RequestedEnergyTransferMode "AC_single_phase_core", "AC_three_phase_core", "DC_core, "DC_extended", "DC_combo_core", "DC_unique".
        /// </summary>
        public EnergyTransferMode?  RequestedEnergyTransferMode              { get; set; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new ISO 15118 controller. See the properties for what the parameters mean.
        /// </summary>
        /// <param name="Instance">The optional case insensitive name of the instance in case the component exists as multiple instances.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        public ISO15118Ctrlr(Boolean?              Enabled                                  = null,
                             Boolean?              Active                                   = null,
                             Boolean?              Tripped                                  = null,
                             Boolean?              Complete                                 = null,
                             Boolean?              Problem                                  = null,
                             Boolean?              SelftestActiveSet                        = null,
                             Boolean?              SelftestActive                           = null,
                             Boolean?              ContractValidationOffline                = null,
                             Boolean?              CentralContractValidationAllowed         = null,
                             String?               EvseId                                   = null,
                             Boolean?              PnCEnabled                               = null,
                             String?               ProtocolAgreed                           = null,
                             String?               ProtocolSupportedByEV                    = null,
                             Boolean?              RequestMeteringReceipt                   = null,

                             UInt32?               MaxScheduleEntries                       = null,
                             EnergyTransferMode?   RequestedEnergyTransferMode              = null,

                             Boolean?              V2GCertificateInstallationEnabled        = null,
                             Boolean?              ContractCertificateInstallationEnabled   = null,
                             String?               SeccId                                   = null,
                             IEnumerable<String>?  ProtocolSupported                        = null,

                             String?               Instance                                 = null,
                             CustomData?           CustomData                               = null)

            : base(nameof(ISO15118Ctrlr),
                   Instance,
                   I18NString.Create("Communicates with an EV to exchange information and control charging using the ISO 15118 protocol."),
                   CustomData)

        {

            this.Enabled                                 = Enabled;
            this.Active                                  = Active;
            this.Tripped                                 = Tripped;
            this.Complete                                = Complete;
            this.Problem                                 = Problem;
            this.SelftestActiveSet                       = SelftestActiveSet;
            this.SelftestActive                          = SelftestActive;
            this.ContractValidationOffline               = ContractValidationOffline;
            this.CentralContractValidationAllowed        = CentralContractValidationAllowed;
            this.EvseId                                  = EvseId;
            this.PnCEnabled                              = PnCEnabled;
            this.ProtocolAgreed                          = ProtocolAgreed;
            this.ProtocolSupportedByEV                   = ProtocolSupportedByEV;
            this.RequestMeteringReceipt                  = RequestMeteringReceipt;
            this.MaxScheduleEntries                      = MaxScheduleEntries;
            this.RequestedEnergyTransferMode             = RequestedEnergyTransferMode;       //ToDo: How does this list fit to ISO 15118?
            this.V2GCertificateInstallationEnabled       = V2GCertificateInstallationEnabled;
            this.ContractCertificateInstallationEnabled  = ContractCertificateInstallationEnabled;
            this.SeccId                                  = SeccId;
            this.ProtocolSupported                       = ProtocolSupported?.ToArray() ?? [];


            if (Enabled.HasValue)
                Add("Enabled", DataTypes.Boolean, () => Text(this.Enabled), "ISO 15118 controller enabled.",
                    newValue => SetBoolean(newValue, value => this.Enabled = value));

            if (Active.HasValue)
                Add("Active", DataTypes.Boolean, () => Text(this.Active), "Connected.");

            if (Tripped.HasValue)
                Add("Tripped", DataTypes.Boolean, () => Text(this.Tripped), "ISO 15118 communication session aborted.");

            if (Complete.HasValue)
                Add("Complete", DataTypes.Boolean, () => Text(this.Complete), "ISO 15118 communication session ended.");

            if (Problem.HasValue)
                Add("Problem", DataTypes.Boolean, () => Text(this.Problem), "ISO 15118 controller fault.");

            if (SelftestActiveSet.HasValue)
                Add("SelftestActiveSet", DataTypes.Boolean, () => Text(this.SelftestActiveSet), "Start self-test by setting to true.",
                    newValue => SetBoolean(newValue, value => this.SelftestActiveSet = value));

            if (SelftestActive.HasValue)
                Add("SelftestActive", DataTypes.Boolean, () => Text(this.SelftestActive), "Self-test running when reported as true.");

            if (ContractValidationOffline.HasValue)
                Add("ContractValidationOffline", DataTypes.Boolean, () => Text(this.ContractValidationOffline), "Supports validation of a contract certificate when offline.",
                    newValue => SetBoolean(newValue, value => this.ContractValidationOffline = value));

            if (CentralContractValidationAllowed.HasValue)
                Add("CentralContractValidationAllowed", DataTypes.Boolean, () => Text(this.CentralContractValidationAllowed), "Contract certificates can be validated by the CSMS.",
                    newValue => SetBoolean(newValue, value => this.CentralContractValidationAllowed = value));

            if (PnCEnabled.HasValue)
                Add("PnCEnabled", DataTypes.Boolean, () => Text(this.PnCEnabled), "Whether ISO 15118 plug and charge is enabled.",
                    newValue => SetBoolean(newValue, value => this.PnCEnabled = value));

            if (V2GCertificateInstallationEnabled.HasValue)
                Add("V2GCertificateInstallationEnabled", DataTypes.Boolean, () => Text(this.V2GCertificateInstallationEnabled), "Whether the station asks for its own certificates for ISO 15118.",
                    newValue => SetBoolean(newValue, value => this.V2GCertificateInstallationEnabled = value));

            if (ContractCertificateInstallationEnabled.HasValue)
                Add("ContractCertificateInstallationEnabled", DataTypes.Boolean, () => Text(this.ContractCertificateInstallationEnabled), "Whether an EV can ask for a contract certificate here.",
                    newValue => SetBoolean(newValue, value => this.ContractCertificateInstallationEnabled = value));

            if (RequestMeteringReceipt.HasValue)
                Add("RequestMeteringReceipt", DataTypes.Boolean, () => Text(this.RequestMeteringReceipt), "Whether the EV shall sign a metering receipt.",
                    newValue => SetBoolean(newValue, value => this.RequestMeteringReceipt = value));

            if (EvseId is not null)
                Add("EvseId", DataTypes.String, () => this.EvseId, "The name of the EVSE in the string format as required by ISO 15118 and IEC 63119-2.");

            if (SeccId is not null)
                Add("SeccId", DataTypes.String, () => this.SeccId, "The identification of the SECC, which is the common name of its certificates.");

            if (ProtocolAgreed is not null)
                Add("ProtocolAgreed", DataTypes.String, () => this.ProtocolAgreed, "The version of ISO 15118 the EV and the station have agreed upon.");

            if (ProtocolSupportedByEV is not null)
                Add("ProtocolSupportedByEV", DataTypes.String, () => this.ProtocolSupportedByEV, "A version of ISO 15118 the EV speaks.");

            if (MaxScheduleEntries.HasValue)
                Add("MaxScheduleEntries", DataTypes.Integer, () => this.MaxScheduleEntries?.ToString(), "The number of periods a charging schedule can have for the EV.");

            if (RequestedEnergyTransferMode.HasValue)
                Add("RequestedEnergyTransferMode", DataTypes.String, () => this.RequestedEnergyTransferMode?.ToString(), "The way of energy transfer the EV has asked for.");

            foreach (var (protocol, index) in this.ProtocolSupported.Select((protocol, index) => (protocol, index)))
                Add("ProtocolSupported", DataTypes.String, () => protocol, "A version of ISO 15118 the station speaks.", Instance: (index + 1).ToString());

        }

        #endregion


        #region (private) Add(Name, DataType, Getter, Description, Setter = null, Instance = null) / Text(Value)

        private void Add(String                              Name,
                         DataTypes                           DataType,
                         Func<String?>                       Getter,
                         String                              Description,
                         Func<String?, ValueSetterResponse>?  Setter     = null,
                         String?                             Instance   = null)

            => variableConfigs.Add(
                   new VariableConfig(
                       Name:             Name,
                       ValueGetter:      Getter,
                       ValueSetter:      Setter is null
                                             ? null
                                             : (newValue, oldValue) => Setter(newValue),
                       Instance:         Instance,
                       Attributes:       new VariableAttribute(
                                             Mutability:  Setter is null
                                                              ? MutabilityTypes.ReadOnly
                                                              : MutabilityTypes.ReadWrite
                                         ),
                       Characteristics:  new VariableCharacteristics(
                                             DataType:    DataType
                                         ),
                       Description:      I18NString.Create(Description)
                   )
               );


        private static String? Text(Boolean? Value)

            => Value.HasValue
                   ? Value.Value
                         ? "true"
                         : "false"
                   : null;

        #endregion

    }

}
