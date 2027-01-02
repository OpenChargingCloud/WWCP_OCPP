/*
 * Copyright (c) 2014-2027 GraphDefined GmbH <achim.friedland@graphdefined.com>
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
using System.Globalization;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// What a <see cref="TestChargingStationNode"/> still knows when its process starts the next
    /// time, as a real charging station would after a loss of power.
    /// </summary>
    /// <remarks>
    /// These are the variables the CSMS has set, what is out of service (B01.FR.07, G03.FR.08,
    /// G04.FR.09), the reservations, the local authorization list (D01), the authorization cache
    /// (C10.FR.03), the energy meters, the monitors of the CSMS and what they have seen last
    /// (N07.FR.12), and what the CSMS has not been told yet.
    ///
    /// A transaction that was under way has ended, and the CSMS is told so (E17, scenario 2). That
    /// it is resumed instead is not possible here: nobody knows what is plugged in now.
    ///
    /// No secret is written, and neither are the network connection profiles, which would be of no
    /// use without theirs: whoever starts the process again says where its CSMS is.
    /// </remarks>
    public sealed class ChargingStationMemory
    {

        #region Data

        private static readonly HashSet<String>                          notRemembered  = [ "NetworkConfiguration", nameof(SecurityCtrlr) ];

        private        readonly TestChargingStationNode                  station;
        private        readonly JSONFile                                 file;
        private        readonly ConcurrentDictionary<String,  JObject>   variables      = [];
        private        readonly ConcurrentDictionary<EVSE_Id, JObject>   evses          = [];

        #endregion

        #region Constructor(s)

        internal ChargingStationMemory(TestChargingStationNode  ChargingStation,
                                       String                   Directory)
        {
            this.station  = ChargingStation;
            this.file     = new JSONFile(Path.Combine(Directory, "station.json"));
        }

        #endregion


        #region (internal) Note(EVSE, Transaction) / Note(Request, Results)

        /// <summary>
        /// Remember an EVSE as it is now.
        /// </summary>
        /// <param name="EVSE">The EVSE, at which nothing else happens meanwhile.</param>
        /// <param name="Transaction">What there is to know about the transaction that is under way there.</param>
        internal void Note(ChargingStationEVSE  EVSE,
                           JObject?             Transaction)
        {

            evses[EVSE.Id] = JSONObject.Create(

                                       new JProperty("id",            EVSE.Id.Value),
                                       new JProperty("adminStatus",   EVSE.AdminStatus.AsText()),
                                       new JProperty("connectors",    new JObject(EVSE.Connectors.Select(connector => new JProperty(connector.Id.ToString(), connector.AdminStatus.AsText())))),

                                 EVSE.MeterReading is WattHour reading
                                     ? new JProperty("meter",         reading.Value)
                                     : null,

                                 Transaction is not null
                                     ? new JProperty("transaction",   Transaction)
                                     : null

                             );

            Save();

        }

        /// <summary>
        /// Remember the variables the CSMS has set.
        /// </summary>
        internal void Note(SetVariablesRequest              Request,
                           IReadOnlyList<SetVariableResult>  Results)
        {

            foreach (var (data, result) in Request.VariableData.Zip(Results))
            {

                if (result.AttributeStatus != SetVariableStatus.Accepted &&
                    result.AttributeStatus != SetVariableStatus.RebootRequired)
                {
                    continue;
                }

                if (notRemembered.Contains(data.Component.Name) ||
                    station.GetComponentConfigs(data.Component.Name, data.Component.EVSE).
                            Where     (component => ComponentConfigStore.SameInstance(component.Instance, data.Component.Instance)).
                            SelectMany(component => component.VariableConfigs).
                            Where     (variable  => String.Equals(variable.Name, data.Variable.Name, StringComparison.OrdinalIgnoreCase)).
                            Any       (variable  => variable.IsSecret || variable.Attributes?.Mutability == MutabilityTypes.WriteOnly))
                {
                    continue;
                }

                var component  = data.Component.ToJSON();
                var variable   = data.Variable. ToJSON();

                variables[$"{component}{variable}".ToLowerInvariant()] = new JObject(
                                                                             new JProperty("component",  component),
                                                                             new JProperty("variable",   variable),
                                                                             new JProperty("value",      data.AttributeValue)
                                                                         );

            }

            Save();

        }

        #endregion

        #region (internal) Save()

        /// <summary>
        /// Something has changed.
        /// </summary>
        internal void Save()

            => file.Write(() => new JObject(

                   new JProperty("adminStatus",   station.AdminStatus.AsText()),
                   new JProperty("monitors",      station.VariableMonitors.ToJSON()),

                   new JProperty("variables",     new JArray(variables.OrderBy(variable => variable.Key).Select(variable => variable.Value))),

                   new JProperty("evses",         new JArray(evses.    OrderBy(evse     => evse.Key).    Select(evse     => evse.    Value))),

                   new JProperty("chargingProfiles",  station.SmartCharging.ToJSON()),
                   new JProperty("derControls",       station.DERControls.  ToJSON()),
                   new JProperty("tariffs",           station.Tariffs?.     ToJSON()),

                   new JProperty("reservations",  new JArray(station.Reservations.OrderBy(reservation => reservation.Created).Select(reservation => JSONObject.Create(

                                                            new JProperty("id",             reservation.Id.ToString()),
                                                            new JProperty("idToken",        reservation.IdToken.ToJSON()),
                                                            new JProperty("expiryDate",     reservation.ExpiryDate.ToString("o")),
                                                            new JProperty("created",        reservation.Created.   ToString("o")),

                                                      reservation.EVSEId.HasValue
                                                          ? new JProperty("evse",           reservation.EVSEId.Value.Value)
                                                          : null,

                                                      reservation.GroupIdToken is not null
                                                          ? new JProperty("groupIdToken",   reservation.GroupIdToken.ToJSON())
                                                          : null,

                                                      reservation.ConnectorType.HasValue
                                                          ? new JProperty("connectorType",  reservation.ConnectorType.Value.ToString())
                                                          : null

                                                  )))),

                   new JProperty("localList",     new JObject(
                                                      new JProperty("version",  station.Authorization.LocalList.Version),
                                                      new JProperty("entries",  new JArray(station.Authorization.LocalList.Entries.Select(entry => new JObject(
                                                                                    new JProperty("idToken",  entry.IdToken),
                                                                                    new JProperty("info",     entry.Info.ToJSON())
                                                                                ))))
                                                  )),

                   new JProperty("cache",         new JArray(station.Authorization.Cache.Entries.Select(entry => new JObject(
                                                      new JProperty("idToken",  entry.IdToken),
                                                      new JProperty("info",     entry.Info.ToJSON()),
                                                      new JProperty("updated",  entry.Updated.ToString("o"))
                                                  ))))

               ));

        #endregion

        #region (private) SetAll(Data)

        private Task<IReadOnlyList<SetVariableResult>> SetAll(IEnumerable<SetVariableData> Data)

            => DeviceModel.SetVariablesAsync(
                   new SetVariablesRequest(SourceRouting.To(station.Id), Data),
                   (name, evse) => station.GetComponentConfigs(name, evse)
               );

        #endregion

        #region (internal) Restore()

        /// <summary>
        /// Know again what was known the last time.
        /// </summary>
        internal async Task Restore()
        {

            var json = file.Read() ?? [];

            #region The variables

            var data = new List<SetVariableData>();

            foreach (var variable in ObjectsOf(json["variables"]))
                if (variable["component"] is JObject componentJSON && Component.TryParse(componentJSON, out var component, out _) &&
                    variable["variable"]  is JObject variableJSON  && Variable. TryParse(variableJSON,  out var itself,    out _))
                {
                    data.Add(new SetVariableData(component, itself, variable["value"]?.Value<String>() ?? ""));
                }

            if (data.Count > 0)
            {

                var request = new SetVariablesRequest(SourceRouting.To(station.Id), data);
                var results = (await SetAll(data)).ToArray();

                // What another variable did not allow yet may be possible now.
                var again   = results.Select((result, index) => (result, index)).
                                      Where (one => one.result.AttributeStatus == SetVariableStatus.Rejected).
                                      Select(one => one.index).
                                      ToArray();

                if (again.Length > 0)
                    foreach (var (index, result) in again.Zip(await SetAll([.. again.Select(index => data[index])])))
                        results[index] = result;

                foreach (var (one, result) in data.Zip(results))
                    if (result.AttributeStatus != SetVariableStatus.Accepted &&
                        result.AttributeStatus != SetVariableStatus.RebootRequired)
                    {
                        DebugX.Log($"Charging station '{station.Id}': '{one.Component.Name}.{one.Variable.Name}' cannot be '{one.AttributeValue}' again: {result.AttributeStatus}");
                    }

                Note(request, results);

            }

            #endregion

            #region The monitors

            // What the station comes with has the same ids again.
            if (json["monitors"] is JObject monitors)
            {
                station.HardWireMonitors();
                station.VariableMonitors.Restore(
                    monitors,
                    (name, evse) => station.GetComponentConfigs(name, evse)
                );
            }

            #endregion

            #region Who may charge

            var list = json["localList"];

            if (list?["version"]?.Value<UInt64>() is UInt64 version && version > 0)
                station.Authorization.LocalList.Update(
                    IsComplete:  true,
                    Version:     version,
                    Changes:     [.. ObjectsOf(list["entries"]).Select(entry => new LocalListEntry<IdTokenInfo>(
                                                                                    entry["idToken"]!.Value<String>()!,
                                                                                    true,
                                                                                    IdTokenInfo.Parse((JObject) entry["info"]!)
                                                                                ))],
                    MaxAtOnce:   UInt32.MaxValue,
                    MaxEntries:  UInt32.MaxValue
                );

            foreach (var entry in ObjectsOf(json["cache"]))
                station.Authorization.Cache.Restore(
                    entry["idToken"]!.Value<String>()!,
                    IdTokenInfo.Parse((JObject) entry["info"]!),
                    TimeOf(entry["updated"])
                );

            #endregion

            station.SmartCharging.Restore(ObjectsOf(json["chargingProfiles"]));
            station.DERControls.  Restore(ObjectsOf(json["derControls"]));

            if (json["tariffs"] is JObject tariffs)
                station.Tariffs?. Restore(tariffs);

            #region What is in service, and the transactions that were under way

            if (json["adminStatus"]?.Value<String>() is String adminStatus)
                station.AdminStatus = OperationalStatusExtensions.Parse(adminStatus);

            foreach (var remembered in ObjectsOf(json["evses"]))
            {

                if (!station.TryGetEVSE(EVSE_Id.Parse(remembered["id"]!.Value<UInt16>()), out var evse))
                    continue;

                if (remembered["adminStatus"]?.Value<String>() is String ofTheEVSE)
                    evse.AdminStatus = OperationalStatusExtensions.Parse(ofTheEVSE);

                foreach (var connector in evse.Connectors)
                    if (remembered["connectors"]?[connector.Id.ToString()]?.Value<String>() is String ofTheConnector)
                        connector.AdminStatus = OperationalStatusExtensions.Parse(ofTheConnector);

                if (remembered["meter"]?.Value<Decimal>() is Decimal meter)
                    evse.MeterReading = WattHour.FromWh(meter);

                if (remembered["transaction"] is JObject transaction)
                    station.Transactions.WasInterrupted(evse, transaction);

            }

            #endregion

            #region The reservations

            foreach (var reservation in ObjectsOf(json["reservations"]))
                station.Restore(new Reservation(
                                    Reservation_Id.Parse(reservation["id"]!.Value<String>()!),
                                    reservation["evse"]          is JToken  evseId        ? EVSE_Id.      Parse(evseId.       Value<UInt16>())  : null,
                                    IdToken.Parse((JObject) reservation["idToken"]!),
                                    reservation["groupIdToken"]  is JObject groupIdToken  ? IdToken.      Parse(groupIdToken)                    : null,
                                    reservation["connectorType"] is JToken  connectorType ? ConnectorType.Parse(connectorType.Value<String>()!) : null,
                                    TimeOf(reservation["expiryDate"]),
                                    TimeOf(reservation["created"])
                                ));

            #endregion

            foreach (var evse in station.EVSEs)
                Note(evse, null);

        }


        private static IEnumerable<JObject> ObjectsOf(JToken? Array)
            => Array?.OfType<JObject>() ?? [];

        internal static DateTimeOffset TimeOf(JToken? Text)
            => DateTimeOffset.Parse(Text!.Value<String>()!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

        #endregion

    }

}
