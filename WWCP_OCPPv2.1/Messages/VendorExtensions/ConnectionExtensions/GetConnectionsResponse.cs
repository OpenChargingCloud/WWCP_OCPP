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
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// A GetConnections response: the connections of the station, the
    /// primary's first - section 5.2 of the white paper "CSMS Migration".
    /// </summary>
    public class GetConnectionsResponse : AResponse<GetConnectionsRequest,
                                                GetConnectionsResponse>,
                                      IResponse<Result>
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/cs/getConnectionsResponse");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext  Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The connections, the primary's first.
        /// </summary>
        [Mandatory]
        public IEnumerable<ConnectionInfo>  Connections    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new GetConnections response.
        /// </summary>
        /// <param name="Request">The GetConnections request leading to this response.</param>
        /// <param name="Connections">The connections, the primary's first.</param>
        /// 
        /// <param name="Result">The machine-readable result code.</param>
        /// <param name="ResponseTimestamp">The timestamp of the response message.</param>
        /// 
        /// <param name="Destination">The destination identification of the message within the overlay network.</param>
        /// <param name="NetworkPath">The networking path of the message through the overlay network.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to be used for signing this message.</param>
        /// <param name="SignInfos">An optional enumeration of information to be used for signing this message.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures of this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// <param name="SerializationFormat">The optional serialization format for this response.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public GetConnectionsResponse(GetConnectionsRequest        Request,
                                  IEnumerable<ConnectionInfo>  Connections,

                                  Result?                  Result                = null,
                                  DateTimeOffset?          ResponseTimestamp     = null,

                                  SourceRouting?           Destination           = null,
                                  NetworkPath?             NetworkPath           = null,

                                  IEnumerable<KeyPair>?    SignKeys              = null,
                                  IEnumerable<SignInfo>?   SignInfos             = null,
                                  IEnumerable<Signature>?  Signatures            = null,

                                  CustomData?              CustomData            = null,

                                  SerializationFormats?    SerializationFormat   = null,
                                  CancellationToken        CancellationToken     = default)

            : base(Request,
                   Result ?? Result.OK(),
                   ResponseTimestamp,

                   Destination,
                   NetworkPath,

                   SignKeys,
                   SignInfos,
                   Signatures,

                   CustomData,

                   SerializationFormat,
                   CancellationToken)

        {

            this.Connections  = Connections.ToArray();

            unchecked
            {

                hashCode = this.Connections.CalcHashCode() * 3 ^
                           base.            GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // tba.

        #endregion

        #region (static) Parse   (Request, JSON, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a GetConnections response.
        /// </summary>
        /// <param name="Request">The GetConnections request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="ResponseTimestamp">The timestamp of the response message creation.</param>
        /// <param name="CustomGetConnectionsResponseParser">An optional delegate to parse custom GetConnections responses.</param>
        /// <param name="CustomSignatureParser">A delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">A delegate to parse custom data objects.</param>
        public static GetConnectionsResponse Parse(GetConnectionsRequest                                 Request,
                                               JObject                                           JSON,
                                               SourceRouting                                     Destination,
                                               NetworkPath                                       NetworkPath,
                                               DateTimeOffset?                                   ResponseTimestamp                = null,
                                               CustomJObjectParserDelegate<GetConnectionsResponse>?  CustomGetConnectionsResponseParser   = null,
                                               CustomJObjectParserDelegate<Signature>?           CustomSignatureParser            = null,
                                               CustomJObjectParserDelegate<CustomData>?          CustomCustomDataParser           = null)
        {

            if (TryParse(Request,
                         JSON,
                         Destination,
                         NetworkPath,
                         out var getConnectionsResponse,
                         out var errorResponse,
                         ResponseTimestamp,
                         CustomGetConnectionsResponseParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
            {
                return getConnectionsResponse;
            }

            throw new ArgumentException("The given JSON representation of a GetConnections response is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(Request, JSON, Destination, NetworkPath, out GetConnectionsResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a GetConnections response.
        /// </summary>
        /// <param name="Request">The GetConnections request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="GetConnectionsResponse">The parsed GetConnections response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">The timestamp of the response message creation.</param>
        /// <param name="CustomGetConnectionsResponseParser">An optional delegate to parse custom GetConnections responses.</param>
        /// <param name="CustomSignatureParser">A delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">A delegate to parse custom data objects.</param>
        public static Boolean TryParse(GetConnectionsRequest                                 Request,
                                       JObject                                           JSON,
                                       SourceRouting                                     Destination,
                                       NetworkPath                                       NetworkPath,
                                       [NotNullWhen(true)]  out GetConnectionsResponse?      GetConnectionsResponse,
                                       [NotNullWhen(false)] out String?                  ErrorResponse,
                                       DateTimeOffset?                                   ResponseTimestamp                = null,
                                       CustomJObjectParserDelegate<GetConnectionsResponse>?  CustomGetConnectionsResponseParser   = null,
                                       CustomJObjectParserDelegate<Signature>?           CustomSignatureParser            = null,
                                       CustomJObjectParserDelegate<CustomData>?          CustomCustomDataParser           = null)
        {

            try
            {

                GetConnectionsResponse = null;

                #region Connections    [mandatory]

                if (JSON["connections"] is not JArray connectionsJSON)
                {
                    ErrorResponse = "The mandatory 'connections' must be an array!";
                    return false;
                }

                var connections = new List<ConnectionInfo>();
                ErrorResponse   = null;

                foreach (var item in connectionsJSON)
                {

                    if (item is not JObject connectionJSON ||
                        !ConnectionInfo.TryParse(connectionJSON, out var connection, out ErrorResponse))
                    {
                        ErrorResponse ??= "A connection must be a JSON object!";
                        return false;
                    }

                    connections.Add(connection);

                }

                #endregion

                #region Signatures     [optional, OCPP_CSE]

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

                #region CustomData     [optional]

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


                GetConnectionsResponse = new GetConnectionsResponse(

                                         Request,
                                         connections,

                                         null,
                                         ResponseTimestamp,

                                         Destination,
                                         NetworkPath,

                                         null,
                                         null,
                                         Signatures,

                                         CustomData

                                     );

                if (CustomGetConnectionsResponseParser is not null)
                    GetConnectionsResponse = CustomGetConnectionsResponseParser(JSON,
                                                                        GetConnectionsResponse);

                return true;

            }
            catch (Exception e)
            {
                GetConnectionsResponse  = null;
                ErrorResponse          = "The given JSON representation of a GetConnections response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomGetConnectionsResponseSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomGetConnectionsResponseSerializer">A delegate to serialize custom GetConnections responses.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<GetConnectionsResponse>?  CustomGetConnectionsResponseSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?           CustomSignatureSerializer            = null,
                              CustomJObjectSerializerDelegate<CustomData>?          CustomCustomDataSerializer           = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("connections",  new JArray(Connections.Select(connection => connection.ToJSON()))),

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData. ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomGetConnectionsResponseSerializer is not null
                       ? CustomGetConnectionsResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ..., out GetConnectionsResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a GetConnections response - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="GetConnectionsResponse">The GetConnections response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomGetConnectionsResponseParser">A delegate to read custom GetConnections responses.</param>
        public static Boolean TryParseCBOR(GetConnectionsRequest                              Request,
                                           CBORValue                                      CBOR,
                                           SourceRouting                                  Destination,
                                           NetworkPath                                    NetworkPath,
                                           [NotNullWhen(true)]  out GetConnectionsResponse?   GetConnectionsResponse,
                                           [NotNullWhen(false)] out String?               ErrorResponse,
                                           DateTimeOffset?                                ResponseTimestamp                = null,
                                           CustomCBORParserDelegate<GetConnectionsResponse>?  CustomGetConnectionsResponseParser   = null)
        {

            try
            {

                GetConnectionsResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a GetConnections response is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryList<ConnectionInfo>("connections",
                                                             "connections",
                                                             ConnectionInfo.TryParseCBOR,
                                                             out var connections,
                                                             out ErrorResponse))
                {
                    return false;
                }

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


                GetConnectionsResponse = new GetConnectionsResponse(

                                         Request,
                                         connections,

                                         null,
                                         ResponseTimestamp,

                                         Destination,
                                         NetworkPath,

                                         null,
                                         null,
                                         Signatures,

                                         CustomData

                                     );

                if (CustomGetConnectionsResponseParser is not null)
                    GetConnectionsResponse = CustomGetConnectionsResponseParser(CBOR,
                                                                       GetConnectionsResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                GetConnectionsResponse = null;
                ErrorResponse = "The given CBOR representation of a GetConnections response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomGetConnectionsResponseSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this GetConnections response: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomGetConnectionsResponseSerializer">A delegate to serialize custom GetConnections responses.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<GetConnectionsResponse>? CustomGetConnectionsResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("connections",               CBORValue.FromArray(Connections.Select(connection => connection.ToCBOR()))),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomGetConnectionsResponseSerializer is not null
                       ? CustomGetConnectionsResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Static methods

        /// <summary>
        /// The given connections.
        /// </summary>
        /// <param name="Request">The GetConnections request.</param>
        /// <param name="Connections">The connections, the primary's first.</param>
        public static GetConnectionsResponse From(GetConnectionsRequest        Request,
                                                  IEnumerable<ConnectionInfo>  Connections)

            => new (Request,
                    Connections,
                    SerializationFormat:  Request.SerializationFormat);


        /// <summary>
        /// The GetConnections failed because of a request error.
        /// </summary>
        /// <param name="Request">The GetConnections request leading to this response.</param>
        public static GetConnectionsResponse RequestError(GetConnectionsRequest        Request,
                                                      EventTracking_Id         EventTrackingId,
                                                      ResultCode               ErrorCode,
                                                      String?                  ErrorDescription    = null,
                                                      JObject?                 ErrorDetails        = null,
                                                      DateTimeOffset?          ResponseTimestamp   = null,

                                                      SourceRouting?           Destination         = null,
                                                      NetworkPath?             NetworkPath         = null,

                                                      IEnumerable<KeyPair>?    SignKeys            = null,
                                                      IEnumerable<SignInfo>?   SignInfos           = null,
                                                      IEnumerable<Signature>?  Signatures          = null,

                                                      CustomData?              CustomData          = null)

            => new (

                   Request,
                   [],
                   Result.FromErrorResponse(
                       ErrorCode,
                       ErrorDescription,
                       ErrorDetails
                   ),
                   ResponseTimestamp,

                   Destination,
                   NetworkPath,

                   SignKeys,
                   SignInfos,
                   Signatures,

                   CustomData

               );


        /// <summary>
        /// The GetConnections failed.
        /// </summary>
        /// <param name="Request">The GetConnections request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static GetConnectionsResponse FormationViolation(GetConnectionsRequest  Request,
                                                            String             ErrorDescription)

            => new (Request,
                    [],
                    Result:               Result.FormationViolation(
                                              $"Invalid data format: {ErrorDescription}"
                                          ),
                    SerializationFormat:  Request.SerializationFormat);


        /// <summary>
        /// The GetConnections failed.
        /// </summary>
        /// <param name="Request">The GetConnections request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static GetConnectionsResponse SignatureError(GetConnectionsRequest  Request,
                                                        String             ErrorDescription)

            => new (Request,
                    [],
                    Result:               Result.SignatureError(
                                              $"Invalid signature(s): {ErrorDescription}"
                                          ),
                    SerializationFormat:  Request.SerializationFormat);


        /// <summary>
        /// The GetConnections failed.
        /// </summary>
        /// <param name="Request">The GetConnections request.</param>
        /// <param name="Description">An optional error description.</param>
        public static GetConnectionsResponse Failed(GetConnectionsRequest  Request,
                                                String?            Description   = null)

            => new (Request,
                    [],
                    Result:               Result.Server(Description),
                    SerializationFormat:  Request.SerializationFormat);


        /// <summary>
        /// The GetConnections failed because of an exception.
        /// </summary>
        /// <param name="Request">The GetConnections request.</param>
        /// <param name="Exception">The exception.</param>
        public static GetConnectionsResponse ExceptionOccurred(GetConnectionsRequest  Request,
                                                           Exception          Exception)

            => new (Request,
                    [],
                    Result:               Result.FromException(Exception),
                    SerializationFormat:  Request.SerializationFormat);

        #endregion


        #region Operator overloading

        #region Operator == (GetConnectionsResponse1, GetConnectionsResponse2)

        /// <summary>
        /// Compares two GetConnections responses for equality.
        /// </summary>
        /// <param name="GetConnectionsResponse1">A GetConnections response.</param>
        /// <param name="GetConnectionsResponse2">Another GetConnections response.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (GetConnectionsResponse? GetConnectionsResponse1,
                                           GetConnectionsResponse? GetConnectionsResponse2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(GetConnectionsResponse1, GetConnectionsResponse2))
                return true;

            // If one is null, but not both, return false.
            if (GetConnectionsResponse1 is null || GetConnectionsResponse2 is null)
                return false;

            return GetConnectionsResponse1.Equals(GetConnectionsResponse2);

        }

        #endregion

        #region Operator != (GetConnectionsResponse1, GetConnectionsResponse2)

        /// <summary>
        /// Compares two GetConnections responses for inequality.
        /// </summary>
        /// <param name="GetConnectionsResponse1">A GetConnections response.</param>
        /// <param name="GetConnectionsResponse2">Another GetConnections response.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (GetConnectionsResponse? GetConnectionsResponse1,
                                           GetConnectionsResponse? GetConnectionsResponse2)

            => !(GetConnectionsResponse1 == GetConnectionsResponse2);

        #endregion

        #endregion

        #region IEquatable<GetConnectionsResponse> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two GetConnections responses for equality.
        /// </summary>
        /// <param name="Object">A GetConnections response to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is GetConnectionsResponse getConnectionsResponse &&
                   Equals(getConnectionsResponse);

        #endregion

        #region Equals(GetConnectionsResponse)

        /// <summary>
        /// Compares two GetConnections responses for equality.
        /// </summary>
        /// <param name="GetConnectionsResponse">A GetConnections response to compare with.</param>
        public override Boolean Equals(GetConnectionsResponse? GetConnectionsResponse)

            => GetConnectionsResponse is not null &&

               Connections.SequenceEqual(GetConnectionsResponse.Connections) &&

               base.GenericEquals(GetConnectionsResponse);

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

            => $"{Connections.Count()} connection(s)";

        #endregion

    }

}
