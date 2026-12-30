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

using cloud.charging.open.protocols.OCPPv1_6.WebSockets;
using cloud.charging.open.protocols.WWCP.WebSockets;
using cloud.charging.open.protocols.OCPP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.NetworkingNode
{

    #region Logging Delegates

    /// <summary>
    /// A delegate called whenever a NotifyNetworkTopology request was sent.
    /// </summary>
    /// <param name="Timestamp">The timestamp of the request logging.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="Request">The request.</param>
    /// <param name="SentMessageResult">The result of the send message process.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task OnNotifyNetworkTopologyMessageSentDelegate(DateTimeOffset                 Timestamp,
                                                                    IEventSender                   Sender,
                                                                    IMessageConnection?            Connection,
                                                                    NotifyNetworkTopologyMessage   Request,
                                                                    SentMessageResults             SentMessageResult,
                                                                    CancellationToken              CancellationToken);

    #endregion


    public partial class OCPPWebSocketAdapterOUT
    {

        #region Send NotifyNetworkTopology request

        /// <summary>
        /// An event fired whenever a NotifyNetworkTopology request was sent.
        /// </summary>
        public event OnNotifyNetworkTopologyMessageSentDelegate?  OnNotifyNetworkTopologyMessageSent;


        /// <summary>
        /// Send a NotifyNetworkTopology request.
        /// </summary>
        /// <param name="Message">A NotifyNetworkTopology request.</param>
        public async Task<SentMessageResult>

            NotifyNetworkTopology(NotifyNetworkTopologyMessage Message)

        {

            SentMessageResult? response = null;

            try
            {

                #region Sign request message

                if (!parentNetworkingNode.OCPP.SignaturePolicy.SignSendMessage(
                        Message,
                        Message.ToJSON(
                            parentNetworkingNode.OCPP.CustomNotifyNetworkTopologyMessageSerializer,
                            parentNetworkingNode.OCPP.CustomNetworkTopologyInformationSerializer,
                            parentNetworkingNode.OCPP.CustomSignatureSerializer,
                            parentNetworkingNode.OCPP.CustomCustomDataSerializer
                        ),
                        out var signingErrors
                    ))
                {
                }

                #endregion

                else
                {

                    #region Send request message

                    response = await SendJSONSendMessage(

                                         OCPP_JSONSendMessage.FromDatagram(
                                             Message,
                                             Message.ToJSON(
                                                 parentNetworkingNode.OCPP.CustomNotifyNetworkTopologyMessageSerializer,
                                                 parentNetworkingNode.OCPP.CustomNetworkTopologyInformationSerializer,
                                                 parentNetworkingNode.OCPP.CustomSignatureSerializer,
                                                 parentNetworkingNode.OCPP.CustomCustomDataSerializer
                                             )
                                         ),

                                         sentMessageResult => LogEvent(
                                             OnNotifyNetworkTopologyMessageSent,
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

                    #endregion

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

        #region Send OnNotifyNetworkTopologyMessageErrorSent event

        #endregion

        #region Send OnNotifyNetworkTopologyResponseErrorSent event

        #endregion

    }

}
