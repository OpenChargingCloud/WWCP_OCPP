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

using System.Globalization;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod.SunSpecModbusTLS.Common;

using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Certificates;
using cloud.charging.open.protocols.WWCP.Node.Configuration;
using cloud.charging.open.protocols.WWCP.Node.Connections;
using cloud.charging.open.protocols.WWCP.Node.Modbus;

using OCPPv2_1 = cloud.charging.open.protocols.OCPPv2_1;

using URL = org.GraphDefined.Vanaheimr.Hermod.HTTP.URL;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// The meters a node reads, in the Device Model of its OCPP 2.1 node:
    /// ModbusTLSClientController, an instance for each meter by its id - where
    /// it is read and as whom - and one without a name for the TLS identities
    /// there are to be shown; and the configuration keys of OCPP 1.6,
    /// "meters.&lt;id&gt;.*", read from the same source (white paper "Secure
    /// Modbus", sections 9.1, 9.6 and 9.7).
    /// </summary>
    /// <remarks>
    /// What a CSMS writes there is a change of the meter's entry, as the page
    /// makes it - see <see cref="SaveMeterSettingsAsync"/> -, and of the
    /// connection it is read over (G8): a request either changes every meter it
    /// names, or none.
    /// </remarks>
    public abstract partial class OCPPServingNode
    {

        #region Data

        /// <summary>
        /// The variables of a meter that say what it is read for and how long a
        /// reading of it counts (white paper "Secure Modbus", section 9.7.3).
        /// </summary>
        protected static readonly String[] MeterSettingVariables    = [ "Purpose", "ReadingTimeout" ];

        /// <summary>
        /// The variables of a meter that say what it read last, as long as that
        /// counts (section 9.7.3).
        /// </summary>
        protected static readonly String[] MeterReadingVariables    = [ "PowerImported", "PowerExported", "EnergyImported", "EnergyExported", "ReadAt" ];

        /// <summary>
        /// The variables of a meter that say what its certificate is held to.
        /// </summary>
        protected static readonly String[] MeterPinVariables        = [ "CertificatePins", "RootPins", "RootCAs", "OnPinMismatch", "TrustOnFirstUse" ];

        /// <summary>
        /// The variables of a meter that say how it was judged at its last handshake.
        /// </summary>
        protected static readonly String[] MeterJudgementVariables  = [ "Problem", "CertificateStatus", "CertificateFingerprint", "RootFingerprint", "KnownSince" ];

        #endregion


        #region AttachTheMeterComponents(Node)

        /// <summary>
        /// Give the given OCPP 2.1 node its ModbusTLSClientController: one for
        /// each id a meter may be configured at (<see cref="WWCPNode.MeterSlots"/>),
        /// and the one without a name. Called again, it follows the ids there
        /// are now: an instance of a meter that is gone is taken away, one of a
        /// new meter added.
        /// </summary>
        /// <param name="Node">The OCPP 2.1 node of this node.</param>
        public void AttachTheMeterComponents(OCPPv2_1.NetworkingNode.AOCPPNetworkingNode Node)
        {

            if (Node is not OCPPv2_1.IDeviceModelNode deviceModel)
                return;

            var wanted = OCPPv2_1.ModbusTLSClientController.AllOf(new MeterSource(this)).ToArray();

            var shown  = deviceModel.GetComponentConfigs(nameof(OCPPv2_1.ModbusTLSClientController)).
                                     OfType<OCPPv2_1.ModbusTLSClientController>().
                                     ToArray();

            foreach (var gone in shown.Where(instance => !wanted.Any(component => component.Meter == instance.Meter)))
                deviceModel.RemoveComponent(nameof(OCPPv2_1.ModbusTLSClientController), gone.Meter);

            foreach (var component in wanted)
                if (!shown.Any(instance => instance.Meter == component.Meter))
                    deviceModel.AddComponent(component);

        }

        #endregion

        #region MeterKeys16()

        /// <summary>
        /// The configuration keys of the meters for an OCPP 1.6 node:
        /// "meters.identities" and "meters.&lt;id&gt;.*", read and written as
        /// ModbusTLSClientController is (white paper "Secure Modbus", section 9.6).
        /// </summary>
        public ModbusTLSClientKeys16 MeterKeys16()

            => new (new MeterSource(this),
                    line => Log.Info(line, "meter", "ocpp", "configuration"));

        #endregion

        #region (protected virtual) SaveMeterSettingsAsync(Id, Settings, Origin, CancellationToken)

        /// <summary>
        /// Keep a meter read as a CSMS set it - or read nowhere, for null -, as a
        /// page saving its entry does: written where the kind of node keeps its
        /// meters, and the meter read anew where it is read another way now. What
        /// the entry says beside the settings is kept: a charging station's
        /// tariff and EVSE id.
        /// </summary>
        /// <returns>Whether it was kept; why not; and whether that was for its file.</returns>
        protected virtual Task<(Boolean Success, String? Error, Boolean NotSaved)> SaveMeterSettingsAsync(String             Id,
                                                                                                         MeterSettings?     Settings,
                                                                                                         String             Origin,
                                                                                                         CancellationToken  CancellationToken)

            => Task.FromResult<(Boolean, String?, Boolean)>((false, "This node keeps no meters.", false));

        #endregion


        #region (protected) MeterControllerValue(Variable) / MeterValue(Id, Variable)

        /// <summary>
        /// A variable of ModbusTLSClientController without a name: the TLS
        /// identities there are to be shown, and the meters read.
        /// </summary>
        protected String? MeterControllerValue(String Variable)

            => Variable switch {
                   "Identities"  => String.Join(",", MeterIdentitiesJSON().
                                                         OfType<JObject>().
                                                         Select(identity => $"{identity.Value<String>("id")}={identity.Value<String>("role")}")),
                   "Meters"      => String.Join(",", ConfiguredMeters().Select(meter => meter.Id)),
                   _             => null
               };

        /// <summary>
        /// A variable of the instance of a meter.
        /// </summary>
        protected String? MeterValue(String  Id,
                                     String  Variable)
        {

            var meter   = MeterSettingsOf(Id);
            var reading = MeterReaderOf(Id)?.Reading;

            return Variable switch {
                       "URL"            => meter is null ? "" : MeterURLOf(meter.Endpoint),
                       "Unit"           => (meter?.Endpoint.Unit ?? MeterEndpoint.DefaultUnit).ToString(CultureInfo.InvariantCulture),
                       "ReadIdentity"   => meter?.ReadIdentity  ?? "",
                       "WriteIdentity"  => meter?.WriteIdentity ?? "",
                       "ReadRole"       => meter is null ? "" : MeterRoleOf(Id, ModbusOperation.Read),
                       "WriteRole"      => meter is null ? "" : MeterRoleOf(Id, ModbusOperation.Write),
                       "State"          => meter is null
                                               ? "notRead"
                                               : MeterReaderOf(Id)?.State ?? "notStarted",
                       "Purpose"        => (meter?.Purpose ?? MeterPurpose.Other) switch {
                                               MeterPurpose.GridConnection  => "GridConnection",
                                               MeterPurpose.Generation      => "Generation",
                                               _                            => "Other"
                                           },
                       "ReadingTimeout" => meter?.ReadingTimeout is TimeSpan timeout
                                               ? ((Int64) timeout.TotalSeconds).ToString(CultureInfo.InvariantCulture)
                                               : "",
                       "PowerImported"  => reading?.Power_W.All is Decimal drawn
                                               ? Math.Max(drawn, 0m).ToString(CultureInfo.InvariantCulture)
                                               : "",
                       "PowerExported"  => reading?.Power_W.All is Decimal back
                                               ? Math.Max(-back, 0m).ToString(CultureInfo.InvariantCulture)
                                               : "",
                       "EnergyImported" => reading?.Imported_Wh?.ToString(CultureInfo.InvariantCulture) ?? "",
                       "EnergyExported" => reading?.Exported_Wh?.ToString(CultureInfo.InvariantCulture) ?? "",
                       "ReadAt"         => reading?.At.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture) ?? "",
                       _                => MeterConnectionValue(meter, Variable) ?? MeterTLSValue(meter, Variable)
                   };

        }

        #endregion

        #region (private) MeterTLSValue(Meter, Variable)

        /// <summary>
        /// The variables of what the meter's certificate is held to, and how it
        /// was judged at its last handshake: as for a name server (white paper
        /// "Secure Modbus", section 9.1). Empty, and the defaults, where the
        /// meter is read without TLS of its own - over ws:// or ssh://, or
        /// nowhere.
        /// </summary>
        private String? MeterTLSValue(MeterSettings?  Meter,
                                      String          Variable)
        {

            if (!MeterPinVariables.Contains(Variable, StringComparer.OrdinalIgnoreCase) &&
                !MeterJudgementVariables.Contains(Variable, StringComparer.OrdinalIgnoreCase))
                return null;

            var server     = MeterJudgedAs(Meter);
            var pins       = server is null ? null : MeterPinsOf(Meter!);
            var judgement  = server is null ? null : LastJudgementOf(MeterCertificateUsage, server);

            return Variable switch {
                       "CertificatePins"         => String.Join(",", pins?.Certificates ?? []),
                       "RootPins"                => String.Join(",", pins?.Roots        ?? []),
                       "RootCAs"                 => pins?.RootGroup ?? "",
                       "OnPinMismatch"           => Capitalized((pins?.OnMismatch ?? PinMismatch.Refuse).AsText()),
                       "TrustOnFirstUse"         => Capitalized(pins?.TrustOnFirstUse.AsText() ?? "none"),
                       "Problem"                 => judgement is { Accepted: false } ? "true" : "false",
                       "CertificateStatus"       => judgement is null ? "" : Capitalized(judgement.Outcome),
                       "CertificateFingerprint"  => judgement?.CertificateFingerprint ?? "",
                       "RootFingerprint"         => judgement?.RootFingerprint        ?? "",
                       "KnownSince"              => server is not null && KnownServers.Get(MeterCertificateUsage, server) is KnownServer known
                                                        ? known.Since.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture)
                                                        : "",
                       _                         => null
                   };

            static String Capitalized(String Word)
                => Word.Length > 0 ? Char.ToUpperInvariant(Word[0]) + Word[1..] : Word;

        }

        #endregion

        #region (private) TrySetMeterVariables(Id, Values, out Changed, out ConnectionPins, out ConnectionPlan, out Error)

        /// <summary>
        /// How a meter is read after the given variables were set: null for
        /// nowhere - or why they cannot be set.
        /// </summary>
        /// <param name="ConnectionPins">What the server of the wss:// connection the meter is read over is to be held to, where the request says so: the connection's, and not the meter's entry.</param>
        /// <param name="ConnectionPlan">What the request makes of the connection the meter is read over - one it makes, where none goes to its URL (G8).</param>
        private Boolean TrySetMeterVariables(String                                       Id,
                                             IReadOnlyDictionary<String, String>           Values,
                                             out MeterSettings?                           Changed,
                                             out (String Connection, ServerPins? Pins)?   ConnectionPins,
                                             out MeterConnectionPlan?                     ConnectionPlan,
                                             out String?                                  Error)
        {

            var meter    = MeterSettingsOf(Id);
            var where    = $"{nameof(OCPPv2_1.ModbusTLSClientController)}[{Id}]";
            var theMeter = TheMeter(Id);
            var It       = theMeter.Length > 0 ? Char.ToUpperInvariant(theMeter[0]) + theMeter[1..] : theMeter;

            Changed         = meter;
            ConnectionPins  = null;
            ConnectionPlan  = null;
            Error           = null;

            // What the pins of a connection made for the meter are, where the
            // request makes one.
            ServerPins? pinsOfANewConnection = null;

            #region Where it is read: URL and Unit

            if (Values.ContainsKey("URL") || Values.ContainsKey("Unit"))
            {

                var url = Values.TryGetValue("URL", out var sentURL)
                              ? sentURL.Trim()
                              : meter is null ? "" : MeterURLOf(meter.Endpoint);

                if (url.Length == 0)
                {

                    if (Values.ContainsKey("Unit") && !Values.ContainsKey("URL"))
                    {
                        Error = $"{It} is read nowhere: its URL is to be set in the same request.";
                        return false;
                    }

                    // Read nowhere: whom it is shown is gone with it.
                    Changed = null;
                    return Values.Keys.All(name => name is "URL" or "Unit" || Values[name].Length == 0) ||
                           Fail($"{It} is read nowhere once its URL is empty: whom it is shown cannot be set as well.", out Error);

                }

                // The password of a connection the meter is read over stays,
                // where the URL sent is the one shown without it.
                if (meter?.Endpoint.Over is not null && url == MeterURLOf(meter.Endpoint))
                    url = meter.Endpoint.Over.ToString();

                var json = new JObject(new JProperty("url", url));

                if (Values.TryGetValue("Unit", out var unit))
                    json["unit"] = Int64.Parse(unit, CultureInfo.InvariantCulture);
                else if (meter is not null)
                    json["unit"] = meter.Endpoint.Unit;

                if (!MeterEndpoint.TryParse(json, where, out var endpoint, out Error))
                    return false;

                Changed = meter is null
                              ? new MeterSettings(endpoint!)
                              : meter with {
                                    Endpoint  = endpoint!,
                                    // What its certificate was held to is of the meter
                                    // it was: another one is not held to it.
                                    Pins      = endpoint!.Server == meter.Endpoint.Server ? meter.Pins : null
                                };

            }

            else if (meter is null)
            {
                Error = $"{It} is read nowhere: its URL is to be set in the same request.";
                return false;
            }

            #endregion

            #region As whom: ReadIdentity and WriteIdentity

            foreach (var (name, what) in new[] { ("ReadIdentity", "read"), ("WriteIdentity", "write") })
            {

                if (!Values.TryGetValue(name, out var sent))
                    continue;

                var identityId = sent.Trim().ToLowerInvariant();

                if (identityId.Length > 0)
                {

                    if (Certificates.Get(identityId) is not CertificateEntry entry || entry.Kind != CertificateKind.TLSIdentity)
                        return Fail($"'{identityId}' is no TLS identity of the certificate store, so it cannot be shown to the meter to {what}.", out Error);

                    if (!TryLoadMeterIdentity(entry, out var identity))
                        return Fail($"The TLS identity '{entry.Label}' carries no SunSpec role a meter knows, or has no private key, so a meter would not let it {what}.", out Error);

                    identity.Dispose();

                }

                Changed = name == "ReadIdentity"
                              ? Changed! with { ReadIdentity  = identityId.Length > 0 ? identityId : null }
                              : Changed! with { WriteIdentity = identityId.Length > 0 ? identityId : null };

            }

            #endregion

            #region What it is read for, and how long a reading counts: Purpose and ReadingTimeout

            if (Values.TryGetValue("Purpose", out var purposeSent))
            {

                if (MeterPurposeExtensions.TryParse(purposeSent) is not MeterPurpose purpose)
                    return Fail($"{where}.Purpose must be GridConnection, Generation or Other.", out Error);

                Changed = Changed! with { Purpose = purpose };

            }

            if (Values.TryGetValue("ReadingTimeout", out var timeoutSent))
                Changed = Changed! with {
                              ReadingTimeout = timeoutSent.Trim().Length == 0
                                                   ? null
                                                   : TimeSpan.FromSeconds(Int64.Parse(timeoutSent.Trim(), CultureInfo.InvariantCulture))
                          };

            #endregion

            #region What its certificate is held to: CertificatePins, RootPins, RootCAs, OnPinMismatch, TrustOnFirstUse

            if (MeterPinVariables.Any(Values.ContainsKey))
            {

                // Where the meter is read once the request is set: a URL sent
                // with the pins is the one they are of.
                var over = Changed!.Endpoint.Over;

                if (MeterJudgedAs(Changed) is null)
                    return Fail($"{It} is read over {MeterURLOf(Changed.Endpoint)}, without TLS of its own: there is no certificate of it to hold it to.", out Error);

                ConnectionEntry? connection = null;

                if (over is URL overURL)
                {

                    // None goes to its URL: the one the request makes is held
                    // to them (G8).
                    connection = MeterConnectionOf(overURL);

                    if (connection?.IsKeyPinned == true)
                        return Fail($"The connection '{connection.Description.FirstText()}' knows its server by the pin of its key, and asks no CA: there is no certificate to hold it to.", out Error);

                }

                if (!TryPinsAfter(over is null ? Changed.Pins : connection?.Pins, Values, where, out var pins, out Error))
                    return false;

                if (over is null)
                    Changed = Changed with { Pins = pins };

                else if (connection is null)
                    pinsOfANewConnection = pins;

                else
                    ConnectionPins = (connection.Id, pins);

            }

            #endregion

            #region The connection it is read over: Login, Password, TOTPSecret, ClientIdentity, SSH... (G8)

            var saysConnection = MeterConnectionVariables.Any(Values.ContainsKey);

            if (Changed?.Endpoint.Over is not URL readOver)
            {
                if (saysConnection && Changed is not null)
                    return Fail($"{It} is read over Modbus/TLS at {MeterURLOf(Changed.Endpoint)}, and not over a connection of this node: " +
                                $"{MeterConnectionVariables.First(Values.ContainsKey)} is of a connection.", out Error);
            }

            // Where the URL is set, a connection is made for it, or switched
            // on; where what is set is of the connection, it is changed.
            else if (Values.ContainsKey("URL") || saysConnection || pinsOfANewConnection is not null)
            {

                if (!TryPlanMeterConnection(Id, readOver, Values, out ConnectionPlan, out Error))
                    return false;

                ConnectionPlan = ConnectionPlan! with { Pins = pinsOfANewConnection };

            }

            #endregion

            return true;

            static Boolean Fail(String Why, out String? Error)
            {
                Error = Why;
                return false;
            }

        }

        #endregion

        #region (protected) SetMeterVariablesAsync(Id, Values, Origin, CancellationToken)

        /// <summary>
        /// Set variables of the instance of a meter that are of its entry - not
        /// of the connection it is read over -, as a CSMS sets them: checked as
        /// SetVariables checks them, and kept by <see cref="SaveMeterSettingsAsync"/>.
        /// What an enrolled identity is taken for (EnrollCertificate).
        /// </summary>
        /// <returns>Whether they were set; why not.</returns>
        protected async Task<(Boolean Success, String? Error)> SetMeterVariablesAsync(String                               Id,
                                                                                      IReadOnlyDictionary<String, String>  Values,
                                                                                      String                               Origin,
                                                                                      CancellationToken                    CancellationToken)
        {

            if (MeterConnectionVariables.FirstOrDefault(Values.ContainsKey) is String ofTheConnection)
                return (false, $"{ofTheConnection} is of the connection the meter is read over.");

            foreach (var (name, value) in Values)
                if (!OCPPv2_1.ModbusTLSClientController.TryCheck(name, value, out var refusal))
                    return (false, refusal.AdditionalInfo ?? refusal.ReasonCode);

            if (!TrySetMeterVariables(Id, Values, out var changed, out var connectionPins, out _, out var error))
                return (false, error);

            if (changed is null)
                return (false, $"{TheMeter(Id)} is read nowhere.");

            if (connectionPins is { } held && !Connections.TrySetPins(held.Connection, held.Pins, out error, out _, Origin))
                return (false, error);

            var (success, notSaved, _) = await SaveMeterSettingsAsync(Id, changed, Origin, CancellationToken);

            return (success, notSaved);

        }

        #endregion

        #region (private static) TryPinsAfter(Now, Values, Where, out Pins, out Error)

        /// <summary>
        /// What a meter's certificate is held to once the given variables are
        /// set - each replacing what it says, the rest kept - read as the
        /// configuration file reads it, so that what the file refuses is
        /// refused here: a fingerprint that is none, more than 16, a group of
        /// roots no mark can name, a mismatch said of a meter held to nothing.
        /// </summary>
        /// <param name="Now">What it is held to now; null for nothing.</param>
        private static Boolean TryPinsAfter(ServerPins?                          Now,
                                            IReadOnlyDictionary<String, String>  Values,
                                            String                               Where,
                                            out ServerPins?                      Pins,
                                            out String?                          Error)
        {

            var json = new JObject();

            Now?.WriteInto(json);

            static String[] ListOf(String Value)
                => Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (var (variable, key) in new[] { ("CertificatePins", "certificateFingerprint"), ("RootPins", "rootFingerprint") })
            {
                if (Values.TryGetValue(variable, out var sent))
                {

                    json.Remove(key);
                    json.Remove(key + "s");

                    if (ListOf(sent) is { Length: > 0 } fingerprints)
                        json[key + "s"] = new JArray(fingerprints);

                }
            }

            if (Values.TryGetValue("RootCAs", out var group))
            {
                json.Remove("rootGroup");
                if (group.Trim().Length > 0)
                    json["rootGroup"] = group.Trim();
            }

            if (Values.TryGetValue("TrustOnFirstUse", out var learn))
            {
                json.Remove("trustOnFirstUse");
                if (!String.Equals(learn, "None", StringComparison.OrdinalIgnoreCase))
                    json["trustOnFirstUse"] = learn.ToLowerInvariant();
            }

            if (Values.TryGetValue("OnPinMismatch", out var onMismatch))
            {
                json.Remove("onMismatch");
                if (!String.Equals(onMismatch, "Refuse", StringComparison.OrdinalIgnoreCase))
                    json["onMismatch"] = onMismatch.ToLowerInvariant();
            }

            // What a mismatch comes to goes with the last pin taken away, as on
            // a page: unless it was sent, which is then refused, because it says
            // something of pins there are none of.
            else if (json["certificateFingerprint"] is null && json["certificateFingerprints"] is null &&
                     json["rootFingerprint"]        is null && json["rootFingerprints"]        is null &&
                     json["trustOnFirstUse"]        is null)
                json.Remove("onMismatch");

            return ServerPins.TryParse(json, Where, out Pins, out Error);

        }

        #endregion


        #region (private class) MeterSource

        /// <summary>
        /// What ModbusTLSClientController reads and writes of a node.
        /// </summary>
        private sealed class MeterSource(OCPPServingNode Node) : OCPPv2_1.IModbusTLSClientSource,
                                                                OCPPv2_1.ISetVariablesSource
        {

            public IEnumerable<String> Variables               => [ "Identities", "Meters" ];

            public IEnumerable<String> Meters                  => Node.MeterSlots();

            public IEnumerable<String> MeterVariables          => [ "URL", "Unit", "ReadIdentity", "WriteIdentity", "ReadRole", "WriteRole", "State",
                                                                    .. MeterSettingVariables, .. MeterReadingVariables,
                                                                    .. MeterPinVariables, .. MeterJudgementVariables,
                                                                    .. MeterConnectionVariables, .. MeterConnectionStateVariables ];

            public IEnumerable<String> WritableMeterVariables  => [ "URL", "Unit", "ReadIdentity", "WriteIdentity", .. MeterSettingVariables, .. MeterPinVariables, .. MeterConnectionVariables ];

            public String? Value(String Variable)
                => Node.MeterControllerValue(Variable);

            public String? MeterValue(String Meter, String Variable)

                => Node.MeterSlots().Contains(Meter)
                       ? Node.MeterValue(Meter, Variable)
                       : null;

            public async Task<IReadOnlyList<OCPPv2_1.SetVariableResult>> SetVariablesAsync(IReadOnlyList<OCPPv2_1.SetVariableEntry>  Entries,
                                                                                           OCPPv2_1.DataConsistencyModel             DataConsistencyModel,
                                                                                           CancellationToken                         CancellationToken)
            {

                var results = new OCPPv2_1.SetVariableResult[Entries.Count];

                OCPPv2_1.SetVariableResult Result(Int32 Index, OCPPv2_1.SetVariableStatus Status, String? ReasonCode = null, String? AdditionalInfo = null)

                    => results[Index] = new (
                                            AttributeStatus:      Status,
                                            Component:            Entries[Index].Data.Component,
                                            Variable:             Entries[Index].Data.Variable,
                                            AttributeType:        Entries[Index].Variable.Attributes?.Type ?? OCPPv2_1.AttributeTypes.Actual,
                                            AttributeStatusInfo:  ReasonCode is not null ? new OCPPv2_1.StatusInfo(ReasonCode, AdditionalInfo) : null
                                        );

                // Every meter of the request is checked before any is changed:
                // a request either changes every meter it names, or none.
                var changes  = new List<(String Id, MeterSettings? Changed, (String Connection, ServerPins? Pins)? ConnectionPins, MeterConnectionPlan? ConnectionPlan, Boolean OfTheEntry, Int32[] Indices)>();
                var refused  = false;
                var slots    = Node.MeterSlots();

                foreach (var group in Enumerable.Range(0, Entries.Count).GroupBy(index => (Entries[index].Component as OCPPv2_1.ModbusTLSClientController)?.Meter))
                {

                    var indices = group.ToArray();

                    if (group.Key is not String id || !slots.Contains(id))
                    {
                        foreach (var index in indices)
                            Result(index, OCPPv2_1.SetVariableStatus.UnknownComponent, "NotFound", $"This node has no meter '{group.Key}' that could be read.");
                        refused = true;
                        continue;
                    }

                    var values = new Dictionary<String, String>(StringComparer.OrdinalIgnoreCase);

                    foreach (var index in indices)
                    {

                        var name  = Entries[index].Variable.Name;
                        var value = Entries[index].Data.AttributeValue ?? "";

                        if (!OCPPv2_1.ModbusTLSClientController.TryCheck(name, value, out var refusal))
                        {
                            Result(index, OCPPv2_1.SetVariableStatus.Rejected, refusal.ReasonCode, refusal.AdditionalInfo);
                            refused = true;
                        }

                        else
                            values[name] = value;

                    }

                    if (values.Count < indices.Length)
                        continue;

                    if (!Node.TrySetMeterVariables(id, values, out var changed, out var connectionPins, out var connectionPlan, out var error))
                    {
                        foreach (var index in indices)
                            Result(index, OCPPv2_1.SetVariableStatus.Rejected, "InvalidValue", error);
                        refused = true;
                        continue;
                    }

                    // The meter's entry is written unless all that changed is
                    // of the connection it is read over: its pins, and how it
                    // signs in there.
                    changes.Add((id,
                                 changed,
                                 connectionPins,
                                 connectionPlan,
                                 values.Keys.Any(name => !MeterPinVariables.       Contains(name, StringComparer.OrdinalIgnoreCase) &&
                                                         !MeterConnectionVariables.Contains(name, StringComparer.OrdinalIgnoreCase)) ||
                                 (MeterPinVariables.Any(values.ContainsKey) && changed?.Endpoint.Over is null),
                                 indices));

                }

                if (!refused)
                {

                    var origin        = ChangeOrigin.OCPP("CSMS");
                    var readOverThen  = Node.URLsTheMetersAreReadOver();

                    foreach (var (id, changed, connectionPins, connectionPlan, ofTheEntry, indices) in changes)
                    {

                        var success   = true;
                        var notSaved  = false;
                        String? error = null;

                        if (connectionPlan is not null)
                            success = Node.TryMakeMeterConnection(connectionPlan, origin, out error, out notSaved);

                        if (success && connectionPins is { } held)
                            success = Node.Connections.TrySetPins(held.Connection, held.Pins, out error, out notSaved, origin);

                        if (success && ofTheEntry)
                            (success, error, notSaved) = await Node.SaveMeterSettingsAsync(id, changed, origin, CancellationToken);

                        foreach (var index in indices)
                            if (success)
                                Result(index, OCPPv2_1.SetVariableStatus.Accepted);
                            else
                                Result(index, OCPPv2_1.SetVariableStatus.Rejected, notSaved ? "InternalError" : "InvalidValue", error);

                    }

                    // A connection no meter is read over any more is switched
                    // off, and kept (G8).
                    Node.SwitchOffWhatNoMeterIsReadOver(readOverThen, origin);

                }

                for (var index = 0; index < Entries.Count; index++)
                    results[index] ??= Result(index, OCPPv2_1.SetVariableStatus.Rejected, "NotApplied", "Another setting of this request was refused, and none of it was changed.");

                return results;

            }

        }

        #endregion

    }

}
