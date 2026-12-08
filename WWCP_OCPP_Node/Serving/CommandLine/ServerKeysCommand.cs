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

using org.GraphDefined.Vanaheimr.CLI;
using org.GraphDefined.Vanaheimr.Hermod;

using cloud.charging.open.protocols.WWCP.Node.Web;
using cloud.charging.open.protocols.WWCP.Node.Certificates;
using cloud.charging.open.protocols.WWCP.Node.CommandLine;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node.Serving.CommandLine
{

    /// <summary>
    /// The TLS server keys of the charging station port and their key pins:
    /// shown, made, and given a start and an end - on every node that serves
    /// charging stations.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The port holds one or more keys, each valid from its start until its
    /// end, and presents the newest one already valid; nothing switches by
    /// itself (Achim, 2026-12-07; Key Pins Specification, section 9).
    /// serverKeys lists the key presented, the key pins the charging stations
    /// are to have, and every key with its start and end; serverKeys create
    /// [&lt;algorithm&gt;] [from &lt;time&gt;] [until &lt;time&gt;] makes a key
    /// beside the others; serverKeys window &lt;key&gt; [from &lt;time&gt;|-]
    /// [until &lt;time&gt;|-] gives one another start or end. serverKeys next
    /// and serverKeys switch are the calls of the model before: a key without
    /// a start yet, and its start now.
    /// </para>
    /// <para>
    /// The keys are the server keys of the listener "ocpp" in the node's
    /// certificate store - the same ones the Server identities page and
    /// /v1/certificates/serverKeys/ocpp show and change.
    /// </para>
    /// <para>
    /// What the web interface asks of the same account is asked here: reading
    /// the certificates to list, changing them for the rest. The console may do
    /// everything. The node is named as it names itself: "this local
    /// controller", "this gateway".
    /// </para>
    /// <para>
    /// Not found by its type: the command line of each kind of node that serves
    /// charging stations registers it with RegisterCommands, as stationPins.
    /// Registered twice - or beside a copy of a kind's own of the same name -
    /// it would be run by neither.
    /// </para>
    /// </remarks>
    public class ServerKeysCommand : ACLICommand<NodeCLI>,
                                     ICLICommand
    {

        #region Data

        /// <summary>
        /// The name this is typed as.
        /// </summary>
        public const String CommandName = "serverKeys";

        /// <summary>
        /// The node whose charging station port this is.
        /// </summary>
        private readonly OCPPServingNode node;

        #endregion

        #region Constructor(s)

        /// <summary>
        /// The command for the given command line, whose node serves charging
        /// stations.
        /// </summary>
        /// <param name="CLI">The command line, of a node that serves charging stations.</param>
        public ServerKeysCommand(NodeCLI CLI)

            : base(CLI)

        {

            this.node = CLI.Node as OCPPServingNode
                            ?? throw new ArgumentException($"The {CLI.Node.Kind.Name} of this command line serves no charging stations.", nameof(CLI));

        }

        #endregion


        #region Suggest(Arguments)

        public override IEnumerable<SuggestionResponse> Suggest(String[] Arguments)
        {

            if (Arguments.Length == 1)
                return CommandName.StartsWith(Arguments[0], StringComparison.OrdinalIgnoreCase)
                           ? [ SuggestionResponse.CommandCompleted(CommandName) ]
                           : [];

            return [];

        }

        #endregion

        #region Execute(Arguments, CancellationToken)

        public override Task<String[]> Execute(String[]           Arguments,
                                               CancellationToken  CancellationToken)
        {

            var rest  = Arguments.Skip(1).ToArray();
            var verb  = rest.Length == 0 ? "list" : rest[0].ToLowerInvariant();

            var needs = verb == "list"
                            ? Permission.Read(NodeResources.Certificates)
                            : Permission.Edit(NodeResources.Certificates);

            if (!cli.MayDo(needs, CommandName, out var refused))
                return Task.FromResult<String[]>([ refused ]);

            return Task.FromResult(
                       verb switch {
                           "list"   when rest.Length <= 1  => Listed(),
                           "create"                        => Create(rest[1..]),
                           "window" when rest.Length >= 3  => Window(rest[1], rest[2..]),
                           "next"   when rest.Length <= 2  => CreateNext(rest.ElementAtOrDefault(1)),
                           "switch" when rest.Length == 1  => Switch(),
                           _                               => [ $"Usage: {Help()}" ]
                       }
                   );

        }

        #endregion

        #region Help()

        public override String Help()

            => $"{CommandName} [list | create [<algorithm>] [from <time>] [until <time>] | window <key> [from <time>|-] [until <time>|-] | next [<algorithm>] | switch]" +
                " - the keys the charging stations pin, each valid from its start until its end; the newest valid one is presented";

        #endregion


        #region (private) Listed()

        private String[] Listed()
        {

            var store      = node.Certificates;
            var keys       = store.ServerKeys(OCPPServingNode.StationListener);
            var presented  = store.PresentedServerKey(OCPPServingNode.StationListener);
            var pinned     = store.PinnedServerKeys(OCPPServingNode.StationListener);
            var shown      = node.StationCertificate?.Choose();
            var now        = store.Clock.GetUtcNow();
            var lines      = new List<String>();

            if (keys.Count == 0)
            {

                // No server key: the port may present a certificate an
                // authority issued for a key made here, which is no key the
                // stations pin but a key all the same.
                if (shown is not null)
                    lines.Add($"key pin       {shown.Entry.KeyPin?.ToHex() ?? "?"}  {shown.Entry.Id}, {shown.Entry.KeyAlgorithm}, '{shown.Entry.Label}', " +
                              $"in the certificate an authority issued for it, until {shown.Entry.NotAfter:yyyy-MM-dd}" +
                              (shown.IsKeptOn ? " - not valid, and presented all the same: nothing else is" : ""));

                else
                    lines.Add("No key is presented to the charging stations. 'serverKeys create' makes one for them to pin.");

                return [ .. lines ];

            }

            if (presented is not null)
            {

                lines.Add($"key pin       {presented.KeyPin.ToHex()}  {presented.Id}, presented, " +
                          (shown is { IsCarrier: false } && shown.Key?.KeyPin == presented.KeyPin
                               ? "in the certificate an authority issued for it"
                               : "in its carrier certificate") +
                          (presented.HasEndedAt(now) ? " - its end has passed, and no key is valid" : ""));

                if (!node.OCPPServerTLS)
                    lines.Add("              The charging station port is not encrypted, so it presents no key; it is from the next start.");

            }

            else
                lines.Add("No key is valid now, and none is presented.");

            lines.Add($"key pins for the charging stations: {(pinned.Count > 0 ? String.Join(", ", pinned.Select(key => key.Id)) : "none")}");

            lines.Add("keys:");

            lines.AddRange(keys.Select(key => {

                               var state  = key.KeyPin == presented?.KeyPin ? "presented"
                                          : key.IsValidAt(now)               ? "valid"
                                          : key.HasNotBegunAt(now)           ? "ahead"
                                          :                                    "ended";

                               var issued = store.IssuedFor(key).FirstOrDefault();

                               return $"  {key.Id}  {state,-9}  {key.Algorithm}  key pin {key.KeyPin.ToHex()}  made {key.CreatedAt.ToLocalTime():yyyy-MM-dd HH:mm}, " +
                                      $"{WindowText(key)}" +
                                      (issued is not null ? $", certificate until {issued.NotAfter:yyyy-MM-dd}" : "");

                           }));

            return [ .. lines ];

        }

        /// <summary>
        /// A key's start and end as the command line says them, in local time.
        /// </summary>
        private static String WindowText(ServerKey Key)

            => (Key.HasNoStartYet        ? "no start yet"
                : Key.ValidFrom.HasValue ? $"from {Key.ValidFrom.Value.ToLocalTime():yyyy-MM-dd HH:mm}"
                                         : "from when it was made") +
               (Key.ValidUntil.HasValue  ? $" until {Key.ValidUntil.Value.ToLocalTime():yyyy-MM-dd HH:mm}"
                                         : ", no end");

        #endregion

        #region (private) TryWindow(Words, out ValidFrom, out ValidUntil, out SetFrom, out SetUntil, out Algorithm, out Error)

        /// <summary>
        /// "from &lt;time&gt;" and "until &lt;time&gt;" - "-" for none - and, where
        /// one is allowed, an algorithm before them.
        /// </summary>
        private static Boolean TryWindow(String[]             Words,
                                         Boolean              AlgorithmAllowed,
                                         out String?          Algorithm,
                                         out Boolean          SetFrom,
                                         out DateTimeOffset?  ValidFrom,
                                         out Boolean          SetUntil,
                                         out DateTimeOffset?  ValidUntil,
                                         out String?          Error)
        {

            Algorithm   = null;
            SetFrom     = false;
            ValidFrom   = null;
            SetUntil    = false;
            ValidUntil  = null;
            Error       = null;

            var i = 0;

            if (AlgorithmAllowed && Words.Length > 0 && Words[0] is not ("from" or "until"))
                Algorithm = Words[i++];

            while (i < Words.Length)
            {

                var word = Words[i].ToLowerInvariant();

                if (word is not ("from" or "until") || i + 1 >= Words.Length)
                {
                    Error = $"'{Words[i]}' is neither 'from <time>' nor 'until <time>'.";
                    return false;
                }

                DateTimeOffset? moment = null;
                var text = Words[i + 1];

                if (text != "-")
                {

                    if (String.Equals(text, "now", StringComparison.OrdinalIgnoreCase))
                        moment = DateTimeOffset.UtcNow;

                    else if (DateTimeOffset.TryParse(text,
                                                     System.Globalization.CultureInfo.InvariantCulture,
                                                     System.Globalization.DateTimeStyles.AssumeLocal |
                                                     System.Globalization.DateTimeStyles.AdjustToUniversal,
                                                     out var parsed))
                        moment = parsed;

                    else
                    {
                        Error = $"'{text}' is no time: e.g. 2027-01-01T10:00 (local time), 2027-01-01T09:00Z, now, or - for none.";
                        return false;
                    }

                }

                if (word == "from")
                {
                    SetFrom    = true;
                    ValidFrom  = moment;
                }
                else
                {
                    SetUntil   = true;
                    ValidUntil = moment;
                }

                i += 2;

            }

            return true;

        }

        #endregion

        #region (private) Create(Words) / CreateNext(Algorithm)

        private String[] Create(String[] Words)
        {

            if (!TryWindow(Words, true, out var algorithm, out _, out var validFrom, out _, out var validUntil, out var wrong))
                return [ wrong!, $"Usage: {Help()}" ];

            if (!node.Certificates.TryCreateServerKey(OCPPServingNode.StationListener, algorithm, validFrom, validUntil, out var key, out var error, out _))
                return [ $"No key was made: {error}" ];

            var presented = node.Certificates.PresentedServerKey(OCPPServingNode.StationListener)?.KeyPin == key.KeyPin;

            cli.Node.Log.Notice(
                $"{cli.Caller.Asker} had this {node.Kind.Name} generate the server key '{key.Id}' with the key pin {key.KeyPin.ToHex()}, valid {WindowText(key)}.",
                cli.Caller.Tags("ocpp", "tls")
            );

            return [ $"key pin       {key.KeyPin.ToHex()}  {key.Id}, {WindowText(key)}",
                     presented
                         ? "It is presented from the next handshake on: charging stations that pinned only the keys before are refused from then on."
                         : $"Hand its key pin to the charging stations; it is presented from its start on, where no newer key is valid then.",
                     .. node.OCPPServerTLS
                            ? Array.Empty<String>()
                            : [ "The charging station port is not encrypted yet; it is from the next start." ] ];

        }

        private String[] CreateNext(String? Algorithm)
        {

            if (!node.Certificates.TryCreateServerKey(OCPPServingNode.StationListener, Algorithm, AsNext: true, out var key, out var error, out _))
                return [ $"No key was made: {error}" ];

            cli.Node.Log.Notice(
                $"{cli.Caller.Asker} had this {node.Kind.Name} generate the server key '{key.Id}' with the key pin {key.KeyPin.ToHex()}, with no start yet.",
                cli.Caller.Tags("ocpp", "tls")
            );

            return [ $"next key pin  {key.KeyPin.ToHex()}  {key.Id}, no start yet",
                     $"Hand it to the charging stations; 'serverKeys window {key.Id} from <time>' or 'serverKeys switch' presents it." ];

        }

        #endregion

        #region (private) Window(Key, Words)

        private String[] Window(String    Key,
                                String[]  Words)
        {

            if (!TryWindow(Words, false, out _, out var setFrom, out var validFrom, out var setUntil, out var validUntil, out var wrong))
                return [ wrong!, $"Usage: {Help()}" ];

            var keys   = node.Certificates.ServerKeys(OCPPServingNode.StationListener);
            var found  = KeyPin.TryParse(Key, out var keyPin)
                             ? keys.FirstOrDefault(key => key.KeyPin == keyPin)
                             : keys.FirstOrDefault(key => key.Id.StartsWith(Key, StringComparison.OrdinalIgnoreCase) && Key.Length >= 4);

            if (found is null)
                return [ $"The charging station port has no server key '{Key}'." ];

            if (!node.Certificates.TrySetServerKeyWindow(found.KeyPin, setFrom, validFrom, setUntil, validUntil, out var changed, out _, out var error))
                return [ $"Nothing was changed: {error}" ];

            cli.Node.Log.Notice(
                $"{cli.Caller.Asker} made the server key '{changed.Id}' of the charging station port valid {WindowText(changed)}.",
                cli.Caller.Tags("ocpp", "tls")
            );

            var presented = node.Certificates.PresentedServerKey(OCPPServingNode.StationListener);

            return [ $"{changed.Id}  {WindowText(changed)}",
                     presented is not null
                         ? $"The charging station port presents the key '{presented.Id}' from the next handshake on."
                         : "No key of the charging station port is presented now." ];

        }

        #endregion

        #region (private) Switch()

        private String[] Switch()
        {

            if (!node.Certificates.TrySwitchToNextKey(OCPPServingNode.StationListener, null, out var key, out var error, out _))
                return [ $"Nothing was switched: {error}" ];

            cli.Node.Log.Notice(
                $"{cli.Caller.Asker} switched the charging station server to the server key '{key.Id}'.",
                cli.Caller.Tags("ocpp", "tls")
            );

            return [ $"The charging station server presents the key '{key.Id}' from the next handshake on, with the key pin {key.KeyPin.ToHex()}.",
                     "Charging stations that pinned only the keys before are refused from then on." ];

        }

        #endregion

    }

}
