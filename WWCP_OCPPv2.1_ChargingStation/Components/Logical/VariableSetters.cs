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

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// How the variables of the components take a new value: when it can not be one, nothing changes,
    /// and the answer says why.
    /// </summary>
    internal static class VariableSetters
    {

        /// <summary>
        /// Set an integer within its limits.
        /// </summary>
        internal static ValueSetterResponse SetInteger(String?        NewValue,
                                                       Int64          Min,
                                                       Int64          Max,
                                                       Action<Int64>  Set)
        {

            if (!Int64.TryParse(NewValue, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value))
                return ValueSetterResponse.Rejected(null, "InvalidValue", $"'{NewValue}' is not an integer!");

            if (value < Min || value > Max)
                return ValueSetterResponse.Rejected(null, "ValueOutOfRange", $"The value must be between {Min} and {Max}!");

            Set(value);

            return ValueSetterResponse.Accepted(value.ToString(CultureInfo.InvariantCulture));

        }

        /// <summary>
        /// Set a time span given in seconds. A timer waits for Int32.MaxValue milliseconds at most.
        /// </summary>
        internal static ValueSetterResponse SetSeconds(String?           NewValue,
                                                       Int64             Min,
                                                       Action<TimeSpan>  Set)

            => SetInteger(
                   NewValue,
                   Min,
                   Int32.MaxValue / 1000,
                   value => Set(TimeSpan.FromSeconds(value))
               );

        /// <summary>
        /// Set a boolean, which is "true" or "false" and nothing else.
        /// </summary>
        internal static ValueSetterResponse SetBoolean(String?          NewValue,
                                                       Action<Boolean>  Set)
        {

            if (NewValue is not ("true" or "false"))
                return ValueSetterResponse.Rejected(null, "InvalidValue", $"'{NewValue}' is neither 'true' nor 'false'!");

            Set(NewValue == "true");

            return ValueSetterResponse.Accepted(NewValue);

        }

        /// <summary>
        /// Set a comma separated list of measurands, which may be empty.
        /// </summary>
        internal static ValueSetterResponse SetMeasurands(String?                         NewValue,
                                                          IEnumerable<Measurand>          Supported,
                                                          Action<IEnumerable<Measurand>>  Set)
        {

            var measurands = new List<Measurand>();

            foreach (var text in (NewValue ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {

                var measurand = Supported.Where(supported => String.Equals(supported.ToString(), text, StringComparison.Ordinal)).ToArray();

                if (measurand.Length == 0)
                    return ValueSetterResponse.Rejected(null, "InvalidValue", $"'{text}' is not measured here!");

                if (!measurands.Contains(measurand[0]))
                    measurands.Add(measurand[0]);

            }

            Set(measurands);

            return ValueSetterResponse.Accepted(String.Join(",", measurands));

        }

    }

}
