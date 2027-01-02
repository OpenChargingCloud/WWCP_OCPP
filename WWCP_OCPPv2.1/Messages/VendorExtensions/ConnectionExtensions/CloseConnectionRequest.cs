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
    /// The CloseConnection request: close one connection of the station -
    /// section 5.3 of the white paper "CSMS Migration".
    /// </summary>
    /// <remarks>
    /// The connection is closed after the response has been sent, with a
    /// normal close. A persistent connection is made again: closing it is a
    /// reconnect. An on demand connection stays closed.
    /// </remarks>
    public class CloseConnectionRequest : ARequest<CloseConnectionRequest>,
                                         IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/closeConnectionRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext  Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The connection to close (section 3.4).
        /// </summary>
        [Mandatory]
        public String         ConnectionId    { get; }

        /// <summary>
        /// Why: written to the security log and into the close frame, shortened
        /// to what fits.
        /// </summary>
        [Optional]
        public String?        Reason          { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new CloseConnection request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="ConnectionId">The connection to close.</param>
        /// <param name="Reason">Why.</param>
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
        public CloseConnectionRequest(SourceRouting            Destination,
                                     String                   ConnectionId,
                                     String?                  Reason                = null,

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
                   nameof(CloseConnectionRequest)[..^7],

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

            if (String.IsNullOrWhiteSpace(ConnectionId))
                throw new ArgumentNullException(nameof(ConnectionId), "The given connection id must not be null or empty!");

            this.ConnectionId  = ConnectionId.Trim();
            this.Reason        = String.IsNullOrWhiteSpace(Reason)
                                     ? null
                                     : Reason.Trim();

            unchecked
            {

                hashCode = this.ConnectionId.GetHashCode()       * 5 ^
                          (this.Reason?.     GetHashCode() ?? 0) * 3 ^
                           base.             GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "connectionId":  "a1d07b44",
        //     "reason":        "Migrated to NEWCPO.",
        //     "customData":    { ... }
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a CloseConnection request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomCloseConnectionRequestParser">An optional delegate to parse custom CloseConnection requests.</param>
        public static CloseConnectionRequest Parse(JObject                                               JSON,
                                                   Request_Id                                            RequestId,
                                                   SourceRouting                                         Destination,
                                                   NetworkPath                                           NetworkPath,
                                                   DateTimeOffset?                                       RequestTimestamp                     = null,
                                                   TimeSpan?                                             RequestTimeout                       = null,
                                                   EventTracking_Id?                                     EventTrackingId                      = null,
                                                   CustomJObjectParserDelegate<CloseConnectionRequest>?  CustomCloseConnectionRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var closeConnectionRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomCloseConnectionRequestParser))
            {
                return closeConnectionRequest;
            }

            throw new ArgumentException("The given JSON representation of a CloseConnection request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out CloseConnectionRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a CloseConnection request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="CloseConnectionRequest">The parsed CloseConnection request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomCloseConnectionRequestParser">An optional delegate to parse custom CloseConnection requests.</param>
        public static Boolean TryParse(JObject                                               JSON,
                                       Request_Id                                            RequestId,
                                       SourceRouting                                         Destination,
                                       NetworkPath                                           NetworkPath,
                                       [NotNullWhen(true)]  out CloseConnectionRequest?      CloseConnectionRequest,
                                       [NotNullWhen(false)] out String?                      ErrorResponse,
                                       DateTimeOffset?                                       RequestTimestamp                     = null,
                                       TimeSpan?                                             RequestTimeout                       = null,
                                       EventTracking_Id?                                     EventTrackingId                      = null,
                                       CustomJObjectParserDelegate<CloseConnectionRequest>?  CustomCloseConnectionRequestParser   = null)
        {

            try
            {

                CloseConnectionRequest = null;

                #region ConnectionId    [mandatory]

                if (!JSON.ParseMandatoryText("connectionId",
                                             "connection to close",
                                             out String? connectionId,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Reason          [optional]

                if (JSON.ParseOptional("reason",
                                       "reason",
                                       out String? reason,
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


                CloseConnectionRequest = new CloseConnectionRequest(

                                             Destination,
                                             connectionId,
                                             reason,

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

                if (CustomCloseConnectionRequestParser is not null)
                    CloseConnectionRequest = CustomCloseConnectionRequestParser(JSON,
                                                                                CloseConnectionRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                CloseConnectionRequest  = null;
                ErrorResponse           = "The given JSON representation of a CloseConnection request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomCloseConnectionRequestSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomCloseConnectionRequestSerializer">A delegate to serialize custom CloseConnection requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<CloseConnectionRequest>?  CustomCloseConnectionRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?               CustomSignatureSerializer                = null,
                              CustomJObjectSerializerDelegate<CustomData>?              CustomCustomDataSerializer               = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("connectionId",   ConnectionId),

                           Reason is not null
                               ? new JProperty("reason",         Reason)
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomCloseConnectionRequestSerializer is not null
                       ? CustomCloseConnectionRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out CloseConnectionRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a CloseConnection request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="CloseConnectionRequest">The CloseConnection request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomCloseConnectionRequestParser">A delegate to read custom CloseConnection requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                          CBOR,
                                           Request_Id                                         RequestId,
                                           SourceRouting                                      Destination,
                                           NetworkPath                                        NetworkPath,
                                           [NotNullWhen(true)]  out CloseConnectionRequest?   CloseConnectionRequest,
                                           [NotNullWhen(false)] out String?                   ErrorResponse,
                                           DateTimeOffset?                                    RequestTimestamp                     = null,
                                           TimeSpan?                                          RequestTimeout                       = null,
                                           EventTracking_Id?                                  EventTrackingId                      = null,
                                           CustomCBORParserDelegate<CloseConnectionRequest>?  CustomCloseConnectionRequestParser   = null)
        {

            try
            {

                CloseConnectionRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a CloseConnection request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("connectionId",
                                             "connection to close",
                                             out var connectionId,
                                             out ErrorResponse))
                {
                    return false;
                }

                CBOR.ParseOptionalText("reason",
                                       "reason",
                                       out var reason,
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


                CloseConnectionRequest = new CloseConnectionRequest(

                                             Destination,
                                             connectionId,
                                             reason,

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

                if (CustomCloseConnectionRequestParser is not null)
                    CloseConnectionRequest = CustomCloseConnectionRequestParser(CBOR,
                                                                                CloseConnectionRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                CloseConnectionRequest  = null;
                ErrorResponse           = "The given CBOR representation of a CloseConnection request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomCloseConnectionRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this CloseConnection request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomCloseConnectionRequestSerializer">A delegate to serialize custom CloseConnection requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<CloseConnectionRequest>? CustomCloseConnectionRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("connectionId",  OCPPCBORExtensions.Text(ConnectionId)),
                           ("reason",        OCPPCBORExtensions.Text(Reason)),
                           ("signatures",  OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",  CustomData?.ToCBOR())
                       );

            return CustomCloseConnectionRequestSerializer is not null
                       ? CustomCloseConnectionRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (CloseConnectionRequest1, CloseConnectionRequest2)

        /// <summary>
        /// Compares two CloseConnection requests for equality.
        /// </summary>
        /// <param name="CloseConnectionRequest1">A CloseConnection request.</param>
        /// <param name="CloseConnectionRequest2">Another CloseConnection request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (CloseConnectionRequest? CloseConnectionRequest1,
                                           CloseConnectionRequest? CloseConnectionRequest2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(CloseConnectionRequest1, CloseConnectionRequest2))
                return true;

            // If one is null, but not both, return false.
            if (CloseConnectionRequest1 is null || CloseConnectionRequest2 is null)
                return false;

            return CloseConnectionRequest1.Equals(CloseConnectionRequest2);

        }

        #endregion

        #region Operator != (CloseConnectionRequest1, CloseConnectionRequest2)

        /// <summary>
        /// Compares two CloseConnection requests for inequality.
        /// </summary>
        /// <param name="CloseConnectionRequest1">A CloseConnection request.</param>
        /// <param name="CloseConnectionRequest2">Another CloseConnection request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (CloseConnectionRequest? CloseConnectionRequest1,
                                           CloseConnectionRequest? CloseConnectionRequest2)

            => !(CloseConnectionRequest1 == CloseConnectionRequest2);

        #endregion

        #endregion

        #region IEquatable<CloseConnectionRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two CloseConnection requests for equality.
        /// </summary>
        /// <param name="Object">A CloseConnection request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is CloseConnectionRequest closeConnectionRequest &&
                   Equals(closeConnectionRequest);

        #endregion

        #region Equals(CloseConnectionRequest)

        /// <summary>
        /// Compares two CloseConnection requests for equality.
        /// </summary>
        /// <param name="CloseConnectionRequest">A CloseConnection request to compare with.</param>
        public override Boolean Equals(CloseConnectionRequest? CloseConnectionRequest)

            => CloseConnectionRequest is not null &&

               String.Equals(ConnectionId, CloseConnectionRequest.ConnectionId) &&
               String.Equals(Reason,       CloseConnectionRequest.Reason)       &&

               base.GenericEquals(CloseConnectionRequest);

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

            => $"Close connection '{ConnectionId}'{(Reason is not null ? $": {Reason}" : "")}";

        #endregion

    }

}
