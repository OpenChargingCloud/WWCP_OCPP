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

using System.Reflection;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;
using org.GraphDefined.Vanaheimr.Hermod.Messaging;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.WebSockets;

using cloud.charging.open.protocols.OCPP.WebSockets;
using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPP.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.NetworkingNode
{

    #region Delegates

    #region OnAnyJSONRequestFilter(ed)Delegate

    /// <summary>
    /// A delegate called whenever any JSON request should be forwarded or filtered.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="Request">The JSON request.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task<RequestForwardingDecision>

        OnAnyJSONRequestFilterDelegate(DateTimeOffset            Timestamp,
                                       IEventSender              Sender,
                                       IMessageConnection        Connection,
                                       OCPP_JSONRequestMessage   Request,
                                       CancellationToken         CancellationToken);


    /// <summary>
    /// A delegate called whenever any JSON request was forwarded or filtered.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="Request">The JSON request.</param>
    /// <param name="ForwardingDecision">The forwarding decision.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task

        OnAnyJSONRequestFilteredDelegate(DateTimeOffset            Timestamp,
                                         IEventSender              Sender,
                                         IMessageConnection        Connection,
                                         OCPP_JSONRequestMessage   Request,
                                         RequestForwardingDecision        ForwardingDecision,
                                         CancellationToken         CancellationToken);

    #endregion

    #region OnAnyBinaryRequestFilter(ed)Delegate

    /// <summary>
    /// A delegate called whenever any binary request should be forwarded or filtered.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="Request">The binary request.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task<RequestForwardingDecision>

        OnAnyBinaryRequestFilterDelegate(DateTimeOffset              Timestamp,
                                         IEventSender                Sender,
                                         IMessageConnection          Connection,
                                         OCPP_BinaryRequestMessage   Request,
                                         CancellationToken           CancellationToken);


    /// <summary>
    /// A delegate called whenever any binary request was forwarded or filtered.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="Request">The binary request.</param>
    /// <param name="ForwardingDecision">The forwarding decision.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task

        OnAnyBinaryRequestFilteredDelegate(DateTimeOffset              Timestamp,
                                           IEventSender                Sender,
                                           IMessageConnection          Connection,
                                           OCPP_BinaryRequestMessage   Request,
                                           RequestForwardingDecision          ForwardingDecision,
                                           CancellationToken           CancellationToken);

    #endregion


    #region OnAnyJSONResponseFilter(ed)Delegate

    /// <summary>
    /// A delegate called whenever any JSON response should be forwarded or filtered.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the response.</param>
    /// <param name="Connection">The connection of the response.</param>
    /// <param name="Response">The JSON response.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task<RequestForwardingDecision>

        OnAnyJSONResponseFilterDelegate(DateTimeOffset             Timestamp,
                                        IEventSender               Sender,
                                        IMessageConnection         Connection,
                                        OCPP_JSONResponseMessage   Response,
                                        CancellationToken          CancellationToken);


    /// <summary>
    /// A delegate called whenever any JSON response was forwarded or filtered.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the response.</param>
    /// <param name="Connection">The connection of the response.</param>
    /// <param name="Response">The JSON response.</param>
    /// <param name="ForwardingDecision">The forwarding decision.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task

        OnAnyJSONResponseFilteredDelegate(DateTimeOffset            Timestamp,
                                         IEventSender              Sender,
                                         IMessageConnection        Connection,
                                         OCPP_JSONResponseMessage   Response,
                                         RequestForwardingDecision        ForwardingDecision,
                                         CancellationToken         CancellationToken);

    #endregion

    #region OnAnyBinaryResponseFilter(ed)Delegate

    /// <summary>
    /// A delegate called whenever any binary response should be forwarded or filtered.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the response.</param>
    /// <param name="Connection">The connection of the response.</param>
    /// <param name="Response">The binary response.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task<RequestForwardingDecision>

        OnAnyBinaryResponseFilterDelegate(DateTimeOffset              Timestamp,
                                         IEventSender                Sender,
                                         IMessageConnection          Connection,
                                         OCPP_BinaryResponseMessage   Response,
                                         CancellationToken           CancellationToken);


    /// <summary>
    /// A delegate called whenever any binary response was forwarded or filtered.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the response.</param>
    /// <param name="Connection">The connection of the response.</param>
    /// <param name="Response">The binary response.</param>
    /// <param name="ForwardingDecision">The forwarding decision.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task

        OnAnyBinaryResponseFilteredDelegate(DateTimeOffset              Timestamp,
                                           IEventSender                Sender,
                                           IMessageConnection          Connection,
                                           OCPP_BinaryResponseMessage   Response,
                                           RequestForwardingDecision          ForwardingDecision,
                                           CancellationToken           CancellationToken);

    #endregion



    #region OnAnyJSONSendMessageFilter(ed)Delegate

    /// <summary>
    /// A delegate called whenever any JSON SendMessage should be forwarded or filtered.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="SendMessage">The JSON SendMessage.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task<MessageForwardingDecision>

        OnAnyJSONSendMessageFilterDelegate(DateTimeOffset         Timestamp,
                                           IEventSender           Sender,
                                           IMessageConnection     Connection,
                                           OCPP_JSONSendMessage   SendMessage,
                                           CancellationToken      CancellationToken);


    /// <summary>
    /// A delegate called whenever any JSON SendMessage was forwarded or filtered.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="SendMessage">The JSON SendMessage.</param>
    /// <param name="ForwardingDecision">The forwarding decision.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task

        OnAnyJSONSendMessageFilteredDelegate(DateTimeOffset              Timestamp,
                                             IEventSender                Sender,
                                             IMessageConnection          Connection,
                                             OCPP_JSONSendMessage        SendMessage,
                                             MessageForwardingDecision   ForwardingDecision,
                                             CancellationToken           CancellationToken);

    #endregion

    #region OnAnyBinarySendMessageFilter(ed)Delegate

    /// <summary>
    /// A delegate called whenever any binary SendMessage should be forwarded or filtered.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="SendMessage">The binary SendMessage.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task<MessageForwardingDecision>

        OnAnyBinarySendMessageFilterDelegate(DateTimeOffset           Timestamp,
                                             IEventSender             Sender,
                                             IMessageConnection       Connection,
                                             OCPP_BinarySendMessage   SendMessage,
                                             CancellationToken        CancellationToken);


    /// <summary>
    /// A delegate called whenever any binary SendMessage was forwarded or filtered.
    /// </summary>
    /// <param name="Timestamp">The logging timestamp.</param>
    /// <param name="Sender">The sender of the request.</param>
    /// <param name="Connection">The connection of the request.</param>
    /// <param name="SendMessage">The binary SendMessage.</param>
    /// <param name="ForwardingDecision">The forwarding decision.</param>
    /// <param name="CancellationToken">An optional cancellation token.</param>
    public delegate Task

        OnAnyBinarySendMessageFilteredDelegate(DateTimeOffset              Timestamp,
                                               IEventSender                Sender,
                                               IMessageConnection          Connection,
                                               OCPP_BinarySendMessage      SendMessage,
                                               MessageForwardingDecision   ForwardingDecision,
                                               CancellationToken           CancellationToken);

    #endregion

    #endregion


    /// <summary>
    /// The OCPP adapter for forwarding messages.
    /// </summary>
    public partial class OCPPWebSocketAdapterFORWARD
    {

        #region Data

        private   readonly  INetworkingNode                                 parentNetworkingNode;

        private   readonly  HashSet<SignaturePolicy>                        forwardingSignaturePolicies         = [];

        protected readonly  Dictionary<String, MethodInfo>                  forwardingMessageProcessorsLookup   = [];

        protected readonly  ConcurrentDictionary<Request_Id, ResponseInfo>  expectedResponses                   = [];

        /// <summary>
        /// An answer this node forwarded: the request id it came under, the
        /// networking node that sent it, and until when it is remembered.
        /// </summary>
        protected readonly record struct ForwardedResponse(Request_Id         RequestId,
                                                           NetworkingNode_Id  AnsweredBy,
                                                           DateTimeOffset     KeptUntil);

        /// <summary>
        /// The answers this node forwarded, by the networking node each went to and
        /// the request id it went under: where a response error about one goes on to.
        /// </summary>
        protected readonly  ConcurrentDictionary<(NetworkingNode_Id SentTo, Request_Id SentUnder), ForwardedResponse>  forwardedResponses  = [];

        private             DateTimeOffset                                  forwardedResponsesCleanedUp;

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
        /// What time it is by a clock that nobody sets: timeouts are measured by it.
        /// </summary>
        public DateTimeOffset SteadyNow
            => parentNetworkingNode.Clock.SteadyNow();

        public ForwardingDecisions         DefaultForwardingDecision    { get; set; } = ForwardingDecisions.DROP;

        public HashSet<NetworkingNode_Id>  AnycastIdsAllowed            { get; }      = [];

        public HashSet<NetworkingNode_Id>  AnycastIdsDenied             { get; }      = [];

        /// <summary>
        /// Whether to forward responses, that have no 'known requests ids' entry.
        /// This might occur in high-available systems, when the request was not forwarded by this node.
        /// </summary>
        public Boolean                     ForwardUnknownResponses      { get; set; }


        #region ForwardingSignaturePolicy/-ies

        /// <summary>
        /// The enumeration of all signature policies.
        /// </summary>
        public IEnumerable<SignaturePolicy>  ForwardingSignaturePolicies
            => forwardingSignaturePolicies;

        /// <summary>
        /// The currently active signature policy.
        /// </summary>
        public SignaturePolicy               ForwardingSignaturePolicy
            => forwardingSignaturePolicies.First();

        #endregion

        #endregion

        #region Counters

        /// <summary>
        /// A counter for forwarded messages.
        /// </summary>
        public UInt64 ForwardedMessages
            => (UInt64) forwardedMessages;

        private Int64 forwardedMessages;


        /// <summary>
        /// A counter for replaced messages.
        /// </summary>
        public UInt64 ReplacedMessages
            => (UInt64) replacedMessages;

        private Int64 replacedMessages;


        /// <summary>
        /// A counter for rejected messages.
        /// </summary>
        public UInt64 RejectedMessages
            => (UInt64) rejectedMessages;

        private Int64 rejectedMessages;


        /// <summary>
        /// A counter for dropped messages.
        /// </summary>
        public UInt64 DroppedMessages
            => (UInt64) droppedMessages;

        private Int64 droppedMessages;

        #endregion

        #region Events

        public event OnAnyJSONRequestFilterDelegate?          OnAnyJSONRequestFilter;
        public event OnAnyJSONRequestFilteredDelegate?        OnAnyJSONRequestFiltered;

        public event OnAnyBinaryRequestFilterDelegate?        OnAnyBinaryRequestFilter;
        public event OnAnyBinaryRequestFilteredDelegate?      OnAnyBinaryRequestFiltered;


        public event OnAnyJSONResponseFilterDelegate?         OnAnyJSONResponseFilter;
        public event OnAnyJSONResponseFilteredDelegate?       OnAnyJSONResponseFiltered;

        public event OnAnyBinaryResponseFilterDelegate?       OnAnyBinaryResponseFilter;
        public event OnAnyBinaryResponseFilteredDelegate?     OnAnyBinaryResponseFiltered;


        public event OnAnyJSONSendMessageFilterDelegate?      OnAnyJSONSendMessageFilter;
        public event OnAnyJSONSendMessageFilteredDelegate?    OnAnyJSONSendMessageFiltered;

        public event OnAnyBinarySendMessageFilterDelegate?    OnAnyBinarySendMessageFilter;
        public event OnAnyBinarySendMessageFilteredDelegate?  OnAnyBinarySendMessageFiltered;

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new OCPP adapter for forwarding messages.
        /// </summary>
        /// <param name="NetworkingNode">The parent networking node.</param>
        /// <param name="ForwardingSignaturePolicy">An optional signature policy when forwarding OCPP messages.</param>
        /// <param name="DefaultForwardingDecision">The default forwarding decision.</param>
        /// <param name="ForwardUnknownResponses">Whether to forward responses, that have no 'known requests ids' entry.</param>
        public OCPPWebSocketAdapterFORWARD(INetworkingNode       NetworkingNode,
                                           SignaturePolicy?      ForwardingSignaturePolicy   = null,
                                           ForwardingDecisions?  DefaultForwardingDecision   = ForwardingDecisions.DROP,
                                           Boolean               ForwardUnknownResponses     = false)
        {

            this.parentNetworkingNode       = NetworkingNode;
            this.DefaultForwardingDecision  = DefaultForwardingDecision    ?? ForwardingDecisions.DROP;
            this.ForwardUnknownResponses    = ForwardUnknownResponses;

            this.forwardingSignaturePolicies.Add((ForwardingSignaturePolicy ?? new SignaturePolicy()).BindTo(NetworkingNode.Id, cloud.charging.open.protocols.OCPPv2_1.Version.WebSocketSubProtocolId));

            this.forwardedSignatures        = new SignaturesOfForwardedMessages(
                                                  () => forwardingSignaturePolicies,
                                                  OCPPMessagesAsCBOR.Of,
                                                  "https://open.charging.cloud/context/ocpp/v2.1/"
                                              );

            // A COSE signature signs the CBOR of a message, which its class writes.
            foreach (var forwardingSignaturePolicy in forwardingSignaturePolicies)
                forwardingSignaturePolicy.CBORPayloadOf ??= forwardedSignatures.PayloadForCOSE;

            #region Reflect "Forward_XXX" messages and wire them...

            foreach (var methodInfo in typeof(OCPPWebSocketAdapterFORWARD).
                                           GetMethods(BindingFlags.Public | BindingFlags.Instance).
                                                Where(method => method.Name.StartsWith("Forward_")))
            {

                var processorName = methodInfo.Name[8..];

                if (forwardingMessageProcessorsLookup.ContainsKey(processorName))
                    throw new ArgumentException("Duplicate processor name: " + processorName);

                var parameterInfos = methodInfo.GetParameters();

                if (parameterInfos.Length == 4)
                    forwardingMessageProcessorsLookup.Add(
                        processorName,
                        methodInfo
                    );

            }

            #endregion

        }

        #endregion


        #region ProcessJSONRequestMessage         (JSONRequestMessage,         WebSocketConnection)

        public async Task ProcessJSONRequestMessage(OCPP_JSONRequestMessage  JSONRequestMessage,
                                                    IMessageConnection       WebSocketConnection)
        {

            if (AnycastIdsAllowed.Count > 0 && !AnycastIdsAllowed.Contains(JSONRequestMessage.Destination.Next))
                return;

            if (AnycastIdsDenied. Count > 0 &&  AnycastIdsDenied. Contains(JSONRequestMessage.Destination.Next))
                return;


            #region Do we have a general filter rule for any JSON request?

            RequestForwardingDecision? forwardingDecision = null;

            var requestFilter = OnAnyJSONRequestFilter;
            if (requestFilter is not null)
            {
                try
                {

                    var results = await Task.WhenAll(
                                            requestFilter.GetInvocationList().
                                                OfType<OnAnyJSONRequestFilterDelegate>().
                                                Select(filterDelegate => filterDelegate.Invoke(
                                                                             Now,
                                                                             parentNetworkingNode,
                                                                             WebSocketConnection,
                                                                             JSONRequestMessage,
                                                                             JSONRequestMessage.CancellationToken
                                                                         ))
                                        );

                    //ToDo: Find a good result!
                    forwardingDecision = WithItsRejectResponseGiven(results.First());

                }
                catch (Exception e)
                {
                    await HandleErrors(
                              nameof(OnAnyJSONRequestFilter),
                              e
                          );
                }
            }

            #endregion

            if (forwardingDecision is null ||
                forwardingDecision.Result == ForwardingDecisions.NEXT)
            {

                #region A filter rule for the OCPP action was found...

                if (forwardingMessageProcessorsLookup.TryGetValue(JSONRequestMessage.Action, out var methodInfo))
                {

                    var resultTask = methodInfo.Invoke(
                                         this,
                                         [
                                             JSONRequestMessage,
                                             null,
                                             WebSocketConnection,
                                             JSONRequestMessage.CancellationToken
                                         ]
                                     );

                    if (resultTask is Task<RequestForwardingDecision> forwardingDecisionTask)
                        forwardingDecision = await forwardingDecisionTask;

                    else
                        DebugX.Log($"Invalid result type for a '{JSONRequestMessage.Action}' JSON request message handler within {nameof(OCPPWebSocketAdapterFORWARD)}!");

                }

                #endregion

                #region ...or the default decision

                // No processor of its own: the default decision below says what happens,
                // as for a binary request and in OCPP 1.6. A refusal used to go to whoever
                // asked first, and the request on all the same when the default is FORWARD:
                // the asker took the refusal for the answer, and the real one after it found
                // nobody waiting. So for SyncNetworkTime, TestTimeServer, QueryDNS,
                // GetDNSSubscriptions, TestDNSPush, NotifyNetworkTimeResult and
                // NotifyDNSPushTestResult through a local controller.
                else
                    DebugX.Log($"Undefined '{JSONRequestMessage.Action}' JSON request message handler within {nameof(OCPPWebSocketAdapterFORWARD)}, the default decision {DefaultForwardingDecision} applies!");

                #endregion

            }


            // Left to what comes next and nothing came - no processor of its own, or one
            // that left it as well -: the default decision. It used to stay NEXT, which none
            // of the branches below takes, and the request went nowhere without a word.
            if (forwardingDecision is null || forwardingDecision.Result == ForwardingDecisions.NEXT)
                forwardingDecision = new RequestForwardingDecision(DefaultForwardingDecision);


            #region Does the forwarding signature policy let it pass?

            // Asked of what goes on only: before anybody is told what was decided, and before
            // it is counted, as a refusal is a decision as well.
            ForwardedJSONRequest? asReceived = null;

            if (forwardingDecision.Result is ForwardingDecisions.FORWARD or ForwardingDecisions.REPLACE)
            {

                asReceived = new ForwardedJSONRequest(
                                 JSONRequestMessage,
                                 forwardedSignatures.RequestContext(JSONRequestMessage.Action)
                             );

                if (RefusalOf(asReceived, forwardingDecision) is SignaturesOfForwardedMessages.Refusal refusal)
                    forwardingDecision = RefusedRequest(refusal);

            }

            #endregion

            #region Send OnAnyJSONRequestFiltered event

            await LogEvent(
                      OnAnyJSONRequestFiltered,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          WebSocketConnection,
                          JSONRequestMessage,
                          forwardingDecision,
                          JSONRequestMessage.CancellationToken
                      )
                  );

            #endregion


            #region FORWARD

            if (forwardingDecision.Result == ForwardingDecisions.FORWARD)
            {

                Interlocked.Increment(ref forwardedMessages);

                var newJSONRequestMessage = JSONRequestMessage.AppendToNetworkPath(parentNetworkingNode.Id);

                if (forwardingDecision.NewDestination is not null)
                    newJSONRequestMessage = newJSONRequestMessage.ChangeNetworking(forwardingDecision.NewDestination);

                // Sent on under a request identification of its own: see
                // ForwardUnderAnIdOfItsOwn.
                newJSONRequestMessage = newJSONRequestMessage.ChangeRequestId(
                                            ForwardUnderAnIdOfItsOwn(
                                                newJSONRequestMessage.RequestId,
                                                forwardingDecision.RequestContext,
                                                newJSONRequestMessage.NetworkPath.Source,
                                                newJSONRequestMessage.RequestTimeout,
                                                WebSocketConnection,
                                                forwardingDecision.OnAnswer
                                            )
                                        );

                // The answer finds its way back by it, and the signatures of this node name it.
                if (await SignedOnItsWay(newJSONRequestMessage, asReceived!) is not OCPP_JSONRequestMessage signedJSONRequestMessage)
                    return;

                newJSONRequestMessage = signedJSONRequestMessage;

                await ForwardInTurn(
                          newJSONRequestMessage.RequestId,
                          newJSONRequestMessage.Destination,
                          newJSONRequestMessage.NetworkPath,
                          newJSONRequestMessage.RequestTimeout,
                          newJSONRequestMessage.CancellationToken,
                          () => parentNetworkingNode.OCPP.OUT.SendJSONRequest(
                                    newJSONRequestMessage,
                                    forwardingDecision.SentMessageLogger
                                ),
                          forwardingDecision.SentMessageLogger,
                          sentMessageResult => HandleErrorsAndSendRequestError(
                                                   "FORWARD",
                                                   JSONRequestMessage,
                                                   ResultCode.NetworkError,
                                                   $"Failed to forward OCPP JSON request message '{JSONRequestMessage.RequestId}' to '{newJSONRequestMessage.Destination}': '{sentMessageResult}'!"
                                               )
                      );
            }

            #endregion

            #region REPLACE

            // One decision, one branch: FORWARD, REPLACE, REJECT and DROP exclude each
            // other. REPLACE used to start a chain of its own, so a forwarded request
            // fell through to DROP and was counted as dropped as well.
            else if (forwardingDecision.Result == ForwardingDecisions.REPLACE)
            {

                Interlocked.Increment(ref replacedMessages);

                var newJSONRequestMessage = forwardingDecision.NewJSONRequest is null
                                                ? JSONRequestMessage.AppendToNetworkPath(parentNetworkingNode.Id)
                                                : new OCPP_JSONRequestMessage(
                                                      JSONRequestMessage.RequestTimestamp,
                                                      JSONRequestMessage.EventTrackingId,
                                                      JSONRequestMessage.NetworkingMode,
                                                      forwardingDecision.NewDestination ?? JSONRequestMessage.Destination,
                                                      JSONRequestMessage.NetworkPath.Append(parentNetworkingNode.Id),
                                                      JSONRequestMessage.RequestId,
                                                      forwardingDecision.NewAction        ?? JSONRequestMessage.Action,
                                                      forwardingDecision.NewJSONRequest, // <-- !!!
                                                      JSONRequestMessage.RequestTimeout,
                                                      JSONRequestMessage.ErrorMessage,
                                                      JSONRequestMessage.CancellationToken
                                                  );

                // Sent on under a request identification of its own: see
                // ForwardUnderAnIdOfItsOwn.
                newJSONRequestMessage = newJSONRequestMessage.ChangeRequestId(
                                            ForwardUnderAnIdOfItsOwn(
                                                newJSONRequestMessage.RequestId,
                                                forwardingDecision.RequestContext,
                                                newJSONRequestMessage.NetworkPath.Source,
                                                newJSONRequestMessage.RequestTimeout,
                                                WebSocketConnection
                                            )
                                        );

                // The answer finds its way back by it, and the signatures of this node name it.
                if (await SignedOnItsWay(newJSONRequestMessage, asReceived!) is not OCPP_JSONRequestMessage signedJSONRequestMessage)
                    return;

                newJSONRequestMessage = signedJSONRequestMessage;

                await ForwardInTurn(
                          newJSONRequestMessage.RequestId,
                          newJSONRequestMessage.Destination,
                          newJSONRequestMessage.NetworkPath,
                          newJSONRequestMessage.RequestTimeout,
                          newJSONRequestMessage.CancellationToken,
                          () => parentNetworkingNode.OCPP.OUT.SendJSONRequest(
                                    newJSONRequestMessage,
                                    forwardingDecision.SentMessageLogger
                                ),
                          forwardingDecision.SentMessageLogger
                      );

            }

            #endregion

            #region REJECT

            // With a reject response or without one: the asker is told. Without one - a
            // filter's plain REJECT, or a request this node could not read - it used to be
            // dropped without a word, and the asker waited out its whole timeout.
            else if (forwardingDecision.Result == ForwardingDecisions.REJECT)
            {

                Interlocked.Increment(ref rejectedMessages);

                // What a filter gave as the answer is the answer, under the request's
                // identification. It was never sent: every REJECT went as a request error,
                // and the response the filter had made was thrown away.
                if (forwardingDecision.RejectResponseGiven &&
                    forwardingDecision.JSONRejectResponse is JObject rejectResponse)
                    await parentNetworkingNode.OCPP.OUT.SendJSONResponse(
                              new OCPP_JSONResponseMessage(
                                  Now,
                                  JSONRequestMessage.EventTrackingId,
                                  NetworkingMode.Unknown,
                                  SourceRouting.To  (JSONRequestMessage.NetworkPath.Source),
                                  NetworkPath.  From(parentNetworkingNode.Id),
                                  JSONRequestMessage.RequestId,
                                  rejectResponse,
                                  JSONRequestMessage.CancellationToken
                              ),
                              WebSocketConnection
                          );

                else
                    await parentNetworkingNode.OCPP.OUT.SendJSONRequestError(
                              new OCPP_JSONRequestErrorMessage(
                                  Now,
                                  JSONRequestMessage.EventTrackingId,
                                  NetworkingMode.Unknown,
                                  SourceRouting.To  (JSONRequestMessage.NetworkPath.Source),
                                  NetworkPath.  From(parentNetworkingNode.Id),
                                  JSONRequestMessage.RequestId,
                                  forwardingDecision.RejectCode,
                                  forwardingDecision.RejectMessage,
                                  forwardingDecision.RejectDetails,
                                  JSONRequestMessage.CancellationToken
                              ),
                              WebSocketConnection
                          );

            }

            #endregion

            #region DROP

            else
            {
                // Just ignore the request!
                Interlocked.Increment(ref droppedMessages);
            }

            #endregion

        }

        #endregion

        #region ProcessJSONResponseMessage        (JSONResponseMessage,        WebSocketConnection)

        public async Task ProcessJSONResponseMessage(OCPP_JSONResponseMessage  JSONResponseMessage,
                                                     IMessageConnection        WebSocketConnection)
        {

            EndTurnOf(JSONResponseMessage.RequestId);

            #region Do we have a general filter rule for any JSON response?

            RequestForwardingDecision? forwardingDecision = null;

            var responseFilter = OnAnyJSONResponseFilter;
            if (responseFilter is not null)
            {
                try
                {

                    var results = await Task.WhenAll(
                                            responseFilter.GetInvocationList().
                                                OfType<OnAnyJSONResponseFilterDelegate>().
                                                Select(filterDelegate => filterDelegate.Invoke(
                                                                             Now,
                                                                             parentNetworkingNode,
                                                                             WebSocketConnection,
                                                                             JSONResponseMessage,
                                                                             JSONResponseMessage.CancellationToken
                                                                         ))
                                        );

                    //ToDo: Find a good result!
                    forwardingDecision = results.First();

                }
                catch (Exception e)
                {
                    await HandleErrors(
                              nameof(OnAnyJSONResponseFilter),
                              e
                          );
                }
            }

            #endregion


            if (forwardingDecision is null)
            {

                if (expectedResponses.TryRemove(JSONResponseMessage.RequestId, out var responseInfo))
                {

                    if (responseInfo.Timeout >= SteadyNow)
                    {

                        // What this node asked itself on behalf of another is no forwarded message.
                        SignaturesOfForwardedMessages.Refusal? refusal = null;
                        var passing = JSONResponseMessage;

                        if (!responseInfo.KeepAnswer &&
                             TryPass(JSONResponseMessage, responseInfo, out var signed, out refusal))
                            passing = signed;

                        // Before it goes on, and what does not pass is no answer to anybody.
                        if (await AnsweredHere(responseInfo, refusal is null ? JSONResponseMessage.Payload : null))
                            return;

                        if (refusal is not null)
                        {
                            await Refuse(responseInfo, refusal);
                            return;
                        }

                        // Before it goes: whoever asked may answer at once that it
                        // cannot read it.
                        RememberForwardedResponse(
                            responseInfo.SourceNodeId,
                            responseInfo.RequestId,
                            JSONResponseMessage.NetworkPath.Source,
                            JSONResponseMessage.RequestId
                        );

                        await parentNetworkingNode.OCPP.OUT.SendJSONResponse(
                                  passing.ChangeRequestId(responseInfo.RequestId).ChangeNetworking(
                                      // To whoever asked, whatever the answer names: it is not the answerer's to choose.
                                      SourceRouting.To(responseInfo.SourceNodeId),
                                      JSONResponseMessage.NetworkPath.Append(parentNetworkingNode.Id)
                                  ),
                                  responseInfo.CameOver
                              );

                    }
                    else
                        await HandleErrors(
                            nameof(ProcessJSONResponseMessage),
                            $"Received a too late JSON response message for request id '{JSONResponseMessage.RequestId}' from '{WebSocketConnection.RemoteSocket}'!"
                        );

                }
                else if (ForwardUnknownResponses)
                {


                    // Without its request nobody can say what it answers: it is verified as far
                    // as that goes, and never signed.
                    if (TryPass(JSONResponseMessage, null, out var passing, out var refusal))
                        await parentNetworkingNode.OCPP.OUT.SendJSONResponse(
                                  passing.AppendToNetworkPath(parentNetworkingNode.Id)
                              );

                    else
                        await HandleErrors(
                            nameof(ProcessJSONResponseMessage),
                            $"The JSON response message for the unknown request id '{JSONResponseMessage.RequestId}' was not forwarded: {refusal.Reason}"
                        );


                }
                else
                    await HandleErrors(
                        nameof(ProcessJSONResponseMessage),
                        $"Received a JSON response message for an unknown request id '{JSONResponseMessage.RequestId}' from '{WebSocketConnection.RemoteSocket}'!"
                    );

            }

            #region FORWARD

            if (forwardingDecision?.Result == ForwardingDecisions.FORWARD)
            {



            }

            #endregion

        }

        #endregion

        #region ProcessJSONRequestErrorMessage    (JSONRequestErrorMessage,    WebSocketConnection)

        public async Task ProcessJSONRequestErrorMessage(OCPP_JSONRequestErrorMessage  JSONRequestErrorMessage,
                                                         IMessageConnection            WebSocketConnection)
        {

            EndTurnOf(JSONRequestErrorMessage.RequestId);

            if (expectedResponses.TryRemove(JSONRequestErrorMessage.RequestId, out var responseInfo))
            {

                // In time: sent on to whoever asked, under the request
                // identification it asked with - as an answer is.
                if (responseInfo.Timeout >= SteadyNow)
                {

                    if (await AnsweredHere(responseInfo, null))
                        return;

                    await parentNetworkingNode.OCPP.OUT.SendJSONRequestError(
                              JSONRequestErrorMessage.ChangeRequestId(responseInfo.RequestId).ChangeNetworking(
                                  // To whoever asked, whatever the answer names: it is not the answerer's to choose.
                                  SourceRouting.To(responseInfo.SourceNodeId),
                                  JSONRequestErrorMessage.NetworkPath.Append(parentNetworkingNode.Id)
                              ),
                              responseInfo.CameOver
                          );

                }
                else
                    DebugX.Log($"Received a too late JSON request error message for request id '{JSONRequestErrorMessage.RequestId}' from '{WebSocketConnection.RemoteSocket}'!");

            }
            else
                DebugX.Log($"Received a JSON request error message for an unknown request id '{JSONRequestErrorMessage.RequestId}' from '{WebSocketConnection.RemoteSocket}'!");

        }

        #endregion

        #region ProcessJSONResponseErrorMessage   (JSONResponseErrorMessage,   WebSocketConnection)

        /// <summary>
        /// A response error about an answer this node forwarded goes on to whoever
        /// answered, under the request id it answered.
        /// </summary>
        /// <remarks>
        /// <para>
        /// A response error - a CALLRESULTERROR in OCPP 2.1 - goes from whoever asked to
        /// whoever answered: it is "sent back on receipt of a CALLRESULT that contains
        /// errors", under the id of that CALLRESULT (OCPP 2.1 Edition 2, Part 4, 4.2.3 and
        /// 4.1.4). Here that id is the one this node sent the answer on under, which is the
        /// asker's own; whoever answered knows the request by the id this node forwarded
        /// it under.
        /// </para>
        /// <para>
        /// It used to go the other way, to whoever had asked a request this node still
        /// waited for an answer to, as if it were that answer.
        /// </para>
        /// </remarks>
        public async Task ProcessJSONResponseErrorMessage(OCPP_JSONResponseErrorMessage  JSONResponseErrorMessage,
                                                          IMessageConnection             WebSocketConnection)
        {

            if (TryTakeForwardedResponse(JSONResponseErrorMessage.NetworkPath.Source,
                                         JSONResponseErrorMessage.RequestId,
                                         out var forwardedResponse))
            {

                await parentNetworkingNode.OCPP.OUT.SendJSONResponseError(
                          JSONResponseErrorMessage.ChangeRequestId(forwardedResponse.RequestId).ChangeNetworking(
                              // To whoever answered, whatever the error names: it is not the asker's to choose.
                              SourceRouting.To(forwardedResponse.AnsweredBy),
                              JSONResponseErrorMessage.NetworkPath.Append(parentNetworkingNode.Id)
                          )
                      );

            }

            else if (ForwardUnknownResponses)
            {

                await parentNetworkingNode.OCPP.OUT.SendJSONResponseError(
                          JSONResponseErrorMessage.ChangeNetworking(
                              JSONResponseErrorMessage.Destination,
                              JSONResponseErrorMessage.NetworkPath.Append(parentNetworkingNode.Id)
                          )
                      );

            }

            else
                DebugX.Log($"Received a JSON response error message for request id '{JSONResponseErrorMessage.RequestId}' from '{WebSocketConnection.RemoteSocket}', about no answer this node forwarded, or about one forwarded too long ago!");

        }

        #endregion

        #region ProcessJSONSendMessage            (JSONSendMessage,            WebSocketConnection)

        public async Task ProcessJSONSendMessage(OCPP_JSONSendMessage  JSONSendMessage,
                                                 IMessageConnection    WebSocketConnection)
        {

            if (AnycastIdsAllowed.Count > 0 && !AnycastIdsAllowed.Contains(JSONSendMessage.Destination.Next))
                return;

            if (AnycastIdsDenied. Count > 0 &&  AnycastIdsDenied. Contains(JSONSendMessage.Destination.Next))
                return;


            #region Do we have a general filter rule for any JSON request?

            MessageForwardingDecision? forwardingDecision = null;

            var requestFilter = OnAnyJSONSendMessageFilter;
            if (requestFilter is not null)
            {
                try
                {

                    var results = await Task.WhenAll(
                                            requestFilter.GetInvocationList().
                                                OfType<OnAnyJSONSendMessageFilterDelegate>().
                                                Select(filterDelegate => filterDelegate.Invoke(
                                                                             Now,
                                                                             parentNetworkingNode,
                                                                             WebSocketConnection,
                                                                             JSONSendMessage,
                                                                             JSONSendMessage.CancellationToken
                                                                         ))
                                        );

                    //ToDo: Find a good result!
                    forwardingDecision = results.First();

                }
                catch (Exception e)
                {
                    await HandleErrors(
                              nameof(OnAnyJSONSendMessageFilter),
                              e
                          );
                }
            }

            #endregion

            if (forwardingDecision is null ||
                forwardingDecision.Result == ForwardingDecisions.NEXT)
            {

                #region A filter rule for the OCPP action was found...

                if (forwardingMessageProcessorsLookup.TryGetValue(JSONSendMessage.Action, out var methodInfo))
                {

                    var resultTask = methodInfo.Invoke(
                                         this,
                                         [
                                             JSONSendMessage,
                                             null,
                                             WebSocketConnection,
                                             JSONSendMessage.CancellationToken
                                         ]
                                     );

                    if (resultTask is Task<MessageForwardingDecision> forwardingDecisionTask)
                        forwardingDecision = await forwardingDecisionTask;

                    else
                        DebugX.Log($"Received undefined '{JSONSendMessage.Action}' JSON send message handler within {nameof(OCPPWebSocketAdapterFORWARD)}!");

                }

                #endregion

                #region ...or the default decision

                // No processor of its own: the default decision below says what happens.
                // Its sender is not told: "The receiver SHALL NOT respond to a SEND message
                // with a CALLRESULT or CALLERROR message" (OCPP 2.1 Edition 2, Part 4, 4.2.4).
                else
                    DebugX.Log($"Undefined '{JSONSendMessage.Action}' JSON send message handler within {nameof(OCPPWebSocketAdapterFORWARD)}, the default decision {DefaultForwardingDecision} applies!");

                #endregion

            }


            // Left to what comes next and nothing came - no processor of its own, or one
            // that left it as well -: the default decision. It used to stay NEXT, which none
            // of the branches below takes, and the message went nowhere without a word.
            if (forwardingDecision is null || forwardingDecision.Result == ForwardingDecisions.NEXT)
                forwardingDecision = new MessageForwardingDecision(DefaultForwardingDecision);


            #region Does the forwarding signature policy let it pass?

            if (forwardingDecision.Result is ForwardingDecisions.FORWARD or ForwardingDecisions.REPLACE &&
                RefusalOf(JSONSendMessage, forwardingDecision) is SignaturesOfForwardedMessages.Refusal refusal)
                forwardingDecision = RefusedMessage(refusal);

            #endregion

            #region Send OnAnyJSONSendMessageFiltered event

            await LogEvent(
                      OnAnyJSONSendMessageFiltered,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          WebSocketConnection,
                          JSONSendMessage,
                          forwardingDecision,
                          JSONSendMessage.CancellationToken
                      )
                  );

            #endregion


            #region FORWARD

            if (forwardingDecision.Result == ForwardingDecisions.FORWARD)
            {

                var newJSONSendMessage = JSONSendMessage.AppendToNetworkPath(parentNetworkingNode.Id);

                if (forwardingDecision.NewDestination is not null)
                    newJSONSendMessage = newJSONSendMessage.ChangeNetworking(forwardingDecision.NewDestination);

                if (await SignedOnItsWay(newJSONSendMessage) is not OCPP_JSONSendMessage signedJSONSendMessage)
                    return;

                await parentNetworkingNode.OCPP.OUT.SendJSONSendMessage(
                          signedJSONSendMessage,
                          forwardingDecision.SentMessageLogger
                      );

            }

            #endregion

            #region REPLACE

            if (forwardingDecision.Result == ForwardingDecisions.REPLACE)
            {

                var newJSONSendMessage = forwardingDecision.NewJSONRequest is null
                                             ? JSONSendMessage.AppendToNetworkPath(parentNetworkingNode.Id)
                                             : new OCPP_JSONSendMessage(
                                                   JSONSendMessage.MessageTimestamp,
                                                   JSONSendMessage.EventTrackingId,
                                                   JSONSendMessage.NetworkingMode,
                                                   forwardingDecision.NewDestination ?? JSONSendMessage.Destination,
                                                   JSONSendMessage.NetworkPath.Append(parentNetworkingNode.Id),
                                                   JSONSendMessage.MessageId,
                                                   forwardingDecision.NewAction        ?? JSONSendMessage.Action,
                                                   forwardingDecision.NewJSONRequest, // <-- !!!
                                                   //JSONSendMessage.SendTimeout,
                                                   JSONSendMessage.ErrorMessage,
                                                   JSONSendMessage.CancellationToken
                                               );

                if (await SignedOnItsWay(newJSONSendMessage) is not OCPP_JSONSendMessage signedJSONSendMessage)
                    return;

                await parentNetworkingNode.OCPP.OUT.SendJSONSendMessage(
                          signedJSONSendMessage,
                          forwardingDecision.SentMessageLogger
                      );

            }

            #endregion

            #region REJECT

            // A SEND is never answered, not even a rejected one: it goes no further, and
            // why is said in the log only.
            else if (forwardingDecision.Result == ForwardingDecisions.REJECT)
                DebugX.Log($"The JSON send message '{JSONSendMessage.Action}' from '{JSONSendMessage.NetworkPath.Source}' was rejected within {nameof(OCPPWebSocketAdapterFORWARD)}: {forwardingDecision.RejectMessage}");

            #endregion

            #region DROP

            else
            {
                // Just ignore the request!
            }

            #endregion

        }

        #endregion


        #region ProcessBinaryRequestMessage       (BinaryRequestMessage,       WebSocketConnection)

        public async Task ProcessBinaryRequestMessage(OCPP_BinaryRequestMessage  BinaryRequestMessage,
                                                      IMessageConnection         WebSocketConnection)
        {

            if (AnycastIdsAllowed.Count > 0 && !AnycastIdsAllowed.Contains(BinaryRequestMessage.Destination.Next))
                return;

            if (AnycastIdsDenied. Count > 0 &&  AnycastIdsDenied. Contains(BinaryRequestMessage.Destination.Next))
                return;


            #region Do we have a general filter rule for any Binary request?

            RequestForwardingDecision? forwardingDecision = null;

            var requestFilter = OnAnyBinaryRequestFilter;
            if (requestFilter is not null)
            {
                try
                {

                    var results = await Task.WhenAll(
                                            requestFilter.GetInvocationList().
                                                OfType<OnAnyBinaryRequestFilterDelegate>().
                                                Select(filterDelegate => filterDelegate.Invoke(
                                                                             Now,
                                                                             parentNetworkingNode,
                                                                             WebSocketConnection,
                                                                             BinaryRequestMessage,
                                                                             BinaryRequestMessage.CancellationToken
                                                                         ))
                                        );

                    //ToDo: Find a good result!
                    forwardingDecision = WithItsRejectResponseGiven(results.First());

                }
                catch (Exception e)
                {
                    await HandleErrors(
                              nameof(OnAnyBinaryRequestFilter),
                              e
                          );
                }
            }

            #endregion

            if (forwardingDecision is null ||
                forwardingDecision.Result == ForwardingDecisions.NEXT)
            {

                #region A filter rule for the OCPP action was found...

                if (forwardingMessageProcessorsLookup.TryGetValue(BinaryRequestMessage.Action, out var methodInfo))
                {

                    var resultTask = methodInfo.Invoke(
                                         this,
                                         [
                                             null,
                                             BinaryRequestMessage,
                                             WebSocketConnection,
                                             BinaryRequestMessage.CancellationToken
                                         ]
                                     );

                    if (resultTask is Task<RequestForwardingDecision> forwardingDecisionTask)
                        forwardingDecision = await forwardingDecisionTask;

                    else
                        DebugX.Log($"Invalid result type for a '{BinaryRequestMessage.Action}' binary request message handler within {nameof(OCPPWebSocketAdapterFORWARD)}!");

                }

                #endregion

                #region ...or error!

                else
                {

                    DebugX.Log($"Undefined '{BinaryRequestMessage.Action}' binary request message handler within {nameof(OCPPWebSocketAdapterFORWARD)}!");

                    await parentNetworkingNode.OCPP.OUT.SendBinaryRequestError(
                              new OCPP_BinaryRequestErrorMessage(
                                  Now,
                                  EventTracking_Id.New,
                                  NetworkingMode.Unknown,
                                  SourceRouting.Zero,
                                  NetworkPath.Empty,
                                  BinaryRequestMessage.RequestId,
                                  ResultCode.NotImplemented,
                                  $"Received unknown OCPP '{BinaryRequestMessage.Action}' binary request message!",
                                  new JObject(
                                      new JProperty("request", BinaryRequestMessage.ToByteArray().ToBase64())
                                  )
                              )
                          );

                }

                #endregion

            }


            // Left to what comes next and nothing came - no processor of its own, or one
            // that left it as well -: the default decision. It used to stay NEXT, which none
            // of the branches below takes, and the request went nowhere without a word.
            if (forwardingDecision is null || forwardingDecision.Result == ForwardingDecisions.NEXT)
                forwardingDecision = new RequestForwardingDecision(DefaultForwardingDecision);


            #region Does the forwarding signature policy let it pass?

            if (forwardingDecision.Result is ForwardingDecisions.FORWARD or ForwardingDecisions.REPLACE &&
                forwardedSignatures.OfABinaryMessage(
                    forwardedSignatures.RequestContext(forwardingDecision.NewAction ?? BinaryRequestMessage.Action)
                ) is SignaturesOfForwardedMessages.Refusal refusal)
                forwardingDecision = RefusedRequest(refusal);

            #endregion

            #region Send OnAnyBinaryRequestFiltered event

            await LogEvent(
                      OnAnyBinaryRequestFiltered,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          WebSocketConnection,
                          BinaryRequestMessage,
                          forwardingDecision,
                          BinaryRequestMessage.CancellationToken
                      )
                  );

            #endregion


            #region FORWARD

            if (forwardingDecision.Result == ForwardingDecisions.FORWARD)
            {

                Interlocked.Increment(ref forwardedMessages);

                var newBinaryRequestMessage = BinaryRequestMessage.AppendToNetworkPath(parentNetworkingNode.Id);

                if (forwardingDecision.NewDestination is not null)
                    newBinaryRequestMessage = newBinaryRequestMessage.ChangeNetworking(forwardingDecision.NewDestination);

                // Sent on under a request identification of its own: see
                // ForwardUnderAnIdOfItsOwn.
                newBinaryRequestMessage = newBinaryRequestMessage.ChangeRequestId(
                                              ForwardUnderAnIdOfItsOwn(
                                                  newBinaryRequestMessage.RequestId,
                                                  forwardingDecision.RequestContext,
                                                  newBinaryRequestMessage.NetworkPath.Source,
                                                  newBinaryRequestMessage.RequestTimeout,
                                                  WebSocketConnection
                                              )
                                          );

                if (expectedResponses.TryGetValue(newBinaryRequestMessage.RequestId, out var expected))
                    expected.Action = newBinaryRequestMessage.Action;

                await ForwardInTurn(
                          newBinaryRequestMessage.RequestId,
                          newBinaryRequestMessage.Destination,
                          newBinaryRequestMessage.NetworkPath,
                          newBinaryRequestMessage.RequestTimeout,
                          newBinaryRequestMessage.CancellationToken,
                          () => parentNetworkingNode.OCPP.OUT.SendBinaryRequest(
                                    newBinaryRequestMessage,
                                    forwardingDecision.SentMessageLogger
                                ),
                          forwardingDecision.SentMessageLogger
                      );

            }

            #endregion

            #region REPLACE

            // One decision, one branch, as for JSON requests.
            else if (forwardingDecision.Result == ForwardingDecisions.REPLACE)
            {

                Interlocked.Increment(ref replacedMessages);

                var newBinaryRequestMessage = forwardingDecision.NewBinaryRequest is null
                                                ? BinaryRequestMessage.AppendToNetworkPath(parentNetworkingNode.Id)
                                                : new OCPP_BinaryRequestMessage(
                                                      BinaryRequestMessage.RequestTimestamp,
                                                      BinaryRequestMessage.EventTrackingId,
                                                      BinaryRequestMessage.NetworkingMode,
                                                      forwardingDecision.NewDestination ?? BinaryRequestMessage.Destination,
                                                      BinaryRequestMessage.NetworkPath.Append(parentNetworkingNode.Id),
                                                      BinaryRequestMessage.RequestId,
                                                      forwardingDecision.NewAction        ?? BinaryRequestMessage.Action,
                                                      forwardingDecision.NewBinaryRequest, // <-- !!!
                                                      BinaryRequestMessage.RequestTimeout,
                                                      BinaryRequestMessage.ErrorMessage,
                                                      BinaryRequestMessage.CancellationToken
                                                  );

                // Sent on under a request identification of its own: see
                // ForwardUnderAnIdOfItsOwn.
                newBinaryRequestMessage = newBinaryRequestMessage.ChangeRequestId(
                                              ForwardUnderAnIdOfItsOwn(
                                                  newBinaryRequestMessage.RequestId,
                                                  forwardingDecision.RequestContext,
                                                  newBinaryRequestMessage.NetworkPath.Source,
                                                  newBinaryRequestMessage.RequestTimeout,
                                                  WebSocketConnection
                                              )
                                          );

                if (expectedResponses.TryGetValue(newBinaryRequestMessage.RequestId, out var expected))
                    expected.Action = newBinaryRequestMessage.Action;

                await ForwardInTurn(
                          newBinaryRequestMessage.RequestId,
                          newBinaryRequestMessage.Destination,
                          newBinaryRequestMessage.NetworkPath,
                          newBinaryRequestMessage.RequestTimeout,
                          newBinaryRequestMessage.CancellationToken,
                          () => parentNetworkingNode.OCPP.OUT.SendBinaryRequest(
                                    newBinaryRequestMessage
                                ),
                          null
                      );

            }

            #endregion

            #region REJECT

            // With a reject response or without one: the asker is told, as for JSON requests.
            else if (forwardingDecision.Result == ForwardingDecisions.REJECT)
            {

                Interlocked.Increment(ref rejectedMessages);

                // What a filter gave as the answer is the answer, under the request's
                // identification. It was never sent: every REJECT went as a request error,
                // and the response the filter had made was thrown away.
                if (forwardingDecision.RejectResponseGiven &&
                    forwardingDecision.BinaryRejectResponse is Byte[] rejectResponse)
                    await parentNetworkingNode.OCPP.OUT.SendBinaryResponse(
                              new OCPP_BinaryResponseMessage(
                                  Now,
                                  BinaryRequestMessage.EventTrackingId,
                                  NetworkingMode.Unknown,
                                  SourceRouting.To  (BinaryRequestMessage.NetworkPath.Source),
                                  NetworkPath.  From(parentNetworkingNode.Id),
                                  BinaryRequestMessage.RequestId,
                                  rejectResponse,
                                  BinaryRequestMessage.CancellationToken
                              ),
                              WebSocketConnection
                          );

                else
                    await parentNetworkingNode.OCPP.OUT.SendBinaryRequestError(
                              new OCPP_BinaryRequestErrorMessage(
                                  Now,
                                  BinaryRequestMessage.EventTrackingId,
                                  NetworkingMode.Unknown,
                                  SourceRouting.To(BinaryRequestMessage.NetworkPath.Source),
                                  NetworkPath.From(parentNetworkingNode.Id),
                                  BinaryRequestMessage.RequestId,
                                  forwardingDecision.RejectCode,
                                  forwardingDecision.RejectMessage,
                                  forwardingDecision.RejectDetails,
                                  BinaryRequestMessage.CancellationToken
                              ),
                              WebSocketConnection
                          );

            }

            #endregion

            #region DROP

            else
            {
                // Just ignore the request!
                Interlocked.Increment(ref droppedMessages);
            }

            #endregion

        }

        #endregion

        #region ProcessBinaryResponseMessage      (BinaryResponseMessage,      WebSocketConnection)

        public async Task ProcessBinaryResponseMessage(OCPP_BinaryResponseMessage  BinaryResponseMessage,
                                                       IMessageConnection          WebSocketConnection)
        {

            EndTurnOf(BinaryResponseMessage.RequestId);

            if (expectedResponses.TryRemove(BinaryResponseMessage.RequestId, out var responseInfo))
            {

                if (responseInfo.Timeout >= SteadyNow)
                {

                    if (forwardedSignatures.OfABinaryMessage(
                            forwardedSignatures.ResponseContext(responseInfo.Action ?? "response")
                        ) is SignaturesOfForwardedMessages.Refusal refusal)
                    {
                        await Refuse(responseInfo, refusal, Binary: responseInfo.AsReceived is null);
                        return;
                    }

                    // Before it goes: whoever asked may answer at once that it
                    // cannot read it.
                    RememberForwardedResponse(
                        responseInfo.SourceNodeId,
                        responseInfo.RequestId,
                        BinaryResponseMessage.NetworkPath.Source,
                        BinaryResponseMessage.RequestId
                    );

                    await parentNetworkingNode.OCPP.OUT.SendBinaryResponse(
                              BinaryResponseMessage.ChangeRequestId(responseInfo.RequestId).ChangeNetworking(
                                  // To whoever asked, whatever the answer names: it is not the answerer's to choose.
                                  SourceRouting.To(responseInfo.SourceNodeId),
                                  BinaryResponseMessage.NetworkPath.Append(parentNetworkingNode.Id)
                              ),
                              responseInfo.CameOver
                          );

                }
                else
                    DebugX.Log($"Received a too late binary response message for request id '{BinaryResponseMessage.RequestId}' from '{WebSocketConnection.RemoteSocket}'!");

            }
            else
                DebugX.Log($"Received a binary response message for an unknown request id '{BinaryResponseMessage.RequestId}' from '{WebSocketConnection.RemoteSocket}'!");

        }

        #endregion

        #region ProcessBinaryRequestErrorMessage  (BinaryRequestErrorMessage,  WebSocketConnection)

        public async Task ProcessBinaryRequestErrorMessage(OCPP_BinaryRequestErrorMessage  BinaryRequestErrorMessage,
                                                           IMessageConnection              WebSocketConnection)
        {

            EndTurnOf(BinaryRequestErrorMessage.RequestId);

            if (expectedResponses.TryRemove(BinaryRequestErrorMessage.RequestId, out var responseInfo))
            {

                // In time: sent on to whoever asked, under the request
                // identification it asked with - as an answer is.
                if (responseInfo.Timeout >= SteadyNow)
                {

                    await parentNetworkingNode.OCPP.OUT.SendBinaryRequestError(
                              BinaryRequestErrorMessage.ChangeRequestId(responseInfo.RequestId).ChangeNetworking(
                                  // To whoever asked, whatever the answer names: it is not the answerer's to choose.
                                  SourceRouting.To(responseInfo.SourceNodeId),
                                  BinaryRequestErrorMessage.NetworkPath.Append(parentNetworkingNode.Id)
                              ),
                              responseInfo.CameOver
                          );

                }
                else
                    DebugX.Log($"Received a too late binary request error message for request id '{BinaryRequestErrorMessage.RequestId}' from '{WebSocketConnection.RemoteSocket}'!");

            }
            else
                DebugX.Log($"Received a binary request error message for an unknown request id '{BinaryRequestErrorMessage.RequestId}' from '{WebSocketConnection.RemoteSocket}'!");

        }

        #endregion

        #region ProcessBinaryResponseErrorMessage (BinaryResponseErrorMessage, WebSocketConnection)

        /// <summary>
        /// A binary response error about an answer this node forwarded goes on to whoever
        /// answered, under the request id it answered - see ProcessJSONResponseErrorMessage.
        /// </summary>
        public async Task ProcessBinaryResponseErrorMessage(OCPP_BinaryResponseErrorMessage  BinaryResponseErrorMessage,
                                                            IMessageConnection               WebSocketConnection)
        {

            if (TryTakeForwardedResponse(BinaryResponseErrorMessage.NetworkPath.Source,
                                         BinaryResponseErrorMessage.RequestId,
                                         out var forwardedResponse))
            {

                await parentNetworkingNode.OCPP.OUT.SendBinaryResponseError(
                          BinaryResponseErrorMessage.ChangeRequestId(forwardedResponse.RequestId).ChangeNetworking(
                              // To whoever answered, whatever the error names: it is not the asker's to choose.
                              SourceRouting.To(forwardedResponse.AnsweredBy),
                              BinaryResponseErrorMessage.NetworkPath.Append(parentNetworkingNode.Id)
                          )
                      );

            }

            else if (ForwardUnknownResponses)
            {

                await parentNetworkingNode.OCPP.OUT.SendBinaryResponseError(
                          BinaryResponseErrorMessage.ChangeNetworking(
                              BinaryResponseErrorMessage.Destination,
                              BinaryResponseErrorMessage.NetworkPath.Append(parentNetworkingNode.Id)
                          )
                      );

            }

            else
                DebugX.Log($"Received a binary response error message for request id '{BinaryResponseErrorMessage.RequestId}' from '{WebSocketConnection.RemoteSocket}', about no answer this node forwarded, or about one forwarded too long ago!");

        }

        #endregion

        #region ProcessBinarySendMessage          (BinarySendMessage,          WebSocketConnection)

        public async Task ProcessBinarySendMessage(OCPP_BinarySendMessage  BinarySendMessage,
                                                   IMessageConnection      WebSocketConnection)
        {

            if (AnycastIdsAllowed.Count > 0 && !AnycastIdsAllowed.Contains(BinarySendMessage.Destination.Next))
                return;

            if (AnycastIdsDenied. Count > 0 &&  AnycastIdsDenied. Contains(BinarySendMessage.Destination.Next))
                return;


            #region Do we have a general filter rule for any Binary request?

            MessageForwardingDecision? forwardingDecision = null;

            var requestFilter = OnAnyBinarySendMessageFilter;
            if (requestFilter is not null)
            {
                try
                {

                    var results = await Task.WhenAll(
                                            requestFilter.GetInvocationList().
                                                OfType<OnAnyBinarySendMessageFilterDelegate>().
                                                Select(filterDelegate => filterDelegate.Invoke(
                                                                             Now,
                                                                             parentNetworkingNode,
                                                                             WebSocketConnection,
                                                                             BinarySendMessage,
                                                                             BinarySendMessage.CancellationToken
                                                                         ))
                                        );

                    //ToDo: Find a good result!
                    forwardingDecision = results.First();

                }
                catch (Exception e)
                {
                    await HandleErrors(
                              nameof(OnAnyBinarySendMessageFilter),
                              e
                          );
                }
            }

            #endregion

            if (forwardingDecision is null ||
                forwardingDecision.Result == ForwardingDecisions.NEXT)
            {

                #region A filter rule for the OCPP action was found...

                if (forwardingMessageProcessorsLookup.TryGetValue(BinarySendMessage.Action, out var methodInfo))
                {

                    var resultTask = methodInfo.Invoke(
                                         this,
                                         [
                                             null,
                                             BinarySendMessage,
                                             WebSocketConnection,
                                             BinarySendMessage.CancellationToken
                                         ]
                                     );

                    if (resultTask is Task<MessageForwardingDecision> forwardingDecisionTask)
                        forwardingDecision = await forwardingDecisionTask;

                    else
                        DebugX.Log($"Invalid result type for a '{BinarySendMessage.Action}' binary send message handler within {nameof(OCPPWebSocketAdapterFORWARD)}!");

                }

                #endregion

                #region ...or the default decision

                // No processor of its own: the default decision below says what happens.
                // Its sender is not told: "The receiver SHALL NOT respond to a SEND message
                // with a CALLRESULT or CALLERROR message" (OCPP 2.1 Edition 2, Part 4, 4.2.4).
                else
                    DebugX.Log($"Undefined '{BinarySendMessage.Action}' binary send message handler within {nameof(OCPPWebSocketAdapterFORWARD)}, the default decision {DefaultForwardingDecision} applies!");

                #endregion

            }


            // Left to what comes next and nothing came - no processor of its own, or one
            // that left it as well -: the default decision. It used to stay NEXT, which none
            // of the branches below takes, and the message went nowhere without a word.
            if (forwardingDecision is null || forwardingDecision.Result == ForwardingDecisions.NEXT)
                forwardingDecision = new MessageForwardingDecision(DefaultForwardingDecision);


            #region Does the forwarding signature policy let it pass?

            if (forwardingDecision.Result is ForwardingDecisions.FORWARD or ForwardingDecisions.REPLACE &&
                forwardedSignatures.OfABinaryMessage(
                    forwardedSignatures.MessageContext(forwardingDecision.NewAction ?? BinarySendMessage.Action)
                ) is SignaturesOfForwardedMessages.Refusal refusal)
                forwardingDecision = RefusedMessage(refusal);

            #endregion

            #region Send OnAnyBinarySendMessageFiltered event

            await LogEvent(
                      OnAnyBinarySendMessageFiltered,
                      loggingDelegate => loggingDelegate.Invoke(
                          Now,
                          parentNetworkingNode,
                          WebSocketConnection,
                          BinarySendMessage,
                          forwardingDecision,
                          BinarySendMessage.CancellationToken
                      )
                  );

            #endregion


            #region FORWARD

            if (forwardingDecision.Result == ForwardingDecisions.FORWARD)
            {

                var newBinarySendMessage = BinarySendMessage.AppendToNetworkPath(parentNetworkingNode.Id);

                if (forwardingDecision.NewDestination is not null)
                    newBinarySendMessage = newBinarySendMessage.ChangeNetworking(forwardingDecision.NewDestination);

                await parentNetworkingNode.OCPP.OUT.SendBinarySendMessage(
                          newBinarySendMessage,
                          forwardingDecision.SentMessageLogger
                      );

            }

            #endregion

            #region REPLACE

            if (forwardingDecision.Result == ForwardingDecisions.REPLACE)
            {

                var newBinarySendMessage = forwardingDecision.NewJSONRequest is null
                                               ? BinarySendMessage.AppendToNetworkPath(parentNetworkingNode.Id)
                                               : new OCPP_BinarySendMessage(
                                                     BinarySendMessage.MessageTimestamp,
                                                     BinarySendMessage.EventTrackingId,
                                                     BinarySendMessage.NetworkingMode,
                                                     forwardingDecision.NewDestination ?? BinarySendMessage.Destination,
                                                     BinarySendMessage.NetworkPath.Append(parentNetworkingNode.Id),
                                                     BinarySendMessage.MessageId,
                                                     forwardingDecision.NewAction        ?? BinarySendMessage.Action,
                                                     forwardingDecision.NewBinaryRequest, // <-- !!!
                                                     //BinarySendMessage.SendTimeout,
                                                     BinarySendMessage.ErrorMessage,
                                                     BinarySendMessage.CancellationToken
                                                 );

                await parentNetworkingNode.OCPP.OUT.SendBinarySendMessage(
                          newBinarySendMessage,
                          forwardingDecision.SentMessageLogger
                      );

            }

            #endregion

            #region REJECT

            // A SEND is never answered, not even a rejected one: it goes no further, and
            // why is said in the log only.
            else if (forwardingDecision.Result == ForwardingDecisions.REJECT)
                DebugX.Log($"The binary send message '{BinarySendMessage.Action}' from '{BinarySendMessage.NetworkPath.Source}' was rejected within {nameof(OCPPWebSocketAdapterFORWARD)}: {forwardingDecision.RejectMessage}");

            #endregion

            #region DROP

            else
            {
                // Just ignore the request!
            }

            #endregion

        }

        #endregion


        #region (private) ForwardUnderAnIdOfItsOwn(RequestId, RequestContext, SourceNodeId, Timeout)

        /// <summary>
        /// The request identification a request this node forwards is sent on under:
        /// one of this node's own, remembered with the identification the request came
        /// with and the networking node that sent it.
        /// </summary>
        /// <remarks>
        /// Many stations number their requests from the same start, so the ones
        /// behind a local controller may ask with the same identifications as each
        /// other, and as the controller itself. Sent on under
        /// theirs, two answers with one identification would come back over the same
        /// connection, and in standard networking mode nothing in them says whose
        /// each is. A random identification, as this node gives its own requests as
        /// well, is unique here; the answer goes back under the
        /// identification the request came with.
        /// </remarks>
        /// <param name="RequestId">The request identification the request came with.</param>
        /// <param name="RequestContext">The JSON-LD context of the request, where the forwarding decision says one.</param>
        /// <param name="SourceNodeId">The networking node that sent the request.</param>
        /// <param name="Timeout">When an answer is no longer waited for.</param>
        /// <param name="CameOver">The connection the request came over, which its answer goes back over.</param>
        /// <param name="OnAnswer">Told of the answer when it comes, before it goes back.</param>
        private Request_Id ForwardUnderAnIdOfItsOwn(Request_Id              RequestId,
                                                    JSONLDContext?          RequestContext,
                                                    NetworkingNode_Id       SourceNodeId,
                                                    DateTimeOffset          Timeout,
                                                    IMessageConnection      CameOver,
                                                    Func<JObject?, Task>?   OnAnswer   = null)
        {

            var responseInfo = new ResponseInfo(
                                   RequestId,
                                   RequestContext ?? JSONLDContext.Parse("willnothappen!"),
                                   SourceNodeId,
                                   Timeout,
                                   CameOver
                               ) {
                                   OnAnswer = OnAnswer
                               };

            while (true)
            {

                var forwardedRequestId = Request_Id.NewRandom();

                if (expectedResponses.TryAdd(forwardedRequestId, responseInfo))
                    return forwardedRequestId;

            }

        }

        #endregion

        #region GetForwardedNodeId(RequestId)

        public NetworkingNode_Id? GetForwardedNodeId(Request_Id RequestId)
        {

            if (expectedResponses.TryGetValue(RequestId, out var responseInfo))
                return responseInfo.SourceNodeId;

            return null;

        }

        #endregion

        #region (private) AnsweredHere(ResponseInfo, Answer)

        /// <summary>
        /// Tells whoever waits for the answer to a request this node sent on of it,
        /// and whether the answer stays here: true for one it sent on behalf of another.
        /// </summary>
        /// <param name="ResponseInfo">What this node remembered of the request.</param>
        /// <param name="Answer">The payload of the answer, or null for a request error.</param>
        private async Task<Boolean> AnsweredHere(ResponseInfo  ResponseInfo,
                                                 JObject?      Answer)
        {

            if (ResponseInfo.OnAnswer is not null)
            {
                try
                {
                    await ResponseInfo.OnAnswer(Answer);
                }
                catch (Exception e)
                {
                    await HandleErrors(nameof(AnsweredHere), e);
                }
            }

            return ResponseInfo.KeepAnswer;

        }

        #endregion

        #region (private) ForwardInTurn(ForwardedRequestId, Destination, NetworkPath, Until, CancellationToken, Send, SentMessageLogger, NotSent = null)

        /// <summary>
        /// Send a request on when it is its turn: to the far end of a connection it is a CALL
        /// of this node like any other, and there is one at a time (see CallsInTurn).
        /// </summary>
        /// <remarks>
        /// The requests get in line in the order they came. A request that has to wait is not
        /// waited for here, but sent on later: whoever calls this reads the connection the
        /// request came over, and what it reads next may be the very answer another connection
        /// is waiting for.
        /// </remarks>
        /// <param name="ForwardedRequestId">The request identification the request is sent on under.</param>
        /// <param name="Destination">Where the request goes.</param>
        /// <param name="NetworkPath">Where the request comes from.</param>
        /// <param name="Until">When an answer is no longer waited for.</param>
        /// <param name="CancellationToken">A token to call it off.</param>
        /// <param name="Send">Sends the request.</param>
        /// <param name="SentMessageLogger">Told of it, where the request was never sent.</param>
        /// <param name="NotSent">What to do where the request could not be sent, or timed out before it was its turn.</param>
        private async Task ForwardInTurn(Request_Id                      ForwardedRequestId,
                                         SourceRouting                   Destination,
                                         NetworkPath                     NetworkPath,
                                         DateTimeOffset                  Until,
                                         CancellationToken               CancellationToken,
                                         Func<Task<SentMessageResult>>   Send,
                                         Action<SentMessageResult>?      SentMessageLogger,
                                         Func<SentMessageResult, Task>?  NotSent   = null)
        {

            var waiting = parentNetworkingNode.OCPP.WaitForTurn(
                              Destination,
                              NetworkPath,
                              EndOfTurn(Until),
                              CancellationToken
                          );

            var hadToWait  = !waiting.IsCompleted;
            var sending    = SendInTurn();

            if (!hadToWait)
                await sending;


            async Task SendInTurn()
            {

                CallsInTurn.Turn? turn = null;

                try
                {

                    turn = await waiting;

                    SentMessageResult sentMessageResult;

                    if (turn is null)
                    {
                        sentMessageResult = SentMessageResult.Timeout(null);
                        SentMessageLogger?.Invoke(sentMessageResult);
                    }

                    else
                    {

                        // Before it is sent: its answer may be here before the sending returns.
                        if (expectedResponses.TryGetValue(ForwardedRequestId, out var responseInfo))
                            responseInfo.Turn = turn;

                        sentMessageResult = await Send();

                        if (sentMessageResult.Result == SentMessageResults.Success)
                        {
                            _ = EndTurnInTime(turn, EndOfTurn(Until));
                            return;
                        }

                        turn.Dispose();

                    }

                    // Nothing is going to answer it.
                    expectedResponses.TryRemove(ForwardedRequestId, out _);

                    if (NotSent is not null)
                        await NotSent(sentMessageResult);

                }
                catch (Exception e)
                {
                    turn?.Dispose();
                    expectedResponses.TryRemove(ForwardedRequestId, out _);
                    await HandleErrors(nameof(ForwardInTurn), e);
                }

            }

        }

        #endregion

        #region (private) EndOfTurn(Until) / EndTurnOf(RequestId) / EndTurnInTime(Turn, Until)

        /// <summary>
        /// When a request that is in line, or sent, from now on has timed out for those behind
        /// it: when one of this node's own would. Nothing in a request says how long whoever
        /// sent it waits, and an answer to it is taken for much longer than that.
        /// </summary>
        /// <param name="Until">When an answer is no longer waited for.</param>
        private DateTimeOffset EndOfTurn(DateTimeOffset Until)
        {

            var timeout = SteadyNow + parentNetworkingNode.OCPP.DefaultRequestTimeout;

            return timeout < Until
                       ? timeout
                       : Until;

        }

        /// <summary>
        /// The request with the given identification was answered: the next one has its turn.
        /// </summary>
        /// <param name="RequestId">The request identification the request was sent on under.</param>
        private void EndTurnOf(Request_Id RequestId)
        {
            if (expectedResponses.TryGetValue(RequestId, out var responseInfo))
                responseInfo.Turn?.Dispose();
        }

        /// <summary>
        /// End the turn of a request that is not answered: when it has timed out, or the
        /// connection it was sent over is gone.
        /// </summary>
        /// <param name="Turn">The turn of the request.</param>
        /// <param name="Until">When the request has timed out.</param>
        private async Task EndTurnInTime(CallsInTurn.Turn  Turn,
                                         DateTimeOffset    Until)
        {

            while (!Turn.IsOver && SteadyNow < Until)
            {
                await Task.Delay(100);
                Turn.EndWhenDisconnected();
            }

            Turn.Dispose();

        }

        #endregion

        #region SendOnBehalfOf(Request, Timeout)

        /// <summary>
        /// Sends the given request on behalf of the networking node its network path
        /// starts at, as if it were forwarded, and keeps its answer: what a node that
        /// passes on what its charging stations send tells a back end of a station in
        /// the station's name - its BootNotification to a back end it never booted at,
        /// what it held back while no back end was there.
        /// </summary>
        /// <param name="Request">The request: its destination, its network path, its action and payload.</param>
        /// <param name="Timeout">How long its answer is waited for.</param>
        /// <returns>
        /// Whether it was answered - false where it could not be sent or no answer came
        /// in time -, and the payload of the answer, null for a request error.
        /// </returns>
        public async Task<(Boolean Answered, JObject? Answer)> SendOnBehalfOf(OCPP_JSONRequestMessage  Request,
                                                                              TimeSpan                 Timeout)
        {

            var answer       = new TaskCompletionSource<JObject?>(TaskCreationOptions.RunContinuationsAsynchronously);

            var responseInfo = new ResponseInfo(
                                   Request.RequestId,
                                   JSONLDContext.Parse("willnothappen!"),
                                   Request.NetworkPath.Source,
                                   SteadyNow + Timeout
                               ) {
                                   OnAnswer    = payload => { answer.TrySetResult(payload); return Task.CompletedTask; },
                                   KeepAnswer  = true
                               };

            // As if it were forwarded, it waits for its turn as well.
            using var turn   = await parentNetworkingNode.OCPP.WaitForTurn(
                                         Request.Destination,
                                         Request.NetworkPath,
                                         SteadyNow + Timeout,
                                         Request.CancellationToken
                                     );

            if (turn is null)
                return (false, null);

            responseInfo.Turn = turn;

            Request_Id requestId;

            while (!expectedResponses.TryAdd(requestId = Request_Id.NewRandom(), responseInfo)) { }

            try
            {

                var sentMessageResult = await parentNetworkingNode.OCPP.OUT.SendJSONRequest(
                                                  Request.ChangeRequestId(requestId)
                                              );

                if (sentMessageResult.Result != WWCP.WebSockets.SentMessageResults.Success)
                    return (false, null);

                _ = EndTurnInTime(turn, responseInfo.Timeout);

                // What it waited for its turn counts as well.
                var timeLeft      = responseInfo.Timeout - SteadyNow;
                using var timeout = new CancellationTokenSource(timeLeft > TimeSpan.Zero ? timeLeft : TimeSpan.Zero);

                try
                {
                    return (true, await answer.Task.WaitAsync(timeout.Token));
                }
                catch (OperationCanceledException)
                {
                    return (false, null);
                }

            }
            finally
            {
                expectedResponses.TryRemove(requestId, out _);
            }

        }

        #endregion

        #region GetAnsweringNodeId(SentTo, RequestId)

        /// <summary>
        /// Whoever sent the answer this node forwarded to the given networking node
        /// under the given request id, while it is remembered: where a response error
        /// about that answer goes on to.
        /// </summary>
        /// <param name="SentTo">The networking node this node sent the answer on to.</param>
        /// <param name="RequestId">The request id this node sent the answer on under.</param>
        public NetworkingNode_Id? GetAnsweringNodeId(NetworkingNode_Id  SentTo,
                                                     Request_Id         RequestId)

            => forwardedResponses.TryGetValue((SentTo, RequestId), out var forwardedResponse) &&
               forwardedResponse.KeptUntil >= SteadyNow

                   ? forwardedResponse.AnsweredBy
                   : null;

        #endregion

        #region (private) RememberForwardedResponse(SentTo, SentUnder, AnsweredBy, AnsweredUnder)

        /// <summary>
        /// Remember an answer this node forwards, for as long as this node waits for an
        /// answer to a request of its own: a response error about it, which comes from
        /// whoever asked under the request id this node sends the answer on under, then
        /// finds its way to whoever answered.
        /// </summary>
        /// <param name="SentTo">The networking node this node sends the answer on to.</param>
        /// <param name="SentUnder">The request id this node sends the answer on under.</param>
        /// <param name="AnsweredBy">The networking node the answer came from.</param>
        /// <param name="AnsweredUnder">The request id the answer came under.</param>
        private void RememberForwardedResponse(NetworkingNode_Id  SentTo,
                                               Request_Id         SentUnder,
                                               NetworkingNode_Id  AnsweredBy,
                                               Request_Id         AnsweredUnder)
        {

            if (AnsweredBy == NetworkingNode_Id.Zero)
                return;

            var now      = SteadyNow;
            var keepFor  = parentNetworkingNode.OCPP.DefaultRequestTimeout;

            // Most answers draw no response error: what is no longer
            // remembered goes now and then, rather than piling up.
            if (now >= forwardedResponsesCleanedUp + keepFor)
            {

                foreach (var remembered in forwardedResponses)
                {
                    if (remembered.Value.KeptUntil < now)
                        forwardedResponses.TryRemove(remembered);
                }

                forwardedResponsesCleanedUp = now;

            }

            forwardedResponses[(SentTo, SentUnder)] = new ForwardedResponse(
                                                          AnsweredUnder,
                                                          AnsweredBy,
                                                          now + keepFor
                                                      );

        }

        #endregion

        #region (private) TryTakeForwardedResponse(SentTo, SentUnder, out Forwarded)

        /// <summary>
        /// Take the answer this node forwarded to the given networking node under the
        /// given request id: one response error about it is all there is.
        /// </summary>
        /// <param name="SentTo">The networking node this node sent the answer on to.</param>
        /// <param name="SentUnder">The request id this node sent the answer on under.</param>
        /// <param name="Forwarded">The answer, while it was still remembered.</param>
        private Boolean TryTakeForwardedResponse(NetworkingNode_Id      SentTo,
                                                 Request_Id             SentUnder,
                                                 out ForwardedResponse  Forwarded)

            => forwardedResponses.TryRemove((SentTo, SentUnder), out Forwarded) &&
               Forwarded.KeptUntil >= SteadyNow;

        #endregion


        #region ToJSON()

        public JObject ToJSON()
        {

            var json = JSONObject.Create(

                           new JProperty("DefaultForwardingDecision",   DefaultForwardingDecision.ToString()),
                           new JProperty("anycastIdsAllowed",           new JArray(AnycastIdsAllowed.          Select(networkingNodeId => networkingNodeId.ToString()))),
                           new JProperty("anycastIdsDenied",            new JArray(AnycastIdsDenied.           Select(networkingNodeId => networkingNodeId.ToString()))),

                           new JProperty("signaturePolicies",           new JArray(ForwardingSignaturePolicies.Select(signaturePolicy  => signaturePolicy. ToJSON()))),

                           new JProperty("messageCounters",             new JObject(
                                                                            new JProperty("forwarded",  forwardedMessages),
                                                                            new JProperty("replaced",   replacedMessages),
                                                                            new JProperty("rejected",   rejectedMessages),
                                                                            new JProperty("dropped",    droppedMessages)
                                                                        ))

                       );

            return json;

        }

        #endregion



        #region (private) LogEvent   (Logger, LogHandler,    ...)

        private Task LogEvent<TDelegate>(TDelegate?                                         Logger,
                                         Func<TDelegate, Task>                              LogHandler,
                                         [CallerArgumentExpression(nameof(Logger))] String  EventName     = "",
                                         [CallerMemberName()]                       String  OCPPCommand   = "")

            where TDelegate : Delegate

            => parentNetworkingNode.LogEvent(nameof(OCPPWebSocketAdapterIN), Logger, LogHandler, EventName, OCPPCommand);

        #endregion

        #region (private static) RejectedWith(Decision, Request, RejectResponse, JSONRejectResponse)

        /// <summary>
        /// The decision to REJECT a request, with a response made up for whoever looks at it.
        /// What a filter gave as its reason stays: it is what the sender is told.
        /// </summary>
        /// <param name="Decision">The decision of a filter, or null for the default.</param>
        /// <param name="Request">The request.</param>
        /// <param name="RejectResponse">The response made up.</param>
        /// <param name="JSONRejectResponse">The response made up, as JSON.</param>
        private static RequestForwardingDecision<TRequest, TResponse>

            RejectedWith<TRequest, TResponse>(RequestForwardingDecision<TRequest, TResponse>?  Decision,
                                              TRequest                                         Request,
                                              TResponse                                        RejectResponse,
                                              JObject                                          JSONRejectResponse)

                where TRequest  : class, IRequest
                where TResponse : class, IResponse

            => new (Request,
                    ForwardingDecisions.REJECT,
                    RejectResponse,
                    JSONRejectResponse,
                    Decision?.RejectMessage,
                    Decision?.RejectDetails,
                    Decision?.LogMessage) {

                   RejectCode = Decision?.RejectCode ?? ResultCode.Filtered

               };


        /// <summary>
        /// The decision to REJECT a request, with a response made up for whoever looks at it.
        /// What a filter gave as its reason stays: it is what the sender is told.
        /// </summary>
        /// <param name="Decision">The decision of a filter, or null for the default.</param>
        /// <param name="Request">The request.</param>
        /// <param name="RejectResponse">The response made up.</param>
        /// <param name="BinaryRejectResponse">The response made up, as binary data.</param>
        private static RequestForwardingDecision<TRequest, TResponse>

            RejectedWith<TRequest, TResponse>(RequestForwardingDecision<TRequest, TResponse>?  Decision,
                                              TRequest                                         Request,
                                              TResponse                                        RejectResponse,
                                              Byte[]                                           BinaryRejectResponse)

                where TRequest  : class, IRequest
                where TResponse : class, IResponse

            => new (Request,
                    ForwardingDecisions.REJECT,
                    RejectResponse,
                    BinaryRejectResponse,
                    Decision?.RejectMessage,
                    Decision?.RejectDetails,
                    Decision?.LogMessage) {

                   RejectCode = Decision?.RejectCode ?? ResultCode.Filtered

               };

        #endregion

        #region (private static) WithItsRejectResponseGiven(Decision)

        /// <summary>
        /// The decision of a filter, marked where it REJECTs with a response of
        /// its own: that response is what the asker gets. A decision a
        /// forwarding processor makes afterwards is not marked, whatever
        /// response it makes up.
        /// </summary>
        private static T WithItsRejectResponseGiven<T>(T Decision)
        {

            if (Decision is RequestForwardingDecision { Result: ForwardingDecisions.REJECT } decision &&
               (decision.JSONRejectResponse is not null || decision.BinaryRejectResponse is not null))
                decision.RejectResponseGiven = true;

            return Decision;

        }

        #endregion

        #region (private) CallFilter (Filter, FilterHandler, ...)

        private async Task<T?> CallFilter<TDelegate, T>(TDelegate?                                         Filter,
                                                        Func<TDelegate, Task<T>>                           FilterHandler,
                                                        [CallerArgumentExpression(nameof(Filter))] String  EventName     = "",
                                                        [CallerMemberName()]                       String  OCPPCommand   = "")

            where TDelegate : Delegate

        {

            if (Filter is not null)
            {
                try
                {

                    var handler = Filter.GetInvocationList().OfType<TDelegate>().FirstOrDefault();

                    if (handler is not null)
                        return WithItsRejectResponseGiven(await FilterHandler(handler));

                }
                catch (Exception e)
                {
                    await HandleErrors($"{OCPPCommand}.{EventName}", e);
                }
            }

            return default;

        }

        #endregion


        #region (private) HandleErrors                    (Caller, ErrorOccurred)

        private Task HandleErrors(String  Caller,
                                  String  ErrorOccurred)

            => parentNetworkingNode.HandleErrors(
                   nameof(OCPPWebSocketAdapterFORWARD),
                   Caller,
                   ErrorOccurred
               );

        #endregion

        #region (private) HandleErrorsAndSendRequestError (Caller, JSONRequestMessage, ResultCode, ErrorOccurred, ErrorDetails = null)

        private async Task HandleErrorsAndSendRequestError(String                   Caller,
                                                           OCPP_JSONRequestMessage  JSONRequestMessage,
                                                           ResultCode               ResultCode,
                                                           String                   ErrorOccurred,
                                                           JObject?                 ErrorDetails   = null)
        {

            await parentNetworkingNode.HandleErrors(
                      nameof(OCPPWebSocketAdapterFORWARD),
                      Caller,
                      ErrorOccurred
                  );

            await parentNetworkingNode.OCPP.OUT.SendJSONRequestError(
                      new OCPP_JSONRequestErrorMessage(
                          Now,
                          JSONRequestMessage.EventTrackingId,
                          NetworkingMode.Unknown,
                          JSONRequestMessage.NetworkPath.BackToSource,
                          NetworkPath.From(parentNetworkingNode.Id),
                          JSONRequestMessage.RequestId,
                          ResultCode,
                          ErrorOccurred,
                          ErrorDetails ?? new JObject(
                                              new JProperty("request",  JSONRequestMessage.ToJSON())
                                          )
                      )
                  );

        }

        #endregion

        #region (private) HandleErrors                    (Caller, ExceptionOccurred)
        private Task HandleErrors(String     Caller,
                                  Exception  ExceptionOccurred)

            => parentNetworkingNode.HandleErrors(
                   nameof(OCPPWebSocketAdapterFORWARD),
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
