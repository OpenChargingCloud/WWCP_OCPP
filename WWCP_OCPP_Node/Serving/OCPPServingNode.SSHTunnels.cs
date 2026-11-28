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

using System.Collections.Concurrent;
using System.Security.Cryptography;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.SSH;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.WebSockets;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.Node.Web;
using cloud.charging.open.protocols.OCPP.Node.Serving;

using OCPPv1_6 = cloud.charging.open.protocols.OCPPv1_6;
using OCPPv2_1 = cloud.charging.open.protocols.OCPPv2_1;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// SSH to a charging station through this node: <c>ssh -J operator@csms operator@CP001</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The operator signs in to this node's SSH server with an account that may run
    /// <see cref="SSHTunnelsResource"/> - systemadmin alone, unless a role says more -
    /// and asks it, as a jump host, for the station by its name. This node asks the
    /// station with OpenSSHTunnel to open a tunnel to it: SSH over WebSocket, on the
    /// station port, let in by the same door as the station's OCPP, and only for the
    /// station it was asked of, with the tunnel's id, before it expires. The
    /// operator's channel is then relayed to the tunnel, and SSH runs end to end
    /// between the operator and the station: this node sees neither the station's
    /// SSH nor the operator's login there.
    /// </para>
    /// <para>
    /// Nothing is listened on for it but the station port, and nothing reaches the
    /// station from outside: the station connects out, as it does for OCPP.
    /// </para>
    /// </remarks>
    public abstract partial class OCPPServingNode
    {

        #region Data

        /// <summary>
        /// The resource of the role model an account needs to run for a tunnel to a
        /// station.
        /// </summary>
        public const String  SSHTunnelsResource     = "ssh-tunnels";

        /// <summary>
        /// The query parameter of the URL of a tunnel that names it.
        /// </summary>
        public const String  SSHTunnelParameter     = "sshTunnel";

        /// <summary>
        /// How long a station is given to open its tunnel.
        /// </summary>
        public static readonly TimeSpan  SSHTunnelValidFor  = TimeSpan.FromSeconds(30);

        /// <summary>
        /// The tunnels asked for and not yet opened, by their ids.
        /// </summary>
        private readonly ConcurrentDictionary<String, PendingSSHTunnel>  pendingSSHTunnels  = new ();

        /// <summary>
        /// The SSH tunnels of the station port, where this node opens tunnels.
        /// </summary>
        private OCPPSshTunnelServer?  sshTunnelServer;

        #endregion

        #region Properties

        /// <summary>
        /// What an account needs to open a tunnel to a station.
        /// </summary>
        public static Permission  SSHTunnelsPermission
            => Permission.Run(SSHTunnelsResource);

        /// <summary>
        /// Whether this kind of node opens SSH tunnels to the stations it serves:
        /// the kinds that list <see cref="SSHTunnelsResource"/> among their resources.
        /// </summary>
        protected virtual Boolean  OpensSSHTunnels
            => false;

        /// <summary>
        /// How many SSH tunnels to stations are open now.
        /// </summary>
        public Int32  OpenSSHTunnels
            => sshTunnelServer?.SshConnections ?? 0;

        #endregion


        #region (private) PendingSSHTunnel

        /// <summary>
        /// A tunnel asked of a station: opened once the station has connected with it,
        /// and done once the operator's channel has ended.
        /// </summary>
        private sealed class PendingSSHTunnel(String             Id,
                                              NetworkingNode_Id  Station,
                                              DateTimeOffset     ValidUntil)
        {

            public String                                          Id          { get; } = Id;
            public NetworkingNode_Id                               Station     { get; } = Station;
            public DateTimeOffset                                  ValidUntil  { get; } = ValidUntil;

            public TaskCompletionSource<SshWebSocketConnection>   Opened      { get; } = new (TaskCreationOptions.RunContinuationsAsynchronously);
            public TaskCompletionSource                            Done        { get; } = new (TaskCreationOptions.RunContinuationsAsynchronously);

        }

        #endregion


        #region (private) BuildSSHTunnelServer(Settings)

        /// <summary>
        /// The SSH tunnels on the station port, where this kind opens them: behind the
        /// door of the port, and handed their WebSockets by its OCPP server.
        /// </summary>
        private void BuildSSHTunnelServer(WebSocketServerConfiguration Settings)
        {

            if (!OpensSSHTunnels || ocppWebSocketServer is null)
                return;

            // Of the servers built before, which hand it nothing any more.
            if (sshTunnelServer is OCPPSshTunnelServer before)
                _ = before.DisposeAsync().AsTask();

            sshTunnelServer = new OCPPSshTunnelServer(
                                  Node21,
                                  TunnelOpened,
                                  $"OpenChargingCloud {Kind.Product} v{Version}",
                                  Settings.PingEvery
                              );

            StationSignIns.Guard(sshTunnelServer);

            ocppWebSocketServer.RouteBySubprotocol(sshTunnelServer);

        }

        #endregion

        #region (private) TunnelOpened(Connection, CancellationToken)

        /// <summary>
        /// A station has connected with a tunnel: handed to whoever waits for it, where
        /// it was asked of this station and has not expired - and kept open until the
        /// operator's channel has ended. Anything else is closed at once.
        /// </summary>
        private async Task TunnelOpened(SshWebSocketConnection  Connection,
                                        CancellationToken       CancellationToken)
        {

            var tunnelId = Connection.HTTPRequest?.QueryString.GetString(SSHTunnelParameter);
            var station  = Connection.WebSocket.TryGetCustomDataAs<NetworkingNode_Id>(WebSocketKeys.NetworkingNodeId, out var networkingNodeId)
                               ? networkingNodeId
                               : (NetworkingNode_Id?) null;

            if (tunnelId is null ||
                station  is null ||
                !pendingSSHTunnels.TryRemove(tunnelId, out var tunnel))
            {
                Log.Notice($"A WebSocket for SSH from {Connection.RemoteSocket} ({station?.ToString() ?? "nobody known"}) names no tunnel asked for: closed.", "ssh", "tunnel", "security");
                return;
            }

            if (tunnel.Station != station.Value)
            {
                Log.Notice($"The SSH tunnel '{tunnelId}' was asked of '{tunnel.Station}', and '{station}' connected with it from {Connection.RemoteSocket}: closed.", "ssh", "tunnel", "security");
                tunnel.Opened.TrySetException(new InvalidOperationException($"'{station}' connected with the tunnel of '{tunnel.Station}'."));
                return;
            }

            if (TimeProvider.GetUtcNow() > tunnel.ValidUntil)
            {
                Log.Notice($"The SSH tunnel '{tunnelId}' of '{station}' came after it had expired: closed.", "ssh", "tunnel");
                tunnel.Opened.TrySetException(new TimeoutException($"The tunnel of '{station}' came after it had expired."));
                return;
            }

            tunnel.Opened.TrySetResult(Connection);

            try
            {
                await tunnel.Done.Task.WaitAsync(CancellationToken);
            }
            catch (OperationCanceledException)
            { }

        }

        #endregion

        #region (protected override) SSHDestinationFor(Session, Host, Port, CancellationToken)

        /// <summary>
        /// A station served by this node, asked for by its name through this node as a
        /// jump host: a tunnel to it, for an account that may open one.
        /// </summary>
        protected override ValueTask<SshDestinationHandler?> SSHDestinationFor(SshSessionInfo     Session,
                                                                               String             Host,
                                                                               IPPort             Port,
                                                                               CancellationToken  CancellationToken)
        {

            // OpenSSH lowercases the host of a jump (ssh -J ... root@CP001 asks for
            // "cp001"): the station is found without regard to case, and named as it
            // signed in, in the log, the permission asked and the tunnel.
            if (!OpensSSHTunnels                                          ||
                sshTunnelServer is null                                   ||
                !NetworkingNode_Id.TryParse(Host, out var askedFor)       ||
                StationConnectionOf(askedFor) is not (WebSocketServerConnection connection, NetworkingNode_Id station, Boolean overOCPP16))
            {
                return base.SSHDestinationFor(Session, Host, Port, CancellationToken);
            }

            if (WhySSHAccountMayNot(Session, SSHTunnelsPermission, $"a tunnel to '{station}'", $"destination:{station}") is String why)
            {
                Log.Notice($"'{Session.Username}' asked over SSH from {Session.Peer?.ToString() ?? "somewhere"} for a tunnel to '{station}', and was refused: {why}.", "ssh", "tunnel", "security");
                throw new InvalidOperationException(why);
            }

            return ValueTask.FromResult<SshDestinationHandler?>(
                       (context, token) => new ValueTask(ServeSSHTunnel(context, station, connection, overOCPP16, token))
                   );

        }

        #endregion

        #region (private) StationConnectionOf(Station)

        /// <summary>
        /// The WebSocket the given station speaks OCPP over with this node, the
        /// station's id as it signed in with, and whether that is OCPP 1.6 - or null,
        /// where it has none. Ids are compared without regard to case.
        /// </summary>
        private (WebSocketServerConnection Connection, NetworkingNode_Id Station, Boolean OverOCPP16)? StationConnectionOf(NetworkingNode_Id Station)
        {

            static (WebSocketServerConnection, NetworkingNode_Id)? Of(WWCPWebSocketServer? Server, NetworkingNode_Id Station)
            {

                foreach (var connection in Server?.WebSocketConnections ?? [])
                {
                    if (connection.TryGetCustomDataAs<NetworkingNode_Id>(WebSocketKeys.NetworkingNodeId, out var id) &&
                        id == Station)
                    {
                        return (connection, id);
                    }
                }

                return null;

            }

            if (Of(ocppWebSocketServer,   Station) is (WebSocketServerConnection over21, NetworkingNode_Id id21))
                return (over21, id21, false);

            if (Of(ocppWebSocketServer16, Station) is (WebSocketServerConnection over16, NetworkingNode_Id id16))
                return (over16, id16, true);

            return null;

        }

        #endregion

        #region (private) ServeSSHTunnel(Context, Station, Connection, OverOCPP16, CancellationToken)

        /// <summary>
        /// Ask the station for a tunnel, wait for it, and relay the operator's channel
        /// to it until either ends.
        /// </summary>
        private async Task ServeSSHTunnel(SshDestinationContext      Context,
                                          NetworkingNode_Id          Station,
                                          WebSocketServerConnection  Connection,
                                          Boolean                    OverOCPP16,
                                          CancellationToken          CancellationToken)
        {

            var who         = $"'{Context.Session.Username}'";
            var tunnelId    = Base64UrlEncode(RandomNumberGenerator.GetBytes(16));
            var validUntil  = TimeProvider.GetUtcNow() + SSHTunnelValidFor;
            var tunnel      = new PendingSSHTunnel(tunnelId, Station, validUntil);
            var url         = TunnelURLOf(Connection, tunnelId);

            pendingSSHTunnels[tunnelId] = tunnel;

            try
            {

                #region Ask the station

                var (accepted, why) = OverOCPP16
                                          ? await AskOCPP16(Station, tunnelId, url, validUntil)
                                          : await AskOCPP21(Station, tunnelId, url, validUntil);

                if (!accepted)
                {
                    Log.Notice($"{who} asked for an SSH tunnel to '{Station}', and the station refused it: {why}.", "ssh", "tunnel");
                    return;
                }

                #endregion

                #region Wait for it

                SshWebSocketConnection opened;

                try
                {
                    opened = await tunnel.Opened.Task.WaitAsync(SSHTunnelValidFor, CancellationToken);
                }
                catch (Exception problem) when (problem is TimeoutException or InvalidOperationException)
                {
                    Log.Notice($"{who} asked for an SSH tunnel to '{Station}', and none came: {problem.Message}", "ssh", "tunnel");
                    return;
                }

                #endregion

                Log.Notice($"{who} reached '{Station}' over SSH through the tunnel '{tunnelId}' from {Context.Session.Peer?.ToString() ?? "somewhere"}.", "ssh", "tunnel");

                await Context.RelayAsync(opened.Pipe, CancellationToken);

                Log.Info($"The SSH tunnel of {who} to '{Station}' has ended.", "ssh", "tunnel");

            }
            finally
            {
                pendingSSHTunnels.TryRemove(tunnelId, out _);
                tunnel.Done.TrySetResult();
            }

        }

        #endregion

        #region (private) AskOCPP21(...) / AskOCPP16(...)

        private async Task<(Boolean Accepted, String? Why)> AskOCPP21(NetworkingNode_Id Station, String TunnelId, URL URL, DateTimeOffset ValidUntil)
        {

            var response = await Node21.OCPP.OUT.OpenSSHTunnel(
                                     new OCPPv2_1.CSMS.OpenSSHTunnelRequest(
                                         SourceRouting.To(Station),
                                         TunnelId,
                                         URL,
                                         ValidUntil
                                     )
                                 );

            return response.Status == OCPPv2_1.GenericStatus.Accepted
                       ? (true,  null)
                       : (false, $"{response.Status}{(response.StatusInfo is { } info ? $" ({info.ReasonCode}{(info.AdditionalInfo is { } more ? $": {more}" : "")})" : "")}");

        }

        private async Task<(Boolean Accepted, String? Why)> AskOCPP16(NetworkingNode_Id Station, String TunnelId, URL URL, DateTimeOffset ValidUntil)
        {

            if (Node16 is not { } node16)
                return (false, "this node does not speak OCPP 1.6");

            var response = await node16.OCPP.OUT.OpenSSHTunnel(
                                     new OCPPv1_6.CS.OpenSSHTunnelRequest(
                                         SourceRouting.To(Station),
                                         TunnelId,
                                         URL,
                                         ValidUntil
                                     )
                                 );

            return response.Status == OCPPv1_6.GenericStatus.Accepted
                       ? (true,  null)
                       : (false, $"{response.Status}{(response.StatusInfo is { } info ? $" ({info.ReasonCode}{(info.AdditionalInfo is { } more ? $": {more}" : "")})" : "")}");

        }

        #endregion

        #region (private static) TunnelURLOf(Connection, TunnelId) / Base64UrlEncode(Bytes)

        /// <summary>
        /// Where the station opens its tunnel: where it speaks OCPP with this node -
        /// the scheme, the host and the path its WebSocket asked for - with the
        /// tunnel's id. The station opens it to that origin and to no other.
        /// </summary>
        private static URL TunnelURLOf(WebSocketServerConnection  Connection,
                                       String                     TunnelId)
        {

            var request  = Connection.HTTPRequest;
            var scheme   = Connection.TLSSession is not null ? "wss" : "ws";
            var host     = request?.Host.ToString() ?? Connection.LocalSocket.ToString();
            var path     = request?.Path.ToString() ?? "/";

            return URL.Parse($"{scheme}://{host}{path}?{SSHTunnelParameter}={TunnelId}");

        }

        private static String Base64UrlEncode(Byte[] Bytes)

            => Convert.ToBase64String(Bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        #endregion

    }

}
