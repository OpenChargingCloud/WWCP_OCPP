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

using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.WebSockets;
using cloud.charging.open.protocols.WWCP.WebSockets;
using cloud.charging.open.protocols.OCPP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.NetworkingNode
{

    #region Logging Delegates

    /// <summary>
    /// A delegate called whenever a ReportDERControl request was sent.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request logging.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="Request">The request.</param>
    /// <param name="SentMessageResult">The result of the send message process.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnReportDERControlRequestSentDelegate(DateTimeOffset           Timestamp,
                                                               IEventSender             Sender,
                                                               IMessageConnection?      Connection,
                                                               ReportDERControlRequest  Request,
                                                               SentMessageResults       SentMessageResult,
                                                               CancellationToken        CancellationToken);


    /// <summary>
    /// A ReportDERControl response.
    /// </summary>
    /// <param name="Timestamp">The log timestamp of the response.</param>
    /// <param name="Sender">The sender of the response.</param>
    /// <param name="Connection">The HTTP WebSocket client connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="Response">The response.</param>
    /// <param name="Runtime">The runtime of this request.</param>
    /// <param name="SentMessageResult">The result of the send message process.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task

        OnReportDERControlResponseSentDelegate(DateTimeOffset            Timestamp,
                                               IEventSender              Sender,
                                               IMessageConnection?       Connection,
                                               ReportDERControlRequest   Request,
                                               ReportDERControlResponse  Response,
                                               TimeSpan                  Runtime,
                                               SentMessageResults        SentMessageResult,
                                               CancellationToken         CancellationToken);


    /// <summary>
    /// A logging delegate called whenever a ReportDERControl request error was sent.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the request error.</param>
    /// <param name="Connection">The connection of the request error.</param>
    /// <param name="Request">The optional request (when parsable).</param>
    /// <param name="RequestErrorMessage">The request error message.</param>
    /// <param name="Runtime">The optional runtime of the request error message.</param>
    /// <param name="SentMessageResult">The result of the send message process.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task

        OnReportDERControlRequestErrorSentDelegate(DateTimeOffset                Timestamp,
                                                   IEventSender                  Sender,
                                                   IMessageConnection?           Connection,
                                                   ReportDERControlRequest?      Request,
                                                   OCPP_JSONRequestErrorMessage  RequestErrorMessage,
                                                   TimeSpan?                     Runtime,
                                                   SentMessageResults            SentMessageResult,
                                                   CancellationToken             CancellationToken);


    /// <summary>
    /// A logging delegate called whenever a ReportDERControl response error was sent.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the response error.</param>
    /// <param name="Connection">The connection of the response error.</param>
    /// <param name="Request">The optional request.</param>
    /// <param name="Response">The optional response.</param>
    /// <param name="ResponseErrorMessage">The response error message.</param>
    /// <param name="Runtime">The optional runtime of the response error message.</param>
    /// <param name="SentMessageResult">The result of the send message process.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task

        OnReportDERControlResponseErrorSentDelegate(DateTimeOffset                 Timestamp,
                                                    IEventSender                   Sender,
                                                    IMessageConnection?            Connection,
                                                    ReportDERControlRequest?       Request,
                                                    ReportDERControlResponse?      Response,
                                                    OCPP_JSONResponseErrorMessage  ResponseErrorMessage,
                                                    TimeSpan?                      Runtime,
                                                    SentMessageResults             SentMessageResult,
                                                    CancellationToken              CancellationToken);

    #endregion


    public partial class OCPPWebSocketAdapterOUT
    {

        #region Send ReportDERControl request

        /// <summary>
        /// An event fired whenever a ReportDERControl request was sent.
        /// </summary>
        public event OnReportDERControlRequestSentDelegate?  OnReportDERControlRequestSent;


        /// <summary>
        /// Send a ReportDERControl request.
        /// </summary>
        /// <param name="Request">A ReportDERControl request.</param>
        public async Task<ReportDERControlResponse>

            ReportDERControl(ReportDERControlRequest Request)

        {

            ReportDERControlResponse? response = null;

            try
            {

                #region Sign request message

                if (!parentNetworkingNode.OCPP.SignaturePolicy.SignRequestMessage(
                        Request,
                        Request.ToJSON(
                            true,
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
                        ),
                        out var signingErrors
                    ))
                {

                    response = ReportDERControlResponse.SignatureError(
                                   Request,
                                   signingErrors
                               );

                }

                #endregion

                else
                {

                    #region Send request message

                    var sendRequestState = await SendJSONRequestAndWait(

                                                     OCPP_JSONRequestMessage.FromRequest(
                                                         Request,
                                                         Request.ToJSON(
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
                                                         )
                                                     ),

                                                     sentMessageResult => LogEvent(
                                                         OnReportDERControlRequestSent,
                                                         loggingDelegate => loggingDelegate.Invoke(
                                                             Now,
                                                             parentNetworkingNode,
                                                             sentMessageResult.Connection,
                                                             Request,
                                                             sentMessageResult.Result,
                                                             Request.CancellationToken
                                                         )
                                                     )

                                                 );

                    #endregion

                    if (sendRequestState.IsValidJSONResponse(Request, out var jsonResponse))
                        response = await parentNetworkingNode.OCPP.IN.Receive_ReportDERControlResponse(
                                             Request,
                                             jsonResponse,
                                             sendRequestState.WebSocketConnectionReceived,
                                             sendRequestState.DestinationReceived,
                                             sendRequestState.NetworkPathReceived,
                                             Request.         EventTrackingId,
                                             Request.         RequestId,
                                             sendRequestState.ResponseTimestamp,
                                             Request.         CancellationToken
                                         );

                    if (sendRequestState.IsValidJSONRequestError(Request, out var jsonRequestError))
                        response = await parentNetworkingNode.OCPP.IN.Receive_ReportDERControlRequestError(
                                             Request,
                                             jsonRequestError,
                                             sendRequestState.WebSocketConnectionReceived,
                                             sendRequestState.DestinationReceived,
                                             sendRequestState.NetworkPathReceived,
                                             Request.EventTrackingId,
                                             Request.RequestId,
                                             sendRequestState.ResponseTimestamp,
                                             Request.CancellationToken
                                         );

                    response ??= new ReportDERControlResponse(
                                     Request,
                                     Result: Result.FromSendRequestState(sendRequestState)
                                 );

                }

            }
            catch (Exception e)
            {

                response = ReportDERControlResponse.ExceptionOccurred(
                               Request,
                               e
                           );

            }

            return response;

        }

        #endregion


        #region Send OnReportDERControlResponseSent event

        /// <summary>
        /// An event sent whenever a ReportDERControl response was sent.
        /// </summary>
        public event OnReportDERControlResponseSentDelegate?  OnReportDERControlResponseSent;

        public Task SendOnReportDERControlResponseSent(DateTimeOffset            Timestamp,
                                                       IEventSender              Sender,
                                                       IMessageConnection?       Connection,
                                                       ReportDERControlRequest   Request,
                                                       ReportDERControlResponse  Response,
                                                       TimeSpan                  Runtime,
                                                       SentMessageResults        SentMessageResult,
                                                       CancellationToken         CancellationToken   = default)

            => LogEvent(
                   OnReportDERControlResponseSent,
                   loggingDelegate => loggingDelegate.Invoke(
                       Timestamp,
                       Sender,
                       Connection,
                       Request,
                       Response,
                       Runtime,
                       SentMessageResult,
                       CancellationToken
                   )
               );

        #endregion

        #region Send OnReportDERControlRequestErrorSent event

        /// <summary>
        /// An event sent whenever a ReportDERControl request error was sent.
        /// </summary>
        public event OnReportDERControlRequestErrorSentDelegate? OnReportDERControlRequestErrorSent;


        public Task SendOnReportDERControlRequestErrorSent(DateTimeOffset                Timestamp,
                                                           IEventSender                  Sender,
                                                           IMessageConnection?           Connection,
                                                           ReportDERControlRequest?      Request,
                                                           OCPP_JSONRequestErrorMessage  RequestErrorMessage,
                                                           TimeSpan                      Runtime,
                                                           SentMessageResults            SentMessageResult,
                                                           CancellationToken             CancellationToken   = default)

            => LogEvent(
                   OnReportDERControlRequestErrorSent,
                   loggingDelegate => loggingDelegate.Invoke(
                       Timestamp,
                       Sender,
                       Connection,
                       Request,
                       RequestErrorMessage,
                       Runtime,
                       SentMessageResult,
                       CancellationToken
                   )
               );

        #endregion

        #region Send OnReportDERControlResponseErrorSent event

        /// <summary>
        /// An event sent whenever a ReportDERControl response error was sent.
        /// </summary>
        public event OnReportDERControlResponseErrorSentDelegate? OnReportDERControlResponseErrorSent;


        public Task SendOnReportDERControlResponseErrorSent(DateTimeOffset                 Timestamp,
                                                            IEventSender                   Sender,
                                                            IMessageConnection?            Connection,
                                                            ReportDERControlRequest?       Request,
                                                            ReportDERControlResponse?      Response,
                                                            OCPP_JSONResponseErrorMessage  ResponseErrorMessage,
                                                            TimeSpan                       Runtime,
                                                            SentMessageResults             SentMessageResult,
                                                            CancellationToken              CancellationToken   = default)

            => LogEvent(
                   OnReportDERControlResponseErrorSent,
                   loggingDelegate => loggingDelegate.Invoke(
                       Timestamp,
                       Sender,
                       Connection,
                       Request,
                       Response,
                       ResponseErrorMessage,
                       Runtime,
                       SentMessageResult,
                       CancellationToken
                   )
               );

        #endregion

    }

}