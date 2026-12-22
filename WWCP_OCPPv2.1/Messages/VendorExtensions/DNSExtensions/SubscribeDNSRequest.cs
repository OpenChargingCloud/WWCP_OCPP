/*
 * Copyright (c) 2014-2026 GraphDefined GmbH <achim.friedland@graphdefined.com>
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
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The SubscribeDNS request: DNS Stateful Operations a node sends the node it is connected
    /// to upwards - a charging station its local controller or CSMS, a local controller its
    /// CSMS - to subscribe to the changes of names, and to end or reconfirm such subscriptions
    /// (white paper "DNS Push for OCPP", section 4.3).
    /// </summary>
    /// <remarks>
    /// The messages are complete DSO messages in wire format (RFC 8490), each with the primary
    /// TLV SUBSCRIBE, UNSUBSCRIBE or RECONFIRM (RFC 8765); they are carried, not read here. The
    /// answers are the DSO responses to those with a nonzero MESSAGE ID, in their order.
    /// </remarks>
    public class SubscribeDNSRequest : ARequest<SubscribeDNSRequest>,
                                       IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/cs/subscribeDNSRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext          Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The DSO messages: 1 to 16 complete DSO messages in wire format, at most 512 octets each.
        /// </summary>
        [Mandatory]
        public IReadOnlyList<Byte[]>  Messages    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new SubscribeDNS request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        ///
        /// <param name="Messages">The DSO messages: 1 to 16 complete DSO messages in wire format.</param>
        ///
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        ///
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">The timeout of this request.</param>
        /// <param name="EventTrackingId">An event tracking identification for correlating this request with other events.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public SubscribeDNSRequest(SourceRouting               Destination,

                                   IEnumerable<Byte[]>         Messages,

                                   IEnumerable<WWCP.KeyPair>?  SignKeys              = null,
                                   IEnumerable<SignInfo>?      SignInfos             = null,
                                   IEnumerable<Signature>?     Signatures            = null,

                                   CustomData?                 CustomData            = null,

                                   Request_Id?                 RequestId             = null,
                                   DateTimeOffset?             RequestTimestamp      = null,
                                   TimeSpan?                   RequestTimeout        = null,
                                   EventTracking_Id?           EventTrackingId       = null,
                                   NetworkPath?                NetworkPath           = null,
                                   SerializationFormats?       SerializationFormat   = null,
                                   CancellationToken           CancellationToken     = default)

            : base(Destination,
                   nameof(SubscribeDNSRequest)[..^7],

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

            this.Messages = [.. Messages];

            unchecked
            {

                var messagesHash = 0;

                foreach (var message in this.Messages)
                    messagesHash = messagesHash * 31 ^ Convert.ToBase64String(message).GetHashCode();

                hashCode = messagesHash * 3 ^
                           base.GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //   "messages":  [ "AAEwAAAAAAAAAAAAAEAAEQdleGFtcGxlA2NvbQAAAQAB", "AAAwAAAAAAAAAAAAAEIAAgAB" ]
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a SubscribeDNS request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomSubscribeDNSRequestParser">A delegate to parse custom SubscribeDNS requests.</param>
        public static SubscribeDNSRequest Parse(JObject                                            JSON,
                                                Request_Id                                         RequestId,
                                                SourceRouting                                      Destination,
                                                NetworkPath                                        NetworkPath,
                                                DateTimeOffset?                                    RequestTimestamp                  = null,
                                                TimeSpan?                                          RequestTimeout                    = null,
                                                EventTracking_Id?                                  EventTrackingId                   = null,
                                                CustomJObjectParserDelegate<SubscribeDNSRequest>?  CustomSubscribeDNSRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var subscribeDNSRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomSubscribeDNSRequestParser))
            {
                return subscribeDNSRequest;
            }

            throw new ArgumentException("The given JSON representation of a SubscribeDNS request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out SubscribeDNSRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a SubscribeDNS request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="SubscribeDNSRequest">The parsed SubscribeDNS request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomSubscribeDNSRequestParser">A delegate to parse custom SubscribeDNS requests.</param>
        public static Boolean TryParse(JObject                                            JSON,
                                       Request_Id                                         RequestId,
                                       SourceRouting                                      Destination,
                                       NetworkPath                                        NetworkPath,
                                       [NotNullWhen(true)]  out SubscribeDNSRequest?      SubscribeDNSRequest,
                                       [NotNullWhen(false)] out String?                   ErrorResponse,
                                       DateTimeOffset?                                    RequestTimestamp                  = null,
                                       TimeSpan?                                          RequestTimeout                    = null,
                                       EventTracking_Id?                                  EventTrackingId                   = null,
                                       CustomJObjectParserDelegate<SubscribeDNSRequest>?  CustomSubscribeDNSRequestParser   = null)
        {

            try
            {

                SubscribeDNSRequest = null;

                if (!DNSPushWire.TryParseSubscribeMessages(JSON, out var messages, out ErrorResponse))
                    return false;

                #region Signatures    [optional, OCPP_CSE]

                if (JSON.ParseOptionalHashSet("signatures",
                                              "cryptographic signatures",
                                              Signature.TryParse,
                                              out HashSet<Signature> Signatures,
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
                                                    out CustomData? CustomData,
                                                    out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                SubscribeDNSRequest = new SubscribeDNSRequest(

                                          Destination,
                                          messages,

                                          null,
                                          null,
                                          Signatures,

                                          CustomData,

                                          RequestId,
                                          RequestTimestamp,
                                          RequestTimeout,
                                          EventTrackingId,
                                          NetworkPath

                                      );

                if (CustomSubscribeDNSRequestParser is not null)
                    SubscribeDNSRequest = CustomSubscribeDNSRequestParser(JSON,
                                                                          SubscribeDNSRequest);

                return true;

            }
            catch (Exception e)
            {
                SubscribeDNSRequest  = null;
                ErrorResponse        = "The given JSON representation of a SubscribeDNS request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(IncludeJSONLDContext = false, CustomSubscribeDNSRequestSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="IncludeJSONLDContext">Whether to include the JSON-LD context or not.</param>
        /// <param name="CustomSubscribeDNSRequestSerializer">A delegate to serialize custom SubscribeDNS requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                IncludeJSONLDContext                  = false,
                              CustomJObjectSerializerDelegate<SubscribeDNSRequest>?  CustomSubscribeDNSRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?            CustomSignatureSerializer             = null,
                              CustomJObjectSerializerDelegate<CustomData>?           CustomCustomDataSerializer            = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",     DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("messages",     ResolveDNSWire.ToJSON(Messages)),

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomSubscribeDNSRequestSerializer is not null
                       ? CustomSubscribeDNSRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out SubscribeDNSRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a SubscribeDNS request - the keys of its
        /// JSON object, and the DSO messages as byte strings.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="SubscribeDNSRequest">The SubscribeDNS request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomSubscribeDNSRequestParser">A delegate to read custom SubscribeDNS requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                       CBOR,
                                           Request_Id                                      RequestId,
                                           SourceRouting                                   Destination,
                                           NetworkPath                                     NetworkPath,
                                           [NotNullWhen(true)]  out SubscribeDNSRequest?   SubscribeDNSRequest,
                                           [NotNullWhen(false)] out String?                ErrorResponse,
                                           DateTimeOffset?                                 RequestTimestamp                  = null,
                                           TimeSpan?                                       RequestTimeout                    = null,
                                           EventTracking_Id?                               EventTrackingId                   = null,
                                           CustomCBORParserDelegate<SubscribeDNSRequest>?  CustomSubscribeDNSRequestParser   = null)
        {

            try
            {

                SubscribeDNSRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a SubscribeDNS request is not a map!";
                    return false;
                }

                if (!DNSPushWire.TryParseSubscribeMessages(CBOR, out var messages, out ErrorResponse))
                    return false;

                CBOR.ParseOptionalList<Signature>("signatures",
                                                  "cryptographic signatures",
                                                  OCPPCBORExtensions.TryParseSignature,
                                                  out var Signatures,
                                                  out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("customData",
                                   "custom data",
                                   OCPPCBORExtensions.TryParseCustomData,
                                   out CustomData? CustomData,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;


                SubscribeDNSRequest = new SubscribeDNSRequest(

                                          Destination,
                                          messages,

                                          null,
                                          null,
                                          Signatures,

                                          CustomData,

                                          RequestId,
                                          RequestTimestamp,
                                          RequestTimeout,
                                          EventTrackingId,
                                          NetworkPath

                                      );

                if (CustomSubscribeDNSRequestParser is not null)
                    SubscribeDNSRequest = CustomSubscribeDNSRequestParser(CBOR,
                                                                          SubscribeDNSRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SubscribeDNSRequest  = null;
                ErrorResponse        = "The given CBOR representation of a SubscribeDNS request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomSubscribeDNSRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this SubscribeDNS request: the keys of its JSON
        /// object, and the DSO messages as byte strings.
        /// </summary>
        /// <param name="CustomSubscribeDNSRequestSerializer">A delegate to serialize custom SubscribeDNS requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<SubscribeDNSRequest>? CustomSubscribeDNSRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("messages",     ResolveDNSWire.ToCBOR(Messages)),
                           ("signatures",   OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",   CustomData?.ToCBOR())
                       );

            return CustomSubscribeDNSRequestSerializer is not null
                       ? CustomSubscribeDNSRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (SubscribeDNSRequest1, SubscribeDNSRequest2)

        /// <summary>
        /// Compares two SubscribeDNS requests for equality.
        /// </summary>
        /// <param name="SubscribeDNSRequest1">A SubscribeDNS request.</param>
        /// <param name="SubscribeDNSRequest2">Another SubscribeDNS request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (SubscribeDNSRequest? SubscribeDNSRequest1,
                                           SubscribeDNSRequest? SubscribeDNSRequest2)
        {

            if (ReferenceEquals(SubscribeDNSRequest1, SubscribeDNSRequest2))
                return true;

            if (SubscribeDNSRequest1 is null || SubscribeDNSRequest2 is null)
                return false;

            return SubscribeDNSRequest1.Equals(SubscribeDNSRequest2);

        }

        #endregion

        #region Operator != (SubscribeDNSRequest1, SubscribeDNSRequest2)

        /// <summary>
        /// Compares two SubscribeDNS requests for inequality.
        /// </summary>
        /// <param name="SubscribeDNSRequest1">A SubscribeDNS request.</param>
        /// <param name="SubscribeDNSRequest2">Another SubscribeDNS request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (SubscribeDNSRequest? SubscribeDNSRequest1,
                                           SubscribeDNSRequest? SubscribeDNSRequest2)

            => !(SubscribeDNSRequest1 == SubscribeDNSRequest2);

        #endregion

        #endregion

        #region IEquatable<SubscribeDNSRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two SubscribeDNS requests for equality.
        /// </summary>
        /// <param name="Object">A SubscribeDNS request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is SubscribeDNSRequest subscribeDNSRequest &&
                   Equals(subscribeDNSRequest);

        #endregion

        #region Equals(SubscribeDNSRequest)

        /// <summary>
        /// Compares two SubscribeDNS requests for equality.
        /// </summary>
        /// <param name="SubscribeDNSRequest">A SubscribeDNS request to compare with.</param>
        public override Boolean Equals(SubscribeDNSRequest? SubscribeDNSRequest)

            => SubscribeDNSRequest is not null &&

               Messages.Count == SubscribeDNSRequest.Messages.Count &&
               Messages.Zip(SubscribeDNSRequest.Messages).All(pair => pair.First.AsSpan().SequenceEqual(pair.Second)) &&

               base.GenericEquals(SubscribeDNSRequest);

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

            => $"{Messages.Count} DSO {(Messages.Count == 1 ? "message" : "messages")}";

        #endregion

    }

}
