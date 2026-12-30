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
using System.Diagnostics.CodeAnalysis;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPP.NetworkingNode
{

    /// <summary>
    /// The payload of an OCPP message, taken from its JSON to its CBOR and back - for
    /// the messages of one version of OCPP, which are the classes of one assembly.
    ///
    /// The CBOR of a message is not its JSON in another notation: a measurement is a
    /// metrological value there, a point in time a tagged number. So the way from one
    /// to the other leads through the class of the message, which reads the one and
    /// writes the other. The adapter works on JSON; what a connection that agreed on
    /// a CBOR subprotocol sends and receives is translated here, at its edge.
    /// </summary>
    public sealed class MessagesAsCBOR
    {

        #region (class) Forms

        /// <summary>
        /// How a message class is read and written.
        /// </summary>
        private sealed class Forms(Type        Type,
                                   MethodInfo  TryParse,
                                   MethodInfo  TryParseCBOR,
                                   MethodInfo  ToJSON,
                                   MethodInfo  ToCBOR)
        {
            public Type        Type          { get; } = Type;
            public MethodInfo  TryParse      { get; } = TryParse;
            public MethodInfo  TryParseCBOR  { get; } = TryParseCBOR;
            public MethodInfo  ToJSON        { get; } = ToJSON;
            public MethodInfo  ToCBOR        { get; } = ToCBOR;
        }

        #endregion

        #region Data

        private const String RequestSuffix   = "Request";
        private const String ResponseSuffix  = "Response";
        private const String MessageSuffix   = "Message";

        private readonly Dictionary<String, Forms> requests   = [];
        private readonly Dictionary<String, Forms> responses  = [];
        private readonly Dictionary<String, Forms> messages   = [];

        private readonly System.Collections.Concurrent.ConcurrentDictionary<Type, Forms?> formsByType = [];

        #endregion

        #region Properties

        /// <summary>
        /// The actions whose request is translated.
        /// </summary>
        public IEnumerable<String> Requests
            => requests.Keys;

        /// <summary>
        /// The actions whose response is translated.
        /// </summary>
        public IEnumerable<String> Responses
            => responses.Keys;

        /// <summary>
        /// The actions of messages without an answer that are translated through their class.
        /// </summary>
        public IEnumerable<String> Messages
            => messages.Keys;

        #endregion

        #region Constructor(s)

        /// <summary>
        /// The translation of the messages the given assembly holds: every public
        /// class named after an action - "...Request", "...Response", "...Message" -
        /// that reads and writes both forms.
        /// </summary>
        /// <param name="Messages">The assembly of the messages of one version of OCPP.</param>
        /// <param name="ActionNames">The actions whose classes are not named after them, by the names of the classes without their suffix.</param>
        public MessagesAsCBOR(Assembly                              Messages,
                              IReadOnlyDictionary<String, String>?  ActionNames   = null)
        {

            // Two classes may bear one name: a message of its own, and the same message
            // wrapped into a DataTransfer. The action is the name of the first of them,
            // which is the one that derives from nothing but the base of all messages.
            var types = Messages.GetTypes().
                            Where  (type => type.IsClass && !type.IsAbstract && type.IsPublic).
                            OrderBy(type => type.BaseType?.IsAbstract == true ? 0 : 1).
                            ThenBy (type => type.FullName).
                            ToArray();

            // The requests first: a response is read together with its request.
            foreach (var type in types.Where(type => type.Name.EndsWith(RequestSuffix)))
            {

                var action = type.Name[..^RequestSuffix.Length];

                if (!requests.ContainsKey(action) && FormsOf(type, null) is Forms forms)
                    requests.Add(action, forms);

            }

            foreach (var type in types.Where(type => type.Name.EndsWith(MessageSuffix)))
            {

                var action = type.Name[..^MessageSuffix.Length];

                if (!messages.ContainsKey(action) && FormsOf(type, null) is Forms forms)
                    messages.Add(action, forms);

            }

            foreach (var type in types.Where(type => type.Name.EndsWith(ResponseSuffix)))
            {

                var action = type.Name[..^ResponseSuffix.Length];

                if (!responses.ContainsKey(action) &&
                     requests. TryGetValue(action, out var request) &&
                     FormsOf(type, request.Type) is Forms forms)
                {
                    responses.Add(action, forms);
                }

            }

            // On the wire a message has the name of its action, whatever its class is called.
            foreach (var (className, action) in ActionNames ?? new Dictionary<String, String>())
            {

                if (requests. TryGetValue(className, out var request))
                    requests. TryAdd(action, request);

                if (responses.TryGetValue(className, out var response))
                    responses.TryAdd(action, response);

            }

        }

        #endregion

        #region (private static) FormsOf(Type, RequestType)

        private static Forms? FormsOf(Type Type, Type? RequestType)
        {

            MethodInfo? Parser(String Name, Type Input)

                => Type.GetMethods(BindingFlags.Public | BindingFlags.Static).
                        Where  (method => method.Name       == Name &&
                                          method.ReturnType == typeof(Boolean) &&
                                          method.GetParameters().Any(parameter => parameter.ParameterType == Input) &&
                                          method.GetParameters().Any(parameter => parameter.IsOut && parameter.ParameterType.GetElementType() == Type) &&
                                          method.GetParameters().Any(parameter => parameter.IsOut && parameter.ParameterType.GetElementType() == typeof(String)) &&
                                          (RequestType is null || method.GetParameters().Any(parameter => parameter.ParameterType == RequestType)) &&
                                          method.GetParameters().All(parameter => parameter.IsOut || parameter.HasDefaultValue || Given(parameter.ParameterType, Input, RequestType) || MayBeNull(parameter.ParameterType))).
                        OrderBy(method => method.GetParameters().Length).
                        FirstOrDefault();

            MethodInfo? Writer(String Name, Type Output)

                => Type.GetMethods(BindingFlags.Public | BindingFlags.Instance).
                        Where  (method => method.Name       == Name &&
                                          method.ReturnType == Output &&
                                          method.GetParameters().All(parameter => parameter.HasDefaultValue)).
                        OrderBy(method => method.GetParameters().Length).
                        FirstOrDefault();

            var tryParse      = Parser("TryParse",     typeof(JObject));
            var tryParseCBOR  = Parser("TryParseCBOR", typeof(CBORValue));
            var toJSON        = Writer("ToJSON",       typeof(JObject));
            var toCBOR        = Writer("ToCBOR",       typeof(CBORValue));

            return tryParse     is not null &&
                   tryParseCBOR is not null &&
                   toJSON       is not null &&
                   toCBOR       is not null

                       ? new Forms(Type, tryParse, tryParseCBOR, toJSON, toCBOR)
                       : null;

        }

        /// <summary>
        /// A parameter that is given nothing: a custom parser or serializer some messages
        /// ask for without a default.
        /// </summary>
        private static Boolean MayBeNull(Type ParameterType)

            => !ParameterType.IsValueType ||
                Nullable.GetUnderlyingType(ParameterType) is not null;

        private static Boolean Given(Type ParameterType, Type Input, Type? RequestType)

            => ParameterType == Input                 ||
               ParameterType == typeof(Request_Id)    ||
               ParameterType == typeof(SourceRouting) ||
               ParameterType == typeof(NetworkPath)   ||
               (RequestType is not null && ParameterType == RequestType);

        #endregion

        #region (private static) Read (Method, Input, Request, RequestId, Destination, NetworkPath, out Message, out ErrorResponse)

        private static Boolean Read(Forms                            Forms,
                                    MethodInfo                       Method,
                                    Object                           Input,
                                    Object?                          Request,
                                    Request_Id                       RequestId,
                                    SourceRouting                    Destination,
                                    NetworkPath                      NetworkPath,
                                    [NotNullWhen(true)]  out Object? Message,
                                    [NotNullWhen(false)] out String? ErrorResponse)
        {

            Message        = null;
            ErrorResponse  = null;

            try
            {

                var parameters  = Method.GetParameters();
                var arguments   = new Object?[parameters.Length];

                for (var i = 0; i < parameters.Length; i++)
                {

                    var type = parameters[i].ParameterType;

                    arguments[i] = parameters[i].IsOut                                     ? null
                                 : type == Input.GetType()                                 ? Input
                                 : type == typeof(Request_Id)                              ? RequestId
                                 : type == typeof(SourceRouting)                           ? Destination
                                 : type == typeof(NetworkPath)                             ? NetworkPath
                                 : Request is not null && type == Request.GetType()        ? Request
                                 : parameters[i].HasDefaultValue                           ? parameters[i].DefaultValue
                                 : null;

                }

                var read = Method.Invoke(null, arguments) is true;

                foreach (var parameter in parameters.Where(parameter => parameter.IsOut))
                {

                    if      (parameter.ParameterType.GetElementType() == Forms.Type)
                        Message        = arguments[parameter.Position];

                    else if (parameter.ParameterType.GetElementType() == typeof(String))
                        ErrorResponse  = arguments[parameter.Position] as String;

                }

                if (read && Message is not null)
                    return true;

                Message         = null;
                ErrorResponse ??= $"The {Forms.Type.Name} could not be read!";
                return false;

            }
            catch (Exception e)
            {
                Message        = null;
                ErrorResponse  = $"The {Forms.Type.Name} could not be read: {(e as TargetInvocationException)?.InnerException?.Message ?? e.Message}";
                return false;
            }

        }

        #endregion

        #region (private static) Write(Method, Message)

        private static Object? Write(MethodInfo Method, Object Message)

            => Method.Invoke(
                   Message,
                   [.. Method.GetParameters().Select(parameter => parameter.DefaultValue)]
               );

        #endregion


        #region SignedPayloadOf(Message)

        /// <summary>
        /// What a COSE signature of the given message signs: its CBOR without its
        /// signatures, in the deterministic encoding of RFC 8949, section 4.2.1 - or
        /// null for a message whose class does not read and write both forms.
        ///
        /// It is the CBOR of the message as its class reads it from its JSON, not of
        /// the object a node happens to hold: a point in time is whole milliseconds on
        /// the wire, and a sender that signed the ticks it had in memory would sign
        /// what no receiver ever sees. So the bytes are the same on every node that
        /// has the class of the message, however the message reached it, and a COSE
        /// signature is verified behind a JSON connection as well as behind a CBOR one.
        /// </summary>
        /// <param name="Message">A message.</param>
        public Byte[]? SignedPayloadOf(ISignableMessage Message)
        {

            var request  = Message is IResponse answer
                               ? answer.RequestMessage as IRequest
                               : null;

            // A response is read together with its request: without it there is nothing
            // to remember for the responses that come with theirs.
            var forms    = Message is IResponse && request is null
                               ? FormsOf(Message.GetType(), null)
                               : formsByType.GetOrAdd(
                                     Message.GetType(),
                                     type => FormsOf(type, request?.GetType())
                                 );

            if (forms is null)
                return null;

            var (id, destination, networkPath) = Message switch {
                                                     IRequest  asked    => (asked.  RequestId,  asked.  Destination,  asked.  NetworkPath),
                                                     IResponse          => (request?.RequestId ?? Request_Id.Zero, request?.Destination ?? SourceRouting.Zero, request?.NetworkPath ?? NetworkPath.Empty),
                                                     IMessage  sent     => (sent.   MessageId,  sent.   Destination,  sent.   NetworkPath),
                                                     _                  => (Request_Id.Zero,    SourceRouting.Zero,   NetworkPath.Empty)
                                                 };

            if (!TryWriteJSON(forms, Message, out var json, out _))
                return null;

            // The signatures sign nothing of each other, and are not read for this.
            json.Remove("signatures");

            if (!Read        (forms, forms.TryParse, json, request, id, destination, networkPath, out var asRead, out _) ||
                !TryWriteCBOR(forms, asRead, out var cbor, out _)                                                        ||
                cbor.Kind != CBORValueKind.Map)
            {
                return null;
            }

            return WithoutSignatures(cbor);

        }

        #endregion


        #region SignedPayloadOf(ForwardedMessage)

        /// <summary>
        /// What a COSE signature of a message on its way through this node signs, or null
        /// where its action has no class here: what somebody else's class writes cannot be
        /// known from the JSON alone.
        /// </summary>
        /// <param name="Message">A forwarded message.</param>
        public Byte[]? SignedPayloadOf(AForwardedMessage Message)
        {

            var json = WithoutSignatures(Message.Payload);

            switch (Message)
            {

                case ForwardedJSONRequest request:
                    return KnowsRequest(request.Action) &&
                           TryRequestToCBOR(
                               request.Action,
                               json,
                               request.RequestId,
                               request.Destination,
                               request.NetworkPath,
                               out var requestCBOR,
                               out _,
                               out _
                           )
                               ? WithoutSignatures(requestCBOR)
                               : null;

                // A response is read together with its request.
                case ForwardedJSONResponse { RequestMessage: ForwardedJSONRequest asked } response:
                    return KnowsResponse(asked.Action) &&
                           TryReadRequest(
                               asked.Action,
                               WithoutSignatures(asked.Payload),
                               asked.RequestId,
                               asked.Destination,
                               asked.NetworkPath,
                               out var answered,
                               out _
                           ) &&
                           TryResponseToCBOR(
                               asked.Action,
                               answered,
                               json,
                               asked.RequestId,
                               asked.Destination,
                               asked.NetworkPath,
                               out var responseCBOR,
                               out _
                           )
                               ? WithoutSignatures(responseCBOR)
                               : null;

                case ForwardedJSONSendMessage message:
                    return messages.ContainsKey(message.Action) &&
                           TryMessageToCBOR(
                               message.Action,
                               json,
                               message.MessageId,
                               message.Destination,
                               message.NetworkPath,
                               out var messageCBOR,
                               out _
                           )
                               ? WithoutSignatures(messageCBOR)
                               : null;

                default:
                    return null;

            }

        }

        #endregion

        #region (private static) WithoutSignatures(JSON) / WithoutSignatures(CBOR)

        private static JObject WithoutSignatures(JObject JSON)
        {

            var json = (JObject) JSON.DeepClone();
            json.Remove("signatures");

            return json;

        }

        private static Byte[]? WithoutSignatures(CBORValue CBOR)

            => CBOR.Kind == CBORValueKind.Map
                   ? CBORValue.FromMap(
                         CBOR.AsMap().Where(entry => !(entry.Key.TryGetText(out var key) && key == "signatures"))
                     ).ToByteArray(CBORWriterOptions.Canonical)
                   : null;

        #endregion


        #region RequestContextOf (Action) / ResponseContextOf(Action) / MessageContextOf(Action)

        /// <summary>
        /// The JSON-LD context of the request of the given action, or null for an action
        /// nobody here has a class for.
        /// </summary>
        public JSONLDContext? RequestContextOf (String Action)
            => ContextOf(requests,  Action);

        /// <summary>
        /// The JSON-LD context of the response of the given action, or null.
        /// </summary>
        public JSONLDContext? ResponseContextOf(String Action)
            => ContextOf(responses, Action);

        /// <summary>
        /// The JSON-LD context of the message without an answer of the given action, or null.
        /// </summary>
        public JSONLDContext? MessageContextOf (String Action)
            => ContextOf(messages,  Action);

        private static JSONLDContext? ContextOf(Dictionary<String, Forms>  Known,
                                                String                     Action)

            => Known.TryGetValue(Action, out var forms)
                   ? forms.Type.GetField("DefaultJSONLDContext", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as JSONLDContext?
                   : null;

        #endregion


        #region KnowsRequest (Action)

        /// <summary>
        /// Whether the request of the given action is translated through its class.
        /// </summary>
        /// <param name="Action">The action of an OCPP message.</param>
        public Boolean KnowsRequest(String Action)
            => requests.ContainsKey(Action);

        #endregion

        #region KnowsResponse(Action)

        /// <summary>
        /// Whether the response of the given action is translated through its class.
        /// </summary>
        /// <param name="Action">The action of an OCPP message.</param>
        public Boolean KnowsResponse(String Action)
            => responses.ContainsKey(Action);

        #endregion


        #region TryReadRequest   (Action, JSON, RequestId, Destination, NetworkPath, out Request, out ErrorResponse)

        /// <summary>
        /// Read the request of the given action from its JSON.
        /// </summary>
        public Boolean TryReadRequest(String                           Action,
                                             JObject                          JSON,
                                             Request_Id                       RequestId,
                                             SourceRouting                    Destination,
                                             NetworkPath                      NetworkPath,
                                             [NotNullWhen(true)]  out Object? Request,
                                             [NotNullWhen(false)] out String? ErrorResponse)
        {

            if (requests.TryGetValue(Action, out var forms))
                return Read(forms, forms.TryParse, JSON, null, RequestId, Destination, NetworkPath, out Request, out ErrorResponse);

            Request        = null;
            ErrorResponse  = $"The OCPP message '{Action}' has no CBOR form!";
            return false;

        }

        #endregion

        #region TryRequestToCBOR (Action, JSON, RequestId, Destination, NetworkPath, out CBOR, out Request, out ErrorResponse)

        /// <summary>
        /// The CBOR of the request of the given action, from its JSON, and the request itself.
        ///
        /// An action nobody here has a class for - a message of a vendor, or of a version
        /// this node does not know, on its way through a node that forwards it - is
        /// carried blind: as what its JSON says, value by value. There is no request
        /// then, and its response is carried the same way.
        /// </summary>
        /// <param name="Request">The request as its class read it, or null for a request that is carried blind.</param>
        public Boolean TryRequestToCBOR(String                           Action,
                                               JObject                          JSON,
                                               Request_Id                       RequestId,
                                               SourceRouting                    Destination,
                                               NetworkPath                      NetworkPath,
                                               out CBORValue                    CBOR,
                                               out Object?                      Request,
                                               [NotNullWhen(false)] out String? ErrorResponse)
        {

            CBOR     = default;
            Request  = null;

            if (!requests.TryGetValue(Action, out var forms))
                return TryBlindCBOR(Action, JSON, out CBOR, out ErrorResponse);

            if (!Read(forms, forms.TryParse, JSON, null, RequestId, Destination, NetworkPath, out Request, out ErrorResponse))
                return false;

            return TryWriteCBOR(forms, Request, out CBOR, out ErrorResponse);

        }

        #endregion

        #region TryRequestToJSON (Action, CBOR, RequestId, Destination, NetworkPath, out JSON, out Request, out ErrorResponse)

        /// <summary>
        /// The JSON of the request of the given action, from its CBOR, and the request itself.
        /// An action nobody here has a class for is read blind, as it was written.
        /// </summary>
        /// <param name="Request">The request as its class read it, or null for a request that is carried blind.</param>
        public Boolean TryRequestToJSON(String                            Action,
                                               CBORValue                         CBOR,
                                               Request_Id                        RequestId,
                                               SourceRouting                     Destination,
                                               NetworkPath                       NetworkPath,
                                               [NotNullWhen(true)]  out JObject? JSON,
                                               out Object?                       Request,
                                               [NotNullWhen(false)] out String?  ErrorResponse)
        {

            JSON     = null;
            Request  = null;

            if (!requests.TryGetValue(Action, out var forms))
                return TryBlindJSON(Action, CBOR, out JSON, out ErrorResponse);

            if (!Read(forms, forms.TryParseCBOR, CBOR, null, RequestId, Destination, NetworkPath, out Request, out ErrorResponse))
                return false;

            return TryWriteJSON(forms, Request, out JSON, out ErrorResponse);

        }

        #endregion

        #region TryResponseToCBOR(Action, Request, JSON, Destination, NetworkPath, out CBOR, out ErrorResponse)

        /// <summary>
        /// The CBOR of the response of the given action, from its JSON.
        /// </summary>
        /// <param name="Action">The action of the request.</param>
        /// <param name="Request">The request that is answered, as TryReadRequest or TryRequestToJSON gave it: null for a request that was carried blind, whose response is carried blind as well.</param>
        /// <param name="JSON">The JSON of the response.</param>
        public Boolean TryResponseToCBOR(String                           Action,
                                                Object?                          Request,
                                                JObject                          JSON,
                                                Request_Id                       RequestId,
                                                SourceRouting                    Destination,
                                                NetworkPath                      NetworkPath,
                                                out CBORValue                    CBOR,
                                                [NotNullWhen(false)] out String? ErrorResponse)
        {

            CBOR = default;

            if (Request is null)
                return TryBlindCBOR(Action, JSON, out CBOR, out ErrorResponse);

            if (!responses.TryGetValue(Action, out var forms))
            {
                ErrorResponse = $"The response to the OCPP message '{Action}' has no CBOR form!";
                return false;
            }

            if (!Read(forms, forms.TryParse, JSON, Request, RequestId, Destination, NetworkPath, out var response, out ErrorResponse))
                return false;

            return TryWriteCBOR(forms, response, out CBOR, out ErrorResponse);

        }

        #endregion

        #region TryResponseToJSON(Action, Request, CBOR, Destination, NetworkPath, out JSON, out ErrorResponse)

        /// <summary>
        /// The JSON of the response of the given action, from its CBOR.
        /// </summary>
        /// <param name="Action">The action of the request.</param>
        /// <param name="Request">The request that is answered, as TryReadRequest or TryRequestToJSON gave it: null for a request that was carried blind, whose response is read blind as well.</param>
        /// <param name="CBOR">The CBOR of the response.</param>
        public Boolean TryResponseToJSON(String                            Action,
                                                Object?                           Request,
                                                CBORValue                         CBOR,
                                                Request_Id                        RequestId,
                                                SourceRouting                     Destination,
                                                NetworkPath                       NetworkPath,
                                                [NotNullWhen(true)]  out JObject? JSON,
                                                [NotNullWhen(false)] out String?  ErrorResponse)
        {

            JSON = null;

            if (Request is null)
                return TryBlindJSON(Action, CBOR, out JSON, out ErrorResponse);

            if (!responses.TryGetValue(Action, out var forms))
            {
                ErrorResponse = $"The response to the OCPP message '{Action}' has no CBOR form!";
                return false;
            }

            if (!Read(forms, forms.TryParseCBOR, CBOR, Request, RequestId, Destination, NetworkPath, out var response, out ErrorResponse))
                return false;

            return TryWriteJSON(forms, response, out JSON, out ErrorResponse);

        }

        #endregion


        #region TryMessageToCBOR (Action, JSON, MessageId, Destination, NetworkPath, out CBOR, out ErrorResponse)

        /// <summary>
        /// The CBOR of a message without an answer, from its JSON.
        ///
        /// A message whose class writes no CBOR is carried as what its JSON says, value by
        /// value: texts, numbers and truth values, with nothing of what CBOR could say better.
        /// Whoever receives it reads it back the same way.
        /// </summary>
        public Boolean TryMessageToCBOR(String                           Action,
                                               JObject                          JSON,
                                               Request_Id                       MessageId,
                                               SourceRouting                    Destination,
                                               NetworkPath                      NetworkPath,
                                               out CBORValue                    CBOR,
                                               [NotNullWhen(false)] out String? ErrorResponse)
        {

            CBOR = default;

            if (messages.TryGetValue(Action, out var forms))
                return Read        (forms, forms.TryParse, JSON, null, MessageId, Destination, NetworkPath, out var message, out ErrorResponse) &&
                       TryWriteCBOR(forms, message, out CBOR, out ErrorResponse);

            try
            {
                CBOR           = CBORJSON.ToCBOR(JSON);
                ErrorResponse  = null;
                return true;
            }
            catch (Exception e)
            {
                ErrorResponse  = $"The OCPP message '{Action}' could not be written as CBOR: {e.Message}";
                return false;
            }

        }

        #endregion

        #region TryMessageToJSON (Action, CBOR, MessageId, Destination, NetworkPath, out JSON, out ErrorResponse)

        /// <summary>
        /// The JSON of a message without an answer, from its CBOR.
        /// </summary>
        public Boolean TryMessageToJSON(String                            Action,
                                               CBORValue                         CBOR,
                                               Request_Id                        MessageId,
                                               SourceRouting                     Destination,
                                               NetworkPath                       NetworkPath,
                                               [NotNullWhen(true)]  out JObject? JSON,
                                               [NotNullWhen(false)] out String?  ErrorResponse)
        {

            JSON = null;

            if (messages.TryGetValue(Action, out var forms))
                return Read        (forms, forms.TryParseCBOR, CBOR, null, MessageId, Destination, NetworkPath, out var message, out ErrorResponse) &&
                       TryWriteJSON(forms, message, out JSON, out ErrorResponse);

            try
            {

                JSON = CBORJSON.ToJSON(CBOR) as JObject;

                if (JSON is not null)
                {
                    ErrorResponse = null;
                    return true;
                }

                ErrorResponse = $"The OCPP message '{Action}' is no map!";
                return false;

            }
            catch (Exception e)
            {
                ErrorResponse = $"The OCPP message '{Action}' could not be read from CBOR: {e.Message}";
                return false;
            }

        }

        #endregion


        #region (private static) TryBlindCBOR(Action, JSON, out CBOR, out ErrorResponse)

        /// <summary>
        /// What the given JSON says, value by value: texts, numbers and truth values,
        /// with nothing of what CBOR could say better.
        /// </summary>
        private static Boolean TryBlindCBOR(String                           Action,
                                            JObject                          JSON,
                                            out CBORValue                    CBOR,
                                            [NotNullWhen(false)] out String? ErrorResponse)
        {

            try
            {
                CBOR           = CBORJSON.ToCBOR(JSON);
                ErrorResponse  = null;
                return true;
            }
            catch (Exception e)
            {
                CBOR           = default;
                ErrorResponse  = $"The OCPP message '{Action}' could not be written as CBOR: {e.Message}";
                return false;
            }

        }

        #endregion

        #region (private static) TryBlindJSON(Action, CBOR, out JSON, out ErrorResponse)

        /// <summary>
        /// What the given CBOR says, value by value.
        /// </summary>
        private static Boolean TryBlindJSON(String                            Action,
                                            CBORValue                         CBOR,
                                            [NotNullWhen(true)]  out JObject? JSON,
                                            [NotNullWhen(false)] out String?  ErrorResponse)
        {

            try
            {

                JSON = CBORJSON.ToJSON(CBOR) as JObject;

                if (JSON is not null)
                {
                    ErrorResponse = null;
                    return true;
                }

                ErrorResponse = $"The OCPP message '{Action}' is no CBOR map!";
                return false;

            }
            catch (Exception e)
            {
                JSON           = null;
                ErrorResponse  = $"The OCPP message '{Action}' could not be read from CBOR: {e.Message}";
                return false;
            }

        }

        #endregion

        #region (private static) TryWriteCBOR(Forms, Message, out CBOR, out ErrorResponse)

        private static Boolean TryWriteCBOR(Forms                            Forms,
                                            Object                           Message,
                                            out CBORValue                    CBOR,
                                            [NotNullWhen(false)] out String? ErrorResponse)
        {

            try
            {

                if (Write(Forms.ToCBOR, Message) is CBORValue cbor)
                {
                    CBOR           = cbor;
                    ErrorResponse  = null;
                    return true;
                }

                CBOR           = default;
                ErrorResponse  = $"The {Forms.Type.Name} was not written as CBOR!";
                return false;

            }
            catch (Exception e)
            {
                CBOR           = default;
                ErrorResponse  = $"The {Forms.Type.Name} could not be written as CBOR: {(e as TargetInvocationException)?.InnerException?.Message ?? e.Message}";
                return false;
            }

        }

        #endregion

        #region (private static) TryWriteJSON(Forms, Message, out JSON, out ErrorResponse)

        private static Boolean TryWriteJSON(Forms                             Forms,
                                            Object                            Message,
                                            [NotNullWhen(true)]  out JObject? JSON,
                                            [NotNullWhen(false)] out String?  ErrorResponse)
        {

            try
            {

                JSON = Write(Forms.ToJSON, Message) as JObject;

                if (JSON is not null)
                {
                    ErrorResponse = null;
                    return true;
                }

                ErrorResponse = $"The {Forms.Type.Name} was not written as JSON!";
                return false;

            }
            catch (Exception e)
            {
                JSON           = null;
                ErrorResponse  = $"The {Forms.Type.Name} could not be written as JSON: {(e as TargetInvocationException)?.InnerException?.Message ?? e.Message}";
                return false;
            }

        }

        #endregion

    }

}
