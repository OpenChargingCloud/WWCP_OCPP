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

using cloud.charging.open.protocols.OCPP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// Something happened at the hardware of a charging station.
    /// </summary>
    /// <param name="Timestamp">When it happened.</param>
    /// <param name="Event">What happened.</param>
    /// <param name="EVSEId">At which EVSE.</param>
    /// <param name="ConnectorId">At which of its connectors, where it is about a connector.</param>
    /// <param name="IdToken">The identification token presented, where one was.</param>
    /// <param name="Reason">Why, where a reason was given.</param>
    public sealed record HardwareEvent(DateTimeOffset  Timestamp,
                                       HardwareEvents  Event,
                                       EVSE_Id         EVSEId,
                                       Connector_Id?   ConnectorId   = null,
                                       IdToken?        IdToken       = null,
                                       String?         Reason        = null);


    /// <summary>
    /// Something happened at the hardware of the given charging station.
    /// </summary>
    public delegate Task OnHardwareEventDelegate(AChargingStationNode  ChargingStation,
                                                 HardwareEvent         HardwareEvent);

}
