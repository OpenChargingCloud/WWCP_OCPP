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

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;
using org.GraphDefined.Vanaheimr.Hermod.Messaging;

using cloud.charging.open.protocols.OCPP.WebSockets;
using cloud.charging.open.protocols.OCPP.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.NetworkingNode
{

    #region Delegates

    /// <summary>
    /// A delegate called whenever a NotifyNetworkTopology message should be forwarded or filtered.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Message">The message.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task<MessageForwardingDecision<NotifyNetworkTopologyMessage>>

        OnNotifyNetworkTopologyMessageFilterDelegate(DateTimeOffset                Timestamp,
                                                     IEventSender                  Sender,
                                                     IMessageConnection            Connection,
                                                     NotifyNetworkTopologyMessage  Message,
                                                     CancellationToken             CancellationToken);


    /// <summary>
    /// A delegate called whenever a NotifyNetworkTopology message was forwarded or filtered.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Message">The message.</param>
    /// <param name="ForwardingDecision">The forwarding decision.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task

        OnNotifyNetworkTopologyMessageFilteredDelegate(DateTimeOffset                                           Timestamp,
                                                       IEventSender                                             Sender,
                                                       IMessageConnection                                       Connection,
                                                       NotifyNetworkTopologyMessage                             Message,
                                                       MessageForwardingDecision<NotifyNetworkTopologyMessage>  ForwardingDecision,
                                                       CancellationToken                                        CancellationToken);

    #endregion

    public partial class OCPPWebSocketAdapterFORWARD
    {

        #region Events

        public event OnNotifyNetworkTopologyMessageReceivedDelegate?   OnNotifyNetworkTopologyMessageReceived;
        public event OnNotifyNetworkTopologyMessageFilterDelegate?     OnNotifyNetworkTopologyMessageFilter;
        public event OnNotifyNetworkTopologyMessageFilteredDelegate?   OnNotifyNetworkTopologyMessageFiltered;
        public event OnNotifyNetworkTopologyMessageSentDelegate?       OnNotifyNetworkTopologyMessageSent;

        #endregion

        public async Task<MessageForwardingDecision>

            Forward_NotifyNetworkTopology(OCPP_JSONSendMessage    JSONSendMessage,
                                          OCPP_BinarySendMessage  BinarySendMessage,
                                          IMessageConnection      WebSocketConnection,
                                          CancellationToken   CancellationToken   = default)

        {

            #region Parse the NotifyNetworkTopology message

            NotifyNetworkTopologyMessage?  message;
            String?                        errorResponse;

            if (JSONSendMessage is not null)
            {
                if (!NotifyNetworkTopologyMessage.TryParse(JSONSendMessage.Payload,
                                                           JSONSendMessage.MessageId,
                                                           JSONSendMessage.Destination,
                                                           JSONSendMessage.NetworkPath,
                                                           out message,
                                                           out errorResponse,
                                                           JSONSendMessage.MessageTimestamp,
                                                           JSONSendMessage.EventTrackingId,
                                                           parentNetworkingNode.OCPP.CustomNotifyNetworkTopologyMessageParser))
                {
                    return MessageForwardingDecision.REJECT(errorResponse);
                }
            }

            else
                return MessageForwardingDecision.REJECT("The given message could not be parsed!");

            #endregion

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


            #region Send OnNotifyNetworkTopologyMessageFilter event

            var forwardingDecision = await CallFilter(
                                               OnNotifyNetworkTopologyMessageFilter,
                                               filter => filter.Invoke(
                                                             Now,
                                                             parentNetworkingNode,
                                                             WebSocketConnection,
                                                             message,
                                                             CancellationToken
                                                         )
                                           );

            #endregion

            #region Default result

            if (forwardingDecision is null && DefaultForwardingDecision == ForwardingDecisions.FORWARD)
                forwardingDecision = MessageForwardingDecision<NotifyNetworkTopologyMessage>.FORWARD(message);

            if (forwardingDecision is null)
            {

                forwardingDecision = MessageForwardingDecision<NotifyNetworkTopologyMessage>.REJECT(
                                         message
                                     );

            }

            #endregion

            if (forwardingDecision.NewMessage is not null)
                forwardingDecision.NewJSONRequest = forwardingDecision.NewMessage.ToJSON(
                                                        parentNetworkingNode.OCPP.CustomNotifyNetworkTopologyMessageSerializer,
                                                        parentNetworkingNode.OCPP.CustomNetworkTopologyInformationSerializer,
                                                        parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                                        parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                                    );

            #region Send OnNotifyNetworkTopologyMessageFiltered event

            await LogEvent(
                      OnNotifyNetworkTopologyMessageFiltered,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          WebSocketConnection,
                          message,
                          forwardingDecision,
                          CancellationToken
                      )
                  );

            #endregion


            #region Attach OnNotifyNetworkTopologyMessageSent event

            if (forwardingDecision.Result == ForwardingDecisions.FORWARD)
            {

                var sentLogging = OnNotifyNetworkTopologyMessageSent;
                if (sentLogging is not null)
                    forwardingDecision.SentMessageLogger = async (sentMessageResult) =>
                        await LogEvent(
                                  OnNotifyNetworkTopologyMessageSent,
                                  loggingDelegate => loggingDelegate.Invoke(
                                      Now,
                                      parentNetworkingNode,
                                      sentMessageResult.Connection,
                                      message,
                                      sentMessageResult.Result,
                                      CancellationToken
                                  )
                              );

            }

            #endregion

            return forwardingDecision;

        }

    }

}
