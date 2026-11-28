/*
 * Copyright (c) 2014-2026 GraphDefined GmbH <achim.friedland@graphdefined.com>
 * This file is part of WWCP OCPP <https://github.com/OpenChargingCloud/WWCP_OCPP>
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *     http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

#region Usings

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.SSH;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;

using cloud.charging.open.protocols.WWCP.WebSockets;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node.Serving
{

    /// <summary>
    /// The SSH tunnels of the station port: handed the WebSockets that ask for SSH
    /// over WebSocket ("ssh.open.charging.cloud") by the OCPP server of the port, and
    /// let in by the same door - the same logins, passwords, one-time passwords,
    /// client certificates and key pins as a station's OCPP.
    /// </summary>
    /// <remarks>
    /// A WebSocket server of WWCP, so that the door of the port guards it as it
    /// guards OCPP, and one of its own, so that a station's tunnel never takes the
    /// place of its OCPP connection: it is attached to no networking node, and none
    /// of its messages is read as OCPP.
    /// </remarks>
    public sealed class OCPPSshTunnelServer : WWCPWebSocketServer
    {

        #region Data

        private readonly SshWebSocketSessions  sessions;

        #endregion

        #region Properties

        /// <summary>
        /// How many SSH tunnels are open now.
        /// </summary>
        public Int32  SshConnections
            => sessions.Count;

        #endregion

        #region Constructor(s)

        /// <summary>
        /// The SSH tunnels of the station port, never started: the OCPP server of the
        /// port hands them their WebSockets.
        /// </summary>
        /// <param name="NetworkingNode">The networking node of the port.</param>
        /// <param name="OnConnection">What to do with every tunnel a station opens.</param>
        /// <param name="HTTPServiceName">The HTTP service name of the port.</param>
        /// <param name="PingEvery">The ping interval of the port.</param>
        public OCPPSshTunnelServer(INetworkingNode                NetworkingNode,
                                   SshWebSocketConnectionHandler  OnConnection,
                                   String?                        HTTPServiceName   = null,
                                   TimeSpan?                      PingEvery         = null)

            : base(NetworkingNode,
                   HTTPServerName:         HTTPServiceName,
                   Description:            I18NString.Create("The SSH tunnels of the charging stations"),
                   RequireAuthentication:  false,
                   SecWebSocketProtocols:  [ SshOverWebSocket.Subprotocol ],
                   WebSocketPingEvery:     PingEvery,
                   AutoStart:              false)

        {

            sessions = new SshWebSocketSessions(this, OnConnection, () => SshOverWebSocket.DefaultMessageSize, () => SshOverWebSocket.DefaultReceiveBuffer, Logger);

        }

        #endregion


        #region ProcessBinaryMessage (Timestamp, Server, Connection, EventTrackingId, BinaryFrame, BinaryMessage, CancellationToken)

        /// <summary>
        /// The bytes of the SSH stream, and never a message of OCPP.
        /// </summary>
        public override Task ProcessBinaryMessage(DateTimeOffset             Timestamp,
                                                  AWebSocketEndpoint         Server,
                                                  WebSocketServerConnection  Connection,
                                                  EventTracking_Id           EventTrackingId,
                                                  WebSocketFrame             BinaryFrame,
                                                  Byte[]                     BinaryMessage,
                                                  CancellationToken          CancellationToken)

            => sessions.BinaryReceived(Connection, BinaryMessage, CancellationToken);

        #endregion

        #region ProcessTextMessage   (Timestamp, Server, Connection, EventTrackingId, TextFrame,   TextMessage,   CancellationToken)

        /// <summary>
        /// A text message: SSH is carried in binary messages alone, and the connection is closed with 1003.
        /// </summary>
        public override Task ProcessTextMessage(DateTimeOffset             Timestamp,
                                                AWebSocketEndpoint         Server,
                                                WebSocketServerConnection  Connection,
                                                EventTracking_Id           EventTrackingId,
                                                WebSocketFrame             TextFrame,
                                                String                     TextMessage,
                                                CancellationToken          CancellationToken)

            => sessions.TextReceived(Connection, CancellationToken);

        #endregion


        #region DisposeAsync()

        /// <summary>
        /// Close every tunnel, and wait for what ran on them to end.
        /// </summary>
        public override async ValueTask DisposeAsync()
        {

            await sessions.CloseAllAsync().ConfigureAwait(false);

            await base.DisposeAsync().ConfigureAwait(false);

        }

        #endregion

    }

}
