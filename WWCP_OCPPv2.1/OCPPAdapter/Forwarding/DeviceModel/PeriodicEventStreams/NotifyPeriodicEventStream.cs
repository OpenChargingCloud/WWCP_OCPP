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
using cloud.charging.open.protocols.OCPPv2_1.CS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.NetworkingNode
{

    #region Delegates

    /// <summary>
    /// A delegate called whenever a NotifyPeriodicEventStream message should be forwarded or filtered.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Message">The message.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task<MessageForwardingDecision<NotifyPeriodicEventStreamMessage>>

        OnNotifyPeriodicEventStreamMessageFilterDelegate(DateTimeOffset                    Timestamp,
                                                         IEventSender                      Sender,
                                                         IMessageConnection                Connection,
                                                         NotifyPeriodicEventStreamMessage  Message,
                                                         CancellationToken                 CancellationToken);


    /// <summary>
    /// A delegate called whenever a NotifyPeriodicEventStream message was forwarded or filtered.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Message">The message.</param>
    /// <param name="ForwardingDecision">The forwarding decision.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task

        OnNotifyPeriodicEventStreamMessageFilteredDelegate(DateTimeOffset                                               Timestamp,
                                                           IEventSender                                                 Sender,
                                                           IMessageConnection                                           Connection,
                                                           NotifyPeriodicEventStreamMessage                             Message,
                                                           MessageForwardingDecision<NotifyPeriodicEventStreamMessage>  ForwardingDecision,
                                                           CancellationToken                                            CancellationToken);

    #endregion

    public partial class OCPPWebSocketAdapterFORWARD
    {

        #region Events

        public event OnNotifyPeriodicEventStreamMessageReceivedDelegate?   OnNotifyPeriodicEventStreamMessageReceived;
        public event OnNotifyPeriodicEventStreamMessageFilterDelegate?     OnNotifyPeriodicEventStreamMessageFilter;
        public event OnNotifyPeriodicEventStreamMessageFilteredDelegate?   OnNotifyPeriodicEventStreamMessageFiltered;
        public event OnNotifyPeriodicEventStreamMessageSentDelegate?       OnNotifyPeriodicEventStreamMessageSent;

        #endregion

        public async Task<MessageForwardingDecision>

            Forward_NotifyPeriodicEventStream(OCPP_JSONSendMessage    JSONSendMessage,
                                              OCPP_BinarySendMessage  BinarySendMessage,
                                              IMessageConnection      WebSocketConnection,
                                              CancellationToken       CancellationToken   = default)

        {

            #region Parse the NotifyPeriodicEventStream message

            NotifyPeriodicEventStreamMessage?  message;
            String?                            errorResponse;

            if (JSONSendMessage is not null)
            {
                if (!NotifyPeriodicEventStreamMessage.TryParse(JSONSendMessage.Payload,
                                                               JSONSendMessage.MessageId,
                                                               JSONSendMessage.Destination,
                                                               JSONSendMessage.NetworkPath,
                                                               out message,
                                                               out errorResponse,
                                                               JSONSendMessage.MessageTimestamp,
                                                               JSONSendMessage.EventTrackingId,
                                                               parentNetworkingNode.OCPP.CustomNotifyPeriodicEventStreamMessageParser))
                {
                    return MessageForwardingDecision.REJECT(errorResponse);
                }
            }

            else
                return MessageForwardingDecision.REJECT("The given message could not be parsed!");

            #endregion

            #region Send OnNotifyPeriodicEventStreamMessageReceived event

            await LogEvent(
                      OnNotifyPeriodicEventStreamMessageReceived,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          WebSocketConnection,
                          message,
                          CancellationToken
                      )
                  );

            #endregion


            #region Send OnNotifyPeriodicEventStreamMessageFilter event

            var forwardingDecision = await CallFilter(
                                               OnNotifyPeriodicEventStreamMessageFilter,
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
                forwardingDecision = MessageForwardingDecision<NotifyPeriodicEventStreamMessage>.FORWARD(message);

            if (forwardingDecision is null)
            {

                forwardingDecision = MessageForwardingDecision<NotifyPeriodicEventStreamMessage>.REJECT(
                                         message
                                     );

            }

            #endregion

            if (forwardingDecision.NewMessage is not null)
                forwardingDecision.NewJSONRequest = forwardingDecision.NewMessage.ToJSON(
                                                        false,
                                                        parentNetworkingNode.OCPP.CustomNotifyPeriodicEventStreamMessageSerializer,
                                                        parentNetworkingNode.OCPP.CustomStreamDataElementSerializer,
                                                        parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                                        parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                                    );

            #region Send OnNotifyPeriodicEventStreamMessageFiltered event

            await LogEvent(
                      OnNotifyPeriodicEventStreamMessageFiltered,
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


            #region Attach OnNotifyPeriodicEventStreamMessageSent event

            if (forwardingDecision.Result == ForwardingDecisions.FORWARD)
            {

                var sentLogging = OnNotifyPeriodicEventStreamMessageSent;
                if (sentLogging is not null)
                    forwardingDecision.SentMessageLogger = async (sentMessageResult) =>
                        await LogEvent(
                                  OnNotifyPeriodicEventStreamMessageSent,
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
