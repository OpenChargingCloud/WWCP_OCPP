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

using org.GraphDefined.Vanaheimr.Hermod;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The tariffs of this node, and what its transactions cost (I01 - I12).
    /// </summary>
    public partial class TestChargingStationNode
    {

        #region Properties

        /// <summary>
        /// The tariffs of this node, or null where it knows nothing about money.
        /// </summary>
        public ChargingStationTariffs?  Tariffs    { get; private set; }

        #endregion


        #region CalculatesCosts(Settings = null)

        /// <summary>
        /// This charging station knows tariffs from now on, calculates what its transactions cost,
        /// and shows this to the EV drivers: see <see cref="ChargingStationTariffs.OnDisplay"/>.
        /// To be called before the station boots, and before <see cref="RememberIn(String)"/>.
        /// </summary>
        /// <remarks>
        /// An owner who answers for the tariffs, <see cref="OnSetDefaultTariffByOwner"/> and its
        /// neighbours, goes on to do so.
        /// </remarks>
        /// <param name="Settings">What it can do, and how it does it.</param>
        public ChargingStationTariffs CalculatesCosts(TariffCostCtrlr? Settings = null)
        {

            if (Tariffs is not null)
                throw new InvalidOperationException("This charging station calculates its costs already!");

            Tariffs = new ChargingStationTariffs(this, Settings ?? new TariffCostCtrlr());

            // There may be one that only says something.
            foreach (var component in GetComponentConfigs(nameof(TariffCostCtrlr)).ToArray())
                RemoveComponent(component.Name);

            AddComponent(Tariffs.Settings);

            return Tariffs;

        }

        #endregion

        #region (private) WireTariffs()

        /// <summary>
        /// Without tariffs, or while they are switched off (I07.FR.01, I11.FR.01).
        /// </summary>
        private Result? NoTariffs
            => Tariffs?.Settings.TariffEnabled == true
                   ? null
                   : Result.FromErrorResponse(
                         ResultCode.NotSupported,
                         "This charging station does not use tariffs!"
                     );


        private void WireTariffs()
        {

            #region OnSetDefaultTariff

            OCPP.IN.OnSetDefaultTariff += async (timestamp, sender, connection, request, ct) => {

                // The owner's to answer, where it has an answer: it keeps the
                // tariffs, and shows what they cost.
                if (OnSetDefaultTariffByOwner is not null &&
                    await OnSetDefaultTariffByOwner(request, ct) is SetDefaultTariffResponse answered)
                {
                    return answered;
                }

                if (NoTariffs is Result noTariffs)
                    return new SetDefaultTariffResponse(request, TariffSetStatus.Rejected, Result: noTariffs);

                var (status, statusInfo) = Tariffs!.SetDefaultTariff(request);

                return new SetDefaultTariffResponse(request, status, statusInfo);

            };

            #endregion

            #region OnGetTariffs

            OCPP.IN.OnGetTariffs += async (timestamp, sender, connection, request, ct) => {

                // The owner's to answer, where it has an answer: it knows the
                // tariffs it keeps.
                if (OnGetTariffsByOwner is not null &&
                    await OnGetTariffsByOwner(request, ct) is GetTariffsResponse answered)
                {
                    return answered;
                }

                if (NoTariffs is Result noTariffs)
                    return new GetTariffsResponse(request, TariffGetStatus.Rejected, Result: noTariffs);

                if (request.EVSEId?.Value > 0 && !TryGetEVSE(request.EVSEId.Value, out _))
                    return new GetTariffsResponse(request, TariffGetStatus.Rejected, StatusInfo: new StatusInfo("UnknownEvse", $"There is no EVSE {request.EVSEId}!"));

                var assignments = Tariffs!.GetTariffs(request.EVSEId);

                return new GetTariffsResponse(
                           request,
                           // I09.FR.03
                           assignments.Count > 0
                               ? TariffGetStatus.Accepted
                               : TariffGetStatus.NoTariff,
                           assignments
                       );

            };

            #endregion

            #region OnClearTariffs

            OCPP.IN.OnClearTariffs += async (timestamp, sender, connection, request, ct) => {

                // The owner's to answer, where it has an answer: it keeps the
                // tariffs, and shows what they cost.
                if (OnClearTariffsByOwner is not null &&
                    await OnClearTariffsByOwner(request, ct) is ClearTariffsResponse answered)
                {
                    return answered;
                }

                return NoTariffs is Result noTariffs
                           ? new ClearTariffsResponse(request, [ new ClearTariffsResult(TariffClearStatus.Rejected) ], Result: noTariffs)
                           : new ClearTariffsResponse(request, Tariffs!.ClearTariffs(request.TariffIds, request.EVSEId));

            };

            #endregion

            #region OnChangeTransactionTariff

            OCPP.IN.OnChangeTransactionTariff += async (timestamp, sender, connection, request, ct) => {

                // The owner's to answer, where it has an answer: it runs the
                // transaction, and charges it.
                if (OnChangeTransactionTariffByOwner is not null &&
                    await OnChangeTransactionTariffByOwner(request, ct) is ChangeTransactionTariffResponse answered)
                {
                    return answered;
                }

                if (NoTariffs is Result noTariffs)
                    return new ChangeTransactionTariffResponse(request, TariffChangeStatus.Rejected, Result: noTariffs);

                var (status, statusInfo, evse) = Tariffs!.MayChange(request);

                // I11.FR.07
                if (evse is not null)
                    AfterTheResponse(request, () => Transactions.ChangeTheTariff(evse, request.TransactionId, request.Tariff));

                return new ChangeTransactionTariffResponse(request, status, statusInfo);

            };

            OCPP.OUT.OnChangeTransactionTariffResponseSent += (timestamp, sender, connection, request, response, runtime, sentMessageResult, ct)
                => ResponseSent(request, sentMessageResult);

            #endregion

        }

        #endregion

    }

}
