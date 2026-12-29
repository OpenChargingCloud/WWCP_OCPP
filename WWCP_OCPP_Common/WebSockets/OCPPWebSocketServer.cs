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

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.DNS;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.Sockets;
using org.GraphDefined.Vanaheimr.Hermod.TCP;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;
using org.GraphDefined.Vanaheimr.Hermod.Messaging;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.WebSockets;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPP.WebSockets
{

    /// <summary>
    /// The OCPP HTTP WebSocket server.
    /// </summary>
    public partial class OCPPWebSocketServer : WWCPWebSocketServer,
                                               IOCPPWebSocketServer
    {

        #region Data

        /// <summary>
        /// The default HTTP server name.
        /// </summary>
        public new const   String                                              DefaultHTTPServiceName  = $"GraphDefined OCPP WebSocket Server";

        protected readonly ConcurrentDictionary<Request_Id, SendRequestState>  requests                = [];

        public new const   String                                              LogfileName             = "CSMSWSServer.log";

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new OCPP HTTP WebSocket server.
        /// </summary>
        /// <param name="NetworkingNode">The parent networking node.</param>
        /// 
        /// <param name="HTTPServiceName">An optional identification string for the HTTP service.</param>
        /// <param name="IPAddress">An IP address to listen on.</param>
        /// <param name="TCPPort">An optional TCP port for the HTTP server.</param>
        /// <param name="Description">An optional description of this HTTP WebSocket service.</param>
        /// 
        /// <param name="RequireAuthentication">Require a HTTP Basic Authentication of all charging boxes.</param>
        /// 
        /// <param name="DNSClient">An optional DNS client to use.</param>
        /// <param name="AutoStart">Start the server immediately.</param>
        public OCPPWebSocketServer(NetworkingNode.INetworkingNode                                  NetworkingNode,

                                   String?                                                         HTTPServiceName              = DefaultHTTPServiceName,
                                   IPAddress?                                                     IPAddress                    = null,
                                   IPPort?                                                         TCPPort                      = null,
                                   I18NString?                                                     Description                  = null,

                                   Boolean                                                         RequireAuthentication        = true,
                                   IEnumerable<String>?                                            SecWebSocketProtocols        = null,
                                   SubprotocolSelectorDelegate?                                    SubprotocolSelector          = null,
                                   Boolean                                                         DisableWebSocketPings        = false,
                                   TimeSpan?                                                       WebSocketPingEvery           = null,
                                   TimeSpan?                                                       SlowNetworkSimulationDelay   = null,

                                   ServerCertificateSelectorDelegate?                              ServerCertificateSelector    = null,
                                   RemoteTLSClientCertificateValidationHandler<ITCPServer>?        ClientCertificateValidator   = null,
                                   LocalCertificateSelectionHandler?                               LocalCertificateSelector     = null,
                                   SslProtocols?                                                   AllowedTLSProtocols          = null,
                                   Boolean?                                                        ClientCertificateRequired    = null,
                                   Boolean?                                                        CheckCertificateRevocation   = null,

                                   //ServerThreadNameCreatorDelegate?                                ServerThreadNameCreator      = null,
                                   //ServerThreadPriorityDelegate?                                   ServerThreadPrioritySetter   = null,
                                   Boolean?                                                        ServerThreadIsBackground     = null,
                                   //ConnectionIdBuilder?                                            ConnectionIdBuilder          = null,
                                   TimeSpan?                                                       ConnectionTimeout            = null,
                                   UInt32?                                                         MaxClientConnections         = null,

                                   IDNSClient?                                                     DNSClient                    = null,
                                   Boolean                                                         AutoStart                    = true)

            : base(NetworkingNode,

                   IPAddress,
                   TCPPort,
                   HTTPServiceName ?? DefaultHTTPServiceName,
                   Description,

                   RequireAuthentication,
                   SecWebSocketProtocols ?? throw new ArgumentNullException(nameof(SecWebSocketProtocols), "The given enumeration of accepted OCPP versions must not be null!"),
                   SubprotocolSelector,
                   DisableWebSocketPings,
                   WebSocketPingEvery,
                   SlowNetworkSimulationDelay,

                   ServerCertificateSelector:    ServerCertificateSelector,
                   ClientCertificateValidator:   ClientCertificateValidator,
                   LocalCertificateSelector:     LocalCertificateSelector,
                   AllowedTLSProtocols:          AllowedTLSProtocols,
                   ClientCertificateRequired:    ClientCertificateRequired,
                   CheckCertificateRevocation:   CheckCertificateRevocation,

                   //ServerThreadNameCreator,
                   //ServerThreadPrioritySetter,
                   //ServerThreadIsBackground,
                   //ConnectionIdBuilder,
                   //ConnectionTimeout,
                   MaxClientConnections:         MaxClientConnections,

                   DNSClient:                    DNSClient,
                   AutoStart:                    false)

        {

            // Its binary frames are CBOR, where the subprotocol says so - "ocpp2.1cbor".
            SubprotocolIsCBOR = OCPPSubprotocols.IsCBOR;

            //this.Logger       = new ChargePointwebsocketClient.CPClientLogger(this,
            //                                                                  LoggingPath,
            //                                                                  LoggingContext,
            //                                                                  LogfileCreator);

            //if (AutoStart)
            //    Start();

        }

        #endregion


        // Authentication

        #region (protected override) BasicCredentialsAreKnown(BasicAuthentication, Request)

        /// <summary>
        /// Whether the credentials of an HTTP Basic Authentication are ones this
        /// server knows. The AuthorizationKey of OCPP 1.6 is taken in both forms:
        /// as the text it is configured as, and as the octets this text stands for.
        /// </summary>
        /// <remarks>
        /// OCPP-J 1.6, 6.2.2, sends the octets, and its AuthorizationKey is their
        /// hexadecimal representation; the security whitepaper, edition 3, 2.3,
        /// shows the AuthorizationKey itself in the header.
        ///
        /// In OCPP 2.1 a password is text, and nothing else: the octets are taken
        /// from whoever offers a subprotocol of OCPP 1.6 only.
        /// </remarks>
        /// <param name="BasicAuthentication">The credentials, read as UTF-8.</param>
        /// <param name="Request">The request they came with.</param>
        protected override Boolean BasicCredentialsAreKnown(HTTPBasicAuthentication  BasicAuthentication,
                                                            HTTPRequest              Request)
        {

            if (base.BasicCredentialsAreKnown(BasicAuthentication, Request))
                return true;

            if (!Request.SecWebSocketProtocol.Any(subprotocol => OCPPSubprotocols.JSONOf(subprotocol) == "ocpp1.6") ||
                !ClientLogins.TryGetValue(BasicAuthentication.Username, out var authorizationKey)                   ||
                AuthorizationKeyOf(Request) is not Byte[] octets)
            {
                return false;
            }

            // Only a hash of the configured text is known, so not whether its digits are capital letters.
            return authorizationKey.Verify(Convert.ToHexString     (octets)) ||
                   authorizationKey.Verify(Convert.ToHexStringLower(octets));

        }

        #endregion

        #region (private static) AuthorizationKeyOf(Request)

        /// <summary>
        /// The octets of the password of the given request, when they may be an
        /// AuthorizationKey: 16 up to 20 (security whitepaper, edition 3, A00.FR.205).
        /// </summary>
        /// <param name="Request">A request with an HTTP Basic Authentication.</param>
        private static Byte[]? AuthorizationKeyOf(HTTPRequest Request)
        {

            var parts = Request.GetHeaderField("Authorization")?.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (parts?.Length != 2)
                return null;

            var credentials = new Byte[parts[1].Length];

            if (!Convert.TryFromBase64String(parts[1], credentials, out var length))
                return null;

            var colon = Array.IndexOf(credentials, (Byte) ':', 0, length);

            return colon >= 0 && length - colon - 1 is >= 16 and <= 20
                       ? credentials[(colon + 1)..length]
                       : null;

        }

        #endregion


        // Send data...

        #region SendJSONRequest         (JSONRequestMessage)

        /// <summary>
        /// Send (and forget) the given JSON OCPP request message.
        /// </summary>
        /// <param name="JSONRequestMessage">A JSON OCPP request message.</param>
        public async Task<SentMessageResult> SendJSONRequest(OCPP_JSONRequestMessage JSONRequestMessage)
        {

            try
            {

                foreach (var webSocketConnection in GetConnectionsFor(JSONRequestMessage.Destination.Next))
                {

                    // A connection that agreed on a CBOR subprotocol carries CBOR, and nothing else.
                    if (webSocketConnection.SpeaksCBOR())
                        continue;

                    JSONRequestMessage.NetworkingMode = webSocketConnection.TryGetCustomDataAs<NetworkingMode>(WebSocketKeys.NetworkingMode)
                                                            ?? NetworkingMode.Standard;

                    var sentMessageResult = await SendJSONMessage(
                                                      webSocketConnection,
                                                      JSONRequestMessage.ToJSON(),
                                                      JSONRequestMessage.RequestTimestamp,
                                                      JSONRequestMessage.EventTrackingId,
                                                      JSONRequestMessage.CancellationToken
                                                  );

                    if (sentMessageResult.Result == SentMessageResults.Success)
                        return sentMessageResult;

                    RemoveConnection(webSocketConnection);

                }

                return SentMessageResult.UnknownClient();

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e);
            }

        }

        #endregion

        #region (private) ConnectionsFor(Destination, Over)

        /// <summary>
        /// The connections a message goes over: the given one alone, where one is given and is
        /// this server's - alive or not, as an answer for the one that asked goes to nobody else -,
        /// and the connections of its destination otherwise.
        /// </summary>
        private IEnumerable<WebSocketServerConnection> ConnectionsFor(NetworkingNode_Id           Destination,
                                                                      WebSocketServerConnection?  Over)

            => Over is not null && ReferenceEquals(Over.WebSocketServer, this)
                   ? Over.IsAlive ? [ Over ] : []
                   : GetConnectionsFor(Destination);

        #endregion

        #region SendJSONResponse        (JSONResponseMessage)

        /// <summary>
        /// Send (and forget) the given JSON OCPP response message.
        /// </summary>
        /// <param name="JSONResponseMessage">A JSON OCPP response message.</param>
        public Task<SentMessageResult> SendJSONResponse(OCPP_JSONResponseMessage JSONResponseMessage)

            => SendJSONResponse(JSONResponseMessage, null);

        /// <summary>
        /// Send (and forget) the given message over the given connection of this server, where
        /// one is given: the one the request it answers came over - whatever its destination
        /// names, which may lead to another connection of this server.
        /// </summary>
        /// <param name="JSONResponseMessage">The message.</param>
        /// <param name="Over">The connection the request it answers came over, or null for the connections of its destination.</param>
        public async Task<SentMessageResult> SendJSONResponse(OCPP_JSONResponseMessage  JSONResponseMessage,
                                                         WebSocketServerConnection?  Over)
        {

            try
            {

                foreach (var webSocketConnection in ConnectionsFor(JSONResponseMessage.Destination.Next, Over))
                {

                    // A connection that agreed on a CBOR subprotocol carries CBOR, and nothing else.
                    if (webSocketConnection.SpeaksCBOR())
                        continue;

                    JSONResponseMessage.NetworkingMode = webSocketConnection.TryGetCustomDataAs<NetworkingMode>(WebSocketKeys.NetworkingMode)
                                                             ?? NetworkingMode.Standard;

                    var sentMessageResult = await SendJSONMessage(
                                                      webSocketConnection,
                                                      JSONResponseMessage.ToJSON(),
                                                      JSONResponseMessage.ResponseTimestamp,
                                                      JSONResponseMessage.EventTrackingId,
                                                      JSONResponseMessage.CancellationToken
                                                  );

                    if (sentMessageResult.Result == SentMessageResults.Success)
                        return sentMessageResult;

                    RemoveConnection(webSocketConnection);

                }

                return SentMessageResult.UnknownClient();

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e);
            }

        }

        #endregion

        #region SendJSONRequestError    (JSONRequestErrorMessage)

        /// <summary>
        /// Send (and forget) the given JSON OCPP error message.
        /// </summary>
        /// <param name="JSONRequestErrorMessage">A JSON OCPP error message.</param>
        public Task<SentMessageResult> SendJSONRequestError(OCPP_JSONRequestErrorMessage JSONRequestErrorMessage)

            => SendJSONRequestError(JSONRequestErrorMessage, null);

        /// <summary>
        /// Send (and forget) the given message over the given connection of this server, where
        /// one is given: the one the request it answers came over - whatever its destination
        /// names, which may lead to another connection of this server.
        /// </summary>
        /// <param name="JSONRequestErrorMessage">The message.</param>
        /// <param name="Over">The connection the request it answers came over, or null for the connections of its destination.</param>
        public async Task<SentMessageResult> SendJSONRequestError(OCPP_JSONRequestErrorMessage  JSONRequestErrorMessage,
                                                         WebSocketServerConnection?  Over)
        {

            try
            {

                foreach (var webSocketConnection in ConnectionsFor(JSONRequestErrorMessage.Destination.Next, Over))
                {

                    // A connection that agreed on a CBOR subprotocol carries CBOR, and nothing else.
                    if (webSocketConnection.SpeaksCBOR())
                        continue;

                    JSONRequestErrorMessage.NetworkingMode = webSocketConnection.TryGetCustomDataAs<NetworkingMode>(WebSocketKeys.NetworkingMode)
                                                                 ?? NetworkingMode.Standard;

                    var sentMessageResult = await SendJSONMessage(
                                                      webSocketConnection,
                                                      JSONRequestErrorMessage.ToJSON(),
                                                      JSONRequestErrorMessage.ResponseTimestamp,
                                                      JSONRequestErrorMessage.EventTrackingId,
                                                      JSONRequestErrorMessage.CancellationToken
                                                  );

                    if (sentMessageResult.Result == SentMessageResults.Success)
                        return sentMessageResult;

                    RemoveConnection(webSocketConnection);

                }

                return SentMessageResult.UnknownClient();

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e);
            }

        }

        #endregion

        #region SendJSONResponseError   (JSONResponseErrorMessage)

        /// <summary>
        /// Send (and forget) the given JSON OCPP error message.
        /// </summary>
        /// <param name="JSONResponseErrorMessage">A JSON OCPP error message.</param>
        public async Task<SentMessageResult> SendJSONResponseError(OCPP_JSONResponseErrorMessage JSONResponseErrorMessage)
        {

            try
            {

                foreach (var webSocketConnection in GetConnectionsFor(JSONResponseErrorMessage.Destination.Next))
                {

                    // A connection that agreed on a CBOR subprotocol carries CBOR, and nothing else.
                    if (webSocketConnection.SpeaksCBOR())
                        continue;

                    JSONResponseErrorMessage.NetworkingMode = webSocketConnection.TryGetCustomDataAs<NetworkingMode>(WebSocketKeys.NetworkingMode)
                                                                  ?? NetworkingMode.Standard;

                    var sentMessageResult = await SendJSONMessage(
                                                      webSocketConnection,
                                                      JSONResponseErrorMessage.ToJSON(),
                                                      JSONResponseErrorMessage.ResponseTimestamp,
                                                      JSONResponseErrorMessage.EventTrackingId,
                                                      JSONResponseErrorMessage.CancellationToken
                                                  );

                    if (sentMessageResult.Result == SentMessageResults.Success)
                        return sentMessageResult;

                    RemoveConnection(webSocketConnection);

                }

                return SentMessageResult.UnknownClient();

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e);
            }

        }

        #endregion

        #region SendJSONSendMessage     (JSONSendMessage)

        /// <summary>
        /// Send (and forget) the given JSON OCPP send message.
        /// </summary>
        /// <param name="JSONSendMessage">A JSON OCPP send message.</param>
        public async Task<SentMessageResult> SendJSONSendMessage(OCPP_JSONSendMessage JSONSendMessage)
        {

            try
            {

                foreach (var webSocketConnection in GetConnectionsFor(JSONSendMessage.Destination.Next))
                {

                    // A connection that agreed on a CBOR subprotocol carries CBOR, and nothing else.
                    if (webSocketConnection.SpeaksCBOR())
                        continue;

                    JSONSendMessage.NetworkingMode = webSocketConnection.TryGetCustomDataAs<NetworkingMode>(WebSocketKeys.NetworkingMode)
                                                         ?? NetworkingMode.Standard;

                    var sentMessageResult = await SendJSONMessage(
                                                      webSocketConnection,
                                                      JSONSendMessage.ToJSON(),
                                                      JSONSendMessage.MessageTimestamp,
                                                      JSONSendMessage.EventTrackingId,
                                                      JSONSendMessage.CancellationToken
                                                  );

                    if (sentMessageResult.Result == SentMessageResults.Success)
                        return sentMessageResult;

                    RemoveConnection(webSocketConnection);

                }

                return SentMessageResult.UnknownClient();

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e);
            }

        }

        #endregion


        #region SendBinaryRequest       (BinaryRequestMessage)

        /// <summary>
        /// Send (and forget) the given binary OCPP request message.
        /// </summary>
        /// <param name="BinaryRequestMessage">A binary OCPP request message.</param>
        public async Task<SentMessageResult> SendBinaryRequest(OCPP_BinaryRequestMessage BinaryRequestMessage)
        {

            try
            {

                foreach (var webSocketConnection in GetConnectionsFor(BinaryRequestMessage.Destination.Next))
                {

                    // A connection that agreed on a CBOR subprotocol carries CBOR, and nothing else.
                    if (webSocketConnection.SpeaksCBOR())
                        continue;

                    BinaryRequestMessage.NetworkingMode = webSocketConnection.TryGetCustomDataAs<NetworkingMode>(WebSocketKeys.NetworkingMode)
                                                              ?? NetworkingMode.Standard;

                    var sentMessageResult = await SendBinaryMessage(
                                                      webSocketConnection,
                                                      BinaryRequestMessage.ToByteArray(),
                                                      BinaryRequestMessage.RequestTimestamp,
                                                      BinaryRequestMessage.EventTrackingId,
                                                      BinaryRequestMessage.CancellationToken
                                                  );

                    if (sentMessageResult.Result == SentMessageResults.Success)
                        return sentMessageResult;

                    RemoveConnection(webSocketConnection);

                }

                return SentMessageResult.UnknownClient();

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e);
            }

        }

        #endregion

        #region SendBinaryResponse      (BinaryResponseMessage)

        /// <summary>
        /// Send (and forget) the given binary OCPP response message.
        /// </summary>
        /// <param name="BinaryResponseMessage">A binary OCPP response message.</param>
        public Task<SentMessageResult> SendBinaryResponse(OCPP_BinaryResponseMessage BinaryResponseMessage)

            => SendBinaryResponse(BinaryResponseMessage, null);

        /// <summary>
        /// Send (and forget) the given message over the given connection of this server, where
        /// one is given: the one the request it answers came over - whatever its destination
        /// names, which may lead to another connection of this server.
        /// </summary>
        /// <param name="BinaryResponseMessage">The message.</param>
        /// <param name="Over">The connection the request it answers came over, or null for the connections of its destination.</param>
        public async Task<SentMessageResult> SendBinaryResponse(OCPP_BinaryResponseMessage  BinaryResponseMessage,
                                                         WebSocketServerConnection?  Over)
        {

            try
            {

                foreach (var webSocketConnection in ConnectionsFor(BinaryResponseMessage.Destination.Next, Over))
                {

                    // A connection that agreed on a CBOR subprotocol carries CBOR, and nothing else.
                    if (webSocketConnection.SpeaksCBOR())
                        continue;

                    BinaryResponseMessage.NetworkingMode = webSocketConnection.TryGetCustomDataAs<NetworkingMode>(WebSocketKeys.NetworkingMode)
                                                               ?? NetworkingMode.Standard;

                    var sentMessageResult = await SendBinaryMessage(
                                                      webSocketConnection,
                                                      BinaryResponseMessage.ToByteArray(),
                                                      BinaryResponseMessage.ResponseTimestamp,
                                                      BinaryResponseMessage.EventTrackingId,
                                                      BinaryResponseMessage.CancellationToken
                                                  );

                    if (sentMessageResult.Result == SentMessageResults.Success)
                        return sentMessageResult;

                    RemoveConnection(webSocketConnection);

                }

                return SentMessageResult.UnknownClient();

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e);
            }

        }

        #endregion

        #region SendBinaryRequestError  (BinaryRequestErrorMessage)

        /// <summary>
        /// Send (and forget) the given binary OCPP error message.
        /// </summary>
        /// <param name="BinaryRequestErrorMessage">A binary OCPP error message.</param>
        public Task<SentMessageResult> SendBinaryRequestError(OCPP_BinaryRequestErrorMessage BinaryRequestErrorMessage)

            => SendBinaryRequestError(BinaryRequestErrorMessage, null);

        /// <summary>
        /// Send (and forget) the given message over the given connection of this server, where
        /// one is given: the one the request it answers came over - whatever its destination
        /// names, which may lead to another connection of this server.
        /// </summary>
        /// <param name="BinaryRequestErrorMessage">The message.</param>
        /// <param name="Over">The connection the request it answers came over, or null for the connections of its destination.</param>
        public async Task<SentMessageResult> SendBinaryRequestError(OCPP_BinaryRequestErrorMessage  BinaryRequestErrorMessage,
                                                         WebSocketServerConnection?  Over)
        {

            try
            {

                foreach (var webSocketConnection in ConnectionsFor(BinaryRequestErrorMessage.Destination.Next, Over))
                {

                    // A connection that agreed on a CBOR subprotocol carries CBOR, and nothing else.
                    if (webSocketConnection.SpeaksCBOR())
                        continue;

                    BinaryRequestErrorMessage.NetworkingMode = webSocketConnection.TryGetCustomDataAs<NetworkingMode>(WebSocketKeys.NetworkingMode)
                                                                   ?? NetworkingMode.Standard;

                    var sentMessageResult = await SendBinaryMessage(
                                                      webSocketConnection,
                                                      BinaryRequestErrorMessage.ToByteArray(),
                                                      BinaryRequestErrorMessage.ResponseTimestamp,
                                                      BinaryRequestErrorMessage.EventTrackingId,
                                                      BinaryRequestErrorMessage.CancellationToken
                                                  );

                    if (sentMessageResult.Result == SentMessageResults.Success)
                        return sentMessageResult;

                    RemoveConnection(webSocketConnection);

                }

                return SentMessageResult.UnknownClient();

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e);
            }

        }

        #endregion

        #region SendBinaryResponseError (BinaryResponseErrorMessage)

        /// <summary>
        /// Send (and forget) the given binary OCPP error message.
        /// </summary>
        /// <param name="BinaryResponseErrorMessage">A binary OCPP error message.</param>
        public async Task<SentMessageResult> SendBinaryResponseError(OCPP_BinaryResponseErrorMessage BinaryResponseErrorMessage)
        {

            try
            {

                foreach (var webSocketConnection in GetConnectionsFor(BinaryResponseErrorMessage.Destination.Next))
                {

                    // A connection that agreed on a CBOR subprotocol carries CBOR, and nothing else.
                    if (webSocketConnection.SpeaksCBOR())
                        continue;

                    BinaryResponseErrorMessage.NetworkingMode = webSocketConnection.TryGetCustomDataAs<NetworkingMode>(WebSocketKeys.NetworkingMode)
                                                                    ?? NetworkingMode.Standard;

                    var sentMessageResult = await SendBinaryMessage(
                                                      webSocketConnection,
                                                      BinaryResponseErrorMessage.ToByteArray(),
                                                      BinaryResponseErrorMessage.ResponseTimestamp,
                                                      BinaryResponseErrorMessage.EventTrackingId,
                                                      BinaryResponseErrorMessage.CancellationToken
                                                  );

                    if (sentMessageResult.Result == SentMessageResults.Success)
                        return sentMessageResult;

                    RemoveConnection(webSocketConnection);

                }

                return SentMessageResult.UnknownClient();

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e);
            }

        }

        #endregion

        #region SendBinarySendMessage   (BinarySendMessage)

        /// <summary>
        /// Send (and forget) the given binary OCPP send message.
        /// </summary>
        /// <param name="BinarySendMessage">A binary OCPP send message.</param>
        public async Task<SentMessageResult> SendBinarySendMessage(OCPP_BinarySendMessage BinarySendMessage)
        {

            try
            {

                foreach (var webSocketConnection in GetConnectionsFor(BinarySendMessage.Destination.Next))
                {

                    // A connection that agreed on a CBOR subprotocol carries CBOR, and nothing else.
                    if (webSocketConnection.SpeaksCBOR())
                        continue;

                    BinarySendMessage.NetworkingMode = webSocketConnection.TryGetCustomDataAs<NetworkingMode>(WebSocketKeys.NetworkingMode)
                                                           ?? NetworkingMode.Standard;

                    var sentMessageResult = await SendBinaryMessage(
                                                      webSocketConnection,
                                                      BinarySendMessage.ToByteArray(),
                                                      BinarySendMessage.MessageTimestamp,
                                                      BinarySendMessage.EventTrackingId,
                                                      BinarySendMessage.CancellationToken
                                                  );

                    if (sentMessageResult.Result == SentMessageResults.Success)
                        return sentMessageResult;

                    RemoveConnection(webSocketConnection);

                }

                return SentMessageResult.UnknownClient();

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e);
            }

        }

        #endregion



        #region (private) LogEvent(Logger, LogHandler, ...)

        private async Task LogEvent<TDelegate>(TDelegate?                                         Logger,
                                               Func<TDelegate, Task>                              LogHandler,
                                               [CallerArgumentExpression(nameof(Logger))] String  EventName     = "",
                                               [CallerMemberName()]                       String  OCPPCommand   = "")

            where TDelegate : Delegate

        {
            if (Logger is not null)
            {
                try
                {

                    await Task.WhenAll(
                              Logger.GetInvocationList().
                                     OfType<TDelegate>().
                                     Select(LogHandler)
                          );

                }
                catch (Exception e)
                {
                    await HandleErrors(nameof(OCPPWebSocketClient), $"{OCPPCommand}.{EventName}", e);
                }
            }
        }

        #endregion

        #region (private) HandleErrors(Module, Caller, ErrorResponse)

        private Task HandleErrors(String  Module,
                                  String  Caller,
                                  String  ErrorResponse)
        {

            DebugX.Log($"{Module}.{Caller}: {ErrorResponse}");

            return Task.CompletedTask;

        }

        #endregion

        #region (private) HandleErrors(Module, Caller, ExceptionOccurred)

        private Task HandleErrors(String     Module,
                                  String     Caller,
                                  Exception  ExceptionOccurred)
        {

            DebugX.LogException(ExceptionOccurred, $"{Module}.{Caller}");

            return Task.CompletedTask;

        }

        #endregion

        #region ConnectionTo(Destination)

        /// <summary>
        /// The connection a request for the given networking node goes over now, and its
        /// networking mode.
        /// </summary>
        /// <param name="Destination">The next networking node on the way.</param>
        public (IMessageConnection? Connection, NetworkingMode NetworkingMode) ConnectionTo(NetworkingNode_Id Destination)
        {

            var connections  = GetConnectionsFor(Destination).ToArray();

            // As the messages are sent: where one of them speaks CBOR, over that one.
            var connection   = connections.FirstOrDefault(connection => connection.SpeaksCBOR())
                                   ?? connections.FirstOrDefault();

            return (connection,
                    connection?.TryGetCustomDataAs<NetworkingMode>(WebSocketKeys.NetworkingMode) ?? NetworkingMode.Standard);

        }

        #endregion

        #region SpeaksCBORTo(Destination)

        /// <summary>
        /// Whether a connection of the given networking node agreed on a CBOR subprotocol.
        /// </summary>
        /// <param name="Destination">The next networking node on the way.</param>
        public Boolean SpeaksCBORTo(NetworkingNode_Id Destination)
            => GetConnectionsFor(Destination).Any(webSocketConnection => webSocketConnection.SpeaksCBOR());

        #endregion

        #region Send CBOR messages

        #region (static) AnsweringInCBOR(Over)

        /// <summary>
        /// The server and its connection an answer in CBOR goes over: the connection the request
        /// it answers came over, where a server of OCPP accepted it and it agreed on a CBOR
        /// subprotocol - otherwise null.
        /// </summary>
        /// <remarks>
        /// As an answer in JSON (see SendJSONResponse(Message, Over)), it goes back over that
        /// connection, whatever its destination names. A station behind a local controller asks
        /// through the controller's connection, and the node it asks may have no route to the
        /// station yet - it learns one from the station's BootNotification - so that an answer
        /// looked up by the station's name went nowhere, and the station waited out its timeout.
        /// </remarks>
        /// <param name="Over">The connection the request came over, where known.</param>
        public static (OCPPWebSocketServer Server, WebSocketServerConnection Connection)? AnsweringInCBOR(IMessageConnection? Over)

            => Over is WebSocketServerConnection { WebSocketServer: OCPPWebSocketServer server } connection &&
               connection.SpeaksCBOR()
                   ? (server, connection)
                   : null;

        #endregion

        /// <summary>
        /// Send a CBOR message to the given networking node over the first of its connections
        /// that agreed on a CBOR subprotocol and takes it - written for the networking mode of
        /// that connection - or over the given connection alone, where one is given and is this
        /// server's (see ConnectionsFor). A connection that speaks JSON is no way for a CBOR message.
        /// </summary>
        private async Task<SentMessageResult> SendCBOR(NetworkingNode_Id             Destination,
                                                       WebSocketServerConnection?    Over,
                                                       Func<NetworkingMode, Byte[]>  Build,
                                                       DateTimeOffset                MessageTimestamp,
                                                       EventTracking_Id              EventTrackingId,
                                                       CancellationToken             CancellationToken)
        {

            try
            {

                foreach (var webSocketConnection in ConnectionsFor(Destination, Over))
                {

                    if (!webSocketConnection.SpeaksCBOR())
                        continue;

                    var sentMessageResult = await SendBinaryMessage(
                                                      webSocketConnection,
                                                      Build(webSocketConnection.TryGetCustomDataAs<NetworkingMode>(WebSocketKeys.NetworkingMode)
                                                                ?? NetworkingMode.Standard),
                                                      MessageTimestamp,
                                                      EventTrackingId,
                                                      CancellationToken
                                                  );

                    if (sentMessageResult.Result == SentMessageResults.Success)
                        return sentMessageResult;

                    RemoveConnection(webSocketConnection);

                }

                return SentMessageResult.UnknownClient();

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e);
            }

        }

        /// <summary>
        /// Send (and forget) the given CBOR OCPP request message.
        /// </summary>
        /// <param name="CBORRequestMessage">A CBOR OCPP request message.</param>
        public Task<SentMessageResult> SendCBORRequest(OCPP_CBORRequestMessage CBORRequestMessage)

            => SendCBOR(CBORRequestMessage.Destination.Next,
                        null,
                        networkingMode => {
                            CBORRequestMessage.NetworkingMode = networkingMode;
                            return CBORRequestMessage.ToByteArray();
                        },
                        CBORRequestMessage.RequestTimestamp,
                        CBORRequestMessage.EventTrackingId,
                        CBORRequestMessage.CancellationToken);

        /// <summary>
        /// Send (and forget) the given CBOR OCPP response message.
        /// </summary>
        /// <param name="CBORResponseMessage">A CBOR OCPP response message.</param>
        public Task<SentMessageResult> SendCBORResponse(OCPP_CBORResponseMessage CBORResponseMessage)

            => SendCBORResponse(CBORResponseMessage, null);

        /// <summary>
        /// Send (and forget) the given CBOR OCPP response message over the given connection of
        /// this server, where one is given: the one the request it answers came over.
        /// </summary>
        /// <param name="CBORResponseMessage">A CBOR OCPP response message.</param>
        /// <param name="Over">The connection the request it answers came over, or null for the connections of its destination.</param>
        public Task<SentMessageResult> SendCBORResponse(OCPP_CBORResponseMessage    CBORResponseMessage,
                                                        WebSocketServerConnection?  Over)

            => SendCBOR(CBORResponseMessage.Destination.Next,
                        Over,
                        networkingMode => {
                            CBORResponseMessage.NetworkingMode = networkingMode;
                            return CBORResponseMessage.ToByteArray();
                        },
                        CBORResponseMessage.ResponseTimestamp,
                        CBORResponseMessage.EventTrackingId,
                        CBORResponseMessage.CancellationToken);

        /// <summary>
        /// Send (and forget) the given CBOR OCPP request error message.
        /// </summary>
        /// <param name="CBORRequestErrorMessage">A CBOR OCPP request error message.</param>
        public Task<SentMessageResult> SendCBORRequestError(OCPP_CBORRequestErrorMessage CBORRequestErrorMessage)

            => SendCBORRequestError(CBORRequestErrorMessage, null);

        /// <summary>
        /// Send (and forget) the given CBOR OCPP request error message over the given connection
        /// of this server, where one is given: the one the request it answers came over.
        /// </summary>
        /// <param name="CBORRequestErrorMessage">A CBOR OCPP request error message.</param>
        /// <param name="Over">The connection the request it answers came over, or null for the connections of its destination.</param>
        public Task<SentMessageResult> SendCBORRequestError(OCPP_CBORRequestErrorMessage  CBORRequestErrorMessage,
                                                            WebSocketServerConnection?    Over)

            => SendCBOR(CBORRequestErrorMessage.Destination.Next,
                        Over,
                        networkingMode => {
                            CBORRequestErrorMessage.NetworkingMode = networkingMode;
                            return CBORRequestErrorMessage.ToByteArray();
                        },
                        CBORRequestErrorMessage.ResponseTimestamp,
                        CBORRequestErrorMessage.EventTrackingId,
                        CBORRequestErrorMessage.CancellationToken);

        /// <summary>
        /// Send (and forget) the given CBOR OCPP response error message.
        /// </summary>
        /// <param name="CBORResponseErrorMessage">A CBOR OCPP response error message.</param>
        public Task<SentMessageResult> SendCBORResponseError(OCPP_CBORResponseErrorMessage CBORResponseErrorMessage)

            => SendCBOR(CBORResponseErrorMessage.Destination.Next,
                        null,
                        networkingMode => {
                            CBORResponseErrorMessage.NetworkingMode = networkingMode;
                            return CBORResponseErrorMessage.ToByteArray();
                        },
                        CBORResponseErrorMessage.ResponseTimestamp,
                        CBORResponseErrorMessage.EventTrackingId,
                        CBORResponseErrorMessage.CancellationToken);

        /// <summary>
        /// Send (and forget) the given CBOR OCPP send message.
        /// </summary>
        /// <param name="CBORSendMessage">A CBOR OCPP send message.</param>
        public Task<SentMessageResult> SendCBORSendMessage(OCPP_CBORSendMessage CBORSendMessage)

            => SendCBOR(CBORSendMessage.Destination.Next,
                        null,
                        networkingMode => {
                            CBORSendMessage.NetworkingMode = networkingMode;
                            return CBORSendMessage.ToByteArray();
                        },
                        CBORSendMessage.MessageTimestamp,
                        CBORSendMessage.EventTrackingId,
                        CBORSendMessage.CancellationToken);

        #endregion

    }

}
