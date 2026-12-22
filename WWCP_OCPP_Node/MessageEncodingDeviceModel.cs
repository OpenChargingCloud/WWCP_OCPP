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

using cloud.charging.open.protocols.OCPP.WebSockets;
using cloud.charging.open.protocols.OCPPv2_1;
using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Connections;
using cloud.charging.open.protocols.WWCP.WebSockets;

using OCPPv1_6 = cloud.charging.open.protocols.OCPPv1_6;
using OCPPv2_1 = cloud.charging.open.protocols.OCPPv2_1;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// Which wire encodings and subprotocols a node supports and permits, and
    /// which encoding each of its OCPP connections negotiates: MessageEncodingController
    /// of OCPP 2.1 and the MessageEncoding.* keys of OCPP 1.6 (white paper
    /// "OCPP over CBOR and Metrological CBOR (mCBOR)", section 5).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Strictly encoding-agnostic: a node configured with SupportedEncodings = ["JSON"]
    /// exposes the exact same component with JSON alone and emits no CBOR-scoped
    /// variable instances. Connection settings are read from and written back to the
    /// node's <see cref="ConnectionStore"/> at every read and write.
    /// </para>
    /// </remarks>
    public sealed partial class MessageEncodingDeviceModel : IMessageEncodingControllerSource,
                                                             ISetVariablesSource
    {

        #region Data

        /// <summary>
        /// The name of the component in OCPP 2.1.
        /// </summary>
        public const String Component = nameof(MessageEncodingController);

        /// <summary>
        /// The vendor id used in SetNetworkProfile.connectionData.customData to
        /// configure a slot's wire encoding atomically with its network profile.
        /// </summary>
        public const String CustomDataVendorId = "cloud.charging.open.encoding";

        /// <summary>
        /// The encodings the reference WWCP_OCPP stack implements.
        /// </summary>
        public static readonly IReadOnlyList<String> DefaultSupportedEncodings = [ "JSON", "CBOR" ];

        /// <summary>
        /// The CBOR tags natively understood by WWCP_OCPP's CBOR binding.
        /// </summary>
        public const String DefaultCBORSupportedTags = "1,4,18,98,44252";

        /// <summary>
        /// The CBOR profiles implemented by WWCP_OCPP.
        /// </summary>
        public const String DefaultCBORProfiles = "Deterministic,mCBOR/1.0,KeyDict/1.0";

        /// <summary>
        /// The JSON profiles implemented by WWCP_OCPP.
        /// </summary>
        public const String DefaultJSONProfiles = "JCS,MetrologicalText/1.0";

        private static readonly String[] nodeVariables                = [ "SupportedEncodings", "EnabledEncodings", "SupportedSubprotocols", "ActiveSubprotocol", "ActiveEncoding", "Profiles", "SupportedTags" ];
        private static readonly String[] writableNodeVariables        = [ "EnabledEncodings" ];
        private static readonly String[] connectionVariables          = [ "Encoding", "ActiveSubprotocol", "ActiveEncoding" ];
        private static readonly String[] writableConnectionVariables  = [ "Encoding" ];

        private readonly WWCPNode                  node;
        private readonly IReadOnlyList<String>     supportedEncodings;
        private readonly IReadOnlyList<String>     supportedSubprotocols;
        private readonly Action<String>?           log;
        private readonly Lock                      enabledLock        = new();
        private readonly SemaphoreSlim             oneRequestAtATime  = new(1, 1);

        private          String[]                  enabledEncodings;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IEnumerable<String> SupportedEncodings
            => supportedEncodings;

        /// <summary>
        /// The subset of <see cref="SupportedEncodings"/> currently permitted globally.
        /// </summary>
        public IReadOnlyList<String> EnabledEncodings
        {
            get
            {
                lock (enabledLock)
                    return [.. enabledEncodings];
            }
        }

        /// <summary>
        /// Every WebSocket and SSH OCPP subprotocol this node can negotiate.
        /// </summary>
        public IReadOnlyList<String> SupportedSubprotocols
            => supportedSubprotocols;

        /// <inheritdoc/>
        public IEnumerable<String> Connections

            => node.Connections?.Connections.
                   Where (entry => !entry.Inbound && entry.Use == ConnectionUse.OCPP).
                   Select(entry => entry.Id) ?? [];

        /// <inheritdoc/>
        public IEnumerable<String> NodeVariables                => nodeVariables;

        /// <inheritdoc/>
        public IEnumerable<String> WritableNodeVariables        => writableNodeVariables;

        /// <inheritdoc/>
        public IEnumerable<String> ConnectionVariables          => connectionVariables;

        /// <inheritdoc/>
        public IEnumerable<String> WritableConnectionVariables  => writableConnectionVariables;

        #endregion

        #region Constructor(s)

        /// <summary>
        /// The message encoding device model of the given node.
        /// </summary>
        /// <param name="Node">The node whose connections and negotiated subprotocols are exposed.</param>
        /// <param name="SupportedEncodings">The wire encodings this node supports; defaults to ["JSON", "CBOR"].</param>
        /// <param name="SupportedSubprotocols">The OCPP subprotocols this node can negotiate; defaults to the standard OCPP 2.1, 2.0.1 and 1.6 subprotocols matching <paramref name="SupportedEncodings"/>.</param>
        /// <param name="Log">Where a change is said, as a sentence.</param>
        public MessageEncodingDeviceModel(WWCPNode              Node,
                                          IEnumerable<String>?  SupportedEncodings     = null,
                                          IEnumerable<String>?  SupportedSubprotocols  = null,
                                          Action<String>?       Log                    = null)
        {

            this.node                = Node;
            this.log                 = Log;

            var normalized           = (SupportedEncodings ?? DefaultSupportedEncodings).
                                           Where (e => !String.IsNullOrWhiteSpace(e)).
                                           Select(e => e.Trim()).
                                           Distinct(StringComparer.OrdinalIgnoreCase).
                                           ToArray();

            this.supportedEncodings  = normalized.Length > 0 ? normalized : [ "JSON" ];
            this.enabledEncodings    = [.. this.supportedEncodings];

            if (SupportedSubprotocols is not null)
            {
                this.supportedSubprotocols = [.. SupportedSubprotocols.
                                                     Where (s => !String.IsNullOrWhiteSpace(s)).
                                                     Select(s => s.Trim()).
                                                     Distinct(StringComparer.Ordinal)];
            }
            else
            {
                var subprotocols = new List<String>();

                if (SupportsEncoding("CBOR"))
                    subprotocols.Add(OCPPv2_1.Version.WebSocketSubProtocolIdCBOR);

                if (SupportsEncoding("JSON"))
                {
                    subprotocols.Add(OCPPv2_1.Version.WebSocketSubProtocolId);
                    subprotocols.Add("ocpp2.0.1");
                }

                if (SupportsEncoding("CBOR"))
                    subprotocols.Add(OCPPv1_6.Version.WebSocketSubProtocolIdCBOR);

                if (SupportsEncoding("JSON"))
                    subprotocols.Add(OCPPv1_6.Version.WebSocketSubProtocolId);

                this.supportedSubprotocols = subprotocols;
            }

        }

        #endregion


        #region SupportsEncoding(Encoding) / IsEncodingEnabled(Encoding)

        /// <summary>
        /// Whether this node implements the given wire encoding.
        /// </summary>
        public Boolean SupportsEncoding(String Encoding)

            => supportedEncodings.Contains(Encoding, StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Whether the given wire encoding is both supported and currently enabled globally.
        /// </summary>
        public Boolean IsEncodingEnabled(String Encoding)
        {
            lock (enabledLock)
                return enabledEncodings.Contains(Encoding, StringComparer.OrdinalIgnoreCase);
        }

        #endregion

        #region NodeValue(Variable, Encoding = null)

        /// <inheritdoc/>
        public String? NodeValue(String Variable, String? Encoding = null)
        {

            if (Encoding is not null)
            {

                if (!SupportsEncoding(Encoding))
                    return null;

                return (Variable.ToLowerInvariant(), Encoding.ToUpperInvariant()) switch {
                           ("profiles",      "CBOR")  => DefaultCBORProfiles,
                           ("profiles",      "JSON")  => DefaultJSONProfiles,
                           ("supportedtags", "CBOR")  => DefaultCBORSupportedTags,
                           _                          => null
                       };

            }

            return Variable.ToLowerInvariant() switch {
                       "supportedencodings"     => String.Join(",", supportedEncodings),
                       "enabledencodings"       => String.Join(",", EnabledEncodings),
                       "supportedsubprotocols"  => String.Join(",", supportedSubprotocols),
                       "activesubprotocol"      => PrimarySubprotocol() ?? "",
                       "activeencoding"         => EncodingOfSubprotocol(PrimarySubprotocol()),
                       _                        => null
                   };

        }

        #endregion

        #region ConnectionValue(Connection, Variable)

        /// <inheritdoc/>
        public String? ConnectionValue(String Connection, String Variable)
        {

            if (FindConnection(Connection) is not ConnectionEntry entry)
                return null;

            return Variable.ToLowerInvariant() switch {
                       "encoding"           => FormatEncoding(entry.Encoding),
                       "activesubprotocol"  => node.SubprotocolInUseOf(entry) ?? "",
                       "activeencoding"     => EncodingOfSubprotocol(node.SubprotocolInUseOf(entry)),
                       _                    => null
                   };

        }

        #endregion

        #region SetVariablesAsync(Entries, DataConsistencyModel, CancellationToken)

        /// <inheritdoc/>
        public async Task<IReadOnlyList<SetVariableResult>> SetVariablesAsync(IReadOnlyList<SetVariableEntry>  Entries,
                                                                              DataConsistencyModel             DataConsistencyModel,
                                                                              CancellationToken                CancellationToken)
        {

            await oneRequestAtATime.WaitAsync(CancellationToken);

            try
            {

                var results = new SetVariableResult?[Entries.Count];

                SetVariableResult Result(Int32 Index, SetVariableStatus Status, String? Code = null, String? Info = null)
                    => results[Index] = new SetVariableResult(
                                            Status,
                                            Entries[Index].Data.Component,
                                            Entries[Index].Data.Variable,
                                            Entries[Index].Data.AttributeType ?? AttributeTypes.Actual,
                                            Code is not null ? new StatusInfo(Code, Info) : null
                                        );

                // In ACID / BASE, validate every entry before applying any write so a partial failure leaves nothing changed.
                var atomic = DataConsistencyModel != DataConsistencyModel.IndependentRequests;

                var planned = new List<(Int32 Index, String? Connection, String Variable, String CanonicalValue)>();

                for (var i = 0; i < Entries.Count; i++)
                {

                    var entry      = Entries[i];
                    var controller = entry.Component as MessageEncodingController;
                    var connection = controller?.Connection ?? entry.Component.Instance;
                    var variable   = entry.Variable.Name;
                    var value      = entry.Data.AttributeValue;

                    // Optimistic concurrency check.
                    if (entry.Data.OldAttributeValue is String believed)
                    {
                        var current = connection is null
                                          ? NodeValue(variable, entry.Data.Variable.Instance) ?? ""
                                          : ConnectionValue(connection, variable) ?? "";

                        if (believed != current)
                        {
                            Result(i, SetVariableStatus.Rejected, "ValueChanged", $"'{FormatWhere(connection, variable)}' is \"{current}\", not \"{believed}\".");
                            continue;
                        }
                    }

                    if (connection is null)
                    {

                        if (!MessageEncodingController.TryCheckNode(variable, value, supportedEncodings, out var refusal))
                        {
                            Result(i, SetVariableStatus.Rejected, refusal.ReasonCode, refusal.AdditionalInfo);
                            continue;
                        }

                        var canonical = CanonicalizeEnabledList(value);

                        if (atomic)
                            planned.Add((i, null, variable, canonical));
                        else
                        {
                            ApplyEnabledEncodings(canonical);
                            Result(i, SetVariableStatus.Accepted);
                        }

                    }
                    else
                    {

                        if (FindConnection(connection) is null)
                        {
                            Result(i, SetVariableStatus.UnknownComponent, "NotFound", $"Unknown connection '{connection}' of component '{Component}'!");
                            continue;
                        }

                        if (!MessageEncodingController.TryCheckConnection(connection, variable, value, supportedEncodings, out var refusal))
                        {
                            Result(i, SetVariableStatus.Rejected, refusal.ReasonCode, refusal.AdditionalInfo);
                            continue;
                        }

                        var canonical = CanonicalizeConnectionEncoding(value);

                        if (atomic)
                            planned.Add((i, connection, variable, canonical));
                        else
                        {
                            var error = ApplyConnectionEncoding(connection, canonical);

                            if (error is not null)
                                Result(i, SetVariableStatus.Rejected, "InvalidValue", error);
                            else
                                Result(i, SetVariableStatus.Accepted);
                        }

                    }

                }

                if (atomic)
                {

                    var anyRejected = results.Any(r => r is not null);

                    if (anyRejected)
                    {
                        foreach (var (index, _, _, _) in planned)
                            Result(index, SetVariableStatus.Rejected, "NotExecuted", $"Not applied because another entry in the {DataConsistencyModel} request was rejected.");
                    }
                    else
                    {
                        foreach (var (index, connection, _, canonical) in planned)
                        {
                            if (connection is null)
                            {
                                ApplyEnabledEncodings(canonical);
                                Result(index, SetVariableStatus.Accepted);
                            }
                            else
                            {
                                var error = ApplyConnectionEncoding(connection, canonical);

                                if (error is not null)
                                    Result(index, SetVariableStatus.Rejected, "InvalidValue", error);
                                else
                                    Result(index, SetVariableStatus.Accepted);
                            }
                        }
                    }

                }

                return results.Select(r => r!).ToArray();

            }
            finally
            {
                oneRequestAtATime.Release();
            }

        }

        #endregion


        #region (internal) TrySetEnabledEncodings(Value, out Error) / TrySetConnectionEncoding(ConnectionId, Value, out Error)

        /// <summary>
        /// Validate and update the globally permitted encodings.
        /// </summary>
        internal Boolean TrySetEnabledEncodings(String Value, out String? Error)
        {

            if (!MessageEncodingController.TryCheckNode("EnabledEncodings", Value, supportedEncodings, out var refusal))
            {
                Error = refusal.AdditionalInfo ?? refusal.ReasonCode;
                return false;
            }

            ApplyEnabledEncodings(CanonicalizeEnabledList(Value));
            Error = null;
            return true;

        }

        /// <summary>
        /// Validate and update the encoding policy of one connection.
        /// </summary>
        internal Boolean TrySetConnectionEncoding(String ConnectionId, String Value, out String? Error)
        {

            if (FindConnection(ConnectionId) is null)
            {
                Error = $"Unknown connection '{ConnectionId}'.";
                return false;
            }

            if (!MessageEncodingController.TryCheckConnection(ConnectionId, "Encoding", Value, supportedEncodings, out var refusal))
            {
                Error = refusal.AdditionalInfo ?? refusal.ReasonCode;
                return false;
            }

            Error = ApplyConnectionEncoding(ConnectionId, CanonicalizeConnectionEncoding(Value));
            return Error is null;

        }

        #endregion

        #region (private) ApplyEnabledEncodings / ApplyConnectionEncoding

        private void ApplyEnabledEncodings(String CanonicalList)
        {

            var updated = CanonicalList.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            lock (enabledLock)
                enabledEncodings = updated;

            log?.Invoke($"MessageEncodingController.EnabledEncodings is now \"{String.Join(",", updated)}\".");

        }

        private String? ApplyConnectionEncoding(String ConnectionId, String CanonicalEncoding)
        {

            if (FindConnection(ConnectionId) is not ConnectionEntry entry)
                return $"Unknown connection '{ConnectionId}'.";

            var storeValue = CanonicalEncoding.ToLowerInvariant();

            if (!node.Connections.TryUpdateConnection(entry.Id,
                                                      entry.Description,
                                                      entry.URL,
                                                      entry.ConnectionType.ToString(),
                                                      entry.AutoConnect,
                                                      entry.AuthenticationId,
                                                      entry.CertificateId,
                                                      out var error,
                                                      OCPPVersion: ConnectionEntry.AsText(entry.OCPPVersion),
                                                      Encoding:    storeValue))
            {
                return error;
            }

            log?.Invoke($"MessageEncodingController[{ConnectionId}].Encoding is now \"{CanonicalEncoding}\".");
            return null;

        }

        #endregion

        #region (private) helpers

        private ConnectionEntry? FindConnection(String ConnectionId)

            => node.Connections?.Connections.FirstOrDefault(entry => !entry.Inbound &&
                                                                     entry.Use == ConnectionUse.OCPP &&
                                                                     String.Equals(entry.Id, ConnectionId, StringComparison.Ordinal));

        private ConnectionEntry? PrimaryConnection()
        {

            if (node.Connections is null)
                return null;

            if (node.Connections.Primaries.TryGetValue(ConnectionUse.OCPP, out var primary))
            {
                foreach (var endpointId in primary.EndpointIds)
                    if (FindConnection(endpointId) is ConnectionEntry endpoint)
                        return endpoint;
            }

            var live = node.LiveConnections().FirstOrDefault(connection => !connection.Connection.Inbound &&
                                                                           connection.Connection.Use == ConnectionUse.OCPP);
            if (live is not null)
                return live.Connection;

            return node.Connections.Connections.FirstOrDefault(entry => !entry.Inbound && entry.Use == ConnectionUse.OCPP);

        }

        private String? PrimarySubprotocol()

            => PrimaryConnection() is ConnectionEntry primary
                   ? node.SubprotocolInUseOf(primary)
                   : null;

        private static String EncodingOfSubprotocol(String? Subprotocol)

            => String.IsNullOrEmpty(Subprotocol)
                   ? ""
                   : OCPPSubprotocols.IsCBOR(Subprotocol)
                         ? "CBOR"
                         : "JSON";

        internal static String FormatEncoding(MessageEncodings Encoding)

            => Encoding switch {
                   MessageEncodings.CBOR  => "CBOR",
                   MessageEncodings.Auto  => MessageEncodingController.AutoEncoding,
                   _                      => "JSON"
               };

        private String CanonicalizeEnabledList(String Value)

            => String.Join(",",
                   Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).
                         Select(member => supportedEncodings.First(s => String.Equals(s, member, StringComparison.OrdinalIgnoreCase))).
                         Distinct(StringComparer.OrdinalIgnoreCase));

        private String CanonicalizeConnectionEncoding(String Value)
        {

            var trimmed = Value.Trim();

            if (String.Equals(trimmed, MessageEncodingController.AutoEncoding, StringComparison.OrdinalIgnoreCase))
                return MessageEncodingController.AutoEncoding;

            return supportedEncodings.First(s => String.Equals(s, trimmed, StringComparison.OrdinalIgnoreCase));

        }

        private static String FormatWhere(String? Connection, String Variable)

            => Connection is null
                   ? $"{Component}.{Variable}"
                   : $"{Component}[{Connection}].{Variable}";

        #endregion

    }

}
