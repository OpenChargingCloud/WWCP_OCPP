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

using System.Net.Security;
using System.Security.Authentication;
using System.Runtime.CompilerServices;
using System.Security.Cryptography.X509Certificates;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.DNS;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.Logging;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;
using org.GraphDefined.Vanaheimr.Hermod.Messaging;

using cloud.charging.open.protocols.WWCP.WebSockets;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPP.NetworkingNode;
using Microsoft.Extensions.Logging;

#endregion

namespace cloud.charging.open.protocols.OCPP.WebSockets
{

    /// <summary>
    /// The networking node HTTP WebSocket client runs on a networking node
    /// and connects to a CSMS to invoke methods.
    /// </summary>
    public partial class OCPPWebSocketClient : WWCPWebSocketClient,
                                               IOCPPWebSocketClient
    {

        #region Data

        /// <summary>
        /// The default HTTP user agent string.
        /// </summary>
        public new const String  DefaultHTTPUserAgent   = $"GraphDefined OCPP WebSocket Client";

        private    const String  LogfileName            = "NetworkingNodeWSClient.log";

        /// <summary>
        /// The TLS protocols a client offers unless it is told others.
        /// </summary>
        /// <remarks>
        /// Not those of Hermod, which offers TLS 1.3 alone: the cipher suites every charging station
        /// has to support are suites of TLS 1.2 (OCPP 2.1 Edition 2, part 2, A00.FR.319 and A00.FR.422;
        /// OCPP 1.6 security whitepaper, edition 3, 2.4.1 and 2.5.1), and a CSMS may have no others.
        /// </remarks>
        public     const SslProtocols  DefaultTLSProtocols  = SslProtocols.Tls12 | SslProtocols.Tls13;

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new networking node websocket client running on a networking node
        /// and connecting to a CSMS to invoke methods.
        /// </summary>
        /// <param name="NetworkingNode">The parent networking node.</param>
        /// 
        /// <param name="RemoteURL">The remote URL of the HTTP endpoint to connect to.</param>
        /// <param name="VirtualHostname">An optional HTTP virtual hostname.</param>
        /// <param name="Description">An optional description of this HTTP/websocket client.</param>
        /// <param name="RemoteCertificateValidator">The remote SSL/TLS certificate validator.</param>
        /// <param name="LocalCertificateSelector">A delegate to select a TLS client certificate.</param>
        /// <param name="ClientCert">The SSL/TLS client certificate to use of HTTP authentication.</param>
        /// <param name="TLSProtocols">The TLS protocols to offer (default: TLS 1.2 and TLS 1.3).</param>
        /// <param name="HTTPUserAgent">The HTTP user agent identification.</param>
        /// <param name="URLPathPrefix">An optional default URL path prefix.</param>
        /// <param name="HTTPAuthentication">The WebService-Security username/password.</param>
        /// <param name="RequestTimeout">An optional Request timeout.</param>
        /// <param name="TransmissionRetryDelay">The delay between transmission retries.</param>
        /// <param name="MaxNumberOfRetries">The maximum number of transmission retries for HTTP request.</param>
        /// <param name="LoggingPath">The logging path.</param>
        /// <param name="LoggingContext">An optional context for logging client methods.</param>
        /// <param name="LogfileCreator">A delegate to create a log file from the given context and log file name.</param>
        /// <param name="HTTPLogger">A HTTP logger.</param>
        /// <param name="DNSClient">The DNS client to use.</param>
        public OCPPWebSocketClient(NetworkingNode.INetworkingNode                                  NetworkingNode,

                                   URL                                                             RemoteURL,
                                   I18NString?                                                     Description                      = null,

                                   NetworkingMode?                                                 NetworkingMode                   = null,

                                   HTTPHostname?                                                   VirtualHostname                  = null,
                                   String?                                                         HTTPUserAgent                    = DefaultHTTPUserAgent,
                                   IHTTPAuthentication?                                            HTTPAuthentication               = null,
                                   IEnumerable<String>?                                            SecWebSocketProtocols            = null,
                                   TimeSpan?                                                       RequestTimeout                   = null,

                                   Boolean                                                         DisableWebSocketPings            = false,
                                   TimeSpan?                                                       WebSocketPingEvery               = null,
                                   TimeSpan?                                                       SlowNetworkSimulationDelay       = null,

                                   Boolean                                                         DisableMaintenanceTasks          = false,
                                   TimeSpan?                                                       MaintenanceEvery                 = null,

                                   String?                                                         TLSHostname                      = null,
                                   RemoteTLSServerCertificateValidationHandler<IWebSocketClient>?  RemoteCertificateValidator       = null,
                                   LocalCertificateSelectionHandler?                               LocalCertificateSelector         = null,
                                   IEnumerable<X509Certificate2>?                                  ClientCertificates               = null,
                                   SslStreamCertificateContext?                                    ClientCertificateContext         = null,
                                   IEnumerable<X509Certificate2>?                                  ClientCertificateChain           = null,
                                   SslProtocols?                                                   TLSProtocols                     = null,
                                   CipherSuitesPolicy?                                             CipherSuitesPolicy               = null,
                                   X509ChainPolicy?                                                CertificateChainPolicy           = null,
                                   X509RevocationMode?                                             CertificateRevocationCheckMode   = null,
                                   Boolean?                                                        EnforceTLS                       = null,
                                   IEnumerable<SslApplicationProtocol>?                            ApplicationProtocols             = null,
                                   Boolean?                                                        AllowRenegotiation               = null,
                                   Boolean?                                                        AllowTLSResume                   = null,
                                   TOTPConfig?                                                     TOTPConfig                       = null,
                                   String?                                                         TOTPLogin                        = null,

                                   IPVersionPreference?                                            IPVersionPreference              = null,
                                   TimeSpan?                                                       ConnectTimeout                   = null,
                                   TimeSpan?                                                       ReceiveTimeout                   = null,
                                   TimeSpan?                                                       SendTimeout                      = null,
                                   TransmissionRetryDelayDelegate?                                 TransmissionRetryDelay           = null,
                                   UInt16?                                                         MaxNumberOfRetries               = null,
                                   UInt32?                                                         InternalBufferSize               = null,

                                   Boolean?                                                        DisableLogging                   = null,
                                   String?                                                         LoggingPath                      = null,
                                   String                                                          LoggingContext                   = "logcontext", //CPClientLogger.DefaultContext,
                                   LogfileCreatorDelegate?                                         LogfileCreator                   = null,
                                   HTTPClientLogger?                                               HTTPLogger                       = null,

                                   IDNSClient?                                                     DNSClient                        = null,
                                   ILogger<ATLSClient>?                                            Logger                           = null,
                                   ILoggerFactory?                                                 LoggerFactory                    = null)

            : base(NetworkingNode,
                   RemoteURL,
                   Description,

                   NetworkingMode,

                   VirtualHostname,
                   HTTPUserAgent ?? DefaultHTTPUserAgent,
                   HTTPAuthentication,
                   SecWebSocketProtocols,
                   RequestTimeout,

                   DisableWebSocketPings,
                   WebSocketPingEvery,
                   SlowNetworkSimulationDelay,

                   DisableMaintenanceTasks,
                   MaintenanceEvery,

                   TLSHostname,
                   RemoteCertificateValidator,
                   LocalCertificateSelector,
                   ClientCertificates,
                   ClientCertificateContext,
                   ClientCertificateChain,
                   TLSProtocols ?? DefaultTLSProtocols,
                   CipherSuitesPolicy,
                   CertificateChainPolicy,
                   CertificateRevocationCheckMode,
                   EnforceTLS,
                   ApplicationProtocols,
                   AllowRenegotiation,
                   AllowTLSResume,
                   TOTPConfig,
                   TOTPLogin,

                   IPVersionPreference,
                   ConnectTimeout,
                   ReceiveTimeout,
                   SendTimeout,
                   TransmissionRetryDelay,
                   MaxNumberOfRetries,
                   InternalBufferSize,

                   DisableLogging,
                   LoggingPath,
                   LoggingContext,
                   LogfileCreator,
                   HTTPLogger,

                   DNSClient,
                   Logger,
                   LoggerFactory)


                   //RemoteCertificateValidator,
                   //LocalCertificateSelector,
                   //ClientCertificates,
                   //ClientCertificateContext,
                   //ClientCertificateChain,
                   //TLSProtocol,
                   //HTTPUserAgent ?? DefaultHTTPUserAgent,
                   //HTTPAuthentication,
                   //RequestTimeout,
                   //TransmissionRetryDelay,
                   //MaxNumberOfRetries,
                   //InternalBufferSize,

                   //SecWebSocketProtocols,
                   //NetworkingMode,

                   //DisableWebSocketPings,
                   //WebSocketPingEvery,
                   //SlowNetworkSimulationDelay,


                   //LoggingPath,
                   //LoggingContext,
                   //LogfileCreator,
                   //HTTPLogger,
                   //DNSClient)

        {

            // Its binary frames are CBOR, where the subprotocol says so - "ocpp2.1cbor".
            SubprotocolIsCBOR = OCPPSubprotocols.IsCBOR;

            //this.Logger       = new ChargePointwebsocketClient.CPClientLogger(this,
            //                                                                  LoggingPath,
            //                                                                  LoggingContext,
            //                                                                  LogfileCreator);

        }

        #endregion


        #region SendJSONRequest         (JSONRequestMessage)

        /// <summary>
        /// Send (and forget) the given JSON OCPP request message.
        /// </summary>
        /// <param name="JSONRequestMessage">A JSON OCPP request message.</param>
        public async Task<SentMessageResult> SendJSONRequest(OCPP_JSONRequestMessage JSONRequestMessage)
        {

            try
            {

                JSONRequestMessage.NetworkingMode = NetworkingMode;
                //RequestMessage.RequestTimeout ??= RequestMessage.RequestTimestamp + (RequestTimeout ?? DefaultRequestTimeout);

                return await SendJSONMessage(
                                 JSONRequestMessage.ToJSON(),
                                 JSONRequestMessage.RequestTimestamp,
                                 JSONRequestMessage.EventTrackingId,
                                 JSONRequestMessage.CancellationToken
                             );

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e, webSocketClientConnection);
            }

        }

        #endregion

        #region SendJSONResponse        (JSONResponseMessage)

        /// <summary>
        /// Send (and forget) the given JSON OCPP request message.
        /// </summary>
        /// <param name="JSONResponseMessage">A JSON OCPP request message.</param>
        public async Task<SentMessageResult> SendJSONResponse(OCPP_JSONResponseMessage JSONResponseMessage)
        {

            try
            {

                JSONResponseMessage.NetworkingMode = NetworkingMode;
                //ResponseMessage.ResponseTimeout ??= ResponseMessage.ResponseTimestamp + (ResponseTimeout ?? DefaultResponseTimeout);

                return await SendJSONMessage(
                                 JSONResponseMessage.ToJSON(),
                                 JSONResponseMessage.ResponseTimestamp,
                                 JSONResponseMessage.EventTrackingId,
                                 JSONResponseMessage.CancellationToken
                             );

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e, webSocketClientConnection);
            }

        }

        #endregion

        #region SendJSONRequestError    (JSONRequestErrorMessage)

        /// <summary>
        /// Send (and forget) the given JSON OCPP request message.
        /// </summary>
        /// <param name="JSONRequestErrorMessage">A JSON OCPP request message.</param>
        public async Task<SentMessageResult> SendJSONRequestError(OCPP_JSONRequestErrorMessage JSONRequestErrorMessage)
        {

            try
            {

                JSONRequestErrorMessage.NetworkingMode = NetworkingMode;
                //ErrorMessage.ErrorTimeout ??= ErrorMessage.ErrorTimestamp + (ErrorTimeout ?? DefaultErrorTimeout);

                return await SendJSONMessage(
                                 JSONRequestErrorMessage.ToJSON(),
                                 JSONRequestErrorMessage.ResponseTimestamp,
                                 JSONRequestErrorMessage.EventTrackingId,
                                 JSONRequestErrorMessage.CancellationToken
                             );

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e, webSocketClientConnection);
            }

        }

        #endregion

        #region SendJSONResponseError   (JSONResponseErrorMessage)

        /// <summary>
        /// Send (and forget) the given JSON OCPP response message.
        /// </summary>
        /// <param name="JSONResponseErrorMessage">A JSON OCPP response message.</param>
        public async Task<SentMessageResult> SendJSONResponseError(OCPP_JSONResponseErrorMessage JSONResponseErrorMessage)
        {

            try
            {

                JSONResponseErrorMessage.NetworkingMode = NetworkingMode;
                //ErrorMessage.ErrorTimeout ??= ErrorMessage.ErrorTimestamp + (ErrorTimeout ?? DefaultErrorTimeout);

                return await SendJSONMessage(
                                 JSONResponseErrorMessage.ToJSON(),
                                 JSONResponseErrorMessage.ResponseTimestamp,
                                 JSONResponseErrorMessage.EventTrackingId,
                                 JSONResponseErrorMessage.CancellationToken
                             );

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e, webSocketClientConnection);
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

                JSONSendMessage.NetworkingMode = NetworkingMode;
                //RequestMessage.RequestTimeout ??= RequestMessage.RequestTimestamp + (RequestTimeout ?? DefaultRequestTimeout);

                return await SendJSONMessage(
                                 JSONSendMessage.ToJSON(),
                                 JSONSendMessage.MessageTimestamp,
                                 JSONSendMessage.EventTrackingId,
                                 JSONSendMessage.CancellationToken
                             );

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e, webSocketClientConnection);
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

                BinaryRequestMessage.NetworkingMode = NetworkingMode;
                //RequestMessage.RequestTimeout ??= RequestMessage.RequestTimestamp + (RequestTimeout ?? DefaultRequestTimeout);

                return await SendBinaryMessage(
                                 BinaryRequestMessage.ToByteArray(),
                                 BinaryRequestMessage.RequestTimestamp,
                                 BinaryRequestMessage.EventTrackingId,
                                 BinaryRequestMessage.CancellationToken
                             );

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e, webSocketClientConnection);
            }

        }

        #endregion

        #region SendBinaryResponse      (BinaryResponseMessage)

        /// <summary>
        /// Send (and forget) the given binary OCPP request message.
        /// </summary>
        /// <param name="BinaryResponseMessage">A binary OCPP request message.</param>
        public async Task<SentMessageResult> SendBinaryResponse(OCPP_BinaryResponseMessage BinaryResponseMessage)
        {

            try
            {

                BinaryResponseMessage.NetworkingMode = NetworkingMode;
                //ResponseMessage.ResponseTimeout ??= ResponseMessage.ResponseTimestamp + (ResponseTimeout ?? DefaultResponseTimeout);

                return await SendBinaryMessage(
                                 BinaryResponseMessage.ToByteArray(),
                                 BinaryResponseMessage.ResponseTimestamp,
                                 BinaryResponseMessage.EventTrackingId,
                                 BinaryResponseMessage.CancellationToken
                             );

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e, webSocketClientConnection);
            }

        }

        #endregion

        #region SendBinaryRequestError  (BinaryRequestErrorMessage)

        /// <summary>
        /// Send (and forget) the given binary OCPP request message.
        /// </summary>
        /// <param name="BinaryRequestErrorMessage">A binary OCPP request message.</param>
        public async Task<SentMessageResult> SendBinaryRequestError(OCPP_BinaryRequestErrorMessage BinaryRequestErrorMessage)
        {

            try
            {

                BinaryRequestErrorMessage.NetworkingMode = NetworkingMode;
                //ErrorMessage.ErrorTimeout ??= ErrorMessage.ErrorTimestamp + (ErrorTimeout ?? DefaultErrorTimeout);

                return await SendBinaryMessage(
                                 BinaryRequestErrorMessage.ToByteArray(),
                                 BinaryRequestErrorMessage.ResponseTimestamp,
                                 BinaryRequestErrorMessage.EventTrackingId,
                                 BinaryRequestErrorMessage.CancellationToken
                             );

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e, webSocketClientConnection);
            }

        }

        #endregion

        #region SendBinaryResponseError (BinaryResponseErrorMessage)

        /// <summary>
        /// Send (and forget) the given binary OCPP response message.
        /// </summary>
        /// <param name="BinaryResponseErrorMessage">A binary OCPP response message.</param>
        public async Task<SentMessageResult> SendBinaryResponseError(OCPP_BinaryResponseErrorMessage BinaryResponseErrorMessage)
        {

            try
            {

                BinaryResponseErrorMessage.NetworkingMode = NetworkingMode;
                //ErrorMessage.ErrorTimeout ??= ErrorMessage.ErrorTimestamp + (ErrorTimeout ?? DefaultErrorTimeout);

                return await SendBinaryMessage(
                                 BinaryResponseErrorMessage.ToByteArray(),
                                 BinaryResponseErrorMessage.ResponseTimestamp,
                                 BinaryResponseErrorMessage.EventTrackingId,
                                 BinaryResponseErrorMessage.CancellationToken
                             );

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e, webSocketClientConnection);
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

                BinarySendMessage.NetworkingMode = NetworkingMode;
                //RequestMessage.RequestTimeout ??= RequestMessage.RequestTimestamp + (RequestTimeout ?? DefaultRequestTimeout);

                return await SendBinaryMessage(
                                 BinarySendMessage.ToByteArray(),
                                 BinarySendMessage.MessageTimestamp,
                                 BinarySendMessage.EventTrackingId,
                                 BinarySendMessage.CancellationToken
                             );

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e, webSocketClientConnection);
            }

        }

        #endregion

        #region ConnectionTo(Destination)

        /// <summary>
        /// The connection of this client, and its networking mode.
        /// </summary>
        /// <param name="Destination">The next networking node on the way: a client has one far end.</param>
        public (IMessageConnection? Connection, NetworkingMode NetworkingMode) ConnectionTo(NetworkingNode_Id Destination)
            => (webSocketClientConnection, this.NetworkingMode);

        #endregion

        #region SpeaksCBORTo(Destination)

        /// <summary>
        /// Whether the connection of this client agreed on a CBOR subprotocol.
        /// </summary>
        /// <param name="Destination">The next networking node on the way: a client has one far end.</param>
        public Boolean SpeaksCBORTo(NetworkingNode_Id Destination)
            => webSocketClientConnection.SpeaksCBOR();

        #endregion

        #region Send CBOR messages

        /// <summary>
        /// Send a CBOR message over the connection of this client - where it agreed on a
        /// CBOR subprotocol. A connection that speaks JSON is no way for a CBOR message.
        /// </summary>
        private async Task<SentMessageResult> SendCBOR(Func<NetworkingMode, Byte[]>  Build,
                                                       DateTimeOffset                MessageTimestamp,
                                                       EventTracking_Id              EventTrackingId,
                                                       CancellationToken             CancellationToken)
        {

            try
            {

                if (!webSocketClientConnection.SpeaksCBOR())
                    return SentMessageResult.TransmissionFailed(
                               new InvalidOperationException($"The connection agreed on '{webSocketClientConnection?.Subprotocol ?? "no subprotocol"}', which is not CBOR!"),
                               webSocketClientConnection
                           );

                return await SendBinaryMessage(
                                 Build(NetworkingMode),
                                 MessageTimestamp,
                                 EventTrackingId,
                                 CancellationToken
                             );

            }
            catch (Exception e)
            {
                return SentMessageResult.TransmissionFailed(e, webSocketClientConnection);
            }

        }

        /// <summary>
        /// Send (and forget) the given CBOR OCPP request message.
        /// </summary>
        /// <param name="CBORRequestMessage">A CBOR OCPP request message.</param>
        public Task<SentMessageResult> SendCBORRequest(OCPP_CBORRequestMessage CBORRequestMessage)

            => SendCBOR(networkingMode => {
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

            => SendCBOR(networkingMode => {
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

            => SendCBOR(networkingMode => {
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

            => SendCBOR(networkingMode => {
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

            => SendCBOR(networkingMode => {
                            CBORSendMessage.NetworkingMode = networkingMode;
                            return CBORSendMessage.ToByteArray();
                        },
                        CBORSendMessage.MessageTimestamp,
                        CBORSendMessage.EventTrackingId,
                        CBORSendMessage.CancellationToken);

        #endregion

    }

}
