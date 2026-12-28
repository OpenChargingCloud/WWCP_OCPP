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

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPP.WebSockets;
using cloud.charging.open.protocols.OCPPv1_6.CP;
using cloud.charging.open.protocols.OCPPv1_6.CS;
using cloud.charging.open.protocols.OCPPv1_6.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.NetworkingNode
{

    #region Logging Delegates

    /// <summary>
    /// A logging delegate called whenever a TriggerMessage request was received.
    /// </summary>
    /// <param name="Timestamp">The log timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket client connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnTriggerMessageRequestReceivedDelegate(DateTimeOffset          Timestamp,
                                                                 IEventSender            Sender,
                                                                 IMessageConnection      Connection,
                                                                 TriggerMessageRequest   Request,
                                                                 CancellationToken       CancellationToken);


    /// <summary>
    /// A logging delegate called whenever a TriggerMessage response was received.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the response logging.</param>
    /// <param name="Sender">The sender of the request/response.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="Request">The request, when available.</param>
    /// <param name="Response">The response.</param>
    /// <param name="Runtime">The optional runtime of the request/response pair.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnTriggerMessageResponseReceivedDelegate(DateTimeOffset           Timestamp,
                                                                  IEventSender             Sender,
                                                                  IMessageConnection?      Connection,
                                                                  TriggerMessageRequest?   Request,
                                                                  TriggerMessageResponse   Response,
                                                                  TimeSpan?                Runtime,
                                                                  CancellationToken        CancellationToken);


    /// <summary>
    /// A logging delegate called whenever a TriggerMessage request error was received.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="Request">The request, when available.</param>
    /// <param name="RequestErrorMessage">The request error message.</param>
    /// <param name="Runtime">The runtime of the request/request error pair.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnTriggerMessageRequestErrorReceivedDelegate(DateTimeOffset                 Timestamp,
                                                                      IEventSender                   Sender,
                                                                      IMessageConnection             Connection,
                                                                      TriggerMessageRequest?         Request,
                                                                      OCPP_JSONRequestErrorMessage   RequestErrorMessage,
                                                                      TimeSpan?                      Runtime,
                                                                      CancellationToken              CancellationToken);


    /// <summary>
    /// A logging delegate called whenever a TriggerMessage response error was received.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the response error.</param>
    /// <param name="Connection">The connection of the response error.</param>
    /// <param name="Request">The request, when available.</param>
    /// <param name="Response">The response, when available.</param>
    /// <param name="ResponseErrorMessage">The response error message.</param>
    /// <param name="Runtime">The optional runtime of the response/response error message pair.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnTriggerMessageResponseErrorReceivedDelegate(DateTimeOffset                  Timestamp,
                                                                       IEventSender                    Sender,
                                                                       IMessageConnection              Connection,
                                                                       TriggerMessageRequest?          Request,
                                                                       TriggerMessageResponse?         Response,
                                                                       OCPP_JSONResponseErrorMessage   ResponseErrorMessage,
                                                                       TimeSpan?                       Runtime,
                                                                       CancellationToken               CancellationToken);

    #endregion


    /// <summary>
    /// A delegate called whenever a TriggerMessage response is expected
    /// for a received TriggerMessage request.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The HTTP WebSocket client connection.</param>
    /// <param name="Request">The request.</param>
    /// <param name="CancellationToken">A token to cancel this request.</param>
    public delegate Task<TriggerMessageResponse>

        OnTriggerMessageDelegate(DateTimeOffset          Timestamp,
                                 IEventSender            Sender,
                                 IMessageConnection      Connection,
                                 TriggerMessageRequest   Request,
                                 CancellationToken       CancellationToken);


    public partial class OCPPWebSocketAdapterIN
    {

        // Wired via reflection!

        #region Receive TriggerMessage request (JSON)

        /// <summary>
        /// An event sent whenever a TriggerMessage request was received.
        /// </summary>
        public event OnTriggerMessageRequestReceivedDelegate?  OnTriggerMessageRequestReceived;

        /// <summary>
        /// An event sent whenever a TriggerMessage request was received for processing.
        /// </summary>
        public event OnTriggerMessageDelegate?                 OnTriggerMessage;

        /// <summary>
        /// Who answers a TriggerMessage request as long as nobody listens to OnTriggerMessage.
        /// </summary>
        public OnTriggerMessageDelegate?                       OnTriggerMessageByDefault    { get; set; }


        public async Task<OCPP_Response>

            Receive_TriggerMessage(DateTimeOffset        RequestTimestamp,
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

                if (TriggerMessageRequest.TryParse(JSONRequest,
                                                   RequestId,
                                                   Destination,
                                                   NetworkPath,
                                                   out var request,
                                                   out var errorResponse,
                                                   RequestTimestamp,
                                                   parentNetworkingNode.OCPP.DefaultRequestTimeout,
                                                   EventTrackingId,
                                                   parentNetworkingNode.OCPP.CustomTriggerMessageRequestParser)) {

                    TriggerMessageResponse? response = null;

                    #region Verify request signature(s)

                    if (!parentNetworkingNode.OCPP.SignaturePolicy.VerifyRequestMessage(
                        request,
                        request.ToJSON(
                            parentNetworkingNode.OCPP.CustomTriggerMessageRequestSerializer,
                            parentNetworkingNode.OCPP.CustomSignatureSerializer,
                            parentNetworkingNode.OCPP.CustomCustomDataSerializer
                        ),
                        out errorResponse,
                        ReceivedJSON: JSONRequest,
                        Connection: ConnectionRightsOf(WebSocketConnection)))
                    {

                        response = TriggerMessageResponse.SignatureError(
                                       request,
                                       errorResponse
                                   );

                    }

                    #endregion

                    #region Send OnTriggerMessageRequestReceived event

                    await LogEvent(
                              OnTriggerMessageRequestReceived,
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
                                           OnTriggerMessage ?? OnTriggerMessageByDefault,
                                           filter => filter.Invoke(
                                                         Now,
                                                         parentNetworkingNode,
                                                         WebSocketConnection,
                                                         request,
                                                         CancellationToken
                                                     )
                                       );

                    response ??= TriggerMessageResponse.Failed(request);

                    // A request that is refused is answered with a CALLERROR SecurityError.
                    if (SecurityErrorFor(response.Result, EventTrackingId, NetworkPath, RequestId) is OCPP_Response securityError)
                        return securityError;


                    #region Sign response message

                    parentNetworkingNode.OCPP.SignaturePolicy.SignResponseMessage(
                        response,
                        response.ToJSON(
                            parentNetworkingNode.OCPP.CustomTriggerMessageResponseSerializer,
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
                                           parentNetworkingNode.OCPP.CustomTriggerMessageResponseSerializer,
                                           parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                           parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                       ),
                                       async sentMessageResult => await parentNetworkingNode.OCPP.OUT.SendOnTriggerMessageResponseSent(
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
                                       nameof(Receive_TriggerMessage)[8..],
                                       JSONRequest,
                                       errorResponse
                                   );

            }
            catch (Exception e)
            {

                ocppResponse = OCPP_Response.ExceptionOccurred(
                                   EventTrackingId,
                                   RequestId,
                                   nameof(Receive_TriggerMessage)[8..],
                                   JSONRequest,
                                   e
                               );

            }

            return ocppResponse;

        }

        #endregion

        #region Receive TriggerMessage request (binary)

        public async Task<OCPP_Response>

            Receive_TriggerMessage(DateTimeOffset        RequestTimestamp,
                                   IMessageConnection    WebSocketConnection,
                                   SourceRouting         Destination,
                                   NetworkPath           NetworkPath,
                                   EventTracking_Id      EventTrackingId,
                                   Request_Id            RequestId,
                                   Byte[]                BinaryRequest,
                                   CancellationToken     CancellationToken)

        {

            throw new NotImplementedException();

            //OCPP_Response? ocppResponse = null;

            //try
            //{

            //    if (TriggerMessageRequest.TryParse(BinaryRequest,
            //                                         RequestId,
            //                                         Destination,
            //                                         NetworkPath,
            //                                         out var request,
            //                                         out var errorResponse,
            //                                         RequestTimestamp,
            //                                         parentNetworkingNode.OCPP.DefaultRequestTimeout,
            //                                         EventTrackingId,
            //                                         parentNetworkingNode.OCPP.CustomTriggerMessageRequestParser)) {

            //        TriggerMessageResponse? response = null;

            //        #region Verify request signature(s)

            //        if (!parentNetworkingNode.OCPP.SignaturePolicy.VerifyRequestMessage(
            //            request,
            //            request.ToBinary(
            //                //parentNetworkingNode.OCPP.CustomTriggerMessageRequestSerializer,
            //                //parentNetworkingNode.OCPP.CustomChargingStationSerializer,
            //                //parentNetworkingNode.OCPP.CustomSignatureSerializer,
            //                //parentNetworkingNode.OCPP.CustomCustomDataSerializer
            //                IncludeSignatures: false
            //            ),
            //            out errorResponse))
            //        {

            //            response = TriggerMessageResponse.SignatureError(
            //                           request,
            //                           errorResponse
            //                       );

            //        }

            //        #endregion

            //        #region Send OnTriggerMessageRequestReceived event

            //        await LogEvent(
            //                  OnTriggerMessageRequestReceived,
            //                  loggingDelegate => loggingDelegate.Invoke(
            //                      Now,
            //                      parentNetworkingNode,
            //                      WebSocketConnection,
            //                      request,
            //                      CancellationToken
            //                  )
            //              );

            //        #endregion


            //        response ??= await CallProcessor(
            //                               OnTriggerMessage,
            //                               filter => filter.Invoke(
            //                                             Now,
            //                                             parentNetworkingNode,
            //                                             WebSocketConnection,
            //                                             request,
            //                                             CancellationToken
            //                                         )
            //                           );

            //        response ??= TriggerMessageResponse.Failed(request);


            //        #region Sign response message

            //        parentNetworkingNode.OCPP.SignaturePolicy.SignResponseMessage(
            //            response,
            //            response.ToBinary(
            //                //parentNetworkingNode.OCPP.CustomTriggerMessageResponseSerializer,
            //                //parentNetworkingNode.OCPP.CustomStatusInfoSerializer,
            //                //parentNetworkingNode.OCPP.CustomSignatureSerializer,
            //                //parentNetworkingNode.OCPP.CustomCustomDataSerializer
            //                IncludeSignatures: false
            //            ),
            //            out var errorResponse2
            //        );

            //        #endregion

            //        ocppResponse = OCPP_Response.BinaryResponse(
            //                           EventTrackingId,
            //                           SourceRouting.To(NetworkPath.Source),
            //                           NetworkPath.From(parentNetworkingNode.Id),
            //                           RequestId,
            //                           response.ToBinary(
            //                               //parentNetworkingNode.OCPP.CustomTriggerMessageResponseSerializer,
            //                               //parentNetworkingNode.OCPP.CustomStatusInfoSerializer,
            //                               //parentNetworkingNode.OCPP.CustomSignatureSerializer,
            //                               //parentNetworkingNode.OCPP.CustomCustomDataSerializer
            //                               IncludeSignatures: true
            //                           ),
            //                           async sentMessageResult => await parentNetworkingNode.OCPP.OUT.SendOnTriggerMessageResponseSent(
            //                                                                Now,
            //                                                                parentNetworkingNode,
            //                                                                sentMessageResult.Connection,
            //                                                                request,
            //                                                                response,
            //                                                                response.Runtime,
            //                                                                sentMessageResult.Result,
            //                                                                CancellationToken
            //                                                            ),
            //                           CancellationToken
            //                       );

            //    }

            //    else
            //        ocppResponse = OCPP_Response.CouldNotParse(
            //                           EventTrackingId,
            //                           RequestId,
            //                           nameof(Receive_TriggerMessage)[8..],
            //                           BinaryRequest,
            //                           errorResponse
            //                       );

            //}
            //catch (Exception e)
            //{

            //    ocppResponse = OCPP_Response.ExceptionOccurred(
            //                       EventTrackingId,
            //                       RequestId,
            //                       nameof(Receive_TriggerMessage)[8..],
            //                       BinaryRequest,
            //                       e
            //                   );

            //}

            //return ocppResponse;

        }

        #endregion


        #region Receive TriggerMessage response (JSON)

        /// <summary>
        /// An event fired whenever a TriggerMessage response was received.
        /// </summary>
        public event OnTriggerMessageResponseReceivedDelegate? OnTriggerMessageResponseReceived;


        public async Task<TriggerMessageResponse>

            Receive_TriggerMessageResponse(TriggerMessageRequest  Request,
                                           JObject                ResponseJSON,
                                           IMessageConnection     WebSocketConnection,
                                           SourceRouting          Destination,
                                           NetworkPath            NetworkPath,
                                           EventTracking_Id       EventTrackingId,
                                           Request_Id             RequestId,
                                           DateTimeOffset?        ResponseTimestamp   = null,
                                           CancellationToken      CancellationToken   = default)

        {

            TriggerMessageResponse? response = null;

            try
            {

                if (TriggerMessageResponse.TryParse(Request,
                                                    ResponseJSON,
                                                    Destination,
                                                    NetworkPath,
                                                    out response,
                                                    out var errorResponse,
                                                    ResponseTimestamp,
                                                    parentNetworkingNode.OCPP.CustomTriggerMessageResponseParser,
                                                    parentNetworkingNode.OCPP.CustomSignatureParser,
                                                    parentNetworkingNode.OCPP.CustomCustomDataParser)) {

                    #region Verify response signature(s)

                    if (!parentNetworkingNode.OCPP.SignaturePolicy.VerifyResponseMessage(
                            response,
                            response.ToJSON(
                                parentNetworkingNode.OCPP.CustomTriggerMessageResponseSerializer,
                                parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                parentNetworkingNode.OCPP.CustomCustomDataSerializer
                            ),
                            out errorResponse,
                            ReceivedJSON: ResponseJSON
                        ))
                    {

                        response = TriggerMessageResponse.SignatureError(
                                       Request,
                                       errorResponse
                                   );

                    }

                    #endregion

                }

                else
                    response = TriggerMessageResponse.FormationViolation(
                                   Request,
                                   errorResponse
                               );

            }
            catch (Exception e)
            {

                response = TriggerMessageResponse.ExceptionOccurred(
                               Request,
                               e
                           );

            }


            #region Send OnTriggerMessageResponseReceived event

            await LogEvent(
                      OnTriggerMessageResponseReceived,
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

        #region Receive TriggerMessage response (binary)

        public async Task<TriggerMessageResponse>

            Receive_TriggerMessageResponse(TriggerMessageRequest  Request,
                                           Byte[]                 ResponseBinary,
                                           IMessageConnection     WebSocketConnection,
                                           SourceRouting          Destination,
                                           NetworkPath            NetworkPath,
                                           EventTracking_Id       EventTrackingId,
                                           Request_Id             RequestId,
                                           DateTimeOffset?        ResponseTimestamp   = null,
                                           CancellationToken      CancellationToken   = default)

        {

            throw new NotImplementedException();

            //TriggerMessageResponse? response = null;

            //try
            //{

            //    var ResponseJSON = JObject.Parse(ResponseBinary.ToUTF8String());

            //    if (TriggerMessageResponse.TryParse(Request,
            //                                          ResponseJSON,
            //                                          Destination,
            //                                          NetworkPath,
            //                                          out response,
            //                                          out var errorResponse,
            //                                          ResponseTimestamp,
            //                                          parentNetworkingNode.OCPP.CustomTriggerMessageResponseParser,
            //                                          parentNetworkingNode.OCPP.CustomStatusInfoParser,
            //                                          parentNetworkingNode.OCPP.CustomSignatureParser,
            //                                          parentNetworkingNode.OCPP.CustomCustomDataParser)) {

            //        #region Verify response signature(s)

            //        if (!parentNetworkingNode.OCPP.SignaturePolicy.VerifyResponseMessage(
            //                response,
            //                response.ToJSON(
            //                    parentNetworkingNode.OCPP.CustomTriggerMessageResponseSerializer,
            //                    parentNetworkingNode.OCPP.CustomStatusInfoSerializer,
            //                    parentNetworkingNode.OCPP.CustomSignatureSerializer,
            //                    parentNetworkingNode.OCPP.CustomCustomDataSerializer
            //                ),
            //                out errorResponse
            //            ))
            //        {

            //            response = TriggerMessageResponse.SignatureError(
            //                           Request,
            //                           errorResponse
            //                       );

            //        }

            //        #endregion

            //    }

            //    else
            //        response = TriggerMessageResponse.FormationViolation(
            //                       Request,
            //                       errorResponse
            //                   );

            //}
            //catch (Exception e)
            //{

            //    response = TriggerMessageResponse.ExceptionOccurred(
            //                   Request,
            //                   e
            //               );

            //}


            //#region Send OnTriggerMessageResponseReceived event

            //await LogEvent(
            //          OnTriggerMessageResponseReceived,
            //          loggingDelegate => loggingDelegate.Invoke(
            //              Now,
            //              parentNetworkingNode,
            //              WebSocketConnection,
            //              Request,
            //              response,
            //              response.Runtime,
            //              CancellationToken
            //          )
            //      );

            //#endregion

            //return response;

        }

        #endregion


        #region Receive TriggerMessage request error

        /// <summary>
        /// An event fired whenever a TriggerMessage request error was received.
        /// </summary>
        public event OnTriggerMessageRequestErrorReceivedDelegate? TriggerMessageRequestErrorReceived;


        public async Task<TriggerMessageResponse>

            Receive_TriggerMessageRequestError(TriggerMessageRequest         Request,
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
            //        parentNetworkingNode.OCPP.CustomTriggerMessageResponseSerializer,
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

            #region Send TriggerMessageRequestErrorReceived event

            await LogEvent(
                      TriggerMessageRequestErrorReceived,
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


            var response = TriggerMessageResponse.RequestError(
                               Request,
                               RequestErrorMessage.EventTrackingId,
                               RequestErrorMessage.ErrorCode,
                               RequestErrorMessage.ErrorDescription,
                               RequestErrorMessage.ErrorDetails,
                               RequestErrorMessage.ResponseTimestamp,
                               RequestErrorMessage.Destination,
                               RequestErrorMessage.NetworkPath
                           );

            #region Send OnTriggerMessageResponseReceived event

            await LogEvent(
                      OnTriggerMessageResponseReceived,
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


        public async Task<TriggerMessageResponse>

            Receive_TriggerMessageRequestError(TriggerMessageRequest           Request,
                                               OCPP_BinaryRequestErrorMessage  RequestErrorMessage,
                                               IMessageConnection              Connection,
                                               SourceRouting                   Destination,
                                               NetworkPath                     NetworkPath,
                                               EventTracking_Id                EventTrackingId,
                                               Request_Id                      RequestId,
                                               DateTimeOffset?                 ResponseTimestamp   = null,
                                               CancellationToken               CancellationToken   = default)
        {

            //parentNetworkingNode.OCPP.SignaturePolicy.VerifyResponseMessage(
            //    response,
            //    response.ToJSON(
            //        parentNetworkingNode.OCPP.CustomTriggerMessageResponseSerializer,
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

            #region Send TriggerMessageRequestErrorReceived event

            //await LogEvent(
            //          TriggerMessageRequestErrorReceived,
            //          loggingDelegate => loggingDelegate.Invoke(
            //              Now,
            //              parentNetworkingNode,
            //              Connection,
            //              Request,
            //              RequestErrorMessage,
            //              RequestErrorMessage.ResponseTimestamp - Request.RequestTimestamp,
            //              CancellationToken
            //          )
            //      );

            #endregion


            var response = TriggerMessageResponse.RequestError(
                               Request,
                               RequestErrorMessage.EventTrackingId,
                               RequestErrorMessage.ErrorCode,
                               RequestErrorMessage.ErrorDescription,
                               RequestErrorMessage.ErrorDetails,
                               RequestErrorMessage.ResponseTimestamp,
                               RequestErrorMessage.Destination,
                               RequestErrorMessage.NetworkPath
                           );

            #region Send OnTriggerMessageResponseReceived event

            await LogEvent(
                      OnTriggerMessageResponseReceived,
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

        #region Receive TriggerMessage response error

        /// <summary>
        /// An event fired whenever a TriggerMessage response error was received.
        /// </summary>
        public event OnTriggerMessageResponseErrorReceivedDelegate? TriggerMessageResponseErrorReceived;


        public async Task

            Receive_TriggerMessageResponseError(TriggerMessageRequest?         Request,
                                                TriggerMessageResponse?        Response,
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
            //        parentNetworkingNode.OCPP.CustomTriggerMessageResponseSerializer,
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

            #region Send TriggerMessageResponseErrorReceived event

            await LogEvent(
                      TriggerMessageResponseErrorReceived,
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
