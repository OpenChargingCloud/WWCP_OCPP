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

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPPv2_1.CSMS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// What a <see cref="TestChargingStationNode"/> has in service: the charging station as a whole,
    /// its EVSEs and its connectors, each of them on its own (G03, G04).
    /// </summary>
    /// <remarks>
    /// An EVSE that is put into service again leaves a connector as it is that was taken out of
    /// service by itself. What was changed stays so when the station boots (G03.FR.08, G04.FR.09).
    ///
    /// Where a transaction is in the way, a change is noted at once and takes effect once the CSMS
    /// was told the end of the transaction (G03.FR.05, G04.FR.06). Nothing new begins meanwhile.
    /// </remarks>
    public sealed class ChargingStationAvailability
    {

        #region Data

        private readonly TestChargingStationNode station;

        #endregion

        #region Constructor(s)

        internal ChargingStationAvailability(TestChargingStationNode ChargingStation)
        {
            this.station = ChargingStation;
        }

        #endregion


        #region (internal) IsUnavailable(EVSE, Connector)

        /// <summary>
        /// Whether a connector is out of service: by itself, with its EVSE or with the whole station.
        /// </summary>
        internal Boolean IsUnavailable(ChargingStationEVSE       EVSE,
                                       ChargingStationConnector  Connector)

            => (Connector.AdminStatus != OperationalStatus.Operative && !Connector.IsChangeScheduled) ||

              ((EVSE.     AdminStatus != OperationalStatus.Operative ||
                station.  AdminStatus != OperationalStatus.Operative) && !EVSE.IsChangeScheduled);

        #endregion

        #region (internal) MayBeUsed(EVSE)

        /// <summary>
        /// Whether somebody may be authorized at an EVSE: when it is in service, and until the end
        /// of a transaction that is under way.
        /// </summary>
        internal Boolean MayBeUsed(ChargingStationEVSE EVSE)

            => station.IsInService(EVSE) ||
               EVSE.IsCharging;

        #endregion

        #region (internal) Change(Request)

        /// <summary>
        /// Take something out of service or put it into service again.
        /// </summary>
        /// <returns>What to answer, and what to do once this answer is out.</returns>
        internal (ChangeAvailabilityStatus Status, Func<Task>? Then) Change(ChangeAvailabilityRequest Request)
        {

            ChargingStationEVSE?       evse       = null;
            ChargingStationConnector?  connector  = null;

            if (Request.EVSE is not null)
            {

                if (!station.TryGetEVSE(Request.EVSE.Id, out evse))
                    return (ChangeAvailabilityStatus.Rejected, null);

                if (Request.EVSE.ConnectorId.HasValue &&
                    !evse.TryGetConnector(Request.EVSE.ConnectorId.Value, out connector))
                {
                    return (ChangeAvailabilityStatus.Rejected, null);
                }

            }

            var concerned       = evse is null
                                      ? station.EVSEs.OrderBy(candidate => candidate.Id).ToArray()
                                      : [ evse ];

            var isScheduled     = false;

            var tellTheStatus   = station.Simulator.Change(concerned, () => {

                var wasInoperative = (connector?.AdminStatus ?? evse?.AdminStatus ?? station.AdminStatus) != OperationalStatus.Operative;

                if (connector is not null)
                    connector.AdminStatus = Request.OperationalStatus;

                else if (evse is not null)
                    evse.     AdminStatus = Request.OperationalStatus;

                else
                    station.  AdminStatus = Request.OperationalStatus;

                if (Request.OperationalStatus == OperationalStatus.Operative)
                    return;

                // A transaction that has no cable yet may still get it from here.
                if (connector is not null)
                {
                    connector.IsChangeScheduled |= !wasInoperative && evse!.IsCharging &&
                                                   (connector.IsPluggedIn || !evse.Connectors.Any(other => other.IsPluggedIn));
                    isScheduled                  = connector.IsChangeScheduled;
                }

                else
                    foreach (var one in concerned)
                    {
                        one.IsChangeScheduled |= !wasInoperative && one.IsCharging;
                        isScheduled           |= one.IsChangeScheduled;
                    }

            });

            // Who was authorized and has not begun, has to go elsewhere; and an EV that is waiting
            // may begin now.
            var tellTheRest     = concerned.Select(station.Transactions.AvailabilityChanged).ToArray();

            return (isScheduled
                        ? ChangeAvailabilityStatus.Scheduled
                        : ChangeAvailabilityStatus.Accepted,

                    async () => {

                        await tellTheStatus();

                        foreach (var tell in tellTheRest)
                            await tell();

                    });

        }

        #endregion

        #region (internal) TransactionEnded(EVSE)

        /// <summary>
        /// The CSMS was told the end of a transaction: what waited for it takes effect.
        /// </summary>
        internal Task TransactionEnded(ChargingStationEVSE EVSE)

            => station.Simulator.Change(EVSE, () => {

                   EVSE.IsChangeScheduled = false;

                   foreach (var connector in EVSE.Connectors)
                       connector.IsChangeScheduled = false;

               })();

        #endregion

    }

}
