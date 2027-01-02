/*
 * Copyright (c) 2014-2027 GraphDefined GmbH <achim.friedland@graphdefined.com>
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

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPP.WebSockets;
using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.NetworkingNode
{

    #region Logging Delegates

    /// <summary>
    /// A logging delegate called whenever a ResolveDNS request was received.
    /// </summary>
    /// <param name="Timestamp">The log timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket client connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnResolveDNSRequestReceivedDelegate(DateTimeOffset         Timestamp,
                                                        IEventSender           Sender,
                                                        IMessageConnection     Connection,
                                                        ResolveDNSRequest           Request,
                                                        CancellationToken      CancellationToken);


    /// <summary>
    /// A logging delegate called whenever a ResolveDNS response was received.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the response logging.</param>
    /// <param name="Sender">The sender of the request/response.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="Request">The request, when available.</param>
    /// <param name="Response">The response.</param>
    /// <param name="Runtime">The optional runtime of the request/response pair.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnResolveDNSResponseReceivedDelegate(DateTimeOffset          Timestamp,
                                                         IEventSender            Sender,
                                                         IMessageConnection?     Connection,
                                                         ResolveDNSRequest?           Request,
                                                         ResolveDNSResponse           Response,
                                                         TimeSpan?               Runtime,
                                                         CancellationToken       CancellationToken);


    /// <summary>
    /// A logging delegate called whenever a ResolveDNS request error was received.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="Request">The request, when available.</param>
    /// <param name="RequestErrorMessage">The request error message.</param>
    /// <param name="Runtime">The runtime of the request/request error pair.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnResolveDNSRequestErrorReceivedDelegate(DateTimeOffset                 Timestamp,
                                                             IEventSender                   Sender,
                                                             IMessageConnection             Connection,
                                                             ResolveDNSRequest?                  Request,
                                                             OCPP_JSONRequestErrorMessage   RequestErrorMessage,
                                                             TimeSpan?                      Runtime,
                                                             CancellationToken              CancellationToken);


    /// <summary>
    /// A logging delegate called whenever a ResolveDNS response error was received.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the response error.</param>
    /// <param name="Connection">The connection of the response error.</param>
    /// <param name="Request">The request, when available.</param>
    /// <param name="Response">The response, when available.</param>
    /// <param name="ResponseErrorMessage">The response error message.</param>
    /// <param name="Runtime">The optional runtime of the response/response error message pair.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnResolveDNSResponseErrorReceivedDelegate(DateTimeOffset                  Timestamp,
                                                              IEventSender                    Sender,
                                                              IMessageConnection              Connection,
                                                              ResolveDNSRequest?                   Request,
                                                              ResolveDNSResponse?                  Response,
                                                              OCPP_JSONResponseErrorMessage   ResponseErrorMessage,
                                                              TimeSpan?                       Runtime,
                                                              CancellationToken               CancellationToken);

    #endregion


    /// <summary>
    /// A delegate called whenever an ResolveDNS response is expected
    /// for a received ResolveDNS request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket client connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task<ResolveDNSResponse>

        OnResolveDNSDelegate(DateTimeOffset         Timestamp,
                        IEventSender           Sender,
                        IMessageConnection     Connection,
                        ResolveDNSRequest           Request,
                        CancellationToken      CancellationToken);


    public partial class OCPPWebSocketAdapterIN
    {

        // Wired via reflection!

        #region Receive ResolveDNS request

        /// <summary>
        /// An event sent whenever a ResolveDNS request was received.
        /// </summary>
        public event OnResolveDNSRequestReceivedDelegate?  OnResolveDNSRequestReceived;

        /// <summary>
        /// An event sent whenever a ResolveDNS request was received for processing.
        /// </summary>
        public event OnResolveDNSDelegate?                 OnResolveDNS;


        public async Task<OCPP_Response>

            Receive_ResolveDNS(DateTimeOffset        RequestTimestamp,
                          IMessageConnection    WebSocketConnection,
                          SourceRouting         Destination,
                          NetworkPath           NetworkPath,
                          EventTracking_Id      EventTrackingId,
                          Request_Id            RequestId,
                          JObject               JSONRequest,
                          CancellationToken     CancellationToken)

        {

            OCPP_Response? ocppResponse = null;

            try
            {

                if (ResolveDNSRequest.TryParse(JSONRequest,
                                          RequestId,
                                          Destination,
                                          NetworkPath,
                                          out var request,
                                          out var errorResponse,
                                          RequestTimestamp,
                                          parentNetworkingNode.OCPP.DefaultRequestTimeout,
                                          EventTrackingId,
                                          parentNetworkingNode.OCPP.CustomResolveDNSRequestParser)) {

                    ResolveDNSResponse? response = null;

                    #region Verify request signature(s)

                    if (!parentNetworkingNode.OCPP.SignaturePolicy.VerifyRequestMessage(
                        request,
                        request.ToJSON(
                            true,
                            parentNetworkingNode.OCPP.CustomResolveDNSRequestSerializer,
                            parentNetworkingNode.OCPP.CustomSignatureSerializer,
                            parentNetworkingNode.OCPP.CustomCustomDataSerializer
                        ),
                        out errorResponse,
                        ReceivedJSON: JSONRequest,
                        Connection: ConnectionRightsOf(WebSocketConnection)))
                    {

                        response = ResolveDNSResponse.SignatureError(
                                       request,
                                       errorResponse
                                   );

                    }

                    #endregion

                    #region Send OnResolveDNSRequestReceived event

                    await LogEvent(
                              OnResolveDNSRequestReceived,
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
                                           OnResolveDNS,
                                           filter => filter.Invoke(
                                                         Now,
                                                         parentNetworkingNode,
                                                         WebSocketConnection,
                                                         request,
                                                         CancellationToken
                                                     )
                                       );

                    response ??= ResolveDNSResponse.RequestError(
                                     request,
                                     EventTrackingId,
                                     ResultCode.NotImplemented,
                                     "No name server answers ResolveDNS here!"
                                 );

                    // White paper "DNS over OCPP", section 3.3: whatever went wrong with a query is
                    // said in its answer; a request that is not answered at all - not implemented,
                    // refused, or not understood - is a CALLERROR, and has no response.
                    if (ResolveDNSRequestErrorFor(response.Result, EventTrackingId, NetworkPath, RequestId) is OCPP_Response requestError)
                        return requestError;


                    #region Sign response message

                    parentNetworkingNode.OCPP.SignaturePolicy.SignResponseMessage(
                        response,
                        response.ToJSON(
                            true,
                            parentNetworkingNode.OCPP.CustomResolveDNSResponseSerializer,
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
                                           parentNetworkingNode.OCPP.CustomResolveDNSResponseSerializer,
                                           parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                           parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                       ),
                                       async sentMessageResult => await parentNetworkingNode.OCPP.OUT.SendOnResolveDNSResponseSent(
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
                                       nameof(Receive_ResolveDNS)[8..],
                                       JSONRequest,
                                       errorResponse
                                   );

            }
            catch (Exception e)
            {

                ocppResponse = OCPP_Response.ExceptionOccurred(
                                   EventTrackingId,
                                   RequestId,
                                   nameof(Receive_ResolveDNS)[8..],
                                   JSONRequest,
                                   e
                               );

            }

            return ocppResponse;

        }

        #endregion

        #region (private) ResolveDNSRequestErrorFor(Result, EventTrackingId, NetworkPath, RequestId)

        /// <summary>
        /// The CALLERROR for a ResolveDNS that is not answered: NotImplemented where no name server
        /// answers it, SecurityError where it is refused, FormatViolation where it cannot be
        /// read, InternalError for anything else (white paper "DNS over OCPP", section 3.3). Null
        /// for a request that is answered.
        /// </summary>
        /// <param name="Result">The result of the response the request would be answered with.</param>
        /// <param name="EventTrackingId">The event tracking identification of the request.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestId">The identification of the request.</param>
        private OCPP_Response? ResolveDNSRequestErrorFor(Result            Result,
                                                         EventTracking_Id  EventTrackingId,
                                                         NetworkPath       NetworkPath,
                                                         Request_Id        RequestId)
        {

            if (Result.ResultCode == ResultCode.OK)
                return null;

            var errorCode = Result.ResultCode == ResultCode.NotImplemented     ||
                            Result.ResultCode == ResultCode.SecurityError      ||
                            Result.ResultCode == ResultCode.FormatViolation
                                ? Result.ResultCode
                                // As a node that still uses the OCPP 1.6 name says it.
                                : Result.ResultCode == ResultCode.FormationViolation
                                      ? ResultCode.FormatViolation
                                      : ResultCode.InternalError;

            return OCPP_Response.JSONRequestError(
                       EventTrackingId,
                       SourceRouting.To(NetworkPath.Source),
                       NetworkPath.From(parentNetworkingNode.Id),
                       RequestId,
                       null,
                       errorCode,
                       Result.Description,
                       new JObject()
                   );

        }

        #endregion

        #region Receive ResolveDNS response

        /// <summary>
        /// An event fired whenever a ResolveDNS response was received.
        /// </summary>
        public event OnResolveDNSResponseReceivedDelegate? OnResolveDNSResponseReceived;


        public async Task<ResolveDNSResponse>

            Receive_ResolveDNSResponse(ResolveDNSRequest          Request,
                                  JObject               ResponseJSON,
                                  IMessageConnection    WebSocketConnection,
                                  SourceRouting         Destination,
                                  NetworkPath           NetworkPath,
                                  EventTracking_Id      EventTrackingId,
                                  Request_Id            RequestId,
                                  DateTimeOffset?       ResponseTimestamp   = null,
                                  CancellationToken     CancellationToken   = default)

        {

            ResolveDNSResponse? response = null;

            try
            {

                if (ResolveDNSResponse.TryParse(Request,
                                           ResponseJSON,
                                           Destination,
                                           NetworkPath,
                                           out response,
                                           out var errorResponse,
                                           ResponseTimestamp,
                                           parentNetworkingNode.OCPP.CustomResolveDNSResponseParser)) {

                    #region Verify response signature(s)

                    if (!parentNetworkingNode.OCPP.SignaturePolicy.VerifyResponseMessage(
                            response,
                            response.ToJSON(
                                true,
                                parentNetworkingNode.OCPP.CustomResolveDNSResponseSerializer,
                                parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                parentNetworkingNode.OCPP.CustomCustomDataSerializer
                            ),
                            out errorResponse,
                            ReceivedJSON: ResponseJSON
                        ))
                    {

                        response = ResolveDNSResponse.SignatureError(
                                       Request,
                                       errorResponse
                                   );

                    }

                    #endregion

                }

                else
                {

                    response = ResolveDNSResponse.FormationViolation(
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

                response = ResolveDNSResponse.ExceptionOccurred(
                               Request,
                               e
                           );

            }


            #region Send OnResolveDNSResponseReceived event

            await LogEvent(
                      OnResolveDNSResponseReceived,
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

        #region Receive ResolveDNS request error

        /// <summary>
        /// An event fired whenever a ResolveDNS request error was received.
        /// </summary>
        public event OnResolveDNSRequestErrorReceivedDelegate? ResolveDNSRequestErrorReceived;


        public async Task<ResolveDNSResponse>

            Receive_ResolveDNSRequestError(ResolveDNSRequest                  Request,
                                      OCPP_JSONRequestErrorMessage  RequestErrorMessage,
                                      IMessageConnection            Connection,
                                      SourceRouting                 Destination,
                                      NetworkPath                   NetworkPath,
                                      EventTracking_Id              EventTrackingId,
                                      Request_Id                    RequestId,
                                      DateTimeOffset?               ResponseTimestamp   = null,
                                      CancellationToken             CancellationToken   = default)
        {

            //parentNetworkingNode.OCPP.SignaturePolicy.VerifyResponseMessage(
            //    response,
            //    response.ToJSON(
            //        parentNetworkingNode.OCPP.CustomResolveDNSResponseSerializer,
            //        parentNetworkingNode.OCPP.CustomIdTokenInfoSerializer,
            //        parentNetworkingNode.OCPP.CustomIdTokenSerializer,
            //        parentNetworkingNode.OCPP.CustomAdditionalInfoSerializer,
            //        parentNetworkingNode.OCPP.CustomMessageContentSerializer,
            //        parentNetworkingNode.OCPP.CustomTransactionLimitsSerializer,
            //        parentNetworkingNode.OCPP.CustomSignatureSerializer,
            //        parentNetworkingNode.OCPP.CustomCustomDataSerializer
            //    ),
            //    out errorResponse
            //);

            #region Send ResolveDNSRequestErrorReceived event

            await LogEvent(
                      ResolveDNSRequestErrorReceived,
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


            var response = ResolveDNSResponse.RequestError(
                               Request,
                               RequestErrorMessage.EventTrackingId,
                               RequestErrorMessage.ErrorCode,
                               RequestErrorMessage.ErrorDescription,
                               RequestErrorMessage.ErrorDetails,
                               RequestErrorMessage.ResponseTimestamp,
                               RequestErrorMessage.Destination,
                               RequestErrorMessage.NetworkPath
                           );

            #region Send OnResolveDNSResponseReceived event

            await LogEvent(
                      OnResolveDNSResponseReceived,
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

        #region Receive ResolveDNS response error

        /// <summary>
        /// An event fired whenever a ResolveDNS response error was received.
        /// </summary>
        public event OnResolveDNSResponseErrorReceivedDelegate? ResolveDNSResponseErrorReceived;


        public async Task

            Receive_ResolveDNSResponseError(ResolveDNSRequest?                  Request,
                                       ResolveDNSResponse?                 Response,
                                       OCPP_JSONResponseErrorMessage  ResponseErrorMessage,
                                       IMessageConnection             Connection,
                                       SourceRouting                  Destination,
                                       NetworkPath                    NetworkPath,
                                       EventTracking_Id               EventTrackingId,
                                       Request_Id                     RequestId,
                                       DateTimeOffset?                ResponseTimestamp   = null,
                                       CancellationToken              CancellationToken   = default)

        {

            //parentNetworkingNode.OCPP.SignaturePolicy.VerifyResponseMessage(
            //    response,
            //    response.ToJSON(
            //        parentNetworkingNode.OCPP.CustomResolveDNSResponseSerializer,
            //        parentNetworkingNode.OCPP.CustomIdTokenInfoSerializer,
            //        parentNetworkingNode.OCPP.CustomIdTokenSerializer,
            //        parentNetworkingNode.OCPP.CustomAdditionalInfoSerializer,
            //        parentNetworkingNode.OCPP.CustomMessageContentSerializer,
            //        parentNetworkingNode.OCPP.CustomTransactionLimitsSerializer,
            //        parentNetworkingNode.OCPP.CustomSignatureSerializer,
            //        parentNetworkingNode.OCPP.CustomCustomDataSerializer
            //    ),
            //    out errorResponse
            //);

            #region Send ResolveDNSResponseErrorReceived event

            await LogEvent(
                      ResolveDNSResponseErrorReceived,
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
