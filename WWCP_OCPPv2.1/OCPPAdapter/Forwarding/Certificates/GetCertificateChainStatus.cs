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
    /// An GetCertificateChainStatus request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task<RequestForwardingDecision<GetCertificateChainStatusRequest, GetCertificateChainStatusResponse>>

        OnGetCertificateChainStatusRequestFilterDelegate(DateTimeOffset                    Timestamp,
                                                         IEventSender                      Sender,
                                                         IMessageConnection                Connection,
                                                         GetCertificateChainStatusRequest  Request,
                                                         CancellationToken                 CancellationToken);


    /// <summary>
    /// A filtered GetCertificateChainStatus request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="ForwardingDecision">The forwarding decision.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task

        OnGetCertificateChainStatusRequestFilteredDelegate(DateTimeOffset                                                                                  Timestamp,
                                                           IEventSender                                                                                    Sender,
                                                           IMessageConnection                                                                              Connection,
                                                           GetCertificateChainStatusRequest                                                                Request,
                                                           RequestForwardingDecision<GetCertificateChainStatusRequest, GetCertificateChainStatusResponse>  ForwardingDecision,
                                                           CancellationToken                                                                               CancellationToken);

    #endregion

    public partial class OCPPWebSocketAdapterFORWARD
    {

        #region Events

        public event OnGetCertificateChainStatusRequestReceivedDelegate?    OnGetCertificateChainStatusRequestReceived;
        public event OnGetCertificateChainStatusRequestFilterDelegate?      OnGetCertificateChainStatusRequestFilter;
        public event OnGetCertificateChainStatusRequestFilteredDelegate?    OnGetCertificateChainStatusRequestFiltered;
        public event OnGetCertificateChainStatusRequestSentDelegate?        OnGetCertificateChainStatusRequestSent;

        public event OnGetCertificateChainStatusResponseReceivedDelegate?   OnGetCertificateChainStatusResponseReceived;
        public event OnGetCertificateChainStatusResponseSentDelegate?       OnGetCertificateChainStatusResponseSent;

        #endregion

        public async Task<RequestForwardingDecision>

            Forward_GetCertificateChainStatus(OCPP_JSONRequestMessage    JSONRequestMessage,
                                              OCPP_BinaryRequestMessage  BinaryRequestMessage,
                                              IMessageConnection         WebSocketConnection,
                                              CancellationToken          CancellationToken   = default)

        {

            #region Parse the GetCertificateChainStatus request

            if (!GetCertificateChainStatusRequest.TryParse(JSONRequestMessage.Payload,
                                                           JSONRequestMessage.RequestId,
                                                           JSONRequestMessage.Destination,
                                                           JSONRequestMessage.NetworkPath,
                                                           out var request,
                                                           out var errorResponse,
                                                           JSONRequestMessage.RequestTimestamp,
                                                           JSONRequestMessage.RequestTimeout - SteadyNow,
                                                           JSONRequestMessage.EventTrackingId,
                                                           parentNetworkingNode.OCPP.CustomGetCertificateChainStatusRequestParser))
            {
                return RequestForwardingDecision.REJECT(errorResponse);
            }

            #endregion

            #region Send OnGetCertificateChainStatusRequestReceived event

            await LogEvent(
                      OnGetCertificateChainStatusRequestReceived,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          WebSocketConnection,
                          request,
                          CancellationToken
                      )
                  );

            #endregion


            #region Send OnGetCertificateChainStatusRequestFilter event

            var forwardingDecision = await CallFilter(
                                               OnGetCertificateChainStatusRequestFilter,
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
                forwardingDecision = new RequestForwardingDecision<GetCertificateChainStatusRequest, GetCertificateChainStatusResponse>(
                                         request,
                                         ForwardingDecisions.FORWARD
                                     );

            if (forwardingDecision is null ||
               (forwardingDecision.Result == ForwardingDecisions.REJECT && forwardingDecision.RejectResponse is null))
            {

                var response = forwardingDecision?.RejectResponse ??
                                   new GetCertificateChainStatusResponse(
                                       request,
                                       [],
                                       Result: Result.Filtered(RequestForwardingDecision.DefaultLogMessage)
                                   );

                forwardingDecision = new RequestForwardingDecision<GetCertificateChainStatusRequest, GetCertificateChainStatusResponse>(
                                         request,
                                         ForwardingDecisions.REJECT,
                                         response,
                                         response.ToJSON(
                                             false,
                                             parentNetworkingNode.OCPP.CustomGetCertificateChainStatusResponseSerializer,
                                             parentNetworkingNode.OCPP.CustomCertificateStatusInfoSerializer,
                                             parentNetworkingNode.OCPP.CustomCertificateHashDataSerializer,
                                             parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                             parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                         )
                                     );

            }

            #endregion

            if (forwardingDecision.NewRequest is not null)
                forwardingDecision.NewJSONRequest = forwardingDecision.NewRequest.ToJSON(
                                                        false,
                                                        parentNetworkingNode.OCPP.CustomGetCertificateChainStatusRequestSerializer,
                                                        parentNetworkingNode.OCPP.CustomCertificateStatusRequestInfoSerializer,
                                                        parentNetworkingNode.OCPP.CustomCertificateHashDataSerializer,
                                                        parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                                        parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                                    );

            #region Send OnGetCertificateChainStatusRequestFiltered event

            await LogEvent(
                      OnGetCertificateChainStatusRequestFiltered,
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


            #region Attach OnGetCertificateChainStatusRequestSent event

            if (forwardingDecision.Result == ForwardingDecisions.FORWARD)
            {

                var sentLogging = OnGetCertificateChainStatusRequestSent;
                if (sentLogging is not null)
                    forwardingDecision.SentMessageLogger = async (sentMessageResult) =>
                        await LogEvent(
                                  OnGetCertificateChainStatusRequestSent,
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
