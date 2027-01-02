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

namespace cloud.charging.open.protocols.OCPPv1_6.CS
{

    /// <summary>
    /// The TestConnection request: connect to one endpoint of a peer with
    /// exactly the configuration the station would use, ask a Heartbeat and
    /// close again, step by step - section 5.1 of the white paper "CSMS
    /// Migration".
    /// </summary>
    /// <remarks>
    /// Answered at once; the outcome of the test follows in a
    /// NotifyConnectionTestResult request with the same requestId. A test
    /// changes nothing: it is not the peer's connection.
    /// </remarks>
    public class TestConnectionRequest : ARequest<TestConnectionRequest>,
                                         IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v1.6/cs/testConnectionRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext  Context
            => DefaultJSONLDContext;

        /// <summary>
        /// Chosen by the central system; the NotifyConnectionTestResult request carries it.
        /// </summary>
        [Mandatory]
        public Int32          ConnectionTestRequestId    { get; }

        /// <summary>
        /// The peer to test: an instance of OCPPPeerController.
        /// </summary>
        [Mandatory]
        public String         Peer                       { get; }

        /// <summary>
        /// The endpoint of the peer to test (section 3.4); its first when none.
        /// </summary>
        [Optional]
        public String?        ConnectionId               { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new TestConnection request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="ConnectionTestRequestId">Chosen by the central system; the NotifyConnectionTestResult request carries it.</param>
        /// <param name="Peer">The peer to test: an instance of OCPPPeerController.</param>
        /// <param name="ConnectionId">The endpoint of the peer to test; its first when none.</param>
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
        public TestConnectionRequest(SourceRouting            Destination,
                                     Int32                    ConnectionTestRequestId,
                                     String                   Peer,
                                     String?                  ConnectionId          = null,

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
                   nameof(TestConnectionRequest)[..^7],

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

            if (String.IsNullOrWhiteSpace(Peer))
                throw new ArgumentNullException(nameof(Peer), "The given peer must not be null or empty!");

            this.ConnectionTestRequestId  = ConnectionTestRequestId;
            this.Peer                     = Peer.Trim();
            this.ConnectionId             = String.IsNullOrWhiteSpace(ConnectionId)
                                                ? null
                                                : ConnectionId.Trim();

            unchecked
            {

                hashCode = this.ConnectionTestRequestId.GetHashCode()       * 7 ^
                           this.Peer.                   GetHashCode()       * 5 ^
                          (this.ConnectionId?.          GetHashCode() ?? 0) * 3 ^
                           base.                        GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "requestId":     17,
        //     "peer":          "csms-new",
        //     "connectionId":  "8f3c2a1e",
        //     "customData":    { ... }
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a TestConnection request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomTestConnectionRequestParser">An optional delegate to parse custom TestConnection requests.</param>
        public static TestConnectionRequest Parse(JObject                                               JSON,
                                                   Request_Id                                            RequestId,
                                                   SourceRouting                                         Destination,
                                                   NetworkPath                                           NetworkPath,
                                                   DateTimeOffset?                                       RequestTimestamp                     = null,
                                                   TimeSpan?                                             RequestTimeout                       = null,
                                                   EventTracking_Id?                                     EventTrackingId                      = null,
                                                   CustomJObjectParserDelegate<TestConnectionRequest>?  CustomTestConnectionRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var testConnectionRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomTestConnectionRequestParser))
            {
                return testConnectionRequest;
            }

            throw new ArgumentException("The given JSON representation of a TestConnection request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out TestConnectionRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a TestConnection request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="TestConnectionRequest">The parsed TestConnection request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomTestConnectionRequestParser">An optional delegate to parse custom TestConnection requests.</param>
        public static Boolean TryParse(JObject                                               JSON,
                                       Request_Id                                            RequestId,
                                       SourceRouting                                         Destination,
                                       NetworkPath                                           NetworkPath,
                                       [NotNullWhen(true)]  out TestConnectionRequest?      TestConnectionRequest,
                                       [NotNullWhen(false)] out String?                      ErrorResponse,
                                       DateTimeOffset?                                       RequestTimestamp                     = null,
                                       TimeSpan?                                             RequestTimeout                       = null,
                                       EventTracking_Id?                                     EventTrackingId                      = null,
                                       CustomJObjectParserDelegate<TestConnectionRequest>?  CustomTestConnectionRequestParser   = null)
        {

            try
            {

                TestConnectionRequest = null;

                #region ConnectionTestRequestId    [mandatory]

                if (!JSON.ParseMandatory("requestId",
                                         "request identification",
                                         out Int32 connectionTestRequestId,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Peer                  [mandatory]

                if (!JSON.ParseMandatoryText("peer",
                                             "peer to test",
                                             out String? peer,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region ConnectionId            [optional]

                if (JSON.ParseOptional("connectionId",
                                       "endpoint to test",
                                       out String? connectionId,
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


                TestConnectionRequest = new TestConnectionRequest(

                                             Destination,
                                             connectionTestRequestId,
                                             peer,
                                             connectionId,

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

                if (CustomTestConnectionRequestParser is not null)
                    TestConnectionRequest = CustomTestConnectionRequestParser(JSON,
                                                                                TestConnectionRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                TestConnectionRequest  = null;
                ErrorResponse           = "The given JSON representation of a TestConnection request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomTestConnectionRequestSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomTestConnectionRequestSerializer">A delegate to serialize custom TestConnection requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<TestConnectionRequest>?  CustomTestConnectionRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?               CustomSignatureSerializer                = null,
                              CustomJObjectSerializerDelegate<CustomData>?              CustomCustomDataSerializer               = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("requestId",    ConnectionTestRequestId),

                                 new JProperty("peer",           Peer),

                           ConnectionId is not null
                               ? new JProperty("connectionId",   ConnectionId)
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomTestConnectionRequestSerializer is not null
                       ? CustomTestConnectionRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out TestConnectionRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a TestConnection request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="TestConnectionRequest">The TestConnection request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomTestConnectionRequestParser">A delegate to read custom TestConnection requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                          CBOR,
                                           Request_Id                                         RequestId,
                                           SourceRouting                                      Destination,
                                           NetworkPath                                        NetworkPath,
                                           [NotNullWhen(true)]  out TestConnectionRequest?   TestConnectionRequest,
                                           [NotNullWhen(false)] out String?                   ErrorResponse,
                                           DateTimeOffset?                                    RequestTimestamp                     = null,
                                           TimeSpan?                                          RequestTimeout                       = null,
                                           EventTracking_Id?                                  EventTrackingId                      = null,
                                           CustomCBORParserDelegate<TestConnectionRequest>?  CustomTestConnectionRequestParser   = null)
        {

            try
            {

                TestConnectionRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a TestConnection request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryInt64("requestId",
                                              "request identification",
                                              out var requestIdNumber,
                                              out ErrorResponse))
                {
                    return false;
                }

                if (requestIdNumber < Int32.MinValue || requestIdNumber > Int32.MaxValue)
                {
                    ErrorResponse = $"Invalid request identification '{requestIdNumber}'!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("peer",
                                             "peer to test",
                                             out var peer,
                                             out ErrorResponse))
                {
                    return false;
                }

                CBOR.ParseOptionalText("connectionId",
                                       "endpoint to test",
                                       out var connectionId,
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


                TestConnectionRequest = new TestConnectionRequest(

                                             Destination,
                                             (Int32) requestIdNumber,
                                             peer,
                                             connectionId,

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

                if (CustomTestConnectionRequestParser is not null)
                    TestConnectionRequest = CustomTestConnectionRequestParser(CBOR,
                                                                                TestConnectionRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                TestConnectionRequest  = null;
                ErrorResponse           = "The given CBOR representation of a TestConnection request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomTestConnectionRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this TestConnection request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomTestConnectionRequestSerializer">A delegate to serialize custom TestConnection requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<TestConnectionRequest>? CustomTestConnectionRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("requestId",   CBORValue.FromInt64(ConnectionTestRequestId)),
                           ("peer",          OCPPCBORExtensions.Text(Peer)),
                           ("connectionId",  OCPPCBORExtensions.Text(ConnectionId)),
                           ("signatures",  OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",  CustomData?.ToCBOR())
                       );

            return CustomTestConnectionRequestSerializer is not null
                       ? CustomTestConnectionRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (TestConnectionRequest1, TestConnectionRequest2)

        /// <summary>
        /// Compares two TestConnection requests for equality.
        /// </summary>
        /// <param name="TestConnectionRequest1">A TestConnection request.</param>
        /// <param name="TestConnectionRequest2">Another TestConnection request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (TestConnectionRequest? TestConnectionRequest1,
                                           TestConnectionRequest? TestConnectionRequest2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(TestConnectionRequest1, TestConnectionRequest2))
                return true;

            // If one is null, but not both, return false.
            if (TestConnectionRequest1 is null || TestConnectionRequest2 is null)
                return false;

            return TestConnectionRequest1.Equals(TestConnectionRequest2);

        }

        #endregion

        #region Operator != (TestConnectionRequest1, TestConnectionRequest2)

        /// <summary>
        /// Compares two TestConnection requests for inequality.
        /// </summary>
        /// <param name="TestConnectionRequest1">A TestConnection request.</param>
        /// <param name="TestConnectionRequest2">Another TestConnection request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (TestConnectionRequest? TestConnectionRequest1,
                                           TestConnectionRequest? TestConnectionRequest2)

            => !(TestConnectionRequest1 == TestConnectionRequest2);

        #endregion

        #endregion

        #region IEquatable<TestConnectionRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two TestConnection requests for equality.
        /// </summary>
        /// <param name="Object">A TestConnection request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is TestConnectionRequest testConnectionRequest &&
                   Equals(testConnectionRequest);

        #endregion

        #region Equals(TestConnectionRequest)

        /// <summary>
        /// Compares two TestConnection requests for equality.
        /// </summary>
        /// <param name="TestConnectionRequest">A TestConnection request to compare with.</param>
        public override Boolean Equals(TestConnectionRequest? TestConnectionRequest)

            => TestConnectionRequest is not null &&

               ConnectionTestRequestId.Equals(TestConnectionRequest.ConnectionTestRequestId) &&
               String.Equals(Peer,         TestConnectionRequest.Peer)         &&
               String.Equals(ConnectionId, TestConnectionRequest.ConnectionId) &&

               base.GenericEquals(TestConnectionRequest);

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

            => $"Id: {ConnectionTestRequestId}: peer '{Peer}'{(ConnectionId is not null ? $", connection '{ConnectionId}'" : "")}";

        #endregion

    }

}
