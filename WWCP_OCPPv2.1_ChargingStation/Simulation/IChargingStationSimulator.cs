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
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The hands of an EV driver, the EV and the power supply of a charging station that
    /// has no hardware.
    /// </summary>
    /// <remarks>
    /// Every method says what happens at the hardware, and never what the charging station
    /// shall make of it. They return false where it cannot happen: at an EVSE the station
    /// does not have, or when a cable is plugged in where there is one already.
    /// </remarks>
    public interface IChargingStationSimulator
    {

        /// <summary>
        /// Something happened at the hardware. Told once the station knows it, and before
        /// it tells its CSMS.
        /// </summary>
        event OnHardwareEventDelegate?  OnHardwareEvent;


        /// <summary>
        /// A vehicle drives into the parking bay of the given EVSE.
        /// </summary>
        Task<Boolean> OccupyParkingBay(EVSE_Id EVSEId);

        /// <summary>
        /// The vehicle leaves the parking bay of the given EVSE.
        /// </summary>
        Task<Boolean> VacateParkingBay(EVSE_Id EVSEId);


        /// <summary>
        /// Connect the EV with the given EVSE.
        /// </summary>
        /// <param name="EVSEId">The EVSE.</param>
        /// <param name="ConnectorId">The connector to use, or null for the first one.</param>
        Task<Boolean> PlugInCable(EVSE_Id EVSEId, Connector_Id? ConnectorId = null);

        /// <summary>
        /// Disconnect the EV from the given EVSE.
        /// </summary>
        /// <param name="EVSEId">The EVSE.</param>
        /// <param name="OnlyAtTheEV">Whether the cable stays in the EVSE. Otherwise it is gone altogether, which a locked one can not.</param>
        Task<Boolean> UnplugCable(EVSE_Id EVSEId, Boolean OnlyAtTheEV = false);


        /// <summary>
        /// Let the lock of a connector fail: from now on it can neither be locked nor unlocked.
        /// </summary>
        /// <param name="EVSEId">The EVSE.</param>
        /// <param name="ConnectorId">The connector, or null for the first one.</param>
        Task<Boolean> JamLock(EVSE_Id EVSEId, Connector_Id? ConnectorId = null);

        /// <summary>
        /// The lock of a connector works again.
        /// </summary>
        /// <param name="EVSEId">The EVSE.</param>
        /// <param name="ConnectorId">The connector, or null for the first one.</param>
        Task<Boolean> RepairLock(EVSE_Id EVSEId, Connector_Id? ConnectorId = null);


        /// <summary>
        /// Present an identification token at the given EVSE, and return what the CSMS says
        /// about it, or what the station knows itself, or null when nobody said anything.
        /// </summary>
        Task<AuthorizationStatus?> PresentIdToken(EVSE_Id EVSEId, IdToken IdToken, CancellationToken CancellationToken = default);


        /// <summary>
        /// The EV is ready to charge.
        /// </summary>
        Task<Boolean> EVReadyToCharge(EVSE_Id EVSEId);

        /// <summary>
        /// The EV driver who is authorized at an EVSE does not accept the tariff that is shown
        /// (I07.FR.30, I07.FR.31, I08.FR.20, I08.FR.21). Whoever goes on, accepts it.
        /// </summary>
        /// <param name="EVSEId">The EVSE.</param>
        /// <returns>False, where nobody is authorized.</returns>
        Task<Boolean> RejectTariff(EVSE_Id EVSEId);

        /// <summary>
        /// The EV takes no energy for now.
        /// </summary>
        Task<Boolean> SuspendEV(EVSE_Id EVSEId);

        /// <summary>
        /// The EV takes energy again.
        /// </summary>
        Task<Boolean> ResumeEV(EVSE_Id EVSEId);

        /// <summary>
        /// The EVSE offers no energy for now.
        /// </summary>
        Task<Boolean> SuspendEVSE(EVSE_Id EVSEId, String? Reason = null);

        /// <summary>
        /// The EVSE offers energy again.
        /// </summary>
        Task<Boolean> ResumeEVSE(EVSE_Id EVSEId);


        /// <summary>
        /// Let the energy meter of the given EVSE show the given value. It never runs backwards.
        /// </summary>
        Task<Boolean> SetMeter(EVSE_Id EVSEId, WattHour Energy);

        /// <summary>
        /// Let the given EVSE provide the given power from now on. This is what its variable Power
        /// says, and moves no energy meter. It provides less where a charging profile limits it.
        /// </summary>
        Task<Boolean> SetPower(EVSE_Id EVSEId, Watt Power);

        /// <summary>
        /// Let the EV at the given EVSE say how full its battery is. It has to be connected.
        /// </summary>
        Task<Boolean> SetStateOfCharge(EVSE_Id EVSEId, PercentageByte StateOfCharge);


        /// <summary>
        /// Let a connector become faulty.
        /// </summary>
        /// <param name="EVSEId">The EVSE.</param>
        /// <param name="FaultType">What is wrong with it.</param>
        /// <param name="ConnectorId">The connector, or null for the first one.</param>
        Task<Boolean> SimulateFault(EVSE_Id EVSEId, FaultType FaultType, Connector_Id? ConnectorId = null);

        /// <summary>
        /// Nothing is wrong with the connector any more.
        /// </summary>
        Task<Boolean> ClearFault(EVSE_Id EVSEId, Connector_Id? ConnectorId = null);


        /// <summary>
        /// Let the inverters deviate from what they would do otherwise, because of a fault of the
        /// grid and a DER control the CSMS has set (R05).
        /// </summary>
        /// <param name="ControlType">The type of the DER control. There has to be one that counts now.</param>
        /// <param name="Fault">What is wrong with the grid.</param>
        /// <param name="ExtraInfo">Anything else the CSMS may want to know.</param>
        /// <returns>Whether this is news.</returns>
        Task<Boolean> DERControlTakesOver(DERControlType ControlType, GridEventFaultType Fault, String? ExtraInfo = null);

        /// <summary>
        /// Let no DER control influence the inverters any more.
        /// </summary>
        Task<Boolean> DERControlReleases();


        /// <summary>
        /// Boot the charging station: anew, when it runs already.
        /// </summary>
        /// <param name="Reason">Why it boots.</param>
        /// <returns>Whether the CSMS has accepted the charging station. False when it was booted once more before that.</returns>
        Task<Boolean> Boot(BootReason Reason, CancellationToken CancellationToken = default);

    }

}
