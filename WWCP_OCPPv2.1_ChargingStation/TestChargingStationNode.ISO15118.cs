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

using cloud.charging.open.protocols.WWCP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// Vehicles that speak ISO 15118.
    /// </summary>
    public partial class TestChargingStationNode
    {

        #region Properties

        /// <summary>
        /// The vehicles that speak ISO 15118, or null when this station does not.
        /// </summary>
        public ChargingStationISO15118?  ISO15118    { get; private set; }

        #endregion


        #region SpeaksISO15118(...)

        /// <summary>
        /// This charging station has a SECC from now on. To be called before the station boots, and after
        /// <see cref="KeepsItsCertificates"/> where it does both.
        /// </summary>
        /// <param name="Protocols">The versions of ISO 15118 it speaks, the one it likes best first: "&lt;uri&gt;,&lt;major&gt;,&lt;minor&gt;".</param>
        /// <param name="ContractValidationOffline">Whether a vehicle can charge with its contract certificate while the station is offline. Nobody knows then whether it was revoked.</param>
        /// <param name="CentralContractValidationAllowed">Whether the CSMS checks contract certificates whose root the station does not have.</param>
        public ChargingStationISO15118 SpeaksISO15118(IEnumerable<String>?  Protocols                          = null,
                                                      Boolean               ContractValidationOffline          = false,
                                                      Boolean               CentralContractValidationAllowed   = false)
        {

            if (ISO15118 is not null)
                throw new InvalidOperationException("This charging station speaks ISO 15118 already!");

            ISO15118 = new ChargingStationISO15118(
                           this,
                           Protocols ?? [
                                            "urn:iso:std:iso:15118:-20:DC,1,0",
                                            "urn:iso:std:iso:15118:-20:AC,1,0",
                                            "urn:iso:15118:2:2013:MsgDef,2,0"
                                        ],
                           ContractValidationOffline,
                           CentralContractValidationAllowed
                       );

            AddComponent(ISO15118.Settings);

            Authorization.Settings.AlsoSupports(IdTokenType.eMAID);

            foreach (var evse in EVSEs)
                evse.AddComponent(new ConnectedEV(evse.Id, () => ISO15118.VehicleAt(evse.Id)));

            return ISO15118;

        }

        #endregion

    }

}
