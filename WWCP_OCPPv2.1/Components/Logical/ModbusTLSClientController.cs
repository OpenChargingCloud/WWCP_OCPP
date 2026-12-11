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
    /// Where ModbusTLSClientController reads how a charging station reads the
    /// energy meters of its EVSEs over Modbus/TLS, and whom it is to them.
    /// </summary>
    /// <remarks>
    /// The controller keeps no value of its own: whatever holds the meters'
    /// configuration answers each read, so that a change made elsewhere - on
    /// the page, in the configuration file, an identity imported into the
    /// certificate store - is what the next read sees. A source that is an
    /// <see cref="ISetVariablesSource"/> as well takes the writes of a
    /// SetVariables request, all of the request's at once.
    /// </remarks>
    public interface IModbusTLSClientSource
    {

        /// <summary>
        /// The variables of the controller without an instance this source answers.
        /// </summary>
        IEnumerable<String>  Variables                { get; }

        /// <summary>
        /// The meters: the instances of the controller, one for each EVSE,
        /// named by the EVSE's id - whether a meter is read there or not, so
        /// that a CSMS can begin reading one where none is.
        /// </summary>
        IEnumerable<String>  Meters                   { get; }

        /// <summary>
        /// The variables of a meter this source answers.
        /// </summary>
        IEnumerable<String>  MeterVariables           { get; }

        /// <summary>
        /// The variables of a meter this source writes. None, unless it says so.
        /// </summary>
        IEnumerable<String>  WritableMeterVariables
            => [];

        /// <summary>
        /// The value of a variable of the controller without an instance; null for none.
        /// </summary>
        /// <param name="Variable">The name of the variable, in any case.</param>
        String? Value(String Variable);

        /// <summary>
        /// The value of a variable of a meter; null where there is no such
        /// meter or no such variable.
        /// </summary>
        /// <param name="Meter">The meter: the instance, the id of its EVSE.</param>
        /// <param name="Variable">The name of the variable, in any case.</param>
        String? MeterValue(String  Meter,
                           String  Variable);

    }


    /// <summary>
    /// How a charging station reads the energy meters of its EVSEs over
    /// Modbus/TLS ("mbaps://"), and whom it is to them: the TLS client
    /// identities whose certificates carry a SunSpec role. A meter decides
    /// what a peer may do by that role, so a station reads with one identity
    /// and writes with another.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The instance without a name says what the station has to show a
    /// meter: its identities and their roles. There is one instance for each
    /// EVSE, named by its id, saying where its meter is read and as whom.
    /// </para>
    /// <para>
    /// The identities themselves - their private keys - are never written
    /// here: they come into the certificate store as every TLS identity does.
    /// A CSMS only chooses which of them is shown to which meter, for reading
    /// and for writing.
    /// </para>
    /// <para>
    /// What a meter's certificate is held to - CertificatePins, RootPins,
    /// RootCAs, OnPinMismatch, TrustOnFirstUse - and how it was judged at its
    /// last handshake are variables of its instance as they are of a name
    /// server's DNSServerController: of the meter's own entry where it is read
    /// over mbaps://, of the connection it is read over where that is wss://
    /// (white paper "Secure Modbus", section 9.1).
    /// </para>
    /// <para>
    /// The connection a meter is read over - ws://, wss:// or ssh:// - is
    /// configured through its instance as well: who the station signs in as,
    /// with what, and which host key it believes over SSH (section 9.8). A URL
    /// no connection goes to yet makes one; a connection two EVSEs are read
    /// over is one, whichever instance changes it. Password and TOTPSecret are
    /// written and never read.
    /// </para>
    /// </remarks>
    public class ModbusTLSClientController : ALogicalComponentConfig
    {

        #region Data

        /// <summary>
        /// The variables of the instance without a name.
        /// </summary>
        internal static readonly ControllerVariable[] ControllerVariables = [
            new ("Identities",     DataTypes.String,   "The TLS identities this charging station can show a meter, comma separated, each as id=SunSpecRole: what ReadIdentity and WriteIdentity of a meter may name.", MayBeEmpty: true),
            new ("Meters",         DataTypes.String,   "The EVSEs whose meters are read, by their ids, comma separated.",                                                                                       MayBeEmpty: true)
        ];

        /// <summary>
        /// The variables of a meter.
        /// </summary>
        internal static readonly ControllerVariable[] MeterControllerVariables = [
            new ("URL",            DataTypes.String,   "Where the meter is read: mbaps://host:port for Modbus/TLS; or ws://, wss:// or ssh:// for a connection of this station it is read over. Empty: no meter is read at this EVSE.", MaxLimit: 300, Writable: true, MayBeEmpty: true),
            new ("Unit",           DataTypes.Integer,  "The Modbus unit address the meter answers on.",                                                                                         MinLimit: 0, MaxLimit: 255, Writable: true),
            new ("ReadIdentity",   DataTypes.String,   "The id of the TLS identity shown to the meter to read it; empty for the identity with the least SunSpec role that may read.",           MaxLimit: 64,  Writable: true, MayBeEmpty: true),
            new ("WriteIdentity",  DataTypes.String,   "The id of the TLS identity shown to the meter to write to it; empty: nothing is written to it.",                                         MaxLimit: 64,  Writable: true, MayBeEmpty: true),
            new ("ReadRole",       DataTypes.String,   "The SunSpec role of the identity the meter is read with right now; empty where there is none.",                                                         MayBeEmpty: true),
            new ("WriteRole",      DataTypes.String,   "The SunSpec role of the identity the meter is written with right now; empty where there is none.",                                                      MayBeEmpty: true),
            new ("State",          DataTypes.String,   "How the meter stands: notRead, connecting, reading, noIdentity, untrusted, refused, unreachable, notSunSpec or failed. A meter whose last reading no longer counts (ReadingTimeout) is unreachable."),

            // What the meter is read for, and how long a reading of it counts
            // (white paper "Secure Modbus", section 9.7.3).
            new ("Purpose",        DataTypes.OptionList, "What the meter is read for beside being shown: GridConnection (the meter at the grid connection point, which load management and the reports to the grid operator go by), Generation (a photovoltaic system or storage behind it), Other.", ValuesList: [ "GridConnection", "Generation", "Other" ], Writable: true),
            new ("ReadingTimeout", DataTypes.Integer,  "How long the meter's last reading counts without a new one; empty for three read intervals and a timeout.",                    MinLimit: 1, MaxLimit: 3600, InSeconds: true, Writable: true, MayBeEmpty: true),

            // What it reads: from its last reading, as long as that counts;
            // empty otherwise. Each may be monitored, so that a CSMS is told
            // when a reading crosses a threshold.
            new ("PowerImported",  DataTypes.Decimal,  "The real power drawn through the meter at its last reading; 0 while power flows back; empty without a reading that counts.",       MayBeEmpty: true, Unit: UnitsOfMeasure.Watts()),
            new ("PowerExported",  DataTypes.Decimal,  "The real power flowing back through the meter at its last reading; 0 while power is drawn; empty without a reading that counts.",  MayBeEmpty: true, Unit: UnitsOfMeasure.Watts()),
            new ("EnergyImported", DataTypes.Decimal,  "The energy the meter counted drawn, at its last reading; empty without a reading that counts.",                                       MayBeEmpty: true, Unit: UnitsOfMeasure.Wh()),
            new ("EnergyExported", DataTypes.Decimal,  "The energy the meter counted flowing back, at its last reading; empty without a reading that counts.",                                MayBeEmpty: true, Unit: UnitsOfMeasure.Wh()),
            new ("ReadAt",         DataTypes.DateTime, "When the reading the meter's readings are of was read; empty without a reading that counts.",                                        MayBeEmpty: true),

            // What the meter's certificate is held to, and how it was judged at
            // the last handshake - over mbaps:// and over wss:// alike - as for
            // a name server (white paper "Secure Modbus", section 9.1).
            new ("CertificatePins",         DataTypes.String,      "Comma separated SHA-256 fingerprints of the certificates the meter may show, or pins of their keys.",                      MaxItems: 16,                                   Writable: true, MayBeEmpty: true),
            new ("RootPins",                DataTypes.String,      "Comma separated SHA-256 fingerprints of the root CA certificates the meter's chain may end at, or pins of their keys.",   MaxItems: 16,                                   Writable: true, MayBeEmpty: true),
            new ("RootCAs",                 DataTypes.String,      "The certificate group of EnergyMeterRootCertificate root CAs the meter's chain must end at; empty for any root kept for meters.", MaxLimit: 24,                       Writable: true, MayBeEmpty: true),
            new ("OnPinMismatch",           DataTypes.OptionList,  "What a certificate matching none of the pins leads to; only for a meter held to a pin or learning one.",                 ValuesList: [ "Refuse", "Record", "Accept" ],   Writable: true),
            new ("TrustOnFirstUse",         DataTypes.OptionList,  "What is learned as a pin at the first handshake without a mismatch.",                                                     ValuesList: [ "None", "Root", "Certificate" ],  Writable: true),
            new ("Problem",                 DataTypes.Boolean,     "True while the last TLS handshake with the meter was refused."),
            new ("CertificateStatus",       DataTypes.OptionList,  "The verdict of the last TLS handshake; empty before the first one and where the meter is read without TLS.",            ValuesList: [ "Accepted", "Recorded", "Tolerated", "PinMismatch", "Untrusted", "WrongName", "NoCertificate" ]),
            new ("CertificateFingerprint",  DataTypes.String,      "The SHA-256 fingerprint of the certificate the meter showed at its last handshake."),
            new ("RootFingerprint",         DataTypes.String,      "The SHA-256 fingerprint of the root CA its chain ended at."),
            new ("KnownSince",              DataTypes.DateTime,    "Since when the meter is believed with its current certificate."),

            // The connection the meter is read over - ws://, wss:// or ssh:// -
            // as a CSMS configures it (white paper "Secure Modbus", section 9.8).
            new ("Login",                   DataTypes.String,      "The name the station signs in with over a WebSocket; over SSH the user name of URL, which is set there. Empty takes the credentials away.", MaxLimit: 64,  Writable: true, MayBeEmpty: true),
            new ("Password",                DataTypes.String,      "The password it signs in with, over a WebSocket by HTTP Basic Authentication, or over SSH; empty takes it away. Written, never read.", MaxLimit: 128, Writable: true, MayBeEmpty: true, WriteOnly: true),
            new ("TOTPSecret",              DataTypes.String,      "The shared secret of the time-based one-time passwords it signs in with; empty takes it away. Written, never read.",                   MaxLimit: 128, Writable: true, MayBeEmpty: true, WriteOnly: true),
            new ("ClientIdentity",          DataTypes.String,      "Over wss://: the id of the TLS identity shown as client certificate; empty for none.",                                               MaxLimit: 64,  Writable: true, MayBeEmpty: true),
            new ("SSHHostKeyPins",          DataTypes.String,      "Comma separated SHA-256 fingerprints, or public-key lines, of the host keys the meter may show over SSH.",                          MaxItems: 16,  Writable: true, MayBeEmpty: true),
            new ("SSHTrustOnFirstUse",      DataTypes.OptionList,  "Whether a meter over SSH whose host key is not pinned is believed with the first one: learned on probation, or written down to be confirmed.", ValuesList: [ "None", "HostKey", "Ask" ], Writable: true),
            new ("SSHOnPinMismatch",        DataTypes.OptionList,  "What a host key matching none of the pins leads to.",                                                                                ValuesList: [ "Refuse", "Record", "Accept" ], Writable: true),
            new ("SSHProbationTime",        DataTypes.Integer,     "How long a host key learned on first use waits for a signed pin set that confirms it.",                                            MinLimit: 1, MaxLimit: 604800, InSeconds: true, Writable: true),
            new ("SSHClientPublicKey",      DataTypes.String,      "The public key the station signs in with over SSH, in the authorized_keys format of OpenSSH: to be entered at the meter."),
            new ("SSHHostKeyFingerprint",   DataTypes.String,      "The SHA-256 fingerprint of the host key the meter showed at the last connection."),
            new ("SSHHostKeyAwaiting",      DataTypes.String,      "The host key written down under SSHTrustOnFirstUse Ask, waiting to be confirmed by writing it into SSHHostKeyPins."),
            new ("ConnectionStatus",        DataTypes.String,      "What the connection is up over - WebSocket, WebSocket TLS or SSH -; empty while it is down, and where the meter is read over Modbus/TLS.")

        ];

        #endregion

        #region Properties

        /// <summary>
        /// The meter this instance is of - the id of its EVSE - or null for the
        /// instance without a name.
        /// </summary>
        public String?  Meter    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// The instance without a name: what the station has to show a meter.
        /// </summary>
        /// <param name="Source">Where the values come from.</param>
        public ModbusTLSClientController(IModbusTLSClientSource Source)

            : base(nameof(ModbusTLSClientController),
                   null,
                   I18NString.Create("The TLS identities this charging station shows the energy meters it reads over Modbus/TLS."),
                   null)

        {

            var answered = new HashSet<String>(Source.Variables, StringComparer.OrdinalIgnoreCase);

            foreach (var variable in ControllerVariables.Where(variable => answered.Contains(variable.Name)))
                variableConfigs.Add(variable.ToVariableConfig(() => Source.Value(variable.Name),
                                                              false,
                                                              Monitored: true));

        }


        /// <summary>
        /// The instance of one meter.
        /// </summary>
        /// <param name="Source">Where the values come from.</param>
        /// <param name="Meter">The meter: the id of its EVSE; the instance.</param>
        public ModbusTLSClientController(IModbusTLSClientSource  Source,
                                         String                  Meter)

            : base(nameof(ModbusTLSClientController),
                   Meter,
                   I18NString.Create($"How the energy meter of EVSE {Meter} is read over Modbus/TLS, and as whom."),
                   null)

        {

            if (!Source.Meters.Contains(Meter, StringComparer.Ordinal))
                throw new ArgumentException($"The source has no meter '{Meter}'!", nameof(Meter));

            this.Meter   = Meter;

            var setter   = Source as ISetVariablesSource;
            var answered = new HashSet<String>(Source.MeterVariables,                                StringComparer.OrdinalIgnoreCase);
            var written  = new HashSet<String>(setter is not null ? Source.WritableMeterVariables : [], StringComparer.OrdinalIgnoreCase);

            // Each may be monitored: a CSMS is told when a meter is read as
            // somebody else, or stops being read.
            foreach (var variable in MeterControllerVariables.Where(variable => answered.Contains(variable.Name)))
                variableConfigs.Add(variable.ToVariableConfig(() => Source.MeterValue(Meter, variable.Name),
                                                              written.Contains(variable.Name),
                                                              Monitored: true));

            if (written.Count > 0)
                SetVariablesSource = setter;

        }

        #endregion

        #region (static) AllOf(Source)

        /// <summary>
        /// The instance without a name, and one for each meter of the given source.
        /// </summary>
        /// <param name="Source">Where the values come from.</param>
        public static IEnumerable<ModbusTLSClientController> AllOf(IModbusTLSClientSource Source)

            => [ new ModbusTLSClientController(Source),
                 .. Source.Meters.Select(meter => new ModbusTLSClientController(Source, meter)) ];

        #endregion

        #region (static) TryCheck(Variable, Value, out Refusal)

        /// <summary>
        /// Whether the given variable of a meter can be set to the given value
        /// by its type, its limits and its values alone - or why not, as a
        /// SetVariables result says it. Whether the value fits the rest of the
        /// configuration is for the source to ask.
        /// </summary>
        /// <param name="Variable">The name of the variable, in any case.</param>
        /// <param name="Value">The value as it was sent.</param>
        /// <param name="Refusal">Why the value cannot be set.</param>
        public static Boolean TryCheck(String                                Variable,
                                       String?                               Value,
                                       [NotNullWhen(false)] out StatusInfo?  Refusal)
        {

            var variable = MeterControllerVariables.FirstOrDefault(variable => String.Equals(variable.Name, Variable, StringComparison.OrdinalIgnoreCase));

            if (variable is null)
            {
                Refusal = new StatusInfo("NotFound", $"Unknown variable '{Variable}' of component '{nameof(ModbusTLSClientController)}'!");
                return false;
            }

            var where = $"{nameof(ModbusTLSClientController)}.{variable.Name}";

            if (!variable.Writable)
            {
                Refusal = new StatusInfo("ReadOnly", $"{where} is read-only!");
                return false;
            }

            return variable.TryCheck(Value, where, out Refusal);

        }

        #endregion

    }

}
