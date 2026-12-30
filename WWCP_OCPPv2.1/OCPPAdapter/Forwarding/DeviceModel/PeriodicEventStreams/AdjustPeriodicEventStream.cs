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
using cloud.charging.open.protocols.OCPPv2_1.CSMS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.NetworkingNode
{

    #region Delegates

    /// <summary>
    /// An AdjustPeriodicEventStream request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task<RequestForwardingDecision<AdjustPeriodicEventStreamRequest, AdjustPeriodicEventStreamResponse>>

        OnAdjustPeriodicEventStreamRequestFilterDelegate(DateTimeOffset                    Timestamp,
                                                         IEventSender                      Sender,
                                                         IMessageConnection                Connection,
                                                         AdjustPeriodicEventStreamRequest  Request,
                                                         CancellationToken                 CancellationToken);


    /// <summary>
    /// A filtered AdjustPeriodicEventStream request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="ForwardingDecision">The forwarding decision.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task

        OnAdjustPeriodicEventStreamRequestFilteredDelegate(DateTimeOffset                                                                                  Timestamp,
                                                           IEventSender                                                                                    Sender,
                                                           IMessageConnection                                                                              Connection,
                                                           AdjustPeriodicEventStreamRequest                                                                Request,
                                                           RequestForwardingDecision<AdjustPeriodicEventStreamRequest, AdjustPeriodicEventStreamResponse>  ForwardingDecision,
                                                           CancellationToken                                                                               CancellationToken);

    #endregion

    public partial class OCPPWebSocketAdapterFORWARD
    {

        #region Events

        public event OnAdjustPeriodicEventStreamRequestReceivedDelegate?    OnAdjustPeriodicEventStreamRequestReceived;
        public event OnAdjustPeriodicEventStreamRequestFilterDelegate?      OnAdjustPeriodicEventStreamRequestFilter;
        public event OnAdjustPeriodicEventStreamRequestFilteredDelegate?    OnAdjustPeriodicEventStreamRequestFiltered;
        public event OnAdjustPeriodicEventStreamRequestSentDelegate?        OnAdjustPeriodicEventStreamRequestSent;

        public event OnAdjustPeriodicEventStreamResponseReceivedDelegate?   OnAdjustPeriodicEventStreamResponseReceived;
        public event OnAdjustPeriodicEventStreamResponseSentDelegate?       OnAdjustPeriodicEventStreamResponseSent;

        #endregion

        public async Task<RequestForwardingDecision>

            Forward_AdjustPeriodicEventStream(OCPP_JSONRequestMessage    JSONRequestMessage,
                                              OCPP_BinaryRequestMessage  BinaryRequestMessage,
                                              IMessageConnection         WebSocketConnection,
                                              CancellationToken          CancellationToken   = default)

        {

            #region Parse the AdjustPeriodicEventStream request

            if (!AdjustPeriodicEventStreamRequest.TryParse(JSONRequestMessage.Payload,
                                                           JSONRequestMessage.RequestId,
                                                           JSONRequestMessage.Destination,
                                                           JSONRequestMessage.NetworkPath,
                                                           out var request,
                                                           out var errorResponse,
                                                           JSONRequestMessage.RequestTimestamp,
                                                           JSONRequestMessage.RequestTimeout - SteadyNow,
                                                           JSONRequestMessage.EventTrackingId,
                                                           parentNetworkingNode.OCPP.CustomAdjustPeriodicEventStreamRequestParser))
            {
                return RequestForwardingDecision.REJECT(errorResponse);
            }

            #endregion

            #region Send OnAdjustPeriodicEventStreamRequestReceived event

            await LogEvent(
                      OnAdjustPeriodicEventStreamRequestReceived,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          WebSocketConnection,
                          request,
                          CancellationToken
                      )
                  );

            #endregion


            #region Send OnAdjustPeriodicEventStreamRequestFilter event

            var forwardingDecision = await CallFilter(
                                               OnAdjustPeriodicEventStreamRequestFilter,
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
                forwardingDecision = new RequestForwardingDecision<AdjustPeriodicEventStreamRequest, AdjustPeriodicEventStreamResponse>(
                                         request,
                                         ForwardingDecisions.FORWARD
                                     );

            if (forwardingDecision is null ||
               (forwardingDecision.Result == ForwardingDecisions.REJECT && forwardingDecision.RejectResponse is null))
            {

                var response = forwardingDecision?.RejectResponse ??
                                   new AdjustPeriodicEventStreamResponse(
                                       request,
                                       GenericStatus.Rejected,
                                       Result: Result.Filtered(RequestForwardingDecision.DefaultLogMessage)
                                   );

                forwardingDecision = new RequestForwardingDecision<AdjustPeriodicEventStreamRequest, AdjustPeriodicEventStreamResponse>(
                                         request,
                                         ForwardingDecisions.REJECT,
                                         response,
                                         response.ToJSON(
                                             false,
                                             parentNetworkingNode.OCPP.CustomAdjustPeriodicEventStreamResponseSerializer,
                                             parentNetworkingNode.OCPP.CustomStatusInfoSerializer,
                                             parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                             parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                         )
                                     );

            }

            #endregion

            if (forwardingDecision.NewRequest is not null)
                forwardingDecision.NewJSONRequest = forwardingDecision.NewRequest.ToJSON(
                                                        false,
                                                        parentNetworkingNode.OCPP.CustomAdjustPeriodicEventStreamRequestSerializer,
                                                        parentNetworkingNode.OCPP.CustomPeriodicEventStreamParametersSerializer,
                                                        parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                                        parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                                    );

            #region Send OnAdjustPeriodicEventStreamRequestFiltered event

            await LogEvent(
                      OnAdjustPeriodicEventStreamRequestFiltered,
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


            #region Attach OnAdjustPeriodicEventStreamRequestSent event

            if (forwardingDecision.Result == ForwardingDecisions.FORWARD)
            {

                var sentLogging = OnAdjustPeriodicEventStreamRequestSent;
                if (sentLogging is not null)
                    forwardingDecision.SentMessageLogger = async (sentMessageResult) =>
                        await LogEvent(
                                  OnAdjustPeriodicEventStreamRequestSent,
                                  loggingDelegate => loggingDelegate.Invoke(
                                      Now,
                                      parentNetworkingNode,
                                      sentMessageResult.Connection,
                                      request,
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
