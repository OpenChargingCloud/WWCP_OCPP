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

using System.Collections.Concurrent;

using org.GraphDefined.Vanaheimr.Hermod;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.WebSockets;

using cloud.charging.open.protocols.OCPPv2_1.CS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// Which charging stations this CSMS accepts, and what it takes from those it has not accepted.
    /// </summary>
    public partial class TestCSMSNode
    {

        #region Data

        /// <summary>
        /// The charging stations that were told Pending or Rejected, and what each of them was
        /// asked to send since.
        /// </summary>
        private readonly ConcurrentDictionary<NetworkingNode_Id, ConcurrentDictionary<String, Boolean>>  notAccepted   = [];

        #endregion


        #region (private) RegistrationOf(Request)

        /// <summary>
        /// Whether to accept the charging station that boots: as it was registered here or, when it
        /// is unknown, as unknown ones are to be registered. A CSMS nobody has registered anything
        /// at accepts everybody.
        /// </summary>
        private async Task<RegistrationStatus> RegistrationOf(BootNotificationRequest Request)
        {

            var status = await AccessOf(Request) switch {
                             ChargingStationAccessTypes.Allowed  => RegistrationStatus.Accepted,
                             ChargingStationAccessTypes.Pending  => RegistrationStatus.Pending,
                             _                                   => RegistrationStatus.Rejected
                         };

            // Before the answer: whoever is accepted by it may send something else right after.
            if (status == RegistrationStatus.Accepted)
            {
                notAccepted.TryRemove(Request.NetworkPath.Source, out _);
                EventStreams.Forget(Request.NetworkPath.Source);
            }
            else
                notAccepted[Request.NetworkPath.Source] = [];

            return status;

        }

        private async Task<ChargingStationAccessTypes> AccessOf(BootNotificationRequest Request)
        {

            if (!ChargingStation_Id.TryParse(Request.NetworkPath.Source.ToString(), out var chargingStationId))
                return ChargingStationAccessTypes.Denied;

            if (chargingStations.TryGetValue(chargingStationId, out var access))
                return access.ChargingStationAccessType;

            if (AutoCreatedChargingStationsAccessType is ChargingStationAccessTypes accessOfTheUnknown)
            {

                var added = await AddChargingStation(
                                      new ChargingStation(
                                          chargingStationId,
                                          0,
                                          Request.ChargingStation.VendorName,
                                          Request.ChargingStation.Model,
                                          ChargePointSerialNumber:  Request.ChargingStation.SerialNumber,
                                          FirmwareVersion:          Request.ChargingStation.FirmwareVersion
                                      ),
                                      accessOfTheUnknown
                                  );

                return added.Result == org.GraphDefined.Vanaheimr.Illias.CommandResult.Success
                           ? accessOfTheUnknown
                           : ChargingStationAccessTypes.Denied;

            }

            return chargingStations.IsEmpty
                       ? ChargingStationAccessTypes.Allowed
                       : ChargingStationAccessTypes.Denied;

        }

        #endregion

        #region (private) WireRegistration()

        private void WireRegistration()
        {

            // B02.FR.09 and B03.FR.07: a SecurityError for whatever a charging station sends that is
            // not accepted, but for what it was asked for while it is Pending.
            OCPP.IN.RegistrationGate = (connection, action, payload) =>
                action != "BootNotification"                                                                                 &&
                connection.TryGetCustomDataAs<NetworkingNode_Id>(WebSocketKeys.NetworkingNodeId) is NetworkingNode_Id station &&
                notAccepted.TryGetValue(station, out var askedFor)                                                           &&
               !askedFor.ContainsKey(action)
                    ? $"This CSMS has not accepted the charging station '{station}' yet."
                    : null;

            OCPP.OUT.OnTriggerMessageRequestSent  += (timestamp, sender, connection, request, result, ct)
                => MaySend(request.Destination.Last(), request.RequestedMessage.ToString());

            OCPP.OUT.OnGetBaseReportRequestSent   += (timestamp, sender, connection, request, result, ct)
                => MaySend(request.Destination.Last(), "NotifyReport");

            OCPP.OUT.OnGetReportRequestSent       += (timestamp, sender, connection, request, result, ct)
                => MaySend(request.Destination.Last(), "NotifyReport");

        }

        /// <summary>
        /// The given charging station was asked for something, and may send it before it is accepted.
        /// </summary>
        private Task MaySend(NetworkingNode_Id  Station,
                             String             RequestedMessage)
        {

            if (notAccepted.TryGetValue(Station, out var askedFor))
            {

                // All of the certificates are signed after the same request.
                askedFor.TryAdd(RequestedMessage.StartsWith("Sign") ? "SignCertificate" : RequestedMessage, true);

                // The status of a connector has two ways to be told.
                if (RequestedMessage == "StatusNotification")
                    askedFor.TryAdd("NotifyEvent", true);

            }

            return Task.CompletedTask;

        }

        #endregion

    }

}
