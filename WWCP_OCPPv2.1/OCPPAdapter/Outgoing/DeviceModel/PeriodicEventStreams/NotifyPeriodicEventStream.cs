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

using cloud.charging.open.protocols.OCPPv2_1.WebSockets;
using cloud.charging.open.protocols.WWCP.WebSockets;
using cloud.charging.open.protocols.OCPP.WebSockets;
using cloud.charging.open.protocols.OCPPv2_1.CS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.NetworkingNode
{

    #region Logging Delegates

    /// <summary>
    /// A logging delegate called whenever a NotifyPeriodicEventStream message was sent.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the message.</param>
    /// <param name="Connection">The connection of the message.</param>
    /// <param name="NotifyPeriodicEventStreamMessage">The message.</param>
    /// <param name="SentMessageResult">The result of the send message process.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnNotifyPeriodicEventStreamMessageSentDelegate(DateTimeOffset                    Timestamp,
                                                                        IEventSender                      Sender,
                                                                        IMessageConnection?               Connection,
                                                                        NotifyPeriodicEventStreamMessage  NotifyPeriodicEventStreamMessage,
                                                                        SentMessageResults                SentMessageResult,
                                                                        CancellationToken                 CancellationToken);

    #endregion


    public partial class OCPPWebSocketAdapterOUT
    {

        #region Send NotifyPeriodicEventStream message

        /// <summary>
        /// An event fired whenever a NotifyPeriodicEventStream message was sent.
        /// </summary>
        public event OnNotifyPeriodicEventStreamMessageSentDelegate?  OnNotifyPeriodicEventStreamMessageSent;


        /// <summary>
        /// Send the values a periodic event stream collected. There is no answer to it.
        /// </summary>
        /// <param name="Message">A NotifyPeriodicEventStream message.</param>
        public async Task<SentMessageResult>

            NotifyPeriodicEventStream(NotifyPeriodicEventStreamMessage Message)

        {

            SentMessageResult? response = null;

            try
            {

                #region Sign message

                if (!parentNetworkingNode.OCPP.SignaturePolicy.SignSendMessage(
                        Message,
                        Message.ToJSON(
                            true,
                            parentNetworkingNode.OCPP.CustomNotifyPeriodicEventStreamMessageSerializer,
                            parentNetworkingNode.OCPP.CustomStreamDataElementSerializer,
                            parentNetworkingNode.OCPP.CustomSignatureSerializer,
                            parentNetworkingNode.OCPP.CustomCustomDataSerializer
                        ),
                        out var signingErrors
                    ))
                {

                    // What this node is to sign and cannot is not sent.
                    response = SentMessageResult.TransmissionFailed(
                                   new Exception(signingErrors)
                               );

                }

                #endregion

                else
                {

                    response = await SendJSONSendMessage(

                                         OCPP_JSONSendMessage.FromDatagram(
                                             Message,
                                             Message.ToJSON(
                                                 false,
                                                 parentNetworkingNode.OCPP.CustomNotifyPeriodicEventStreamMessageSerializer,
                                                 parentNetworkingNode.OCPP.CustomStreamDataElementSerializer,
                                                 parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                                 parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                             )
                                         ),

                                         sentMessageResult => LogEvent(
                                             OnNotifyPeriodicEventStreamMessageSent,
                                             loggingDelegate => loggingDelegate.Invoke(
                                                 Now,
                                                 parentNetworkingNode,
                                                 sentMessageResult.Connection,
                                                 Message,
                                                 sentMessageResult.Result,
                                                 Message.CancellationToken
                                             )
                                         )

                                     );

                }

            }
            catch (Exception e)
            {
                response = SentMessageResult.TransmissionFailed(e);
            }

            response ??= SentMessageResult.Unknown();

            return response;

        }

        #endregion

    }

}
