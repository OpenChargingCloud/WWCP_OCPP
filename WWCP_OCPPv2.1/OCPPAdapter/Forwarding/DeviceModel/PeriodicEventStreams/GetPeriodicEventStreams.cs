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
    /// An GetPeriodicEventStreams request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task<RequestForwardingDecision<GetPeriodicEventStreamsRequest, GetPeriodicEventStreamsResponse>>

        OnGetPeriodicEventStreamsRequestFilterDelegate(DateTimeOffset                  Timestamp,
                                                       IEventSender                    Sender,
                                                       IMessageConnection              Connection,
                                                       GetPeriodicEventStreamsRequest  Request,
                                                       CancellationToken               CancellationToken);


    /// <summary>
    /// A filtered GetPeriodicEventStreams request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="ForwardingDecision">The forwarding decision.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task

        OnGetPeriodicEventStreamsRequestFilteredDelegate(DateTimeOffset                                                                              Timestamp,
                                                         IEventSender                                                                                Sender,
                                                         IMessageConnection                                                                          Connection,
                                                         GetPeriodicEventStreamsRequest                                                              Request,
                                                         RequestForwardingDecision<GetPeriodicEventStreamsRequest, GetPeriodicEventStreamsResponse>  ForwardingDecision,
                                                         CancellationToken                                                                           CancellationToken);

    #endregion

    public partial class OCPPWebSocketAdapterFORWARD
    {

        #region Events

        public event OnGetPeriodicEventStreamsRequestReceivedDelegate?    OnGetPeriodicEventStreamsRequestReceived;
        public event OnGetPeriodicEventStreamsRequestFilterDelegate?      OnGetPeriodicEventStreamsRequestFilter;
        public event OnGetPeriodicEventStreamsRequestFilteredDelegate?    OnGetPeriodicEventStreamsRequestFiltered;
        public event OnGetPeriodicEventStreamsRequestSentDelegate?        OnGetPeriodicEventStreamsRequestSent;

        public event OnGetPeriodicEventStreamsResponseReceivedDelegate?   OnGetPeriodicEventStreamsResponseReceived;
        public event OnGetPeriodicEventStreamsResponseSentDelegate?       OnGetPeriodicEventStreamsResponseSent;

        #endregion

        public async Task<RequestForwardingDecision>

            Forward_GetPeriodicEventStream(OCPP_JSONRequestMessage    JSONRequestMessage,
                                           OCPP_BinaryRequestMessage  BinaryRequestMessage,
                                           IMessageConnection         WebSocketConnection,
                                           CancellationToken          CancellationToken   = default)

        {

            #region Parse the GetPeriodicEventStreams request

            if (!GetPeriodicEventStreamsRequest.TryParse(JSONRequestMessage.Payload,
                                                         JSONRequestMessage.RequestId,
                                                         JSONRequestMessage.Destination,
                                                         JSONRequestMessage.NetworkPath,
                                                         out var request,
                                                         out var errorResponse,
                                                         JSONRequestMessage.RequestTimestamp,
                                                         JSONRequestMessage.RequestTimeout - SteadyNow,
                                                         JSONRequestMessage.EventTrackingId,
                                                         parentNetworkingNode.OCPP.CustomGetPeriodicEventStreamsRequestParser))
            {
                return RequestForwardingDecision.REJECT(errorResponse);
            }

            #endregion

            #region Send OnGetPeriodicEventStreamsRequestReceived event

            await LogEvent(
                      OnGetPeriodicEventStreamsRequestReceived,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          WebSocketConnection,
                          request,
                          CancellationToken
                      )
                  );

            #endregion


            #region Send OnGetPeriodicEventStreamsRequestFilter event

            var forwardingDecision = await CallFilter(
                                               OnGetPeriodicEventStreamsRequestFilter,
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
                forwardingDecision = new RequestForwardingDecision<GetPeriodicEventStreamsRequest, GetPeriodicEventStreamsResponse>(
                                         request,
                                         ForwardingDecisions.FORWARD
                                     );

            if (forwardingDecision is null ||
               (forwardingDecision.Result == ForwardingDecisions.REJECT && forwardingDecision.RejectResponse is null))
            {

                var response = forwardingDecision?.RejectResponse ??
                                   new GetPeriodicEventStreamsResponse(
                                       request,
                                       Result: Result.Filtered(RequestForwardingDecision.DefaultLogMessage)
                                   );

                forwardingDecision = new RequestForwardingDecision<GetPeriodicEventStreamsRequest, GetPeriodicEventStreamsResponse>(
                                         request,
                                         ForwardingDecisions.REJECT,
                                         response,
                                         response.ToJSON(
                                             false,
                                             parentNetworkingNode.OCPP.CustomGetPeriodicEventStreamsResponseSerializer,
                                             parentNetworkingNode.OCPP.CustomConstantStreamDataSerializer,
                                             parentNetworkingNode.OCPP.CustomPeriodicEventStreamParametersSerializer,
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
                                                        parentNetworkingNode.OCPP.CustomGetPeriodicEventStreamsRequestSerializer,
                                                        parentNetworkingNode.OCPP.CustomSignaturePolicySerializer,
                                                        parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                                        parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                                    );

            #region Send OnGetPeriodicEventStreamsRequestFiltered event

            await LogEvent(
                      OnGetPeriodicEventStreamsRequestFiltered,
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


            #region Attach OnGetPeriodicEventStreamsRequestSent event

            if (forwardingDecision.Result == ForwardingDecisions.FORWARD)
            {

                var sentLogging = OnGetPeriodicEventStreamsRequestSent;
                if (sentLogging is not null)
                    forwardingDecision.SentMessageLogger = async (sentMessageResult) =>
                        await LogEvent(
                                  OnGetPeriodicEventStreamsRequestSent,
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
