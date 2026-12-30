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

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;

using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPP
{

    /// <summary>
    /// What a CSMS knows about the way its charging stations sign in: which password is the current one, and
    /// below which security profile a charging station is no longer let in.
    /// </summary>
    /// <remarks>
    /// It learns this from what it has asked for, and what the charging station has said to that. Whatever
    /// the owner of the CSMS tells its servers afterwards is what counts.
    /// </remarks>
    /// <param name="Servers">The servers of the CSMS.</param>
    public sealed class SecurityOfTheStations(Func<IEnumerable<IWWCPWebSocketServer>> Servers)
    {

        #region (private class) AStation

        private sealed class AStation
        {

            /// <summary>
            /// The security profiles of the network connection profiles the CSMS has set.
            /// </summary>
            public readonly Dictionary<Int32, Int32>  Slots     = [];

            /// <summary>
            /// The security profiles it was told to use.
            /// </summary>
            public          HashSet<Int32>            Awaited   = [];

            /// <summary>
            /// It is not let in with less than this.
            /// </summary>
            public          Int32                     Lowest;

        }

        #endregion

        #region Data

        private readonly ConcurrentDictionary<NetworkingNode_Id, AStation> stations = [];

        #endregion


        #region Watch(Server)

        /// <summary>
        /// Watch who connects to this server, and with which security profile.
        /// </summary>
        /// <param name="Server">A server of the CSMS.</param>
        public void Watch(IWWCPWebSocketServer Server)
        {

            Server.OnValidateWebSocketConnection          += (timestamp, server, connection, eventTrackingId, cancellationToken)
                => Task.FromResult(Refuse(connection));

            Server.OnNetworkingNodeNewWebSocketConnection += (timestamp, server, connection, networkingNodeId, networkingMode, subprotocols, eventTrackingId, cancellationToken) => {
                HasConnected(networkingNodeId, ProfileOf(connection));
                return Task.CompletedTask;
            };

        }

        #endregion

        #region (static) ProfileOf(Connection)

        /// <summary>
        /// The security profile of a connection.
        /// </summary>
        /// <param name="Connection">A connection of a charging station.</param>
        public static Int32 ProfileOf(WebSocketServerConnection Connection)

            => Connection switch {
                   { IsOverTLS: true, ClientCertificate: not null }     => 3,
                   { IsOverTLS: true }                                  => 2,
                   { HTTPRequest.Authorization: not null }              => 1,
                   _                                                    => 0
               };

        #endregion


        #region PasswordWasChanged(Station, Password)

        /// <summary>
        /// The charging station has accepted a new password. From now on it is let in with this one, and no
        /// longer with the old one (A01.FR.03). Only its hash is stored (A01.FR.06).
        /// </summary>
        /// <param name="Station">The charging station.</param>
        /// <param name="Password">Its new password.</param>
        public void PasswordWasChanged(NetworkingNode_Id  Station,
                                       String             Password)
        {

            var servers  = Servers().ToArray();
            var known    = servers.Where(server => server.ClientLogins.ContainsKey(Station.ToString())).ToArray();

            foreach (var server in known.Length > 0 ? known : servers)
                server.AddOrUpdateHTTPBasicAuth(Station, Password);

        }

        #endregion

        #region SlotWasSet(Station, Slot, SecurityProfile) / WillUse(Station, Slots) / WillUseProfiles(Station, SecurityProfiles)

        /// <summary>
        /// The charging station has accepted a network connection profile.
        /// </summary>
        /// <param name="Station">The charging station.</param>
        /// <param name="Slot">Its configuration slot.</param>
        /// <param name="SecurityProfile">Its security profile.</param>
        public void SlotWasSet(NetworkingNode_Id  Station,
                               Int32              Slot,
                               Int32              SecurityProfile)
        {

            var station = stations.GetOrAdd(Station, _ => new AStation());

            lock (station)
                station.Slots[Slot] = SecurityProfile;

        }

        /// <summary>
        /// The charging station has accepted a new NetworkConfigurationPriority. Of a slot this CSMS has not set
        /// nothing is known.
        /// </summary>
        /// <param name="Station">The charging station.</param>
        /// <param name="Slots">The configuration slots it is to use.</param>
        public void WillUse(NetworkingNode_Id   Station,
                            IEnumerable<Int32>  Slots)
        {

            if (!stations.TryGetValue(Station, out var station))
                return;

            Int32[] profiles;

            lock (station)
                profiles = [.. Slots.Where(station.Slots.ContainsKey).Select(slot => station.Slots[slot])];

            if (profiles.Length > 0)
                WillUseProfiles(Station, profiles);

        }

        /// <summary>
        /// The charging station has accepted to use one of these security profiles.
        /// </summary>
        /// <param name="Station">The charging station.</param>
        /// <param name="SecurityProfiles">The security profiles.</param>
        public void WillUseProfiles(NetworkingNode_Id      Station,
                                    params Int32[]         SecurityProfiles)
        {

            var station = stations.GetOrAdd(Station, _ => new AStation());

            lock (station)
            {

                station.Awaited  = [.. SecurityProfiles];

                // It may go back when it is allowed to by its own configuration (A05.FR.08, A05.FR.09).
                station.Lowest   = Math.Min(station.Lowest, SecurityProfiles.Max());

            }

        }

        #endregion

        #region (private) HasConnected(Station, SecurityProfile) / Refuse(Connection)

        /// <summary>
        /// Only now it is known that the new security profile works, and there is no way back (A05.FR.07).
        /// </summary>
        private void HasConnected(NetworkingNode_Id  Station,
                                  Int32              SecurityProfile)
        {
            if (stations.TryGetValue(Station, out var station))
            {
                lock (station)
                {
                    if (station.Awaited.Contains(SecurityProfile))
                        station.Lowest = Math.Max(station.Lowest, SecurityProfile);
                }
            }
        }

        private HTTPResponse? Refuse(WebSocketServerConnection Connection)
        {

            if (Connection.HTTPRequest is not HTTPRequest request ||
                NetworkingNode_Id.TryParse(request.Path.ToString().TrimEnd('/').Split('/').Last()) is not NetworkingNode_Id station ||
                LowestProfileOf(station) <= ProfileOf(Connection))
            {
                return null;
            }

            DebugX.Log($"The charging station '{station}' may no longer connect with the security profile {ProfileOf(Connection)}!");

            return new HTTPResponse.Builder(request) {
                       HTTPStatusCode  = HTTPStatusCode.Forbidden,
                       Date            = Timestamp.Now,
                       Connection      = ConnectionType.Close
                   }.AsImmutable;

        }

        #endregion

        #region LowestProfileOf(Station)

        /// <summary>
        /// The lowest security profile the charging station may connect with.
        /// </summary>
        /// <param name="Station">A charging station.</param>
        public Int32 LowestProfileOf(NetworkingNode_Id Station)
        {

            if (!stations.TryGetValue(Station, out var station))
                return 0;

            lock (station)
                return station.Lowest;

        }

        #endregion

        #region IsTheNameOfAnother(CommonName, Station)

        /// <summary>
        /// Whether a certificate with this common name would let the charging station in as another one.
        /// </summary>
        /// <param name="CommonName">The common name of the certificate it asks for.</param>
        /// <param name="Station">The charging station that asks.</param>
        public Boolean IsTheNameOfAnother(String?            CommonName,
                                          NetworkingNode_Id  Station)

            => CommonName is not null                                          &&
               CommonName != Station.ToString()                                &&
               Servers().Any(server => server.ClientLogins.ContainsKey(CommonName));

        #endregion

    }

}
