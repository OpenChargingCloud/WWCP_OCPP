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

using NUnit.Framework;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv1_6.CP;
using cloud.charging.open.protocols.OCPPv1_6.CS;
using cloud.charging.open.protocols.OCPPv1_6.tests.ChargePoint;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.tests.Tariffs
{

    /// <summary>
    /// ChangeTransactionTariff of OCPP 2.1 as a message of its own of OCPP 1.6: a central
    /// system gives a running transaction of a charge point another tariff - as JSON, and
    /// over a connection, answered by the owner of the charge point or rejected by it.
    /// </summary>
    [TestFixture]
    public class ChangeTransactionTariffTests : AChargePointTests
    {

        #region Data

        private static readonly NetworkPath     Path           = NetworkPath.From(NetworkingNode_Id.Parse("cs"));
        private static readonly Request_Id      RequestId      = Request_Id.Parse("1");
        private static readonly Transaction_Id  TransactionId  = Transaction_Id.Parse(4711);

        /// <summary>
        /// A tariff with all a tariff can have: energy prices with conditions, tax rates,
        /// a fixed fee, an idle time price, minimum and maximum costs and a description.
        /// </summary>
        internal static Tariff ATariff()

            => new (

                   Id:            Tariff_Id.Parse("DE*GDF*T4711"),
                   Currency:      Currency.EUR,
                   Description:   new MessageContents(
                                      new MessageContent("0,39 EUR/kWh, ab 22 Uhr 0,29 EUR/kWh",  Language_Id.Parse("de"), MessageFormat.UTF8),
                                      new MessageContent("0.39 EUR/kWh, from 10 pm 0.29 EUR/kWh", Language_Id.Parse("en"), MessageFormat.UTF8)
                                  ),
                   ValidFrom:     new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero),
                   ValidTo:       new DateTimeOffset(2027, 12, 13, 12, 0, 0, TimeSpan.Zero),
                   MinCost:       new Price(1.00m, 1.19m),
                   MaxCost:       new Price(50.00m, 59.50m),

                   FixedFee:      new TariffFixed(
                                      [ new TariffFixedPrice(0.50m) ],
                                      [ new TaxRate(TaxType.VAT, Percentage.Parse(19)) ]
                                  ),

                   Energy:        new TariffEnergy(
                                      [
                                          new TariffEnergyPrice(
                                              0.39m,
                                              Conditions: new TariffConditions(
                                                              DaysOfWeek:      [ DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday ],
                                                              StartTimeOfDay:  new TimeOnly( 6, 0),
                                                              EndTimeOfDay:    new TimeOnly(22, 0),
                                                              EVSEKind:        EVSEKinds.AC,
                                                              MaxPower:        Watt.FromKW(22)
                                                          )
                                          ),
                                          new TariffEnergyPrice(
                                              0.29m,
                                              Conditions: new TariffConditions(
                                                              StartTimeOfDay:  new TimeOnly(22, 0),
                                                              EndTimeOfDay:    new TimeOnly( 6, 0),
                                                              MinEnergy:       WattHour.FromWh(1000)
                                                          )
                                          )
                                      ],
                                      [
                                          new TaxRate(TaxType.VAT,   Percentage.Parse(19)),
                                          new TaxRate(TaxType.State, Percentage.Parse(2), Stack: 1)
                                      ]
                                  ),

                   IdleTime:      new TariffTime(
                                      [
                                          new TariffTimePrice(
                                              0.10m,
                                              Conditions: new TariffConditions(
                                                              MinIdleTime:  TimeSpan.FromMinutes(30)
                                                          )
                                          )
                                      ],
                                      [ new TaxRate(TaxType.VAT, Percentage.Parse(19)) ]
                                  )

               );

        #endregion


        #region TheRequestAndItsResponseGoThroughJSONUnchanged()

        /// <summary>
        /// The request and its response, written as JSON and read again, are what they were;
        /// the transaction identification is an integer, as in OCPP 1.6, and the tariff has the
        /// shape of OCPP 2.1; a request without what it must have is refused.
        /// </summary>
        [Test]
        public void TheRequestAndItsResponseGoThroughJSONUnchanged()
        {

            var to       = SourceRouting.To(NetworkingNode_Id.Parse("cp001"));
            var request  = new ChangeTransactionTariffRequest(to, TransactionId, ATariff());
            var json     = request.ToJSON();
            var again    = ChangeTransactionTariffRequest.Parse(json, RequestId, to, Path);

            Assert.Multiple(() => {

                Assert.That(again.ToJSON().ToString(),                       Is.EqualTo(json.ToString()));
                Assert.That(again.TransactionId,                             Is.EqualTo(TransactionId));
                Assert.That(again.Tariff,                                    Is.EqualTo(request.Tariff));

                Assert.That(json["transactionId"]?.Type,                     Is.EqualTo(JTokenType.Integer));
                Assert.That(json["transactionId"]?.Value<UInt64>(),          Is.EqualTo(4711));
                Assert.That(json["tariff"]?["tariffId"]?.Value<String>(),    Is.EqualTo("DE*GDF*T4711"));
                Assert.That(json["tariff"]?["currency"]?.Value<String>(),    Is.EqualTo("EUR"));
                Assert.That(json["tariff"]?["energy"]?["prices"]?.Count(),   Is.EqualTo(2));
                Assert.That(json["tariff"]?["energy"]?["prices"]?[0]?["priceKwh"]?.Value<Decimal>(),        Is.EqualTo(0.39m));
                Assert.That(json["tariff"]?["energy"]?["prices"]?[0]?["conditions"]?["evseKind"]?.Value<String>(), Is.EqualTo("AC"));
                Assert.That(json["tariff"]?["energy"]?["taxRates"]?.Count(), Is.EqualTo(2));
                Assert.That(json["tariff"]?["fixedFee"]?["prices"]?[0]?["priceFixed"]?.Value<Decimal>(),    Is.EqualTo(0.50m));
                Assert.That(json["tariff"]?["idleTime"]?["prices"]?[0]?["priceMinute"]?.Value<Decimal>(),   Is.EqualTo(0.10m));

                Assert.That(ChangeTransactionTariffRequest.TryParse(JObject.Parse("""{ "transactionId": 4711 }"""),
                                                                    RequestId, to, Path, out _, out var noTariff), Is.False);
                Assert.That(noTariff, Does.Contain("tariff"));

                Assert.That(ChangeTransactionTariffRequest.TryParse(new JObject(new JProperty("tariff", ATariff().ToJSON())),
                                                                    RequestId, to, Path, out _, out var noTransactionId), Is.False);
                Assert.That(noTransactionId, Does.Contain("transaction"));

                Assert.That(ChangeTransactionTariffRequest.TryParse(JObject.Parse("""{ "transactionId": 4711, "tariff": { "tariffId": "T1" } }"""),
                                                                    RequestId, to, Path, out _, out var noCurrency), Is.False);
                Assert.That(noCurrency, Does.Contain("currency"));

            });

            var accepted  = new ChangeTransactionTariffResponse(request, TariffChangeStatus.Accepted);
            var refused   = new ChangeTransactionTariffResponse(request, TariffChangeStatus.NoCurrencyChange, new NetworkTimeStatusInfo("NoCurrencyChange", "The transaction is charged in EUR."));

            Assert.Multiple(() => {

                Assert.That(ChangeTransactionTariffResponse.Parse(request, accepted.ToJSON(), to, Path).ToJSON().ToString(),  Is.EqualTo(accepted.ToJSON().ToString()));
                Assert.That(ChangeTransactionTariffResponse.Parse(request, refused. ToJSON(), to, Path).ToJSON().ToString(),  Is.EqualTo(refused. ToJSON().ToString()));
                Assert.That(ChangeTransactionTariffResponse.Parse(request, refused. ToJSON(), to, Path).Status,               Is.EqualTo(TariffChangeStatus.NoCurrencyChange));
                Assert.That(ChangeTransactionTariffResponse.Parse(request, refused. ToJSON(), to, Path).StatusInfo?.ReasonCode, Is.EqualTo("NoCurrencyChange"));

                Assert.That(accepted.ToJSON().ToString(Newtonsoft.Json.Formatting.None), Is.EqualTo("""{"status":"Accepted"}"""));

                foreach (var status in new[] { "Accepted", "Rejected", "TooManyElements", "ConditionNotSupported", "TxNotFound", "NoCurrencyChange" })
                    Assert.That(ChangeTransactionTariffResponse.Parse(request, new JObject(new JProperty("status", status)), to, Path).Status.ToString(),
                                Is.EqualTo(status));

                Assert.That(ChangeTransactionTariffResponse.TryParse(request, JObject.Parse("""{ }"""), to, Path, out _, out var noStatus), Is.False);
                Assert.That(noStatus, Does.Contain("status"));

            });

        }

        #endregion

        #region ACentralSystemChangesTheTariffOfATransaction_TheOwnerAnswers()

        /// <summary>
        /// ChangeTransactionTariff from a central system to a charge point: the owner of the charge
        /// point is asked with the transaction and the tariff as they were sent, and its answer
        /// comes back - through OCPP.OUT and through the extension of the central system.
        /// </summary>
        [Test]
        public async Task ACentralSystemChangesTheTariffOfATransaction_TheOwnerAnswers()
        {

            Assert.That(testCentralSystem01,  Is.Not.Null);
            Assert.That(chargePoint1,         Is.Not.Null);

            var asked = new List<ChangeTransactionTariffRequest>();

            chargePoint1!.OnChangeTransactionTariffByOwner = (request, ct) => {

                lock (asked)
                    asked.Add(request);

                return Task.FromResult<ChangeTransactionTariffResponse?>(
                           request.TransactionId == TransactionId
                               ? new ChangeTransactionTariffResponse(request, TariffChangeStatus.Accepted)
                               : new ChangeTransactionTariffResponse(request, TariffChangeStatus.TxNotFound, new NetworkTimeStatusInfo("UnknownTransaction"))
                       );

            };

            var to        = SourceRouting.To(chargePoint1.Id);
            var changed   = await testCentralSystem01!.OCPP.OUT.ChangeTransactionTariff(new ChangeTransactionTariffRequest(to, TransactionId, ATariff()));
            var notFound  = await testCentralSystem01.ChangeTransactionTariff(to, Transaction_Id.Parse(815), ATariff());

            Assert.Multiple(() => {

                Assert.That(changed.Result.ResultCode,      Is.EqualTo(ResultCode.OK), changed.Result.ToString());
                Assert.That(changed.Status,                 Is.EqualTo(TariffChangeStatus.Accepted));

                Assert.That(notFound.Result.ResultCode,     Is.EqualTo(ResultCode.OK), notFound.Result.ToString());
                Assert.That(notFound.Status,                Is.EqualTo(TariffChangeStatus.TxNotFound));
                Assert.That(notFound.StatusInfo?.ReasonCode, Is.EqualTo("UnknownTransaction"));

                Assert.That(asked,                          Has.Count.EqualTo(2));
                Assert.That(asked[0].TransactionId,         Is.EqualTo(TransactionId));
                Assert.That(asked[0].Tariff,                Is.EqualTo(ATariff()));
                Assert.That(asked[0].Tariff.Energy?.Prices.Select(price => price.PriceKWh), Is.EqualTo(new[] { 0.39m, 0.29m }));
                Assert.That(asked[1].TransactionId,         Is.EqualTo(Transaction_Id.Parse(815)));

            });

        }

        #endregion

        #region AChargePointWithoutOwner_RejectsIt()

        /// <summary>
        /// A charge point with no owner to answer - or an owner that leaves it to the charge
        /// point - has no transactions, and rejects another tariff.
        /// </summary>
        [Test]
        public async Task AChargePointWithoutOwner_RejectsIt()
        {

            Assert.That(testCentralSystem01,  Is.Not.Null);
            Assert.That(chargePoint1,         Is.Not.Null);

            var to          = SourceRouting.To(chargePoint1!.Id);
            var noOwner     = await testCentralSystem01!.OCPP.OUT.ChangeTransactionTariff(new ChangeTransactionTariffRequest(to, TransactionId, ATariff()));

            chargePoint1.OnChangeTransactionTariffByOwner = (request, ct) => Task.FromResult<ChangeTransactionTariffResponse?>(null);

            var leftToIt    = await testCentralSystem01. OCPP.OUT.ChangeTransactionTariff(new ChangeTransactionTariffRequest(to, TransactionId, ATariff()));

            Assert.Multiple(() => {
                Assert.That(noOwner.Result.ResultCode,   Is.EqualTo(ResultCode.OK), noOwner.Result.ToString());
                Assert.That(noOwner.Status,              Is.EqualTo(TariffChangeStatus.Rejected), noOwner.ToJSON().ToString());
                Assert.That(leftToIt.Result.ResultCode,  Is.EqualTo(ResultCode.OK), leftToIt.Result.ToString());
                Assert.That(leftToIt.Status,             Is.EqualTo(TariffChangeStatus.Rejected), leftToIt.ToJSON().ToString());
            });

        }

        #endregion

    }

}
