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

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;

using cloud.charging.open.protocols.OCPPv2_1.CSMS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// Where EVQICtrlr[TLSServer] reads the TLS server keys of a Local Controller.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The controller keeps no value of its own: whatever holds the keys answers each read, so that a
    /// key made, or a start or an end written, by the Local Controller's command line or web page is what
    /// the next read sees.
    /// </para>
    /// <para>
    /// A source that is an <see cref="ITLSServerKeyWindows"/> as well answers KeyValidFrom, KeyValidUntil
    /// and KeyCreated of every key, with the key's pin as the variable's instance, and makes the first two
    /// writable (Key Pins Specification 0.2, section 7.2; Achim, 2026-12-07). A source that is an
    /// <see cref="ITLSServerKeySwitch"/> makes ActiveKeyPin writable as the switch of the model before -
    /// kept for the transition.
    /// </para>
    /// </remarks>
    public interface IEVQICtrlrSource
    {

        /// <summary>
        /// The variables of EVQICtrlr[TLSServer] this source answers without an instance: of KeyPins,
        /// NextKeyPin, KeyCreated, RawPublicKeys and ActiveKeyPin.
        /// </summary>
        IEnumerable<String> TLSServerVariables { get; }

        /// <summary>
        /// The value of a variable of EVQICtrlr[TLSServer], in the words of the white paper; null for none.
        /// Key pins as 64 lowercase hexadecimal digits, KeyCreated in RFC 3339.
        /// </summary>
        /// <param name="Variable">The variable, as the paper spells it.</param>
        String? TLSServerValue(String Variable);

    }


    /// <summary>
    /// The keys of a Local Controller's TLS listener with their starts and ends: each key valid from its
    /// start until its end, the newest one valid presented, nothing switched by itself (Key Pins
    /// Specification 0.2, sections 7.2 and 9; Achim, 2026-12-07).
    /// </summary>
    public interface ITLSServerKeyWindows
    {

        /// <summary>
        /// The key pins of every key of the listener, ended ones among them: the instances of
        /// KeyValidFrom, KeyValidUntil and KeyCreated.
        /// </summary>
        IEnumerable<KeyPin> TLSServerKeys { get; }

        /// <summary>
        /// KeyValidFrom, KeyValidUntil or KeyCreated of one key, in RFC 3339; "" for a start or an end it
        /// does not have; null for a key it does not know.
        /// </summary>
        /// <param name="KeyPin">The key's pin.</param>
        /// <param name="Variable">The variable, as the paper spells it.</param>
        String? TLSServerKeyValue(KeyPin  KeyPin,
                                  String  Variable);

        /// <summary>
        /// Write the start or the end of one key, taken from the next handshake on.
        /// </summary>
        /// <remarks>
        /// The request is the whole SetVariables request, with its network path and signatures: the place
        /// where the right to change the server keys is checked, as for <see cref="ITLSServerKeySwitch"/>.
        /// </remarks>
        /// <param name="KeyPin">The key's pin.</param>
        /// <param name="Variable">KeyValidFrom or KeyValidUntil.</param>
        /// <param name="Value">The moment; null for from when the key was made, and for no end.</param>
        /// <param name="Request">The SetVariables request, where there is one.</param>
        /// <param name="CancellationToken">A cancellation token.</param>
        /// <returns>
        /// Null where it was written; otherwise why not, with the reason code "InvalidValue" (an end not
        /// after the start), "NoValidKey" (the listener would have no key valid now), "UnknownVariable"
        /// (no key with that pin), or another one of the request's.
        /// </returns>
        Task<StatusInfo?> SetKeyWindowAsync(KeyPin                KeyPin,
                                            String                Variable,
                                            DateTimeOffset?       Value,
                                            SetVariablesRequest?  Request,
                                            CancellationToken     CancellationToken);

    }


    /// <summary>
    /// What switches a Local Controller's TLS listener from its current key to its announced next key - the
    /// model before keys had a start and an end, kept for the transition: a next key is a key without a
    /// start yet, and the switch gives it the start now.
    /// </summary>
    public interface ITLSServerKeySwitch
    {

        /// <summary>
        /// Make the key with the given key pin, which EVQICtrlr found to be the announced next key, the
        /// current one: the key the listener presents from now on.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Compare and switch: switch only if the given pin is still the announced next key's, and answer
        /// null without switching again where it is the current one already - a switch made meanwhile on
        /// the Local Controller's command line or by another request is not repeated.
        /// </para>
        /// <para>
        /// The request is the whole SetVariables request, with its network path (who sent it) and its
        /// signatures: the place where the right to change the server key is checked. A switch changes
        /// whom the stations trust, a trust decision like the certificate store, and is meant to need
        /// "certificates:edit" (white paper "Signed OCPP Messages and Signer Roles", Q12).
        /// </para>
        /// </remarks>
        /// <param name="NextKeyPin">The key pin of the announced next key.</param>
        /// <param name="Request">The SetVariables request that asks for the switch, where there is one.</param>
        /// <param name="CancellationToken">A cancellation token.</param>
        /// <returns>Null when the key with the given pin is the current one now; why not otherwise.</returns>
        Task<StatusInfo?> SwitchToNextKeyAsync(KeyPin                NextKeyPin,
                                               SetVariablesRequest?  Request,
                                               CancellationToken     CancellationToken);

    }


    /// <summary>
    /// The EVQI controller of the white paper "Key Pins and TLS 1.3 Raw Public Keys for Local Controllers"
    /// (sections 5.5 and 7.4) and of the Key Pins Specification 0.2 (section 7.2), the instance
    /// "TLSServer": the keys of a Local Controller's TLS listener as its CSMS sees them - the pins of the
    /// keys that have not ended and of the one presented now, each key's start, end and creation, whether
    /// raw public keys are offered.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Rollover (Key Pins Specification, 10.3; Achim, 2026-12-07): a new key is added with a start ahead,
    /// and the CSMS finds it in KeyPins and its start in KeyValidFrom[&lt;pin&gt;]; it hands the pin to every
    /// station of the site, and moves the start later where one has not got it; at its start the Local
    /// Controller presents the new key by itself - nothing is switched. The CSMS then writes
    /// KeyValidUntil[&lt;pin&gt;] of the old key. A start or an end that would leave the listener no key valid
    /// now is refused with "NoValidKey", an end not after the start with "InvalidValue", a pin that is no
    /// key of the listener with "UnknownVariable".
    /// </para>
    /// <para>
    /// The switch of the model before - writing the pin of the announced next key into ActiveKeyPin - is
    /// kept for a source that is an <see cref="ITLSServerKeySwitch"/>, for the transition. That write is
    /// declarative and idempotent: the pin of the current key is accepted and changes nothing, and any
    /// other pin is refused with the reason.
    /// </para>
    /// <para>
    /// ActiveKeyPin changes the server key, a trust decision like the certificate store: it is meant to
    /// need the right "certificates:edit" of the white paper "Signed OCPP Messages and Signer Roles" (Q12).
    /// That check is not built yet; the request reaches the <see cref="ITLSServerKeySwitch"/> with its
    /// sender and its signatures, where it will be.
    /// </para>
    /// </remarks>
    public class EVQICtrlr : ALogicalComponentConfig
    {

        #region Data

        /// <summary>
        /// The instance of the TLS server keys.
        /// </summary>
        public const String TLSServer = "TLSServer";

        /// <summary>
        /// The variables of EVQICtrlr[TLSServer] without an instance, in the order of the paper, and the
        /// switch of the transition.
        /// </summary>
        internal static readonly ControllerVariable[] TLSServerVariables = [

            new ("KeyPins",        DataTypes.String,      "Comma separated key pins of the listener's keys that have not ended: the one presented now first, then by their start, the latest first."),
            new ("NextKeyPin",     DataTypes.String,      "The key pin of the key whose start lies ahead and comes first; empty while there is none. Kept for the transition."),
            new ("KeyCreated",     DataTypes.DateTime,    "When the key presented now was made."),
            new ("RawPublicKeys",  DataTypes.OptionList,  "Whether the listener offers its key raw (RFC 7250).", ValuesList: [ "Off", "On" ]),
            new ("ActiveKeyPin",   DataTypes.String,      "The key pin of the key the listener presents now: the newest key that is already valid. Writable only for the switch of the transition.", Writable: true)

        ];

        /// <summary>
        /// The variables of EVQICtrlr[TLSServer] per key, the key's pin their instance (Key Pins
        /// Specification 0.2, 7.2).
        /// </summary>
        internal static readonly ControllerVariable[] KeyVariables = [

            new ("KeyValidFrom",   DataTypes.DateTime,    "From when the key with that pin may be presented; empty for from when it was made.", Writable: true, MayBeEmpty: true),
            new ("KeyValidUntil",  DataTypes.DateTime,    "Until when the key with that pin may be presented; empty for no end.",              Writable: true, MayBeEmpty: true),
            new ("KeyCreated",     DataTypes.DateTime,    "When the key with that pin was made.")

        ];

        private readonly SemaphoreSlim                                switchLock  = new (1, 1);
        private readonly ITLSServerKeyWindows?                        windows;
        private readonly ConcurrentDictionary<String, VariableConfig[]>  perKey   = new (StringComparer.OrdinalIgnoreCase);

        #endregion

        #region Constructor(s)

        /// <summary>
        /// The instance "TLSServer".
        /// </summary>
        /// <param name="Source">Where the values come from; one that is an <see cref="ITLSServerKeySwitch"/> as well makes ActiveKeyPin writable.</param>
        public EVQICtrlr(IEVQICtrlrSource Source)

            : base(nameof(EVQICtrlr),
                   TLSServer,
                   I18NString.Create("The TLS server keys of this Local Controller, and the switch to its next key."),
                   null)

        {

            var keySwitch  = Source as ITLSServerKeySwitch;
            var answered   = new HashSet<String>(Source.TLSServerVariables, StringComparer.OrdinalIgnoreCase);

            this.windows   = Source as ITLSServerKeyWindows;

            // Each may be monitored: a CSMS sees a key made, and the key presented change, by a Delta monitor.
            foreach (var variable in TLSServerVariables.Where(variable => answered.Contains(variable.Name)))
                variableConfigs.Add(variable.ToVariableConfig(() => Source.TLSServerValue(variable.Name),
                                                              variable.Name == "ActiveKeyPin" && keySwitch is not null,
                                                              Monitored: true));

            var switches   = keySwitch is not null && answered.Contains("ActiveKeyPin");

            if (switches || windows is not null)
                SetVariablesSource = new Switch(this, Source, switches ? keySwitch : null, windows);

        }

        #endregion


        #region VariableConfigs

        /// <summary>
        /// The variables without an instance, and those of every key the source holds now - its start, its
        /// end and when it was made, with its pin as the instance: asked at every read, so that a key made
        /// or taken out is what the next GetVariables, GetReport or monitor sees.
        /// </summary>
        public override IEnumerable<VariableConfig> VariableConfigs
        {
            get
            {

                if (windows is null)
                    return variableConfigs;

                var pins = windows.TLSServerKeys.Select(keyPin => keyPin.ToHex()).ToList();

                foreach (var gone in perKey.Keys.Except(pins, StringComparer.OrdinalIgnoreCase).ToList())
                    perKey.TryRemove(gone, out _);

                return [.. variableConfigs,
                        .. pins.SelectMany(pin => perKey.GetOrAdd(pin, VariablesOfKey))];

            }
        }

        private VariableConfig[] VariablesOfKey(String Pin)
        {

            var keyPin = KeyPin.Parse(Pin);

            return [.. KeyVariables.Select(variable => variable.ToVariableConfig(() => windows!.TLSServerKeyValue(keyPin, variable.Name),
                                                                                   Writes:     true,
                                                                                   Instance:   Pin,
                                                                                   Monitored:  true))];

        }

        #endregion

        #region (static) TryCheck(Variable, Value, out Refusal)

        /// <summary>
        /// Whether the given variable of EVQICtrlr[TLSServer] can be set to the given value by its type and
        /// syntax alone, or why not, as a SetVariables result says it.
        /// </summary>
        /// <remarks>
        /// Every variable but ActiveKeyPin is read-only. Whether an ActiveKeyPin is the current or the next
        /// key's is for the controller to say, with the source at hand.
        /// </remarks>
        /// <param name="Variable">The name of the variable, in any case.</param>
        /// <param name="Value">The value as it was sent.</param>
        /// <param name="Refusal">Why the value cannot be set.</param>
        public static Boolean TryCheck(String                                Variable,
                                       String?                               Value,
                                       [NotNullWhen(false)] out StatusInfo?  Refusal)
        {

            var variable = TLSServerVariables.FirstOrDefault(variable => String.Equals(variable.Name, Variable, StringComparison.OrdinalIgnoreCase));

            if (variable is null)
            {
                Refusal = new StatusInfo("NotFound", $"Unknown variable '{Variable}' of component '{nameof(EVQICtrlr)}[{TLSServer}]'!");
                return false;
            }

            var where = $"{nameof(EVQICtrlr)}[{TLSServer}].{variable.Name}";

            if (!variable.Writable)
            {
                Refusal = new StatusInfo("ReadOnly", $"{where} is read-only!");
                return false;
            }

            if (!variable.TryCheck(Value, where, out Refusal))
                return false;

            // ActiveKeyPin: one key pin, never none.
            if (!KeyPin.TryParse(Value, out _))
            {
                Refusal = new StatusInfo("InvalidValue", $"'{where}': \"{Value}\" is no key pin - 64 hexadecimal digits, with or without colons between the bytes!");
                return false;
            }

            return true;

        }

        #endregion

        #region (private) SwitchAsync(Value, Request, CancellationToken)

        /// <summary>
        /// Write ActiveKeyPin: accepted and nothing done for the current key's pin, the switch for the
        /// announced next key's, refused for any other.
        /// </summary>
        private async Task<StatusInfo?> SwitchAsync(IEVQICtrlrSource      Source,
                                                    ITLSServerKeySwitch   KeySwitch,
                                                    String?               Value,
                                                    SetVariablesRequest?  Request,
                                                    CancellationToken     CancellationToken)
        {

            if (!TryCheck("ActiveKeyPin", Value, out var refusal))
                return refusal;

            var wanted = KeyPin.Parse(Value!);

            // One switch at a time: the current and the next key are read and compared
            // with nothing switched in between by another request.
            await switchLock.WaitAsync(CancellationToken).ConfigureAwait(false);

            try
            {

                KeyPin.TryParse(Source.TLSServerValue("ActiveKeyPin"), out var current);
                KeyPin.TryParse(Source.TLSServerValue("NextKeyPin"),   out var next);

                if (wanted == current)
                    return null;

                if (next is null || wanted != next)
                    return new StatusInfo(
                               "InvalidValue",
                               $"'{nameof(EVQICtrlr)}[{TLSServer}].ActiveKeyPin': {wanted} is neither the key pin of the current key ({current?.ToString() ?? "none"}) " +
                               $"nor of the announced next one ({next?.ToString() ?? "none announced"})!"
                           );

                return await KeySwitch.SwitchToNextKeyAsync(next, Request, CancellationToken).ConfigureAwait(false);

            }
            finally
            {
                switchLock.Release();
            }

        }

        #endregion


        #region (private) SetKeyWindowAsync(Variable, Instance, Value, Request, CancellationToken)

        /// <summary>
        /// Write KeyValidFrom or KeyValidUntil of the key whose pin is the instance.
        /// </summary>
        private async Task<StatusInfo?> SetKeyWindowAsync(ITLSServerKeyWindows  Windows,
                                                          String                Variable,
                                                          String?               Instance,
                                                          String?               Value,
                                                          SetVariablesRequest?  Request,
                                                          CancellationToken     CancellationToken)
        {

            var where    = $"{nameof(EVQICtrlr)}[{TLSServer}].{Variable}[{Instance}]";
            var variable = KeyVariables.First(one => String.Equals(one.Name, Variable, StringComparison.OrdinalIgnoreCase));

            if (!KeyPin.TryParse(Instance, out var keyPin))
                return new StatusInfo("UnknownVariable", $"'{where}': the instance is no key pin of this listener!");

            if (!variable.TryCheck(Value, where, out var refusal))
                return refusal;

            DateTimeOffset? moment = null;

            if (!String.IsNullOrWhiteSpace(Value))
                moment = DateTimeOffset.Parse(Value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

            // One change at a time: what the source compares, nobody changes in between.
            await switchLock.WaitAsync(CancellationToken).ConfigureAwait(false);

            try
            {
                return await Windows.SetKeyWindowAsync(keyPin, variable.Name, moment, Request, CancellationToken).ConfigureAwait(false);
            }
            finally
            {
                switchLock.Release();
            }

        }

        #endregion


        #region (private class) Switch

        /// <summary>
        /// Takes the writes of KeyValidFrom and KeyValidUntil, and of ActiveKeyPin for the switch of the
        /// transition, from a SetVariables request.
        /// </summary>
        private sealed class Switch(EVQICtrlr              Controller,
                                    IEVQICtrlrSource       Source,
                                    ITLSServerKeySwitch?   KeySwitch,
                                    ITLSServerKeyWindows?  Windows) : ISetVariablesSource
        {

            public async Task<IReadOnlyList<SetVariableResult>> SetVariablesAsync(IReadOnlyList<SetVariableEntry>  Entries,
                                                                                 DataConsistencyModel             DataConsistencyModel,
                                                                                 CancellationToken                CancellationToken)
            {

                var results = new List<SetVariableResult>(Entries.Count);

                foreach (var entry in Entries)
                {

                    var name    = entry.Variable.Name;

                    var refusal = String.Equals(name, "ActiveKeyPin", StringComparison.OrdinalIgnoreCase) && KeySwitch is not null
                                      ? await Controller.SwitchAsync(Source, KeySwitch, entry.Data.AttributeValue, entry.Request, CancellationToken).ConfigureAwait(false)

                                      : (String.Equals(name, "KeyValidFrom",  StringComparison.OrdinalIgnoreCase) ||
                                         String.Equals(name, "KeyValidUntil", StringComparison.OrdinalIgnoreCase)) && Windows is not null && entry.Variable.Instance is not null
                                            ? await Controller.SetKeyWindowAsync(Windows, name, entry.Variable.Instance, entry.Data.AttributeValue, entry.Request, CancellationToken).ConfigureAwait(false)

                                            : new StatusInfo("ReadOnly", $"{nameof(EVQICtrlr)}[{TLSServer}].{name} is read-only!");

                    results.Add(new SetVariableResult(
                                    AttributeStatus:       refusal is null
                                                               ? SetVariableStatus.Accepted
                                                               : refusal.ReasonCode == "UnknownVariable"
                                                                     ? SetVariableStatus.UnknownVariable
                                                                     : SetVariableStatus.Rejected,
                                    Component:             entry.Data.Component,
                                    Variable:              entry.Data.Variable,
                                    AttributeType:         entry.Variable.Attributes?.Type ?? AttributeTypes.Actual,
                                    AttributeStatusInfo:   refusal
                                ));

                }

                return results;

            }

        }

        #endregion

    }

}
