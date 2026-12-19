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

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// The GetDNSSubscriptions request: what a node holds at its name servers, which of
    /// its connections follow DNS changes, and, of a Local Controller, what it holds
    /// upstream for its stations - the white paper "DNS Push in Operation", section 5.2.
    /// </summary>
    public class GetDNSSubscriptionsRequest : ARequest<GetDNSSubscriptionsRequest>,
                                            IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/getDNSSubscriptionsRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext Context
            => DefaultJSONLDContext;

        /// <summary>
        /// Only the subscriptions at this name server.
        /// An instance of DNSServerController.
        /// </summary>
        public String?                 ServerId { get; }

        /// <summary>
        /// Only the subscriptions of this name.
        /// </summary>
        public String?                 Name { get; }

        /// <summary>
        /// Whether the records currently held are included. Default: false.
        /// </summary>
        public Boolean?                IncludeRecords { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new GetDNSSubscriptions request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="ServerId">Only the subscriptions at this name server. An instance of DNSServerController.</param>
        /// <param name="Name">Only the subscriptions of this name.</param>
        /// <param name="IncludeRecords">Whether the records currently held are included. Default: false.</param>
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
        public GetDNSSubscriptionsRequest(SourceRouting           Destination,
                                         String?                 ServerId = null,
                                         String?                 Name = null,
                                         Boolean?                IncludeRecords = null,

                                         IEnumerable<KeyPair>?   SignKeys = null,
                                         IEnumerable<SignInfo>?  SignInfos = null,
                                         IEnumerable<Signature>? Signatures = null,

                                         CustomData?             CustomData = null,

                                         Request_Id?             RequestId = null,
                                         DateTimeOffset?         RequestTimestamp = null,
                                         TimeSpan?               RequestTimeout = null,
                                         EventTracking_Id?       EventTrackingId = null,
                                         NetworkPath?            NetworkPath = null,
                                         SerializationFormats?   SerializationFormat = null,
                                         CancellationToken       CancellationToken = default)

            : base(Destination,
                   nameof(GetDNSSubscriptionsRequest)[..^7],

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

            this.ServerId = ServerId?.Trim();
            this.Name = Name?.Trim();
            this.IncludeRecords = IncludeRecords;

            unchecked
            {
                hashCode = (this.ServerId?.GetHashCode() ?? 0) * 31 ^
                           (this.Name?.GetHashCode() ?? 0) * 31 ^
                           this.IncludeRecords.GetHashCode() * 31 ^
                           base.GetHashCode();
            }

        }

        #endregion


        #region Documentation

        // See the white paper "DNS Push in Operation", section 5.2.

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a GetDNSSubscriptions request.
        /// </summary>
        public static GetDNSSubscriptionsRequest Parse(JObject                                   JSON,
                                 Request_Id                                RequestId,
                                 SourceRouting                             Destination,
                                 NetworkPath                               NetworkPath,
                                 DateTimeOffset?                           RequestTimestamp   = null,
                                 TimeSpan?                                 RequestTimeout     = null,
                                 EventTracking_Id?                         EventTrackingId    = null,
                                 CustomJObjectParserDelegate<GetDNSSubscriptionsRequest>?  CustomGetDNSSubscriptionsRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var request,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomGetDNSSubscriptionsRequestParser))
            {
                return request;
            }

            throw new ArgumentException("The given JSON representation of a GetDNSSubscriptions request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out GetDNSSubscriptionsRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a GetDNSSubscriptions request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="GetDNSSubscriptionsRequest">The parsed GetDNSSubscriptions request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomGetDNSSubscriptionsRequestParser">An optional delegate to parse custom GetDNSSubscriptions requests.</param>
        /// <param name="CustomSignatureParser">An optional delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">An optional delegate to parse custom data.</param>
        public static Boolean TryParse(JObject                                   JSON,
                                       Request_Id                                RequestId,
                                       SourceRouting                             Destination,
                                       NetworkPath                               NetworkPath,
                                       [NotNullWhen(true)]  out GetDNSSubscriptionsRequest?  GetDNSSubscriptionsRequest,
                                       [NotNullWhen(false)] out String?          ErrorResponse,
                                       DateTimeOffset?                           RequestTimestamp         = null,
                                       TimeSpan?                                 RequestTimeout           = null,
                                       EventTracking_Id?                         EventTrackingId          = null,
                                       CustomJObjectParserDelegate<GetDNSSubscriptionsRequest>?  CustomGetDNSSubscriptionsRequestParser   = null,
                                       CustomJObjectParserDelegate<Signature>?   CustomSignatureParser    = null,
                                       CustomJObjectParserDelegate<CustomData>?  CustomCustomDataParser   = null)
        {

            try
            {

                GetDNSSubscriptionsRequest = null;

                if (!DNSPushTests.TryText(JSON, "serverId", out var _serverId, out ErrorResponse))
                    return false;

                if (_serverId is not null && _serverId.Length > 50)
                {
                    ErrorResponse = "'serverId' must be at most 50 characters long!";
                    return false;
                }

                if (!DNSPushTests.TryText(JSON, "name", out var _name, out ErrorResponse))
                    return false;

                if (_name is not null && _name.Length > 255)
                {
                    ErrorResponse = "'name' must be at most 255 characters long!";
                    return false;
                }

                if (!DNSPushTests.TryFlag(JSON, "includeRecords", out var _includeRecords, out ErrorResponse))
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


                GetDNSSubscriptionsRequest = new GetDNSSubscriptionsRequest(

                           Destination,
                           _serverId,
                           _name,
                           _includeRecords,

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

                if (CustomGetDNSSubscriptionsRequestParser is not null)
                    GetDNSSubscriptionsRequest = CustomGetDNSSubscriptionsRequestParser(JSON, GetDNSSubscriptionsRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                GetDNSSubscriptionsRequest  = null;
                ErrorResponse = "The given JSON representation of a GetDNSSubscriptions request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomGetDNSSubscriptionsRequestSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomGetDNSSubscriptionsRequestSerializer">A delegate to serialize custom GetDNSSubscriptions requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<GetDNSSubscriptionsRequest>?  CustomGetDNSSubscriptionsRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?   CustomSignatureSerializer    = null,
                              CustomJObjectSerializerDelegate<CustomData>?  CustomCustomDataSerializer   = null)
        {

            var json = JSONObject.Create(

                           ServerId is not null ? new JProperty("serverId", ServerId) : null,
                           Name is not null ? new JProperty("name", Name) : null,
                           IncludeRecords.HasValue ? new JProperty("includeRecords", IncludeRecords.Value) : null,

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomGetDNSSubscriptionsRequestSerializer is not null
                       ? CustomGetDNSSubscriptionsRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out GetDNSSubscriptionsRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a GetDNSSubscriptions request - the keys
        /// of its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="GetDNSSubscriptionsRequest">The GetDNSSubscriptions request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomGetDNSSubscriptionsRequestParser">A delegate to read custom GetDNSSubscriptions requests.</param>
        public static Boolean TryParseCBOR(CBORValue                              CBOR,
                                           Request_Id                             RequestId,
                                           SourceRouting                          Destination,
                                           NetworkPath                            NetworkPath,
                                           [NotNullWhen(true)]  out GetDNSSubscriptionsRequest?  GetDNSSubscriptionsRequest,
                                           [NotNullWhen(false)] out String?       ErrorResponse,
                                           DateTimeOffset?                        RequestTimestamp         = null,
                                           TimeSpan?                              RequestTimeout           = null,
                                           EventTracking_Id?                      EventTrackingId          = null,
                                           CustomCBORParserDelegate<GetDNSSubscriptionsRequest>?  CustomGetDNSSubscriptionsRequestParser   = null)
        {

            try
            {

                GetDNSSubscriptionsRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a GetDNSSubscriptions request is not a map!";
                    return false;
                }

                CBOR.ParseOptionalText("serverId", "name server", out var _serverId, out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                if (_serverId is not null && _serverId.Length > 50)
                {
                    ErrorResponse = "'serverId' must be at most 50 characters long!";
                    return false;
                }

                CBOR.ParseOptionalText("name", "name", out var _name, out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                if (_name is not null && _name.Length > 255)
                {
                    ErrorResponse = "'name' must be at most 255 characters long!";
                    return false;
                }

                CBOR.ParseOptionalBoolean("includeRecords", "include records", out var _includeRecords, out ErrorResponse);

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


                GetDNSSubscriptionsRequest = new GetDNSSubscriptionsRequest(

                           Destination,
                           _serverId,
                           _name,
                           _includeRecords,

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

                if (CustomGetDNSSubscriptionsRequestParser is not null)
                    GetDNSSubscriptionsRequest = CustomGetDNSSubscriptionsRequestParser(CBOR, GetDNSSubscriptionsRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                GetDNSSubscriptionsRequest  = null;
                ErrorResponse = "The given CBOR representation of a GetDNSSubscriptions request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomGetDNSSubscriptionsRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this GetDNSSubscriptions request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomGetDNSSubscriptionsRequestSerializer">A delegate to serialize custom GetDNSSubscriptions requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<GetDNSSubscriptionsRequest>? CustomGetDNSSubscriptionsRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("serverId", OCPPCBORExtensions.Text(ServerId)),
                           ("name", OCPPCBORExtensions.Text(Name)),
                           ("includeRecords", OCPPCBORExtensions.Flag(IncludeRecords)),
                           ("signatures", OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData", CustomData?.ToCBOR())
                       );

            return CustomGetDNSSubscriptionsRequestSerializer is not null
                       ? CustomGetDNSSubscriptionsRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        /// <summary>
        /// Compares two GetDNSSubscriptions requests for equality.
        /// </summary>
        public static Boolean operator == (GetDNSSubscriptionsRequest? GetDNSSubscriptionsRequest1,
                                           GetDNSSubscriptionsRequest? GetDNSSubscriptionsRequest2)

            => ReferenceEquals(GetDNSSubscriptionsRequest1, GetDNSSubscriptionsRequest2) ||
               (GetDNSSubscriptionsRequest1 is not null && GetDNSSubscriptionsRequest1.Equals(GetDNSSubscriptionsRequest2));

        /// <summary>
        /// Compares two GetDNSSubscriptions requests for inequality.
        /// </summary>
        public static Boolean operator != (GetDNSSubscriptionsRequest? GetDNSSubscriptionsRequest1,
                                           GetDNSSubscriptionsRequest? GetDNSSubscriptionsRequest2)

            => !(GetDNSSubscriptionsRequest1 == GetDNSSubscriptionsRequest2);

        #endregion

        #region IEquatable<GetDNSSubscriptionsRequest> Members

        /// <summary>
        /// Compares two GetDNSSubscriptions requests for equality.
        /// </summary>
        /// <param name="Object">A GetDNSSubscriptions request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is GetDNSSubscriptionsRequest other &&
                   Equals(other);

        /// <summary>
        /// Compares two GetDNSSubscriptions requests for equality.
        /// </summary>
        /// <param name="GetDNSSubscriptionsRequest">A GetDNSSubscriptions request to compare with.</param>
        public override Boolean Equals(GetDNSSubscriptionsRequest? GetDNSSubscriptionsRequest)

            => GetDNSSubscriptionsRequest is not null &&

               String.Equals(ServerId, GetDNSSubscriptionsRequest.ServerId, StringComparison.Ordinal) &&
               String.Equals(Name, GetDNSSubscriptionsRequest.Name, StringComparison.Ordinal) &&
               Equals(IncludeRecords, GetDNSSubscriptionsRequest.IncludeRecords) &&

               base.GenericEquals(GetDNSSubscriptionsRequest);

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

            => $"{(ServerId is not null ? $"at {ServerId}" : "all")}{(Name is not null ? $" of {Name}" : "")}{(IncludeRecords == true ? ", with records" : "")}";

        #endregion

    }

}
