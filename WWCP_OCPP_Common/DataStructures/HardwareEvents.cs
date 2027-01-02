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

namespace cloud.charging.open.protocols.OCPP
{

    /// <summary>
    /// What can happen at the hardware of a charging station.
    /// </summary>
    public enum HardwareEvents
    {

        /// <summary>
        /// A vehicle drove into the parking bay.
        /// </summary>
        ParkingBayOccupied,

        /// <summary>
        /// The vehicle left the parking bay.
        /// </summary>
        ParkingBayVacated,

        /// <summary>
        /// The EV and the EVSE were connected.
        /// </summary>
        CablePluggedIn,

        /// <summary>
        /// The cable was pulled out of the EV, and is still in the EVSE.
        /// </summary>
        CableUnpluggedAtTheEV,

        /// <summary>
        /// The cable was pulled out of the EVSE.
        /// </summary>
        CableUnplugged,

        /// <summary>
        /// An identification token was presented.
        /// </summary>
        IdTokenPresented,

        /// <summary>
        /// The EV is ready to charge.
        /// </summary>
        EVReady,

        /// <summary>
        /// The EV takes no energy for now.
        /// </summary>
        EVSuspended,

        /// <summary>
        /// The EV takes energy again.
        /// </summary>
        EVResumed,

        /// <summary>
        /// The EVSE offers no energy for now.
        /// </summary>
        EVSESuspended,

        /// <summary>
        /// The EVSE offers energy again.
        /// </summary>
        EVSEResumed,

        /// <summary>
        /// The energy meter shows another value.
        /// </summary>
        MeterChanged,

        /// <summary>
        /// The EVSE provides another power.
        /// </summary>
        PowerChanged,

        /// <summary>
        /// The EV says how full its battery is.
        /// </summary>
        StateOfChargeChanged,

        /// <summary>
        /// A connector became faulty.
        /// </summary>
        FaultOccurred,

        /// <summary>
        /// A connector is no longer faulty.
        /// </summary>
        FaultCleared,

        /// <summary>
        /// A connector can neither be locked nor unlocked.
        /// </summary>
        LockJammed,

        /// <summary>
        /// A connector can be locked and unlocked again.
        /// </summary>
        LockRepaired,

        /// <summary>
        /// An EVSE was reset, and its charging station was not.
        /// </summary>
        EVSEReset

    }

}
