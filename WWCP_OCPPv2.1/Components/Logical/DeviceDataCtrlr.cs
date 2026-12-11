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
using cloud.charging.open.protocols.OCPP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// Logical Component responsible for configuration relating to the
    /// exchange, storage, and transactional capabilities of Device Model data.
    /// </summary>
    public class DeviceDataCtrlr : ALogicalComponentConfig
    {

        #region Data

        /// <summary>
        /// Standard transactional scopes advertised by TransactionScope.
        /// </summary>
        public static class TransactionScopes
        {

            /// <summary>
            /// No transactional grouping beyond standard IndependentRequests.
            /// </summary>
            public const String None         = "None";

            /// <summary>
            /// ACID transactions are atomic per ISetVariablesSource subsystem.
            /// </summary>
            public const String PerSource    = "PerSource";

            /// <summary>
            /// ACID transactions are atomic across all participating subsystems (2PC).
            /// </summary>
            public const String CrossSource  = "CrossSource";

            /// <summary>
            /// All defined transaction scope values.
            /// </summary>
            public static readonly String[] All = [ None, PerSource, CrossSource ];

        }

        /// <summary>
        /// All defined data consistency model names for SupportedConsistencyModels.
        /// </summary>
        public static readonly String[] AllConsistencyModelNames = [
            DataConsistencyModel.IndependentRequests.ToString(),
            DataConsistencyModel.BASE.               ToString(),
            DataConsistencyModel.ACID.               ToString()
        ];

        /// <summary>
        /// Default consistency models supported by WWCP OCPP DeviceModel.
        /// </summary>
        public static readonly IReadOnlyList<DataConsistencyModel> DefaultSupportedConsistencyModels = [
            DataConsistencyModel.IndependentRequests,
            DataConsistencyModel.BASE,
            DataConsistencyModel.ACID
        ];

        #endregion

        #region Properties

        #region BytesPerMessage

        /// <summary>
        /// Message Size (in bytes) - puts constraint on message size.
        /// </summary>
        [Mandatory]
        public BytesPerMessageClass  BytesPerMessage    { get; }

        public class BytesPerMessageClass
        {

            /// <summary>
            /// Message Size (in bytes) - puts constraint on GetReportRequest message size.
            /// </summary>
            [Mandatory]
            public UInt32  GetReport       { get; set; }

            /// <summary>
            /// Message Size (in bytes) - puts constraint on GetVariablesRequest message size.
            /// </summary>
            [Mandatory]
            public UInt32  GetVariables    { get; set; }

            /// <summary>
            /// Message Size (in bytes) - puts constraint on SetVariablesRequest message size.
            /// </summary>
            [Mandatory]
            public UInt32  SetVariables    { get; set; }

        }

        #endregion

        #region ItemsPerMessage

        /// <summary>
        /// Maximum number of entries that can be sent in one message.
        /// </summary>
        [Mandatory]
        public ItemsPerMessageClass  ItemsPerMessage    { get; }

        public class ItemsPerMessageClass
        {

            /// <summary>
            /// Maximum number of ComponentVariable entries that can be sent in one GetReportRequest message.
            /// </summary>
            [Mandatory]
            public UInt32  GetReport       { get; set; }

            /// <summary>
            /// Maximum number of GetVariableData objects in GetVariablesRequest.
            /// </summary>
            [Mandatory]
            public UInt32  GetVariables    { get; set; }

            /// <summary>
            /// Maximum number of SetVariableData objects in SetVariablesRequest.
            /// </summary>
            [Mandatory]
            public UInt32  SetVariables    { get; set; }

        }

        #endregion

        #region ValueSize

        /// <summary>
        /// Limit a field.
        /// </summary>
        [Mandatory]
        public ValueSizeClass  ValueSize    { get; }

        public class ValueSizeClass
        {

            /// <summary>
            /// This Configuration Variable can be used to limit the following fields: SetVariableData.attributeValue and VariableCharacteristics.valueList.
            /// The max size of these values will always remain equal.
            /// </summary>
            public UInt32?  Configuration    { get; set; }

            /// <summary>
            /// This Configuration Variable can be used to limit the following fields: GetVariableResult.attributeValue, VariableAttribute.value and EventData.actualValue.
            /// The max size of these values will always remain equal.
            /// </summary>
            public UInt32?  Reporting        { get; set; }

        }

        #endregion

        #region Transactional Capabilities (Safe & Secure Device Model Updates)

        /// <summary>
        /// Whether SetVariableData.oldAttributeValue (Compare-and-Swap conditional updates) is supported.
        /// </summary>
        public Boolean                              ConditionalUpdatesSupported       { get; }

        /// <summary>
        /// The DataConsistencyModel values supported by SetVariablesRequest on this node.
        /// </summary>
        public IReadOnlyList<DataConsistencyModel>  SupportedConsistencyModels        { get; }

        /// <summary>
        /// The atomicity scope of ACID transactions on this node: None, PerSource, or CrossSource.
        /// </summary>
        public String                               TransactionScope                  { get; }

        /// <summary>
        /// Dynamic lookup returning the names of components currently registered on the node
        /// that support transactional updates (ACID / BASE).
        /// </summary>
        public Func<IEnumerable<String>>?           TransactionalComponentsGetter     { get; }

        /// <summary>
        /// Whether Layer 2 structured recursive transactions (SetVariablesRequest.transactions) are supported.
        /// </summary>
        public Boolean                              RecursiveTransactionsSupported    { get; }

        /// <summary>
        /// Maximum nesting depth accepted for recursive transactions (0 when not supported).
        /// </summary>
        public UInt32                               MaxTransactionDepth               { get; }

        #endregion

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new device data controller.
        /// </summary>
        /// <param name="BytesPerMessage">Message Size (in bytes) - puts constraint on message size.</param>
        /// <param name="ItemsPerMessage">Maximum number of entries that can be sent in one message.</param>
        /// <param name="ValueSize">Can be used to limit SetVariableData.attributeValue, GetVariableResult.attributeValue, VariableAttribute.value, VariableCharacteristics.valueList and EventData.actualValue.</param>
        /// <param name="Instance">The optional case insensitive name of the instance in case the component exists as multiple instances.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// <param name="ConditionalUpdatesSupported">Whether SetVariableData.oldAttributeValue (CAS) is supported.</param>
        /// <param name="SupportedConsistencyModels">Supported DataConsistencyModel values (defaults to IndependentRequests, BASE, ACID).</param>
        /// <param name="TransactionScope">ACID scope: None, PerSource (default), or CrossSource.</param>
        /// <param name="TransactionalComponentsGetter">Optional delegate returning the distinct names of components supporting ACID/BASE.</param>
        /// <param name="RecursiveTransactionsSupported">Whether Layer 2 recursive transactions[] are supported (default: false).</param>
        /// <param name="MaxTransactionDepth">Maximum nesting depth for recursive transactions (default: 0).</param>
        public DeviceDataCtrlr(BytesPerMessageClass                  BytesPerMessage,
                               ItemsPerMessageClass                  ItemsPerMessage,
                               ValueSizeClass                        ValueSize,

                               String?                               Instance                         = null,
                               CustomData?                           CustomData                       = null,

                               Boolean                               ConditionalUpdatesSupported      = true,
                               IEnumerable<DataConsistencyModel>?    SupportedConsistencyModels       = null,
                               String                                TransactionScope                 = TransactionScopes.PerSource,
                               Func<IEnumerable<String>>?            TransactionalComponentsGetter    = null,
                               Boolean                               RecursiveTransactionsSupported   = false,
                               UInt32                                MaxTransactionDepth              = 0)

            : base(nameof(DeviceDataCtrlr),
                   Instance,
                   I18NString.Create("Logical Component responsible for configuration relating to the exchange, storage, and transactional capabilities of device model data."),
                   CustomData)

        {

            this.BytesPerMessage                 = BytesPerMessage;
            this.ItemsPerMessage                 = ItemsPerMessage;
            this.ValueSize                       = ValueSize;

            this.ConditionalUpdatesSupported     = ConditionalUpdatesSupported;
            this.SupportedConsistencyModels      = SupportedConsistencyModels is not null
                                                       ? [.. SupportedConsistencyModels]
                                                       : DefaultSupportedConsistencyModels;
            this.TransactionScope                = TransactionScope;
            this.TransactionalComponentsGetter   = TransactionalComponentsGetter;
            this.RecursiveTransactionsSupported  = RecursiveTransactionsSupported;
            this.MaxTransactionDepth             = RecursiveTransactionsSupported
                                                       ? MaxTransactionDepth
                                                       : 0;


            #region BytesPerMessage (GetReport)

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "BytesPerMessage",
                    Instance:         "GetReport",
                    ValueGetter:      () => this.BytesPerMessage.GetReport.ToString(),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.Integer
                                      ),

                    Description:      I18NString.Create("Message Size (in bytes) - puts constraint on GetReportRequest message size.")

                )
            );

            #endregion

            #region BytesPerMessage (GetVariables)

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "BytesPerMessage",
                    Instance:         "GetVariables",
                    ValueGetter:      () => this.BytesPerMessage.GetVariables.ToString(),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.Integer
                                      ),

                    Description:      I18NString.Create("Message Size (in bytes) - puts constraint on GetVariablesRequest message size.")

                )
            );

            #endregion

            #region BytesPerMessage (SetVariables)

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "BytesPerMessage",
                    Instance:         "SetVariables",
                    ValueGetter:      () => this.BytesPerMessage.SetVariables.ToString(),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.Integer
                                      ),

                    Description:      I18NString.Create("Message Size (in bytes) - puts constraint on SetVariablesRequest message size.")

                )
            );

            #endregion


            #region ItemsPerMessage (GetReport)

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "ItemsPerMessage",
                    Instance:         "GetReport",
                    ValueGetter:      () => this.ItemsPerMessage.GetReport.ToString(),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.Integer
                                      ),

                    Description:      I18NString.Create("Maximum number of ComponentVariable entries that can be sent in one GetReportRequest message.")

                )
            );

            #endregion

            #region ItemsPerMessage (GetVariables)

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "ItemsPerMessage",
                    Instance:         "GetVariables",
                    ValueGetter:      () => this.ItemsPerMessage.GetVariables.ToString(),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.Integer
                                      ),

                    Description:      I18NString.Create("Maximum number of GetVariableData objects in GetVariablesRequest.")

                )
            );

            #endregion

            #region ItemsPerMessage (SetVariables)

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "ItemsPerMessage",
                    Instance:         "SetVariables",
                    ValueGetter:      () => this.ItemsPerMessage.SetVariables.ToString(),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.Integer
                                      ),

                    Description:      I18NString.Create("Maximum number of SetVariableData objects in SetVariablesRequest.")

                )
            );

            #endregion


            #region ValueSize (Configuration)

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "ConfigurationValueSize",
                    ValueGetter:      () => this.ValueSize.Configuration?.ToString(),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.Integer,
                                          MaxLimit:    2500
                                      ),

                    Description:      I18NString.Create(
                                          "This Configuration Variable can be used to limit the following fields: SetVariableData.attributeValue and VariableCharacteristics.valueList. " +
                                          "The max size of these values will always remain equal."
                                      )

                )
            );

            #endregion

            #region ValueSize (Reporting)

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "ReportingValueSize",
                    ValueGetter:      () => this.ValueSize.Reporting?.ToString(),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.Integer,
                                          MaxLimit:    2500
                                      ),

                    Description:      I18NString.Create(
                                          "This Configuration Variable can be used to limit the following fields: GetVariableResult.attributeValue, VariableAttribute.value and EventData.actualValue. " +
                                          "The max size of these values will always remain equal."
                                      )

                )
            );

            #endregion


            #region ConditionalUpdatesSupported

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "ConditionalUpdatesSupported",
                    ValueGetter:      () => this.ConditionalUpdatesSupported ? "true" : "false",

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly,
                                          Constant:    true
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.Boolean
                                      ),

                    Description:      I18NString.Create("Whether SetVariableData.oldAttributeValue (Compare-and-Swap conditional updates) is supported.")

                )
            );

            #endregion

            #region SupportedConsistencyModels

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "SupportedConsistencyModels",
                    ValueGetter:      () => String.Join(",", this.SupportedConsistencyModels.Select(model => model.ToString())),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly,
                                          Constant:    true
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.MemberList,
                                          ValuesList:  AllConsistencyModelNames
                                      ),

                    Description:      I18NString.Create("Comma-separated list of DataConsistencyModel values supported by SetVariablesRequest.")

                )
            );

            #endregion

            #region TransactionScope

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "TransactionScope",
                    ValueGetter:      () => this.TransactionScope,

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly,
                                          Constant:    true
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.OptionList,
                                          ValuesList:  TransactionScopes.All
                                      ),

                    Description:      I18NString.Create("Atomicity scope of ACID SetVariables requests: None, PerSource, or CrossSource.")

                )
            );

            #endregion

            #region TransactionalComponents

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "TransactionalComponents",
                    ValueGetter:      () => this.TransactionalComponentsGetter is not null
                                                ? String.Join(",",
                                                              this.TransactionalComponentsGetter().
                                                                   Where   (name => !String.IsNullOrWhiteSpace(name)).
                                                                   Distinct(StringComparer.OrdinalIgnoreCase).
                                                                   OrderBy (name => name, StringComparer.OrdinalIgnoreCase))
                                                : "",

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly,
                                          Constant:    false
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.MemberList
                                      ),

                    Description:      I18NString.Create("Comma-separated names of registered Device Model components that support ACID/BASE SetVariables transactions.")

                )
            );

            #endregion

            #region RecursiveTransactionsSupported

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "RecursiveTransactionsSupported",
                    ValueGetter:      () => this.RecursiveTransactionsSupported ? "true" : "false",

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly,
                                          Constant:    true
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.Boolean
                                      ),

                    Description:      I18NString.Create("Whether structured recursive transactions (SetVariablesRequest.transactions) are supported.")

                )
            );

            #endregion

            #region MaxTransactionDepth

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "MaxTransactionDepth",
                    ValueGetter:      () => this.MaxTransactionDepth.ToString(),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly,
                                          Constant:    true
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.Integer,
                                          MinLimit:    0
                                      ),

                    Description:      I18NString.Create("Maximum nesting depth accepted for recursive SetVariables transactions (0 when recursive transactions are not supported).")

                )
            );

            #endregion

        }

        #endregion


        #region (static) ForNode(Node, ...)

        /// <summary>
        /// Create a DeviceDataCtrlr wired to the given Device Model node,
        /// dynamically reporting TransactionalComponents from the node's
        /// currently registered components.
        /// </summary>
        /// <param name="Node">The OCPP 2.1 Device Model node.</param>
        /// <param name="BytesPerMessage">Optional message size limits (defaults to 65536 bytes).</param>
        /// <param name="ItemsPerMessage">Optional item count limits (defaults to 100 items).</param>
        /// <param name="ValueSize">Optional value size limits (defaults to 2500 characters).</param>
        /// <param name="ConditionalUpdatesSupported">Whether SetVariableData.oldAttributeValue (CAS) is supported.</param>
        /// <param name="SupportedConsistencyModels">Supported DataConsistencyModel values.</param>
        /// <param name="TransactionScope">ACID scope: None, PerSource, or CrossSource.</param>
        /// <param name="RecursiveTransactionsSupported">Whether Layer 2 recursive transactions[] are supported.</param>
        /// <param name="MaxTransactionDepth">Maximum nesting depth for recursive transactions.</param>
        public static DeviceDataCtrlr ForNode(IDeviceModelNode                   Node,
                                              BytesPerMessageClass?              BytesPerMessage                  = null,
                                              ItemsPerMessageClass?              ItemsPerMessage                  = null,
                                              ValueSizeClass?                    ValueSize                        = null,
                                              Boolean                            ConditionalUpdatesSupported      = true,
                                              IEnumerable<DataConsistencyModel>? SupportedConsistencyModels       = null,
                                              String                             TransactionScope                 = TransactionScopes.PerSource,
                                              Boolean                            RecursiveTransactionsSupported   = false,
                                              UInt32                             MaxTransactionDepth              = 0)

            => new (
                   BytesPerMessage:                 BytesPerMessage ?? new BytesPerMessageClass {
                                                        GetReport    = 65536,
                                                        GetVariables = 65536,
                                                        SetVariables = 65536
                                                    },
                   ItemsPerMessage:                 ItemsPerMessage ?? new ItemsPerMessageClass {
                                                        GetReport    = 100,
                                                        GetVariables = 100,
                                                        SetVariables = 100
                                                    },
                   ValueSize:                       ValueSize ?? new ValueSizeClass {
                                                        Configuration = 2500,
                                                        Reporting     = 2500
                                                    },
                   ConditionalUpdatesSupported:     ConditionalUpdatesSupported,
                   SupportedConsistencyModels:      SupportedConsistencyModels,
                   TransactionScope:                TransactionScope,
                   TransactionalComponentsGetter:   () => TransactionalComponentsOf(Node.AllComponentConfigs),
                   RecursiveTransactionsSupported:  RecursiveTransactionsSupported,
                   MaxTransactionDepth:             MaxTransactionDepth
               );

        /// <summary>
        /// Return the distinct names of components that have an
        /// <see cref="ISetVariablesSource"/> on the component itself or on at
        /// least one of its variables.
        /// </summary>
        public static IEnumerable<String> TransactionalComponentsOf(IEnumerable<ComponentConfig> Components)

            => Components.
                   Where   (component => component.SetVariablesSource is not null ||
                                         component.VariableConfigs.Any(variable => variable.SetVariablesSource is not null)).
                   Select  (component => component.Name).
                   Distinct(StringComparer.OrdinalIgnoreCase).
                   OrderBy (name => name, StringComparer.OrdinalIgnoreCase);

        #endregion

    }

}
