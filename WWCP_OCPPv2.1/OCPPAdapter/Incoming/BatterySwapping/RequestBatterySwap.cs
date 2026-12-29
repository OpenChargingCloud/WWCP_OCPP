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
    /// A logging delegate called whenever a RequestBatterySwap request was received.
    /// </summary>
    /// <param name="Timestamp">The log timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket client connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnRequestBatterySwapRequestReceivedDelegate(DateTimeOffset             Timestamp,
                                                                     IEventSender               Sender,
                                                                     IMessageConnection         Connection,
                                                                     RequestBatterySwapRequest  Request,
                                                                     CancellationToken          CancellationToken);


    /// <summary>
    /// A logging delegate called whenever a RequestBatterySwap response was received.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the response logging.</param>
    /// <param name="Sender">The sender of the request/response.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="Request">The request, when available.</param>
    /// <param name="Response">The response.</param>
    /// <param name="Runtime">The optional runtime of the request/response pair.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnRequestBatterySwapResponseReceivedDelegate(DateTimeOffset              Timestamp,
                                                                      IEventSender                Sender,
                                                                      IMessageConnection?         Connection,
                                                                      RequestBatterySwapRequest?  Request,
                                                                      RequestBatterySwapResponse  Response,
                                                                      TimeSpan?                   Runtime,
                                                                      CancellationToken           CancellationToken);


    /// <summary>
    /// A logging delegate called whenever a RequestBatterySwap request error was received.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="Request">The request, when available.</param>
    /// <param name="RequestErrorMessage">The request error message.</param>
    /// <param name="Runtime">The runtime of the request/request error pair.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnRequestBatterySwapRequestErrorReceivedDelegate(DateTimeOffset                Timestamp,
                                                                          IEventSender                  Sender,
                                                                          IMessageConnection            Connection,
                                                                          RequestBatterySwapRequest?    Request,
                                                                          OCPP_JSONRequestErrorMessage  RequestErrorMessage,
                                                                          TimeSpan?                     Runtime,
                                                                          CancellationToken             CancellationToken);


    /// <summary>
    /// A logging delegate called whenever a RequestBatterySwap response error was received.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the response error.</param>
    /// <param name="Connection">The connection of the response error.</param>
    /// <param name="Request">The request, when available.</param>
    /// <param name="Response">The response, when available.</param>
    /// <param name="ResponseErrorMessage">The response error message.</param>
    /// <param name="Runtime">The optional runtime of the response/response error message pair.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnRequestBatterySwapResponseErrorReceivedDelegate(DateTimeOffset                 Timestamp,
                                                                           IEventSender                   Sender,
                                                                           IMessageConnection             Connection,
                                                                           RequestBatterySwapRequest?     Request,
                                                                           RequestBatterySwapResponse?    Response,
                                                                           OCPP_JSONResponseErrorMessage  ResponseErrorMessage,
                                                                           TimeSpan?                      Runtime,
                                                                           CancellationToken              CancellationToken);

    #endregion


    /// <summary>
    /// A delegate called whenever a RequestBatterySwap response is expected
    /// for a received RequestBatterySwap request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket client connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task<RequestBatterySwapResponse>

        OnRequestBatterySwapDelegate(DateTimeOffset             Timestamp,
                                     IEventSender               Sender,
                                     IMessageConnection         Connection,
                                     RequestBatterySwapRequest  Request,
                                     CancellationToken          CancellationToken);


    public partial class OCPPWebSocketAdapterIN
    {

        // Wired via reflection!

        #region Receive RequestBatterySwap request

        /// <summary>
        /// An event sent whenever a RequestBatterySwap request was received.
        /// </summary>
        public event OnRequestBatterySwapRequestReceivedDelegate?  OnRequestBatterySwapRequestReceived;

        /// <summary>
        /// An event sent whenever a RequestBatterySwap request was received for processing.
        /// </summary>
        public event OnRequestBatterySwapDelegate?                 OnRequestBatterySwap;


        public async Task<OCPP_Response>

            Receive_RequestBatterySwap(DateTimeOffset      RequestTimestamp,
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

                if (RequestBatterySwapRequest.TryParse(JSONRequest,
                                                       RequestId,
                                                       Destination,
                                                       NetworkPath,
                                                       out var request,
                                                       out var errorResponse,
                                                       RequestTimestamp,
                                                       parentNetworkingNode.OCPP.DefaultRequestTimeout,
                                                       EventTrackingId,
                                                       parentNetworkingNode.OCPP.CustomRequestBatterySwapRequestParser)) {

                    RequestBatterySwapResponse? response = null;

                    #region Verify request signature(s)

                    if (!parentNetworkingNode.OCPP.SignaturePolicy.VerifyRequestMessage(
                        request,
                        request.ToJSON(
                            true,
                            parentNetworkingNode.OCPP.CustomRequestBatterySwapRequestSerializer,
                            parentNetworkingNode.OCPP.CustomIdTokenSerializer,
                            parentNetworkingNode.OCPP.CustomAdditionalInfoSerializer,
                            parentNetworkingNode.OCPP.CustomBatteryDataSerializer,
                            parentNetworkingNode.OCPP.CustomSignatureSerializer,
                            parentNetworkingNode.OCPP.CustomCustomDataSerializer
                        ),
                        out errorResponse,
                        ReceivedJSON: JSONRequest,
                        Connection: ConnectionRightsOf(WebSocketConnection)))
                    {

                        response = RequestBatterySwapResponse.SignatureError(
                                       request,
                                       errorResponse
                                   );

                    }

                    #endregion

                    #region Send OnRequestBatterySwapRequestReceived event

                    await LogEvent(
                              OnRequestBatterySwapRequestReceived,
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
                                           OnRequestBatterySwap,
                                           filter => filter.Invoke(
                                                         Now,
                                                         parentNetworkingNode,
                                                         WebSocketConnection,
                                                         request,
                                                         CancellationToken
                                                     )
                                       );

                    response ??= RequestBatterySwapResponse.Failed(request);

                    // A request that is refused is answered with a CALLERROR SecurityError.
                    if (SecurityErrorFor(response.Result, EventTrackingId, NetworkPath, RequestId) is OCPP_Response securityError)
                        return securityError;

                    // So is one for a station that swaps no batteries: with a NotSupported.
                    if (NotSupportedErrorFor(response.Result, EventTrackingId, NetworkPath, RequestId) is OCPP_Response notSupported)
                        return notSupported;


                    #region Sign response message

                    parentNetworkingNode.OCPP.SignaturePolicy.SignResponseMessage(
                        response,
                        response.ToJSON(
                            true,
                            parentNetworkingNode.OCPP.CustomRequestBatterySwapResponseSerializer,
                            parentNetworkingNode.OCPP.CustomStatusInfoSerializer,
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
                                           parentNetworkingNode.OCPP.CustomRequestBatterySwapResponseSerializer,
                                           parentNetworkingNode.OCPP.CustomStatusInfoSerializer,
                                           parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                           parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                       ),
                                       async sentMessageResult => await parentNetworkingNode.OCPP.OUT.SendOnRequestBatterySwapResponseSent(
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
                                       nameof(Receive_RequestBatterySwap)[8..],
                                       JSONRequest,
                                       errorResponse
                                   );

            }
            catch (Exception e)
            {

                ocppResponse = OCPP_Response.ExceptionOccurred(
                                   EventTrackingId,
                                   RequestId,
                                   nameof(Receive_RequestBatterySwap)[8..],
                                   JSONRequest,
                                   e
                               );

            }

            return ocppResponse;

        }

        #endregion

        #region Receive RequestBatterySwap response

        /// <summary>
        /// An event fired whenever a RequestBatterySwap response was received.
        /// </summary>
        public event OnRequestBatterySwapResponseReceivedDelegate? OnRequestBatterySwapResponseReceived;


        public async Task<RequestBatterySwapResponse>

            Receive_RequestBatterySwapResponse(RequestBatterySwapRequest  Request,
                                               JObject                    ResponseJSON,
                                               IMessageConnection         WebSocketConnection,
                                               SourceRouting              Destination,
                                               NetworkPath                NetworkPath,
                                               EventTracking_Id           EventTrackingId,
                                               Request_Id                 RequestId,
                                               DateTimeOffset?            ResponseTimestamp   = null,
                                               CancellationToken          CancellationToken   = default)

        {

            RequestBatterySwapResponse? response = null;

            try
            {

                if (RequestBatterySwapResponse.TryParse(Request,
                                                        ResponseJSON,
                                                        Destination,
                                                        NetworkPath,
                                                        out response,
                                                        out var errorResponse,
                                                        ResponseTimestamp,
                                                        parentNetworkingNode.OCPP.CustomRequestBatterySwapResponseParser,
                                                        parentNetworkingNode.OCPP.CustomStatusInfoParser,
                                                        parentNetworkingNode.OCPP.CustomSignatureParser,
                                                        parentNetworkingNode.OCPP.CustomCustomDataParser)) {

                    #region Verify response signature(s)

                    if (!parentNetworkingNode.OCPP.SignaturePolicy.VerifyResponseMessage(
                            response,
                            response.ToJSON(
                                true,
                                parentNetworkingNode.OCPP.CustomRequestBatterySwapResponseSerializer,
                                parentNetworkingNode.OCPP.CustomStatusInfoSerializer,
                                parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                parentNetworkingNode.OCPP.CustomCustomDataSerializer
                            ),
                            out errorResponse,
                            ReceivedJSON: ResponseJSON
                        ))
                    {

                        response = RequestBatterySwapResponse.SignatureError(
                                       Request,
                                       errorResponse
                                   );

                    }

                    #endregion

                }

                else
                {

                    response = RequestBatterySwapResponse.FormationViolation(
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

                response = RequestBatterySwapResponse.ExceptionOccurred(
                               Request,
                               e
                           );

            }


            #region Send OnRequestBatterySwapResponseReceived event

            await LogEvent(
                      OnRequestBatterySwapResponseReceived,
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

        #region Receive RequestBatterySwap request error

        /// <summary>
        /// An event fired whenever a RequestBatterySwap request error was received.
        /// </summary>
        public event OnRequestBatterySwapRequestErrorReceivedDelegate? RequestBatterySwapRequestErrorReceived;


        public async Task<RequestBatterySwapResponse>

            Receive_RequestBatterySwapRequestError(RequestBatterySwapRequest     Request,
                                                   OCPP_JSONRequestErrorMessage  RequestErrorMessage,
                                                   IMessageConnection            Connection,
                                                   SourceRouting                 Destination,
                                                   NetworkPath                   NetworkPath,
                                                   EventTracking_Id              EventTrackingId,
                                                   Request_Id                    RequestId,
                                                   DateTimeOffset?               ResponseTimestamp   = null,
                                                   CancellationToken             CancellationToken   = default)
        {

            #region Send RequestBatterySwapRequestErrorReceived event

            await LogEvent(
                      RequestBatterySwapRequestErrorReceived,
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


            var response = RequestBatterySwapResponse.RequestError(
                               Request,
                               RequestErrorMessage.EventTrackingId,
                               RequestErrorMessage.ErrorCode,
                               RequestErrorMessage.ErrorDescription,
                               RequestErrorMessage.ErrorDetails,
                               RequestErrorMessage.ResponseTimestamp,
                               RequestErrorMessage.Destination,
                               RequestErrorMessage.NetworkPath
                           );

            #region Send OnRequestBatterySwapResponseReceived event

            await LogEvent(
                      OnRequestBatterySwapResponseReceived,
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

        #region Receive RequestBatterySwap response error

        /// <summary>
        /// An event fired whenever a RequestBatterySwap response error was received.
        /// </summary>
        public event OnRequestBatterySwapResponseErrorReceivedDelegate? RequestBatterySwapResponseErrorReceived;


        public async Task

            Receive_RequestBatterySwapResponseError(RequestBatterySwapRequest?     Request,
                                                    RequestBatterySwapResponse?    Response,
                                                    OCPP_JSONResponseErrorMessage  ResponseErrorMessage,
                                                    IMessageConnection             Connection,
                                                    SourceRouting                  Destination,
                                                    NetworkPath                    NetworkPath,
                                                    EventTracking_Id               EventTrackingId,
                                                    Request_Id                     RequestId,
                                                    DateTimeOffset?                ResponseTimestamp   = null,
                                                    CancellationToken              CancellationToken   = default)

        {

            #region Send RequestBatterySwapResponseErrorReceived event

            await LogEvent(
                      RequestBatterySwapResponseErrorReceived,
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
