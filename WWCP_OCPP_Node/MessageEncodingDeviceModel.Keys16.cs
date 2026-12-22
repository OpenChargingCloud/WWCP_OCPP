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

using cloud.charging.open.protocols.WWCP.Node.Connections;

using OCPP16 = cloud.charging.open.protocols.OCPPv1_6;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// The message encoding capabilities and settings of a node as OCPP 1.6
    /// configuration keys: the encoding-agnostic mirror of MessageEncodingController
    /// (white paper "OCPP over CBOR and Metrological CBOR (mCBOR)", section 5.5).
    /// </summary>
    public sealed partial class MessageEncodingDeviceModel : OCPP16.CP.IConfigurationKeySource
    {

        #region Data

        public const String SupportedEncodingsKey16     = "MessageEncoding.SupportedEncodings";
        public const String EnabledEncodingsKey16       = "MessageEncoding.EnabledEncodings";
        public const String SupportedSubprotocolsKey16  = "MessageEncoding.SupportedSubprotocols";
        public const String EncodingKey16               = "MessageEncoding.Encoding";
        public const String ActiveSubprotocolKey16      = "MessageEncoding.ActiveSubprotocol";
        public const String ActiveEncodingKey16         = "MessageEncoding.ActiveEncoding";

        private const String profilesPrefix16           = "MessageEncoding.Profiles.";
        private const String supportedTagsPrefix16      = "MessageEncoding.SupportedTags.";

        #endregion

        #region Keys

        /// <summary>
        /// Every OCPP 1.6 MessageEncoding.* key supported by this node.
        /// </summary>
        public IEnumerable<String> Keys
        {
            get
            {

                var keys = new List<String> {
                    SupportedEncodingsKey16,
                    EnabledEncodingsKey16,
                    SupportedSubprotocolsKey16,
                    EncodingKey16,
                    ActiveSubprotocolKey16,
                    ActiveEncodingKey16
                };

                foreach (var encoding in supportedEncodings)
                {
                    if (NodeValue("Profiles", encoding) is not null)
                        keys.Add(profilesPrefix16 + encoding);

                    if (NodeValue("SupportedTags", encoding) is not null)
                        keys.Add(supportedTagsPrefix16 + encoding);
                }

                return keys;

            }
        }

        #endregion

        #region Get(Key)

        /// <summary>
        /// Return the OCPP 1.6 configuration key with its current value, or null
        /// if the key does not belong to MessageEncoding.
        /// </summary>
        public OCPP16.ConfigurationKey? Get(String Key)
        {

            if (String.Equals(Key, SupportedEncodingsKey16, StringComparison.OrdinalIgnoreCase))
                return new OCPP16.ConfigurationKey(SupportedEncodingsKey16, OCPP16.AccessRights.ReadOnly, NodeValue("SupportedEncodings") ?? "");

            if (String.Equals(Key, EnabledEncodingsKey16, StringComparison.OrdinalIgnoreCase))
                return new OCPP16.ConfigurationKey(EnabledEncodingsKey16, OCPP16.AccessRights.ReadWrite, NodeValue("EnabledEncodings") ?? "");

            if (String.Equals(Key, SupportedSubprotocolsKey16, StringComparison.OrdinalIgnoreCase))
                return new OCPP16.ConfigurationKey(SupportedSubprotocolsKey16, OCPP16.AccessRights.ReadOnly, SubprotocolsFor16());

            if (String.Equals(Key, EncodingKey16, StringComparison.OrdinalIgnoreCase))
            {
                var target = PrimaryOCPP16Connection();
                return new OCPP16.ConfigurationKey(EncodingKey16,
                                                   OCPP16.AccessRights.ReadWrite,
                                                   target is not null ? ConnectionValue(target.Id, "Encoding") ?? "" : "");
            }

            if (String.Equals(Key, ActiveSubprotocolKey16, StringComparison.OrdinalIgnoreCase))
            {
                var target = PrimaryOCPP16Connection();
                return new OCPP16.ConfigurationKey(ActiveSubprotocolKey16,
                                                   OCPP16.AccessRights.ReadOnly,
                                                   target is not null ? ConnectionValue(target.Id, "ActiveSubprotocol") ?? "" : "");
            }

            if (String.Equals(Key, ActiveEncodingKey16, StringComparison.OrdinalIgnoreCase))
            {
                var target = PrimaryOCPP16Connection();
                return new OCPP16.ConfigurationKey(ActiveEncodingKey16,
                                                   OCPP16.AccessRights.ReadOnly,
                                                   target is not null ? ConnectionValue(target.Id, "ActiveEncoding") ?? "" : "");
            }

            if (Key.StartsWith(profilesPrefix16, StringComparison.OrdinalIgnoreCase))
            {
                var suffix = Key[profilesPrefix16.Length..];
                if (supportedEncodings.FirstOrDefault(e => String.Equals(e, suffix, StringComparison.OrdinalIgnoreCase)) is String encoding &&
                    NodeValue("Profiles", encoding) is String profiles)
                {
                    return new OCPP16.ConfigurationKey(profilesPrefix16 + encoding, OCPP16.AccessRights.ReadOnly, profiles);
                }

                return null;
            }

            if (Key.StartsWith(supportedTagsPrefix16, StringComparison.OrdinalIgnoreCase))
            {
                var suffix = Key[supportedTagsPrefix16.Length..];
                if (supportedEncodings.FirstOrDefault(e => String.Equals(e, suffix, StringComparison.OrdinalIgnoreCase)) is String encoding &&
                    NodeValue("SupportedTags", encoding) is String tags)
                {
                    return new OCPP16.ConfigurationKey(supportedTagsPrefix16 + encoding, OCPP16.AccessRights.ReadOnly, tags);
                }

                return null;
            }

            return null;

        }

        #endregion

        #region ChangeAsync(Key, Value, Sender, CancellationToken = default)

        /// <summary>
        /// Change one writable MessageEncoding.* key of OCPP 1.6, or return null
        /// if the key does not belong to MessageEncoding.
        /// </summary>
        public async Task<OCPP16.ConfigurationStatus?> ChangeAsync(String             Key,
                                                                   String             Value,
                                                                   String?            Sender,
                                                                   CancellationToken  CancellationToken = default)
        {

            if (String.Equals(Key, SupportedEncodingsKey16,    StringComparison.OrdinalIgnoreCase) ||
                String.Equals(Key, SupportedSubprotocolsKey16, StringComparison.OrdinalIgnoreCase) ||
                String.Equals(Key, ActiveSubprotocolKey16,     StringComparison.OrdinalIgnoreCase) ||
                String.Equals(Key, ActiveEncodingKey16,        StringComparison.OrdinalIgnoreCase))
            {
                return OCPP16.ConfigurationStatus.Rejected;
            }

            if (Key.StartsWith(profilesPrefix16,      StringComparison.OrdinalIgnoreCase) ||
                Key.StartsWith(supportedTagsPrefix16, StringComparison.OrdinalIgnoreCase))
            {
                return Get(Key) is not null
                           ? OCPP16.ConfigurationStatus.Rejected
                           : null;
            }

            if (String.Equals(Key, EnabledEncodingsKey16, StringComparison.OrdinalIgnoreCase))
            {

                await oneRequestAtATime.WaitAsync(CancellationToken);

                try
                {

                    if (!TrySetEnabledEncodings(Value, out var error))
                    {
                        log?.Invoke($"{EnabledEncodingsKey16} was not changed for {Sender ?? "this node"}: {error}");
                        return OCPP16.ConfigurationStatus.Rejected;
                    }

                    return OCPP16.ConfigurationStatus.Accepted;

                }
                finally
                {
                    oneRequestAtATime.Release();
                }

            }

            if (String.Equals(Key, EncodingKey16, StringComparison.OrdinalIgnoreCase))
            {

                await oneRequestAtATime.WaitAsync(CancellationToken);

                try
                {

                    var target = PrimaryOCPP16Connection();

                    if (target is null)
                    {
                        log?.Invoke($"{EncodingKey16} was not changed for {Sender ?? "this node"}: no OCPP connection configured.");
                        return OCPP16.ConfigurationStatus.Rejected;
                    }

                    if (!TrySetConnectionEncoding(target.Id, Value, out var error))
                    {
                        log?.Invoke($"{EncodingKey16} was not changed for {Sender ?? "this node"}: {error}");
                        return OCPP16.ConfigurationStatus.Rejected;
                    }

                    return OCPP16.ConfigurationStatus.Accepted;

                }
                finally
                {
                    oneRequestAtATime.Release();
                }

            }

            return null;

        }

        #endregion

        #region (private) SubprotocolsFor16() / PrimaryOCPP16Connection()

        private String SubprotocolsFor16()
        {

            var ocpp16 = supportedSubprotocols.Where(s => s.StartsWith("ocpp1.6", StringComparison.Ordinal)).ToArray();

            return ocpp16.Length > 0
                       ? String.Join(",", ocpp16)
                       : String.Join(",", supportedSubprotocols);

        }

        private ConnectionEntry? PrimaryOCPP16Connection()
        {

            if (node.Connections is null)
                return null;

            // Prefer an outbound OCPP 1.6 connection of the primary peer, then any outbound OCPP 1.6 connection,
            // then fall back to the general primary OCPP connection.
            if (node.Connections.Primaries.TryGetValue(ConnectionUse.OCPP, out var primary))
            {
                foreach (var endpointId in primary.EndpointIds)
                    if (FindConnection(endpointId) is ConnectionEntry endpoint && endpoint.OCPPVersion == OCPPVersion.OCPP1_6)
                        return endpoint;
            }

            return node.Connections.Connections.FirstOrDefault(entry => !entry.Inbound &&
                                                                        entry.Use == ConnectionUse.OCPP &&
                                                                        entry.OCPPVersion == OCPPVersion.OCPP1_6)
                ?? PrimaryConnection();

        }

        #endregion

    }

}
