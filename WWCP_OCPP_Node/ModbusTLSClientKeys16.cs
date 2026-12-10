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

using cloud.charging.open.protocols.WWCP.NetworkingNode;

using OCPP16 = cloud.charging.open.protocols.OCPPv1_6;
using OCPP21 = cloud.charging.open.protocols.OCPPv2_1;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// The meters of a node as the configuration keys of OCPP 1.6 have them:
    /// what ModbusTLSClientController is to OCPP 2.1, read from the same
    /// source at every read and changed as OCPP 2.1 changes it (white paper
    /// "Secure Modbus", section 9.6).
    /// </summary>
    /// <remarks>
    /// <para>
    /// "meters.identities" says what the node can show a meter. Each meter has
    /// a key per variable of its instance, under the meter's name - the id of
    /// its EVSE at a charging station, the meter's id at a Local Controller -
    /// spelled as the variable is, with a small first word: "meters.1.url",
    /// "meters.1.rootCAs", "meters.1.totpSecret", "meters.1.sshHostKeyPins".
    /// The keys of a meter are the variables its instance has, with their
    /// access: what the source does not write is read only, Password and
    /// TOTPSecret are written only, and GetConfiguration lists them without
    /// a value.
    /// </para>
    /// <para>
    /// A key is one SetVariables entry of the meter's instance, checked by the
    /// variable's type and limits and handed to the source as OCPP 2.1 hands
    /// it: the same checks, against the meter's
    /// configuration as it stands, and the meter connected anew after it.
    /// Several keys of one meter are not changed at once in OCPP 1.6; where
    /// two have to go together, the first one set has to fit what is there.
    /// </para>
    /// </remarks>
    /// <param name="Source">What ModbusTLSClientController reads and writes.</param>
    /// <param name="Log">Where a refused change is told, with why; null for nowhere.</param>
    public sealed class ModbusTLSClientKeys16(OCPP21.IModbusTLSClientSource  Source,
                                              Action<String>?                Log   = null) : OCPP16.CP.IConfigurationKeySource
    {

        #region Data

        /// <summary>
        /// The first part of every key of the meters.
        /// </summary>
        public const String Prefix           = "meters.";

        /// <summary>
        /// The key of the identities the node can show a meter.
        /// </summary>
        public const String IdentitiesKey16  = "meters.identities";

        #endregion

        #region Keys

        /// <summary>
        /// "meters.identities", and the keys of each meter there is now.
        /// </summary>
        public IEnumerable<String> Keys
        {
            get
            {

                var keys = new List<String>();

                if (Source.Variables.Contains("Identities", StringComparer.OrdinalIgnoreCase))
                    keys.Add(IdentitiesKey16);

                foreach (var meter in Source.Meters)
                    foreach (var variable in new OCPP21.ModbusTLSClientController(Source, meter).VariableConfigs)
                        keys.Add($"{Prefix}{meter}.{KeyOf(variable.Name)}");

                return keys;

            }
        }

        #endregion

        #region Get(Key)

        /// <summary>
        /// The key of this name with what it says now, or null where it is none
        /// of the meters' keys - one of a meter the node does not have among
        /// them, or of a variable its instance does not have.
        /// </summary>
        public OCPP16.ConfigurationKey? Get(String Key)
        {

            if (String.Equals(Key, IdentitiesKey16, StringComparison.OrdinalIgnoreCase))
                return Source.Variables.Contains("Identities", StringComparer.OrdinalIgnoreCase)
                           ? new OCPP16.ConfigurationKey(IdentitiesKey16, OCPP16.AccessRights.ReadOnly, Source.Value("Identities") ?? "")
                           : null;

            if (VariableOf(Key) is not (String meter, OCPP21.VariableConfig variable))
                return null;

            var access = AccessOf(variable);

            return new OCPP16.ConfigurationKey($"{Prefix}{meter}.{KeyOf(variable.Name)}",
                                               access,
                                               access == OCPP16.AccessRights.WriteOnly ? "" : variable.Value ?? "");

        }

        #endregion

        #region ChangeAsync(Key, Value, Sender, CancellationToken = default)

        /// <summary>
        /// Change the key of this name as a CSMS of OCPP 2.1 changes the
        /// variable it stands for - or answer null where it is none of the
        /// meters' keys.
        /// </summary>
        public async Task<OCPP16.ConfigurationStatus?> ChangeAsync(String             Key,
                                                                   String             Value,
                                                                   String?            Sender,
                                                                   CancellationToken  CancellationToken = default)
        {

            if (String.Equals(Key, IdentitiesKey16, StringComparison.OrdinalIgnoreCase))
                return Source.Variables.Contains("Identities", StringComparer.OrdinalIgnoreCase)
                           ? OCPP16.ConfigurationStatus.Rejected
                           : null;

            if (VariableOf(Key) is not (String meter, OCPP21.VariableConfig variable))
                return null;

            if (AccessOf(variable) == OCPP16.AccessRights.ReadOnly)
            {
                Log?.Invoke($"{Prefix}{meter}.{KeyOf(variable.Name)} was not changed for {Sender ?? "this node"}: it is read only.");
                return OCPP16.ConfigurationStatus.Rejected;
            }

            // The variable's type, limits and values, whichever source it goes
            // to: what the source checks beyond that is the source's.
            if (!OCPP21.ModbusTLSClientController.TryCheck(variable.Name, Value, out var refusal))
            {
                Log?.Invoke($"{Prefix}{meter}.{KeyOf(variable.Name)} was not changed for {Sender ?? "this node"}: {refusal.AdditionalInfo ?? refusal.ReasonCode}");
                return OCPP16.ConfigurationStatus.Rejected;
            }

            OCPP21.ComponentConfig[] components = [ .. OCPP21.ModbusTLSClientController.AllOf(Source) ];

            var results = await OCPP21.DeviceModel.SetVariablesAsync(
                                    new OCPP21.CSMS.SetVariablesRequest(
                                        Destination:   SourceRouting.CSMS,
                                        VariableData:  [ new OCPP21.SetVariableData(
                                                             Component:       new OCPP21.Component(Name: nameof(OCPP21.ModbusTLSClientController), Instance: meter),
                                                             Variable:        new OCPP21.Variable (Name: variable.Name),
                                                             AttributeValue:  Value
                                                         ) ],
                                        NetworkPath:   NetworkingNode_Id.TryParse(Sender ?? "", out var sender)
                                                           ? NetworkPath.From(sender)
                                                           : NetworkPath.Empty
                                    ),
                                    (componentName, evse) => components.Where(component => String.Equals(component.Name, componentName, StringComparison.OrdinalIgnoreCase)),
                                    CancellationToken
                                );

            var result = results.FirstOrDefault();

            if (result?.AttributeStatus == OCPP21.SetVariableStatus.Accepted)
                return OCPP16.ConfigurationStatus.Accepted;

            if (result?.AttributeStatus == OCPP21.SetVariableStatus.RebootRequired)
                return OCPP16.ConfigurationStatus.RebootRequired;

            Log?.Invoke($"{Prefix}{meter}.{KeyOf(variable.Name)} was not changed for {Sender ?? "this node"}: " +
                        (result?.AttributeStatusInfo?.AdditionalInfo ?? result?.AttributeStatusInfo?.ReasonCode ?? result?.AttributeStatus.ToString() ?? "no answer"));

            return OCPP16.ConfigurationStatus.Rejected;

        }

        #endregion


        #region (static) KeyOf(Variable)

        /// <summary>
        /// The name of a meter's key for the variable of this name: the
        /// variable's, with its first word small - "URL" is "url", "RootCAs"
        /// "rootCAs", "TOTPSecret" "totpSecret", "SSHHostKeyPins"
        /// "sshHostKeyPins".
        /// </summary>
        /// <param name="Variable">The name of a variable of ModbusTLSClientController.</param>
        public static String KeyOf(String Variable)
        {

            var capitals = 0;

            while (capitals < Variable.Length && Char.IsUpper(Variable[capitals]))
                capitals++;

            // A word of capitals before a word that begins with one of them:
            // all but that last one are small.
            var small = capitals switch {
                            0                                  => 0,
                            1                                  => 1,
                            _ when capitals == Variable.Length => capitals,
                            _                                  => capitals - 1
                        };

            return Variable[..small].ToLowerInvariant() + Variable[small..];

        }

        #endregion

        #region (private) VariableOf(Key)

        /// <summary>
        /// The meter - as the source names it - and the variable of its
        /// instance a key stands for; null where it is none. The meter is what
        /// is between "meters." and the last dot, so that a meter's name may
        /// have dots.
        /// </summary>
        private (String Meter, OCPP21.VariableConfig Variable)? VariableOf(String? Key)
        {

            if (Key is null || !Key.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
                return null;

            var rest = Key[Prefix.Length..];
            var dot  = rest.LastIndexOf('.');

            if (dot <= 0 || dot == rest.Length - 1)
                return null;

            if (Source.Meters.FirstOrDefault(meter => String.Equals(meter, rest[..dot], StringComparison.OrdinalIgnoreCase)) is not String meter)
                return null;

            var name = rest[(dot + 1)..];

            return new OCPP21.ModbusTLSClientController(Source, meter).
                       VariableConfigs.
                       FirstOrDefault(variable => String.Equals(KeyOf(variable.Name), name, StringComparison.OrdinalIgnoreCase)) is OCPP21.VariableConfig variable
                       ? (meter, variable)
                       : null;

        }

        #endregion

        #region (private static) AccessOf(Variable)

        private static OCPP16.AccessRights AccessOf(OCPP21.VariableConfig Variable)

            => (Variable.Attributes?.Mutability ?? OCPP21.MutabilityTypes.ReadOnly) switch {
                   OCPP21.MutabilityTypes.ReadWrite  => OCPP16.AccessRights.ReadWrite,
                   OCPP21.MutabilityTypes.WriteOnly  => OCPP16.AccessRights.WriteOnly,
                   _                                 => OCPP16.AccessRights.ReadOnly
               };

        #endregion

    }

}
