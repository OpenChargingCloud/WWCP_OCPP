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

using org.GraphDefined.Vanaheimr.CLI;
using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPPv1_6.CS;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.CentralSystem.CommandLine
{

    /// <summary>
    /// Have the charge point this command line is working with send one Modbus
    /// request to the meter of an EVSE, as it talks to it, or signed in as
    /// somebody else: QueryModbus of the white paper "QueryModbus".
    /// </summary>
    /// <remarks>
    /// "queryModbus 1 3 40000 2" reads the SunSpec marker of the meter of EVSE 1,
    /// "queryModbus 1 6 40094 1 as 3f2a9c1d0b7e6a55" writes a register signed in
    /// with another TLS identity, "queryModbus 2 3 40000 2 ephemeral new timeout 10"
    /// signs in with a secret nobody gave the meter, on a connection of its own.
    /// After the address come the count, for a read (functions 3 and 4), or the
    /// values, for a write - in decimal or as 0x...; nothing is checked here
    /// that the charge point checks itself, so that whoever tests it sees how it
    /// answers. The answer is the response as it came, in JSON, for whoever
    /// looks for a fault - a person, or an agent that reads it.
    /// </remarks>
    /// <param name="CLI">The command line interface.</param>
    public class QueryModbusCommand(ICentralSystemCLI CLI) : ACLICommand<ICentralSystemCLI>(CLI),
                                                             ICLICommand
    {

        #region Data

        public static readonly String CommandName = nameof(QueryModbusCommand)[..^7].ToLowerFirstChar();

        #endregion

        #region Suggest(Arguments)

        public override IEnumerable<SuggestionResponse> Suggest(String[] Arguments)
        {

            // No suggestions without a defined RemoteSystemId and matching OCPP version!
            if (!cli.RemoteSystemIdIsSet() ||
                 cli.GetRemoteSystemOCPPVersion() != DefaultStrings.OCPPv1_6)
            {
                return [];
            }

            if (Arguments.Length == 1)
            {

                if (CommandName.Equals    (Arguments[0], StringComparison.OrdinalIgnoreCase))
                    return [ SuggestionResponse.CommandHelp(Help()) ];

                if (CommandName.StartsWith(Arguments[0], StringComparison.OrdinalIgnoreCase))
                    return [ SuggestionResponse.CommandCompleted(CommandName) ];

            }

            return [];

        }

        #endregion

        #region Execute(Arguments, CancellationToken)

        public override async Task<String[]> Execute(String[]           Arguments,
                                                     CancellationToken  CancellationToken)
        {

            // No execution without a defined RemoteSystemId!
            var sourceRoute = cli.GetRemoteSystemSourceRoute();
            if (sourceRoute is null)
                return [];

            if (Arguments.Length < 4)
                return [ $"Usage: {Help()}" ];

            // The meter of an EVSE by the EVSE's number, or a meter by its id:
            // "meter:grid-1".
            UInt32? evse  = null;
            String? meter = null;

            if (Arguments[1].StartsWith("meter:", StringComparison.OrdinalIgnoreCase))
            {
                meter = Arguments[1]["meter:".Length..];
                if (meter.Length == 0)
                    return [ "'meter:' takes the id of a meter, e.g. 'meter:grid-1'." ];
            }
            else if (UInt32.TryParse(Arguments[1], NumberStyles.None, CultureInfo.InvariantCulture, out var evseNumber))
                evse = evseNumber;
            else
                return [ $"'{Arguments[1]}' is neither an EVSE nor 'meter:' and the id of a meter." ];

            if (!TryParseNumber(Arguments[2], out var function))
                return [ $"'{Arguments[2]}' is no Modbus function." ];

            if (!TryParseNumber(Arguments[3], out var address))
                return [ $"'{Arguments[3]}' is no register address." ];

            #region The numbers after the address: the count of a read, the values of a write

            var numbers = new List<Int64>();
            var index   = 4;

            while (index < Arguments.Length && TryParseNumber(Arguments[index], out var number))
            {
                numbers.Add(number);
                index++;
            }

            // A read takes a count, anything else values: more than one number
            // for a read is sent all the same, and the station refuses it with
            // InvalidRequest, which is what somebody testing it wants to see.
            Int64?       count   = null;
            List<Int64>  values  = [];

            if (function is 3 or 4 && numbers.Count > 0)
            {
                count   = numbers[0];
                values  = numbers.Skip(1).ToList();
            }
            else
                values  = numbers;

            #endregion

            #region The options

            Int64?     unit           = null;
            String?    identity       = null;
            String?    credentials    = null;
            Boolean?   newConnection  = null;
            TimeSpan?  timeout        = null;

            while (index < Arguments.Length)
            {

                var option = Arguments[index++].ToLowerInvariant();

                switch (option)
                {

                    case "unit":
                        if (index >= Arguments.Length || !TryParseNumber(Arguments[index++], out var unitNumber))
                            return [ "'unit' takes the unit address, e.g. 'unit 1'." ];
                        unit = unitNumber;
                        break;

                    case "as":
                        if (index >= Arguments.Length)
                            return [ "'as' takes the id of a TLS identity, e.g. 'as 3f2a9c1d0b7e6a55'." ];
                        identity = Arguments[index++];
                        break;

                    case "ephemeral":
                        credentials = "Ephemeral";
                        break;

                    case "none":
                        credentials = "None";
                        break;

                    case "new":
                        newConnection = true;
                        break;

                    case "timeout":
                        if (index >= Arguments.Length ||
                            !UInt32.TryParse(Arguments[index++], NumberStyles.None, CultureInfo.InvariantCulture, out var seconds))
                        {
                            return [ "'timeout' takes a number of seconds, e.g. 'timeout 10'." ];
                        }
                        timeout = TimeSpan.FromSeconds(seconds);
                        break;

                    default:
                        return [ $"'{Arguments[index - 1]}' is neither a number nor one of unit, as, ephemeral, none, new and timeout.",
                                 $"Usage: {Help()}" ];

                }

            }

            if (identity is not null && credentials is not null)
                return [ $"Sign in either as an identity or {credentials.ToLowerInvariant()}, not both." ];

            #endregion

            var response = await cli.OCPP.OUT.QueryModbus(
                                     new QueryModbusRequest(
                                         Destination:        sourceRoute,
                                         EVSE:               evse,
                                         Function:           function,
                                         Address:            address,
                                         Count:              count,
                                         Values:             values,
                                         Unit:               unit,
                                         Identity:           identity,
                                         Credentials:        credentials,
                                         NewConnection:      newConnection,
                                         QueryTimeout:       timeout,
                                         Meter:              meter,
                                         // Twice the timeout, and time for a name to resolve.
                                         RequestTimeout:     TimeSpan.FromTicks(Math.Max(cli.OCPP.DefaultRequestTimeout.Ticks,
                                                                                         (2 * (timeout ?? TimeSpan.FromSeconds(5)) + TimeSpan.FromSeconds(5)).Ticks)),
                                         CancellationToken:  CancellationToken
                                     )
                                 );

            return [
                $"{Arguments.AggregateWith(" ")} => {response.Runtime.TotalMilliseconds} ms",
                response.ToJSON().ToString(Newtonsoft.Json.Formatting.Indented)
            ];

        }

        #endregion

        #region (private static) TryParseNumber(Text, out Number)

        /// <summary>
        /// A whole number, in decimal or as 0x... - registers are often written
        /// in hexadecimal.
        /// </summary>
        private static Boolean TryParseNumber(String Text, out Int64 Number)

            => Text.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                   ? Int64.TryParse(Text[2..], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out Number)
                   : Int64.TryParse(Text,      NumberStyles.AllowLeadingSign,  CultureInfo.InvariantCulture, out Number);

        #endregion

        #region Help()

        public override String Help()

            => $"{CommandName} (<evse> | meter:<id>) <function> <address> (<count> | <value> ...) [unit <n>] [as <identity> | ephemeral | none] [new] [timeout <seconds>] - " +
                "have the charge point send one Modbus request (3, 4, 6 or 16) to the meter of an EVSE, by n of its configuration keys meters.<n>, or to a meter by its id, as it talks to it or signed in otherwise";

        #endregion

    }

}
