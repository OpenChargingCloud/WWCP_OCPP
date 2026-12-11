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
    /// Where OCPPPeersController and OCPPPeerController read the peers of a
    /// node from: the back ends it is connected to, each with its role (EVQI
    /// Transport, chapter 11, and "CSMS Migration with EVQI Transport
    /// Extensions", section 4.1).
    /// </summary>
    /// <remarks>
    /// The controllers keep no value of their own: whatever holds the
    /// connections answers each read. A source that is an
    /// <see cref="ISetVariablesSource"/> as well takes the writes.
    /// </remarks>
    public interface IOCPPPeerControllerSource
    {

        /// <summary>
        /// The peers, by the ids that are the instances of OCPPPeerController.
        /// </summary>
        IEnumerable<String> PeerIds { get; }

        /// <summary>
        /// The value of a variable of OCPPPeersController; null for none.
        /// </summary>
        String? PeersValue(String Variable);

        /// <summary>
        /// The value of a variable of a peer; null for none.
        /// </summary>
        String? PeerValue(String Peer, String Variable);

    }


    /// <summary>
    /// The peers controller: the back ends of this node, which one is the
    /// primary, and how many it takes.
    /// </summary>
    public class OCPPPeersController : ALogicalComponentConfig
    {

        #region Data

        internal static readonly ControllerVariable[] Variables = [

            new ("Peers",     DataTypes.String,   "The peers of this node, comma separated, in the order they were written down. A peer is added by writing the Url of a new instance of OCPPPeerController."),
            new ("Primary",   DataTypes.String,   "The id of the primary: the back end in charge of this node."),
            new ("MaxPeers",                   DataTypes.Integer,  "How many peers this node takes."),
            new ("CloseConnectionsPerMinute",  DataTypes.Integer,  "How many CloseConnection requests one sender may make of this node in a minute; beyond it one is Rejected with RateLimited. 0 refuses every one. Written by the primary only.", MinLimit: 0, MaxLimit: 1000, Writable: true),
            new ("TestConnectionsPerMinute",   DataTypes.Integer,  "How many TestConnection requests one sender may make of this node in a minute; beyond it one is Rejected with RateLimited. 0 refuses every one. Written by the primary only.",  MinLimit: 0, MaxLimit: 1000, Writable: true)

        ];

        #endregion

        #region Constructor(s)

        /// <summary>
        /// The peers controller of the given source.
        /// </summary>
        public OCPPPeersController(IOCPPPeerControllerSource Source)

            : base(nameof(OCPPPeersController),
                   null,
                   I18NString.Create("The back ends of this node, and which one is in charge of it."),
                   null)

        {

            var setter = Source as ISetVariablesSource;

            foreach (var variable in Variables)
                variableConfigs.Add(
                    variable.ToVariableConfig(() => Source.PeersValue(variable.Name),
                                              setter is not null && variable.Writable,
                                              Monitored: true)
                );

            if (setter is not null)
                SetVariablesSource = setter;

        }

        #endregion

        #region (static) TryCheck(Variable, Value, out Refusal)

        /// <summary>
        /// Whether the given variable can be set to the given value by its
        /// type, its limits and its values alone - or why not.
        /// </summary>
        public static Boolean TryCheck(String                                Variable,
                                       String?                               Value,
                                       [NotNullWhen(false)] out StatusInfo?  Refusal)
        {

            var variable = Variables.FirstOrDefault(variable => String.Equals(variable.Name, Variable, StringComparison.OrdinalIgnoreCase));

            if (variable is null)
            {
                Refusal = new StatusInfo("NotFound", $"Unknown variable '{Variable}' of component '{nameof(OCPPPeersController)}'!");
                return false;
            }

            if (!variable.Writable)
            {
                Refusal = new StatusInfo("ReadOnly", $"{nameof(OCPPPeersController)}.{variable.Name} is read-only.");
                return false;
            }

            return variable.TryCheck(Value, $"{nameof(OCPPPeersController)}.{variable.Name}", out Refusal);

        }

        #endregion

    }


    /// <summary>
    /// The peer controller: one instance per back end of this node, named after
    /// its peer id ("CSMS Migration with EVQI Transport Extensions", section
    /// 4.1).
    /// </summary>
    /// <remarks>
    /// Writing the Url of an instance that does not exist adds a peer: a
    /// successor, connected to always once it is enabled - and not enabled
    /// yet, so that a peer written one variable at a time is never connected
    /// to half written.
    /// </remarks>
    public class OCPPPeerController : ALogicalComponentConfig
    {

        #region Data

        /// <summary>
        /// The variables of a peer.
        /// </summary>
        internal static readonly ControllerVariable[] PeerVariables = [

            new ("Url",                 DataTypes.String,      "The URL of its endpoint: ws://, wss:// or ssh://. Written for an instance that does not exist, it adds the peer: a Successor, Persistent, not enabled.", MaxLimit: 512, Writable: true),
            new ("Identity",            DataTypes.String,      "The identity this node uses towards the peer: the last path segment of the URL, the login of HTTP Basic Authentication, the SSH user name.",           MaxLimit: 48,  Writable: true, MayBeEmpty: true),
            new ("BasicAuthPassword",   DataTypes.String,      "The password of HTTP Basic Authentication towards the peer; never read back.",                                                                                       MaxLimit: 64,  Writable: true, WriteOnly: true),
            new ("HostKeyPins",         DataTypes.String,      "Comma separated SHA-256 fingerprints of the host keys the SSH server of an ssh:// peer may show, as SHA256:<base64> of ssh-keygen -l; an ssh:// peer without one is not connected to.", Writable: true, MayBeEmpty: true, MaxItems: 8),
            new ("SecurityProfile",     DataTypes.Integer,     "1, 2 or 3, as the URL and the client certificate say.",                                                                                   MinLimit: 1, MaxLimit: 3,  Writable: true),
            new ("OCPPVersion",         DataTypes.OptionList,  "The OCPP the peer speaks.",                                                                                                              ValuesList: [ "OCPP16", "OCPP201", "OCPP21" ],             Writable: true),
            new ("Role",                DataTypes.OptionList,  "What the peer is to this node (EVQI Transport, section 11.3.3).",                                                                         ValuesList: [ "Primary", "Successor", "Observer", "EnergyManager", "Service", "Custom" ], Writable: true),
            new ("Kind",                DataTypes.OptionList,  "What is at the other end; a label.",                                                                                                     ValuesList: [ "CSMS", "LocalController", "Gateway", "EnergyManager", "Service" ], Writable: true),
            new ("Enabled",             DataTypes.Boolean,     "Whether the peer is activated: a peer that is not is kept and tested, and not connected to.",                                                                                               Writable: true),
            new ("MayTakeOver",         DataTypes.Boolean,     "Whether the peer, as a successor, may take over by putting the primary on demand; true unless the primary said otherwise. Written by the primary only.",                                   Writable: true),
            new ("ConnectionMode",      DataTypes.OptionList,  "Persistent: kept connected. OnDemand: connected only when somebody asks for it. A successor that puts the primary on demand takes over.", ValuesList: [ "Persistent", "OnDemand" ], Writable: true),
            new ("Remove",              DataTypes.Boolean,     "True takes the peer and its endpoint away; not the primary.",                                                                                                                               Writable: true, WriteOnly: true),
            new ("Connected",           DataTypes.Boolean,     "Whether the peer is connected now."),
            new ("ConnectionId",        DataTypes.String,      "The id of its connection now; empty while there is none."),
            new ("RegistrationStatus",  DataTypes.OptionList,  "What the peer answered to the BootNotification.",                                                                                       ValuesList: [ "NotAsked", "Pending", "Accepted", "Rejected" ]),
            new ("OnDNSChange",         DataTypes.OptionList,  "What its connection does when the records it was dialled through change (DNS Push in Operation, section 3.3); \"\" for the default of its kind: MoveOnRemoval for a back end, Ignore for an energy manager or a service.", ValuesList: [ "Ignore", "MoveOnRemoval", "MoveToBetter", "Reconnect" ], Writable: true, MayBeEmpty: true),
            new ("DNSMoveSpread",       DataTypes.Integer,     "Within how many seconds its connection moves after a change, drawn per change; \"\" for DNSClientController.PushMoveSpread.",                                MinLimit: 0, MaxLimit: 86400, InSeconds: true, Writable: true, MayBeEmpty: true),
            new ("DNSMoveSettle",       DataTypes.Integer,     "How many seconds a better target must stay before its connection moves to it (MoveToBetter); \"\" for 300.",                                                  MinLimit: 0, MaxLimit: 86400, InSeconds: true, Writable: true, MayBeEmpty: true),
            new ("DNSMovesPerHour",     DataTypes.Integer,     "How often its connection moves within an hour at most; 0 never moves; \"\" for 3.",                                                                            MinLimit: 0, MaxLimit: 60,    Writable: true, MayBeEmpty: true),
            new ("DialledThrough",      DataTypes.String,      "The chain of its connection's last dial - the name, then the address it connected to -, comma separated; empty where it follows no name."),
            new ("DNSCurrent",          DataTypes.Boolean,     "False while a change of the records its connection was dialled through concerns it.")

        ];

        #endregion

        #region Properties

        /// <summary>
        /// The peer this instance is of.
        /// </summary>
        public String   Peer    { get; }

        /// <summary>
        /// Whether this stands for a peer a SetVariables request adds, which
        /// the source does not have yet.
        /// </summary>
        public Boolean  IsNew   { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// The instance of one peer.
        /// </summary>
        /// <param name="Source">Where the values come from.</param>
        /// <param name="Peer">The id of the peer; the instance.</param>
        public OCPPPeerController(IOCPPPeerControllerSource  Source,
                                  String                     Peer)

            : this(Source, Peer, false)

        { }

        private OCPPPeerController(IOCPPPeerControllerSource  Source,
                                   String                     Peer,
                                   Boolean                    IsNew)

            : base(nameof(OCPPPeerController),
                   Peer,
                   I18NString.Create($"The peer '{Peer}' of this node."),
                   null)

        {

            if (!IsNew && !Source.PeerIds.Contains(Peer, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException($"The source has no peer '{Peer}'!", nameof(Peer));

            this.Peer   = Peer;
            this.IsNew  = IsNew;

            var setter  = Source as ISetVariablesSource;

            foreach (var variable in PeerVariables)
                variableConfigs.Add(
                    variable.ToVariableConfig(() => Source.PeerValue(Peer, variable.Name),
                                              setter is not null && variable.Writable,
                                              Monitored: !variable.WriteOnly)
                );

            if (setter is not null)
                SetVariablesSource = setter;

        }

        #endregion


        #region (static) NewInstance(Source, Peer)

        /// <summary>
        /// The controller of a peer the source does not have yet, standing in
        /// for it while a SetVariables request that adds it is set.
        /// </summary>
        public static OCPPPeerController NewInstance(IOCPPPeerControllerSource  Source,
                                                     String                     Peer)

            => new (Source, Peer, true);

        #endregion

        #region (static) TryCheck(Variable, Value, out Refusal)

        /// <summary>
        /// Whether the given variable can be set to the given value by its
        /// type, its limits and its values alone - or why not.
        /// </summary>
        public static Boolean TryCheck(String                                Peer,
                                       String                                Variable,
                                       String?                               Value,
                                       [NotNullWhen(false)] out StatusInfo?  Refusal)
        {

            var variable = PeerVariables.FirstOrDefault(variable => String.Equals(variable.Name, Variable, StringComparison.OrdinalIgnoreCase));

            if (variable is null)
            {
                Refusal = new StatusInfo("NotFound", $"Unknown variable '{Variable}' of component '{nameof(OCPPPeerController)}'!");
                return false;
            }

            return variable.TryCheck(Value, $"{nameof(OCPPPeerController)}[{Peer}].{variable.Name}", out Refusal);

        }

        #endregion

    }

}
