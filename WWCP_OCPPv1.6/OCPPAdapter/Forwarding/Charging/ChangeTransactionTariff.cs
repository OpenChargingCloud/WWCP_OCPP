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
    /// A ChangeTransactionTariff request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task<RequestForwardingDecision<ChangeTransactionTariffRequest, ChangeTransactionTariffResponse>>

        OnChangeTransactionTariffRequestFilterDelegate(DateTimeOffset                   Timestamp,
                                                       IEventSender                     Sender,
                                                       IMessageConnection               Connection,
                                                       ChangeTransactionTariffRequest   Request,
                                                       CancellationToken                CancellationToken);


    /// <summary>
    /// A filtered ChangeTransactionTariff request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="ForwardingDecision">The forwarding decision.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task

        OnChangeTransactionTariffRequestFilteredDelegate(DateTimeOffset                                                                               Timestamp,
                                                         IEventSender                                                                                 Sender,
                                                         IMessageConnection                                                                           Connection,
                                                         ChangeTransactionTariffRequest                                                               Request,
                                                         RequestForwardingDecision<ChangeTransactionTariffRequest, ChangeTransactionTariffResponse>   ForwardingDecision,
                                                         CancellationToken                                                                            CancellationToken);

    #endregion


    public partial class OCPPWebSocketAdapterFORWARD
    {

        #region Events

        public event OnChangeTransactionTariffRequestReceivedDelegate?    OnChangeTransactionTariffRequestReceived;
        public event OnChangeTransactionTariffRequestFilterDelegate?      OnChangeTransactionTariffRequestFilter;
        public event OnChangeTransactionTariffRequestFilteredDelegate?    OnChangeTransactionTariffRequestFiltered;
        public event OnChangeTransactionTariffRequestSentDelegate?        OnChangeTransactionTariffRequestSent;

        public event OnChangeTransactionTariffResponseReceivedDelegate?   OnChangeTransactionTariffResponseReceived;
        public event OnChangeTransactionTariffResponseSentDelegate?       OnChangeTransactionTariffResponseSent;

        #endregion

        public async Task<RequestForwardingDecision>

            Forward_ChangeTransactionTariff(OCPP_JSONRequestMessage     JSONRequestMessage,
                                            OCPP_BinaryRequestMessage   BinaryRequestMessage,
                                            IMessageConnection          WebSocketConnection,
                                            CancellationToken           CancellationToken   = default)

        {

            #region Parse the ChangeTransactionTariff request

            // There is no binary ChangeTransactionTariff request in OCPP v1.6.
            if (JSONRequestMessage is null)
                return RequestForwardingDecision.REJECT("The given message could not be parsed!");

            if (!ChangeTransactionTariffRequest.TryParse(JSONRequestMessage.Payload,
                                                         JSONRequestMessage.RequestId,
                                                         JSONRequestMessage.Destination,
                                                         JSONRequestMessage.NetworkPath,
                                                         out var request,
                                                         out var errorResponse,
                                                         JSONRequestMessage.RequestTimestamp,
                                                         JSONRequestMessage.RequestTimeout - SteadyNow,
                                                         JSONRequestMessage.EventTrackingId,
                                                         parentNetworkingNode.OCPP.CustomChangeTransactionTariffRequestParser))
            {
                return RequestForwardingDecision.REJECT(errorResponse);
            }

            #endregion

            #region Send OnChangeTransactionTariffRequestReceived event

            await LogEvent(
                      OnChangeTransactionTariffRequestReceived,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          WebSocketConnection,
                          request,
                          CancellationToken
                      )
                  );

            #endregion


            #region Send OnChangeTransactionTariffRequestFilter event

            var forwardingDecision = await CallFilter(
                                               OnChangeTransactionTariffRequestFilter,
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
                forwardingDecision = new RequestForwardingDecision<ChangeTransactionTariffRequest, ChangeTransactionTariffResponse>(
                                         request,
                                         ForwardingDecisions.FORWARD
                                     );

            if (forwardingDecision is null ||
               (forwardingDecision.Result == ForwardingDecisions.REJECT && forwardingDecision.RejectResponse is null))
            {

                // For whoever looks at the decision. The sender is told by a CALLERROR.
                var response = new ChangeTransactionTariffResponse(
                                   request,
                                   TariffChangeStatus.Rejected,
                                   Result: Result.Filtered(RequestForwardingDecision.DefaultLogMessage)
                               );

                forwardingDecision = RejectedWith(
                                         forwardingDecision,
                                         request,
                                         response,
                                         response.ToJSON(
                                             true,
                                             parentNetworkingNode.OCPP.CustomChangeTransactionTariffResponseSerializer,
                                             parentNetworkingNode.OCPP.CustomNetworkTimeStatusInfoSerializer,
                                             parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                             parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                         )
                                     );

            }

            #endregion

            if (forwardingDecision.NewRequest is not null)
                forwardingDecision.NewJSONRequest = forwardingDecision.NewRequest.ToJSON(
                                                        true,
                                                        parentNetworkingNode.OCPP.CustomChangeTransactionTariffRequestSerializer,
                                                        parentNetworkingNode.OCPP.CustomTariffSerializer,
                                                        parentNetworkingNode.OCPP.CustomMessageContentSerializer,
                                                        parentNetworkingNode.OCPP.CustomPriceSerializer,
                                                        parentNetworkingNode.OCPP.CustomTaxRateSerializer,
                                                        parentNetworkingNode.OCPP.CustomTariffConditionsSerializer,
                                                        parentNetworkingNode.OCPP.CustomTariffEnergySerializer,
                                                        parentNetworkingNode.OCPP.CustomTariffEnergyPriceSerializer,
                                                        parentNetworkingNode.OCPP.CustomTariffTimeSerializer,
                                                        parentNetworkingNode.OCPP.CustomTariffTimePriceSerializer,
                                                        parentNetworkingNode.OCPP.CustomTariffFixedSerializer,
                                                        parentNetworkingNode.OCPP.CustomTariffFixedPriceSerializer,
                                                        parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                                        parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                                    );

            #region Send OnChangeTransactionTariffRequestFiltered event

            await LogEvent(
                      OnChangeTransactionTariffRequestFiltered,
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


            #region Attach OnChangeTransactionTariffRequestSent event

            if (forwardingDecision.Result == ForwardingDecisions.FORWARD && OnChangeTransactionTariffRequestSent is not null)
                forwardingDecision.SentMessageLogger = async sentMessageResult =>
                    await LogEvent(
                              OnChangeTransactionTariffRequestSent,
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
