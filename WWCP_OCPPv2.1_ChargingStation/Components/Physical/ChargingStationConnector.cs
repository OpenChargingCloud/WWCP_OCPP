/*
 * Copyright (c) 2014-2025 GraphDefined GmbH <achim.friedland@graphdefined.com>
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

using System.Collections.Concurrent;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.Mail;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    #region (class) ChargingStationConnector

    /// <summary>
    /// A connector at a charging station.
    /// </summary>
    public class ChargingStationConnector
    {

        #region Data

        private readonly ChargingStationEVSE                                  parentEVSE;
        public           ComponentConfigStore                                 ComponentConfigs   = new();

        #endregion

        #region Properties
        public Connector_Id   Id               { get; }
        public ConnectorType  ConnectorType    { get; }

        /// <summary>
        /// Whether there is a cable in this connector.
        /// </summary>
        public Boolean        IsPluggedIn      { get; internal set; }

        /// <summary>
        /// What is wrong with this connector, or null when nothing is.
        /// </summary>
        public FaultType?     Fault            { get; internal set; }

        /// <summary>
        /// Whether this connector is in service, as far as it alone is concerned: its EVSE and
        /// its charging station have an operational status of their own.
        /// </summary>
        public OperationalStatus  AdminStatus          { get; set; } = OperationalStatus.Operative;

        /// <summary>
        /// Whether this connector goes out of service once the transaction here has ended.
        /// </summary>
        public Boolean            IsChangeScheduled    { get; internal set; }

        /// <summary>
        /// What keeps a plug in this connector, or null where nothing does: a cable that is
        /// attached to the charging station has no lock here, and neither has a socket for
        /// household or industrial plugs.
        /// </summary>
        public ConnectorPlugRetentionLock?  Lock       { get; }

        #endregion

        #region Controllers

        #region Generic

        public IEnumerable<T> GetComponentConfigs<T>(String         Name,
                                                     Connector_Id?  ConnectorId   = null,
                                                     String?        Instance      = null)

            where T : ComponentConfig

            => ComponentConfigs.TryGet(Name, out var controllerList)
                   ? controllerList.Where  (controller => controller.EVSE?.Id          == parentEVSE?.Id &&
                                                          controller.EVSE?.ConnectorId == Id             &&
                                                          ( Instance.IsNullOrEmpty() || ComponentConfigStore.SameInstance(controller.Instance, Instance))).
                                    Cast<T>()
                   : [];

        #endregion

        #endregion

        #region ChargingStationConnector(Id, ConnectorType, ParentEVSE = null)

        public ChargingStationConnector(ChargingStationEVSE  ParentEVSE,
                                        Connector_Id         Id,
                                        ConnectorType        ConnectorType)
        {

            this.parentEVSE     = ParentEVSE;
            this.Id             = Id;
            this.ConnectorType  = ConnectorType;

            if (HasLock(ConnectorType))
            {
                this.Lock       = new ConnectorPlugRetentionLock(new EVSE(ParentEVSE.Id, Id));
                ParentEVSE.AddComponent(this.Lock);
            }

        }

        #endregion


        #region (static) HasLock(ConnectorType)

        /// <summary>
        /// Whether a connector of the given type locks the plug of a cable.
        /// </summary>
        public static Boolean HasLock(ConnectorType ConnectorType)

            => ConnectorType == ConnectorType.sType2 ||
               ConnectorType == ConnectorType.sType3;

        #endregion


        public JObject ToJSON()
        {

            var json = JSONObject.Create(

                           new JProperty("id", Id.ToString())

                       );

            return json;

        }

    }

    #endregion

}
