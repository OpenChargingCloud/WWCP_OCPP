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

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.tests.Tariffs
{

    /// <summary>
    /// SetDefaultTariff of OCPP 2.1 as a message of its own of OCPP 1.6: a central system
    /// gives a connector of a charge point, or all of them (connector 0), a default tariff -
    /// as JSON, and over a connection, answered by the owner of the charge point or rejected
    /// by it.
    /// </summary>
    [TestFixture]
    public class SetDefaultTariffTests : AChargePointTests
    {

        #region Data

        private static readonly NetworkPath   Path          = NetworkPath.From(NetworkingNode_Id.Parse("cs"));
        private static readonly Request_Id    RequestId     = Request_Id.Parse("1");
        private static readonly Connector_Id  ConnectorId   = Connector_Id.Parse(1);
        private static readonly Connector_Id  AllOfThem     = Connector_Id.Parse(0);

        #endregion


        #region TheRequestAndItsResponseGoThroughJSONUnchanged()

        /// <summary>
        /// The request and its response, written as JSON and read again, are what they were;
        /// the connector identification is an integer, as in OCPP 1.6, 0 for all connectors,
        /// and the tariff has the shape of OCPP 2.1; a request without what it must have is
        /// refused.
        /// </summary>
        [Test]
        public void TheRequestAndItsResponseGoThroughJSONUnchanged()
        {

            var to       = SourceRouting.To(NetworkingNode_Id.Parse("cp001"));
            var request  = new SetDefaultTariffRequest(to, ConnectorId, ChangeTransactionTariffTests.ATariff());
            var json     = request.ToJSON();
            var again    = SetDefaultTariffRequest.Parse(json, RequestId, to, Path);
            var all      = SetDefaultTariffRequest.Parse(new SetDefaultTariffRequest(to, AllOfThem, ChangeTransactionTariffTests.ATariff()).ToJSON(), RequestId, to, Path);

            Assert.Multiple(() => {

                Assert.That(again.ToJSON().ToString(),                       Is.EqualTo(json.ToString()));
                Assert.That(again.ConnectorId,                               Is.EqualTo(ConnectorId));
                Assert.That(again.Tariff,                                    Is.EqualTo(request.Tariff));

                Assert.That(json["connectorId"]?.Type,                       Is.EqualTo(JTokenType.Integer));
                Assert.That(json["connectorId"]?.Value<UInt64>(),            Is.EqualTo(1));
                Assert.That(json["evseId"],                                  Is.Null);
                Assert.That(json["tariff"]?["tariffId"]?.Value<String>(),    Is.EqualTo("DE*GDF*T4711"));
                Assert.That(json["tariff"]?["currency"]?.Value<String>(),    Is.EqualTo("EUR"));
                Assert.That(json["tariff"]?["energy"]?["prices"]?.Count(),   Is.EqualTo(2));

                Assert.That(all.ConnectorId.Value,                           Is.EqualTo(0));
                Assert.That(all.ToString(),                                  Does.Contain("all connectors"));
                Assert.That(again.ToString(),                                Does.Contain("connector 1"));

                Assert.That(SetDefaultTariffRequest.TryParse(JObject.Parse("""{ "connectorId": 1 }"""),
                                                             RequestId, to, Path, out _, out var noTariff), Is.False);
                Assert.That(noTariff, Does.Contain("tariff"));

                Assert.That(SetDefaultTariffRequest.TryParse(new JObject(new JProperty("tariff", ChangeTransactionTariffTests.ATariff().ToJSON())),
                                                             RequestId, to, Path, out _, out var noConnectorId), Is.False);
                Assert.That(noConnectorId, Does.Contain("connector"));

                Assert.That(SetDefaultTariffRequest.TryParse(JObject.Parse("""{ "connectorId": 1, "tariff": { "tariffId": "T1" } }"""),
                                                             RequestId, to, Path, out _, out var noCurrency), Is.False);
                Assert.That(noCurrency, Does.Contain("currency"));

            });

            var accepted  = new SetDefaultTariffResponse(request, TariffSetStatus.Accepted);
            var refused   = new SetDefaultTariffResponse(request, TariffSetStatus.DuplicateTariffId, new NetworkTimeStatusInfo("DuplicateTariffId", "Tariff DE*GDF*T4711 is known here already."));

            Assert.Multiple(() => {

                Assert.That(SetDefaultTariffResponse.Parse(request, accepted.ToJSON(), to, Path).ToJSON().ToString(),    Is.EqualTo(accepted.ToJSON().ToString()));
                Assert.That(SetDefaultTariffResponse.Parse(request, refused. ToJSON(), to, Path).ToJSON().ToString(),    Is.EqualTo(refused. ToJSON().ToString()));
                Assert.That(SetDefaultTariffResponse.Parse(request, refused. ToJSON(), to, Path).Status,                 Is.EqualTo(TariffSetStatus.DuplicateTariffId));
                Assert.That(SetDefaultTariffResponse.Parse(request, refused. ToJSON(), to, Path).StatusInfo?.ReasonCode, Is.EqualTo("DuplicateTariffId"));

                Assert.That(accepted.ToJSON().ToString(Newtonsoft.Json.Formatting.None), Is.EqualTo("""{"status":"Accepted"}"""));

                foreach (var status in new[] { "Accepted", "Rejected", "TooManyElements", "ConditionNotSupported", "DuplicateTariffId" })
                    Assert.That(SetDefaultTariffResponse.Parse(request, new JObject(new JProperty("status", status)), to, Path).Status.ToString(),
                                Is.EqualTo(status));

                Assert.That(TariffSetStatus.Parse("DuplicateTariffId"),      Is.EqualTo(TariffSetStatus.DuplicateTariffId));
                Assert.That(TariffSetStatus.TryParse("  ", out _),           Is.False);
                Assert.That(TariffSetStatus.TryParse("rejected"),            Is.EqualTo(TariffSetStatus.Rejected));

                Assert.That(SetDefaultTariffResponse.TryParse(request, JObject.Parse("""{ }"""), to, Path, out _, out var noStatus), Is.False);
                Assert.That(noStatus, Does.Contain("status"));

            });

        }

        #endregion

        #region ACentralSystemSetsADefaultTariff_TheOwnerAnswers()

        /// <summary>
        /// SetDefaultTariff from a central system to a charge point: the owner of the charge
        /// point is asked with the connector and the tariff as they were sent, and its answer
        /// comes back - through OCPP.OUT and through the extension of the central system.
        /// </summary>
        [Test]
        public async Task ACentralSystemSetsADefaultTariff_TheOwnerAnswers()
        {

            Assert.That(testCentralSystem01,  Is.Not.Null);
            Assert.That(chargePoint1,         Is.Not.Null);

            var asked = new List<SetDefaultTariffRequest>();

            chargePoint1!.OnSetDefaultTariffByOwner = (request, ct) => {

                lock (asked)
                    asked.Add(request);

                return Task.FromResult<SetDefaultTariffResponse?>(
                           request.ConnectorId.Value <= 2
                               ? new SetDefaultTariffResponse(request, TariffSetStatus.Accepted)
                               : new SetDefaultTariffResponse(request, TariffSetStatus.Rejected, new NetworkTimeStatusInfo("UnknownConnector"))
                       );

            };

            var to        = SourceRouting.To(chargePoint1.Id);
            var set       = await testCentralSystem01!.OCPP.OUT.SetDefaultTariff(new SetDefaultTariffRequest(to, ConnectorId, ChangeTransactionTariffTests.ATariff()));
            var all       = await testCentralSystem01.SetDefaultTariff(to, AllOfThem, ChangeTransactionTariffTests.ATariff());
            var unknown   = await testCentralSystem01.SetDefaultTariff(to, Connector_Id.Parse(7), ChangeTransactionTariffTests.ATariff());

            Assert.Multiple(() => {

                Assert.That(set.Result.ResultCode,          Is.EqualTo(ResultCode.OK), set.Result.ToString());
                Assert.That(set.Status,                     Is.EqualTo(TariffSetStatus.Accepted));

                Assert.That(all.Result.ResultCode,          Is.EqualTo(ResultCode.OK), all.Result.ToString());
                Assert.That(all.Status,                     Is.EqualTo(TariffSetStatus.Accepted));

                Assert.That(unknown.Result.ResultCode,      Is.EqualTo(ResultCode.OK), unknown.Result.ToString());
                Assert.That(unknown.Status,                 Is.EqualTo(TariffSetStatus.Rejected));
                Assert.That(unknown.StatusInfo?.ReasonCode, Is.EqualTo("UnknownConnector"));

                Assert.That(asked,                          Has.Count.EqualTo(3));
                Assert.That(asked[0].ConnectorId,           Is.EqualTo(ConnectorId));
                Assert.That(asked[0].Tariff,                Is.EqualTo(ChangeTransactionTariffTests.ATariff()));
                Assert.That(asked[0].Tariff.Energy?.Prices.Select(price => price.PriceKWh), Is.EqualTo(new[] { 0.39m, 0.29m }));
                Assert.That(asked[1].ConnectorId,           Is.EqualTo(AllOfThem));
                Assert.That(asked[2].ConnectorId,           Is.EqualTo(Connector_Id.Parse(7)));

            });

        }

        #endregion

        #region AChargePointWithoutOwner_RejectsIt()

        /// <summary>
        /// A charge point with no owner to answer - or an owner that leaves it to the charge
        /// point - keeps no tariffs, and rejects a default tariff.
        /// </summary>
        [Test]
        public async Task AChargePointWithoutOwner_RejectsIt()
        {

            Assert.That(testCentralSystem01,  Is.Not.Null);
            Assert.That(chargePoint1,         Is.Not.Null);

            var to          = SourceRouting.To(chargePoint1!.Id);
            var noOwner     = await testCentralSystem01!.OCPP.OUT.SetDefaultTariff(new SetDefaultTariffRequest(to, AllOfThem, ChangeTransactionTariffTests.ATariff()));

            chargePoint1.OnSetDefaultTariffByOwner = (request, ct) => Task.FromResult<SetDefaultTariffResponse?>(null);

            var leftToIt    = await testCentralSystem01. OCPP.OUT.SetDefaultTariff(new SetDefaultTariffRequest(to, ConnectorId, ChangeTransactionTariffTests.ATariff()));

            Assert.Multiple(() => {
                Assert.That(noOwner.Result.ResultCode,   Is.EqualTo(ResultCode.OK), noOwner.Result.ToString());
                Assert.That(noOwner.Status,              Is.EqualTo(TariffSetStatus.Rejected), noOwner.ToJSON().ToString());
                Assert.That(leftToIt.Result.ResultCode,  Is.EqualTo(ResultCode.OK), leftToIt.Result.ToString());
                Assert.That(leftToIt.Status,             Is.EqualTo(TariffSetStatus.Rejected), leftToIt.ToJSON().ToString());
            });

        }

        #endregion

    }

}
