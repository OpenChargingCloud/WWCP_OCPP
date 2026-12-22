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
using System.Threading.Channels;

using org.GraphDefined.Vanaheimr.CLI;
using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPPv1_6.CS;
using cloud.charging.open.protocols.OCPPv1_6.CP;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.CentralSystem.CommandLine
{

    /// <summary>
    /// Have the charge point this command line is working with subscribe to a probe name
    /// and tell when the expected record arrives: TestDNSPush of the white paper "DNS
    /// Push in Operation", section 5.3.
    /// </summary>
    /// <remarks>
    /// "testDNSPush 7f3a.push-test.ocpp.cpo.example t2", "testDNSPush probe.example t2
    /// TXT @1 120": the probe name and the record expected first, then a record
    /// type, a name server after an "@" and the timeout in seconds. The command waits
    /// for the notifications of the test - Subscribed, then Completed - until the
    /// timeout and half a minute more, and shows each as it came, in JSON; the record
    /// is changed meanwhile where the probe zone is kept.
    /// </remarks>
    /// <param name="CLI">The command line interface.</param>
    public class TestDNSPushCommand(ICentralSystemCLI CLI) : ACLICommand<ICentralSystemCLI>(CLI),
                                                                   ICLICommand
    {

        #region Data

        public static readonly String CommandName = nameof(TestDNSPushCommand)[..^7].ToLowerFirstChar();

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

            if (Arguments.Length < 3)
                return [ $"Usage: {Help()}" ];

            var rest      = Arguments.Skip(3).ToArray();
            var servers   = rest.Where(argument => argument.StartsWith('@')).ToArray();
            var numbers   = rest.Where(argument => !argument.StartsWith('@') &&  argument.All(Char.IsAsciiDigit)).ToArray();
            var types     = rest.Where(argument => !argument.StartsWith('@') && !argument.All(Char.IsAsciiDigit)).ToArray();

            if (servers.Length > 1)
                return [ $"Name one name server at most, not {String.Join(" and ", servers)}." ];

            if (types.  Length > 1)
                return [ $"Name one record type at most, not {String.Join(" and ", types)}." ];

            if (numbers.Length > 1)
                return [ $"Name one timeout at most, not {String.Join(" and ", numbers)}." ];

            UInt32? timeout = null;

            if (numbers.Length == 1)
            {

                if (!UInt32.TryParse(numbers[0], NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) || seconds < 1 || seconds > 600)
                    return [ $"The timeout is 1 to 600 seconds, not '{numbers[0]}'." ];

                timeout = seconds;

            }

            UInt32? server = null;

            if (servers.Length == 1)
            {

                if (!UInt32.TryParse(servers[0][1..], NumberStyles.None, CultureInfo.InvariantCulture, out var place) || place < 1)
                    return [ $"Name the name server by its place in dns.servers, counted from 1, not '{servers[0]}'." ];

                server = place;

            }

            var testRequestId  = Random.Shared.Next(1, Int32.MaxValue);
            var told           = Channel.CreateUnbounded<NotifyDNSPushTestResultRequest>();

            NetworkingNode.OnNotifyDNSPushTestResultRequestReceivedDelegate listener = (timestamp, sender, connection, request, cancellationToken) => {

                if (request.TestRequestId == testRequestId)
                    told.Writer.TryWrite(request);

                return Task.CompletedTask;

            };

            cli.OCPP.IN.OnNotifyDNSPushTestResultRequestReceived += listener;

            try
            {

                var response = await cli.OCPP.OUT.TestDNSPush(
                                         new TestDNSPushRequest(
                                             Destination:        sourceRoute,
                                             TestRequestId:      testRequestId,
                                             Name:               Arguments[1],
                                             Expect:             Arguments[2],
                                             Type:               types.Length == 1 ? types[0] : null,
                                             Server:            server,
                                             Timeout:            timeout.HasValue ? TimeSpan.FromSeconds(timeout.Value) : null,
                                             CancellationToken:  CancellationToken
                                         )
                                     );

                var lines = new List<String> {
                                $"{Arguments.AggregateWith(" ")} => requestId {testRequestId}, {response.Runtime.TotalMilliseconds} ms",
                                response.ToJSON().ToString(Newtonsoft.Json.Formatting.Indented)
                            };

                if (response.Status != GenericStatus.Accepted)
                    return [.. lines];

                using var waiting = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken);
                waiting.CancelAfter(TimeSpan.FromSeconds((timeout ?? 60) + 30));

                try
                {
                    while (true)
                    {

                        var notification = await told.Reader.ReadAsync(waiting.Token);

                        lines.Add(notification.ToJSON().ToString(Newtonsoft.Json.Formatting.Indented));

                        if (notification.Stage == "Completed")
                            break;

                    }
                }
                catch (OperationCanceledException)
                {
                    lines.Add("No more notifications within the timeout and half a minute.");
                }

                return [.. lines];

            }
            finally
            {
                cli.OCPP.IN.OnNotifyDNSPushTestResultRequestReceived -= listener;
            }

        }

        #endregion

        #region Help()

        public override String Help()

            => $"{CommandName} <name> <expect> [<record type>] [@<n>] [<timeout s>] - have the charge point subscribe to a probe name " +
                "and tell when the expected record arrives; waits for the notifications of the test and shows them";

        #endregion

    }

}
