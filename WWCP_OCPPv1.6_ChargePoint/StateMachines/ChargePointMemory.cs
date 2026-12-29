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
using System.Globalization;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

using cloud.charging.open.protocols.OCPP;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.CP
{

    /// <summary>
    /// What a <see cref="TestChargePointNode"/> still knows when its process starts the next time, as
    /// a real charge point would after a loss of power.
    /// </summary>
    /// <remarks>
    /// These are the configuration keys the central system has changed, what is out of service (5.2),
    /// the local authorization list, the authorization cache (3.5.1), the energy meters, and what the
    /// central system has not been told yet (3.7).
    ///
    /// A transaction that was under way has ended, and the central system is told so. No secret is
    /// written: whoever starts the process again knows them.
    /// </remarks>
    public sealed class ChargePointMemory
    {

        #region Data

        private readonly TestChargePointNode                          chargePoint;
        private readonly JSONFile                                     file;
        private readonly ConcurrentDictionary<String, String>         configuration   = [];
        private readonly ConcurrentDictionary<Connector_Id, JObject>  connectors      = [];

        #endregion

        #region Constructor(s)

        internal ChargePointMemory(TestChargePointNode  ChargePoint,
                                   String               Directory)
        {
            this.chargePoint  = ChargePoint;
            this.file         = new JSONFile(Path.Combine(Directory, "chargePoint.json"));
        }

        #endregion


        #region (internal) Note(Connector, Transaction) / Note(Key, Value)

        /// <summary>
        /// Remember a connector as it is now.
        /// </summary>
        /// <param name="Connector">The connector, at which nothing else happens meanwhile.</param>
        /// <param name="Transaction">What there is to know about the transaction that is under way there.</param>
        internal void Note(ChargePointConnector  Connector,
                           JObject?              Transaction)
        {

            connectors[Connector.Id] = JSONObject.Create(

                                                 new JProperty("id",            Connector.Id.Value),
                                                 new JProperty("availability",  Connector.Availability.ToString()),

                                           Connector.MeterReading is WattHour reading
                                               ? new JProperty("meter",         reading.Value)
                                               : null,

                                           Transaction is not null
                                               ? new JProperty("transaction",   Transaction)
                                               : null

                                       );

            Save();

        }

        /// <summary>
        /// Remember a configuration key the central system has changed.
        /// </summary>
        internal void Note(String  Key,
                           String  Value)
        {
            configuration[Key] = Value;
            Save();
        }

        #endregion

        #region (internal) Save()

        /// <summary>
        /// Something has changed.
        /// </summary>
        internal void Save()

            => file.Write(() => new JObject(

                   new JProperty("availability",   chargePoint.Availability.ToString()),

                   new JProperty("configuration",  new JObject(configuration.OrderBy(key => key.Key, StringComparer.Ordinal).Select(key => new JProperty(key.Key, key.Value)))),

                   new JProperty("connectors",     new JArray (connectors.   OrderBy(connector => connector.Key).Select(connector => connector.Value))),

                   new JProperty("chargingProfiles",  chargePoint.SmartCharging.ToJSON()),

                   new JProperty("localList",      new JObject(
                                                       new JProperty("version",  chargePoint.Authorization.LocalList.Version),
                                                       new JProperty("entries",  new JArray(chargePoint.Authorization.LocalList.Entries.Select(entry => new JObject(
                                                                                     new JProperty("idTag",  entry.IdToken),
                                                                                     new JProperty("info",   entry.Info.ToJSON())
                                                                                 ))))
                                                   )),

                   new JProperty("cache",          new JArray(chargePoint.Authorization.Cache.Entries.Select(entry => new JObject(
                                                       new JProperty("idTag",    entry.IdToken),
                                                       new JProperty("info",     entry.Info.ToJSON()),
                                                       new JProperty("updated",  entry.Updated.ToString("o"))
                                                   ))))

               ));

        #endregion

        #region (internal) Restore()

        /// <summary>
        /// Know again what was known the last time.
        /// </summary>
        internal void Restore()
        {

            var json = file.Read() ?? [];

            foreach (var key in (json["configuration"] as JObject)?.Properties() ?? [])
            {

                var value = key.Value.Value<String>() ?? "";

                if (chargePoint.TryConfigure(key.Name, value, out var status))
                    configuration[key.Name] = value;

                else
                    DebugX.Log($"Charge point '{chargePoint.Id}': '{key.Name}' cannot be '{value}' again: {status}");

            }

            #region Who may charge

            var list = json["localList"];

            if (list?["version"]?.Value<UInt64>() is UInt64 version && version > 0)
                chargePoint.Authorization.LocalList.Update(
                    IsComplete:  true,
                    Version:     version,
                    Changes:     [.. ObjectsOf(list["entries"]).Select(entry => new LocalListEntry<IdTagInfo>(
                                                                                    entry["idTag"]!.Value<String>()!,
                                                                                    true,
                                                                                    IdTagInfo.Parse((JObject) entry["info"]!)
                                                                                ))],
                    MaxAtOnce:   UInt32.MaxValue,
                    MaxEntries:  UInt32.MaxValue
                );

            foreach (var entry in ObjectsOf(json["cache"]))
                chargePoint.Authorization.Cache.Restore(
                    entry["idTag"]!.Value<String>()!,
                    IdTagInfo.Parse((JObject) entry["info"]!),
                    TimeOf(entry["updated"])
                );

            #endregion

            chargePoint.SmartCharging.Restore(ObjectsOf(json["chargingProfiles"]));

            #region What is in service, and the transactions that were under way

            if (Enum.TryParse<Availabilities>(json["availability"]?.Value<String>(), out var ofTheChargePoint))
                chargePoint.Availability = ofTheChargePoint;

            foreach (var remembered in ObjectsOf(json["connectors"]))
            {

                if (chargePoint.Connectors.FirstOrDefault(connector => connector.Id.Value == remembered["id"]!.Value<UInt16>()) is not ChargePointConnector connector)
                    continue;

                if (Enum.TryParse<Availabilities>(remembered["availability"]?.Value<String>(), out var availability))
                    connector.Availability = availability;

                if (remembered["meter"]?.Value<Decimal>() is Decimal meter)
                    connector.MeterReading = WattHour.FromWh(meter);

                if (remembered["transaction"] is JObject transaction)
                    chargePoint.Transactions.WasInterrupted(connector, transaction);

            }

            #endregion

            foreach (var connector in chargePoint.Connectors)
                Note(connector, null);

        }


        private static IEnumerable<JObject> ObjectsOf(JToken? Array)
            => Array?.OfType<JObject>() ?? [];

        internal static DateTimeOffset TimeOf(JToken? Text)
            => DateTimeOffset.Parse(Text!.Value<String>()!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

        #endregion

    }

}
