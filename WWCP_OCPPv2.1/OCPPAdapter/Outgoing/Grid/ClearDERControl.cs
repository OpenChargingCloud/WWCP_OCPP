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
    /// A delegate called whenever a ClearDERControl request was sent.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request logging.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="Request">The request.</param>
    /// <param name="SentMessageResult">The result of the send message process.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnClearDERControlRequestSentDelegate(DateTimeOffset          Timestamp,
                                                              IEventSender            Sender,
                                                              IMessageConnection?     Connection,
                                                              ClearDERControlRequest  Request,
                                                              SentMessageResults      SentMessageResult,
                                                              CancellationToken       CancellationToken);


    /// <summary>
    /// A ClearDERControl response.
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

        OnClearDERControlResponseSentDelegate(DateTimeOffset           Timestamp,
                                              IEventSender             Sender,
                                              IMessageConnection?      Connection,
                                              ClearDERControlRequest   Request,
                                              ClearDERControlResponse  Response,
                                              TimeSpan                 Runtime,
                                              SentMessageResults       SentMessageResult,
                                              CancellationToken        CancellationToken);


    /// <summary>
    /// A logging delegate called whenever a ClearDERControl request error was sent.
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

        OnClearDERControlRequestErrorSentDelegate(DateTimeOffset                Timestamp,
                                                  IEventSender                  Sender,
                                                  IMessageConnection?           Connection,
                                                  ClearDERControlRequest?       Request,
                                                  OCPP_JSONRequestErrorMessage  RequestErrorMessage,
                                                  TimeSpan?                     Runtime,
                                                  SentMessageResults            SentMessageResult,
                                                  CancellationToken             CancellationToken);


    /// <summary>
    /// A logging delegate called whenever a ClearDERControl response error was sent.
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

        OnClearDERControlResponseErrorSentDelegate(DateTimeOffset                 Timestamp,
                                                   IEventSender                   Sender,
                                                   IMessageConnection?            Connection,
                                                   ClearDERControlRequest?        Request,
                                                   ClearDERControlResponse?       Response,
                                                   OCPP_JSONResponseErrorMessage  ResponseErrorMessage,
                                                   TimeSpan?                      Runtime,
                                                   SentMessageResults             SentMessageResult,
                                                   CancellationToken              CancellationToken);

    #endregion


    public partial class OCPPWebSocketAdapterOUT
    {

        #region Send ClearDERControl request

        /// <summary>
        /// An event fired whenever a ClearDERControl request was sent.
        /// </summary>
        public event OnClearDERControlRequestSentDelegate?  OnClearDERControlRequestSent;


        /// <summary>
        /// Send a ClearDERControl request.
        /// </summary>
        /// <param name="Request">A ClearDERControl request.</param>
        public async Task<ClearDERControlResponse>

            ClearDERControl(ClearDERControlRequest Request)

        {

            ClearDERControlResponse? response = null;

            try
            {

                #region Sign request message

                if (!parentNetworkingNode.OCPP.SignaturePolicy.SignRequestMessage(
                        Request,
                        Request.ToJSON(
                            true,
                            parentNetworkingNode.OCPP.CustomClearDERControlRequestSerializer,
                            parentNetworkingNode.OCPP.CustomSignatureSerializer,
                            parentNetworkingNode.OCPP.CustomCustomDataSerializer
                        ),
                        out var signingErrors
                    ))
                {

                    response = ClearDERControlResponse.SignatureError(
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
                                                             parentNetworkingNode.OCPP.CustomClearDERControlRequestSerializer,
                                                             parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                                             parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                                         )
                                                     ),

                                                     sentMessageResult => LogEvent(
                                                         OnClearDERControlRequestSent,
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
                        response = await parentNetworkingNode.OCPP.IN.Receive_ClearDERControlResponse(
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
                        response = await parentNetworkingNode.OCPP.IN.Receive_ClearDERControlRequestError(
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

                    response ??= new ClearDERControlResponse(
                                     Request,
                                     DERControlStatus.Rejected,
                                     Result: Result.FromSendRequestState(sendRequestState)
                                 );

                }

            }
            catch (Exception e)
            {

                response = ClearDERControlResponse.ExceptionOccurred(
                               Request,
                               e
                           );

            }

            return response;

        }

        #endregion


        #region Send OnClearDERControlResponseSent event

        /// <summary>
        /// An event sent whenever a ClearDERControl response was sent.
        /// </summary>
        public event OnClearDERControlResponseSentDelegate?  OnClearDERControlResponseSent;

        public Task SendOnClearDERControlResponseSent(DateTimeOffset           Timestamp,
                                                      IEventSender             Sender,
                                                      IMessageConnection?      Connection,
                                                      ClearDERControlRequest   Request,
                                                      ClearDERControlResponse  Response,
                                                      TimeSpan                 Runtime,
                                                      SentMessageResults       SentMessageResult,
                                                      CancellationToken        CancellationToken   = default)

            => LogEvent(
                   OnClearDERControlResponseSent,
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

        #region Send OnClearDERControlRequestErrorSent event

        /// <summary>
        /// An event sent whenever a ClearDERControl request error was sent.
        /// </summary>
        public event OnClearDERControlRequestErrorSentDelegate? OnClearDERControlRequestErrorSent;


        public Task SendOnClearDERControlRequestErrorSent(DateTimeOffset                Timestamp,
                                                          IEventSender                  Sender,
                                                          IMessageConnection?           Connection,
                                                          ClearDERControlRequest?       Request,
                                                          OCPP_JSONRequestErrorMessage  RequestErrorMessage,
                                                          TimeSpan                      Runtime,
                                                          SentMessageResults            SentMessageResult,
                                                          CancellationToken             CancellationToken   = default)

            => LogEvent(
                   OnClearDERControlRequestErrorSent,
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

        #region Send OnClearDERControlResponseErrorSent event

        /// <summary>
        /// An event sent whenever a ClearDERControl response error was sent.
        /// </summary>
        public event OnClearDERControlResponseErrorSentDelegate? OnClearDERControlResponseErrorSent;


        public Task SendOnClearDERControlResponseErrorSent(DateTimeOffset                 Timestamp,
                                                           IEventSender                   Sender,
                                                           IMessageConnection?            Connection,
                                                           ClearDERControlRequest?        Request,
                                                           ClearDERControlResponse?       Response,
                                                           OCPP_JSONResponseErrorMessage  ResponseErrorMessage,
                                                           TimeSpan                       Runtime,
                                                           SentMessageResults             SentMessageResult,
                                                           CancellationToken              CancellationToken   = default)

            => LogEvent(
                   OnClearDERControlResponseErrorSent,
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