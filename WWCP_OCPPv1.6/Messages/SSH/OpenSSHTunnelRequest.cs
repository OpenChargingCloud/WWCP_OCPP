/*
 * Copyright (c) 2014-2027 GraphDefined GmbH <achim.friedland@graphdefined.com>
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
using org.GraphDefined.Vanaheimr.Hermod.HTTP;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.CS
{

    /// <summary>
    /// The OpenSSHTunnel request: a central system asks a charge point to connect,
    /// before the request runs out, to a URL with "SSH over WebSocket", where the
    /// charge point is the SSH server - so that an operator reaches the charge
    /// point's SSH through the central system.
    /// </summary>
    /// <remarks>
    /// A message of this implementation, not of OCPP. The charge point answers at
    /// once, with Accepted or Rejected, and connects afterwards. The WebSocket connection
    /// asks for the subprotocol <see cref="WebSocketSubprotocol"/>.
    /// </remarks>
    public class OpenSSHTunnelRequest : ARequest<OpenSSHTunnelRequest>,
                                        IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v1.6/cs/openSSHTunnelRequest");

        /// <summary>
        /// The WebSocket subprotocol of the connection the charge point opens: SSH over WebSocket.
        /// </summary>
        public const String WebSocketSubprotocol = "ssh.open.charging.cloud";

        /// <summary>
        /// The largest number of characters of a tunnel identification.
        /// </summary>
        public const Byte MaxTunnelIdLength = 64;

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext   Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The name of this one tunnel, which is also part of its URL: 1 to 64 characters of A-Z, a-z, 0-9, '_' and '-'.
        /// </summary>
        [Mandatory]
        public String          TunnelId      { get; }

        /// <summary>
        /// Where the charge point connects to, with the scheme ws or wss.
        /// </summary>
        [Mandatory]
        public URL             URL           { get; }

        /// <summary>
        /// The time before which the charge point connects; after it, the URL is no longer served.
        /// </summary>
        [Mandatory]
        public DateTimeOffset  ValidUntil    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new OpenSSHTunnel request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="TunnelId">The name of this one tunnel, which is also part of its URL: 1 to 64 characters of A-Z, a-z, 0-9, '_' and '-'.</param>
        /// <param name="URL">Where the charge point connects to, with the scheme ws or wss.</param>
        /// <param name="ValidUntil">The time before which the charge point connects; after it, the URL is no longer served.</param>
        ///
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        ///
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        ///
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">The timeout of this request.</param>
        /// <param name="EventTrackingId">An event tracking identification for correlating this request with other events.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        /// <exception cref="ArgumentException">The tunnel identification or the URL is not what it has to be.</exception>
        public OpenSSHTunnelRequest(SourceRouting            Destination,
                                    String                   TunnelId,
                                    URL                      URL,
                                    DateTimeOffset           ValidUntil,

                                    IEnumerable<KeyPair>?    SignKeys              = null,
                                    IEnumerable<SignInfo>?   SignInfos             = null,
                                    IEnumerable<Signature>?  Signatures            = null,

                                    CustomData?              CustomData            = null,

                                    Request_Id?              RequestId             = null,
                                    DateTimeOffset?          RequestTimestamp      = null,
                                    TimeSpan?                RequestTimeout        = null,
                                    EventTracking_Id?        EventTrackingId       = null,
                                    NetworkPath?             NetworkPath           = null,
                                    SerializationFormats?    SerializationFormat   = null,
                                    CancellationToken        CancellationToken     = default)

            : base(Destination,
                   nameof(OpenSSHTunnelRequest)[..^7],

                   SignKeys,
                   SignInfos,
                   Signatures,

                   CustomData,

                   RequestId,
                   RequestTimestamp,
                   RequestTimeout,
                   EventTrackingId,
                   NetworkPath,
                   SerializationFormat ?? SerializationFormats.JSON,
                   CancellationToken)

        {

            if (!IsValid(TunnelId, URL, out var errorResponse))
                throw new ArgumentException(errorResponse,
                                            IsValidTunnelId(TunnelId)
                                                ? nameof(URL)
                                                : nameof(TunnelId));

            this.TunnelId    = TunnelId;
            this.URL         = URL;
            this.ValidUntil  = ValidUntil;

            unchecked
            {

                hashCode = this.TunnelId.  GetHashCode() * 7 ^
                           this.URL.       GetHashCode() * 5 ^
                           this.ValidUntil.GetHashCode() * 3 ^
                           base.           GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "tunnelId":    "ssh-4711",
        //     "url":         "wss://csms.example.org/sshTunnels/ssh-4711",
        //     "validUntil":  "2026-11-28T12:00:00Z",
        //     "customData":  { ... }
        // }

        #endregion

        #region (static) IsValidTunnelId(TunnelId)

        /// <summary>
        /// Whether the given text is a tunnel identification: 1 to 64 characters of A-Z, a-z, 0-9, '_' and '-'.
        /// </summary>
        /// <param name="TunnelId">A text.</param>
        public static Boolean IsValidTunnelId(String? TunnelId)

            => TunnelId is not null &&
               TunnelId.Length >= 1 &&
               TunnelId.Length <= MaxTunnelIdLength &&
               TunnelId.All(character => character is (>= 'A' and <= 'Z')
                                                   or (>= 'a' and <= 'z')
                                                   or (>= '0' and <= '9')
                                                   or '_'
                                                   or '-');

        #endregion

        #region (static) IsWebSocketURL(URL)

        /// <summary>
        /// Whether the given URL has the scheme ws or wss.
        /// </summary>
        /// <param name="URL">A URL.</param>
        public static Boolean IsWebSocketURL(URL URL)

            => URL.Scheme == URIScheme.ws ||
               URL.Scheme == URIScheme.wss;

        #endregion

        #region (private static) IsValid(TunnelId, URL, out ErrorResponse)

        /// <summary>
        /// Whether the given tunnel identification and URL are what they have to be, and why not.
        /// </summary>
        /// <param name="TunnelId">A tunnel identification.</param>
        /// <param name="URL">A URL.</param>
        /// <param name="ErrorResponse">Why they are not.</param>
        private static Boolean IsValid(String                           TunnelId,
                                       URL                              URL,
                                       [NotNullWhen(false)] out String? ErrorResponse)
        {

            if (!IsValidTunnelId(TunnelId))
            {
                ErrorResponse = $"The tunnel identification '{TunnelId}' is not 1 to {MaxTunnelIdLength} characters of A-Z, a-z, 0-9, '_' and '-'!";
                return false;
            }

            if (!IsWebSocketURL(URL))
            {
                ErrorResponse = $"The URL '{URL}' of the tunnel has neither the scheme ws nor wss!";
                return false;
            }

            ErrorResponse = null;
            return true;

        }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of an OpenSSHTunnel request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomOpenSSHTunnelRequestParser">An optional delegate to parse custom OpenSSHTunnel requests.</param>
        /// <param name="CustomSignatureParser">An optional delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">An optional delegate to parse custom CustomData objects.</param>
        public static OpenSSHTunnelRequest Parse(JObject                                             JSON,
                                                 Request_Id                                          RequestId,
                                                 SourceRouting                                       Destination,
                                                 NetworkPath                                         NetworkPath,
                                                 DateTimeOffset?                                     RequestTimestamp                   = null,
                                                 TimeSpan?                                           RequestTimeout                     = null,
                                                 EventTracking_Id?                                   EventTrackingId                    = null,
                                                 CustomJObjectParserDelegate<OpenSSHTunnelRequest>?  CustomOpenSSHTunnelRequestParser   = null,
                                                 CustomJObjectParserDelegate<Signature>?             CustomSignatureParser              = null,
                                                 CustomJObjectParserDelegate<CustomData>?            CustomCustomDataParser             = null)
        {


            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var openSSHTunnelRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomOpenSSHTunnelRequestParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
            {
                return openSSHTunnelRequest;
            }

            throw new ArgumentException("The given JSON representation of an OpenSSHTunnel request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out OpenSSHTunnelRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of an OpenSSHTunnel request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="OpenSSHTunnelRequest">The parsed OpenSSHTunnel request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomOpenSSHTunnelRequestParser">An optional delegate to parse custom OpenSSHTunnel requests.</param>
        /// <param name="CustomSignatureParser">An optional delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">An optional delegate to parse custom CustomData objects.</param>
        public static Boolean TryParse(JObject                                             JSON,
                                       Request_Id                                          RequestId,
                                       SourceRouting                                       Destination,
                                       NetworkPath                                         NetworkPath,
                                       [NotNullWhen(true)]  out OpenSSHTunnelRequest?      OpenSSHTunnelRequest,
                                       [NotNullWhen(false)] out String?                    ErrorResponse,
                                       DateTimeOffset?                                     RequestTimestamp                   = null,
                                       TimeSpan?                                           RequestTimeout                     = null,
                                       EventTracking_Id?                                   EventTrackingId                    = null,
                                       CustomJObjectParserDelegate<OpenSSHTunnelRequest>?  CustomOpenSSHTunnelRequestParser   = null,
                                       CustomJObjectParserDelegate<Signature>?             CustomSignatureParser              = null,
                                       CustomJObjectParserDelegate<CustomData>?            CustomCustomDataParser             = null)
        {

            try
            {

                OpenSSHTunnelRequest = null;

                #region TunnelId      [mandatory]

                if (!JSON.ParseMandatoryText("tunnelId",
                                             "tunnel identification",
                                             out String? tunnelId,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region URL           [mandatory]

                if (!JSON.ParseMandatory("url",
                                         "tunnel URL",
                                         URL.TryParse,
                                         out URL url,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region ValidUntil    [mandatory]

                if (!JSON.ParseMandatory("validUntil",
                                         "valid until",
                                         out DateTimeOffset validUntil,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                if (!IsValid(tunnelId, url, out ErrorResponse))
                    return false;

                #region Signatures    [optional, OCPP_CSE]

                if (JSON.ParseOptionalHashSet("signatures",
                                              "cryptographic signatures",
                                              Signature.TryParse,
                                              out HashSet<Signature> signatures,
                                              out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region CustomData    [optional]

                if (JSON.ParseOptionalJSONMayBeNull("customData",
                                                    "custom data",
                                                    WWCP.CustomData.TryParse,
                                                    out CustomData? customData,
                                                    out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                OpenSSHTunnelRequest = new OpenSSHTunnelRequest(

                                           Destination,
                                           tunnelId,
                                           url,
                                           validUntil,

                                           null,
                                           null,
                                           signatures,

                                           customData,

                                           RequestId,
                                           RequestTimestamp,
                                           RequestTimeout,
                                           EventTrackingId,
                                           NetworkPath

                                       );

                if (CustomOpenSSHTunnelRequestParser is not null)
                    OpenSSHTunnelRequest = CustomOpenSSHTunnelRequestParser(JSON,
                                                                            OpenSSHTunnelRequest);

                return true;

            }
            catch (Exception e)
            {
                OpenSSHTunnelRequest  = null;
                ErrorResponse         = "The given JSON representation of an OpenSSHTunnel request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomOpenSSHTunnelRequestSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomOpenSSHTunnelRequestSerializer">A delegate to serialize custom OpenSSHTunnel requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<OpenSSHTunnelRequest>?  CustomOpenSSHTunnelRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?             CustomSignatureSerializer              = null,
                              CustomJObjectSerializerDelegate<CustomData>?            CustomCustomDataSerializer             = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("tunnelId",     TunnelId),
                                 new JProperty("url",          URL.       ToString()),
                                 new JProperty("validUntil",   ValidUntil.ToISO8601()),

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomOpenSSHTunnelRequestSerializer is not null
                       ? CustomOpenSSHTunnelRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out OpenSSHTunnelRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of an OpenSSHTunnel request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="OpenSSHTunnelRequest">The OpenSSHTunnel request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomOpenSSHTunnelRequestParser">A delegate to read custom OpenSSHTunnel requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                        CBOR,
                                           Request_Id                                       RequestId,
                                           SourceRouting                                    Destination,
                                           NetworkPath                                      NetworkPath,
                                           [NotNullWhen(true)]  out OpenSSHTunnelRequest?   OpenSSHTunnelRequest,
                                           [NotNullWhen(false)] out String?                 ErrorResponse,
                                           DateTimeOffset?                                  RequestTimestamp                   = null,
                                           TimeSpan?                                        RequestTimeout                     = null,
                                           EventTracking_Id?                                EventTrackingId                    = null,
                                           CustomCBORParserDelegate<OpenSSHTunnelRequest>?  CustomOpenSSHTunnelRequestParser   = null)
        {

            try
            {

                OpenSSHTunnelRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of an OpenSSHTunnel request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("tunnelId",
                                             "tunnel identification",
                                             out var tunnelId,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!CBOR.ParseMandatoryText("url",
                                             "tunnel URL",
                                             out var urlText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!URL.TryParse(urlText, out var url))
                {
                    ErrorResponse = $"Invalid tunnel URL '{urlText}'!";
                    return false;
                }

                if (!CBOR.ParseMandatoryValue("validUntil",
                                              "valid until",
                                              OCPPCBORExtensions.TryParseTimestamp,
                                              out DateTimeOffset validUntil,
                                              out ErrorResponse))
                {
                    return false;
                }

                if (!IsValid(tunnelId, url, out ErrorResponse))
                    return false;

                CBOR.ParseOptionalList<Signature>("signatures",
                                                  "cryptographic signatures",
                                                  OCPPCBORExtensions.TryParseSignature,
                                                  out var signatures,
                                                  out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("customData",
                                   "custom data",
                                   OCPPCBORExtensions.TryParseCustomData,
                                   out CustomData? customData,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;


                OpenSSHTunnelRequest = new OpenSSHTunnelRequest(

                                           Destination,
                                           tunnelId,
                                           url,
                                           validUntil,

                                           null,
                                           null,
                                           signatures,

                                           customData,

                                           RequestId,
                                           RequestTimestamp,
                                           RequestTimeout,
                                           EventTrackingId,
                                           NetworkPath

                                       );

                if (CustomOpenSSHTunnelRequestParser is not null)
                    OpenSSHTunnelRequest = CustomOpenSSHTunnelRequestParser(CBOR,
                                                                            OpenSSHTunnelRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                OpenSSHTunnelRequest  = null;
                ErrorResponse         = "The given CBOR representation of an OpenSSHTunnel request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomOpenSSHTunnelRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this OpenSSHTunnel request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomOpenSSHTunnelRequestSerializer">A delegate to serialize custom OpenSSHTunnel requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<OpenSSHTunnelRequest>? CustomOpenSSHTunnelRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("tunnelId",                  CBORValue.FromText(TunnelId)),
                           ("url",                       CBORValue.FromText(URL.ToString())),
                           ("validUntil",                ValidUntil.ToCBOR()),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomOpenSSHTunnelRequestSerializer is not null
                       ? CustomOpenSSHTunnelRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (OpenSSHTunnelRequest1, OpenSSHTunnelRequest2)

        /// <summary>
        /// Compares two OpenSSHTunnel requests for equality.
        /// </summary>
        /// <param name="OpenSSHTunnelRequest1">An OpenSSHTunnel request.</param>
        /// <param name="OpenSSHTunnelRequest2">Another OpenSSHTunnel request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (OpenSSHTunnelRequest? OpenSSHTunnelRequest1,
                                           OpenSSHTunnelRequest? OpenSSHTunnelRequest2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(OpenSSHTunnelRequest1, OpenSSHTunnelRequest2))
                return true;

            // If one is null, but not both, return false.
            if (OpenSSHTunnelRequest1 is null || OpenSSHTunnelRequest2 is null)
                return false;

            return OpenSSHTunnelRequest1.Equals(OpenSSHTunnelRequest2);

        }

        #endregion

        #region Operator != (OpenSSHTunnelRequest1, OpenSSHTunnelRequest2)

        /// <summary>
        /// Compares two OpenSSHTunnel requests for inequality.
        /// </summary>
        /// <param name="OpenSSHTunnelRequest1">An OpenSSHTunnel request.</param>
        /// <param name="OpenSSHTunnelRequest2">Another OpenSSHTunnel request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (OpenSSHTunnelRequest? OpenSSHTunnelRequest1,
                                           OpenSSHTunnelRequest? OpenSSHTunnelRequest2)

            => !(OpenSSHTunnelRequest1 == OpenSSHTunnelRequest2);

        #endregion

        #endregion

        #region IEquatable<OpenSSHTunnelRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two OpenSSHTunnel requests for equality.
        /// </summary>
        /// <param name="Object">An OpenSSHTunnel request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is OpenSSHTunnelRequest openSSHTunnelRequest &&
                   Equals(openSSHTunnelRequest);

        #endregion

        #region Equals(OpenSSHTunnelRequest)

        /// <summary>
        /// Compares two OpenSSHTunnel requests for equality.
        /// </summary>
        /// <param name="OpenSSHTunnelRequest">An OpenSSHTunnel request to compare with.</param>
        public override Boolean Equals(OpenSSHTunnelRequest? OpenSSHTunnelRequest)

            => OpenSSHTunnelRequest is not null &&

               TunnelId.  Equals(OpenSSHTunnelRequest.TunnelId)   &&
               URL.       Equals(OpenSSHTunnelRequest.URL)        &&
               ValidUntil.Equals(OpenSSHTunnelRequest.ValidUntil) &&

               base.GenericEquals(OpenSSHTunnelRequest);

        #endregion

        #endregion

        #region (override) GetHashCode()

        private readonly Int32 hashCode;

        /// <summary>
        /// Return the hash code of this object.
        /// </summary>
        public override Int32 GetHashCode()
            => hashCode;

        #endregion

        #region (override) ToString()

        /// <summary>
        /// Return a text representation of this object.
        /// </summary>
        public override String ToString()

            => $"'{TunnelId}' at {URL}, valid until {ValidUntil.ToISO8601()}";

        #endregion

    }

}
