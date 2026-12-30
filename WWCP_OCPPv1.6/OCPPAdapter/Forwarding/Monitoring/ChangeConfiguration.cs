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
    /// A ChangeConfiguration request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task<RequestForwardingDecision<ChangeConfigurationRequest, ChangeConfigurationResponse>>

        OnChangeConfigurationRequestFilterDelegate(DateTimeOffset               Timestamp,
                                                   IEventSender                 Sender,
                                                   IMessageConnection           Connection,
                                                   ChangeConfigurationRequest   Request,
                                                   CancellationToken            CancellationToken);


    /// <summary>
    /// A filtered ChangeConfiguration request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="ForwardingDecision">The forwarding decision.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task

        OnChangeConfigurationRequestFilteredDelegate(DateTimeOffset                                                                       Timestamp,
                                                     IEventSender                                                                         Sender,
                                                     IMessageConnection                                                                   Connection,
                                                     ChangeConfigurationRequest                                                           Request,
                                                     RequestForwardingDecision<ChangeConfigurationRequest, ChangeConfigurationResponse>   ForwardingDecision,
                                                     CancellationToken                                                                    CancellationToken);

    #endregion


    public partial class OCPPWebSocketAdapterFORWARD
    {

        #region Events

        public event OnChangeConfigurationRequestReceivedDelegate?    OnChangeConfigurationRequestReceived;
        public event OnChangeConfigurationRequestFilterDelegate?      OnChangeConfigurationRequestFilter;
        public event OnChangeConfigurationRequestFilteredDelegate?    OnChangeConfigurationRequestFiltered;
        public event OnChangeConfigurationRequestSentDelegate?        OnChangeConfigurationRequestSent;

        public event OnChangeConfigurationResponseReceivedDelegate?   OnChangeConfigurationResponseReceived;
        public event OnChangeConfigurationResponseSentDelegate?       OnChangeConfigurationResponseSent;

        #endregion

        public async Task<RequestForwardingDecision>

            Forward_ChangeConfiguration(OCPP_JSONRequestMessage     JSONRequestMessage,
                                        OCPP_BinaryRequestMessage   BinaryRequestMessage,
                                        IMessageConnection          WebSocketConnection,
                                        CancellationToken           CancellationToken   = default)

        {

            #region Parse the ChangeConfiguration request

            // There is no binary ChangeConfiguration request in OCPP v1.6.
            if (JSONRequestMessage is null)
                return RequestForwardingDecision.REJECT("The given message could not be parsed!");

            if (!ChangeConfigurationRequest.TryParse(JSONRequestMessage.Payload,
                                                     JSONRequestMessage.RequestId,
                                                     JSONRequestMessage.Destination,
                                                     JSONRequestMessage.NetworkPath,
                                                     out var request,
                                                     out var errorResponse,
                                                     JSONRequestMessage.RequestTimestamp,
                                                     JSONRequestMessage.RequestTimeout - SteadyNow,
                                                     JSONRequestMessage.EventTrackingId,
                                                     parentNetworkingNode.OCPP.CustomChangeConfigurationRequestParser))
            {
                return RequestForwardingDecision.REJECT(errorResponse);
            }

            #endregion

            #region Send OnChangeConfigurationRequestReceived event

            await LogEvent(
                      OnChangeConfigurationRequestReceived,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          WebSocketConnection,
                          request,
                          CancellationToken
                      )
                  );

            #endregion


            #region Send OnChangeConfigurationRequestFilter event

            var forwardingDecision = await CallFilter(
                                               OnChangeConfigurationRequestFilter,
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
                forwardingDecision = new RequestForwardingDecision<ChangeConfigurationRequest, ChangeConfigurationResponse>(
                                         request,
                                         ForwardingDecisions.FORWARD
                                     );

            if (forwardingDecision is null ||
               (forwardingDecision.Result == ForwardingDecisions.REJECT && forwardingDecision.RejectResponse is null))
            {

                // For whoever looks at the decision. The sender is told by a CALLERROR.
                var response = new ChangeConfigurationResponse(
                                   request,
                                   ConfigurationStatus.Rejected,
                                   Result: Result.Filtered(RequestForwardingDecision.DefaultLogMessage)
                               );

                forwardingDecision = RejectedWith(
                                         forwardingDecision,
                                         request,
                                         response,
                                         response.ToJSON(
                                             parentNetworkingNode.OCPP.CustomChangeConfigurationResponseSerializer,
                                             parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                             parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                         )
                                     );

            }

            #endregion

            if (forwardingDecision.NewRequest is not null)
                forwardingDecision.NewJSONRequest = forwardingDecision.NewRequest.ToJSON(
                                                        parentNetworkingNode.OCPP.CustomChangeConfigurationRequestSerializer,
                                                        parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                                        parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                                    );

            #region Send OnChangeConfigurationRequestFiltered event

            await LogEvent(
                      OnChangeConfigurationRequestFiltered,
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


            #region Attach OnChangeConfigurationRequestSent event

            if (forwardingDecision.Result == ForwardingDecisions.FORWARD && OnChangeConfigurationRequestSent is not null)
                forwardingDecision.SentMessageLogger = async sentMessageResult =>
                    await LogEvent(
                              OnChangeConfigurationRequestSent,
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
