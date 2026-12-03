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
            new ("State",          DataTypes.String,   "How the meter stands: notRead, connecting, reading, noIdentity, untrusted, refused, unreachable, notSunSpec or failed.")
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
