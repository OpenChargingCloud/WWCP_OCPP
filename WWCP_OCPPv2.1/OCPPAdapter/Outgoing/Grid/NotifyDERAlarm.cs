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
    /// A delegate called whenever a NotifyDERAlarm request was sent.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request logging.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="Request">The request.</param>
    /// <param name="SentMessageResult">The result of the send message process.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnNotifyDERAlarmRequestSentDelegate(DateTimeOffset         Timestamp,
                                                             IEventSender           Sender,
                                                             IMessageConnection?    Connection,
                                                             NotifyDERAlarmRequest  Request,
                                                             SentMessageResults     SentMessageResult,
                                                             CancellationToken      CancellationToken);


    /// <summary>
    /// A NotifyDERAlarm response.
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

        OnNotifyDERAlarmResponseSentDelegate(DateTimeOffset          Timestamp,
                                             IEventSender            Sender,
                                             IMessageConnection?     Connection,
                                             NotifyDERAlarmRequest   Request,
                                             NotifyDERAlarmResponse  Response,
                                             TimeSpan                Runtime,
                                             SentMessageResults      SentMessageResult,
                                             CancellationToken       CancellationToken);


    /// <summary>
    /// A logging delegate called whenever a NotifyDERAlarm request error was sent.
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

        OnNotifyDERAlarmRequestErrorSentDelegate(DateTimeOffset                Timestamp,
                                                 IEventSender                  Sender,
                                                 IMessageConnection?           Connection,
                                                 NotifyDERAlarmRequest?        Request,
                                                 OCPP_JSONRequestErrorMessage  RequestErrorMessage,
                                                 TimeSpan?                     Runtime,
                                                 SentMessageResults            SentMessageResult,
                                                 CancellationToken             CancellationToken);


    /// <summary>
    /// A logging delegate called whenever a NotifyDERAlarm response error was sent.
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

        OnNotifyDERAlarmResponseErrorSentDelegate(DateTimeOffset                 Timestamp,
                                                  IEventSender                   Sender,
                                                  IMessageConnection?            Connection,
                                                  NotifyDERAlarmRequest?         Request,
                                                  NotifyDERAlarmResponse?        Response,
                                                  OCPP_JSONResponseErrorMessage  ResponseErrorMessage,
                                                  TimeSpan?                      Runtime,
                                                  SentMessageResults             SentMessageResult,
                                                  CancellationToken              CancellationToken);

    #endregion


    public partial class OCPPWebSocketAdapterOUT
    {

        #region Send NotifyDERAlarm request

        /// <summary>
        /// An event fired whenever a NotifyDERAlarm request was sent.
        /// </summary>
        public event OnNotifyDERAlarmRequestSentDelegate?  OnNotifyDERAlarmRequestSent;


        /// <summary>
        /// Send a NotifyDERAlarm request.
        /// </summary>
        /// <param name="Request">A NotifyDERAlarm request.</param>
        public async Task<NotifyDERAlarmResponse>

            NotifyDERAlarm(NotifyDERAlarmRequest Request)

        {

            NotifyDERAlarmResponse? response = null;

            try
            {

                #region Sign request message

                if (!parentNetworkingNode.OCPP.SignaturePolicy.SignRequestMessage(
                        Request,
                        Request.ToJSON(
                            true,
                            parentNetworkingNode.OCPP.CustomNotifyDERAlarmRequestSerializer,
                            parentNetworkingNode.OCPP.CustomSignatureSerializer,
                            parentNetworkingNode.OCPP.CustomCustomDataSerializer
                        ),
                        out var signingErrors
                    ))
                {

                    response = NotifyDERAlarmResponse.SignatureError(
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
                                                             parentNetworkingNode.OCPP.CustomNotifyDERAlarmRequestSerializer,
                                                             parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                                             parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                                         )
                                                     ),

                                                     sentMessageResult => LogEvent(
                                                         OnNotifyDERAlarmRequestSent,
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
                        response = await parentNetworkingNode.OCPP.IN.Receive_NotifyDERAlarmResponse(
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
                        response = await parentNetworkingNode.OCPP.IN.Receive_NotifyDERAlarmRequestError(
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

                    response ??= new NotifyDERAlarmResponse(
                                     Request,
                                     Result: Result.FromSendRequestState(sendRequestState)
                                 );

                }

            }
            catch (Exception e)
            {

                response = NotifyDERAlarmResponse.ExceptionOccurred(
                               Request,
                               e
                           );

            }

            return response;

        }

        #endregion


        #region Send OnNotifyDERAlarmResponseSent event

        /// <summary>
        /// An event sent whenever a NotifyDERAlarm response was sent.
        /// </summary>
        public event OnNotifyDERAlarmResponseSentDelegate?  OnNotifyDERAlarmResponseSent;

        public Task SendOnNotifyDERAlarmResponseSent(DateTimeOffset          Timestamp,
                                                     IEventSender            Sender,
                                                     IMessageConnection?     Connection,
                                                     NotifyDERAlarmRequest   Request,
                                                     NotifyDERAlarmResponse  Response,
                                                     TimeSpan                Runtime,
                                                     SentMessageResults      SentMessageResult,
                                                     CancellationToken       CancellationToken   = default)

            => LogEvent(
                   OnNotifyDERAlarmResponseSent,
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

        #region Send OnNotifyDERAlarmRequestErrorSent event

        /// <summary>
        /// An event sent whenever a NotifyDERAlarm request error was sent.
        /// </summary>
        public event OnNotifyDERAlarmRequestErrorSentDelegate? OnNotifyDERAlarmRequestErrorSent;


        public Task SendOnNotifyDERAlarmRequestErrorSent(DateTimeOffset                Timestamp,
                                                         IEventSender                  Sender,
                                                         IMessageConnection?           Connection,
                                                         NotifyDERAlarmRequest?        Request,
                                                         OCPP_JSONRequestErrorMessage  RequestErrorMessage,
                                                         TimeSpan                      Runtime,
                                                         SentMessageResults            SentMessageResult,
                                                         CancellationToken             CancellationToken   = default)

            => LogEvent(
                   OnNotifyDERAlarmRequestErrorSent,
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

        #region Send OnNotifyDERAlarmResponseErrorSent event

        /// <summary>
        /// An event sent whenever a NotifyDERAlarm response error was sent.
        /// </summary>
        public event OnNotifyDERAlarmResponseErrorSentDelegate? OnNotifyDERAlarmResponseErrorSent;


        public Task SendOnNotifyDERAlarmResponseErrorSent(DateTimeOffset                 Timestamp,
                                                          IEventSender                   Sender,
                                                          IMessageConnection?            Connection,
                                                          NotifyDERAlarmRequest?         Request,
                                                          NotifyDERAlarmResponse?        Response,
                                                          OCPP_JSONResponseErrorMessage  ResponseErrorMessage,
                                                          TimeSpan                       Runtime,
                                                          SentMessageResults             SentMessageResult,
                                                          CancellationToken              CancellationToken   = default)

            => LogEvent(
                   OnNotifyDERAlarmResponseErrorSent,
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