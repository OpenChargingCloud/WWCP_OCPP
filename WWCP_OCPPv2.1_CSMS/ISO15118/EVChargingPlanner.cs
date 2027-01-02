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

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// What an electric vehicle needs, and where (K15 - K20).
    /// </summary>
    /// <param name="ChargingStationId">The charging station.</param>
    /// <param name="EVSEId">The EVSE.</param>
    /// <param name="Transaction">The transaction there.</param>
    /// <param name="Needs">What the vehicle needs.</param>
    /// <param name="MaxScheduleTuples">How many periods of a charging schedule the vehicle can take.</param>
    /// <param name="IsRenegotiation">Whether the vehicle has got a charging profile already, and has another wish now, or did not keep to it.</param>
    public sealed record EVChargingWish(NetworkingNode_Id  ChargingStationId,
                                        EVSE_Id            EVSEId,
                                        CSMSTransaction    Transaction,
                                        ChargingNeeds      Needs,
                                        UInt16?            MaxScheduleTuples,
                                        Boolean            IsRenegotiation);


    /// <summary>
    /// Makes the charging schedules of electric vehicles that speak ISO 15118. A site has a better one,
    /// which knows the other vehicles, the building, and the price of electricity.
    /// </summary>
    /// <remarks>
    /// The charging profile gets its id, purpose and transaction from the CSMS: the planner makes nothing
    /// but the schedules, up to three of them, which the vehicle chooses from - and exactly one for the
    /// dynamic control mode (K19.FR.07).
    /// </remarks>
    public interface IEVChargingPlanner
    {

        /// <summary>
        /// Make the charging schedules for a vehicle.
        /// </summary>
        /// <param name="Wish">What it needs.</param>
        /// <param name="CancellationToken">A token that is cancelled when the vehicle waits no longer.</param>
        /// <returns>The charging schedules, or none when there is no profile for this vehicle.</returns>
        Task<IReadOnlyList<ChargingSchedule>> Plan(EVChargingWish     Wish,
                                                   CancellationToken  CancellationToken   = default);

    }


    /// <summary>
    /// A planner for an EVSE nobody else depends on: the vehicle gets what it can take, up to a limit, until
    /// it leaves.
    /// </summary>
    /// <param name="PowerOf">The power an EVSE may have.</param>
    /// <param name="Now">The time.</param>
    public sealed class EVChargingPlanner(Func<NetworkingNode_Id, EVSE_Id, Watt>  PowerOf,
                                          Func<DateTimeOffset>                    Now) : IEVChargingPlanner
    {

        /// <summary>
        /// How long to plan for when a vehicle does not say when it leaves.
        /// </summary>
        public TimeSpan  DefaultDuration    { get; init; } = TimeSpan.FromHours(24);


        #region Plan(Wish, CancellationToken = default)

        /// <inheritdoc/>
        public Task<IReadOnlyList<ChargingSchedule>> Plan(EVChargingWish     Wish,
                                                          CancellationToken  CancellationToken   = default)
        {

            var now        = Now();
            var power      = Math.Min(PowerOf(Wish.ChargingStationId, Wish.EVSEId).Value,
                                      PowerOfTheVehicle(Wish.Needs) ?? Decimal.MaxValue);
            var isDynamic  = Wish.Needs.ControlMode == ControlModes.Dynamic;
            var limit      = ChargingRateValue.ParseWatts(Math.Floor(power));

            return Task.FromResult<IReadOnlyList<ChargingSchedule>>([
                       new ChargingSchedule(
                           ChargingSchedule_Id.Parse(1),
                           ChargingRateUnits.Watts,
                           [
                               new ChargingSchedulePeriod(
                                   TimeSpan.Zero,
                                   // Who is controlled gets a setpoint, and who plans gets a limit.
                                   Limit:          isDynamic ? null  : limit,
                                   Setpoint:       isDynamic ? limit : null,
                                   OperationMode:  isDynamic ? OperationMode.CentralSetpoint : null
                               )
                           ],
                           StartSchedule:   now,
                           Duration:        Wish.Needs.DepartureTime > now
                                                ? TimeSpan.FromSeconds(Math.Ceiling((Wish.Needs.DepartureTime.Value - now).TotalSeconds))
                                                : DefaultDuration
                       )
                   ]);

        }

        #endregion

        #region (static) PowerOfTheVehicle(Needs)

        /// <summary>
        /// What the vehicle can take, as far as it says so.
        /// </summary>
        /// <param name="Needs">What it needs.</param>
        public static Decimal? PowerOfTheVehicle(ChargingNeeds Needs)
        {

            if (Needs.V2XChargingParameters?.MaxChargePower is Watt power)
                return power.Value +
                      (Needs.V2XChargingParameters.MaxChargePower_L2?.Value ?? 0) +
                      (Needs.V2XChargingParameters.MaxChargePower_L3?.Value ?? 0);

            if (Needs.DCChargingParameters is DCChargingParameters dc)
                return dc.EVMaxPower?.Value ?? dc.EVMaxCurrent.Value * dc.EVMaxVoltage.Value;

            // The voltage is the one of a phase.
            if (Needs.ACChargingParameters is ACChargingParameters ac)
                return ac.EVMaxCurrent.Value * EVChargingSchedules.Voltage *
                           (Needs.RequestedEnergyTransferMode == EnergyTransferMode.AC_SinglePhase
                                ? 1
                                : Needs.RequestedEnergyTransferMode == EnergyTransferMode.AC_TwoPhases
                                      ? 2
                                      : 3);

            return null;

        }

        #endregion

    }

}
