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

namespace cloud.charging.open.protocols.OCPPv1_6.CP
{

    /// <summary>
    /// The hands of an EV driver, the EV and the power supply of a charge point that has no hardware.
    /// </summary>
    /// <remarks>
    /// Every method says what happens at the hardware, and never what the charge point shall make of
    /// it. They return false where it cannot happen: at a connector the charge point does not have, or
    /// when a cable is plugged in where there is one already.
    /// </remarks>
    public interface IChargePointSimulator
    {

        /// <summary>
        /// Something happened at the hardware. Told once the charge point knows it, and before it
        /// tells its central system.
        /// </summary>
        event OnHardwareEventDelegate?  OnHardwareEvent;


        /// <summary>
        /// A vehicle drives into the parking bay of the given connector.
        /// </summary>
        Task<Boolean> OccupyParkingBay(Connector_Id ConnectorId);

        /// <summary>
        /// The vehicle leaves the parking bay of the given connector.
        /// </summary>
        Task<Boolean> VacateParkingBay(Connector_Id ConnectorId);


        /// <summary>
        /// Connect the EV with the given connector.
        /// </summary>
        Task<Boolean> PlugInCable(Connector_Id ConnectorId);

        /// <summary>
        /// Disconnect the EV from the given connector.
        /// </summary>
        /// <param name="ConnectorId">The connector.</param>
        /// <param name="OnlyAtTheEV">Whether the cable stays in the connector. Otherwise it is gone altogether, which a locked one can not.</param>
        Task<Boolean> UnplugCable(Connector_Id ConnectorId, Boolean OnlyAtTheEV = false);


        /// <summary>
        /// Let the lock of a connector fail: from now on it can neither be locked nor unlocked.
        /// </summary>
        Task<Boolean> JamLock(Connector_Id ConnectorId);

        /// <summary>
        /// The lock of a connector works again.
        /// </summary>
        Task<Boolean> RepairLock(Connector_Id ConnectorId);


        /// <summary>
        /// Present an identification tag at the given connector, and return what the central system
        /// says about it, or null when it was not asked, or did not answer.
        /// </summary>
        Task<AuthorizationStatus?> PresentIdTag(Connector_Id ConnectorId, IdToken IdTag, CancellationToken CancellationToken = default);


        /// <summary>
        /// The EV is ready to charge.
        /// </summary>
        Task<Boolean> EVReadyToCharge(Connector_Id ConnectorId);

        /// <summary>
        /// The EV takes no energy for now.
        /// </summary>
        Task<Boolean> SuspendEV(Connector_Id ConnectorId);

        /// <summary>
        /// The EV takes energy again.
        /// </summary>
        Task<Boolean> ResumeEV(Connector_Id ConnectorId);

        /// <summary>
        /// The charge point offers no energy at the given connector for now.
        /// </summary>
        Task<Boolean> SuspendEVSE(Connector_Id ConnectorId, String? Reason = null);

        /// <summary>
        /// The charge point offers energy at the given connector again.
        /// </summary>
        Task<Boolean> ResumeEVSE(Connector_Id ConnectorId);


        /// <summary>
        /// Let the energy meter of the given connector show the given value. It never runs backwards.
        /// </summary>
        Task<Boolean> SetMeter(Connector_Id ConnectorId, WattHour Energy);


        /// <summary>
        /// Let a connector become faulty.
        /// </summary>
        /// <param name="ConnectorId">The connector.</param>
        /// <param name="ErrorCode">What is wrong with it.</param>
        Task<Boolean> SimulateFault(Connector_Id ConnectorId, ChargePointErrorCodes ErrorCode);

        /// <summary>
        /// Nothing is wrong with the connector any more.
        /// </summary>
        Task<Boolean> ClearFault(Connector_Id ConnectorId);


        /// <summary>
        /// Boot the charge point: anew, when it runs already.
        /// </summary>
        /// <param name="AfterAReset">Whether it boots after a reset. Otherwise its power came back.</param>
        /// <returns>Whether the central system has accepted the charge point. False when it was booted once more before that.</returns>
        Task<Boolean> Boot(Boolean AfterAReset = false, CancellationToken CancellationToken = default);

    }

}
