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
using org.GraphDefined.Vanaheimr.Hermod.Messaging;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.WebSockets;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPP.NetworkingNode;
using cloud.charging.open.protocols.OCPP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.NetworkingNode
{

    /// <summary>
    /// The forwarding signature policy of a node: this node as a security gateway.
    /// </summary>
    public partial class OCPPWebSocketAdapterFORWARD
    {

        #region Data

        /// <summary>
        /// What the forwarding signature policies of this node say about a message.
        /// </summary>
        private readonly SignaturesOfForwardedMessages forwardedSignatures;

        #endregion


        #region (private) RefusalOf(...)

        /// <summary>
        /// Why a request must not go on, or null: what it came with is verified, and
        /// whether something of its kind may leave this node at all.
        /// </summary>
        private SignaturesOfForwardedMessages.Refusal? RefusalOf(ForwardedJSONRequest           Request,
                                                                 RequestForwardingDecision  Decision)

            => forwardedSignatures.Verify     (Request) ??
               forwardedSignatures.MayBeSigned(forwardedSignatures.RequestContext(Decision.NewAction ?? Request.Action));

        private SignaturesOfForwardedMessages.Refusal? RefusalOf(OCPP_JSONSendMessage       Message,
                                                                 MessageForwardingDecision  Decision)

            => forwardedSignatures.Verify     (new ForwardedJSONSendMessage(Message, forwardedSignatures.MessageContext(Message.Action))) ??
               forwardedSignatures.MayBeSigned(forwardedSignatures.MessageContext(Decision.NewAction ?? Message.Action));

        #endregion

        #region (private) RefusedRequest(Refusal) / RefusedMessage(Refusal)

        private static RequestForwardingDecision RefusedRequest(SignaturesOfForwardedMessages.Refusal Refusal)

            => new (Refusal.Silently
                        ? ForwardingDecisions.DROP
                        : ForwardingDecisions.REJECT,
                    RejectMessage:  Refusal.Reason,
                    LogMessage:     Refusal.Reason) {
                   RejectCode     = ResultCode.SecurityError
               };

        private static MessageForwardingDecision RefusedMessage(SignaturesOfForwardedMessages.Refusal Refusal)

            => new (Refusal.Silently
                        ? ForwardingDecisions.DROP
                        : ForwardingDecisions.REJECT,
                    RejectMessage:  Refusal.Reason,
                    LogMessage:     Refusal.Reason);

        #endregion

        #region (private) SignedOnItsWay(Request, AsReceived)

        /// <summary>
        /// The given request with the signatures of this node, or null where it must not
        /// go: whoever sent it is told then.
        /// </summary>
        /// <param name="Request">The request as it is sent on, under its new identification.</param>
        /// <param name="AsReceived">The request as it came.</param>
        private async Task<OCPP_JSONRequestMessage?> SignedOnItsWay(OCPP_JSONRequestMessage  Request,
                                                                    ForwardedJSONRequest         AsReceived)
        {

            var asSentOn = new ForwardedJSONRequest(
                               Request,
                               forwardedSignatures.RequestContext(Request.Action)
                           );

            if (!forwardedSignatures.TrySign(asSentOn, out var payload, out var refusal))
            {

                if (expectedResponses.TryRemove(Request.RequestId, out var forgotten))
                    await Refuse(forgotten, refusal);

                return null;

            }

            // Nothing was sent yet, so no answer can be faster than this.
            if (expectedResponses.TryGetValue(Request.RequestId, out var responseInfo))
            {
                responseInfo.Action      = Request.Action;
                responseInfo.AsReceived  = AsReceived;
                responseInfo.AsSentOn    = asSentOn;
            }

            return ReferenceEquals(payload, Request.Payload)
                       ? Request
                       : new OCPP_JSONRequestMessage(
                             Request.RequestTimestamp,
                             Request.EventTrackingId,
                             Request.NetworkingMode,
                             Request.Destination,
                             Request.NetworkPath,
                             Request.RequestId,
                             Request.Action,
                             payload,
                             Request.RequestTimeout,
                             Request.ErrorMessage,
                             Request.CancellationToken
                         );

        }

        #endregion

        #region (private) SignedOnItsWay(Message)

        /// <summary>
        /// The given message with the signatures of this node, or null where it must not
        /// go. Nobody is told: a SEND is never answered.
        /// </summary>
        /// <param name="Message">The message as it is sent on.</param>
        private async Task<OCPP_JSONSendMessage?> SignedOnItsWay(OCPP_JSONSendMessage Message)
        {

            if (!forwardedSignatures.TrySign(
                     new ForwardedJSONSendMessage(
                         Message,
                         forwardedSignatures.MessageContext(Message.Action)
                     ),
                     out var payload,
                     out var refusal
                 ))
            {
                await HandleErrors(nameof(ProcessJSONSendMessage), $"The JSON send message '{Message.Action}' was not forwarded: {refusal.Reason}");
                return null;
            }

            return ReferenceEquals(payload, Message.Payload)
                       ? Message
                       : new OCPP_JSONSendMessage(
                             Message.MessageTimestamp,
                             Message.EventTrackingId,
                             Message.NetworkingMode,
                             Message.Destination,
                             Message.NetworkPath,
                             Message.MessageId,
                             Message.Action,
                             payload,
                             Message.ErrorMessage,
                             Message.CancellationToken
                         );

        }

        #endregion

        #region (private) TryPass(Response, ResponseInfo, out Passing, out Refusal)

        /// <summary>
        /// Verify a response, and put the signatures of this node next to its own.
        /// </summary>
        /// <param name="Response">The response as it came.</param>
        /// <param name="ResponseInfo">What this node remembered of the request, or null for a request it knows nothing of.</param>
        /// <param name="Passing">The response with the signatures of this node.</param>
        /// <param name="Refusal">Why it must not go on.</param>
        private Boolean TryPass(OCPP_JSONResponseMessage                                      Response,
                                ResponseInfo?                                                 ResponseInfo,
                                [System.Diagnostics.CodeAnalysis.NotNullWhen(true)]
                                out OCPP_JSONResponseMessage?                                 Passing,
                                [System.Diagnostics.CodeAnalysis.NotNullWhen(false)]
                                out SignaturesOfForwardedMessages.Refusal?                    Refusal)
        {

            Passing      = null;

            var action   = ResponseInfo?.Action ?? "response";
            var context  = forwardedSignatures.ResponseContext(action);

            // It names the signatures of its request as the far end saw them: with those of
            // this node. Whoever asked knows of their own only.
            Refusal      = forwardedSignatures.Verify(
                               new ForwardedJSONResponse(Response, action, context, ResponseInfo?.AsSentOn)
                           );

            if (Refusal is not null)
                return false;

            if (!forwardedSignatures.TrySign(
                     new ForwardedJSONResponse(Response, action, context, ResponseInfo?.AsReceived),
                     out var payload,
                     out Refusal
                 ))
                return false;

            Passing      = ReferenceEquals(payload, Response.Payload)
                               ? Response
                               : new OCPP_JSONResponseMessage(
                                     Response.ResponseTimestamp,
                                     Response.EventTrackingId,
                                     Response.NetworkingMode,
                                     Response.Destination,
                                     Response.NetworkPath,
                                     Response.RequestId,
                                     payload,
                                     Response.CancellationToken
                                 );

            return true;

        }

        #endregion

        #region (private) Refuse(ResponseInfo, Refusal, Binary = false)

        /// <summary>
        /// Tell whoever asked that there is no answer for them, and why - unless the
        /// policy says to drop it: then they wait in vain.
        /// </summary>
        /// <param name="ResponseInfo">What this node remembered of the request.</param>
        /// <param name="Refusal">Why the request or its answer does not pass.</param>
        /// <param name="Binary">Whether the request was a binary one.</param>
        private async Task Refuse(ResponseInfo                           ResponseInfo,
                                  SignaturesOfForwardedMessages.Refusal  Refusal,
                                  Boolean                                Binary   = false)
        {

            await HandleErrors(
                      nameof(Refuse),
                      $"'{ResponseInfo.Action}' of '{ResponseInfo.SourceNodeId}' or its answer was not forwarded: {Refusal.Reason}"
                  );

            if (Refusal.Silently)
                return;

            if (Binary)
                await parentNetworkingNode.OCPP.OUT.SendBinaryRequestError(
                          new OCPP_BinaryRequestErrorMessage(
                              Now,
                              EventTracking_Id.New,
                              NetworkingMode.Unknown,
                              SourceRouting.To  (ResponseInfo.SourceNodeId),
                              NetworkPath.  From(parentNetworkingNode.Id),
                              ResponseInfo.RequestId,
                              ResultCode.SecurityError,
                              Refusal.Reason
                          ),
                          ResponseInfo.CameOver
                      );

            else
                await parentNetworkingNode.OCPP.OUT.SendJSONRequestError(
                          new OCPP_JSONRequestErrorMessage(
                              Now,
                              EventTracking_Id.New,
                              NetworkingMode.Unknown,
                              SourceRouting.To  (ResponseInfo.SourceNodeId),
                              NetworkPath.  From(parentNetworkingNode.Id),
                              ResponseInfo.RequestId,
                              ResultCode.SecurityError,
                              Refusal.Reason
                          ),
                          ResponseInfo.CameOver
                      );

        }

        #endregion

    }

}
