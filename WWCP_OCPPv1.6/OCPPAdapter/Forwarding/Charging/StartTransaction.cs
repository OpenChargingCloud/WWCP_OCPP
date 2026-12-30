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
    /// A StartTransaction request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task<RequestForwardingDecision<StartTransactionRequest, StartTransactionResponse>>

        OnStartTransactionRequestFilterDelegate(DateTimeOffset            Timestamp,
                                                IEventSender              Sender,
                                                IMessageConnection        Connection,
                                                StartTransactionRequest   Request,
                                                CancellationToken         CancellationToken);


    /// <summary>
    /// A filtered StartTransaction request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="ForwardingDecision">The forwarding decision.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task

        OnStartTransactionRequestFilteredDelegate(DateTimeOffset                                                                 Timestamp,
                                                  IEventSender                                                                   Sender,
                                                  IMessageConnection                                                             Connection,
                                                  StartTransactionRequest                                                        Request,
                                                  RequestForwardingDecision<StartTransactionRequest, StartTransactionResponse>   ForwardingDecision,
                                                  CancellationToken                                                              CancellationToken);

    #endregion


    public partial class OCPPWebSocketAdapterFORWARD
    {

        #region Events

        public event OnStartTransactionRequestReceivedDelegate?    OnStartTransactionRequestReceived;
        public event OnStartTransactionRequestFilterDelegate?      OnStartTransactionRequestFilter;
        public event OnStartTransactionRequestFilteredDelegate?    OnStartTransactionRequestFiltered;
        public event OnStartTransactionRequestSentDelegate?        OnStartTransactionRequestSent;

        public event OnStartTransactionResponseReceivedDelegate?   OnStartTransactionResponseReceived;
        public event OnStartTransactionResponseSentDelegate?       OnStartTransactionResponseSent;

        #endregion

        public async Task<RequestForwardingDecision>

            Forward_StartTransaction(OCPP_JSONRequestMessage     JSONRequestMessage,
                                     OCPP_BinaryRequestMessage   BinaryRequestMessage,
                                     IMessageConnection          WebSocketConnection,
                                     CancellationToken           CancellationToken   = default)

        {

            #region Parse the StartTransaction request

            // There is no binary StartTransaction request in OCPP v1.6.
            if (JSONRequestMessage is null)
                return RequestForwardingDecision.REJECT("The given message could not be parsed!");

            if (!StartTransactionRequest.TryParse(JSONRequestMessage.Payload,
                                                  JSONRequestMessage.RequestId,
                                                  JSONRequestMessage.Destination,
                                                  JSONRequestMessage.NetworkPath,
                                                  out var request,
                                                  out var errorResponse,
                                                  JSONRequestMessage.RequestTimestamp,
                                                  JSONRequestMessage.RequestTimeout - SteadyNow,
                                                  JSONRequestMessage.EventTrackingId,
                                                  parentNetworkingNode.OCPP.CustomStartTransactionRequestParser))
            {
                return RequestForwardingDecision.REJECT(errorResponse);
            }

            #endregion

            #region Send OnStartTransactionRequestReceived event

            await LogEvent(
                      OnStartTransactionRequestReceived,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          WebSocketConnection,
                          request,
                          CancellationToken
                      )
                  );

            #endregion


            #region Send OnStartTransactionRequestFilter event

            var forwardingDecision = await CallFilter(
                                               OnStartTransactionRequestFilter,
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
                forwardingDecision = new RequestForwardingDecision<StartTransactionRequest, StartTransactionResponse>(
                                         request,
                                         ForwardingDecisions.FORWARD
                                     );

            if (forwardingDecision is null ||
               (forwardingDecision.Result == ForwardingDecisions.REJECT && forwardingDecision.RejectResponse is null))
            {

                // For whoever looks at the decision. The sender is told by a CALLERROR.
                var response = new StartTransactionResponse(
                                   request,
                                   Transaction_Id.Parse(0),
                                   new IdTagInfo(AuthorizationStatus.Invalid),
                                   Result: Result.Filtered(RequestForwardingDecision.DefaultLogMessage)
                               );

                forwardingDecision = RejectedWith(
                                         forwardingDecision,
                                         request,
                                         response,
                                         response.ToJSON(
                                             parentNetworkingNode.OCPP.CustomStartTransactionResponseSerializer,
                                             parentNetworkingNode.OCPP.CustomIdTagInfoSerializer,
                                             parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                             parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                         )
                                     );

            }

            #endregion

            if (forwardingDecision.NewRequest is not null)
                forwardingDecision.NewJSONRequest = forwardingDecision.NewRequest.ToJSON(
                                                        parentNetworkingNode.OCPP.CustomStartTransactionRequestSerializer,
                                                        parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                                        parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                                    );

            #region Send OnStartTransactionRequestFiltered event

            await LogEvent(
                      OnStartTransactionRequestFiltered,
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


            #region Attach OnStartTransactionRequestSent event

            if (forwardingDecision.Result == ForwardingDecisions.FORWARD && OnStartTransactionRequestSent is not null)
                forwardingDecision.SentMessageLogger = async sentMessageResult =>
                    await LogEvent(
                              OnStartTransactionRequestSent,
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
