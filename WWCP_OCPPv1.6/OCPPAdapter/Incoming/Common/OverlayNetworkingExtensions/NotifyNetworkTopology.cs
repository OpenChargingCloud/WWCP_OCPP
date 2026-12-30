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

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;
using org.GraphDefined.Vanaheimr.Hermod.Messaging;

using cloud.charging.open.protocols.OCPPv1_6.WebSockets;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.OCPP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.NetworkingNode
{

    #region Logging Delegates

    /// <summary>
    /// A logging delegate called whenever a NotifyNetworkTopology request was received.
    /// </summary>
    /// <param name="Timestamp">The log timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket client connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnNotifyNetworkTopologyMessageReceivedDelegate(DateTimeOffset                 Timestamp,
                                                                        IEventSender                   Sender,
                                                                        IMessageConnection             Connection,
                                                                        NotifyNetworkTopologyMessage   Request,
                                                                        CancellationToken              CancellationToken);

    #endregion


    public partial class OCPPWebSocketAdapterIN
    {

        // Wired via reflection!

        #region Receive NotifyNetworkTopology request

        /// <summary>
        /// An event sent whenever a NotifyNetworkTopology request was received.
        /// </summary>
        public event OnNotifyNetworkTopologyMessageReceivedDelegate?  OnNotifyNetworkTopologyMessageReceived;


        public async Task<OCPP_Response>

            Receive_NotifyNetworkTopology(DateTimeOffset        RequestTimestamp,
                                          IMessageConnection    WebSocketConnection,
                                          SourceRouting         Destination,
                                          NetworkPath           NetworkPath,
                                          EventTracking_Id      EventTrackingId,
                                          Request_Id            RequestId,
                                          JObject               JSONRequest,
                                          CancellationToken     CancellationToken)

        {

            OCPP_Response? ocppResponse = null;

            try
            {

                if (NotifyNetworkTopologyMessage.TryParse(JSONRequest,
                                                          RequestId,
                                                          Destination,
                                                          NetworkPath,
                                                          out var message,
                                                          out var errorResponse,
                                                          RequestTimestamp,
                                                          EventTrackingId,
                                                          parentNetworkingNode.OCPP.CustomNotifyNetworkTopologyMessageParser)) {

                    #region Verify request signature(s)

                    if (!parentNetworkingNode.OCPP.SignaturePolicy.VerifySendMessage(
                        message,
                        message.ToJSON(
                            parentNetworkingNode.OCPP.CustomNotifyNetworkTopologyMessageSerializer,
                            parentNetworkingNode.OCPP.CustomNetworkTopologyInformationSerializer,
                            parentNetworkingNode.OCPP.CustomSignatureSerializer,
                            parentNetworkingNode.OCPP.CustomCustomDataSerializer
                        ),
                        out errorResponse,
                        ReceivedJSON: JSONRequest))
                    {


                        // There is no answer that could say so: what is not
                        // signed as it has to be is not given to anybody.
                        return OCPP_Response.CouldNotParse(
                                   EventTrackingId,
                                   RequestId,
                                   nameof(Receive_NotifyNetworkTopology)[8..],
                                   JSONRequest,
                                   errorResponse
                               );

                    }

                    #endregion

                    // Where its owner wants it to: this node reaches others through the sender from now on.
                    parentNetworkingNode.OCPP.DynamicRouting.Learn(
                        message.NetworkTopologyInformation,
                        NetworkPath
                    );

                    #region Send OnNotifyNetworkTopologyMessageReceived event

                    await LogEvent(
                              OnNotifyNetworkTopologyMessageReceived,
                              loggingDelegate => loggingDelegate.Invoke(
                                  Now,
                                  parentNetworkingNode,
                                  WebSocketConnection,
                                  message,
                                  CancellationToken
                              )
                          );

                    #endregion

                }

                else
                    ocppResponse = OCPP_Response.CouldNotParse(
                                       EventTrackingId,
                                       RequestId,
                                       nameof(Receive_NotifyNetworkTopology)[8..],
                                       JSONRequest,
                                       errorResponse
                                   );

            }
            catch (Exception e)
            {

                ocppResponse = OCPP_Response.ExceptionOccurred(
                                   EventTrackingId,
                                   RequestId,
                                   nameof(Receive_NotifyNetworkTopology)[8..],
                                   JSONRequest,
                                   e
                               );

            }

            ocppResponse ??= OCPP_Response.Empty();

            return ocppResponse;

        }

        #endregion

    }

}
