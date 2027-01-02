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
    /// The GetConnections request: the connections of the station - section
    /// 5.2 of the white paper "CSMS Migration".
    /// </summary>
    /// <remarks>
    /// Answered at once: the list is the station's own state.
    /// </remarks>
    public class GetConnectionsRequest : ARequest<GetConnectionsRequest>,
                                         IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/getConnectionsRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext  Context
            => DefaultJSONLDContext;

        /// <summary>
        /// Also the endpoints that are not connected now. Default false: only
        /// the live connections.
        /// </summary>
        [Optional]
        public Boolean?       IncludeInactive    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new GetConnections request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="IncludeInactive">Also the endpoints that are not connected now; default false.</param>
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
        public GetConnectionsRequest(SourceRouting            Destination,
                                     Boolean?                 IncludeInactive       = null,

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
                   nameof(GetConnectionsRequest)[..^7],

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

            this.IncludeInactive  = IncludeInactive;

            unchecked
            {

                hashCode = (this.IncludeInactive?.GetHashCode() ?? 0) * 3 ^
                            base.                 GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "includeInactive":  true,
        //     "customData":       { ... }
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a GetConnections request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomGetConnectionsRequestParser">An optional delegate to parse custom GetConnections requests.</param>
        public static GetConnectionsRequest Parse(JObject                                               JSON,
                                                   Request_Id                                            RequestId,
                                                   SourceRouting                                         Destination,
                                                   NetworkPath                                           NetworkPath,
                                                   DateTimeOffset?                                       RequestTimestamp                     = null,
                                                   TimeSpan?                                             RequestTimeout                       = null,
                                                   EventTracking_Id?                                     EventTrackingId                      = null,
                                                   CustomJObjectParserDelegate<GetConnectionsRequest>?  CustomGetConnectionsRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var getConnectionsRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomGetConnectionsRequestParser))
            {
                return getConnectionsRequest;
            }

            throw new ArgumentException("The given JSON representation of a GetConnections request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out GetConnectionsRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a GetConnections request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="GetConnectionsRequest">The parsed GetConnections request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomGetConnectionsRequestParser">An optional delegate to parse custom GetConnections requests.</param>
        public static Boolean TryParse(JObject                                               JSON,
                                       Request_Id                                            RequestId,
                                       SourceRouting                                         Destination,
                                       NetworkPath                                           NetworkPath,
                                       [NotNullWhen(true)]  out GetConnectionsRequest?      GetConnectionsRequest,
                                       [NotNullWhen(false)] out String?                      ErrorResponse,
                                       DateTimeOffset?                                       RequestTimestamp                     = null,
                                       TimeSpan?                                             RequestTimeout                       = null,
                                       EventTracking_Id?                                     EventTrackingId                      = null,
                                       CustomJObjectParserDelegate<GetConnectionsRequest>?  CustomGetConnectionsRequestParser   = null)
        {

            try
            {

                GetConnectionsRequest = null;

                #region IncludeInactive    [optional]

                if (JSON.ParseOptional("includeInactive",
                                       "include inactive",
                                       out Boolean? includeInactive,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Signatures              [optional, OCPP_CSE]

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

                #region CustomData              [optional]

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


                GetConnectionsRequest = new GetConnectionsRequest(

                                             Destination,
                                             includeInactive,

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

                if (CustomGetConnectionsRequestParser is not null)
                    GetConnectionsRequest = CustomGetConnectionsRequestParser(JSON,
                                                                                GetConnectionsRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                GetConnectionsRequest  = null;
                ErrorResponse           = "The given JSON representation of a GetConnections request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomGetConnectionsRequestSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomGetConnectionsRequestSerializer">A delegate to serialize custom GetConnections requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<GetConnectionsRequest>?  CustomGetConnectionsRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?               CustomSignatureSerializer                = null,
                              CustomJObjectSerializerDelegate<CustomData>?              CustomCustomDataSerializer               = null)
        {

            var json = JSONObject.Create(

                           IncludeInactive.HasValue
                               ? new JProperty("includeInactive",  IncludeInactive.Value)
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomGetConnectionsRequestSerializer is not null
                       ? CustomGetConnectionsRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out GetConnectionsRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a GetConnections request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="GetConnectionsRequest">The GetConnections request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomGetConnectionsRequestParser">A delegate to read custom GetConnections requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                          CBOR,
                                           Request_Id                                         RequestId,
                                           SourceRouting                                      Destination,
                                           NetworkPath                                        NetworkPath,
                                           [NotNullWhen(true)]  out GetConnectionsRequest?   GetConnectionsRequest,
                                           [NotNullWhen(false)] out String?                   ErrorResponse,
                                           DateTimeOffset?                                    RequestTimestamp                     = null,
                                           TimeSpan?                                          RequestTimeout                       = null,
                                           EventTracking_Id?                                  EventTrackingId                      = null,
                                           CustomCBORParserDelegate<GetConnectionsRequest>?  CustomGetConnectionsRequestParser   = null)
        {

            try
            {

                GetConnectionsRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a GetConnections request is not a map!";
                    return false;
                }

                CBOR.ParseOptionalBoolean("includeInactive",
                                          "include inactive",
                                          out var includeInactive,
                                          out ErrorResponse);

                if (ErrorResponse is not null)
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


                GetConnectionsRequest = new GetConnectionsRequest(

                                             Destination,
                                             includeInactive,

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

                if (CustomGetConnectionsRequestParser is not null)
                    GetConnectionsRequest = CustomGetConnectionsRequestParser(CBOR,
                                                                                GetConnectionsRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                GetConnectionsRequest  = null;
                ErrorResponse           = "The given CBOR representation of a GetConnections request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomGetConnectionsRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this GetConnections request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomGetConnectionsRequestSerializer">A delegate to serialize custom GetConnections requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<GetConnectionsRequest>? CustomGetConnectionsRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("includeInactive",  OCPPCBORExtensions.Flag(IncludeInactive)),
                           ("signatures",  OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",  CustomData?.ToCBOR())
                       );

            return CustomGetConnectionsRequestSerializer is not null
                       ? CustomGetConnectionsRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (GetConnectionsRequest1, GetConnectionsRequest2)

        /// <summary>
        /// Compares two GetConnections requests for equality.
        /// </summary>
        /// <param name="GetConnectionsRequest1">A GetConnections request.</param>
        /// <param name="GetConnectionsRequest2">Another GetConnections request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (GetConnectionsRequest? GetConnectionsRequest1,
                                           GetConnectionsRequest? GetConnectionsRequest2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(GetConnectionsRequest1, GetConnectionsRequest2))
                return true;

            // If one is null, but not both, return false.
            if (GetConnectionsRequest1 is null || GetConnectionsRequest2 is null)
                return false;

            return GetConnectionsRequest1.Equals(GetConnectionsRequest2);

        }

        #endregion

        #region Operator != (GetConnectionsRequest1, GetConnectionsRequest2)

        /// <summary>
        /// Compares two GetConnections requests for inequality.
        /// </summary>
        /// <param name="GetConnectionsRequest1">A GetConnections request.</param>
        /// <param name="GetConnectionsRequest2">Another GetConnections request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (GetConnectionsRequest? GetConnectionsRequest1,
                                           GetConnectionsRequest? GetConnectionsRequest2)

            => !(GetConnectionsRequest1 == GetConnectionsRequest2);

        #endregion

        #endregion

        #region IEquatable<GetConnectionsRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two GetConnections requests for equality.
        /// </summary>
        /// <param name="Object">A GetConnections request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is GetConnectionsRequest getConnectionsRequest &&
                   Equals(getConnectionsRequest);

        #endregion

        #region Equals(GetConnectionsRequest)

        /// <summary>
        /// Compares two GetConnections requests for equality.
        /// </summary>
        /// <param name="GetConnectionsRequest">A GetConnections request to compare with.</param>
        public override Boolean Equals(GetConnectionsRequest? GetConnectionsRequest)

            => GetConnectionsRequest is not null &&

               IncludeInactive.Equals(GetConnectionsRequest.IncludeInactive) &&

               base.GenericEquals(GetConnectionsRequest);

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

            => IncludeInactive == true
                   ? "All connections"
                   : "Live connections";

        #endregion

    }

}
