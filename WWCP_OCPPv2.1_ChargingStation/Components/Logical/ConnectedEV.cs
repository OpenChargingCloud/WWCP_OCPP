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
using cloud.charging.open.protocols.OCPPv2_1.CS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// The vehicle at an EVSE, as far as it told something about itself by ISO 15118 (part 2, 2.16.1).
    /// </summary>
    /// <remarks>
    /// Without a vehicle, Available is false and everything else is empty.
    /// </remarks>
    public class ConnectedEV : ComponentConfig
    {

        #region Constructor(s)

        /// <summary>
        /// Create the component of an EVSE.
        /// </summary>
        /// <param name="EVSEId">The EVSE.</param>
        /// <param name="Vehicle">The vehicle there, or null.</param>
        public ConnectedEV(EVSE_Id                  EVSEId,
                           Func<ConnectedVehicle?>  Vehicle)

            : base(nameof(ConnectedEV),
                   EVSE:         new EVSE(EVSEId),
                   Description:  I18NString.Create("The connected vehicle."))

        {

            Add("Available",       DataTypes.Boolean,   vehicle => "true",                                          "Whether there is a vehicle that speaks ISO 15118.", Otherwise: "false");
            Add("VehicleId",       DataTypes.String,    vehicle => vehicle.VehicleId,                               "The EVCCID of the vehicle.");
            Add("ProtocolAgreed",  DataTypes.String,    vehicle => vehicle.ProtocolAgreed,                          "The version of ISO 15118 the vehicle and the station have agreed upon.");
            Add("DepartureTime",   DataTypes.DateTime,  vehicle => vehicle.Needs?.DepartureTime?.ToISO8601(),       "When the vehicle wants to leave.");

            for (var i = 0; i < 20; i++)
            {
                var index = i;
                Add("ProtocolSupportedByEV", DataTypes.String, vehicle => vehicle.ProtocolsSupported.ElementAtOrDefault(index), "A version of ISO 15118 the vehicle knows.", (index + 1).ToString());
            }


            void Add(String                           Name,
                     DataTypes                        DataType,
                     Func<ConnectedVehicle, String?>  Value,
                     String                           Description,
                     String?                          Instance    = null,
                     String                           Otherwise   = "")

                => variableConfigs.Add(
                       new VariableConfig(
                           Name:             Name,
                           ValueGetter:      () => Vehicle() is ConnectedVehicle vehicle
                                                       ? Value(vehicle) ?? ""
                                                       : Otherwise,
                           Instance:         Instance,
                           Attributes:       new VariableAttribute(Mutability: MutabilityTypes.ReadOnly),
                           Characteristics:  new VariableCharacteristics(DataType),
                           Description:      I18NString.Create(Description)
                       )
                   );

        }

        #endregion

    }

}
