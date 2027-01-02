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

using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.Messaging;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;
using org.GraphDefined.Vanaheimr.Norn.NTS;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.NetworkingNode;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// The key exchange of NTS over a connection of OCPP: whoever trusts its CSMS, or its local
    /// controller, needs no other certificates and no other connection for it.
    /// </summary>
    public static class TimeKeysOverOCPP
    {

        #region AsksForTimeKeys(this Node, Id, Destination = null, Priority = 0)

        /// <summary>
        /// A time server whose keys, and whose address, another node tells.
        /// </summary>
        /// <param name="Node">The node that wants to know the time.</param>
        /// <param name="Id">What the time server is called in the device model.</param>
        /// <param name="Destination">Who has the keys: the CSMS, if nobody else is named.</param>
        /// <param name="Priority">Those with the lowest priority are asked first.</param>
        public static TimeServer AsksForTimeKeys(this AOCPPNetworkingNode  Node,
                                                 String                    Id,
                                                 SourceRouting?            Destination   = null,
                                                 Byte                      Priority      = 0)

            => new (Id,
                    async cancellationToken => {

                        var response = await Node.OCPP.OUT.NTSKE(
                                                 new NTSKERequest(
                                                     Destination:        Destination ?? SourceRouting.CSMS,
                                                     RequestId:          Node.OCPP.NextRequestId,
                                                     RequestTimestamp:   Node.Now,
                                                     RequestTimeout:     Node.OCPP.DefaultRequestTimeout,
                                                     NetworkPath:        NetworkPath.From(Node.Id),
                                                     CancellationToken:  cancellationToken
                                                 )
                                             );

                        return response.Status == GenericStatus.Accepted
                                   ? response.ServerInfos.FirstOrDefault()
                                   : null;

                    },
                    Priority);

        #endregion

        #region HandOut(Server, Request, Connection, Sender, AlsoWithoutTLS = false)

        /// <summary>
        /// Hand out keys for the given time server, or say why not.
        /// </summary>
        /// <remarks>
        /// Whoever reads the keys can say what the time is. Therefore they do not leave this computer
        /// without TLS, unless the owner of the node knows that something else protects them. What is
        /// behind the next hop nobody can see from here.
        /// </remarks>
        /// <param name="Server">The time server, or null for none.</param>
        /// <param name="Request">The request.</param>
        /// <param name="Connection">The connection it came over.</param>
        /// <param name="Sender">The node that answers.</param>
        /// <param name="AlsoWithoutTLS">Whether something else protects this connection.</param>
        public static NTSKEResponse HandOut(NTSServer?           Server,
                                            NTSKERequest         Request,
                                            IMessageConnection?  Connection,
                                            NetworkingNode_Id    Sender,
                                            Boolean              AlsoWithoutTLS   = false)
        {

            NTSKEResponse Answer(GenericStatus                  Status,
                                 IEnumerable<NTSKE_ServerInfo>  Infos,
                                 StatusInfo?                    Info   = null)

                => new (Request:           Request,
                        NTSKEServerInfos:  Infos,
                        Status:            Status,
                        StatusInfo:        Info,
                        Destination:       SourceRouting.To(Request.NetworkPath.Source),
                        NetworkPath:       NetworkPath.From(Sender));


            if (Server is null)
                return Answer(GenericStatus.Rejected, [], new StatusInfo("NoTimeServer", "There is no time server here!"));

            if (!AlsoWithoutTLS && !IsProtected(Connection))
                return Answer(GenericStatus.Rejected, [], new StatusInfo("NotSecured", "There are no keys over a connection without TLS!"));

            var infos = Server.GetServerInfos().
                               Where  (info => info.AEADAlgorithm == Request.AEADAlgorithm).
                               ToArray();

            return infos.Length > 0
                       ? Answer(GenericStatus.Accepted, infos)
                       : Answer(GenericStatus.Rejected, [], new StatusInfo("UnsupportedAlgorithm", $"There are no keys for {Request.AEADAlgorithm} here!"));

        }


        private static Boolean IsProtected(IMessageConnection? Connection)

            => Connection switch {
                   null                                  => false,
                   WebSocketServerConnection connection  => connection.IsOverTLS || IsThisComputer(connection),
                   _                                     => IsThisComputer(Connection)
               };


        private static Boolean IsThisComputer(IMessageConnection Connection)

            => System.Net.IPAddress.TryParse(Connection.RemoteSocket.IPAddress.ToString().Trim('[', ']'), out var address) &&
               System.Net.IPAddress.IsLoopback(address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address);

        #endregion

    }

}
