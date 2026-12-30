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
using cloud.charging.open.protocols.OCPPv1_6.CP;
using cloud.charging.open.protocols.OCPPv1_6.CS;
using cloud.charging.open.protocols.OCPPv1_6.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.NetworkingNode
{

    #region Delegates

    /// <summary>
    /// A RemoteStartTransaction request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task<RequestForwardingDecision<RemoteStartTransactionRequest, RemoteStartTransactionResponse>>

        OnRemoteStartTransactionRequestFilterDelegate(DateTimeOffset                  Timestamp,
                                                      IEventSender                    Sender,
                                                      IMessageConnection              Connection,
                                                      RemoteStartTransactionRequest   Request,
                                                      CancellationToken               CancellationToken);


    /// <summary>
    /// A filtered RemoteStartTransaction request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="ForwardingDecision">The forwarding decision.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task

        OnRemoteStartTransactionRequestFilteredDelegate(DateTimeOffset                                                                             Timestamp,
                                                        IEventSender                                                                               Sender,
                                                        IMessageConnection                                                                         Connection,
                                                        RemoteStartTransactionRequest                                                              Request,
                                                        RequestForwardingDecision<RemoteStartTransactionRequest, RemoteStartTransactionResponse>   ForwardingDecision,
                                                        CancellationToken                                                                          CancellationToken);

    #endregion


    public partial class OCPPWebSocketAdapterFORWARD
    {

        #region Events

        public event OnRemoteStartTransactionRequestReceivedDelegate?    OnRemoteStartTransactionRequestReceived;
        public event OnRemoteStartTransactionRequestFilterDelegate?      OnRemoteStartTransactionRequestFilter;
        public event OnRemoteStartTransactionRequestFilteredDelegate?    OnRemoteStartTransactionRequestFiltered;
        public event OnRemoteStartTransactionRequestSentDelegate?        OnRemoteStartTransactionRequestSent;

        public event OnRemoteStartTransactionResponseReceivedDelegate?   OnRemoteStartTransactionResponseReceived;
        public event OnRemoteStartTransactionResponseSentDelegate?       OnRemoteStartTransactionResponseSent;

        #endregion

        public async Task<RequestForwardingDecision>

            Forward_RemoteStartTransaction(OCPP_JSONRequestMessage     JSONRequestMessage,
                                           OCPP_BinaryRequestMessage   BinaryRequestMessage,
                                           IMessageConnection          WebSocketConnection,
                                           CancellationToken           CancellationToken   = default)

        {

            #region Parse the RemoteStartTransaction request

            // There is no binary RemoteStartTransaction request in OCPP v1.6.
            if (JSONRequestMessage is null)
                return RequestForwardingDecision.REJECT("The given message could not be parsed!");

            if (!RemoteStartTransactionRequest.TryParse(JSONRequestMessage.Payload,
                                                        JSONRequestMessage.RequestId,
                                                        JSONRequestMessage.Destination,
                                                        JSONRequestMessage.NetworkPath,
                                                        out var request,
                                                        out var errorResponse,
                                                        JSONRequestMessage.RequestTimestamp,
                                                        JSONRequestMessage.RequestTimeout - SteadyNow,
                                                        JSONRequestMessage.EventTrackingId,
                                                        parentNetworkingNode.OCPP.CustomRemoteStartTransactionRequestParser))
            {
                return RequestForwardingDecision.REJECT(errorResponse);
            }

            #endregion

            #region Send OnRemoteStartTransactionRequestReceived event

            await LogEvent(
                      OnRemoteStartTransactionRequestReceived,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          WebSocketConnection,
                          request,
                          CancellationToken
                      )
                  );

            #endregion


            #region Send OnRemoteStartTransactionRequestFilter event

            var forwardingDecision = await CallFilter(
                                               OnRemoteStartTransactionRequestFilter,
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
                forwardingDecision = new RequestForwardingDecision<RemoteStartTransactionRequest, RemoteStartTransactionResponse>(
                                         request,
                                         ForwardingDecisions.FORWARD
                                     );

            if (forwardingDecision is null ||
               (forwardingDecision.Result == ForwardingDecisions.REJECT && forwardingDecision.RejectResponse is null))
            {

                // For whoever looks at the decision. The sender is told by a CALLERROR.
                var response = new RemoteStartTransactionResponse(
                                   request,
                                   RemoteStartStopStatus.Rejected,
                                   Result: Result.Filtered(RequestForwardingDecision.DefaultLogMessage)
                               );

                forwardingDecision = RejectedWith(
                                         forwardingDecision,
                                         request,
                                         response,
                                         response.ToJSON(
                                             parentNetworkingNode.OCPP.CustomRemoteStartTransactionResponseSerializer,
                                             parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                             parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                         )
                                     );

            }

            #endregion

            if (forwardingDecision.NewRequest is not null)
                forwardingDecision.NewJSONRequest = forwardingDecision.NewRequest.ToJSON(
                                                        parentNetworkingNode.OCPP.CustomRemoteStartTransactionRequestSerializer,
                                                        parentNetworkingNode.OCPP.CustomChargingProfileSerializer,
                                                        parentNetworkingNode.OCPP.CustomChargingScheduleSerializer,
                                                        parentNetworkingNode.OCPP.CustomChargingSchedulePeriodSerializer,
                                                        parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                                        parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                                    );

            #region Send OnRemoteStartTransactionRequestFiltered event

            await LogEvent(
                      OnRemoteStartTransactionRequestFiltered,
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


            #region Attach OnRemoteStartTransactionRequestSent event

            if (forwardingDecision.Result == ForwardingDecisions.FORWARD && OnRemoteStartTransactionRequestSent is not null)
                forwardingDecision.SentMessageLogger = async sentMessageResult =>
                    await LogEvent(
                              OnRemoteStartTransactionRequestSent,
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
