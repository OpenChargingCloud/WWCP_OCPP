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

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPP.NetworkingNode
{

    /// <summary>
    /// A message on its way through this node, as a signature policy sees it: what is on
    /// the wire and nothing else, so that also a message no class is known for can be
    /// verified and signed.
    /// </summary>
    public abstract class AForwardedMessage : ISignableMessage
    {

        #region Data

        private readonly List<Signature> signatures = [];

        #endregion

        #region Properties

        /// <summary>
        /// The action of the message; of a response that of its request.
        /// </summary>
        public String                   Action                  { get; }

        /// <summary>
        /// The JSON-LD context the rules of a signature policy are asked with.
        /// </summary>
        public JSONLDContext            Context                 { get; }

        /// <summary>
        /// The payload exactly as it came, or as it is sent on.
        /// </summary>
        public JObject                  Payload                 { get; }

        /// <summary>
        /// The signatures the message carries.
        /// </summary>
        public IEnumerable<Signature>   Signatures
            => signatures;

        /// <summary>
        /// Why some of what the message carries as its signatures is none, or null.
        /// </summary>
        public String?                  UnreadableSignatures    { get; }

        /// <summary>
        /// None: the sender of a message names its keys, not the node it passes.
        /// </summary>
        public IEnumerable<KeyPair>     SignKeys
            => [];

        /// <summary>
        /// None: the sender of a message names its keys, not the node it passes.
        /// </summary>
        public IEnumerable<SignInfo>    SignInfos
            => [];

        #endregion

        #region Constructor(s)

        protected AForwardedMessage(String         Action,
                                    JSONLDContext  Context,
                                    JObject        Payload)
        {

            this.Action   = Action;
            this.Context  = Context;
            this.Payload  = Payload;

            switch (Payload["signatures"])
            {

                case null:
                    break;

                case JArray entries:
                    foreach (var entry in entries)
                    {

                        if (entry is not JObject json)
                            UnreadableSignatures = "A signature is no JSON object";

                        else if (Signature.TryParse(json, out var signature, out var errorResponse))
                            signatures.Add(signature);

                        else
                            UnreadableSignatures = $"A signature could not be read: {errorResponse}";

                    }
                    break;

                default:
                    UnreadableSignatures = "The signatures are no JSON array";
                    break;

            }

        }

        #endregion


        #region AddSignature(Signature)

        /// <summary>
        /// Add a signature of this node to those the message carries.
        /// </summary>
        /// <param name="Signature">A signature.</param>
        public void AddSignature(Signature Signature)
        {
            signatures.Add(Signature);
        }

        #endregion


        #region (override) ToString()

        /// <summary>
        /// Return a text representation of this object.
        /// </summary>
        public override String ToString()

            => $"{Action} with {signatures.Count} signature(s)";

        #endregion

    }


    /// <summary>
    /// A request on its way through this node.
    /// </summary>
    public sealed class ForwardedJSONRequest(OCPP_JSONRequestMessage  Message,
                                         JSONLDContext            Context) : AForwardedMessage(Message.Action,
                                                                                               Context,
                                                                                               Message.Payload),
                                                                             IRequest
    {

        public SourceRouting      Destination          { get; } = Message.Destination;
        public NetworkPath        NetworkPath          { get; } = Message.NetworkPath;
        public Request_Id         RequestId            { get; } = Message.RequestId;
        public DateTimeOffset     RequestTimestamp     { get; } = Message.RequestTimestamp;
        public TimeSpan           RequestTimeout       { get; } = Message.RequestTimeout - Message.RequestTimestamp;
        public EventTracking_Id   EventTrackingId      { get; } = Message.EventTrackingId;
        public CustomData?        CustomData           => null;
        public CancellationToken  CancellationToken    { get; } = Message.CancellationToken;

    }


    /// <summary>
    /// A response on its way back through this node.
    /// </summary>
    /// <param name="Request">The request it answers, as the other end of the message knows it: as it was sent on where the response is verified, and as it came where the response is signed.</param>
    public sealed class ForwardedJSONResponse(OCPP_JSONResponseMessage  Message,
                                          String                    Action,
                                          JSONLDContext             Context,
                                          ForwardedJSONRequest?         Request) : AForwardedMessage(Action,
                                                                                                 Context,
                                                                                                 Message.Payload),
                                                                               IResponse
    {

        public DateTimeOffset     ResponseTimestamp    { get; } = Message.ResponseTimestamp;
        public TimeSpan           Runtime              { get; } = Request is null ? TimeSpan.Zero : Message.ResponseTimestamp - Request.RequestTimestamp;
        public IRequest?          RequestMessage       { get; } = Request;

    }


    /// <summary>
    /// A message without an answer on its way through this node.
    /// </summary>
    public sealed class ForwardedJSONSendMessage(OCPP_JSONSendMessage  Message,
                                             JSONLDContext         Context) : AForwardedMessage(Message.Action,
                                                                                                Context,
                                                                                                Message.Payload),
                                                                              IMessage
    {

        public SourceRouting      Destination          { get; } = Message.Destination;
        public NetworkPath        NetworkPath          { get; } = Message.NetworkPath;
        public Request_Id         MessageId            { get; } = Message.MessageId;
        public DateTimeOffset     MessageTimestamp     { get; } = Message.MessageTimestamp;
        public EventTracking_Id   EventTrackingId      { get; } = Message.EventTrackingId;
        public CustomData?        CustomData           => null;
        public CancellationToken  CancellationToken    { get; } = Message.CancellationToken;

    }

}
