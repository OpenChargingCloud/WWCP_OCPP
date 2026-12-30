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

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// Whether a <see cref="TestChargingStationNode"/> is online, since when it is not, and what it
    /// tells its CSMS once it is again.
    /// </summary>
    /// <remarks>
    /// The status of its connectors (B04) and what else happened meanwhile is told only by a node
    /// that was booted by its simulator: any other one has an owner who does this. What its
    /// transactions still have to say (E04, E12) is sent in any case.
    /// </remarks>
    public sealed class ChargingStationConnectivity
    {

        #region Data

        private readonly TestChargingStationNode                                station;
        private readonly Object                                                 changes   = new();
        private readonly ConditionalWeakTable<IWWCPWebSocketClient, Object>     watched   = [];

        private          IWWCPWebSocketClient?                                  current;
        private          CancellationTokenSource?                               connection;
        private          TimeSpan?                                              wasOffline;

        #endregion

        #region Properties

        /// <summary>
        /// Whether a message to the CSMS would go over a connection now.
        /// </summary>
        public Boolean          IsOnline
            => station.OCPP.IsConnectedTo(SourceRouting.CSMS);

        /// <summary>
        /// Since when the station has lost its connection to the CSMS, or null where it has one, or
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

        internal ChargingStationConnectivity(TestChargingStationNode ChargingStation)
        {
            this.station = ChargingStation;
        }

        #endregion


        #region (internal) Expect(Client)

        /// <summary>
        /// This client is about to connect to the CSMS: the station is online the moment the connection
        /// is there, and before the first request of the CSMS is read. What the CSMS has missed is told
        /// later, when there is a way to it (see Watch).
        /// </summary>
        /// <param name="Client">A client that is not connected yet.</param>
        internal void Expect(IWWCPWebSocketClient Client)
        {
            if (Client is WebSocketClient client)
                client.OnWebSocketConnectionAccepted += (timestamp, sender, connection, httpResponse, cancellationToken) => {
                    HasConnected(Client);
                    return Task.CompletedTask;
                };
        }

        #endregion

        #region (internal) Watch(Client, IsConnected)

        /// <summary>
        /// Hear when this connection to the CSMS ends, and when it is there again.
        /// </summary>
        /// <param name="Client">A client that connects to the CSMS.</param>
        /// <param name="IsConnected">Whether it is connected already.</param>
        internal void Watch(IWWCPWebSocketClient  Client,
                            Boolean               IsConnected)
        {

            if (Client is not WebSocketClient client ||
               !watched.TryAdd(Client, client))
            {
                return;
            }

            // Whoever closes a connection first wants it to end. A connection that broke is told
            // as one the other side closed.
            const Int32 isOpen = 0, closedThere = 1, closedHere = 2;

            var state = isOpen;

            client.OnWebSocketConnectionAccepted  += (timestamp, sender, connection, httpResponse, cancellationToken) => {
                Interlocked.Exchange(ref state, isOpen);
                WentOnline(Client);
                return Task.CompletedTask;
            };

            client.OnCloseMessageReceived         += (timestamp, sender, connection, frame, eventTrackingId, statusCode, reason, cancellationToken) => {
                Interlocked.CompareExchange(ref state, closedThere, isOpen);
                WentOffline(Client);
                return Task.CompletedTask;
            };

            client.OnCloseMessageSent             += (timestamp, sender, connection, frame, eventTrackingId, statusCode, reason, sentStatus, cancellationToken) => {
                Interlocked.CompareExchange(ref state, closedHere, isOpen);
                WentOffline(Client);
                return Task.CompletedTask;
            };

            if (IsConnected)
                WentOnline(Client);

            // Done once the connection has ended, and the client does not connect again by itself.
            client.Networking?.ContinueWith(
                networking => {

                    WentOffline(Client);

                    if (Volatile.Read(ref state) != closedHere)
                        station.NetworkConfigurations.WasLost(Client);

                },
                TaskScheduler.Default
            );

        }

        #endregion

        #region (internal) ClockWasSet(By)

        /// <summary>
        /// The clock was wrong until now: the station is not offline for any longer because of this.
        /// </summary>
        internal void ClockWasSet(TimeSpan By)
        {
            lock (changes)
                OfflineSince += By;
        }

        #endregion

        #region (private) HasConnected(Client) / WentOnline(Client) / WentOffline(Client)

        private void HasConnected(IWWCPWebSocketClient Client)
        {
            lock (changes)
            {

                if (ReferenceEquals(current, Client) && OfflineSince is null)
                    return;

                if (OfflineSince is DateTimeOffset since)
                {

                    wasOffline  = station.Now - since;

                    // At once: the CSMS may ask before anything else is done.
                    station.SmartCharging.WasOffline(wasOffline.Value);

                }

                current         = Client;
                connection      = new CancellationTokenSource();
                OfflineSince    = null;

            }
        }

        private void WentOnline(IWWCPWebSocketClient Client)
        {

            HasConnected(Client);

            // Whoever connects sees to the rest once it is done.
            if (!station.NetworkConfigurations.IsConnecting)
                _ = Task.Run(async () => {
                        try
                        {
                            await BackOnline();
                        }
                        catch (Exception e)
                        {
                            DebugX.LogException(e, $"{nameof(ChargingStationConnectivity)}.{nameof(BackOnline)}");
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

                OfflineSince  = station.Now;
                ended         = connection;

            }

            station.Transactions. WentOffline();
            station.SmartCharging.WentOffline();

            // Not here and now: whoever waits goes on, and this is the middle of closing a connection.
            _ = ended?.CancelAsync();

        }

        #endregion

        #region (internal) IsUpToDate() / BackOnline()

        /// <summary>
        /// The station is about to say everything anyway.
        /// </summary>
        internal void IsUpToDate()
        {
            lock (changes)
                wasOffline = null;
        }

        /// <summary>
        /// The station is online again: tell the CSMS what it missed.
        /// </summary>
        internal async Task BackOnline()
        {

            TimeSpan? offline;

            lock (changes)
            {
                offline     = wasOffline;
                wasOffline  = null;
            }

            if (offline is null)
                return;

            station.SmartCharging.Apply();

            // It says everything once the CSMS has accepted it.
            if (station.Simulator.IsBooting)
            {
                station.Simulator.ConnectedAgain();
                return;
            }

            if (station.Simulator.HasBooted && station.IsAccepted)
            {

                // B04.FR.01, B04.FR.02
                if (offline > station.CommCtrlr.OfflineThreshold)
                    station.ForgetToldStatus();

                await station.SendUntoldStatus();
                await station.FlushOfflineQueueAsync();
                await station.TellOfMonitors();

            }

            await station.EventStreams. Update();
            await station.DERControls.  Update();
            await (station.BatterySwap?.Tell() ?? Task.CompletedTask);
            await station.SmartCharging.BackOnline();
            await (station.ISO15118?.BackOnline() ?? Task.CompletedTask);

            if (station.Simulator.HasBooted || station.Transactions.MessagesInQueue())
                await station.Transactions.SendAll();

        }

        #endregion

    }

}
