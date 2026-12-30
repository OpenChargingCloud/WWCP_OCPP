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

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPP.NetworkingNode;
using cloud.charging.open.protocols.OCPP.WebSockets;
using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.NetworkingNode
{

    #region Delegates

    /// <summary>
    /// A NotifyNetworkTimeResult request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task<RequestForwardingDecision<NotifyNetworkTimeResultRequest, NotifyNetworkTimeResultResponse>>

        OnNotifyNetworkTimeResultRequestFilterDelegate(DateTimeOffset                   Timestamp,
                                                       IEventSender                     Sender,
                                                       IMessageConnection               Connection,
                                                       NotifyNetworkTimeResultRequest   Request,
                                                       CancellationToken                CancellationToken);


    /// <summary>
    /// A filtered NotifyNetworkTimeResult request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="ForwardingDecision">The forwarding decision.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task

        OnNotifyNetworkTimeResultRequestFilteredDelegate(DateTimeOffset                                                                               Timestamp,
                                                         IEventSender                                                                                 Sender,
                                                         IMessageConnection                                                                           Connection,
                                                         NotifyNetworkTimeResultRequest                                                               Request,
                                                         RequestForwardingDecision<NotifyNetworkTimeResultRequest, NotifyNetworkTimeResultResponse>   ForwardingDecision,
                                                         CancellationToken                                                                            CancellationToken);

    #endregion


    public partial class OCPPWebSocketAdapterFORWARD
    {

        #region Events

        public event OnNotifyNetworkTimeResultRequestReceivedDelegate?    OnNotifyNetworkTimeResultRequestReceived;
        public event OnNotifyNetworkTimeResultRequestFilterDelegate?      OnNotifyNetworkTimeResultRequestFilter;
        public event OnNotifyNetworkTimeResultRequestFilteredDelegate?    OnNotifyNetworkTimeResultRequestFiltered;
        public event OnNotifyNetworkTimeResultRequestSentDelegate?        OnNotifyNetworkTimeResultRequestSent;

        public event OnNotifyNetworkTimeResultResponseReceivedDelegate?   OnNotifyNetworkTimeResultResponseReceived;
        public event OnNotifyNetworkTimeResultResponseSentDelegate?       OnNotifyNetworkTimeResultResponseSent;

        #endregion

        public async Task<RequestForwardingDecision>

            Forward_NotifyNetworkTimeResult(OCPP_JSONRequestMessage     JSONRequestMessage,
                                            OCPP_BinaryRequestMessage   BinaryRequestMessage,
                                            IMessageConnection          WebSocketConnection,
                                            CancellationToken           CancellationToken   = default)

        {

            #region Parse the NotifyNetworkTimeResult request

            // There is no binary NotifyNetworkTimeResult request in OCPP v2.1.
            if (JSONRequestMessage is null)
                return RequestForwardingDecision.REJECT("The given message could not be parsed!");

            if (!NotifyNetworkTimeResultRequest.TryParse(JSONRequestMessage.Payload,
                                                         JSONRequestMessage.RequestId,
                                                         JSONRequestMessage.Destination,
                                                         JSONRequestMessage.NetworkPath,
                                                         out var request,
                                                         out var errorResponse,
                                                         JSONRequestMessage.RequestTimestamp,
                                                         JSONRequestMessage.RequestTimeout - SteadyNow,
                                                         JSONRequestMessage.EventTrackingId,
                                                         parentNetworkingNode.OCPP.CustomNotifyNetworkTimeResultRequestParser))
            {
                return RequestForwardingDecision.REJECT(errorResponse);
            }

            #endregion

            #region Send OnNotifyNetworkTimeResultRequestReceived event

            await LogEvent(
                      OnNotifyNetworkTimeResultRequestReceived,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          WebSocketConnection,
                          request,
                          CancellationToken
                      )
                  );

            #endregion


            #region Send OnNotifyNetworkTimeResultRequestFilter event

            var forwardingDecision = await CallFilter(
                                               OnNotifyNetworkTimeResultRequestFilter,
                                               filter => filter.Invoke(
                                                             Now,
                                                             parentNetworkingNode,
                                                             WebSocketConnection,
                                                             request,
                                                             CancellationToken
                                                         )
                                           );

            #endregion

            #region Default result

            if (forwardingDecision is null && DefaultForwardingDecision == ForwardingDecisions.FORWARD)
                forwardingDecision = new RequestForwardingDecision<NotifyNetworkTimeResultRequest, NotifyNetworkTimeResultResponse>(
                                         request,
                                         ForwardingDecisions.FORWARD
                                     );

            if (forwardingDecision is null ||
               (forwardingDecision.Result == ForwardingDecisions.REJECT && forwardingDecision.RejectResponse is null))
            {

                // For whoever looks at the decision. The sender is told by a CALLERROR.
                var response = new NotifyNetworkTimeResultResponse(
                                   request,
                                   Result: Result.Filtered(RequestForwardingDecision.DefaultLogMessage)
                               );

                forwardingDecision = RejectedWith(
                                         forwardingDecision,
                                         request,
                                         response,
                                         response.ToJSON(
                                             true,
                                             parentNetworkingNode.OCPP.CustomNotifyNetworkTimeResultResponseSerializer,
                                             parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                             parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                         )
                                     );

            }

            #endregion

            if (forwardingDecision.NewRequest is not null)
                forwardingDecision.NewJSONRequest = forwardingDecision.NewRequest.ToJSON(
                                                        true,
                                                        parentNetworkingNode.OCPP.CustomNotifyNetworkTimeResultRequestSerializer,
                                                        parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                                        parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                                    );

            #region Send OnNotifyNetworkTimeResultRequestFiltered event

            await LogEvent(
                      OnNotifyNetworkTimeResultRequestFiltered,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          WebSocketConnection,
                          request,
                          forwardingDecision,
                          CancellationToken
                      )
                  );

            #endregion


            #region Attach OnNotifyNetworkTimeResultRequestSent event

            if (forwardingDecision.Result == ForwardingDecisions.FORWARD && OnNotifyNetworkTimeResultRequestSent is not null)
                forwardingDecision.SentMessageLogger = async sentMessageResult =>
                    await LogEvent(
                              OnNotifyNetworkTimeResultRequestSent,
                              loggingDelegate => loggingDelegate.Invoke(
                                  Now,
                                  parentNetworkingNode,
                                  sentMessageResult.Connection,
                                  request,
                                  sentMessageResult.Result,
                                  CancellationToken
                              )
                          );

            #endregion

            return forwardingDecision;

        }

    }

}
