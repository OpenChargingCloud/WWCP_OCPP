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
using org.GraphDefined.Vanaheimr.Hermod.SSH;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.Messaging;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;

using OCPPv1_6 = cloud.charging.open.protocols.OCPPv1_6;
using OCPPv2_1 = cloud.charging.open.protocols.OCPPv2_1;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// OpenSSHTunnel, answered with the node's SSH server: the station connects out
    /// to the URL of the request - SSH over WebSocket, to the CSMS it speaks OCPP
    /// with - and is the SSH server there, so that an operator reaches its SSH
    /// through the CSMS, where nothing reaches the station from outside.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Only over the station's own WebSocket to the CSMS, and only to that CSMS: the
    /// tunnel goes where the WebSocket the request came over goes, with what that
    /// WebSocket shows its server - its login, its one-time password, its client
    /// certificate, its proxy -, and a URL of another scheme, host or port is
    /// refused. The station's credentials are never shown to anybody else.
    /// </para>
    /// <para>
    /// Who signs in over the tunnel is the station's SSH server's to decide, as on its
    /// port: its accounts, keys, access rules and limits. The CSMS sees none of it.
    /// </para>
    /// </remarks>
    public sealed partial class DeviceModelBridge
    {

        #region (private) ServeSSHTunnels(Node) / ServeSSHTunnels(ChargePoint)

        /// <summary>
        /// Answer OpenSSHTunnel on the given node of OCPP 2.1, where it asks.
        /// </summary>
        private void ServeSSHTunnels(OCPPv2_1.IDeviceModelNode Node)
        {
            if (Node is OCPPv2_1.IOpenSSHTunnelNode tunnelNode)
                tunnelNode.OpenSSHTunnelProcessor = (timestamp, sender, connection, request, cancellationToken) => {

                    var refusal = OpenSSHTunnel(connection, request.TunnelId, request.URL, request.ValidUntil);

                    return Task.FromResult(
                               refusal is null
                                   ? new OCPPv2_1.CS.OpenSSHTunnelResponse(request, OCPPv2_1.GenericStatus.Accepted)
                                   : new OCPPv2_1.CS.OpenSSHTunnelResponse(request, OCPPv2_1.GenericStatus.Rejected, new OCPPv2_1.StatusInfo(refusal.Value.ReasonCode, refusal.Value.Why))
                           );

                };
        }

        /// <summary>
        /// Answer OpenSSHTunnel on the given node of OCPP 1.6, where it asks.
        /// </summary>
        private void ServeSSHTunnels(OCPPv1_6.CP.IConfigurationKeysNode ChargePoint)
        {
            if (ChargePoint is OCPPv1_6.IOpenSSHTunnelNode tunnelNode)
                tunnelNode.OpenSSHTunnelProcessor = (timestamp, sender, connection, request, cancellationToken) => {

                    var refusal = OpenSSHTunnel(connection, request.TunnelId, request.URL, request.ValidUntil);

                    return Task.FromResult(
                               refusal is null
                                   ? new OCPPv1_6.CP.OpenSSHTunnelResponse(request, OCPPv1_6.GenericStatus.Accepted)
                                   : new OCPPv1_6.CP.OpenSSHTunnelResponse(request, OCPPv1_6.GenericStatus.Rejected, new OCPPv1_6.NetworkTimeStatusInfo(refusal.Value.ReasonCode, refusal.Value.Why))
                           );

                };
        }

        #endregion

        #region (private) OpenSSHTunnel(Connection, TunnelId, URL, ValidUntil)

        /// <summary>
        /// Open the tunnel the CSMS asked for, in the background - or say why not: a
        /// reason code and a sentence.
        /// </summary>
        /// <param name="Connection">The connection the request came over.</param>
        /// <param name="TunnelId">The tunnel the CSMS waits for.</param>
        /// <param name="URL">Where to connect to.</param>
        /// <param name="ValidUntil">Until when the CSMS waits.</param>
        private (String ReasonCode, String Why)? OpenSSHTunnel(IMessageConnection  Connection,
                                                              String              TunnelId,
                                                              URL                 URL,
                                                              DateTimeOffset      ValidUntil)
        {

            if (Connection is not WebSocketClientConnection { WebSocketClient: WebSocketClient toTheCSMS })
                return ("NotOverAWebSocket", "An SSH tunnel is opened over the station's own WebSocket to its CSMS, and this request came over something else.");

            if (ValidUntil <= node.TimeProvider.GetUtcNow())
                return ("Expired", $"The tunnel was to be opened by {ValidUntil:o}, which has passed.");

            if (!SshWebSocketClient.SameOrigin(toTheCSMS.RemoteURL, URL))
                return ("NotTheCSMS", $"A tunnel goes to the CSMS the station speaks OCPP with ({toTheCSMS.RemoteURL}), and '{URL}' is somewhere else.");

            if (!node.SSHServerIsRunning)
                return ("SSHIsOff", $"The SSH server of this {node.Kind.Name} is off.");

            var webSocket = SshWebSocketClient.Like(toTheCSMS, URL);

            node.Log.Notice($"The CSMS asked for the SSH tunnel '{TunnelId}': connecting out to {toTheCSMS.RemoteURL.Host} to serve SSH there.", "ssh", "tunnel");

            _ = Task.Run(async () => {

                try
                {
                    await node.ConnectSSHOut(webSocket);
                    node.Log.Info($"The SSH tunnel '{TunnelId}' to {toTheCSMS.RemoteURL.Host} has ended.", "ssh", "tunnel");
                }
                catch (Exception problem)
                {
                    node.Log.Warning($"The SSH tunnel '{TunnelId}' to {toTheCSMS.RemoteURL.Host} could not be opened: {problem.Message}", "ssh", "tunnel");
                }
                finally
                {
                    webSocket.Dispose();
                }

            });

            return null;

        }

        #endregion

    }

}
