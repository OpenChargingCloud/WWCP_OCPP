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
    /// An ReportDERControl request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task<RequestForwardingDecision<ReportDERControlRequest, ReportDERControlResponse>>

        OnReportDERControlRequestFilterDelegate(DateTimeOffset           Timestamp,
                                                IEventSender             Sender,
                                                IMessageConnection       Connection,
                                                ReportDERControlRequest  Request,
                                                CancellationToken        CancellationToken);


    /// <summary>
    /// A filtered ReportDERControl request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="ForwardingDecision">The forwarding decision.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task

        OnReportDERControlRequestFilteredDelegate(DateTimeOffset                                                                Timestamp,
                                                  IEventSender                                                                  Sender,
                                                  IMessageConnection                                                            Connection,
                                                  ReportDERControlRequest                                                       Request,
                                                  RequestForwardingDecision<ReportDERControlRequest, ReportDERControlResponse>  ForwardingDecision,
                                                  CancellationToken                                                             CancellationToken);

    #endregion

    public partial class OCPPWebSocketAdapterFORWARD
    {

        #region Events

        public event OnReportDERControlRequestReceivedDelegate?    OnReportDERControlRequestReceived;
        public event OnReportDERControlRequestFilterDelegate?      OnReportDERControlRequestFilter;
        public event OnReportDERControlRequestFilteredDelegate?    OnReportDERControlRequestFiltered;
        public event OnReportDERControlRequestSentDelegate?        OnReportDERControlRequestSent;

        public event OnReportDERControlResponseReceivedDelegate?   OnReportDERControlResponseReceived;
        public event OnReportDERControlResponseSentDelegate?       OnReportDERControlResponseSent;

        #endregion

        public async Task<RequestForwardingDecision>

            Forward_ReportDERControl(OCPP_JSONRequestMessage    JSONRequestMessage,
                                     OCPP_BinaryRequestMessage  BinaryRequestMessage,
                                     IMessageConnection         WebSocketConnection,
                                     CancellationToken          CancellationToken   = default)

        {

            #region Parse the ReportDERControl request

            if (!ReportDERControlRequest.TryParse(JSONRequestMessage.Payload,
                                                  JSONRequestMessage.RequestId,
                                                  JSONRequestMessage.Destination,
                                                  JSONRequestMessage.NetworkPath,
                                                  out var request,
                                                  out var errorResponse,
                                                  JSONRequestMessage.RequestTimestamp,
                                                  JSONRequestMessage.RequestTimeout - SteadyNow,
                                                  JSONRequestMessage.EventTrackingId,
                                                  parentNetworkingNode.OCPP.CustomReportDERControlRequestParser))
            {
                return RequestForwardingDecision.REJECT(errorResponse);
            }

            #endregion

            #region Send OnReportDERControlRequestReceived event

            await LogEvent(
                      OnReportDERControlRequestReceived,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          WebSocketConnection,
                          request,
                          CancellationToken
                      )
                  );

            #endregion


            #region Send OnReportDERControlRequestFilter event

            var forwardingDecision = await CallFilter(
                                               OnReportDERControlRequestFilter,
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
                forwardingDecision = new RequestForwardingDecision<ReportDERControlRequest, ReportDERControlResponse>(
                                         request,
                                         ForwardingDecisions.FORWARD
                                     );

            if (forwardingDecision is null ||
               (forwardingDecision.Result == ForwardingDecisions.REJECT && forwardingDecision.RejectResponse is null))
            {

                var response = forwardingDecision?.RejectResponse ??
                                   new ReportDERControlResponse(
                                       request,
                                       Result: Result.Filtered(RequestForwardingDecision.DefaultLogMessage)
                                   );

                forwardingDecision = new RequestForwardingDecision<ReportDERControlRequest, ReportDERControlResponse>(
                                         request,
                                         ForwardingDecisions.REJECT,
                                         response,
                                         response.ToJSON(
                                             false,
                                             parentNetworkingNode.OCPP.CustomReportDERControlResponseSerializer,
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
                                                        parentNetworkingNode.OCPP.CustomReportDERControlRequestSerializer,
                                                        parentNetworkingNode.OCPP.CustomDERCurveSerializer,
                                                        parentNetworkingNode.OCPP.CustomDERCurvePointSerializer,
                                                        parentNetworkingNode.OCPP.CustomHysteresisSerializer,
                                                        parentNetworkingNode.OCPP.CustomReactivePowerParametersSerializer,
                                                        parentNetworkingNode.OCPP.CustomVoltageParametersSerializer,
                                                        parentNetworkingNode.OCPP.CustomDEREnterServiceSerializer,
                                                        parentNetworkingNode.OCPP.CustomFixedPowerFactorSerializer,
                                                        parentNetworkingNode.OCPP.CustomFixedVARSerializer,
                                                        parentNetworkingNode.OCPP.CustomFrequencyDroopSerializer,
                                                        parentNetworkingNode.OCPP.CustomDERGradientSerializer,
                                                        parentNetworkingNode.OCPP.CustomDERLimitMaxDischargeSerializer,
                                                        parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                                        parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                                    );

            #region Send OnReportDERControlRequestFiltered event

            await LogEvent(
                      OnReportDERControlRequestFiltered,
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


            #region Attach OnReportDERControlRequestSent event

            if (forwardingDecision.Result == ForwardingDecisions.FORWARD)
            {

                var sentLogging = OnReportDERControlRequestSent;
                if (sentLogging is not null)
                    forwardingDecision.SentMessageLogger = async (sentMessageResult) =>
                        await LogEvent(
                                  OnReportDERControlRequestSent,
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
