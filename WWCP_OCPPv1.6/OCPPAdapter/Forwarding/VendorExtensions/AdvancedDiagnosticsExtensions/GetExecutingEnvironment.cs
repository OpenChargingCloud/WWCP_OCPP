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
    /// A GetExecutingEnvironment request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task<RequestForwardingDecision<GetExecutingEnvironmentRequest, GetExecutingEnvironmentResponse>>

        OnGetExecutingEnvironmentRequestFilterDelegate(DateTimeOffset                   Timestamp,
                                                       IEventSender                     Sender,
                                                       IMessageConnection               Connection,
                                                       GetExecutingEnvironmentRequest   Request,
                                                       CancellationToken                CancellationToken);


    /// <summary>
    /// A filtered GetExecutingEnvironment request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="ForwardingDecision">The forwarding decision.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task

        OnGetExecutingEnvironmentRequestFilteredDelegate(DateTimeOffset                                                                               Timestamp,
                                                         IEventSender                                                                                 Sender,
                                                         IMessageConnection                                                                           Connection,
                                                         GetExecutingEnvironmentRequest                                                               Request,
                                                         RequestForwardingDecision<GetExecutingEnvironmentRequest, GetExecutingEnvironmentResponse>   ForwardingDecision,
                                                         CancellationToken                                                                            CancellationToken);

    #endregion


    public partial class OCPPWebSocketAdapterFORWARD
    {

        #region Events

        public event OnGetExecutingEnvironmentRequestReceivedDelegate?    OnGetExecutingEnvironmentRequestReceived;
        public event OnGetExecutingEnvironmentRequestFilterDelegate?      OnGetExecutingEnvironmentRequestFilter;
        public event OnGetExecutingEnvironmentRequestFilteredDelegate?    OnGetExecutingEnvironmentRequestFiltered;
        public event OnGetExecutingEnvironmentRequestSentDelegate?        OnGetExecutingEnvironmentRequestSent;

        public event OnGetExecutingEnvironmentResponseReceivedDelegate?   OnGetExecutingEnvironmentResponseReceived;
        public event OnGetExecutingEnvironmentResponseSentDelegate?       OnGetExecutingEnvironmentResponseSent;

        #endregion

        public async Task<RequestForwardingDecision>

            Forward_GetExecutingEnvironment(OCPP_JSONRequestMessage     JSONRequestMessage,
                                            OCPP_BinaryRequestMessage   BinaryRequestMessage,
                                            IMessageConnection          WebSocketConnection,
                                            CancellationToken           CancellationToken   = default)

        {

            #region Parse the GetExecutingEnvironment request

            // There is no binary GetExecutingEnvironment request in OCPP v1.6.
            if (JSONRequestMessage is null)
                return RequestForwardingDecision.REJECT("The given message could not be parsed!");

            if (!GetExecutingEnvironmentRequest.TryParse(JSONRequestMessage.Payload,
                                                         JSONRequestMessage.RequestId,
                                                         JSONRequestMessage.Destination,
                                                         JSONRequestMessage.NetworkPath,
                                                         out var request,
                                                         out var errorResponse,
                                                         JSONRequestMessage.RequestTimestamp,
                                                         JSONRequestMessage.RequestTimeout - SteadyNow,
                                                         JSONRequestMessage.EventTrackingId,
                                                         parentNetworkingNode.OCPP.CustomGetExecutingEnvironmentRequestParser))
            {
                return RequestForwardingDecision.REJECT(errorResponse);
            }

            #endregion

            #region Send OnGetExecutingEnvironmentRequestReceived event

            await LogEvent(
                      OnGetExecutingEnvironmentRequestReceived,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          WebSocketConnection,
                          request,
                          CancellationToken
                      )
                  );

            #endregion


            #region Send OnGetExecutingEnvironmentRequestFilter event

            var forwardingDecision = await CallFilter(
                                               OnGetExecutingEnvironmentRequestFilter,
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
                forwardingDecision = new RequestForwardingDecision<GetExecutingEnvironmentRequest, GetExecutingEnvironmentResponse>(
                                         request,
                                         ForwardingDecisions.FORWARD
                                     );

            if (forwardingDecision is null ||
               (forwardingDecision.Result == ForwardingDecisions.REJECT && forwardingDecision.RejectResponse is null))
            {

                // For whoever looks at the decision. The sender is told by a CALLERROR.
                var response = new GetExecutingEnvironmentResponse(
                                   request,
                                   GenericStatus.Rejected,
                                   Result: Result.Filtered(RequestForwardingDecision.DefaultLogMessage)
                               );

                forwardingDecision = RejectedWith(
                                         forwardingDecision,
                                         request,
                                         response,
                                         response.ToJSON(
                                             parentNetworkingNode.OCPP.CustomGetExecutingEnvironmentResponseSerializer,
                                             parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                             parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                         )
                                     );

            }

            #endregion

            if (forwardingDecision.NewRequest is not null)
                forwardingDecision.NewJSONRequest = forwardingDecision.NewRequest.ToJSON(
                                                        parentNetworkingNode.OCPP.CustomGetExecutingEnvironmentRequestSerializer,
                                                        parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                                        parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                                    );

            #region Send OnGetExecutingEnvironmentRequestFiltered event

            await LogEvent(
                      OnGetExecutingEnvironmentRequestFiltered,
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


            #region Attach OnGetExecutingEnvironmentRequestSent event

            if (forwardingDecision.Result == ForwardingDecisions.FORWARD && OnGetExecutingEnvironmentRequestSent is not null)
                forwardingDecision.SentMessageLogger = async sentMessageResult =>
                    await LogEvent(
                              OnGetExecutingEnvironmentRequestSent,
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
