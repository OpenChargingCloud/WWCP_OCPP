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
    /// The GetDNSSubscriptions response: the inventory, answered at once.
    /// </summary>
    public class GetDNSSubscriptionsResponse : AResponse<GetDNSSubscriptionsRequest,
                                                       GetDNSSubscriptionsResponse>,
                                             IResponse<Result>
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/cs/getDNSSubscriptionsResponse");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext Context
            => DefaultJSONLDContext;

        /// <summary>
        /// Accepted, or Rejected with a reason code.
        /// </summary>
        public GenericStatus                         Status { get; }

        /// <summary>
        /// With Rejected: the reason code, and the reason in words.
        /// </summary>
        public StatusInfo?                           StatusInfo { get; }

        /// <summary>
        /// The subscriptions, at most 64.
        /// </summary>
        public IEnumerable<DNSSubscription>          Subscriptions { get; }

        /// <summary>
        /// Every connection that dialled by name, with what it dialled through.
        /// </summary>
        public IEnumerable<DNSFollowingConnection>   Connections { get; }

        /// <summary>
        /// Of a Local Controller: the names it holds upstream for its stations.
        /// </summary>
        public IEnumerable<DNSProxiedSubscription>   Proxied { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new GetDNSSubscriptions response.
        /// </summary>
        /// <param name="Request">The GetDNSSubscriptions request leading to this response.</param>
        /// <param name="Status">Accepted, or Rejected with a reason code.</param>
        /// <param name="StatusInfo">With Rejected: the reason code, and the reason in words.</param>
        /// <param name="Subscriptions">The subscriptions, at most 64.</param>
        /// <param name="Connections">Every connection that dialled by name, with what it dialled through.</param>
        /// <param name="Proxied">Of a Local Controller: the names it holds upstream for its stations.</param>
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
        public GetDNSSubscriptionsResponse(GetDNSSubscriptionsRequest            Request,
                                          GenericStatus                         Status,
                                          StatusInfo?                           StatusInfo = null,
                                          IEnumerable<DNSSubscription>?         Subscriptions = null,
                                          IEnumerable<DNSFollowingConnection>?  Connections = null,
                                          IEnumerable<DNSProxiedSubscription>?  Proxied = null,

                                          Result?                               Result = null,
                                          DateTimeOffset?                       ResponseTimestamp = null,

                                          SourceRouting?                        Destination = null,
                                          NetworkPath?                          NetworkPath = null,

                                          IEnumerable<KeyPair>?                 SignKeys = null,
                                          IEnumerable<SignInfo>?                SignInfos = null,
                                          IEnumerable<Signature>?               Signatures = null,

                                          CustomData?                           CustomData = null,

                                          SerializationFormats?                 SerializationFormat = null,
                                          CancellationToken                     CancellationToken = default)

            : base(Request,
                   Result ?? Result.OK(),
                   ResponseTimestamp,

                   Destination,
                   NetworkPath,

                   SignKeys,
                   SignInfos,
                   Signatures,

                   CustomData,

                   SerializationFormat ?? SerializationFormats.JSON,
                   CancellationToken)

        {

            this.Status = Status;
            this.StatusInfo = StatusInfo;
            this.Subscriptions = Subscriptions?.ToArray() ?? [];
            this.Connections = Connections?.ToArray() ?? [];
            this.Proxied = Proxied?.ToArray() ?? [];

            unchecked
            {
                hashCode = this.Status.GetHashCode() * 31 ^
                           (this.StatusInfo?.GetHashCode() ?? 0) * 31 ^
                           this.Subscriptions.Aggregate(0, (hash, entry) => hash * 31 ^ entry.GetHashCode()) * 31 ^
                           this.Connections.Aggregate(0, (hash, entry) => hash * 31 ^ entry.GetHashCode()) * 31 ^
                           this.Proxied.Aggregate(0, (hash, entry) => hash * 31 ^ entry.GetHashCode()) * 31 ^
                           base.GetHashCode();
            }

        }

        #endregion


        #region Documentation

        // See the white paper "DNS Push in Operation", section 5.2.

        #endregion

        #region (static) Parse   (Request, JSON, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a GetDNSSubscriptions response.
        /// </summary>
        public static GetDNSSubscriptionsResponse Parse(GetDNSSubscriptionsRequest  Request,
                                 JObject  JSON,
                                 SourceRouting  Destination,
                                 NetworkPath  NetworkPath,
                                 DateTimeOffset?  ResponseTimestamp = null,
                                 CustomJObjectParserDelegate<GetDNSSubscriptionsResponse>?  CustomGetDNSSubscriptionsResponseParser = null,
                                 CustomJObjectParserDelegate<Signature>?  CustomSignatureParser = null,
                                 CustomJObjectParserDelegate<CustomData>?  CustomCustomDataParser = null)
        {

            if (TryParse(Request,
                         JSON,
                         Destination,
                         NetworkPath,
                         out var response,
                         out var errorResponse,
                         ResponseTimestamp,
                         CustomGetDNSSubscriptionsResponseParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
            {
                return response;
            }

            throw new ArgumentException("The given JSON representation of a GetDNSSubscriptions response is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(Request, JSON, Destination, NetworkPath, out GetDNSSubscriptionsResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a GetDNSSubscriptions response.
        /// </summary>
        /// <param name="Request">The GetDNSSubscriptions request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="GetDNSSubscriptionsResponse">The parsed GetDNSSubscriptions response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">The timestamp of the response message creation.</param>
        /// <param name="CustomGetDNSSubscriptionsResponseParser">An optional delegate to parse custom GetDNSSubscriptions responses.</param>
        /// <param name="CustomSignatureParser">A delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">A delegate to parse custom data objects.</param>
        public static Boolean TryParse(GetDNSSubscriptionsRequest  Request,
                                       JObject  JSON,
                                       SourceRouting  Destination,
                                       NetworkPath  NetworkPath,
                                       [NotNullWhen(true)]  out GetDNSSubscriptionsResponse?  GetDNSSubscriptionsResponse,
                                       [NotNullWhen(false)] out String?  ErrorResponse,
                                       DateTimeOffset?  ResponseTimestamp = null,
                                       CustomJObjectParserDelegate<GetDNSSubscriptionsResponse>?  CustomGetDNSSubscriptionsResponseParser = null,
                                       CustomJObjectParserDelegate<Signature>?  CustomSignatureParser = null,
                                       CustomJObjectParserDelegate<CustomData>?  CustomCustomDataParser = null)
        {

            try
            {

                GetDNSSubscriptionsResponse = null;

                if (!JSON.ParseMandatory("status",
                                         "generic status",
                                         GenericStatus.TryParse,
                                         out GenericStatus _status,
                                         out ErrorResponse))
                {
                    return false;
                }

                if (JSON.ParseOptionalJSON("statusInfo",
                                           "detailed status info",
                                           OCPPv2_1.StatusInfo.TryParse,
                                           out StatusInfo? _statusInfo,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                if (!DNSPushTests.TryObjects<DNSSubscription>(JSON, "subscriptions", DNSSubscription.TryParse, out var _subscriptions, out ErrorResponse))
                    return false;

                if (_subscriptions.Count > 64)
                {
                    ErrorResponse = "'subscriptions' must have at most 64 entries!";
                    return false;
                }

                if (!DNSPushTests.TryObjects<DNSFollowingConnection>(JSON, "connections", DNSFollowingConnection.TryParse, out var _connections, out ErrorResponse))
                    return false;

                if (!DNSPushTests.TryObjects<DNSProxiedSubscription>(JSON, "proxied", DNSProxiedSubscription.TryParse, out var _proxied, out ErrorResponse))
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

                if (JSON.ParseOptionalJSON("customData",
                                           "custom data",
                                           WWCP.CustomData.TryParse,
                                           out CustomData? customData,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                GetDNSSubscriptionsResponse = new GetDNSSubscriptionsResponse(

                           Request,
                           _status,
                           _statusInfo,
                           _subscriptions,
                           _connections,
                           _proxied,

                           null,
                           ResponseTimestamp,

                           Destination,
                           NetworkPath,

                           null,
                           null,
                           signatures,

                           customData

                       );

                if (CustomGetDNSSubscriptionsResponseParser is not null)
                    GetDNSSubscriptionsResponse = CustomGetDNSSubscriptionsResponseParser(JSON, GetDNSSubscriptionsResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                GetDNSSubscriptionsResponse  = null;
                ErrorResponse = "The given JSON representation of a GetDNSSubscriptions response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        public JObject ToJSON(CustomJObjectSerializerDelegate<GetDNSSubscriptionsResponse>?  CustomGetDNSSubscriptionsResponseSerializer = null,
                              CustomJObjectSerializerDelegate<StatusInfo>?  CustomStatusInfoSerializer = null,
                              CustomJObjectSerializerDelegate<Signature>?  CustomSignatureSerializer = null,
                              CustomJObjectSerializerDelegate<CustomData>?  CustomCustomDataSerializer = null)
        {

            var json = JSONObject.Create(

                           new JProperty("status", Status.ToString()),
                           StatusInfo is not null ? new JProperty("statusInfo", StatusInfo.ToJSON(CustomStatusInfoSerializer, CustomCustomDataSerializer)) : null,
                           Subscriptions.Any() ? new JProperty("subscriptions", new JArray(Subscriptions.Select(entry => entry.ToJSON()))) : null,
                           Connections.Any() ? new JProperty("connections", new JArray(Connections.Select(entry => entry.ToJSON()))) : null,
                           Proxied.Any() ? new JProperty("proxied", new JArray(Proxied.Select(entry => entry.ToJSON()))) : null,

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomGetDNSSubscriptionsResponseSerializer is not null
                       ? CustomGetDNSSubscriptionsResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ..., out GetDNSSubscriptionsResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a GetDNSSubscriptions response - the keys
        /// of its JSON object, and its values as what they are.
        /// </summary>
        public static Boolean TryParseCBOR(GetDNSSubscriptionsRequest  Request,
                                           CBORValue  CBOR,
                                           SourceRouting  Destination,
                                           NetworkPath  NetworkPath,
                                           [NotNullWhen(true)]  out GetDNSSubscriptionsResponse?  GetDNSSubscriptionsResponse,
                                           [NotNullWhen(false)] out String?  ErrorResponse,
                                           DateTimeOffset?  ResponseTimestamp = null,
                                           CustomCBORParserDelegate<GetDNSSubscriptionsResponse>?  CustomGetDNSSubscriptionsResponseParser = null)
        {

            try
            {

                GetDNSSubscriptionsResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a GetDNSSubscriptions response is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("status",
                                             "generic status",
                                             out var _statusText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!GenericStatusExtensions.TryParse(_statusText, out var _status))
                {
                    ErrorResponse = $"Invalid generic status '{_statusText}'!";
                    return false;
                }

                CBOR.ParseOptional("statusInfo",
                                   "detailed status info",
                                   OCPPv2_1.StatusInfo.TryParseCBOR,
                                   out StatusInfo? _statusInfo,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalList<DNSSubscription>("subscriptions",
                                     "subscriptions",
                                     DNSSubscription.TryParseCBOR,
                                     out var _subscriptions,
                                     out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                if (_subscriptions.Count > 64)
                {
                    ErrorResponse = "'subscriptions' must have at most 64 entries!";
                    return false;
                }

                CBOR.ParseOptionalList<DNSFollowingConnection>("connections",
                                     "connections",
                                     DNSFollowingConnection.TryParseCBOR,
                                     out var _connections,
                                     out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalList<DNSProxiedSubscription>("proxied",
                                     "proxied",
                                     DNSProxiedSubscription.TryParseCBOR,
                                     out var _proxied,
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


                GetDNSSubscriptionsResponse = new GetDNSSubscriptionsResponse(

                           Request,
                           _status,
                           _statusInfo,
                           _subscriptions,
                           _connections,
                           _proxied,

                           null,
                           ResponseTimestamp,

                           Destination,
                           NetworkPath,

                           null,
                           null,
                           signatures,

                           customData

                       );

                if (CustomGetDNSSubscriptionsResponseParser is not null)
                    GetDNSSubscriptionsResponse = CustomGetDNSSubscriptionsResponseParser(CBOR, GetDNSSubscriptionsResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                GetDNSSubscriptionsResponse  = null;
                ErrorResponse = "The given CBOR representation of a GetDNSSubscriptions response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomGetDNSSubscriptionsResponseSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this GetDNSSubscriptions response: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<GetDNSSubscriptionsResponse>? CustomGetDNSSubscriptionsResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("status", CBORValue.FromText(Status.ToString())),
                           ("statusInfo", StatusInfo?.ToCBOR()),
                           ("subscriptions", OCPPCBORExtensions.Array(Subscriptions, entry => entry.ToCBOR())),
                           ("connections", OCPPCBORExtensions.Array(Connections, entry => entry.ToCBOR())),
                           ("proxied", OCPPCBORExtensions.Array(Proxied, entry => entry.ToCBOR())),
                           ("signatures", OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData", CustomData?.ToCBOR())
                       );

            return CustomGetDNSSubscriptionsResponseSerializer is not null
                       ? CustomGetDNSSubscriptionsResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Static methods

        /// <summary>
        /// Refused, for the given reason (a reason code of the white paper).
        /// </summary>
        /// <param name="Request">The GetDNSSubscriptions request.</param>
        /// <param name="ReasonCode">The reason code.</param>
        /// <param name="Description">The reason, in words.</param>
        public static GetDNSSubscriptionsResponse Rejected(GetDNSSubscriptionsRequest  Request,
                                    String  ReasonCode,
                                    String?  Description = null)

            => new (Request,
                    GenericStatus.Rejected,
                    new StatusInfo(ReasonCode, Description is not null && Description.Length > 1024 ? Description[..1024] : Description),
                    SerializationFormat: Request.SerializationFormat);


        /// <summary>
        /// The GetDNSSubscriptions failed because of a request error.
        /// </summary>
        /// <param name="Request">The GetDNSSubscriptions request leading to this response.</param>
        public static GetDNSSubscriptionsResponse RequestError(GetDNSSubscriptionsRequest  Request,
                                        EventTracking_Id  EventTrackingId,
                                        ResultCode  ErrorCode,
                                        String?  ErrorDescription = null,
                                        JObject?  ErrorDetails = null,
                                        DateTimeOffset?  ResponseTimestamp = null,

                                        SourceRouting?  Destination = null,
                                        NetworkPath?  NetworkPath = null,

                                        IEnumerable<KeyPair>?  SignKeys = null,
                                        IEnumerable<SignInfo>?  SignInfos = null,
                                        IEnumerable<Signature>?  Signatures = null,

                                        CustomData?  CustomData = null)

            => new (

                   Request,
                   GenericStatus.Rejected,
                   Result:             Result.FromErrorResponse(
                                           ErrorCode,
                                           ErrorDescription,
                                           ErrorDetails
                                       ),
                   ResponseTimestamp:  ResponseTimestamp,

                   Destination:        Destination,
                   NetworkPath:        NetworkPath,

                   SignKeys:           SignKeys,
                   SignInfos:          SignInfos,
                   Signatures:         Signatures,

                   CustomData:         CustomData

               );


        /// <summary>
        /// The GetDNSSubscriptions failed.
        /// </summary>
        /// <param name="Request">The GetDNSSubscriptions request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static GetDNSSubscriptionsResponse FormationViolation(GetDNSSubscriptionsRequest  Request,
                                              String  ErrorDescription)

            => new (Request,
                    GenericStatus.Rejected,
                    Result:               Result.FormationViolation(
                                              $"Invalid data format: {ErrorDescription}"
                                          ),
                    SerializationFormat:  Request.SerializationFormat);


        /// <summary>
        /// The GetDNSSubscriptions failed.
        /// </summary>
        /// <param name="Request">The GetDNSSubscriptions request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static GetDNSSubscriptionsResponse SignatureError(GetDNSSubscriptionsRequest  Request,
                                          String  ErrorDescription)

            => new (Request,
                    GenericStatus.Rejected,
                    Result:               Result.SignatureError(
                                              $"Invalid signature(s): {ErrorDescription}"
                                          ),
                    SerializationFormat:  Request.SerializationFormat);


        /// <summary>
        /// The GetDNSSubscriptions failed.
        /// </summary>
        /// <param name="Request">The GetDNSSubscriptions request.</param>
        /// <param name="Description">An optional error description.</param>
        public static GetDNSSubscriptionsResponse Failed(GetDNSSubscriptionsRequest  Request,
                                  String?  Description = null)

            => new (Request,
                    GenericStatus.Rejected,
                    Result:               Result.Server(Description),
                    SerializationFormat:  Request.SerializationFormat);


        /// <summary>
        /// The GetDNSSubscriptions failed because of an exception.
        /// </summary>
        /// <param name="Request">The GetDNSSubscriptions request.</param>
        /// <param name="Exception">The exception.</param>
        public static GetDNSSubscriptionsResponse ExceptionOccurred(GetDNSSubscriptionsRequest  Request,
                                             Exception  Exception)

            => new (Request,
                    GenericStatus.Rejected,
                    Result:               Result.FromException(Exception),
                    SerializationFormat:  Request.SerializationFormat);

        #endregion


        #region Operator overloading

        /// <summary>
        /// Compares two GetDNSSubscriptions responses for equality.
        /// </summary>
        public static Boolean operator == (GetDNSSubscriptionsResponse? GetDNSSubscriptionsResponse1,
                                           GetDNSSubscriptionsResponse? GetDNSSubscriptionsResponse2)

            => ReferenceEquals(GetDNSSubscriptionsResponse1, GetDNSSubscriptionsResponse2) ||
               (GetDNSSubscriptionsResponse1 is not null && GetDNSSubscriptionsResponse1.Equals(GetDNSSubscriptionsResponse2));

        /// <summary>
        /// Compares two GetDNSSubscriptions responses for inequality.
        /// </summary>
        public static Boolean operator != (GetDNSSubscriptionsResponse? GetDNSSubscriptionsResponse1,
                                           GetDNSSubscriptionsResponse? GetDNSSubscriptionsResponse2)

            => !(GetDNSSubscriptionsResponse1 == GetDNSSubscriptionsResponse2);

        #endregion

        #region IEquatable<GetDNSSubscriptionsResponse> Members

        /// <summary>
        /// Compares two GetDNSSubscriptions responses for equality.
        /// </summary>
        /// <param name="Object">A GetDNSSubscriptions response to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is GetDNSSubscriptionsResponse other &&
                   Equals(other);

        /// <summary>
        /// Compares two GetDNSSubscriptions responses for equality.
        /// </summary>
        /// <param name="GetDNSSubscriptionsResponse">A GetDNSSubscriptions response to compare with.</param>
        public override Boolean Equals(GetDNSSubscriptionsResponse? GetDNSSubscriptionsResponse)

            => GetDNSSubscriptionsResponse is not null &&

               Equals(Status, GetDNSSubscriptionsResponse.Status) &&
               Equals(StatusInfo, GetDNSSubscriptionsResponse.StatusInfo) &&
               Subscriptions.SequenceEqual(GetDNSSubscriptionsResponse.Subscriptions) &&
               Connections.SequenceEqual(GetDNSSubscriptionsResponse.Connections) &&
               Proxied.SequenceEqual(GetDNSSubscriptionsResponse.Proxied) &&

               base.GenericEquals(GetDNSSubscriptionsResponse);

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

            => $"{Status}: {Subscriptions.Count()} subscription(s), {Connections.Count()} connection(s), {Proxied.Count()} proxied";

        #endregion

    }

}
