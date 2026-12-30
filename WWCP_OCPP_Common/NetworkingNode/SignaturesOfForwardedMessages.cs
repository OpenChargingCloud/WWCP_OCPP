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

using System.Diagnostics.CodeAnalysis;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.OCPP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPP.NetworkingNode
{

    /// <summary>
    /// What the signature policies of a node say about the messages it forwards: whose
    /// signatures it wants to see before it lets a message pass, and what it signs itself
    /// before the message goes on. With this a local controller is a security gateway.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A policy that asks for nothing changes nothing: the message goes on as it came.
    /// </para>
    /// <para>
    /// The signatures of a message stay on it, and the one of this node is put next to
    /// them. A forwarded request gets an identification of its own, though. A signature
    /// that names the one it came with is only good up to this node; the sender uses
    /// SignaturePolicy.NonceInsteadOfMessageId where the far end shall verify it as well.
    /// </para>
    /// <para>
    /// A signed response names the signatures of its request, and the far end sees those
    /// of this node, too. What it signs is thus verified here, against the request as it
    /// was sent on, and whoever asked verifies the signature of this node, which is made
    /// for the request as they sent it: "VerifyAny" is the rule for them.
    /// </para>
    /// <para>
    /// Errors carry no signatures, and pass. Binary messages are of a format only their
    /// classes can read: where a rule asks for more than to let them pass, they are refused.
    /// </para>
    /// </remarks>
    /// <param name="Policies">The signature policies of the node for what it forwards.</param>
    /// <param name="Messages">The messages of the version of OCPP the node speaks.</param>
    /// <param name="ContextPrefix">What the JSON-LD contexts of this version start with.</param>
    public sealed class SignaturesOfForwardedMessages(Func<IEnumerable<SignaturePolicy>>  Policies,
                                                      MessagesAsCBOR                      Messages,
                                                      String                              ContextPrefix)
    {

        #region (class) Refusal

        /// <summary>
        /// Why a message does not pass.
        /// </summary>
        /// <param name="Reason">The reason.</param>
        /// <param name="Silently">Whether nobody is told, as "Drop" says.</param>
        public sealed record Refusal(String   Reason,
                                     Boolean  Silently);

        #endregion


        #region RequestContext(Action) / ResponseContext(Action) / MessageContext(Action)

        // An action without a class - of a vendor, or of a later version - has a context
        // below the one of its version: a rule for all messages is for this one as well.

        private JSONLDContext Unknown(String Action)
            => JSONLDContext.Parse($"{ContextPrefix}unknown/{Action}");

        public JSONLDContext RequestContext (String Action)
            => Messages.RequestContextOf (Action) ?? Unknown(Action);

        public JSONLDContext ResponseContext(String Action)
            => Messages.ResponseContextOf(Action) ?? Unknown(Action);

        public JSONLDContext MessageContext (String Action)
            => Messages.MessageContextOf (Action) ?? Unknown(Action);

        #endregion

        #region (private static) Verifies(Policy, Context) / Signs(Policy, Context)

        private static VerificationRuleActions Verifies(SignaturePolicy Policy, JSONLDContext Context)
            => Policy.GetHighestVerificationRule(Context).Action;

        private static SigningRuleActions      Signs   (SignaturePolicy Policy, JSONLDContext Context)
            => Policy.GetSigningRules(Context).First().Action;

        #endregion


        #region Verify(Message)

        /// <summary>
        /// Whether the given message may pass, by the signatures it came with - or why not.
        /// </summary>
        /// <param name="Message">A message as it came.</param>
        public Refusal? Verify(AForwardedMessage Message)
        {

            foreach (var policy in Policies())
            {

                var action = Verifies(policy, Message.Context);

                // One that is none is no valid one either.
                if (action == VerificationRuleActions.VerifyAll &&
                    Message.UnreadableSignatures is String unreadable)
                    return new Refusal($"{unreadable}!", false);

                // The policy writes a "@context" into what it is given.
                var json = (JObject) Message.Payload.DeepClone();

                // Requests, responses and messages without an answer: it tells them apart itself.
                if (!policy.VerifySendMessage(Message, json, out var reason, Message.Payload))
                    return new Refusal(reason, action == VerificationRuleActions.Drop);

            }

            return null;

        }

        #endregion

        #region MayBeSigned(Context)

        /// <summary>
        /// Whether a message of the given context may be sent on at all, or why not.
        /// </summary>
        /// <param name="Context">The JSON-LD context of the message as it is sent on.</param>
        public Refusal? MayBeSigned(JSONLDContext Context)
        {

            foreach (var policy in Policies())
            {
                switch (Signs(policy, Context))
                {

                    case SigningRuleActions.Drop:
                        return new Refusal($"The signature policy drops '{Context}' messages!",   true);

                    case SigningRuleActions.Reject:
                        return new Refusal($"The signature policy rejects '{Context}' messages!", false);

                }
            }

            return null;

        }

        #endregion

        #region TrySign(Message, out Payload, out Refusal)

        /// <summary>
        /// Put the signatures of this node next to those of the given message.
        /// </summary>
        /// <param name="Message">A message as it is sent on.</param>
        /// <param name="Payload">Its payload with the additional signatures; the very one of the message where there are none.</param>
        /// <param name="Refusal">Why it must not be sent on.</param>
        public Boolean TrySign(AForwardedMessage                  Message,
                               [NotNullWhen(true)]  out JObject?  Payload,
                               [NotNullWhen(false)] out Refusal?  Refusal)
        {

            Payload  = null;
            Refusal  = null;

            var carried = Message.Signatures.Count();

            foreach (var policy in Policies())
            {
                if (!policy.SignMessage(Message, (JObject) Message.Payload.DeepClone(), out var errorResponse))
                {
                    Refusal = new Refusal(
                                  errorResponse,
                                  Signs(policy, Message.Context) == SigningRuleActions.Drop
                              );
                    return false;
                }
            }

            var added = Message.Signatures.Skip(carried).ToArray();

            if (added.Length == 0)
            {
                Payload = Message.Payload;
                return true;
            }

            // The others stay as they came, also one this node cannot read. A message is
            // not changed under the hands of whoever logs it: the payload is a new one.
            Payload = (JObject) Message.Payload.DeepClone();

            if (Payload["signatures"] is not JArray signatures)
                Payload["signatures"] = signatures = [];

            foreach (var signature in added)
                signatures.Add(signature.ToJSON());

            return true;

        }

        #endregion

        #region OfABinaryMessage(Context)

        /// <summary>
        /// Whether a binary message may pass. What it carries as signatures is not known
        /// here, and nothing can be put next to them: it passes where no rule wants either.
        /// </summary>
        /// <param name="Context">The JSON-LD context of the message.</param>
        public Refusal? OfABinaryMessage(JSONLDContext Context)
        {

            foreach (var policy in Policies())
            {

                var verifies  = Verifies(policy, Context);
                var signs     = Signs   (policy, Context);

                if (verifies == VerificationRuleActions.Drop || signs == SigningRuleActions.Drop)
                    return new Refusal($"The signature policy drops '{Context}' messages!",   true);

                if (verifies == VerificationRuleActions.Reject || signs == SigningRuleActions.Reject)
                    return new Refusal($"The signature policy rejects '{Context}' messages!", false);

                if (verifies != VerificationRuleActions.AcceptUnverified)
                    return new Refusal($"The signatures of a binary '{Context}' message cannot be verified on its way!", false);

                if (signs    != SigningRuleActions.ForwardUnsigned)
                    return new Refusal($"A binary '{Context}' message cannot be signed on its way!", false);

            }

            return null;

        }

        #endregion

        #region PayloadForCOSE(Message)

        /// <summary>
        /// What a COSE signature of the given forwarded message signs: the CBOR its class
        /// writes, or null for a message without a class.
        /// </summary>
        /// <param name="Message">A message.</param>
        public Byte[]? PayloadForCOSE(ISignableMessage Message)

            => Message is AForwardedMessage forwarded
                   ? Messages.SignedPayloadOf(forwarded)
                   : Messages.SignedPayloadOf(Message);

        #endregion

    }

}
