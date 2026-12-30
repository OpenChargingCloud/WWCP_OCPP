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
using cloud.charging.open.protocols.OCPPv2_1.CS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// What a CSMS knows about tariffs and costs (I01 - I03, I06, I08).
    /// </summary>
    /// <remarks>
    /// The default tariffs are at the charging stations: SetDefaultTariff, GetTariffs, ClearTariffs
    /// and ChangeTransactionTariff are for the operator to send.
    /// </remarks>
    public partial class TestCSMSNode
    {

        #region Properties

        /// <summary>
        /// The tariff of an EV driver at a charging station, which calculates the costs by it
        /// (I08.FR.01). Null, or null returned, where the EV driver has none of its own.
        /// </summary>
        /// <remarks>
        /// A station that uses no tariffs may well refuse whoever has one (I08.FR.31): this has to
        /// know which stations do.
        /// </remarks>
        public Func<NetworkingNode_Id, IdToken, Tariff?>?                                            DriverTariffs                       { get; set; }

        /// <summary>
        /// The tariff by which this node calculates what a transaction costs, where the station does
        /// not. Null, or null returned, for no costs. It is asked until there is one, and this one
        /// counts from then on.
        /// </summary>
        public Func<CSMSTransaction, Tariff?>?                                                       CentralTariffs                      { get; set; }

        /// <summary>
        /// The time zone of a charging station, for the times of day of the <see cref="CentralTariffs"/>.
        /// Null, or null returned, for universal time.
        /// </summary>
        public Func<NetworkingNode_Id, TimeZoneInfo?>?                                               TimeZones                           { get; set; }

        /// <summary>
        /// What an EV driver is to read during a transaction, in the default language first
        /// (I06.FR.02). Null, or null returned, for nothing new.
        /// </summary>
        public Func<TransactionEventRequest, CSMSTransaction, IEnumerable<MessageContent>?>?         TransactionEventPersonalMessages    { get; set; }

        #endregion


        #region (private) WithTheTariffOfTheDriver(Response)

        /// <summary>
        /// Whoever may charge does so by a tariff of its own, if there is one (I08.FR.01).
        /// </summary>
        private AuthorizeResponse WithTheTariffOfTheDriver(AuthorizeResponse Response)
        {

            if (Response.Tariff             is not null ||
                Response.IdTokenInfo.Status != AuthorizationStatus.Accepted ||
                DriverTariffs?.Invoke(Response.Request.NetworkPath.Source, Response.Request.IdToken) is not Tariff tariff)
            {
                return Response;
            }

            return new AuthorizeResponse(
                       Response.Request,
                       Response.IdTokenInfo,
                       Response.CertificateStatus,
                       Response.AllowedEnergyTransfers,

                       // Such a tariff has no beginning. A signature would no longer fit, but nobody
                       // can have signed what must not be sent.
                       tariff.ValidFrom.HasValue
                           ? new Tariff(
                                 tariff.Id,
                                 tariff.Currency,
                                 tariff.Description,
                                 null,
                                 tariff.ValidTo,
                                 tariff.MinCost,
                                 tariff.MaxCost,
                                 tariff.FixedFee,
                                 tariff.ReservationFixed,
                                 tariff.ReservationTime,
                                 tariff.Energy,
                                 tariff.ChargingTime,
                                 tariff.IdleTime,
                                 CustomData: tariff.CustomData
                             )
                           : tariff,

                       Response.TransactionLimits
                   );

        }

        #endregion

        #region (private) CostsOf(Request, Transaction)

        /// <summary>
        /// What a transaction costs, so far or in the end (I02.FR.01, I03.FR.02).
        /// </summary>
        private Decimal? CostsOf(TransactionEventRequest  Request,
                                 CSMSTransaction          Transaction)
        {

            var costs = Transaction.CalculateCosts(
                            Request,
                            CentralTariffs,
                            TimeZones?.Invoke(Transaction.ChargingStationId)
                        );

            return TransactionEventTotalCost is not null
                       ? TransactionEventTotalCost(Request, Transaction)
                       : costs;

        }

        #endregion

    }

}
