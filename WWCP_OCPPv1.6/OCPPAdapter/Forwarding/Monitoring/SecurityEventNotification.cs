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
    /// A SecurityEventNotification request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task<RequestForwardingDecision<SecurityEventNotificationRequest, SecurityEventNotificationResponse>>

        OnSecurityEventNotificationRequestFilterDelegate(DateTimeOffset                     Timestamp,
                                                         IEventSender                       Sender,
                                                         IMessageConnection                 Connection,
                                                         SecurityEventNotificationRequest   Request,
                                                         CancellationToken                  CancellationToken);


    /// <summary>
    /// A filtered SecurityEventNotification request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="ForwardingDecision">The forwarding decision.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task

        OnSecurityEventNotificationRequestFilteredDelegate(DateTimeOffset                                                                                   Timestamp,
                                                           IEventSender                                                                                     Sender,
                                                           IMessageConnection                                                                               Connection,
                                                           SecurityEventNotificationRequest                                                                 Request,
                                                           RequestForwardingDecision<SecurityEventNotificationRequest, SecurityEventNotificationResponse>   ForwardingDecision,
                                                           CancellationToken                                                                                CancellationToken);

    #endregion


    public partial class OCPPWebSocketAdapterFORWARD
    {

        #region Events

        public event OnSecurityEventNotificationRequestReceivedDelegate?    OnSecurityEventNotificationRequestReceived;
        public event OnSecurityEventNotificationRequestFilterDelegate?      OnSecurityEventNotificationRequestFilter;
        public event OnSecurityEventNotificationRequestFilteredDelegate?    OnSecurityEventNotificationRequestFiltered;
        public event OnSecurityEventNotificationRequestSentDelegate?        OnSecurityEventNotificationRequestSent;

        public event OnSecurityEventNotificationResponseReceivedDelegate?   OnSecurityEventNotificationResponseReceived;
        public event OnSecurityEventNotificationResponseSentDelegate?       OnSecurityEventNotificationResponseSent;

        #endregion

        public async Task<RequestForwardingDecision>

            Forward_SecurityEventNotification(OCPP_JSONRequestMessage     JSONRequestMessage,
                                              OCPP_BinaryRequestMessage   BinaryRequestMessage,
                                              IMessageConnection          WebSocketConnection,
                                              CancellationToken           CancellationToken   = default)

        {

            #region Parse the SecurityEventNotification request

            // There is no binary SecurityEventNotification request in OCPP v1.6.
            if (JSONRequestMessage is null)
                return RequestForwardingDecision.REJECT("The given message could not be parsed!");

            if (!SecurityEventNotificationRequest.TryParse(JSONRequestMessage.Payload,
                                                           JSONRequestMessage.RequestId,
                                                           JSONRequestMessage.Destination,
                                                           JSONRequestMessage.NetworkPath,
                                                           out var request,
                                                           out var errorResponse,
                                                           JSONRequestMessage.RequestTimestamp,
                                                           JSONRequestMessage.RequestTimeout - SteadyNow,
                                                           JSONRequestMessage.EventTrackingId,
                                                           parentNetworkingNode.OCPP.CustomSecurityEventNotificationRequestParser))
            {
                return RequestForwardingDecision.REJECT(errorResponse);
            }

            #endregion

            #region Send OnSecurityEventNotificationRequestReceived event

            await LogEvent(
                      OnSecurityEventNotificationRequestReceived,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          WebSocketConnection,
                          request,
                          CancellationToken
                      )
                  );

            #endregion


            #region Send OnSecurityEventNotificationRequestFilter event

            var forwardingDecision = await CallFilter(
                                               OnSecurityEventNotificationRequestFilter,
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
                forwardingDecision = new RequestForwardingDecision<SecurityEventNotificationRequest, SecurityEventNotificationResponse>(
                                         request,
                                         ForwardingDecisions.FORWARD
                                     );

            if (forwardingDecision is null ||
               (forwardingDecision.Result == ForwardingDecisions.REJECT && forwardingDecision.RejectResponse is null))
            {

                // For whoever looks at the decision. The sender is told by a CALLERROR.
                var response = new SecurityEventNotificationResponse(
                                   request,
                                   Result: Result.Filtered(RequestForwardingDecision.DefaultLogMessage)
                               );

                forwardingDecision = RejectedWith(
                                         forwardingDecision,
                                         request,
                                         response,
                                         response.ToJSON(
                                             parentNetworkingNode.OCPP.CustomSecurityEventNotificationResponseSerializer,
                                             parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                             parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                         )
                                     );

            }

            #endregion

            if (forwardingDecision.NewRequest is not null)
                forwardingDecision.NewJSONRequest = forwardingDecision.NewRequest.ToJSON(
                                                        parentNetworkingNode.OCPP.CustomSecurityEventNotificationRequestSerializer,
                                                        parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                                        parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                                    );

            #region Send OnSecurityEventNotificationRequestFiltered event

            await LogEvent(
                      OnSecurityEventNotificationRequestFiltered,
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


            #region Attach OnSecurityEventNotificationRequestSent event

            if (forwardingDecision.Result == ForwardingDecisions.FORWARD && OnSecurityEventNotificationRequestSent is not null)
                forwardingDecision.SentMessageLogger = async sentMessageResult =>
                    await LogEvent(
                              OnSecurityEventNotificationRequestSent,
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
