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
using System.Globalization;

using org.GraphDefined.Vanaheimr.Illias;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// One variable of a logical controller as a white paper defines it - the
    /// DNS controllers of Secure DNS, say: its type, its limits, its values,
    /// and whether a CSMS may write it.
    /// </summary>
    /// <param name="Name">The name of the variable.</param>
    /// <param name="DataType">Its data type.</param>
    /// <param name="Description">What it says.</param>
    /// <param name="MinLimit">The least value, for a number.</param>
    /// <param name="MaxLimit">The greatest value of a number, or the most characters of a string.</param>
    /// <param name="ValuesList">The values of an OptionList.</param>
    /// <param name="InSeconds">Whether it is a number of seconds.</param>
    /// <param name="Writable">Whether the paper lets a CSMS write it.</param>
    /// <param name="MayBeEmpty">Whether "" is a value it may be set to: an unused slot, or the default.</param>
    /// <param name="MaxItems">The most entries of a comma separated list.</param>
    /// <param name="WriteOnly">Whether it is written and never read out: a password, a shared secret.</param>
    /// <param name="Unit">Its unit, where it is a measured quantity: W, Wh; seconds are said by InSeconds.</param>
    internal sealed record ControllerVariable(String                Name,
                                       DataTypes             DataType,
                                       String                Description,
                                       Decimal?              MinLimit     = null,
                                       Decimal?              MaxLimit     = null,
                                       IEnumerable<String>?  ValuesList   = null,
                                       Boolean               InSeconds    = false,
                                       Boolean               Writable     = false,
                                       Boolean               MayBeEmpty   = false,
                                       Int32?                MaxItems     = null,
                                       Boolean               WriteOnly    = false,
                                       UnitsOfMeasure?       Unit         = null)
    {

        #region ValuesOf(Supported)

        /// <summary>
        /// The values of the paper, in its order and as it spells them - only
        /// those among the given ones, where a source supports fewer.
        /// </summary>
        /// <remarks>
        /// The paper of Secure Time Synchronization asks for this of Mode: "The
        /// valuesList shall list only what the charging station supports." A
        /// value the paper does not have stays out, whatever a source says.
        /// </remarks>
        /// <param name="Supported">The values a source supports, in any order and in any case; null for every value of the paper.</param>
        public IReadOnlyList<String>? ValuesOf(IEnumerable<String>? Supported)
        {

            if (ValuesList is null)
                return null;

            if (Supported is null)
                return [.. ValuesList];

            var supported = new HashSet<String>(Supported, StringComparer.OrdinalIgnoreCase);

            return [.. ValuesList.Where(supported.Contains)];

        }

        #endregion

        #region ToVariableConfig(Value, Writes, Instance = null, Monitored = false, Supported = null)

        /// <summary>
        /// This variable, reading its value from the given getter.
        /// </summary>
        /// <remarks>
        /// Read-write only where the paper allows it and the source writes it:
        /// a CSMS is told "ReadOnly" rather than having a change accepted that
        /// nothing puts into effect. A written value goes to the source of the
        /// controller, not to a setter of the variable.
        /// </remarks>
        /// <param name="Value">Where its value comes from, at every read.</param>
        /// <param name="Writes">Whether the source writes it.</param>
        /// <param name="Instance">The instance of the variable, for one that has several: ClockCtrlr's NtpServerUri, say.</param>
        /// <param name="Monitored">Whether a CSMS may set a monitor on it - see VariableMonitors.</param>
        /// <param name="Supported">The values of the paper the source supports, where it supports fewer: the valuesList lists only these - see <see cref="ValuesOf"/>.</param>
        public VariableConfig ToVariableConfig(Func<String?>         Value,
                                               Boolean               Writes,
                                               String?               Instance    = null,
                                               Boolean               Monitored   = false,
                                               IEnumerable<String>?  Supported   = null)

            => new (
                   Name:             Name,
                   ValueGetter:      Value,
                   Instance:         Instance,
                   Attributes:       new VariableAttribute(
                                         Mutability:  Writable && Writes
                                                          ? WriteOnly
                                                                ? MutabilityTypes.WriteOnly
                                                                : MutabilityTypes.ReadWrite
                                                          : MutabilityTypes.ReadOnly
                                     ),
                   Characteristics:  new VariableCharacteristics(
                                         DataType:            DataType,
                                         SupportsMonitoring:  Monitored,
                                         Unit:                InSeconds ? UnitsOfMeasure.TimeSpan() : Unit,
                                         MinLimit:            MinLimit,
                                         MaxLimit:            MaxLimit,
                                         ValuesList:          ValuesOf(Supported)
                                     ),
                   Description:      I18NString.Create(Description)
               );

        #endregion

        #region TryCheck(Value, Where, out Refusal)

        /// <summary>
        /// Whether the given value is one this variable can be set to by what the
        /// paper says of it alone - its type, its limits, its values - or why
        /// not, as a SetVariables result says it.
        /// </summary>
        /// <remarks>
        /// Whether it fits the rest of the configuration is not asked here:
        /// that is for whoever puts it into effect.
        /// </remarks>
        /// <param name="Value">The value as it was sent.</param>
        /// <param name="Where">The variable as a sentence names it: "DNSServerController[2].Port".</param>
        /// <param name="Refusal">Why the value cannot be set.</param>
        public Boolean TryCheck(String?                               Value,
                                String                                Where,
                                [NotNullWhen(false)] out StatusInfo?  Refusal)

            => TryCheck(Value, Where, null, out Refusal);

        #endregion

        #region TryCheck(Value, Where, Supported, out Refusal)

        /// <summary>
        /// Whether the given value is one this variable can be set to by what the
        /// paper says of it and by the values a source supports of it, or why
        /// not, as a SetVariables result says it.
        /// </summary>
        /// <remarks>
        /// A value of the paper that the source does not support is refused as
        /// one the paper does not have: the valuesList a CSMS reads lists
        /// neither - see <see cref="ValuesOf"/>.
        /// </remarks>
        /// <param name="Value">The value as it was sent.</param>
        /// <param name="Where">The variable as a sentence names it: "NTPClientController[ptb1].Mode".</param>
        /// <param name="Supported">The values of the paper the source supports, where it supports fewer; null for every one.</param>
        /// <param name="Refusal">Why the value cannot be set.</param>
        public Boolean TryCheck(String?                               Value,
                                String                                Where,
                                IEnumerable<String>?                  Supported,
                                [NotNullWhen(false)] out StatusInfo?  Refusal)
        {

            Refusal     = null;
            var value   = Value ?? "";
            var values  = ValuesOf(Supported) ?? [];

            if (value.Length == 0)
            {

                if (MayBeEmpty || DataType == DataTypes.String)
                    return true;

                Refusal = new StatusInfo("InvalidValue", $"'{Where}' must not be empty!");
                return false;

            }

            switch (DataType)
            {

                case DataTypes.Boolean:
                    if (!String.Equals(value, "true",  StringComparison.OrdinalIgnoreCase) &&
                        !String.Equals(value, "false", StringComparison.OrdinalIgnoreCase))
                        Refusal = new StatusInfo("InvalidValue", $"'{Where}' is true or false, not \"{value}\"!");
                    break;

                case DataTypes.Integer:
                    if (!Int64.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var integer))
                        Refusal = new StatusInfo("InvalidValue", $"'{Where}' is a whole number, not \"{value}\"!");
                    else
                        Refusal = OutOfRange(integer, Where);
                    break;

                case DataTypes.Decimal:
                    if (!Decimal.TryParse(value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number))
                        Refusal = new StatusInfo("InvalidValue", $"'{Where}' is a number, not \"{value}\"!");
                    else
                        Refusal = OutOfRange(number, Where);
                    break;

                case DataTypes.OptionList:
                    if (!values.Contains(value, StringComparer.OrdinalIgnoreCase))
                        Refusal = new StatusInfo("InvalidValue", Unsupported(value) ?? $"'{Where}' is {(values.Count == 1 ? values[0] : $"one of {String.Join(", ", values)}")}, not \"{value}\"!");
                    break;

                // Several of the values, comma separated: in an order that
                // matters, or in none.
                case DataTypes.SequenceList:
                case DataTypes.MemberList:
                    if (value.Split(',', StringSplitOptions.TrimEntries).FirstOrDefault(member => !values.Contains(member, StringComparer.OrdinalIgnoreCase)) is String stranger)
                        Refusal = new StatusInfo("InvalidValue", Unsupported(stranger) ?? $"'{Where}' is a list of {String.Join(", ", values)}, and \"{stranger}\" is none of them!");
                    break;

                case DataTypes.String:
                    if (MaxLimit.HasValue && value.Length > MaxLimit.Value)
                        Refusal = new StatusInfo("ValueOutOfRange", $"'{Where}' takes at most {MaxLimit.Value} characters!");
                    else if (MaxItems.HasValue && value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Length > MaxItems.Value)
                        Refusal = new StatusInfo("ValueOutOfRange", $"'{Where}' takes at most {MaxItems.Value} entries!");
                    break;

                // A moment as OCPP writes one, RFC 3339: a date, a "T" and a
                // time - not whatever a culture would read as a date.
                case DataTypes.DateTime:
                    if (!value.Contains('T', StringComparison.OrdinalIgnoreCase) ||
                        !DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out _))
                        Refusal = new StatusInfo("InvalidValue", $"'{Where}' is a date and a time, such as \"2027-03-28T01:00:00Z\", not \"{value}\"!");
                    break;

                default:
                    Refusal = new StatusInfo("InvalidValue", $"'{Where}' cannot be set!");
                    break;

            }

            return Refusal is null;

            // A value of the paper that the source does not support: said so,
            // with what it does support.
            String? Unsupported(String Member)

                => (ValuesList ?? []).FirstOrDefault(paperValue => String.Equals(paperValue, Member, StringComparison.OrdinalIgnoreCase)) is String known

                       ? $"'{Where}' takes {(values.Count > 0 ? String.Join(", ", values) : "none of the paper's values")} here: \"{known}\" is not supported!"

                       : null;

        }

        #endregion

        #region (static) TryCheck(Variables, Component, Variable, Value, out Refusal)

        /// <summary>
        /// Whether the named variable of the given ones can be set to the given
        /// value by what the paper says of it alone, or why not - "NotFound"
        /// where the component has no such variable.
        /// </summary>
        /// <param name="Variables">The variables of a controller.</param>
        /// <param name="Component">The name of the controller, for the sentence.</param>
        /// <param name="Variable">The name of the variable, in any case.</param>
        /// <param name="Value">The value as it was sent.</param>
        /// <param name="Refusal">Why the value cannot be set.</param>
        public static Boolean TryCheck(IEnumerable<ControllerVariable>       Variables,
                                       String                                Component,
                                       String                                Variable,
                                       String?                               Value,
                                       [NotNullWhen(false)] out StatusInfo?  Refusal)

            => TryCheck(Variables, Component, Variable, Value, null, out Refusal);

        #endregion

        #region (static) TryCheck(Variables, Component, Variable, Value, SupportedOf, out Refusal)

        /// <summary>
        /// Whether the named variable of the given ones can be set to the given
        /// value by what the paper says of it and by the values a source
        /// supports of it, or why not - "NotFound" where the component has no
        /// such variable.
        /// </summary>
        /// <param name="Variables">The variables of a controller.</param>
        /// <param name="Component">The name of the controller, for the sentence.</param>
        /// <param name="Variable">The name of the variable, in any case.</param>
        /// <param name="Value">The value as it was sent.</param>
        /// <param name="SupportedOf">The values of the paper a source supports of a variable, by its name as the paper spells it: null for every one.</param>
        /// <param name="Refusal">Why the value cannot be set.</param>
        public static Boolean TryCheck(IEnumerable<ControllerVariable>       Variables,
                                       String                                Component,
                                       String                                Variable,
                                       String?                               Value,
                                       Func<String, IEnumerable<String>?>?   SupportedOf,
                                       [NotNullWhen(false)] out StatusInfo?  Refusal)
        {

            var variable = Variables.FirstOrDefault(variable => String.Equals(variable.Name, Variable, StringComparison.OrdinalIgnoreCase));

            if (variable is null)
            {
                Refusal = new StatusInfo("NotFound", $"Unknown variable '{Variable}' of component '{Component}'!");
                return false;
            }

            return variable.TryCheck(Value, $"{Component}.{variable.Name}", SupportedOf?.Invoke(variable.Name), out Refusal);

        }

        #endregion

        #region (private) OutOfRange(Number, Where)

        private StatusInfo? OutOfRange(Decimal  Number,
                                       String   Where)

            => (MinLimit.HasValue && Number < MinLimit.Value) ||
               (MaxLimit.HasValue && Number > MaxLimit.Value)

                   ? new StatusInfo(
                         "ValueOutOfRange",
                         MinLimit.HasValue && MaxLimit.HasValue
                             ? $"'{Where}' is from {MinLimit.Value.ToString(CultureInfo.InvariantCulture)} to {MaxLimit.Value.ToString(CultureInfo.InvariantCulture)}!"
                             : MinLimit.HasValue
                                   ? $"'{Where}' is at least {MinLimit.Value.ToString(CultureInfo.InvariantCulture)}!"
                                   : $"'{Where}' is at most {MaxLimit!.Value.ToString(CultureInfo.InvariantCulture)}!"
                     )

                   : null;

        #endregion

    }

}
