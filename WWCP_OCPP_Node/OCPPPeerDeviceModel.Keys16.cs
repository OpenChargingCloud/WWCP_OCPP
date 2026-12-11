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

using System.Text.RegularExpressions;

using cloud.charging.open.protocols.WWCP;
using OCPPVersion = cloud.charging.open.protocols.WWCP.Node.Connections.OCPPVersion;

using OCPP16 = cloud.charging.open.protocols.OCPPv1_6;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// The peers of a node as the configuration keys of OCPP 1.6 have them:
    /// what OCPPPeersController and OCPPPeerController are to OCPP 2.1, read
    /// from the node at every read and changed as OCPP 2.1 changes them ("CSMS
    /// Migration with EVQI Transport Extensions", section 4.2).
    /// </summary>
    /// <remarks>
    /// "MultiHoming.Peers" and "MultiHoming.Primary" list the peers and name the
    /// primary. Each peer has keys of its own, under its id:
    /// "MultiHoming.&lt;peer&gt;.Url" - which adds a peer that is not there -,
    /// ".Identity", ".AuthorizationKey" (written only), ".SecurityProfile",
    /// ".OCPPVersion", ".Role", ".Kind", ".Enabled", ".MayTakeOver",
    /// ".ConnectionMode", ".Remove" (written only), ".Connected",
    /// ".ConnectionId" and ".RegistrationStatus"; how its connection follows
    /// DNS changes, ".OnDNSChange", ".DNSMoveSpread", ".DNSMoveSettle" and
    /// ".DNSMovesPerHour", with ".DialledThrough" and ".DNSCurrent" read only
    /// (white paper "DNS Push in Operation", section 6.1).
    /// "MultiHoming.CloseConnectionsPerMinute" and
    /// "MultiHoming.TestConnectionsPerMinute" say how many such requests one
    /// sender may make in a minute; only the primary writes them.
    /// </remarks>
    public sealed partial class OCPPPeerDeviceModel : OCPP16.CP.IConfigurationKeySource
    {

        #region Data

        /// <summary>
        /// The key that lists the peers.
        /// </summary>
        public const String PeersKey16    = "MultiHoming.Peers";

        /// <summary>
        /// The key that names the primary.
        /// </summary>
        public const String PrimaryKey16  = "MultiHoming.Primary";

        /// <summary>
        /// The keys of OCPPPeersController that are written: by the primary.
        /// </summary>
        private static readonly String[] limitKeys16 = [
            "CloseConnectionsPerMinute",
            "TestConnectionsPerMinute"
        ];

        // A peer's keys after its id, the variable each stands for, and how it is accessed.
        private static readonly (String Key, String Variable, OCPP16.AccessRights Access)[] peerKeys16 = [
            ("Url",                 "Url",                 OCPP16.AccessRights.ReadWrite),
            ("Identity",            "Identity",            OCPP16.AccessRights.ReadWrite),
            ("AuthorizationKey",    "BasicAuthPassword",   OCPP16.AccessRights.WriteOnly),
            ("HostKeyPins",         "HostKeyPins",         OCPP16.AccessRights.ReadWrite),
            ("SecurityProfile",     "SecurityProfile",     OCPP16.AccessRights.ReadWrite),
            ("OCPPVersion",         "OCPPVersion",         OCPP16.AccessRights.ReadWrite),
            ("Role",                "Role",                OCPP16.AccessRights.ReadWrite),
            ("Kind",                "Kind",                OCPP16.AccessRights.ReadWrite),
            ("Enabled",             "Enabled",             OCPP16.AccessRights.ReadWrite),
            ("MayTakeOver",         "MayTakeOver",         OCPP16.AccessRights.ReadWrite),
            ("ConnectionMode",      "ConnectionMode",      OCPP16.AccessRights.ReadWrite),
            ("Remove",              "Remove",              OCPP16.AccessRights.WriteOnly),
            ("Connected",           "Connected",           OCPP16.AccessRights.ReadOnly),
            ("ConnectionId",        "ConnectionId",        OCPP16.AccessRights.ReadOnly),
            ("RegistrationStatus",  "RegistrationStatus",  OCPP16.AccessRights.ReadOnly),
            ("OnDNSChange",         "OnDNSChange",         OCPP16.AccessRights.ReadWrite),
            ("DNSMoveSpread",       "DNSMoveSpread",       OCPP16.AccessRights.ReadWrite),
            ("DNSMoveSettle",       "DNSMoveSettle",       OCPP16.AccessRights.ReadWrite),
            ("DNSMovesPerHour",     "DNSMovesPerHour",     OCPP16.AccessRights.ReadWrite),
            ("DialledThrough",      "DialledThrough",      OCPP16.AccessRights.ReadOnly),
            ("DNSCurrent",          "DNSCurrent",          OCPP16.AccessRights.ReadOnly)
        ];

        private static readonly Regex peerKey16 = new ("^MultiHoming\\.([A-Za-z0-9][A-Za-z0-9._-]{0,35})\\.([A-Za-z]+)$",
                                                       RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        #endregion

        #region Keys

        /// <summary>
        /// The keys of the peers, with the keys of each peer there is now.
        /// </summary>
        public IEnumerable<String> Keys
        {
            get
            {

                var keys = new List<String> { PeersKey16, PrimaryKey16 };

                foreach (var key in limitKeys16)
                    keys.Add($"MultiHoming.{key}");

                foreach (var peer in PeerIds)
                    foreach (var (key, _, _) in peerKeys16)
                        keys.Add($"MultiHoming.{peer}.{key}");

                return keys;

            }
        }

        #endregion

        #region Get(Key)

        /// <summary>
        /// The key of this name with what it says now, or null where it is none
        /// of the peers' keys.
        /// </summary>
        public OCPP16.ConfigurationKey? Get(String Key)
        {

            if (String.Equals(Key, PeersKey16, StringComparison.OrdinalIgnoreCase))
                return new OCPP16.ConfigurationKey(PeersKey16,   OCPP16.AccessRights.ReadOnly, PeersValue("Peers")   ?? "");

            if (String.Equals(Key, PrimaryKey16, StringComparison.OrdinalIgnoreCase))
                return new OCPP16.ConfigurationKey(PrimaryKey16, OCPP16.AccessRights.ReadOnly, PeersValue("Primary") ?? "");

            if (LimitKey(Key) is String limit)
                return new OCPP16.ConfigurationKey($"MultiHoming.{limit}", OCPP16.AccessRights.ReadWrite, PeersValue(limit) ?? "");

            if (!TryPeerKey(Key, out var peer, out var name, out var variable, out var access) ||
                PeerIds.FirstOrDefault(id => String.Equals(id, peer, StringComparison.OrdinalIgnoreCase)) is not String id)
            {
                return null;
            }

            return new OCPP16.ConfigurationKey($"MultiHoming.{id}.{name}",
                                               access,
                                               access == OCPP16.AccessRights.WriteOnly ? "" : PeerValue(id, variable) ?? "");

        }

        #endregion

        #region ChangeAsync(Key, Value, Sender, CancellationToken = default)

        /// <summary>
        /// Change the key of this name as a CSMS of OCPP 2.1 changes the
        /// variable it stands for - or answer null where it is none of the
        /// peers' keys. The url of a peer that is not there adds it.
        /// </summary>
        public async Task<OCPP16.ConfigurationStatus?> ChangeAsync(String             Key,
                                                                   String             Value,
                                                                   String?            Sender,
                                                                   CancellationToken  CancellationToken = default)
        {

            if (String.Equals(Key, PeersKey16,   StringComparison.OrdinalIgnoreCase) ||
                String.Equals(Key, PrimaryKey16, StringComparison.OrdinalIgnoreCase))
                return OCPP16.ConfigurationStatus.Rejected;

            if (LimitKey(Key) is String limit)
            {

                await oneRequestAtATime.WaitAsync(CancellationToken);

                try
                {

                    var (limitReason, limitInfo) = WritePeers(limit, Value, Sender);

                    if (limitReason is not null)
                        log?.Invoke($"MultiHoming.{limit} was not changed for {Sender ?? "this node"}: {limitInfo}");

                    return limitReason is null
                               ? OCPP16.ConfigurationStatus.Accepted
                               : OCPP16.ConfigurationStatus.Rejected;

                }
                finally
                {
                    oneRequestAtATime.Release();
                }

            }

            if (!TryPeerKey(Key, out var peer, out _, out var variable, out var access))
                return null;

            if (access == OCPP16.AccessRights.ReadOnly)
                return OCPP16.ConfigurationStatus.Rejected;

            await oneRequestAtATime.WaitAsync(CancellationToken);

            try
            {

                var (reason, info) = await Write(peer, variable, Value, Sender, OCPPVersion.OCPP1_6);

                if (reason is not null)
                    log?.Invoke($"MultiHoming.{peer}.{variable} was not changed for {Sender ?? "this node"}: {info}");

                return reason is null
                           ? OCPP16.ConfigurationStatus.Accepted
                           : OCPP16.ConfigurationStatus.Rejected;

            }
            finally
            {
                oneRequestAtATime.Release();
            }

        }

        #endregion


        #region (private) LimitKey(Key)

        /// <summary>
        /// The variable of OCPPPeersController a key of a limit stands for, as
        /// it is spelled; null where it is none.
        /// </summary>
        private static String? LimitKey(String? Key)

            => limitKeys16.FirstOrDefault(limit => String.Equals(Key, $"MultiHoming.{limit}", StringComparison.OrdinalIgnoreCase));

        #endregion

        #region (private) TryPeerKey(Key, out Peer, out Name, out Variable, out Access)

        private static Boolean TryPeerKey(String                   Key,
                                          out String               Peer,
                                          out String               Name,
                                          out String               Variable,
                                          out OCPP16.AccessRights  Access)
        {

            Peer      = "";
            Name      = "";
            Variable  = "";
            Access    = OCPP16.AccessRights.ReadOnly;

            var match = peerKey16.Match(Key ?? "");

            if (!match.Success)
                return false;

            var name = match.Groups[2].Value;

            foreach (var (key, variable, access) in peerKeys16)
                if (String.Equals(key, name, StringComparison.OrdinalIgnoreCase))
                {
                    Peer      = match.Groups[1].Value;
                    Name      = key;
                    Variable  = variable;
                    Access    = access;
                    return true;
                }

            return false;

        }

        #endregion

    }

}
