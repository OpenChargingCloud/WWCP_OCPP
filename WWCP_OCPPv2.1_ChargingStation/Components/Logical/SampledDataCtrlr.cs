/*
 * Copyright (c) 2014-2025 GraphDefined GmbH <achim.friedland@graphdefined.com>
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

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// Where SampledDataCtrlr reads what a charging station samples during a
    /// transaction, and how often.
    /// </summary>
    /// <remarks>
    /// The controller keeps no value of its own: whatever holds the station's
    /// configuration answers each read, so that a change made elsewhere - on
    /// the page, in the configuration file, by a configuration key of OCPP
    /// 1.6 that stands for the same setting - is what the next read sees. A
    /// source that is an <see cref="ISetVariablesSource"/> as well takes the
    /// writes of a SetVariables request, all of the request's at once.
    /// </remarks>
    public interface ISampledDataSource
    {

        /// <summary>
        /// The variables this source answers.
        /// </summary>
        IEnumerable<String>   Variables            { get; }

        /// <summary>
        /// The variables this source writes. None, unless it says so.
        /// </summary>
        IEnumerable<String>   WritableVariables
            => [];

        /// <summary>
        /// The measurands this station can sample, as OCPP 2.1 spells them:
        /// what the valuesList of the measurand lists lists. Null for every
        /// measurand of OCPP 2.1.
        /// </summary>
        IEnumerable<String>?  Measurands
            => null;

        /// <summary>
        /// The value of a variable; null for none.
        /// </summary>
        /// <param name="Variable">The name of the variable, in any case.</param>
        String? Value(String Variable);

    }


    /// <summary>
    /// Logical Component responsible for configuration relating to the reporting of sampled meter data.
    /// </summary>
    public class SampledDataCtrlr : ALogicalComponentConfig
    {

        #region Properties

        /// <summary>
        /// If this variable reports a value of true, Sampled Data is enabled.
        /// </summary>
        public Boolean?                 Enabled                { get; set; }

        /// <summary>
        /// If this variable reports a value of true, Sampled Data is supported.
        /// </summary>
        public Boolean?                 Available              { get; set; }

        /// <summary>
        /// If set to true, the charging station includes signed meter values in the MeterValuesRequest to the CSMS.
        ///  When a charging station does not support signed meter values it SHALL NOT report this variable.
        /// </summary>
        public Boolean?                 SignReadings           { get; set; }

        /// <summary>
        /// Sampled measurand(s) to be taken at the start of any transaction to be included in the meterValues field of the first TransactionEventRequest message send at the start of a transaction (eventType = Started).
        ///  The charging station reports the list of supported Measurands in VariableCharacteristicsType.valuesList of this variable.
        ///  This way the CSMS knows which Measurands it can put in the SampledDataTxStartedMeasurands.
        ///  If the charging station has a meter, recommended to use as default: \"Energy.Active.Import.Register\"
        /// </summary>
        [Mandatory]
        public IEnumerable<Measurand>?  TxStartedMeasurands    { get; set; }

        /// <summary>
        /// Sampled measurands to be included in the meterValues element of every TransactionEventRequest (eventType = Updated), every SampledDataTxUpdatedInterval seconds from the start of the transaction.
        /// The charging station reports the list of supported Measurands in VariableCharacteristicsType.valuesList of this variable.
        /// This way the CSMS knows which Measurands it can put in the SampledDataTxUpdatedMeasurands.
        /// If the charging station has a meter, recommended to use as default: "Energy.Active.Import.Register"
        /// </summary>
        [Mandatory]
        public IEnumerable<Measurand>?  TxUpdatedMeasurands    { get; set; }

        /// <summary>
        /// Sampled measurands to be included in the meterValues element of TransactionEventRequest (eventType = Ended), every TxEndedSampleInterval seconds from the start of the transaction.
        /// The charging station reports the list of supported Measurands in VariableCharacteristicsType.valuesList of this variable.
        /// This way the CSMS knows which Measurands it can put in the TxEndedSampledData.
        /// When left empty, no sampled measurands SHALL be put into the TransactionEventRequest (eventType = Ended).
        /// </summary>
        [Mandatory]
        public IEnumerable<Measurand>?  TxEndedMeasurands      { get; set; }

        /// <summary>
        /// Interval in seconds between sampling of metering (or other) data, intended to be transmitted via TransactionEventRequest (eventType = Updated) messages.
        ///  For transaction data (evseId>0), samples are acquired and transmitted periodically at this interval from the start of the charging transaction.
        ///  A value of "0" (numeric zero), by convention, is to be interpreted to mean that no sampled data should be transmitted during the transaction.
        /// </summary>
        [Mandatory]
        public TimeSpan?                TxUpdatedInterval      { get; set; }

        /// <summary>
        /// Interval in seconds between sampling of metering (or other) data, intended to be transmitted in the TransactionEventRequest (eventType = Ended) message.
        /// For transaction data (evseId>0), samples are acquired and transmitted only in the TransactionEventRequest(eventType = Ended) message.
        /// A value of "0" (numeric zero), by convention, is to be interpreted to mean that only the values taken at the start and end of a transaction should be transmitted (no intermediate values).
        /// </summary>
        [Mandatory]
        public TimeSpan?                TxEndedInterval        { get; set; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new clock controller.
        /// </summary>
        /// <param name="Enabled">If this variable reports a value of true, Sampled Data is enabled.</param>
        /// <param name="Available">If this variable reports a value of true, Sampled Data is supported.</param>
        /// <param name="SignReadings">If set to true, the charging station includes signed meter values in the MeterValuesRequest to the CSMS.</param>
        /// <param name="TxEndedMeasurands">Sampled measurands to be included in the meterValues element of TransactionEventRequest (eventType = Ended), every TxEndedSampleInterval seconds from the start of the transaction.</param>
        /// <param name="TxEndedInterval">Interval in seconds between sampling of metering (or other) data, intended to be transmitted in the TransactionEventRequest (eventType = Ended) message.</param>
        /// <param name="TxStartedMeasurands">Sampled measurand(s) to be taken at the start of any transaction to be included in the meterValues field of the first TransactionEventRequest message send at the start of a transaction (eventType = Started).</param>
        /// <param name="TxUpdatedMeasurands">Sampled measurands to be included in the meterValues element of every TransactionEventRequest (eventType = Updated), every SampledDataTxUpdatedInterval seconds from the start of the transaction.</param>
        /// <param name="TxUpdatedInterval">Interval in seconds between sampling of metering (or other) data, intended to be transmitted via TransactionEventRequest (eventType = Updated) messages.</param>
        /// 
        /// <param name="Instance">The optional case insensitive name of the instance in case the component exists as multiple instances.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        public SampledDataCtrlr(IEnumerable<Measurand>  TxStartedMeasurands,
                                IEnumerable<Measurand>  TxUpdatedMeasurands,
                                IEnumerable<Measurand>  TxEndedMeasurands,
                                TimeSpan                TxUpdatedInterval,
                                TimeSpan                TxEndedInterval,

                                Boolean?                Enabled        = null,
                                Boolean?                Available      = null,
                                Boolean?                SignReadings   = null,

                                String?                 Instance       = null,
                                CustomData?             CustomData     = null)

            : base(nameof(SampledDataCtrlr),
                   Instance,
                   I18NString.Create("Logical Component responsible for configuration relating to the reporting of sampled meter data."),
                   CustomData)

        {

            this.Enabled              = Enabled;
            this.Available            = Available;
            this.SignReadings         = SignReadings;
            this.TxEndedMeasurands    = TxEndedMeasurands;
            this.TxEndedInterval      = TxEndedInterval;
            this.TxStartedMeasurands  = TxStartedMeasurands;
            this.TxUpdatedMeasurands  = TxUpdatedMeasurands;
            this.TxUpdatedInterval    = TxUpdatedInterval;

            // What the owner measures already, and what a simulated EV and its meter know.
            var supported             = TxStartedMeasurands.
                                            Concat  (TxUpdatedMeasurands).
                                            Concat  (TxEndedMeasurands).
                                            Concat  ([ Measurand.Energy_Active_Import_Register, Measurand.SoC ]).
                                            Distinct().
                                            ToArray ();


            #region Enabled

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "Enabled",
                    ValueGetter:      () => this.Enabled.HasValue
                                                ? this.Enabled.Value
                                                      ? "true"
                                                      : "false"
                                                : null,

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadWrite
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.Boolean
                                      ),

                    Description:      I18NString.Create("If this variable reports a value of true, Sampled Data is enabled.")

                )
            );

            #endregion

            #region Available

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "Available",
                    ValueGetter:      () => this.Available.HasValue
                                                ? this.Available.Value
                                                      ? "true"
                                                      : "false"
                                                : null,

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadWrite
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.Boolean
                                      ),

                    Description:      I18NString.Create("If this variable reports a value of true, Sampled Data is supported.")

                )
            );

            #endregion

            #region SignReadings

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "SignReadings",
                    ValueGetter:      () => this.SignReadings.HasValue
                                                ? this.SignReadings.Value
                                                      ? "true"
                                                      : "false"
                                                : null,

                    ValueSetter:      (newValue, oldValue) => VariableSetters.SetBoolean(newValue, value => this.SignReadings = value),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadWrite
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.Boolean
                                      ),

                    Description:      I18NString.Create("If set to true, the charging station includes signed meter values in the MeterValuesRequest to the CSMS. When a charging station does not support signed meter values it SHALL NOT report this variable.")

                )
            );

            #endregion

            #region TxStartedMeasurands

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "TxStartedMeasurands",
                    ValueGetter:      () => this.TxStartedMeasurands.Any()
                                                ? this.TxStartedMeasurands.AggregateWith(',')
                                                : null,

                    ValueSetter:      (newValue, oldValue) => VariableSetters.SetMeasurands(newValue, supported, value => this.TxStartedMeasurands = value),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadWrite
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.MemberList,
                                          ValuesList:  supported.Select(measurand => measurand.ToString()),
                                          MaxLimit:    999 // Defined by the implementer!
                                      ),

                    Description:      I18NString.Create(
                                          "Sampled measurand(s) to be taken at the start of any transaction to be included in the " +
                                          "meterValues field of the first TransactionEventRequest message send at the start of a " +
                                          "transaction (eventType = Started). The charging station reports the list of supported " +
                                          "Measurands in VariableCharacteristicsType.valuesList of this variable. " +
                                          "This way the CSMS knows which Measurands it can put in the SampledDataTxStartedMeasurands. " +
                                          "If the charging station has a meter, recommended to use as default: \"Energy.Active.Import.Register\""
                                      )

                )
            );

            #endregion

            #region TxUpdatedMeasurands

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "TxUpdatedMeasurands",
                    ValueGetter:      () => this.TxUpdatedMeasurands.Any()
                                                ? this.TxUpdatedMeasurands.AggregateWith(',')
                                                : null,

                    ValueSetter:      (newValue, oldValue) => VariableSetters.SetMeasurands(newValue, supported, value => this.TxUpdatedMeasurands = value),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadWrite
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.MemberList,
                                          ValuesList:  supported.Select(measurand => measurand.ToString()),
                                          MaxLimit:    999 // Defined by the implementer!
                                      ),

                    Description:      I18NString.Create(
                                          "Sampled measurands to be included in the meterValues element of every TransactionEventRequest " +
                                          "(eventType = Updated), every SampledDataTxUpdatedInterval seconds from the start of the transaction. " +
                                          "The charging station reports the list of supported Measurands in VariableCharacteristicsType.valuesList " +
                                          "of this variable. This way the CSMS knows which Measurands it can put in the SampledDataTxUpdatedMeasurands. " +
                                          "If the charging station has a meter, recommended to use as default: \"Energy.Active.Import.Register\""
                                      )

                )
            );

            #endregion

            #region TxEndedMeasurands

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "TxEndedMeasurands",
                    ValueGetter:      () => this.TxEndedMeasurands.Any()
                                                ? this.TxEndedMeasurands.AggregateWith(',')
                                                : null,

                    ValueSetter:      (newValue, oldValue) => VariableSetters.SetMeasurands(newValue, supported, value => this.TxEndedMeasurands = value),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadWrite
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.MemberList,
                                          ValuesList:  supported.Select(measurand => measurand.ToString()),
                                          MaxLimit:    999 // Defined by the implementer!
                                      ),

                    Description:      I18NString.Create("Sampled measurands to be included in the meterValues element of TransactionEventRequest (eventType = Ended), every TxEndedSampleInterval seconds from the start of the transaction.")

                )
            );

            #endregion

            #region TxEndedInterval

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "TxEndedInterval",
                    ValueGetter:      () => this.TxEndedInterval.HasValue
                                                ? ((UInt32) Math.Round(this.TxEndedInterval.Value.TotalSeconds)).ToString()
                                                : null,

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadWrite
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          Unit:        UnitsOfMeasure.TimeSpan(),
                                          DataType:    DataTypes.Integer
                                      ),

                    Description:      I18NString.Create(
                                          "Interval in seconds between sampling of metering (or other) data, intended to be transmitted " +
                                          "in the TransactionEventRequest (eventType = Ended) message. For transaction data (evseId>0), " +
                                          "samples are acquired and transmitted only in the TransactionEventRequest (eventType = Ended) message. " +
                                          "A value of \"0\" (numeric zero), by convention, is to be interpreted to mean that only the values " +
                                          "taken at the start and end of a transaction should be transmitted (no intermediate values)."
                                      )

                )
            );

            #endregion

            #region TxUpdatedInterval

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "TxUpdatedInterval",
                    ValueGetter:      () => this.TxUpdatedInterval.HasValue
                                                ? ((UInt32) Math.Round(this.TxUpdatedInterval.Value.TotalSeconds)).ToString()
                                                : null,

                    ValueSetter:      (newValue, oldValue) => VariableSetters.SetSeconds(newValue, 0, value => this.TxUpdatedInterval = value),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadWrite
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          Unit:        UnitsOfMeasure.TimeSpan(),
                                          DataType:    DataTypes.Integer
                                      ),

                    Description:      I18NString.Create(
                                          "Interval in seconds between sampling of metering (or other) data, intended to be transmitted via " +
                                          "TransactionEventRequest (eventType = Updated) messages. For transaction data (evseId>0), samples " +
                                          "are acquired and transmitted periodically at this interval from the start of the charging transaction. " +
                                          "A value of \"0\" (numeric zero), by convention, is to be interpreted to mean that no sampled data should " +
                                          "be\r\ntransmitted during the transaction."
                                      )

                )
            );

            #endregion


        }

        #endregion

        #region SampledDataCtrlr(Source)

        /// <summary>
        /// The controller of a station that holds these settings itself: every
        /// value read from the given source at every read, and written to it
        /// where it writes the variable.
        /// </summary>
        /// <remarks>
        /// The properties of this controller stay null: they are the settings
        /// of a controller that keeps its own values.
        /// </remarks>
        /// <param name="Source">Where the values come from.</param>
        public SampledDataCtrlr(ISampledDataSource Source)

            : base(nameof(SampledDataCtrlr),
                   null,
                   I18NString.Create("Logical Component responsible for configuration relating to the reporting of sampled meter data."),
                   null)

        {

            var setter     = Source as ISetVariablesSource;
            var answered   = new HashSet<String>(Source.Variables,                                 StringComparer.OrdinalIgnoreCase);
            var written    = new HashSet<String>(setter is not null ? Source.WritableVariables : [], StringComparer.OrdinalIgnoreCase);
            var measurands = Source.Measurands?.ToArray();

            foreach (var variable in SourcedVariables.Where(variable => answered.Contains(variable.Name)))
                variableConfigs.Add(variable.ToVariableConfig(() => Source.Value(variable.Name),
                                                              written.Contains(variable.Name),
                                                              Supported: variable.DataType == DataTypes.MemberList ? measurands : null));

            if (written.Count > 0)
                SetVariablesSource = setter;

        }

        #endregion


        #region (static) TryCheck(Variable, Value, Measurands, out Refusal)

        /// <summary>
        /// Whether the given variable can be set to the given value by its
        /// type, its limits and the measurands the station samples alone - or
        /// why not, as a SetVariables result says it. Whether the value fits
        /// the rest of the configuration is for the source to ask.
        /// </summary>
        /// <param name="Variable">The name of the variable, in any case.</param>
        /// <param name="Value">The value as it was sent.</param>
        /// <param name="Measurands">The measurands the station samples, as OCPP 2.1 spells them; null for every one.</param>
        /// <param name="Refusal">Why the value cannot be set.</param>
        public static Boolean TryCheck(String                                Variable,
                                       String?                               Value,
                                       IEnumerable<String>?                  Measurands,
                                       [NotNullWhen(false)] out StatusInfo?  Refusal)
        {

            var variable = SourcedVariables.FirstOrDefault(variable => String.Equals(variable.Name, Variable, StringComparison.OrdinalIgnoreCase));

            if (variable is null)
            {
                Refusal = new StatusInfo("NotFound", $"Unknown variable '{Variable}' of component '{nameof(SampledDataCtrlr)}'!");
                return false;
            }

            var where = $"{nameof(SampledDataCtrlr)}.{variable.Name}";

            if (!variable.Writable)
            {
                Refusal = new StatusInfo("ReadOnly", $"{where} is read-only!");
                return false;
            }

            return variable.TryCheck(Value,
                                     where,
                                     variable.DataType == DataTypes.MemberList ? Measurands : null,
                                     out Refusal);

        }

        #endregion


        #region (private static) SourcedVariables

        /// <summary>
        /// Every measurand of OCPP 2.1: what a measurand list may name, where a
        /// source does not say it samples fewer.
        /// </summary>
        private static readonly String[] AllMeasurands = [.. Measurand.Values.Select(measurand => measurand.ToString())];

        /// <summary>
        /// The variables of a controller that reads them from a source, as
        /// OCPP 2.1 defines them.
        /// </summary>
        private static readonly ControllerVariable[] SourcedVariables = [
            new ("Enabled",              DataTypes.Boolean,     "If this variable reports a value of true, Sampled Data is enabled.",                                                                                                     Writable: true),
            new ("Available",            DataTypes.Boolean,     "If this variable reports a value of true, Sampled Data is supported."),
            new ("SignReadings",         DataTypes.Boolean,     "If set to true, the charging station includes signed meter values in the TransactionEventRequest to the CSMS.",                                                          Writable: true),
            new ("TxStartedMeasurands",  DataTypes.MemberList,  "Sampled measurand(s) to be taken at the start of any transaction, in the meterValues of its TransactionEventRequest of eventType Started.",            ValuesList: AllMeasurands, Writable: true, MayBeEmpty: true),
            new ("TxUpdatedMeasurands",  DataTypes.MemberList,  "Sampled measurand(s) to be included in the meterValues of every TransactionEventRequest of eventType Updated, every TxUpdatedInterval seconds from the start of the transaction.", ValuesList: AllMeasurands, Writable: true, MayBeEmpty: true),
            new ("TxEndedMeasurands",    DataTypes.MemberList,  "Sampled measurand(s) to be taken at the end of any transaction, in the meterValues of its TransactionEventRequest of eventType Ended.",               ValuesList: AllMeasurands, Writable: true, MayBeEmpty: true),
            new ("TxUpdatedInterval",    DataTypes.Integer,     "Interval in seconds between samples of metering data sent in TransactionEventRequests of eventType Updated, from the start of the transaction. 0: none.",          MinLimit: 0, MaxLimit: UInt32.MaxValue, InSeconds: true, Writable: true),
            new ("TxEndedInterval",      DataTypes.Integer,     "Interval in seconds between samples of metering data sent in the TransactionEventRequest of eventType Ended. 0: only those at the start and the end.",           MinLimit: 0, MaxLimit: UInt32.MaxValue, InSeconds: true, Writable: true)
        ];

        #endregion


    }

}
