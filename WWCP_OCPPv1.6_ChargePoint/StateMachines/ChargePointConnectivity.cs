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

using System.Runtime.CompilerServices;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.CP
{

    /// <summary>
    /// Whether a <see cref="TestChargePointNode"/> is online, since when it is not, and what it
    /// tells its central system once it is again.
    /// </summary>
    /// <remarks>
    /// The status of its connectors (4.9) and what else happened meanwhile is told only by a node
    /// that was booted by its simulator: any other one has an owner who does this. What its
    /// transactions still have to say (3.7) is sent in any case.
    ///
    /// It does not connect again by itself. Whoever connects it gives it a ReconnectPolicy, and it
    /// keeps trying.
    /// </remarks>
    public sealed class ChargePointConnectivity
    {

        #region Data

        private readonly TestChargePointNode                                    chargePoint;
        private readonly Object                                                 changes   = new();
        private readonly ConditionalWeakTable<IWWCPWebSocketClient, Object>     watched   = [];

        private          IWWCPWebSocketClient?                                  current;
        private          CancellationTokenSource?                               connection;
        private          Boolean                                                wasOffline;

        #endregion

        #region Properties

        /// <summary>
        /// Whether a message to the central system would go over a connection now.
        /// </summary>
        public Boolean          IsOnline
            => chargePoint.OCPP.IsConnectedTo(SourceRouting.To(NetworkingNode_Id.CentralSystem));

        /// <summary>
        /// Since when the charge point has lost its connection to the central system, or null where it has one, or
        /// never had one.
        /// </summary>
        public DateTimeOffset?  OfflineSince    { get; private set; }

        /// <summary>
        /// Cancelled once the connection there is now ends: no answer comes over it any more, and
        /// there is no need to wait for one.
        /// </summary>
        internal CancellationToken WhileConnected
        {
            get
            {
                lock (changes)
                    return OfflineSince is null
                               ? connection?.Token ?? CancellationToken.None
                               : CancellationToken.None;
            }
        }

        #endregion

        #region Constructor(s)

        internal ChargePointConnectivity(TestChargePointNode ChargePoint)
        {
            this.chargePoint = ChargePoint;
        }

        #endregion


        #region (internal) Watch(Client, IsConnected)

        /// <summary>
        /// Hear when this connection to the central system ends, and when it is there again.
        /// </summary>
        /// <param name="Client">A client that connects to the central system.</param>
        /// <param name="IsConnected">Whether it is connected already.</param>
        internal void Watch(IWWCPWebSocketClient  Client,
                            Boolean               IsConnected)
        {

            if (Client is not WebSocketClient client ||
               !watched.TryAdd(Client, client))
            {
                return;
            }

            client.OnWebSocketConnectionAccepted  += (timestamp, sender, connection, httpResponse, cancellationToken) => {
                WentOnline(Client);
                return Task.CompletedTask;
            };

            client.OnCloseMessageReceived         += (timestamp, sender, connection, frame, eventTrackingId, statusCode, reason, cancellationToken) => {
                WentOffline(Client);
                return Task.CompletedTask;
            };

            client.OnCloseMessageSent             += (timestamp, sender, connection, frame, eventTrackingId, statusCode, reason, sentStatus, cancellationToken) => {
                WentOffline(Client);
                return Task.CompletedTask;
            };

            if (IsConnected)
                WentOnline(Client);

            // Done once the connection has ended, and the client does not connect again by itself.
            client.Networking?.ContinueWith(
                networking => WentOffline(Client),
                TaskScheduler.Default
            );

        }

        #endregion

        #region (private) WentOnline(Client) / WentOffline(Client)

        private void WentOnline(IWWCPWebSocketClient Client)
        {

            lock (changes)
            {

                if (ReferenceEquals(current, Client) && OfflineSince is null)
                    return;

                wasOffline   |= OfflineSince.HasValue;
                current       = Client;
                connection    = new CancellationTokenSource();
                OfflineSince  = null;

            }

            _ = Task.Run(async () => {
                    try
                    {
                        await BackOnline();
                    }
                    catch (Exception e)
                    {
                        DebugX.LogException(e, $"{nameof(ChargePointConnectivity)}.{nameof(BackOnline)}");
                    }
                });

        }

        private void WentOffline(IWWCPWebSocketClient Client)
        {

            CancellationTokenSource? ended;

            lock (changes)
            {

                // The end of a connection that was replaced by another one is no news.
                if (!ReferenceEquals(current, Client) || OfflineSince is not null)
                    return;

                OfflineSince  = chargePoint.Now;
                ended         = connection;

            }

            // Not here and now: whoever waits goes on, and this is the middle of closing a connection.
            _ = ended?.CancelAsync();

            chargePoint.Security?.WasLost(Client);

        }

        #endregion

        #region (internal) IsUpToDate() / (private) BackOnline()

        /// <summary>
        /// The charge point is about to say everything anyway.
        /// </summary>
        internal void IsUpToDate()
        {
            lock (changes)
                wasOffline = false;
        }

        /// <summary>
        /// The charge point is online again: tell the central system what it missed.
        /// </summary>
        private async Task BackOnline()
        {

            lock (changes)
            {

                if (!wasOffline)
                    return;

                wasOffline = false;

            }

            // It says everything once the central system has accepted it.
            if (chargePoint.Simulator.IsBooting)
            {
                chargePoint.Simulator.ConnectedAgain();
                return;
            }

            if (chargePoint.Simulator.HasBooted && chargePoint.IsAccepted)
            {

                await chargePoint.Simulator.SendUntoldStatus();
                await chargePoint.FlushOfflineQueueAsync();

            }

            if (chargePoint.Simulator.HasBooted || chargePoint.Transactions.Queue.Pending.Count > 0)
                await chargePoint.Transactions.SendAll();

        }

        #endregion

    }

}
