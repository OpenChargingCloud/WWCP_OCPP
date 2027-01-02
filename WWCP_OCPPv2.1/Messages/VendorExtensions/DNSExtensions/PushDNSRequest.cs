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

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// The PushDNS request: unidirectional DNS Stateful Operations the node that was dialled
    /// sends the node that dialled it - a CSMS or local controller its charging station - with
    /// the changes of the names it subscribed to by SubscribeDNS (white paper "DNS Push for
    /// OCPP", section 4.3).
    /// </summary>
    /// <remarks>
    /// The messages are complete DSO messages in wire format (RFC 8490), each a PUSH (RFC 8765)
    /// or a Retry Delay; they are carried, not read here, and have no DSO response.
    /// </remarks>
    public class PushDNSRequest : ARequest<PushDNSRequest>,
                                       IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/pushDNSRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext          Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The DSO messages: 1 to 16 complete DSO messages in wire format, at most 16382 octets each.
        /// </summary>
        [Mandatory]
        public IReadOnlyList<Byte[]>  Messages    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new PushDNS request.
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
        public PushDNSRequest(SourceRouting               Destination,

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
                   nameof(PushDNSRequest)[..^7],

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
        //   "messages":  [ "AAAwAAAAAAAAAAAAAEEAGwdleGFtcGxlA2NvbQAAAQABAAAOEAAEwAACAQ==" ]
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a PushDNS request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomPushDNSRequestParser">A delegate to parse custom PushDNS requests.</param>
        public static PushDNSRequest Parse(JObject                                            JSON,
                                                Request_Id                                         RequestId,
                                                SourceRouting                                      Destination,
                                                NetworkPath                                        NetworkPath,
                                                DateTimeOffset?                                    RequestTimestamp                  = null,
                                                TimeSpan?                                          RequestTimeout                    = null,
                                                EventTracking_Id?                                  EventTrackingId                   = null,
                                                CustomJObjectParserDelegate<PushDNSRequest>?  CustomPushDNSRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var pushDNSRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomPushDNSRequestParser))
            {
                return pushDNSRequest;
            }

            throw new ArgumentException("The given JSON representation of a PushDNS request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out PushDNSRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a PushDNS request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="PushDNSRequest">The parsed PushDNS request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomPushDNSRequestParser">A delegate to parse custom PushDNS requests.</param>
        public static Boolean TryParse(JObject                                            JSON,
                                       Request_Id                                         RequestId,
                                       SourceRouting                                      Destination,
                                       NetworkPath                                        NetworkPath,
                                       [NotNullWhen(true)]  out PushDNSRequest?      PushDNSRequest,
                                       [NotNullWhen(false)] out String?                   ErrorResponse,
                                       DateTimeOffset?                                    RequestTimestamp                  = null,
                                       TimeSpan?                                          RequestTimeout                    = null,
                                       EventTracking_Id?                                  EventTrackingId                   = null,
                                       CustomJObjectParserDelegate<PushDNSRequest>?  CustomPushDNSRequestParser   = null)
        {

            try
            {

                PushDNSRequest = null;

                if (!DNSPushWire.TryParsePushMessages(JSON, out var messages, out ErrorResponse))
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


                PushDNSRequest = new PushDNSRequest(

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

                if (CustomPushDNSRequestParser is not null)
                    PushDNSRequest = CustomPushDNSRequestParser(JSON,
                                                                          PushDNSRequest);

                return true;

            }
            catch (Exception e)
            {
                PushDNSRequest  = null;
                ErrorResponse        = "The given JSON representation of a PushDNS request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(IncludeJSONLDContext = false, CustomPushDNSRequestSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="IncludeJSONLDContext">Whether to include the JSON-LD context or not.</param>
        /// <param name="CustomPushDNSRequestSerializer">A delegate to serialize custom PushDNS requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                IncludeJSONLDContext                  = false,
                              CustomJObjectSerializerDelegate<PushDNSRequest>?  CustomPushDNSRequestSerializer   = null,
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

            return CustomPushDNSRequestSerializer is not null
                       ? CustomPushDNSRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out PushDNSRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a PushDNS request - the keys of its
        /// JSON object, and the DSO messages as byte strings.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="PushDNSRequest">The PushDNS request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomPushDNSRequestParser">A delegate to read custom PushDNS requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                       CBOR,
                                           Request_Id                                      RequestId,
                                           SourceRouting                                   Destination,
                                           NetworkPath                                     NetworkPath,
                                           [NotNullWhen(true)]  out PushDNSRequest?   PushDNSRequest,
                                           [NotNullWhen(false)] out String?                ErrorResponse,
                                           DateTimeOffset?                                 RequestTimestamp                  = null,
                                           TimeSpan?                                       RequestTimeout                    = null,
                                           EventTracking_Id?                               EventTrackingId                   = null,
                                           CustomCBORParserDelegate<PushDNSRequest>?  CustomPushDNSRequestParser   = null)
        {

            try
            {

                PushDNSRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a PushDNS request is not a map!";
                    return false;
                }

                if (!DNSPushWire.TryParsePushMessages(CBOR, out var messages, out ErrorResponse))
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


                PushDNSRequest = new PushDNSRequest(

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

                if (CustomPushDNSRequestParser is not null)
                    PushDNSRequest = CustomPushDNSRequestParser(CBOR,
                                                                          PushDNSRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                PushDNSRequest  = null;
                ErrorResponse        = "The given CBOR representation of a PushDNS request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomPushDNSRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this PushDNS request: the keys of its JSON
        /// object, and the DSO messages as byte strings.
        /// </summary>
        /// <param name="CustomPushDNSRequestSerializer">A delegate to serialize custom PushDNS requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<PushDNSRequest>? CustomPushDNSRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("messages",     ResolveDNSWire.ToCBOR(Messages)),
                           ("signatures",   OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",   CustomData?.ToCBOR())
                       );

            return CustomPushDNSRequestSerializer is not null
                       ? CustomPushDNSRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (PushDNSRequest1, PushDNSRequest2)

        /// <summary>
        /// Compares two PushDNS requests for equality.
        /// </summary>
        /// <param name="PushDNSRequest1">A PushDNS request.</param>
        /// <param name="PushDNSRequest2">Another PushDNS request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (PushDNSRequest? PushDNSRequest1,
                                           PushDNSRequest? PushDNSRequest2)
        {

            if (ReferenceEquals(PushDNSRequest1, PushDNSRequest2))
                return true;

            if (PushDNSRequest1 is null || PushDNSRequest2 is null)
                return false;

            return PushDNSRequest1.Equals(PushDNSRequest2);

        }

        #endregion

        #region Operator != (PushDNSRequest1, PushDNSRequest2)

        /// <summary>
        /// Compares two PushDNS requests for inequality.
        /// </summary>
        /// <param name="PushDNSRequest1">A PushDNS request.</param>
        /// <param name="PushDNSRequest2">Another PushDNS request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (PushDNSRequest? PushDNSRequest1,
                                           PushDNSRequest? PushDNSRequest2)

            => !(PushDNSRequest1 == PushDNSRequest2);

        #endregion

        #endregion

        #region IEquatable<PushDNSRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two PushDNS requests for equality.
        /// </summary>
        /// <param name="Object">A PushDNS request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is PushDNSRequest pushDNSRequest &&
                   Equals(pushDNSRequest);

        #endregion

        #region Equals(PushDNSRequest)

        /// <summary>
        /// Compares two PushDNS requests for equality.
        /// </summary>
        /// <param name="PushDNSRequest">A PushDNS request to compare with.</param>
        public override Boolean Equals(PushDNSRequest? PushDNSRequest)

            => PushDNSRequest is not null &&

               Messages.Count == PushDNSRequest.Messages.Count &&
               Messages.Zip(PushDNSRequest.Messages).All(pair => pair.First.AsSpan().SequenceEqual(pair.Second)) &&

               base.GenericEquals(PushDNSRequest);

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
