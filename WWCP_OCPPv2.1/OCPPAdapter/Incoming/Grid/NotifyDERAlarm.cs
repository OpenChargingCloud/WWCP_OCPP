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

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;
using org.GraphDefined.Vanaheimr.Hermod.Messaging;

using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.WebSockets;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.OCPP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.NetworkingNode
{

    #region Logging Delegates

    /// <summary>
    /// A logging delegate called whenever a NotifyDERAlarm request was received.
    /// </summary>
    /// <param name="Timestamp">The log timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket client connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnNotifyDERAlarmRequestReceivedDelegate(DateTimeOffset         Timestamp,
                                                                 IEventSender           Sender,
                                                                 IMessageConnection     Connection,
                                                                 NotifyDERAlarmRequest  Request,
                                                                 CancellationToken      CancellationToken);


    /// <summary>
    /// A logging delegate called whenever a NotifyDERAlarm response was received.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the response logging.</param>
    /// <param name="Sender">The sender of the request/response.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="Request">The request, when available.</param>
    /// <param name="Response">The response.</param>
    /// <param name="Runtime">The optional runtime of the request/response pair.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnNotifyDERAlarmResponseReceivedDelegate(DateTimeOffset          Timestamp,
                                                                  IEventSender            Sender,
                                                                  IMessageConnection?     Connection,
                                                                  NotifyDERAlarmRequest?  Request,
                                                                  NotifyDERAlarmResponse  Response,
                                                                  TimeSpan?               Runtime,
                                                                  CancellationToken       CancellationToken);


    /// <summary>
    /// A logging delegate called whenever a NotifyDERAlarm request error was received.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="Request">The request, when available.</param>
    /// <param name="RequestErrorMessage">The request error message.</param>
    /// <param name="Runtime">The runtime of the request/request error pair.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnNotifyDERAlarmRequestErrorReceivedDelegate(DateTimeOffset                Timestamp,
                                                                      IEventSender                  Sender,
                                                                      IMessageConnection            Connection,
                                                                      NotifyDERAlarmRequest?        Request,
                                                                      OCPP_JSONRequestErrorMessage  RequestErrorMessage,
                                                                      TimeSpan?                     Runtime,
                                                                      CancellationToken             CancellationToken);


    /// <summary>
    /// A logging delegate called whenever a NotifyDERAlarm response error was received.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the response error.</param>
    /// <param name="Connection">The connection of the response error.</param>
    /// <param name="Request">The request, when available.</param>
    /// <param name="Response">The response, when available.</param>
    /// <param name="ResponseErrorMessage">The response error message.</param>
    /// <param name="Runtime">The optional runtime of the response/response error message pair.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnNotifyDERAlarmResponseErrorReceivedDelegate(DateTimeOffset                 Timestamp,
                                                                       IEventSender                   Sender,
                                                                       IMessageConnection             Connection,
                                                                       NotifyDERAlarmRequest?         Request,
                                                                       NotifyDERAlarmResponse?        Response,
                                                                       OCPP_JSONResponseErrorMessage  ResponseErrorMessage,
                                                                       TimeSpan?                      Runtime,
                                                                       CancellationToken              CancellationToken);

    #endregion


    /// <summary>
    /// A delegate called whenever a NotifyDERAlarm response is expected
    /// for a received NotifyDERAlarm request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket client connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task<NotifyDERAlarmResponse>

        OnNotifyDERAlarmDelegate(DateTimeOffset         Timestamp,
                                 IEventSender           Sender,
                                 IMessageConnection     Connection,
                                 NotifyDERAlarmRequest  Request,
                                 CancellationToken      CancellationToken);


    public partial class OCPPWebSocketAdapterIN
    {

        // Wired via reflection!

        #region Receive NotifyDERAlarm request

        /// <summary>
        /// An event sent whenever a NotifyDERAlarm request was received.
        /// </summary>
        public event OnNotifyDERAlarmRequestReceivedDelegate?  OnNotifyDERAlarmRequestReceived;

        /// <summary>
        /// An event sent whenever a NotifyDERAlarm request was received for processing.
        /// </summary>
        public event OnNotifyDERAlarmDelegate?                 OnNotifyDERAlarm;


        public async Task<OCPP_Response>

            Receive_NotifyDERAlarm(DateTimeOffset      RequestTimestamp,
                                   IMessageConnection  WebSocketConnection,
                                   SourceRouting       Destination,
                                   NetworkPath         NetworkPath,
                                   EventTracking_Id    EventTrackingId,
                                   Request_Id          RequestId,
                                   JObject             JSONRequest,
                                   CancellationToken   CancellationToken)

        {

            OCPP_Response? ocppResponse = null;

            try
            {

                if (NotifyDERAlarmRequest.TryParse(JSONRequest,
                                                   RequestId,
                                                   Destination,
                                                   NetworkPath,
                                                   out var request,
                                                   out var errorResponse,
                                                   RequestTimestamp,
                                                   parentNetworkingNode.OCPP.DefaultRequestTimeout,
                                                   EventTrackingId,
                                                   parentNetworkingNode.OCPP.CustomNotifyDERAlarmRequestParser)) {

                    NotifyDERAlarmResponse? response = null;

                    #region Verify request signature(s)

                    if (!parentNetworkingNode.OCPP.SignaturePolicy.VerifyRequestMessage(
                        request,
                        request.ToJSON(
                            true,
                            parentNetworkingNode.OCPP.CustomNotifyDERAlarmRequestSerializer,
                            parentNetworkingNode.OCPP.CustomSignatureSerializer,
                            parentNetworkingNode.OCPP.CustomCustomDataSerializer
                        ),
                        out errorResponse,
                        ReceivedJSON: JSONRequest,
                        Connection: ConnectionRightsOf(WebSocketConnection)))
                    {

                        response = NotifyDERAlarmResponse.SignatureError(
                                       request,
                                       errorResponse
                                   );

                    }

                    #endregion

                    #region Send OnNotifyDERAlarmRequestReceived event

                    await LogEvent(
                              OnNotifyDERAlarmRequestReceived,
                              loggingDelegate => loggingDelegate.Invoke(
                                  Now,
                                  parentNetworkingNode,
                                  WebSocketConnection,
                                  request,
                                  CancellationToken
                              )
                          );

                    #endregion


                    response ??= await CallProcessor(
                                           OnNotifyDERAlarm,
                                           filter => filter.Invoke(
                                                         Now,
                                                         parentNetworkingNode,
                                                         WebSocketConnection,
                                                         request,
                                                         CancellationToken
                                                     )
                                       );

                    response ??= NotifyDERAlarmResponse.Failed(request);

                    // A request that is refused is answered with a CALLERROR SecurityError.
                    if (SecurityErrorFor(response.Result, EventTrackingId, NetworkPath, RequestId) is OCPP_Response securityError)
                        return securityError;


                    #region Sign response message

                    parentNetworkingNode.OCPP.SignaturePolicy.SignResponseMessage(
                        response,
                        response.ToJSON(
                            true,
                            parentNetworkingNode.OCPP.CustomNotifyDERAlarmResponseSerializer,
                            parentNetworkingNode.OCPP.CustomSignatureSerializer,
                            parentNetworkingNode.OCPP.CustomCustomDataSerializer
                        ),
                        out var errorResponse2
                    );

                    #endregion

                    ocppResponse = OCPP_Response.JSONResponse(
                                       EventTrackingId,
                                       SourceRouting.To(NetworkPath.Source),
                                       NetworkPath.From(parentNetworkingNode.Id),
                                       RequestId,
                                       response.ToJSON(
                                           false,
                                           parentNetworkingNode.OCPP.CustomNotifyDERAlarmResponseSerializer,
                                           parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                           parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                       ),
                                       async sentMessageResult => await parentNetworkingNode.OCPP.OUT.SendOnNotifyDERAlarmResponseSent(
                                                                            Now,
                                                                            parentNetworkingNode,
                                                                            sentMessageResult.Connection,
                                                                            request,
                                                                            response,
                                                                            response.Runtime,
                                                                            sentMessageResult.Result,
                                                                            CancellationToken
                                                                        ),
                                       CancellationToken
                                   );

                }

                else
                    ocppResponse = OCPP_Response.CouldNotParse(
                                       EventTrackingId,
                                       RequestId,
                                       nameof(Receive_NotifyDERAlarm)[8..],
                                       JSONRequest,
                                       errorResponse
                                   );

            }
            catch (Exception e)
            {

                ocppResponse = OCPP_Response.ExceptionOccurred(
                                   EventTrackingId,
                                   RequestId,
                                   nameof(Receive_NotifyDERAlarm)[8..],
                                   JSONRequest,
                                   e
                               );

            }

            return ocppResponse;

        }

        #endregion

        #region Receive NotifyDERAlarm response

        /// <summary>
        /// An event fired whenever a NotifyDERAlarm response was received.
        /// </summary>
        public event OnNotifyDERAlarmResponseReceivedDelegate? OnNotifyDERAlarmResponseReceived;


        public async Task<NotifyDERAlarmResponse>

            Receive_NotifyDERAlarmResponse(NotifyDERAlarmRequest  Request,
                                           JObject                ResponseJSON,
                                           IMessageConnection     WebSocketConnection,
                                           SourceRouting          Destination,
                                           NetworkPath            NetworkPath,
                                           EventTracking_Id       EventTrackingId,
                                           Request_Id             RequestId,
                                           DateTimeOffset?        ResponseTimestamp   = null,
                                           CancellationToken      CancellationToken   = default)

        {

            NotifyDERAlarmResponse? response = null;

            try
            {

                if (NotifyDERAlarmResponse.TryParse(Request,
                                                    ResponseJSON,
                                                    Destination,
                                                    NetworkPath,
                                                    out response,
                                                    out var errorResponse,
                                                    ResponseTimestamp,
                                                    parentNetworkingNode.OCPP.CustomNotifyDERAlarmResponseParser,
                                                    parentNetworkingNode.OCPP.CustomStatusInfoParser,
                                                    parentNetworkingNode.OCPP.CustomSignatureParser,
                                                    parentNetworkingNode.OCPP.CustomCustomDataParser)) {

                    #region Verify response signature(s)

                    if (!parentNetworkingNode.OCPP.SignaturePolicy.VerifyResponseMessage(
                            response,
                            response.ToJSON(
                                true,
                                parentNetworkingNode.OCPP.CustomNotifyDERAlarmResponseSerializer,
                                parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                parentNetworkingNode.OCPP.CustomCustomDataSerializer
                            ),
                            out errorResponse,
                            ReceivedJSON: ResponseJSON
                        ))
                    {

                        response = NotifyDERAlarmResponse.SignatureError(
                                       Request,
                                       errorResponse
                                   );

                    }

                    #endregion

                }

                else
                {

                    response = NotifyDERAlarmResponse.FormationViolation(
                                   Request,
                                   errorResponse
                               );

                    await TellTheAnswererItCannotBeRead(
                              WebSocketConnection,
                              NetworkPath,
                              RequestId,
                              EventTrackingId,
                              Binary: false,
                              errorResponse,
                              CancellationToken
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


            #region Send OnNotifyDERAlarmResponseReceived event

            await LogEvent(
                      OnNotifyDERAlarmResponseReceived,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          WebSocketConnection,
                          Request,
                          response,
                          response.Runtime,
                          CancellationToken
                      )
                  );

            #endregion

            return response;

        }

        #endregion

        #region Receive NotifyDERAlarm request error

        /// <summary>
        /// An event fired whenever a NotifyDERAlarm request error was received.
        /// </summary>
        public event OnNotifyDERAlarmRequestErrorReceivedDelegate? NotifyDERAlarmRequestErrorReceived;


        public async Task<NotifyDERAlarmResponse>

            Receive_NotifyDERAlarmRequestError(NotifyDERAlarmRequest         Request,
                                               OCPP_JSONRequestErrorMessage  RequestErrorMessage,
                                               IMessageConnection            Connection,
                                               SourceRouting                 Destination,
                                               NetworkPath                   NetworkPath,
                                               EventTracking_Id              EventTrackingId,
                                               Request_Id                    RequestId,
                                               DateTimeOffset?               ResponseTimestamp   = null,
                                               CancellationToken             CancellationToken   = default)
        {

            #region Send NotifyDERAlarmRequestErrorReceived event

            await LogEvent(
                      NotifyDERAlarmRequestErrorReceived,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          Connection,
                          Request,
                          RequestErrorMessage,
                          RequestErrorMessage.ResponseTimestamp - Request.RequestTimestamp,
                          CancellationToken
                      )
                  );

            #endregion


            var response = NotifyDERAlarmResponse.RequestError(
                               Request,
                               RequestErrorMessage.EventTrackingId,
                               RequestErrorMessage.ErrorCode,
                               RequestErrorMessage.ErrorDescription,
                               RequestErrorMessage.ErrorDetails,
                               RequestErrorMessage.ResponseTimestamp,
                               RequestErrorMessage.Destination,
                               RequestErrorMessage.NetworkPath
                           );

            #region Send OnNotifyDERAlarmResponseReceived event

            await LogEvent(
                      OnNotifyDERAlarmResponseReceived,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          Connection,
                          Request,
                          response,
                          response.Runtime,
                          CancellationToken
                      )
                  );

            #endregion

            return response;

        }

        #endregion

        #region Receive NotifyDERAlarm response error

        /// <summary>
        /// An event fired whenever a NotifyDERAlarm response error was received.
        /// </summary>
        public event OnNotifyDERAlarmResponseErrorReceivedDelegate? NotifyDERAlarmResponseErrorReceived;


        public async Task

            Receive_NotifyDERAlarmResponseError(NotifyDERAlarmRequest?         Request,
                                                NotifyDERAlarmResponse?        Response,
                                                OCPP_JSONResponseErrorMessage  ResponseErrorMessage,
                                                IMessageConnection             Connection,
                                                SourceRouting                  Destination,
                                                NetworkPath                    NetworkPath,
                                                EventTracking_Id               EventTrackingId,
                                                Request_Id                     RequestId,
                                                DateTimeOffset?                ResponseTimestamp   = null,
                                                CancellationToken              CancellationToken   = default)

        {

            #region Send NotifyDERAlarmResponseErrorReceived event

            await LogEvent(
                      NotifyDERAlarmResponseErrorReceived,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          Connection,
                          Request,
                          Response,
                          ResponseErrorMessage,
                          Response is not null
                              ? ResponseErrorMessage.ResponseTimestamp - Response.ResponseTimestamp
                              : null,
                          CancellationToken
                      )
                  );

            #endregion


        }

        #endregion

    }

}
