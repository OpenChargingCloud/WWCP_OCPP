/*
 * Copyright (c) 2014-2027 GraphDefined GmbH <achim.friedland@graphdefined.com>
 * This file is part of WWCP OCPP <https://github.com/OpenChargingCloud/WWCP_OCPP>
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *     http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

#region Usings

using org.GraphDefined.Vanaheimr.Hermod.Messaging;

using cloud.charging.open.protocols.WWCP.WebSockets;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPP.WebSockets
{

    /// <summary>
    /// What sends OCPP messages to other networking nodes: a client connection, or a server with a connection
    /// per networking node - over an HTTP WebSocket, or over an SSH subsystem. A route leads to one, and the
    /// OCPP adapter sends through it without asking which.
    /// </summary>
    public interface IOCPPMessageTransport : IWWCPTransport
    {

        /// <summary>
        /// The connection a request for the given networking node goes over now, and its
        /// networking mode - null, where there is none.
        /// </summary>
        /// <param name="Destination">The next networking node on the way.</param>
        (IMessageConnection? Connection, NetworkingMode NetworkingMode) ConnectionTo(NetworkingNode_Id Destination);

        Task<SentMessageResult> SendJSONRequest         (OCPP_JSONRequestMessage          JSONRequestMessage);
        Task<SentMessageResult> SendJSONResponse        (OCPP_JSONResponseMessage         JSONResponseMessage);
        Task<SentMessageResult> SendJSONRequestError    (OCPP_JSONRequestErrorMessage     JSONRequestErrorMessage);
        Task<SentMessageResult> SendJSONResponseError   (OCPP_JSONResponseErrorMessage    JSONResponseErrorMessage);
        Task<SentMessageResult> SendJSONSendMessage     (OCPP_JSONSendMessage             JSONSendMessage);

        Task<SentMessageResult> SendBinaryRequest       (OCPP_BinaryRequestMessage        BinaryRequestMessage);
        Task<SentMessageResult> SendBinaryResponse      (OCPP_BinaryResponseMessage       BinaryResponseMessage);
        Task<SentMessageResult> SendBinaryRequestError  (OCPP_BinaryRequestErrorMessage   BinaryRequestErrorMessage);
        Task<SentMessageResult> SendBinaryResponseError (OCPP_BinaryResponseErrorMessage  BinaryResponseErrorMessage);
        Task<SentMessageResult> SendBinarySendMessage   (OCPP_BinarySendMessage           BinarySendMessage);

        /// <summary>
        /// Whether what is sent to the given networking node goes over a connection that agreed
        /// on a CBOR subprotocol - and so has to be sent as CBOR, and as nothing else.
        /// </summary>
        /// <param name="Destination">The next networking node on the way.</param>
        Boolean                 SpeaksCBORTo            (NetworkingNode_Id                Destination);

        Task<SentMessageResult> SendCBORRequest         (OCPP_CBORRequestMessage          CBORRequestMessage);
        Task<SentMessageResult> SendCBORResponse        (OCPP_CBORResponseMessage         CBORResponseMessage);
        Task<SentMessageResult> SendCBORRequestError    (OCPP_CBORRequestErrorMessage     CBORRequestErrorMessage);
        Task<SentMessageResult> SendCBORResponseError   (OCPP_CBORResponseErrorMessage    CBORResponseErrorMessage);
        Task<SentMessageResult> SendCBORSendMessage     (OCPP_CBORSendMessage             CBORSendMessage);

    }

}
