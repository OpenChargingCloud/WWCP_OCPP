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

using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.tests.ChargingStation;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.CSMS
{

    /// <summary>
    /// A stuck cable and how the EVSEs stand are the owner's: whoever runs the
    /// charging station knows whether somebody is charging at a connector, and
    /// what to report of it. The test station knows neither, and used to be
    /// the only one asked - so a station built on it said "Unlocked" to every
    /// UnlockConnector, and reported the test station's EVSEs.
    /// </summary>
    [TestFixture]
    public class OwnerAnswersTests : AChargingStationTests
    {

        #region AnUnlockConnector_IsTheOwnersToAnswer_AndTheNodesWhereItSaysNothing()

        /// <summary>
        /// The owner says somebody charges at EVSE 1, and that is the answer;
        /// the owner says nothing of another, and the node answers as it did.
        /// </summary>
        [Test]
        public async Task AnUnlockConnector_IsTheOwnersToAnswer_AndTheNodesWhereItSaysNothing()
        {

            Assert.That(testCSMS1,         Is.Not.Null);
            Assert.That(chargingStation1,  Is.Not.Null);

            var asked = new List<EVSE_Id>();

            chargingStation1!.OnUnlockConnectorByOwner = (request, cancellationToken) => {

                asked.Add(request.EVSEId);

                return Task.FromResult<UnlockConnectorResponse?>(
                           request.EVSEId == EVSE_Id.Parse(1)
                               ? new UnlockConnectorResponse(request, UnlockStatus.OngoingAuthorizedTransaction)
                               : null
                       );

            };

            try
            {

                var charging  = await testCSMS1!.UnlockConnector(
                                          Destination:  SourceRouting.To(chargingStation1.Id),
                                          EVSEId:       EVSE_Id.     Parse(1),
                                          ConnectorId:  Connector_Id.Parse(1)
                                      );

                var unknown   = await testCSMS1.UnlockConnector(
                                          Destination:  SourceRouting.To(chargingStation1.Id),
                                          EVSEId:       EVSE_Id.     Parse(250),
                                          ConnectorId:  Connector_Id.Parse(1)
                                      );

                Assert.Multiple(() => {
                    Assert.That(charging.Status,  Is.EqualTo(UnlockStatus.OngoingAuthorizedTransaction),  "the owner's answer did not reach the CSMS");
                    Assert.That(unknown. Status,  Is.EqualTo(UnlockStatus.UnlockFailed),                  "an owner that said nothing was not followed by the node's own answer");
                    Assert.That(asked,            Is.EqualTo(new[] { EVSE_Id.Parse(1), EVSE_Id.Parse(250) }));
                });

            }
            finally
            {
                chargingStation1.OnUnlockConnectorByOwner = null;
            }

        }

        #endregion

        #region ATriggerMessage_IsTheOwnersToAnswerFirst_AndTheNodesWhereItSaysNothing()

        /// <summary>
        /// The owner answers a trigger for a StatusNotification without an
        /// EVSE, which the node rejects; the owner says nothing of a
        /// Heartbeat, and the node answers as it did.
        /// </summary>
        [Test]
        public async Task ATriggerMessage_IsTheOwnersToAnswerFirst_AndTheNodesWhereItSaysNothing()
        {

            Assert.That(testCSMS1,         Is.Not.Null);
            Assert.That(chargingStation1,  Is.Not.Null);

            var asked = new List<MessageTrigger>();

            chargingStation1!.OnTriggerMessageByOwner = (request, cancellationToken) => {

                asked.Add(request.RequestedMessage);

                return Task.FromResult<TriggerMessageResponse?>(
                           request.RequestedMessage == MessageTrigger.StatusNotification
                               ? new TriggerMessageResponse(request, TriggerMessageStatus.Accepted)
                               : null
                       );

            };

            try
            {

                var status     = await testCSMS1!.TriggerMessage(
                                           Destination:       SourceRouting.To(chargingStation1.Id),
                                           RequestedMessage:  MessageTrigger.StatusNotification
                                       );

                var heartbeat  = await testCSMS1.TriggerMessage(
                                           Destination:       SourceRouting.To(chargingStation1.Id),
                                           RequestedMessage:  MessageTrigger.Heartbeat
                                       );

                var meters     = await testCSMS1.TriggerMessage(
                                           Destination:       SourceRouting.To(chargingStation1.Id),
                                           RequestedMessage:  MessageTrigger.MeterValues
                                       );

                Assert.Multiple(() => {
                    Assert.That(status.   Status,  Is.EqualTo(TriggerMessageStatus.Accepted),  "the owner's answer did not reach the CSMS");
                    Assert.That(heartbeat.Status,  Is.EqualTo(TriggerMessageStatus.Accepted),  "an owner that said nothing was not followed by the node's own answer");
                    Assert.That(meters.   Status,  Is.EqualTo(TriggerMessageStatus.Rejected),  "an owner that said nothing was not followed by the node's own answer");
                    Assert.That(asked,             Is.EqualTo(new[] { MessageTrigger.StatusNotification, MessageTrigger.Heartbeat, MessageTrigger.MeterValues }));
                });

            }
            finally
            {
                chargingStation1.OnTriggerMessageByOwner = null;
            }

        }

        #endregion

        #region ASetDefaultTariff_IsTheOwnersToAnswer_AndTheNodesWhereItSaysNothing()

        /// <summary>
        /// The owner keeps the tariff of EVSE 1, and refuses one for EVSE 7 it
        /// does not have; it says nothing of EVSE 2, and the node answers as
        /// it did.
        /// </summary>
        [Test]
        public async Task ASetDefaultTariff_IsTheOwnersToAnswer_AndTheNodesWhereItSaysNothing()
        {

            Assert.That(testCSMS1,         Is.Not.Null);
            Assert.That(chargingStation1,  Is.Not.Null);

            var tariff = new Tariff(
                             Id:        Tariff_Id.Parse("ADHOC@1765000000"),
                             Currency:  org.GraphDefined.Vanaheimr.Illias.Currency.EUR,
                             Energy:    new TariffEnergy(
                                            [ new TariffEnergyPrice(0.411765M) ],
                                            [ TaxRate.VAT(19) ]
                                        )
                         );

            var kept = new List<(EVSE_Id EVSE, Tariff_Id Tariff)>();

            chargingStation1!.OnSetDefaultTariffByOwner = (request, cancellationToken) => {

                if (request.EVSEId == EVSE_Id.Parse(2))
                    return Task.FromResult<SetDefaultTariffResponse?>(null);

                if (request.EVSEId == EVSE_Id.Parse(1))
                    kept.Add((request.EVSEId, request.Tariff.Id));

                return Task.FromResult<SetDefaultTariffResponse?>(
                           new SetDefaultTariffResponse(
                               request,
                               request.EVSEId == EVSE_Id.Parse(1)
                                   ? TariffSetStatus.Accepted
                                   : TariffSetStatus.Rejected
                           )
                       );

            };

            try
            {

                var one    = await testCSMS1!.SetDefaultTariff(SourceRouting.To(chargingStation1.Id), EVSE_Id.Parse(1), tariff);
                var two    = await testCSMS1.SetDefaultTariff(SourceRouting.To(chargingStation1.Id), EVSE_Id.Parse(2), tariff);
                var seven  = await testCSMS1.SetDefaultTariff(SourceRouting.To(chargingStation1.Id), EVSE_Id.Parse(7), tariff);

                Assert.Multiple(() => {
                    Assert.That(one.  Status,  Is.EqualTo(TariffSetStatus.Accepted),  "the owner's answer did not reach the CSMS");
                    Assert.That(two.  Status,  Is.EqualTo(TariffSetStatus.Accepted),  "an owner that said nothing was not followed by the node's own answer");
                    Assert.That(seven.Status,  Is.EqualTo(TariffSetStatus.Rejected),  "the owner's refusal did not reach the CSMS");
                    Assert.That(kept,          Is.EqualTo(new[] { (EVSE_Id.Parse(1), tariff.Id) }));
                });

            }
            finally
            {
                chargingStation1.OnSetDefaultTariffByOwner = null;
            }

        }

        #endregion

        #region ClearAndGetTariffs_AreTheOwnersToAnswer_AndTheNodesWhereItSaysNothing()

        /// <summary>
        /// The owner clears the tariff it keeps, and says it keeps none at
        /// EVSE 1; where it says nothing - other tariffs, EVSE 2 - the node
        /// answers as it did.
        /// </summary>
        [Test]
        public async Task ClearAndGetTariffs_AreTheOwnersToAnswer_AndTheNodesWhereItSaysNothing()
        {

            Assert.That(testCSMS1,         Is.Not.Null);
            Assert.That(chargingStation1,  Is.Not.Null);

            var keptTariff  = Tariff_Id.Parse("ADHOC@1765000000");
            var otherTariff = Tariff_Id.Parse("OTHER@1765000000");
            var cleared     = new List<Tariff_Id>();

            chargingStation1!.OnClearTariffsByOwner = (request, cancellationToken) => {

                if (!request.TariffIds.Contains(keptTariff))
                    return Task.FromResult<ClearTariffsResponse?>(null);

                cleared.Add(keptTariff);

                return Task.FromResult<ClearTariffsResponse?>(
                           new ClearTariffsResponse(
                               request,
                               [ new ClearTariffsResult(TariffClearStatus.Accepted, keptTariff) ]
                           )
                       );

            };

            chargingStation1.OnGetTariffsByOwner = (request, cancellationToken) =>

                Task.FromResult<GetTariffsResponse?>(
                    request.EVSEId == EVSE_Id.Parse(1)
                        ? new GetTariffsResponse(request, TariffGetStatus.NoTariff, [])
                        : null
                );

            try
            {

                var clearKept   = await testCSMS1!.ClearTariffs(SourceRouting.To(chargingStation1.Id), [ keptTariff ]);
                var clearOther  = await testCSMS1.ClearTariffs(SourceRouting.To(chargingStation1.Id), [ otherTariff ]);
                var getOne      = await testCSMS1.GetTariffs(SourceRouting.To(chargingStation1.Id), EVSE_Id.Parse(1));
                var getTwo      = await testCSMS1.GetTariffs(SourceRouting.To(chargingStation1.Id), EVSE_Id.Parse(2));

                Assert.Multiple(() => {
                    Assert.That(clearKept.ClearTariffsResults.Select(result => (result.TariffId, result.Status)),
                                Is.EqualTo(new[] { ((Tariff_Id?) keptTariff, TariffClearStatus.Accepted) }),  "the owner's answer did not reach the CSMS");
                    Assert.That(clearOther.ClearTariffsResults.Count(),  Is.EqualTo(1),                          "an owner that said nothing was not followed by the node's own answer");
                    Assert.That(clearOther.ClearTariffsResults.First().TariffId, Is.Not.EqualTo(keptTariff),     "an owner that said nothing was not followed by the node's own answer");
                    Assert.That(getOne.Status,                           Is.EqualTo(TariffGetStatus.NoTariff),   "the owner's answer did not reach the CSMS");
                    Assert.That(getOne.TariffAssignments,                Is.Empty);
                    Assert.That(getTwo.Status,                           Is.EqualTo(TariffGetStatus.Accepted),   "an owner that said nothing was not followed by the node's own answer");
                    Assert.That(getTwo.TariffAssignments,                Is.Not.Empty);
                    Assert.That(cleared,                                 Is.EqualTo(new[] { keptTariff }));
                });

            }
            finally
            {
                chargingStation1.OnClearTariffsByOwner = null;
                chargingStation1.OnGetTariffsByOwner   = null;
            }

        }

        #endregion

        #region AChangeTransactionTariff_IsTheOwnersToAnswer_AndTheNodesWhereItSaysNothing()

        /// <summary>
        /// The owner runs transaction "T-1" and takes the tariff for it, and
        /// knows no transaction "T-9"; it says nothing of "T-2", and the node
        /// answers as it did.
        /// </summary>
        [Test]
        public async Task AChangeTransactionTariff_IsTheOwnersToAnswer_AndTheNodesWhereItSaysNothing()
        {

            Assert.That(testCSMS1,         Is.Not.Null);
            Assert.That(chargingStation1,  Is.Not.Null);

            var tariff = new Tariff(
                             Id:        Tariff_Id.Parse("NIGHT@1765000000"),
                             Currency:  org.GraphDefined.Vanaheimr.Illias.Currency.EUR,
                             Energy:    new TariffEnergy(
                                            [ new TariffEnergyPrice(0.252101M) ],
                                            [ TaxRate.VAT(19) ]
                                        )
                         );

            var taken = new List<(Transaction_Id Transaction, Tariff_Id Tariff)>();

            chargingStation1!.OnChangeTransactionTariffByOwner = (request, cancellationToken) => {

                if (request.TransactionId == Transaction_Id.Parse("T-2"))
                    return Task.FromResult<ChangeTransactionTariffResponse?>(null);

                if (request.TransactionId == Transaction_Id.Parse("T-1"))
                    taken.Add((request.TransactionId, request.Tariff.Id));

                return Task.FromResult<ChangeTransactionTariffResponse?>(
                           new ChangeTransactionTariffResponse(
                               request,
                               request.TransactionId == Transaction_Id.Parse("T-1")
                                   ? TariffChangeStatus.Accepted
                                   : TariffChangeStatus.TxNotFound
                           )
                       );

            };

            try
            {

                var one   = await testCSMS1!.ChangeTransactionTariff(SourceRouting.To(chargingStation1.Id), Transaction_Id.Parse("T-1"), tariff);
                var two   = await testCSMS1.ChangeTransactionTariff(SourceRouting.To(chargingStation1.Id), Transaction_Id.Parse("T-2"), tariff);
                var nine  = await testCSMS1.ChangeTransactionTariff(SourceRouting.To(chargingStation1.Id), Transaction_Id.Parse("T-9"), tariff);

                Assert.Multiple(() => {
                    Assert.That(one. Status,  Is.EqualTo(TariffChangeStatus.Accepted),    "the owner's answer did not reach the CSMS");
                    Assert.That(two. Status,  Is.EqualTo(TariffChangeStatus.Accepted),    "an owner that said nothing was not followed by the node's own answer");
                    Assert.That(nine.Status,  Is.EqualTo(TariffChangeStatus.TxNotFound),  "the owner's refusal did not reach the CSMS");
                    Assert.That(taken,        Is.EqualTo(new[] { (Transaction_Id.Parse("T-1"), tariff.Id) }));
                });

            }
            finally
            {
                chargingStation1.OnChangeTransactionTariffByOwner = null;
            }

        }

        #endregion

    }

}
