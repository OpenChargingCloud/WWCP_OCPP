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
using cloud.charging.open.protocols.OCPPv1_6.CP;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.CentralSystem.CommandLine
{

    /// <summary>
    /// Ask the charge point this command line is working with what it holds at its name
    /// servers, which of its connections follow DNS changes and, of a Local Controller,
    /// what it holds upstream for its stations: GetDNSSubscriptions of the white paper
    /// "DNS Push in Operation", section 5.2.
    /// </summary>
    /// <remarks>
    /// "getDNSSubscriptions", "getDNSSubscriptions @1 csms.cpo.example records": a name
    /// server after an "@", a name, and "records" for the records held. The answer
    /// is the response as it came, in JSON.
    /// </remarks>
    /// <param name="CLI">The command line interface.</param>
    public class GetDNSSubscriptionsCommand(ICentralSystemCLI CLI) : ACLICommand<ICentralSystemCLI>(CLI),
                                                                           ICLICommand
    {

        #region Data

        public static readonly String CommandName = nameof(GetDNSSubscriptionsCommand)[..^7].ToLowerFirstChar();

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

            var rest     = Arguments.Skip(1).ToArray();
            var servers  = rest.Where(argument => argument.StartsWith('@')).ToArray();
            var records  = rest.Any  (argument => argument.Equals("records", StringComparison.OrdinalIgnoreCase));
            var names    = rest.Where(argument => !argument.StartsWith('@') && !argument.Equals("records", StringComparison.OrdinalIgnoreCase)).ToArray();

            if (servers.Length > 1)
                return [ $"Name one name server at most, not {String.Join(" and ", servers)}." ];

            if (names.Length > 1)
                return [ $"Name one name at most, not {String.Join(" and ", names)}." ];

            UInt32? server = null;

            if (servers.Length == 1)
            {

                if (!UInt32.TryParse(servers[0][1..], NumberStyles.None, CultureInfo.InvariantCulture, out var place) || place < 1)
                    return [ $"Name the name server by its place in dns.servers, counted from 1, not '{servers[0]}'." ];

                server = place;

            }

            var response = await cli.OCPP.OUT.GetDNSSubscriptions(
                                     new GetDNSSubscriptionsRequest(
                                         Destination:        sourceRoute,
                                         Server:            server,
                                         Name:               names.Length == 1 ? names[0] : null,
                                         IncludeRecords:     records ? true : null,
                                         CancellationToken:  CancellationToken
                                     )
                                 );

            return [
                $"{Arguments.AggregateWith(" ")} => {response.Runtime.TotalMilliseconds} ms",
                response.ToJSON().ToString(Newtonsoft.Json.Formatting.Indented)
            ];

        }

        #endregion

        #region Help()

        public override String Help()

            => $"{CommandName} [@<n>] [<name>] [records] - what the charge point holds at its name servers (the n-th of its configuration key dns.servers), " +
                "which of its connections follow DNS changes, and what a Local Controller holds upstream for its stations";

        #endregion

    }

}
