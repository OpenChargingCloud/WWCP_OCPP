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

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The ResolveDNS request: DNS queries a node asks the node it is connected to upwards - a
    /// charging station its local controller or CSMS, a local controller its CSMS - to answer
    /// (white paper "DNS over OCPP", section 3.1).
    /// </summary>
    /// <remarks>
    /// The queries are complete DNS messages in wire format (RFC 1035 section 4), each with one
    /// question, ID 0 and padded (RFC 8467); the answers come in the same order. Whatever goes wrong
    /// with a query is said in its answer, in DNS, and not by OCPP.
    /// </remarks>
    public class ResolveDNSRequest : ARequest<ResolveDNSRequest>,
                                     IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/cs/resolveDNSRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext          Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The DNS queries: 1 to 16 complete DNS messages in wire format.
        /// </summary>
        [Mandatory]
        public IReadOnlyList<Byte[]>  Queries     { get; }

        /// <summary>
        /// How long the asker waits for the answers, in seconds: 1 to 30, 10 where null.
        /// </summary>
        [Optional]
        public Byte?                  Timeout     { get; }

        /// <summary>
        /// The identities of the nodes that forwarded the queries, the first first: at most four.
        /// </summary>
        [Optional]
        public IReadOnlyList<String>  Via         { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new ResolveDNS request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        ///
        /// <param name="Queries">The DNS queries: 1 to 16 complete DNS messages in wire format.</param>
        /// <param name="Timeout">How long the asker waits for the answers, in seconds: 1 to 30, 10 where null.</param>
        /// <param name="Via">The identities of the nodes that forwarded the queries, the first first.</param>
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
        public ResolveDNSRequest(SourceRouting               Destination,

                                 IEnumerable<Byte[]>         Queries,
                                 Byte?                       Timeout               = null,
                                 IEnumerable<String>?        Via                   = null,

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
                   nameof(ResolveDNSRequest)[..^7],

                   SignKeys,
                   SignInfos,
                   Signatures,

                   CustomData,

                   RequestId,
                   RequestTimestamp,
                   // The asker waits for the OCPP answer a little longer than for the DNS
                   // answers: a query without its answer in time is answered SERVFAIL.
                   RequestTimeout ?? TimeSpan.FromSeconds((Timeout ?? ResolveDNSWire.DefaultTimeoutSeconds) + 5),
                   EventTrackingId,
                   NetworkPath,
                   SerializationFormat ?? SerializationFormats.JSON,
                   CancellationToken)

        {

            this.Queries  = [.. Queries];
            this.Timeout  = Timeout;
            this.Via      = Via is not null ? [.. Via] : [];

            unchecked
            {

                var queriesHash = 0;

                foreach (var query in this.Queries)
                    queriesHash = queriesHash * 31 ^ Convert.ToBase64String(query).GetHashCode();

                hashCode = queriesHash                         * 7 ^
                          (this.Timeout?.GetHashCode() ?? 0)   * 5 ^
                           String.Join("\n", this.Via).GetHashCode() * 3 ^
                           base.GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //   "queries":  [ "AAABAAABAAAAAAABB2V4YW1wbGUDY29tAAABAAEAACkQAAAAAAAAAA==" ],
        //   "timeout":  10,
        //   "via":      [ "lc-17" ]
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a ResolveDNS request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomResolveDNSRequestParser">A delegate to parse custom ResolveDNS requests.</param>
        public static ResolveDNSRequest Parse(JObject                                          JSON,
                                              Request_Id                                       RequestId,
                                              SourceRouting                                    Destination,
                                              NetworkPath                                      NetworkPath,
                                              DateTimeOffset?                                  RequestTimestamp                = null,
                                              TimeSpan?                                        RequestTimeout                  = null,
                                              EventTracking_Id?                                EventTrackingId                 = null,
                                              CustomJObjectParserDelegate<ResolveDNSRequest>?  CustomResolveDNSRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var resolveDNSRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomResolveDNSRequestParser))
            {
                return resolveDNSRequest;
            }

            throw new ArgumentException("The given JSON representation of a ResolveDNS request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out ResolveDNSRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a ResolveDNS request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="ResolveDNSRequest">The parsed ResolveDNS request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomResolveDNSRequestParser">A delegate to parse custom ResolveDNS requests.</param>
        public static Boolean TryParse(JObject                                          JSON,
                                       Request_Id                                       RequestId,
                                       SourceRouting                                    Destination,
                                       NetworkPath                                      NetworkPath,
                                       [NotNullWhen(true)]  out ResolveDNSRequest?      ResolveDNSRequest,
                                       [NotNullWhen(false)] out String?                 ErrorResponse,
                                       DateTimeOffset?                                  RequestTimestamp                = null,
                                       TimeSpan?                                        RequestTimeout                  = null,
                                       EventTracking_Id?                                EventTrackingId                 = null,
                                       CustomJObjectParserDelegate<ResolveDNSRequest>?  CustomResolveDNSRequestParser   = null)
        {

            try
            {

                ResolveDNSRequest = null;

                if (!ResolveDNSWire.TryParseJSON   (JSON, "queries", true, out var queries, out ErrorResponse))
                    return false;

                if (!ResolveDNSWire.TryParseTimeout(JSON, out var timeout, out ErrorResponse))
                    return false;

                if (!ResolveDNSWire.TryParseVia    (JSON, out var via,     out ErrorResponse))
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


                ResolveDNSRequest = new ResolveDNSRequest(

                                        Destination,
                                        queries,
                                        timeout,
                                        via,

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

                if (CustomResolveDNSRequestParser is not null)
                    ResolveDNSRequest = CustomResolveDNSRequestParser(JSON,
                                                                      ResolveDNSRequest);

                return true;

            }
            catch (Exception e)
            {
                ResolveDNSRequest  = null;
                ErrorResponse      = "The given JSON representation of a ResolveDNS request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(IncludeJSONLDContext = false, CustomResolveDNSRequestSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="IncludeJSONLDContext">Whether to include the JSON-LD context or not.</param>
        /// <param name="CustomResolveDNSRequestSerializer">A delegate to serialize custom ResolveDNS requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                              IncludeJSONLDContext                = false,
                              CustomJObjectSerializerDelegate<ResolveDNSRequest>?  CustomResolveDNSRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?          CustomSignatureSerializer           = null,
                              CustomJObjectSerializerDelegate<CustomData>?         CustomCustomDataSerializer          = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",     DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("queries",      ResolveDNSWire.ToJSON(Queries)),

                           Timeout.HasValue
                               ? new JProperty("timeout",      Timeout.Value)
                               : null,

                           Via.Count > 0
                               ? new JProperty("via",          new JArray(Via))
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomResolveDNSRequestSerializer is not null
                       ? CustomResolveDNSRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out ResolveDNSRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a ResolveDNS request - the keys of its JSON
        /// object, and the DNS messages as byte strings.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="ResolveDNSRequest">The ResolveDNS request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomResolveDNSRequestParser">A delegate to read custom ResolveDNS requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                     CBOR,
                                           Request_Id                                    RequestId,
                                           SourceRouting                                 Destination,
                                           NetworkPath                                   NetworkPath,
                                           [NotNullWhen(true)]  out ResolveDNSRequest?   ResolveDNSRequest,
                                           [NotNullWhen(false)] out String?              ErrorResponse,
                                           DateTimeOffset?                               RequestTimestamp                = null,
                                           TimeSpan?                                     RequestTimeout                  = null,
                                           EventTracking_Id?                             EventTrackingId                 = null,
                                           CustomCBORParserDelegate<ResolveDNSRequest>?  CustomResolveDNSRequestParser   = null)
        {

            try
            {

                ResolveDNSRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a ResolveDNS request is not a map!";
                    return false;
                }

                if (!ResolveDNSWire.TryParseCBOR   (CBOR, "queries", true, out var queries, out ErrorResponse))
                    return false;

                if (!ResolveDNSWire.TryParseTimeout(CBOR, out var timeout, out ErrorResponse))
                    return false;

                if (!ResolveDNSWire.TryParseVia    (CBOR, out var via,     out ErrorResponse))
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


                ResolveDNSRequest = new ResolveDNSRequest(

                                        Destination,
                                        queries,
                                        timeout,
                                        via,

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

                if (CustomResolveDNSRequestParser is not null)
                    ResolveDNSRequest = CustomResolveDNSRequestParser(CBOR,
                                                                      ResolveDNSRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ResolveDNSRequest  = null;
                ErrorResponse      = "The given CBOR representation of a ResolveDNS request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomResolveDNSRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this ResolveDNS request: the keys of its JSON object,
        /// and the DNS messages as byte strings.
        /// </summary>
        /// <param name="CustomResolveDNSRequestSerializer">A delegate to serialize custom ResolveDNS requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<ResolveDNSRequest>? CustomResolveDNSRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("queries",      ResolveDNSWire.ToCBOR(Queries)),
                           ("timeout",      Timeout.HasValue ? CBORValue.FromUInt64(Timeout.Value) : (CBORValue?) null),
                           ("via",          OCPPCBORExtensions.Array(Via, CBORValue.FromText)),
                           ("signatures",   OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",   CustomData?.ToCBOR())
                       );

            return CustomResolveDNSRequestSerializer is not null
                       ? CustomResolveDNSRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (ResolveDNSRequest1, ResolveDNSRequest2)

        /// <summary>
        /// Compares two ResolveDNS requests for equality.
        /// </summary>
        /// <param name="ResolveDNSRequest1">A ResolveDNS request.</param>
        /// <param name="ResolveDNSRequest2">Another ResolveDNS request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (ResolveDNSRequest? ResolveDNSRequest1,
                                           ResolveDNSRequest? ResolveDNSRequest2)
        {

            if (ReferenceEquals(ResolveDNSRequest1, ResolveDNSRequest2))
                return true;

            if (ResolveDNSRequest1 is null || ResolveDNSRequest2 is null)
                return false;

            return ResolveDNSRequest1.Equals(ResolveDNSRequest2);

        }

        #endregion

        #region Operator != (ResolveDNSRequest1, ResolveDNSRequest2)

        /// <summary>
        /// Compares two ResolveDNS requests for inequality.
        /// </summary>
        /// <param name="ResolveDNSRequest1">A ResolveDNS request.</param>
        /// <param name="ResolveDNSRequest2">Another ResolveDNS request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (ResolveDNSRequest? ResolveDNSRequest1,
                                           ResolveDNSRequest? ResolveDNSRequest2)

            => !(ResolveDNSRequest1 == ResolveDNSRequest2);

        #endregion

        #endregion

        #region IEquatable<ResolveDNSRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two ResolveDNS requests for equality.
        /// </summary>
        /// <param name="Object">A ResolveDNS request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is ResolveDNSRequest resolveDNSRequest &&
                   Equals(resolveDNSRequest);

        #endregion

        #region Equals(ResolveDNSRequest)

        /// <summary>
        /// Compares two ResolveDNS requests for equality.
        /// </summary>
        /// <param name="ResolveDNSRequest">A ResolveDNS request to compare with.</param>
        public override Boolean Equals(ResolveDNSRequest? ResolveDNSRequest)

            => ResolveDNSRequest is not null &&

               Queries.Count == ResolveDNSRequest.Queries.Count &&
               Queries.Zip(ResolveDNSRequest.Queries).All(pair => pair.First.AsSpan().SequenceEqual(pair.Second)) &&

               Timeout == ResolveDNSRequest.Timeout &&
               Via.SequenceEqual(ResolveDNSRequest.Via) &&

               base.GenericEquals(ResolveDNSRequest);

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

            => $"{Queries.Count} DNS {(Queries.Count == 1 ? "query" : "queries")}{(Via.Count > 0 ? $" via {String.Join(", ", Via)}" : "")}";

        #endregion

    }

}
