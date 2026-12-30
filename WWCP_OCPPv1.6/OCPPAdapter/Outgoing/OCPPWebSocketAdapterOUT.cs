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

using System.Runtime.CompilerServices;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;
using org.GraphDefined.Vanaheimr.Hermod.Messaging;

using cloud.charging.open.protocols.WWCP.WebSockets;
using cloud.charging.open.protocols.OCPP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.NetworkingNode
{

    #region Delegates


    public delegate Task OnJSONRequestMessageSentDelegate         (DateTimeOffset                   Timestamp,
                                                                   OCPPWebSocketAdapterOUT          Sender,
                                                                   IMessageConnection?              WebSocketConnection,
                                                                   OCPP_JSONRequestMessage          JSONRequestMessage,
                                                                   SentMessageResults               SentMessageResult,
                                                                   CancellationToken                CancellationToken);

    public delegate Task OnJSONResponseMessageSentDelegate        (DateTimeOffset                   Timestamp,
                                                                   OCPPWebSocketAdapterOUT          Sender,
                                                                   IMessageConnection?              WebSocketConnection,
                                                                   OCPP_JSONResponseMessage         JSONResponseMessage,
                                                                   SentMessageResults               SentMessageResult,
                                                                   CancellationToken                CancellationToken);

    public delegate Task OnJSONRequestErrorMessageSentDelegate    (DateTimeOffset                   Timestamp,
                                                                   OCPPWebSocketAdapterOUT          Sender,
                                                                   IMessageConnection?              WebSocketConnection,
                                                                   OCPP_JSONRequestErrorMessage     JSONRequestErrorMessage,
                                                                   SentMessageResults               SentMessageResult,
                                                                   CancellationToken                CancellationToken);

    public delegate Task OnJSONResponseErrorMessageSentDelegate   (DateTimeOffset                   Timestamp,
                                                                   OCPPWebSocketAdapterOUT          Sender,
                                                                   IMessageConnection?              WebSocketConnection,
                                                                   OCPP_JSONResponseErrorMessage    JSONRequestErrorMessage,
                                                                   SentMessageResults               SentMessageResult,
                                                                   CancellationToken                CancellationToken);

    public delegate Task OnJSONSendMessageSentDelegate            (DateTimeOffset                   Timestamp,
                                                                   OCPPWebSocketAdapterOUT          Sender,
                                                                   IMessageConnection?              WebSocketConnection,
                                                                   OCPP_JSONSendMessage             JSONSendMessage,
                                                                   SentMessageResults               SentMessageResult,
                                                                   CancellationToken                CancellationToken);



    public delegate Task OnBinaryRequestMessageSentDelegate       (DateTimeOffset                   Timestamp,
                                                                   OCPPWebSocketAdapterOUT          Sender,
                                                                   IMessageConnection?              WebSocketConnection,
                                                                   OCPP_BinaryRequestMessage        BinaryRequestMessage,
                                                                   SentMessageResults               SentMessageResult,
                                                                   CancellationToken                CancellationToken);

    public delegate Task OnBinaryResponseMessageSentDelegate      (DateTimeOffset                   Timestamp,
                                                                   OCPPWebSocketAdapterOUT          Sender,
                                                                   IMessageConnection?              WebSocketConnection,
                                                                   OCPP_BinaryResponseMessage       BinaryResponseMessage,
                                                                   SentMessageResults               SentMessageResult,
                                                                   CancellationToken                CancellationToken);

    public delegate Task OnBinaryRequestErrorMessageSentDelegate  (DateTimeOffset                   Timestamp,
                                                                   OCPPWebSocketAdapterOUT          Sender,
                                                                   IMessageConnection?              WebSocketConnection,
                                                                   OCPP_BinaryRequestErrorMessage   BinaryRequestErrorMessage,
                                                                   SentMessageResults               SentMessageResult,
                                                                   CancellationToken                CancellationToken);

    public delegate Task OnBinaryResponseErrorMessageSentDelegate (DateTimeOffset                   Timestamp,
                                                                   OCPPWebSocketAdapterOUT          Sender,
                                                                   IMessageConnection?              WebSocketConnection,
                                                                   OCPP_BinaryResponseErrorMessage  BinaryRequestErrorMessage,
                                                                   SentMessageResults               SentMessageResult,
                                                                   CancellationToken                CancellationToken);

    public delegate Task OnBinarySendMessageSentDelegate          (DateTimeOffset                   Timestamp,
                                                                   OCPPWebSocketAdapterOUT          Sender,
                                                                   IMessageConnection?              WebSocketConnection,
                                                                   OCPP_BinarySendMessage           BinarySendMessage,
                                                                   SentMessageResults               SentMessageResult,
                                                                   CancellationToken                CancellationToken);

    #endregion


    /// <summary>
    /// The OCPP adapter for sending outgoing messages.
    /// </remarks>
    public partial class OCPPWebSocketAdapterOUT
    {

        #region Data

        private readonly INetworkingNode parentNetworkingNode;

        #endregion

        #region Properties

        /// <summary>
        /// The current time, as the networking node this adapter belongs to sees it.
        /// </summary>
        /// <remarks>
        /// Every timestamp this adapter puts into a message comes from here and
        /// not from the global clock, so that a node moved through time takes
        /// its whole OCPP side along with it.
        /// </remarks>
        public DateTimeOffset Now
            => parentNetworkingNode.Now;

        /// <summary>
        /// Asked before a request or a send message of this node goes out - JSON,
        /// binary or CBOR -, with the node it goes to next, its action and its
        /// JSON payload - none for another. A sentence, why it may not go to
        /// that node, keeps it back: it is not sent, and the sender is told it
        /// failed, and why. Null lets it go. What the login of the connection
        /// to that node may be sent (Node-Connections-Concept.md, section 3.4).
        /// A gate that fails keeps it back, rather than let out what it was
        /// there to stop.
        /// </summary>
        public Func<cloud.charging.open.protocols.WWCP.NetworkingNode.NetworkingNode_Id, String, JObject?, String?>?  SendGate  { get; set; }

        /// <summary>
        /// What the send gate says of the given message: null where it goes out,
        /// the failure the sender is told otherwise.
        /// </summary>
        internal SentMessageResult? KeptBack(cloud.charging.open.protocols.WWCP.NetworkingNode.NetworkingNode_Id  NextHop,
                                             String                                               Action,
                                             JObject?                                             Payload)
        {

            var gate = SendGate;

            if (gate is null)
                return null;

            String? why;

            try
            {
                why = gate(NextHop, Action, Payload);
            }
            catch (Exception e)
            {
                why = $"the send gate failed: {e.Message}";
            }

            return why is null
                       ? null
                       : SentMessageResult.TransmissionFailed(new UnauthorizedAccessException($"{Action} is not sent to '{NextHop}': {why}"));

        }

        #endregion

        #region Events

        #region JSON   messages sent

        /// <summary>
        /// An event sent whenever a JSON request was sent.
        /// </summary>
        public event OnJSONRequestMessageSentDelegate?          OnJSONRequestMessageSent;

        /// <summary>
        /// An event sent whenever a JSON response was sent.
        /// </summary>
        public event OnJSONResponseMessageSentDelegate?         OnJSONResponseMessageSent;

        /// <summary>
        /// An event sent whenever a JSON request error was sent.
        /// </summary>
        public event OnJSONRequestErrorMessageSentDelegate?     OnJSONRequestErrorMessageSent;

        /// <summary>
        /// An event sent whenever a JSON response error was sent.
        /// </summary>
        public event OnJSONResponseErrorMessageSentDelegate?    OnJSONResponseErrorMessageSent;

        /// <summary>
        /// An event sent whenever a JSON send message was sent.
        /// </summary>
        public event OnJSONSendMessageSentDelegate?             OnJSONSendMessageSent;

        #endregion

        #region Binary messages sent

        /// <summary>
        /// An event sent whenever a binary request was sent.
        /// </summary>
        public event OnBinaryRequestMessageSentDelegate?        OnBinaryRequestMessageSent;

        /// <summary>
        /// An event sent whenever a binary response was sent.
        /// </summary>
        public event OnBinaryResponseMessageSentDelegate?       OnBinaryResponseMessageSent;

        /// <summary>
        /// An event sent whenever a JSON request error was sent.
        /// </summary>
        public event OnBinaryRequestErrorMessageSentDelegate?   OnBinaryRequestErrorMessageSent;

        /// <summary>
        /// An event sent whenever a JSON response error was sent.
        /// </summary>
        public event OnBinaryResponseErrorMessageSentDelegate?  OnBinaryResponseErrorMessageSent;

        /// <summary>
        /// An event sent whenever a binary send message was sent.
        /// </summary>
        public event OnBinarySendMessageSentDelegate?           OnBinarySendMessageSent;

        #endregion

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new OCPP adapter for sending outgoing messages.
        /// </summary>
        /// <param name="ParentNetworkingNode">The parent networking node.</param>
        public OCPPWebSocketAdapterOUT(INetworkingNode ParentNetworkingNode)
        {

            this.parentNetworkingNode = ParentNetworkingNode;

        }

        #endregion



        // Send requests/responses...

        #region (private) FromHere

        /// <summary>
        /// The network path of what this node sends itself.
        /// </summary>
        /// <remarks>
        /// In the overlay network the far end reads there who asks, and drops a message
        /// without a sender. Many requests of a charging station are made without one, as
        /// nobody needs it over a connection in standard mode, where it is never sent.
        /// </remarks>
        private WWCP.NetworkingNode.NetworkPath FromHere
            => WWCP.NetworkingNode.NetworkPath.From(parentNetworkingNode.Id);

        #endregion

        #region SendJSONRequest          (JSONRequestMessage,   SentAction = null)

        /// <summary>
        /// Send (and forget) the given JSON request message.
        /// </summary>
        /// <param name="JSONRequestMessage">A JSON request message.</param>
        /// <param name="SentAction">An action called after trying to send the request.</param>
        public async Task<SentMessageResult> SendJSONRequest(OCPP_JSONRequestMessage     JSONRequestMessage,
                                                             Action<SentMessageResult>?  SentAction   = null)
        {

            if (JSONRequestMessage.NetworkPath.IsNullOrEmpty)
                JSONRequestMessage = JSONRequestMessage.ChangeNetworking(NewNetworkPath: FromHere);

            var sentMessageResult = await parentNetworkingNode.OCPP.SendJSONRequest(JSONRequestMessage, SentAction);

            await NotifyJSONRequestMessageSent(
                      JSONRequestMessage,
                      sentMessageResult
                  );

            return sentMessageResult;

        }

        #endregion

        #region SendJSONRequestAndWait   (JSONRequestMessage,   SentAction = null)

        /// <summary>
        /// Send the given JSON request message and wait for the result/timeout.
        /// </summary>
        /// <param name="JSONRequestMessage">A JSON request message.</param>
        /// <param name="SentAction">An action called after trying to send the request.</param>
        public async Task<SendRequestState> SendJSONRequestAndWait(OCPP_JSONRequestMessage     JSONRequestMessage,
                                                                   Action<SentMessageResult>?  SentAction   = null)
        {

            if (JSONRequestMessage.NetworkPath.IsNullOrEmpty)
                JSONRequestMessage = JSONRequestMessage.ChangeNetworking(NewNetworkPath: FromHere);

            var sendRequestState = await parentNetworkingNode.OCPP.SendJSONRequestAndWait(JSONRequestMessage,
                                                                                          async sentMessageResult => {

                SentAction?.Invoke(sentMessageResult);

                await NotifyJSONRequestMessageSent(
                          JSONRequestMessage,
                          sentMessageResult
                      );

            });

            return sendRequestState;

        }

        #endregion

        #region SendJSONResponse         (JSONResponseMessage)

        public async Task<SentMessageResult> SendJSONResponse(OCPP_JSONResponseMessage  JSONResponseMessage,
                                                              IMessageConnection?       Over                  = null)
        {

            var sentMessageResult = await parentNetworkingNode.OCPP.SendJSONResponse(JSONResponseMessage, Over);

            await NotifyJSONResponseMessageSent(
                      JSONResponseMessage,
                      sentMessageResult
                  );

            return sentMessageResult;

        }

        #endregion

        #region SendJSONRequestError     (JSONRequestErrorMessage)

        public async Task<SentMessageResult> SendJSONRequestError(OCPP_JSONRequestErrorMessage  JSONRequestErrorMessage,
                                                                  IMessageConnection?           Over                      = null)
        {

            var sentMessageResult = await parentNetworkingNode.OCPP.SendJSONRequestError(JSONRequestErrorMessage, Over);

            await NotifyJSONRequestErrorSent(
                      JSONRequestErrorMessage,
                      sentMessageResult
                  );

            return sentMessageResult;

        }

        #endregion

        #region SendJSONResponseError    (JSONResponseErrorMessage)

        public async Task<SentMessageResult> SendJSONResponseError(OCPP_JSONResponseErrorMessage JSONResponseErrorMessage)
        {

            var sentMessageResult = await parentNetworkingNode.OCPP.SendJSONResponseError(JSONResponseErrorMessage);

            await NotifyJSONResponseErrorSent(
                      JSONResponseErrorMessage,
                      sentMessageResult
                  );

            return sentMessageResult;

        }

        #endregion

        #region SendJSONSendMessage      (JSONSendMessage,      SentAction = null)

        /// <summary>
        /// Send (and forget) the given JSON send message.
        /// </summary>
        /// <param name="JSONSendMessage">A JSON send message.</param>
        /// <param name="SentAction">An action called after trying to send the request.</param>
        public async Task<SentMessageResult> SendJSONSendMessage(OCPP_JSONSendMessage        JSONSendMessage,
                                                                 Action<SentMessageResult>?  SentAction   = null)
        {

            if (JSONSendMessage.NetworkPath.IsNullOrEmpty)
                JSONSendMessage = JSONSendMessage.ChangeNetworking(NewNetworkPath: FromHere);

            var sentMessageResult = await parentNetworkingNode.OCPP.SendJSONSendMessage(JSONSendMessage, SentAction);

            await NotifyJSONSendMessageSent(
                      JSONSendMessage,
                      sentMessageResult
                  );

            return sentMessageResult;

        }

        #endregion


        #region SendBinaryRequest        (BinaryRequestMessage, SentAction = null)

        /// <summary>
        /// Send (and forget) the given binary request message.
        /// </summary>
        /// <param name="BinaryRequestMessage">A binary request message.</param>
        /// <param name="SentAction">An action called after trying to send the request.</param>
        public async Task<SentMessageResult> SendBinaryRequest(OCPP_BinaryRequestMessage   BinaryRequestMessage,
                                                               Action<SentMessageResult>?  SentAction   = null)
        {

            if (BinaryRequestMessage.NetworkPath.IsNullOrEmpty)
                BinaryRequestMessage = BinaryRequestMessage.ChangeNetworking(NewNetworkPath: FromHere);

            var sentMessageResult = await parentNetworkingNode.OCPP.SendBinaryRequest(BinaryRequestMessage, SentAction);

            await NotifyBinaryRequestMessageSent(
                      BinaryRequestMessage,
                      sentMessageResult
                  );

            return sentMessageResult;

        }

        #endregion

        #region SendBinaryRequestAndWait (BinaryRequestMessage, SentAction = null)

        /// <summary>
        /// Send the given binary request message and wait for the result/timeout.
        /// </summary>
        /// <param name="BinaryRequestMessage">A binary request message.</param>
        /// <param name="SentAction">An action called after trying to send the request.</param>
        public async Task<SendRequestState> SendBinaryRequestAndWait(OCPP_BinaryRequestMessage   BinaryRequestMessage,
                                                                     Action<SentMessageResult>?  SentAction   = null)
        {

            if (BinaryRequestMessage.NetworkPath.IsNullOrEmpty)
                BinaryRequestMessage = BinaryRequestMessage.ChangeNetworking(NewNetworkPath: FromHere);

            var sendRequestState = await parentNetworkingNode.OCPP.SendBinaryRequestAndWait(BinaryRequestMessage,
                                                                                            async sentMessageResult => {

                SentAction?.Invoke(sentMessageResult);

                await NotifyBinaryRequestMessageSent(
                          BinaryRequestMessage,
                          sentMessageResult
                      );

            });

            return sendRequestState;

        }

        #endregion

        #region SendBinaryResponse       (BinaryResponseMessage)

        public async Task<SentMessageResult> SendBinaryResponse(OCPP_BinaryResponseMessage  BinaryResponseMessage,
                                                                IMessageConnection?         Over                    = null)
        {

            var sentMessageResult = await parentNetworkingNode.OCPP.SendBinaryResponse(BinaryResponseMessage, Over);

            await NotifyBinaryResponseMessageSent(
                      BinaryResponseMessage,
                      sentMessageResult
                  );

            return sentMessageResult;

        }

        #endregion

        #region SendBinaryRequestError   (BinaryRequestErrorMessage)

        public async Task<SentMessageResult> SendBinaryRequestError(OCPP_BinaryRequestErrorMessage  BinaryRequestErrorMessage,
                                                                    IMessageConnection?             Over                        = null)
        {

            var sentMessageResult = await parentNetworkingNode.OCPP.SendBinaryRequestError(BinaryRequestErrorMessage, Over);

            await NotifyBinaryRequestErrorSent(
                      BinaryRequestErrorMessage,
                      sentMessageResult
                  );

            return sentMessageResult;

        }

        #endregion

        #region SendBinaryResponseError  (BinaryResponseErrorMessage)

        public async Task<SentMessageResult> SendBinaryResponseError(OCPP_BinaryResponseErrorMessage BinaryResponseErrorMessage)
        {

            var sentMessageResult = await parentNetworkingNode.OCPP.SendBinaryResponseError(BinaryResponseErrorMessage);

            await NotifyBinaryResponseErrorSent(
                      BinaryResponseErrorMessage,
                      sentMessageResult
                  );

            return sentMessageResult;

        }

        #endregion

        #region SendBinarySendMessage    (BinarySendMessage,    SentAction = null)

        /// <summary>
        /// Send (and forget) the given binary send message.
        /// </summary>
        /// <param name="BinarySendMessage">A binary send message.</param>
        /// <param name="SentAction">An action called after trying to send the request.</param>
        public async Task<SentMessageResult> SendBinarySendMessage(OCPP_BinarySendMessage      BinarySendMessage,
                                                                   Action<SentMessageResult>?  SentAction   = null)
        {

            if (BinarySendMessage.NetworkPath.IsNullOrEmpty)
                BinarySendMessage = BinarySendMessage.ChangeNetworking(NewNetworkPath: FromHere);

            var sentMessageResult = await parentNetworkingNode.OCPP.SendBinarySendMessage(BinarySendMessage, SentAction);

            await NotifyBinarySendMessageSent(
                      BinarySendMessage,
                      sentMessageResult
                  );

            return sentMessageResult;

        }

        #endregion



        // Send request/response events...

        #region NotifyJSONRequestMessageSent    (JSONRequestMessage,         SentMessageResult)

        public Task NotifyJSONRequestMessageSent(OCPP_JSONRequestMessage  JSONRequestMessage,
                                                 SentMessageResult        SentMessageResult)

            => LogEvent(
                   OnJSONRequestMessageSent,
                   loggingDelegate => loggingDelegate.Invoke(
                       Now,
                       this,
                       SentMessageResult.Connection,
                       JSONRequestMessage,
                       SentMessageResult.Result,
                       JSONRequestMessage.CancellationToken
                   )
               );

        #endregion

        #region NotifyJSONResponseMessageSent   (JSONResponseMessage,        SentMessageResult)

        public Task NotifyJSONResponseMessageSent(OCPP_JSONResponseMessage  JSONResponseMessage,
                                                  SentMessageResult         SentMessageResult)

            => LogEvent(
                   OnJSONResponseMessageSent,
                   loggingDelegate => loggingDelegate.Invoke(
                       Now,
                       this,
                       SentMessageResult.Connection,
                       JSONResponseMessage,
                       SentMessageResult.Result,
                       JSONResponseMessage.CancellationToken
                   )
               );

        #endregion

        #region NotifyJSONRequestErrorSent      (JSONRequestErrorMessage,    SentMessageResult)

        public Task NotifyJSONRequestErrorSent(OCPP_JSONRequestErrorMessage  JSONRequestErrorMessage,
                                               SentMessageResult             SentMessageResult)

            => LogEvent(
                   OnJSONRequestErrorMessageSent,
                   loggingDelegate => loggingDelegate.Invoke(
                       Now,
                       this,
                       SentMessageResult.Connection,
                       JSONRequestErrorMessage,
                       SentMessageResult.Result,
                       JSONRequestErrorMessage.CancellationToken
                   )
               );

        #endregion

        #region NotifyJSONResponseErrorSent     (JSONResponseErrorMessage,   SentMessageResult)

        public Task NotifyJSONResponseErrorSent(OCPP_JSONResponseErrorMessage  JSONResponseErrorMessage,
                                                SentMessageResult              SentMessageResult)

            => LogEvent(
                   OnJSONResponseErrorMessageSent,
                   loggingDelegate => loggingDelegate.Invoke(
                       Now,
                       this,
                       SentMessageResult.Connection,
                       JSONResponseErrorMessage,
                       SentMessageResult.Result,
                       JSONResponseErrorMessage.CancellationToken
                   )
               );

        #endregion

        #region NotifyJSONSendMessageSent       (JSONResponseErrorMessage,   SentMessageResult)

        public Task NotifyJSONSendMessageSent(OCPP_JSONSendMessage  JSONSendMessage,
                                              SentMessageResult     SentMessageResult)

            => LogEvent(
                   OnJSONSendMessageSent,
                   loggingDelegate => loggingDelegate.Invoke(
                       Now,
                       this,
                       SentMessageResult.Connection,
                       JSONSendMessage,
                       SentMessageResult.Result,
                       JSONSendMessage.CancellationToken
                   )
               );

        #endregion


        #region NotifyBinaryRequestMessageSent  (BinaryRequestMessage,       SentMessageResult)

        public Task NotifyBinaryRequestMessageSent(OCPP_BinaryRequestMessage  BinaryRequestMessage,
                                                   SentMessageResult          SentMessageResult)

            => LogEvent(
                   OnBinaryRequestMessageSent,
                   loggingDelegate => loggingDelegate.Invoke(
                       Now,
                       this,
                       SentMessageResult.Connection,
                       BinaryRequestMessage,
                       SentMessageResult.Result,
                       BinaryRequestMessage.CancellationToken
                   )
               );

        #endregion

        #region NotifyBinaryResponseMessageSent (BinaryResponseMessage,      SentMessageResult)


        public Task NotifyBinaryResponseMessageSent(OCPP_BinaryResponseMessage  BinaryResponseMessage,
                                                    SentMessageResult           SentMessageResult)

            => LogEvent(
                   OnBinaryResponseMessageSent,
                   loggingDelegate => loggingDelegate.Invoke(
                       Now,
                       this,
                       SentMessageResult.Connection,
                       BinaryResponseMessage,
                       SentMessageResult.Result,
                       BinaryResponseMessage.CancellationToken
                   )
               );

        #endregion

        #region NotifyBinaryRequestErrorSent    (BinaryRequestErrorMessage,  SentMessageResult)

        public Task NotifyBinaryRequestErrorSent(OCPP_BinaryRequestErrorMessage  BinaryRequestErrorMessage,
                                                 SentMessageResult               SentMessageResult)

            => LogEvent(
                   OnBinaryRequestErrorMessageSent,
                   loggingDelegate => loggingDelegate.Invoke(
                       Now,
                       this,
                       SentMessageResult.Connection,
                       BinaryRequestErrorMessage,
                       SentMessageResult.Result,
                       BinaryRequestErrorMessage.CancellationToken
                   )
               );

        #endregion

        #region NotifyBinaryResponseErrorSent   (BinaryResponseErrorMessage, SentMessageResult)

        public Task NotifyBinaryResponseErrorSent(OCPP_BinaryResponseErrorMessage  BinaryResponseErrorMessage,
                                                  SentMessageResult                SentMessageResult)

            => LogEvent(
                   OnBinaryResponseErrorMessageSent,
                   loggingDelegate => loggingDelegate.Invoke(
                       Now,
                       this,
                       SentMessageResult.Connection,
                       BinaryResponseErrorMessage,
                       SentMessageResult.Result,
                       BinaryResponseErrorMessage.CancellationToken
                   )
               );

        #endregion

        #region NotifyBinarySendMessageSent     (BinaryResponseErrorMessage, SentMessageResult)

        public Task NotifyBinarySendMessageSent(OCPP_BinarySendMessage  BinarySendMessage,
                                                SentMessageResult       SentMessageResult)

            => LogEvent(
                   OnBinarySendMessageSent,
                   loggingDelegate => loggingDelegate.Invoke(
                       Now,
                       this,
                       SentMessageResult.Connection,
                       BinarySendMessage,
                       SentMessageResult.Result,
                       BinarySendMessage.CancellationToken
                   )
               );

        #endregion


        public JObject ToJSON()
        {

            var json = JSONObject.Create(

                           //new JProperty("anycastIds",   new JArray(AnycastIds.Select(networkingNodeId => networkingNodeId.ToString())))

                       );

            return json;

        }


        #region (private) LogEvent(Logger, LogHandler, ...)

        private Task LogEvent<TDelegate>(TDelegate?                                         Logger,
                                         Func<TDelegate, Task>                              LogHandler,
                                         [CallerArgumentExpression(nameof(Logger))] String  EventName     = "",
                                         [CallerMemberName()]                       String  OCPPCommand   = "")

            where TDelegate : Delegate

            => parentNetworkingNode.LogEvent(
                   nameof(OCPPWebSocketAdapterOUT),
                   Logger,
                   LogHandler,
                   EventName,
                   OCPPCommand
               );

        #endregion

        #region (private) HandleErrors(Caller, ExceptionOccurred)

        private Task HandleErrors(String     Caller,
                                  Exception  ExceptionOccurred)

            => parentNetworkingNode.HandleErrors(
                   nameof(OCPPWebSocketAdapterOUT),
                   Caller,
                   ExceptionOccurred
               );

        #endregion


        #region (override) ToString()

        /// <summary>
        /// Return a text representation of this object.
        /// </summary>
        public override String ToString()

            => parentNetworkingNode.Id.ToString();

        #endregion

    }

}
