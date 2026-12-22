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

using System.Diagnostics.CodeAnalysis;

using org.GraphDefined.Vanaheimr.Illias;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// Where MessageEncodingController reads which wire encodings and subprotocols a node
    /// supports, which encodings are globally permitted, and which encoding each connection
    /// negotiates (white paper "OCPP over CBOR and Metrological CBOR (mCBOR)", section 5.2).
    /// </summary>
    /// <remarks>
    /// The controller is strictly encoding-agnostic and keeps no value of its own: whatever
    /// holds the node's configuration answers each read, so a JSON-only node exposes the exact
    /// same component as a CBOR-capable node. A source that is an <see cref="ISetVariablesSource"/>
    /// as well takes the writes of a SetVariables request.
    /// </remarks>
    public interface IMessageEncodingControllerSource
    {

        /// <summary>
        /// The wire encodings this node implements, e.g. ["JSON"] or ["JSON", "CBOR"].
        /// </summary>
        IEnumerable<String>  SupportedEncodings            { get; }

        /// <summary>
        /// The node's connections that carry a per-connection encoding policy, by the names
        /// that are the component instances of MessageEncodingController.
        /// </summary>
        IEnumerable<String>  Connections                   { get; }

        /// <summary>
        /// The node-wide variables this source answers.
        /// </summary>
        IEnumerable<String>  NodeVariables                 { get; }

        /// <summary>
        /// The node-wide variables this source writes.
        /// </summary>
        IEnumerable<String>  WritableNodeVariables         { get; }

        /// <summary>
        /// The per-connection variables this source answers.
        /// </summary>
        IEnumerable<String>  ConnectionVariables           { get; }

        /// <summary>
        /// The per-connection variables this source writes.
        /// </summary>
        IEnumerable<String>  WritableConnectionVariables   { get; }

        /// <summary>
        /// The value of a node-wide variable; null for none. For encoding-scoped capability
        /// variables (such as Profiles or SupportedTags), <paramref name="Encoding"/> names
        /// the variable instance (e.g. "CBOR", "JSON").
        /// </summary>
        /// <param name="Variable">The variable name, as the white paper spells it.</param>
        /// <param name="Encoding">The variable instance naming an encoding, or null for an encoding-agnostic variable.</param>
        String? NodeValue(String Variable, String? Encoding = null);

        /// <summary>
        /// The value of a variable of one connection; null for none.
        /// </summary>
        /// <param name="Connection">The connection: a component instance of MessageEncodingController.</param>
        /// <param name="Variable">The variable name, as the white paper spells it.</param>
        String? ConnectionValue(String Connection, String Variable);

    }


    /// <summary>
    /// The message encoding controller of the white paper "OCPP over CBOR and Metrological
    /// CBOR (mCBOR)" (section 5.2): the instance without a name reports the node's supported
    /// wire encodings, subprotocols, global allowlist and encoding-scoped capability profiles;
    /// each instance named after a connection holds that connection's encoding policy and
    /// negotiated state.
    /// </summary>
    public class MessageEncodingController : ALogicalComponentConfig
    {

        #region Data

        /// <summary>
        /// The encoding policy that negotiates the node's preferred enabled encoding and
        /// falls back to the remaining enabled encodings.
        /// </summary>
        public const String AutoEncoding = "Auto";

        /// <summary>
        /// The encoding-agnostic node-wide variables, in the order of the white paper.
        /// </summary>
        internal static readonly ControllerVariable[] NodeVariables = [

            new ("SupportedEncodings",     DataTypes.MemberList,  "The wire encodings implemented by this node (e.g. \"JSON\" or \"JSON,CBOR\")."),
            new ("EnabledEncodings",       DataTypes.MemberList,  "Which of the node's supported encodings are globally permitted. Removing an encoding causes Auto connections to omit it; connections pinned to a disabled encoding fail closed.", Writable: true),
            new ("SupportedSubprotocols",  DataTypes.MemberList,  "Every WebSocket and SSH OCPP subprotocol this node can negotiate, across all supported versions and encodings."),
            new ("ActiveSubprotocol",      DataTypes.String,      "The subprotocol agreed on for the currently active primary CSMS connection."),
            new ("ActiveEncoding",         DataTypes.String,      "The wire encoding currently in use on the active primary CSMS connection.")

        ];

        /// <summary>
        /// The encoding-scoped node-wide capability variables, instanced by encoding name
        /// (e.g. Profiles[CBOR], SupportedTags[CBOR]).
        /// </summary>
        internal static readonly ControllerVariable[] EncodingScopedVariables = [

            new ("Profiles",               DataTypes.MemberList,  "Encoding-specific profiles or extensions supported for this encoding (e.g. \"Deterministic,mCBOR/1.0\" for CBOR, \"JCS,MetrologicalText/1.0\" for JSON)."),
            new ("SupportedTags",          DataTypes.MemberList,  "Tags natively understood by this node's binding for this encoding (e.g. CBOR tags \"1,4,18,98,44252\").")

        ];

        /// <summary>
        /// The per-connection variables, in the order of the white paper.
        /// </summary>
        internal static readonly ControllerVariable[] ConnectionVariables = [

            new ("Encoding",               DataTypes.OptionList,  "Wire encoding policy for this connection: a named supported encoding offers only subprotocols of that encoding (fail-closed); Auto offers all enabled encodings by preference.", Writable: true),
            new ("ActiveSubprotocol",      DataTypes.String,      "Subprotocol negotiated during the last successful handshake on this connection."),
            new ("ActiveEncoding",         DataTypes.String,      "Wire encoding negotiated during the last successful handshake on this connection.")

        ];

        #endregion

        #region Properties

        /// <summary>
        /// The connection this component instance is of; null for the node-wide instance.
        /// </summary>
        public String?  Connection    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// The node-wide instance of MessageEncodingController: supported encodings,
        /// global allowlist, supported subprotocols, active primary encoding, and
        /// encoding-scoped capability profiles.
        /// </summary>
        /// <param name="Source">Where the values come from.</param>
        public MessageEncodingController(IMessageEncodingControllerSource Source)

            : base(nameof(MessageEncodingController),
                   null,
                   I18NString.Create("Which wire encodings and subprotocols this node supports and permits."),
                   null)

        {

            var setter      = Source as ISetVariablesSource;
            var encodings   = NormalizeList(Source.SupportedEncodings);
            var answered    = new HashSet<String>(Source.NodeVariables,                                      StringComparer.OrdinalIgnoreCase);
            var written     = new HashSet<String>(setter is not null ? Source.WritableNodeVariables : [],    StringComparer.OrdinalIgnoreCase);

            foreach (var variable in NodeVariables.Where(variable => answered.Contains(variable.Name)))
            {

                var withValues = variable.Name is "SupportedEncodings" or "EnabledEncodings"
                                     ? variable with { ValuesList = encodings }
                                     : variable;

                variableConfigs.Add(
                    withValues.ToVariableConfig(() => Source.NodeValue(variable.Name, null),
                                                written.Contains(variable.Name),
                                                Monitored: true)
                );

            }

            foreach (var variable in EncodingScopedVariables.Where(variable => answered.Contains(variable.Name)))
            {
                foreach (var encoding in encodings)
                {
                    if (Source.NodeValue(variable.Name, encoding) is not null)
                    {
                        var capturedEncoding = encoding;
                        variableConfigs.Add(
                            variable.ToVariableConfig(() => Source.NodeValue(variable.Name, capturedEncoding),
                                                      false,
                                                      Instance:   capturedEncoding,
                                                      Monitored:  true)
                        );
                    }
                }
            }

            if (written.Count > 0)
                SetVariablesSource = setter;

        }

        /// <summary>
        /// The per-connection instance of MessageEncodingController.
        /// </summary>
        /// <param name="Source">Where the values come from.</param>
        /// <param name="Connection">The connection; the component instance.</param>
        public MessageEncodingController(IMessageEncodingControllerSource  Source,
                                         String                            Connection)

            : base(nameof(MessageEncodingController),
                   Connection,
                   I18NString.Create($"Message encoding policy and negotiated subprotocol of connection '{Connection}'."),
                   null)

        {

            if (!Source.Connections.Contains(Connection, StringComparer.Ordinal))
                throw new ArgumentException($"The source has no connection '{Connection}'!", nameof(Connection));

            this.Connection = Connection;

            var setter      = Source as ISetVariablesSource;
            var encodings   = NormalizeList(Source.SupportedEncodings);
            var options     = encodings.Concat([ AutoEncoding ]).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            var answered    = new HashSet<String>(Source.ConnectionVariables,                                     StringComparer.OrdinalIgnoreCase);
            var written     = new HashSet<String>(setter is not null ? Source.WritableConnectionVariables : [],   StringComparer.OrdinalIgnoreCase);

            foreach (var variable in ConnectionVariables.Where(variable => answered.Contains(variable.Name)))
            {

                var withValues = variable.Name == "Encoding"
                                     ? variable with { ValuesList = options }
                                     : variable;

                variableConfigs.Add(
                    withValues.ToVariableConfig(() => Source.ConnectionValue(Connection, variable.Name),
                                                written.Contains(variable.Name),
                                                Monitored: true)
                );

            }

            if (written.Count > 0)
                SetVariablesSource = setter;

        }

        #endregion


        #region (static) TryCheckNode(Variable, Value, SupportedEncodings, out Refusal)

        /// <summary>
        /// Whether the given node-wide variable can be set to the given value given the
        /// node's supported encodings — or why not.
        /// </summary>
        /// <param name="Variable">The variable name.</param>
        /// <param name="Value">The value to check.</param>
        /// <param name="SupportedEncodings">The encodings this node supports.</param>
        /// <param name="Refusal">Why the value cannot be set.</param>
        public static Boolean TryCheckNode(String                                Variable,
                                           String?                               Value,
                                           IEnumerable<String>                   SupportedEncodings,
                                           [NotNullWhen(false)] out StatusInfo?  Refusal)
        {

            var variable = NodeVariables.Concat(EncodingScopedVariables).
                                         FirstOrDefault(v => String.Equals(v.Name, Variable, StringComparison.OrdinalIgnoreCase));

            if (variable is null)
            {
                Refusal = new StatusInfo("NotFound", $"Unknown variable '{Variable}' of component '{nameof(MessageEncodingController)}'!");
                return false;
            }

            if (!variable.Writable)
            {
                Refusal = new StatusInfo("ReadOnly", $"{nameof(MessageEncodingController)}.{variable.Name} is read-only.");
                return false;
            }

            var encodings = NormalizeList(SupportedEncodings);

            if (encodings.Length == 0)
            {
                Refusal = new StatusInfo("InvalidValue", $"'{nameof(MessageEncodingController)}.{variable.Name}' has no supported encodings!");
                return false;
            }

            var withValues = variable with { ValuesList = encodings };

            return withValues.TryCheck(Value, $"{nameof(MessageEncodingController)}.{variable.Name}", out Refusal);

        }

        #endregion

        #region (static) TryCheckConnection(Connection, Variable, Value, SupportedEncodings, out Refusal)

        /// <summary>
        /// Whether the given per-connection variable can be set to the given value given
        /// the node's supported encodings — or why not.
        /// </summary>
        /// <param name="Connection">The connection instance name.</param>
        /// <param name="Variable">The variable name.</param>
        /// <param name="Value">The value to check.</param>
        /// <param name="SupportedEncodings">The encodings this node supports.</param>
        /// <param name="Refusal">Why the value cannot be set.</param>
        public static Boolean TryCheckConnection(String                                Connection,
                                                 String                                Variable,
                                                 String?                               Value,
                                                 IEnumerable<String>                   SupportedEncodings,
                                                 [NotNullWhen(false)] out StatusInfo?  Refusal)
        {

            var variable = ConnectionVariables.FirstOrDefault(v => String.Equals(v.Name, Variable, StringComparison.OrdinalIgnoreCase));

            if (variable is null)
            {
                Refusal = new StatusInfo("NotFound", $"Unknown variable '{Variable}' of component '{nameof(MessageEncodingController)}[{Connection}]'!");
                return false;
            }

            if (!variable.Writable)
            {
                Refusal = new StatusInfo("ReadOnly", $"{nameof(MessageEncodingController)}[{Connection}].{variable.Name} is read-only.");
                return false;
            }

            var options    = NormalizeList(SupportedEncodings).
                                 Concat([ AutoEncoding ]).
                                 Distinct(StringComparer.OrdinalIgnoreCase).
                                 ToArray();

            var withValues = variable with { ValuesList = options };

            return withValues.TryCheck(Value, $"{nameof(MessageEncodingController)}[{Connection}].{variable.Name}", out Refusal);

        }

        #endregion

        #region (private static) NormalizeList(Values)

        private static String[] NormalizeList(IEnumerable<String> Values)

            => [.. Values.Where (value => !String.IsNullOrWhiteSpace(value)).
                          Select(value => value.Trim()).
                          Distinct(StringComparer.OrdinalIgnoreCase)];

        #endregion

    }

}
