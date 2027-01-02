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

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// What a charging station does with a tariff of an EV driver it cannot use (I08.FR.31 - I08.FR.33).
    /// </summary>
    public enum HandleFailedTariffs
    {

        /// <summary>
        /// Nobody charges with it.
        /// </summary>
        Deauthorize,

        /// <summary>
        /// The default tariff counts, as if there was no other one.
        /// </summary>
        UseDefaultTariff,

        /// <summary>
        /// The CSMS has to calculate the costs.
        /// </summary>
        CentralCost

    }


    /// <summary>
    /// Logical Component responsible for configuration relating to tariff and cost display.
    /// </summary>
    public class TariffCostCtrlr : ALogicalComponentConfig
    {

        #region Data

        /// <summary>
        /// How long a message to an EV driver may be.
        /// </summary>
        public const Int32 MaxMessageLength = 512;

        private readonly Dictionary<(String Variable, String Language), String> messages = [];

        #endregion

        #region Properties

        /// <summary>
        /// Whether the station uses tariffs.
        /// </summary>
        public Boolean              TariffEnabled          { get; private set; }

        /// <summary>
        /// Whether the station calculates what a transaction costs.
        /// </summary>
        public Boolean              CostEnabled            { get; private set; }

        /// <summary>
        /// Whether the CSMS hears during a transaction what it costs so far.
        /// </summary>
        public Boolean              RunningCostEnabled     { get; private set; }

        /// <summary>
        /// How often the CSMS hears during a transaction what it costs so far.
        /// </summary>
        public TimeSpan             CostInterval           { get; private set; }

        /// <summary>
        /// How often power, current and energy are looked at, or zero for whenever they change.
        /// </summary>
        public TimeSpan             TariffInterval         { get; private set; }

        /// <summary>
        /// How many prices there may be for each of energy, times and fees.
        /// </summary>
        public UInt32               MaxElements            { get; }

        /// <summary>
        /// Whether prices may have conditions.
        /// </summary>
        public Boolean              ConditionsSupported    { get; }

        /// <summary>
        /// What happens when the tariff of an EV driver cannot be used.
        /// </summary>
        public HandleFailedTariffs  HandleFailedTariff     { get; private set; }

        /// <summary>
        /// The currency of the costs the CSMS calculates.
        /// </summary>
        public Currency             Currency               { get; private set; }

        /// <summary>
        /// Whether there is a tariff the station cannot use, or costs it cannot calculate.
        /// </summary>
        public Boolean              Problem                { get; internal set; }

        /// <summary>
        /// Who is to know of another setting.
        /// </summary>
        internal Action?            Changed                { get; set; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new tariff cost controller.
        /// </summary>
        /// <param name="TariffEnabled">Whether the station uses tariffs.</param>
        /// <param name="CostEnabled">Whether the station calculates what a transaction costs.</param>
        /// <param name="RunningCostEnabled">Whether the CSMS hears during a transaction what it costs so far.</param>
        /// <param name="CostInterval">How often it hears this: every minute by default.</param>
        /// <param name="TariffInterval">How often power, current and energy are looked at, or zero for whenever they change.</param>
        /// <param name="MaxElements">How many prices there may be for each of energy, times and fees.</param>
        /// <param name="ConditionsSupported">Whether prices may have conditions.</param>
        /// <param name="HandleFailedTariff">What happens when the tariff of an EV driver cannot be used.</param>
        /// <param name="Currency">The currency of the costs the CSMS calculates: Euro by default.</param>
        /// <param name="TariffFallbackMessage">What an EV driver reads when no tariff is known.</param>
        /// <param name="OfflineTariffFallbackMessage">What an EV driver reads when no tariff is known, as the station is offline.</param>
        /// <param name="TotalCostFallbackMessage">What an EV driver reads when nobody knows the costs at the end.</param>
        /// <param name="Languages">The languages of these messages, or nothing for a station that knows only one.</param>
        public TariffCostCtrlr(Boolean               TariffEnabled                  = true,
                               Boolean               CostEnabled                    = true,
                               Boolean               RunningCostEnabled             = false,
                               TimeSpan?             CostInterval                   = null,
                               TimeSpan?             TariffInterval                 = null,
                               UInt32                MaxElements                    = 10,
                               Boolean               ConditionsSupported            = true,
                               HandleFailedTariffs   HandleFailedTariff             = HandleFailedTariffs.Deauthorize,
                               Currency?             Currency                       = null,
                               String?               TariffFallbackMessage          = null,
                               String?               OfflineTariffFallbackMessage   = null,
                               String?               TotalCostFallbackMessage       = null,
                               IEnumerable<String>?  Languages                      = null)

            : base(nameof(TariffCostCtrlr),
                   null,
                   I18NString.Create("Logical Component responsible for configuration relating to tariff and cost display."),
                   null)

        {

            this.TariffEnabled        = TariffEnabled;
            this.CostEnabled          = CostEnabled;
            this.RunningCostEnabled   = RunningCostEnabled;
            this.CostInterval         = CostInterval   ?? TimeSpan.FromMinutes(1);
            this.TariffInterval       = TariffInterval ?? TimeSpan.Zero;
            this.MaxElements          = MaxElements;
            this.ConditionsSupported  = ConditionsSupported;
            this.HandleFailedTariff   = HandleFailedTariff;
            this.Currency             = Currency ?? org.GraphDefined.Vanaheimr.Illias.Currency.EUR;

            #region Available, Enabled

            AddBoolean("Available", "Tariff",       () => true,
                       "Whether this charging station understands tariffs. It does not use them until they are enabled.");

            AddBoolean("Enabled",   "Tariff",       () => this.TariffEnabled,
                       "Whether this charging station uses tariffs.",
                       value => this.TariffEnabled      = value);

            AddBoolean("Available", "Cost",         () => true,
                       "Whether this charging station can calculate costs. It does not until this is enabled.");

            AddBoolean("Enabled",   "Cost",         () => this.CostEnabled,
                       "Whether this charging station calculates the costs. When it does not, the CSMS has to.",
                       value => this.CostEnabled        = value);

            AddBoolean("Enabled",   "RunningCost",  () => this.RunningCostEnabled,
                       "Whether this charging station tells during a transaction what it costs so far.",
                       value => this.RunningCostEnabled = value);

            #endregion

            #region Interval

            AddSeconds("Cost",    1, () => this.CostInterval,
                       "How often this charging station tells during a transaction what it costs so far.",
                       value => this.CostInterval   = value);

            AddSeconds("Tariff",  0, () => this.TariffInterval,
                       "How often this charging station looks at the power, current and energy a price depends on, or 0 for whenever they change.",
                       value => this.TariffInterval = value);

            #endregion

            #region MaxElements, ConditionsSupported, HandleFailedTariff

            variableConfigs.Add(
                new VariableConfig(
                    Name:             "MaxElements",
                    ValueGetter:      () => this.MaxElements.ToString(CultureInfo.InvariantCulture),
                    Instance:         "Tariff",
                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly
                                      ),
                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.Integer,
                                          MinLimit:    0
                                      ),
                    Description:      I18NString.Create("How many prices there may be for each of energy, charging time, idle time and the fixed fees of a tariff.")
                )
            );

            AddBoolean("ConditionsSupported", "Tariff", () => this.ConditionsSupported,
                       "Whether the prices of a tariff may have conditions.");

            variableConfigs.Add(
                new VariableConfig(
                    Name:             "HandleFailedTariff",
                    ValueGetter:      () => this.HandleFailedTariff.ToString(),
                    ValueSetter:      (newValue, oldValue) => {

                                          // I08.FR.32 and part 6 have another name for it than the variable.
                                          if (newValue == "UseDefault")
                                              newValue = nameof(HandleFailedTariffs.UseDefaultTariff);

                                          if (!Enum.GetNames<HandleFailedTariffs>().Contains(newValue))
                                              return ValueSetterResponse.Rejected(null, "InvalidValue", $"'{newValue}' is none of {String.Join(", ", Enum.GetNames<HandleFailedTariffs>())}!");

                                          this.HandleFailedTariff = Enum.Parse<HandleFailedTariffs>(newValue!);

                                          return ValueSetterResponse.Accepted(newValue);

                                      },
                    Instance:         "Tariff",
                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadWrite
                                      ),
                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.OptionList,
                                          ValuesList:  Enum.GetNames<HandleFailedTariffs>()
                                      ),
                    Description:      I18NString.Create("What happens when the tariff of an EV driver cannot be used.")
                )
            );

            #endregion

            #region Currency

            variableConfigs.Add(
                new VariableConfig(
                    Name:             "Currency",
                    ValueGetter:      () => this.Currency.ISOCode,
                    ValueSetter:      (newValue, oldValue) => {

                                          if (newValue is null || !org.GraphDefined.Vanaheimr.Illias.Currency.TryParseISO(newValue, out var currency))
                                              return ValueSetterResponse.Rejected(null, "InvalidValue", $"'{newValue}' is no currency of ISO 4217!");

                                          this.Currency = currency;
                                          Changed?.Invoke();

                                          return ValueSetterResponse.Accepted(newValue);

                                      },
                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadWrite
                                      ),
                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.String,
                                          MaxLimit:    3
                                      ),
                    Description:      I18NString.Create("The currency of the costs the CSMS calculates, as in ISO 4217. A tariff has its own one.")
                )
            );

            #endregion

            #region The messages

            // The instances are the languages, and there is none where there is only one of them.
            foreach (var language in Languages?.Distinct(StringComparer.OrdinalIgnoreCase).ToArray() is { Length: > 0 } several ? several : [ "" ])
            {

                AddMessage(nameof(TariffFallbackMessage),        language, TariffFallbackMessage,
                           "What an EV driver reads when no tariff is known.");

                AddMessage(nameof(OfflineTariffFallbackMessage), language, OfflineTariffFallbackMessage,
                           "What an EV driver reads when no tariff is known, as the charging station is offline.");

                AddMessage(nameof(TotalCostFallbackMessage),     language, TotalCostFallbackMessage,
                           "What an EV driver reads when nobody knows the costs at the end of a transaction.");

            }

            #endregion

            #region Problem

            AddBoolean("Problem", null, () => Problem,
                       "Whether there is a tariff this charging station cannot use, or costs it cannot calculate.",
                       SupportsMonitoring: true);

            #endregion

        }

        #endregion


        #region (private) AddBoolean(...) / AddSeconds(...) / AddMessage(...)

        private void AddBoolean(String            Name,
                                String?           Instance,
                                Func<Boolean>     Get,
                                String            Description,
                                Action<Boolean>?  Set                  = null,
                                Boolean           SupportsMonitoring   = false)

            => variableConfigs.Add(
                   new VariableConfig(
                       Name:             Name,
                       ValueGetter:      () => Get() ? "true" : "false",
                       ValueSetter:      Set is not null
                                             ? (newValue, oldValue) => VariableSetters.SetBoolean(newValue, value => {
                                                                           Set(value);
                                                                           Changed?.Invoke();
                                                                       })
                                             : null,
                       Instance:         Instance,
                       Attributes:       new VariableAttribute(
                                             Mutability:  Set is not null
                                                              ? MutabilityTypes.ReadWrite
                                                              : MutabilityTypes.ReadOnly
                                         ),
                       Characteristics:  new VariableCharacteristics(
                                             DataType:            DataTypes.Boolean,
                                             SupportsMonitoring:  SupportsMonitoring
                                         ),
                       Description:      I18NString.Create(Description)
                   )
               );


        private void AddSeconds(String            Instance,
                                Int32             Min,
                                Func<TimeSpan>    Get,
                                String            Description,
                                Action<TimeSpan>  Set)

            => variableConfigs.Add(
                   new VariableConfig(
                       Name:             "Interval",
                       ValueGetter:      () => ((UInt32) Get().TotalSeconds).ToString(CultureInfo.InvariantCulture),
                       ValueSetter:      (newValue, oldValue) => VariableSetters.SetSeconds(newValue, Min, value => {
                                                                     Set(value);
                                                                     Changed?.Invoke();
                                                                 }),
                       Instance:         Instance,
                       Attributes:       new VariableAttribute(
                                             Mutability:  MutabilityTypes.ReadWrite
                                         ),
                       Characteristics:  new VariableCharacteristics(
                                             DataType:    DataTypes.Integer,
                                             Unit:        UnitsOfMeasure.TimeSpan(),
                                             MinLimit:    Min
                                         ),
                       Description:      I18NString.Create(Description)
                   )
               );


        private void AddMessage(String   Name,
                                String   Language,
                                String?  Text,
                                String   Description)
        {

            messages[(Name, Language)] = Text ?? "";

            variableConfigs.Add(
                new VariableConfig(
                    Name:             Name,
                    ValueGetter:      () => {
                                          lock (messages)
                                              return messages[(Name, Language)];
                                      },
                    ValueSetter:      (newValue, oldValue) => {

                                          if (newValue?.Length > MaxMessageLength)
                                              return ValueSetterResponse.Rejected(null, "TooLargeElement", $"A message may have {MaxMessageLength} characters!");

                                          lock (messages)
                                              messages[(Name, Language)] = newValue ?? "";

                                          Changed?.Invoke();

                                          return ValueSetterResponse.Accepted(newValue);

                                      },
                    Instance:         Language.Length > 0
                                          ? Language
                                          : null,
                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadWrite
                                      ),
                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.String,
                                          MaxLimit:    MaxMessageLength
                                      ),
                    Description:      I18NString.Create(Description)
                )
            );

        }

        #endregion

        #region TariffFallbackMessage / OfflineTariffFallbackMessage / TotalCostFallbackMessage

        /// <summary>
        /// What an EV driver reads when no tariff is known, in all languages of this station.
        /// </summary>
        public IReadOnlyList<MessageContent> TariffFallbackMessage
            => MessagesOf(nameof(TariffFallbackMessage));

        /// <summary>
        /// What an EV driver reads when no tariff is known, as the station is offline.
        /// </summary>
        public IReadOnlyList<MessageContent> OfflineTariffFallbackMessage
            => MessagesOf(nameof(OfflineTariffFallbackMessage));

        /// <summary>
        /// What an EV driver reads when nobody knows the costs at the end of a transaction.
        /// </summary>
        public IReadOnlyList<MessageContent> TotalCostFallbackMessage
            => MessagesOf(nameof(TotalCostFallbackMessage));


        private MessageContent[] MessagesOf(String Name)
        {
            lock (messages)
                return [.. messages.Where (message => message.Key.Variable == Name && message.Value.Length > 0).
                                    Select(message => new MessageContent(
                                                          message.Value,
                                                          message.Key.Language.Length > 0
                                                              ? Language_Id.Parse(message.Key.Language)
                                                              : null
                                                      )) ];
        }

        #endregion

    }

}
