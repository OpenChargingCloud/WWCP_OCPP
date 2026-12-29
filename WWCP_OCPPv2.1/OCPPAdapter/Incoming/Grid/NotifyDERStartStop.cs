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
    /// A logging delegate called whenever a NotifyDERStartStop request was received.
    /// </summary>
    /// <param name="Timestamp">The log timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket client connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnNotifyDERStartStopRequestReceivedDelegate(DateTimeOffset             Timestamp,
                                                                     IEventSender               Sender,
                                                                     IMessageConnection         Connection,
                                                                     NotifyDERStartStopRequest  Request,
                                                                     CancellationToken          CancellationToken);


    /// <summary>
    /// A logging delegate called whenever a NotifyDERStartStop response was received.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the response logging.</param>
    /// <param name="Sender">The sender of the request/response.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="Request">The request, when available.</param>
    /// <param name="Response">The response.</param>
    /// <param name="Runtime">The optional runtime of the request/response pair.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnNotifyDERStartStopResponseReceivedDelegate(DateTimeOffset              Timestamp,
                                                                      IEventSender                Sender,
                                                                      IMessageConnection?         Connection,
                                                                      NotifyDERStartStopRequest?  Request,
                                                                      NotifyDERStartStopResponse  Response,
                                                                      TimeSpan?                   Runtime,
                                                                      CancellationToken           CancellationToken);


    /// <summary>
    /// A logging delegate called whenever a NotifyDERStartStop request error was received.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="Request">The request, when available.</param>
    /// <param name="RequestErrorMessage">The request error message.</param>
    /// <param name="Runtime">The runtime of the request/request error pair.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnNotifyDERStartStopRequestErrorReceivedDelegate(DateTimeOffset                Timestamp,
                                                                          IEventSender                  Sender,
                                                                          IMessageConnection            Connection,
                                                                          NotifyDERStartStopRequest?    Request,
                                                                          OCPP_JSONRequestErrorMessage  RequestErrorMessage,
                                                                          TimeSpan?                     Runtime,
                                                                          CancellationToken             CancellationToken);


    /// <summary>
    /// A logging delegate called whenever a NotifyDERStartStop response error was received.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the response error.</param>
    /// <param name="Connection">The connection of the response error.</param>
    /// <param name="Request">The request, when available.</param>
    /// <param name="Response">The response, when available.</param>
    /// <param name="ResponseErrorMessage">The response error message.</param>
    /// <param name="Runtime">The optional runtime of the response/response error message pair.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnNotifyDERStartStopResponseErrorReceivedDelegate(DateTimeOffset                 Timestamp,
                                                                           IEventSender                   Sender,
                                                                           IMessageConnection             Connection,
                                                                           NotifyDERStartStopRequest?     Request,
                                                                           NotifyDERStartStopResponse?    Response,
                                                                           OCPP_JSONResponseErrorMessage  ResponseErrorMessage,
                                                                           TimeSpan?                      Runtime,
                                                                           CancellationToken              CancellationToken);

    #endregion


    /// <summary>
    /// A delegate called whenever a NotifyDERStartStop response is expected
    /// for a received NotifyDERStartStop request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket client connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task<NotifyDERStartStopResponse>

        OnNotifyDERStartStopDelegate(DateTimeOffset             Timestamp,
                                     IEventSender               Sender,
                                     IMessageConnection         Connection,
                                     NotifyDERStartStopRequest  Request,
                                     CancellationToken          CancellationToken);


    public partial class OCPPWebSocketAdapterIN
    {

        // Wired via reflection!

        #region Receive NotifyDERStartStop request

        /// <summary>
        /// An event sent whenever a NotifyDERStartStop request was received.
        /// </summary>
        public event OnNotifyDERStartStopRequestReceivedDelegate?  OnNotifyDERStartStopRequestReceived;

        /// <summary>
        /// An event sent whenever a NotifyDERStartStop request was received for processing.
        /// </summary>
        public event OnNotifyDERStartStopDelegate?                 OnNotifyDERStartStop;


        public async Task<OCPP_Response>

            Receive_NotifyDERStartStop(DateTimeOffset      RequestTimestamp,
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

                if (NotifyDERStartStopRequest.TryParse(JSONRequest,
                                                       RequestId,
                                                       Destination,
                                                       NetworkPath,
                                                       out var request,
                                                       out var errorResponse,
                                                       RequestTimestamp,
                                                       parentNetworkingNode.OCPP.DefaultRequestTimeout,
                                                       EventTrackingId,
                                                       parentNetworkingNode.OCPP.CustomNotifyDERStartStopRequestParser)) {

                    NotifyDERStartStopResponse? response = null;

                    #region Verify request signature(s)

                    if (!parentNetworkingNode.OCPP.SignaturePolicy.VerifyRequestMessage(
                        request,
                        request.ToJSON(
                            true,
                            parentNetworkingNode.OCPP.CustomNotifyDERStartStopRequestSerializer,
                            parentNetworkingNode.OCPP.CustomSignatureSerializer,
                            parentNetworkingNode.OCPP.CustomCustomDataSerializer
                        ),
                        out errorResponse,
                        ReceivedJSON: JSONRequest,
                        Connection: ConnectionRightsOf(WebSocketConnection)))
                    {

                        response = NotifyDERStartStopResponse.SignatureError(
                                       request,
                                       errorResponse
                                   );

                    }

                    #endregion

                    #region Send OnNotifyDERStartStopRequestReceived event

                    await LogEvent(
                              OnNotifyDERStartStopRequestReceived,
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
                                           OnNotifyDERStartStop,
                                           filter => filter.Invoke(
                                                         Now,
                                                         parentNetworkingNode,
                                                         WebSocketConnection,
                                                         request,
                                                         CancellationToken
                                                     )
                                       );

                    response ??= NotifyDERStartStopResponse.Failed(request);

                    // A request that is refused is answered with a CALLERROR SecurityError.
                    if (SecurityErrorFor(response.Result, EventTrackingId, NetworkPath, RequestId) is OCPP_Response securityError)
                        return securityError;


                    #region Sign response message

                    parentNetworkingNode.OCPP.SignaturePolicy.SignResponseMessage(
                        response,
                        response.ToJSON(
                            true,
                            parentNetworkingNode.OCPP.CustomNotifyDERStartStopResponseSerializer,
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
                                           parentNetworkingNode.OCPP.CustomNotifyDERStartStopResponseSerializer,
                                           parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                           parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                       ),
                                       async sentMessageResult => await parentNetworkingNode.OCPP.OUT.SendOnNotifyDERStartStopResponseSent(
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
                                       nameof(Receive_NotifyDERStartStop)[8..],
                                       JSONRequest,
                                       errorResponse
                                   );

            }
            catch (Exception e)
            {

                ocppResponse = OCPP_Response.ExceptionOccurred(
                                   EventTrackingId,
                                   RequestId,
                                   nameof(Receive_NotifyDERStartStop)[8..],
                                   JSONRequest,
                                   e
                               );

            }

            return ocppResponse;

        }

        #endregion

        #region Receive NotifyDERStartStop response

        /// <summary>
        /// An event fired whenever a NotifyDERStartStop response was received.
        /// </summary>
        public event OnNotifyDERStartStopResponseReceivedDelegate? OnNotifyDERStartStopResponseReceived;


        public async Task<NotifyDERStartStopResponse>

            Receive_NotifyDERStartStopResponse(NotifyDERStartStopRequest  Request,
                                               JObject                    ResponseJSON,
                                               IMessageConnection         WebSocketConnection,
                                               SourceRouting              Destination,
                                               NetworkPath                NetworkPath,
                                               EventTracking_Id           EventTrackingId,
                                               Request_Id                 RequestId,
                                               DateTimeOffset?            ResponseTimestamp   = null,
                                               CancellationToken          CancellationToken   = default)

        {

            NotifyDERStartStopResponse? response = null;

            try
            {

                if (NotifyDERStartStopResponse.TryParse(Request,
                                                        ResponseJSON,
                                                        Destination,
                                                        NetworkPath,
                                                        out response,
                                                        out var errorResponse,
                                                        ResponseTimestamp,
                                                        parentNetworkingNode.OCPP.CustomNotifyDERStartStopResponseParser,
                                                        parentNetworkingNode.OCPP.CustomStatusInfoParser,
                                                        parentNetworkingNode.OCPP.CustomSignatureParser,
                                                        parentNetworkingNode.OCPP.CustomCustomDataParser)) {

                    #region Verify response signature(s)

                    if (!parentNetworkingNode.OCPP.SignaturePolicy.VerifyResponseMessage(
                            response,
                            response.ToJSON(
                                true,
                                parentNetworkingNode.OCPP.CustomNotifyDERStartStopResponseSerializer,
                                parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                parentNetworkingNode.OCPP.CustomCustomDataSerializer
                            ),
                            out errorResponse,
                            ReceivedJSON: ResponseJSON
                        ))
                    {

                        response = NotifyDERStartStopResponse.SignatureError(
                                       Request,
                                       errorResponse
                                   );

                    }

                    #endregion

                }

                else
                {

                    response = NotifyDERStartStopResponse.FormationViolation(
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

                response = NotifyDERStartStopResponse.ExceptionOccurred(
                               Request,
                               e
                           );

            }


            #region Send OnNotifyDERStartStopResponseReceived event

            await LogEvent(
                      OnNotifyDERStartStopResponseReceived,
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

        #region Receive NotifyDERStartStop request error

        /// <summary>
        /// An event fired whenever a NotifyDERStartStop request error was received.
        /// </summary>
        public event OnNotifyDERStartStopRequestErrorReceivedDelegate? NotifyDERStartStopRequestErrorReceived;


        public async Task<NotifyDERStartStopResponse>

            Receive_NotifyDERStartStopRequestError(NotifyDERStartStopRequest     Request,
                                                   OCPP_JSONRequestErrorMessage  RequestErrorMessage,
                                                   IMessageConnection            Connection,
                                                   SourceRouting                 Destination,
                                                   NetworkPath                   NetworkPath,
                                                   EventTracking_Id              EventTrackingId,
                                                   Request_Id                    RequestId,
                                                   DateTimeOffset?               ResponseTimestamp   = null,
                                                   CancellationToken             CancellationToken   = default)
        {

            #region Send NotifyDERStartStopRequestErrorReceived event

            await LogEvent(
                      NotifyDERStartStopRequestErrorReceived,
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


            var response = NotifyDERStartStopResponse.RequestError(
                               Request,
                               RequestErrorMessage.EventTrackingId,
                               RequestErrorMessage.ErrorCode,
                               RequestErrorMessage.ErrorDescription,
                               RequestErrorMessage.ErrorDetails,
                               RequestErrorMessage.ResponseTimestamp,
                               RequestErrorMessage.Destination,
                               RequestErrorMessage.NetworkPath
                           );

            #region Send OnNotifyDERStartStopResponseReceived event

            await LogEvent(
                      OnNotifyDERStartStopResponseReceived,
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

        #region Receive NotifyDERStartStop response error

        /// <summary>
        /// An event fired whenever a NotifyDERStartStop response error was received.
        /// </summary>
        public event OnNotifyDERStartStopResponseErrorReceivedDelegate? NotifyDERStartStopResponseErrorReceived;


        public async Task

            Receive_NotifyDERStartStopResponseError(NotifyDERStartStopRequest?     Request,
                                                    NotifyDERStartStopResponse?    Response,
                                                    OCPP_JSONResponseErrorMessage  ResponseErrorMessage,
                                                    IMessageConnection             Connection,
                                                    SourceRouting                  Destination,
                                                    NetworkPath                    NetworkPath,
                                                    EventTracking_Id               EventTrackingId,
                                                    Request_Id                     RequestId,
                                                    DateTimeOffset?                ResponseTimestamp   = null,
                                                    CancellationToken              CancellationToken   = default)

        {

            #region Send NotifyDERStartStopResponseErrorReceived event

            await LogEvent(
                      NotifyDERStartStopResponseErrorReceived,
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
