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
using cloud.charging.open.protocols.OCPPv1_6.CS;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.CP
{

    /// <summary>
    /// An OpenSSHTunnel response: whether the charge point will connect to
    /// the URL of the request and serve SSH on that connection.
    /// </summary>
    /// <remarks>
    /// The charge point answers at once. Accepted says that it will connect before
    /// the request runs out, not that it has; Rejected says that it will not,
    /// with the reason in the status information.
    /// </remarks>
    public class OpenSSHTunnelResponse : AResponse<OpenSSHTunnelRequest,
                                                   OpenSSHTunnelResponse>,
                                         IResponse<Result>
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v1.6/cp/openSSHTunnelResponse");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext           Context
            => DefaultJSONLDContext;

        /// <summary>
        /// Accepted when the charge point will connect to the URL of the request, Rejected when it will not.
        /// </summary>
        public GenericStatus           Status        { get; }

        /// <summary>
        /// Optional detailed status information, such as why the tunnel will not be opened.
        /// </summary>
        [Optional]
        public NetworkTimeStatusInfo?  StatusInfo    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new OpenSSHTunnel response.
        /// </summary>
        /// <param name="Request">The OpenSSHTunnel request leading to this response.</param>
        /// <param name="Status">Accepted when the charge point will connect to the URL of the request, Rejected when it will not.</param>
        /// <param name="StatusInfo">Optional detailed status information, such as why the tunnel will not be opened.</param>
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
        public OpenSSHTunnelResponse(OpenSSHTunnelRequest     Request,
                                     GenericStatus            Status,
                                     NetworkTimeStatusInfo?   StatusInfo            = null,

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

            this.Status      = Status;
            this.StatusInfo  = StatusInfo;

            unchecked
            {

                hashCode = this.Status.GetHashCode() * 3 ^
                           base.       GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // tba.

        #endregion

        #region (static) Parse   (Request, JSON, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of an OpenSSHTunnel response.
        /// </summary>
        /// <param name="Request">The OpenSSHTunnel request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="ResponseTimestamp">The timestamp of the response message creation.</param>
        /// <param name="CustomOpenSSHTunnelResponseParser">An optional delegate to parse custom OpenSSHTunnel responses.</param>
        /// <param name="CustomSignatureParser">A delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">A delegate to parse custom data objects.</param>
        public static OpenSSHTunnelResponse Parse(OpenSSHTunnelRequest                                   Request,
                                                  JObject                                                JSON,
                                                  SourceRouting                                          Destination,
                                                  NetworkPath                                            NetworkPath,
                                                  DateTimeOffset?                                        ResponseTimestamp                     = null,
                                                  CustomJObjectParserDelegate<OpenSSHTunnelResponse>?    CustomOpenSSHTunnelResponseParser     = null,
                                                  CustomJObjectParserDelegate<Signature>?                CustomSignatureParser                 = null,
                                                  CustomJObjectParserDelegate<CustomData>?               CustomCustomDataParser                = null)
        {

            if (TryParse(Request,
                         JSON,
                         Destination,
                         NetworkPath,
                         out var openSSHTunnelResponse,
                         out var errorResponse,
                         ResponseTimestamp,
                         CustomOpenSSHTunnelResponseParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
            {
                return openSSHTunnelResponse;
            }

            throw new ArgumentException("The given JSON representation of an OpenSSHTunnel response is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(Request, JSON, Destination, NetworkPath, out OpenSSHTunnelResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of an OpenSSHTunnel response.
        /// </summary>
        /// <param name="Request">The OpenSSHTunnel request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="OpenSSHTunnelResponse">The parsed OpenSSHTunnel response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">The timestamp of the response message creation.</param>
        /// <param name="CustomOpenSSHTunnelResponseParser">An optional delegate to parse custom OpenSSHTunnel responses.</param>
        /// <param name="CustomSignatureParser">A delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">A delegate to parse custom data objects.</param>
        public static Boolean TryParse(OpenSSHTunnelRequest                                   Request,
                                       JObject                                                JSON,
                                       SourceRouting                                          Destination,
                                       NetworkPath                                            NetworkPath,
                                       [NotNullWhen(true)]  out OpenSSHTunnelResponse?        OpenSSHTunnelResponse,
                                       [NotNullWhen(false)] out String?                       ErrorResponse,
                                       DateTimeOffset?                                        ResponseTimestamp                     = null,
                                       CustomJObjectParserDelegate<OpenSSHTunnelResponse>?    CustomOpenSSHTunnelResponseParser     = null,
                                       CustomJObjectParserDelegate<Signature>?                CustomSignatureParser                 = null,
                                       CustomJObjectParserDelegate<CustomData>?               CustomCustomDataParser                = null)
        {

            try
            {

                OpenSSHTunnelResponse = null;

                #region Status         [mandatory]

                if (!JSON.ParseMandatory("status",
                                         "generic status",
                                         GenericStatus.TryParse,
                                         out GenericStatus status,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region StatusInfo     [optional]

                if (JSON.ParseOptionalJSON("statusInfo",
                                           "detailed status info",
                                           NetworkTimeStatusInfo.TryParse,
                                           out NetworkTimeStatusInfo? statusInfo,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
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


                OpenSSHTunnelResponse = new OpenSSHTunnelResponse(

                                            Request,
                                            status,
                                            statusInfo,

                                            null,
                                            ResponseTimestamp,

                                            Destination,
                                            NetworkPath,

                                            null,
                                            null,
                                            Signatures,

                                            CustomData

                                        );

                if (CustomOpenSSHTunnelResponseParser is not null)
                    OpenSSHTunnelResponse = CustomOpenSSHTunnelResponseParser(JSON,
                                                                              OpenSSHTunnelResponse);

                return true;

            }
            catch (Exception e)
            {
                OpenSSHTunnelResponse    = null;
                ErrorResponse            = "The given JSON representation of an OpenSSHTunnel response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomOpenSSHTunnelResponseSerializer = null, CustomStatusInfoSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomOpenSSHTunnelResponseSerializer">A delegate to serialize custom OpenSSHTunnel responses.</param>
        /// <param name="CustomStatusInfoSerializer">A delegate to serialize a custom status infos.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<OpenSSHTunnelResponse>?    CustomOpenSSHTunnelResponseSerializer     = null,
                              CustomJObjectSerializerDelegate<NetworkTimeStatusInfo>?    CustomStatusInfoSerializer                = null,
                              CustomJObjectSerializerDelegate<Signature>?                CustomSignatureSerializer                 = null,
                              CustomJObjectSerializerDelegate<CustomData>?               CustomCustomDataSerializer                = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("status",        Status.ToString()),

                           StatusInfo is not null
                               ? new JProperty("statusInfo",    StatusInfo.ToJSON(CustomStatusInfoSerializer,
                                                                                  CustomCustomDataSerializer))
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",    new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                           CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",    CustomData. ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomOpenSSHTunnelResponseSerializer is not null
                       ? CustomOpenSSHTunnelResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ..., out OpenSSHTunnelResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of an OpenSSHTunnel response - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="OpenSSHTunnelResponse">The OpenSSHTunnel response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomOpenSSHTunnelResponseParser">A delegate to read custom OpenSSHTunnel responses.</param>
        public static Boolean TryParseCBOR(OpenSSHTunnelRequest                                Request,
                                           CBORValue                                           CBOR,
                                           SourceRouting                                       Destination,
                                           NetworkPath                                         NetworkPath,
                                           [NotNullWhen(true)]  out OpenSSHTunnelResponse?     OpenSSHTunnelResponse,
                                           [NotNullWhen(false)] out String?                    ErrorResponse,
                                           DateTimeOffset?                                     ResponseTimestamp                     = null,
                                           CustomCBORParserDelegate<OpenSSHTunnelResponse>?    CustomOpenSSHTunnelResponseParser     = null)
        {

            try
            {

                OpenSSHTunnelResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of an OpenSSHTunnel response is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("status",
                                             "generic status",
                                             out var statusText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!Enum.TryParse(statusText, out GenericStatus status))
                {
                    ErrorResponse = $"Invalid generic status '{statusText}'!";
                    return false;
                }

                CBOR.ParseOptional("statusInfo",
                                   "detailed status info",
                                   NetworkTimeStatusInfo.TryParseCBOR,
                                   out NetworkTimeStatusInfo? statusInfo,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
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


                OpenSSHTunnelResponse = new OpenSSHTunnelResponse(

                                            Request,
                                            status,
                                            statusInfo,

                                            null,
                                            ResponseTimestamp,

                                            Destination,
                                            NetworkPath,

                                            null,
                                            null,
                                            Signatures,

                                            CustomData

                                        );

                if (CustomOpenSSHTunnelResponseParser is not null)
                    OpenSSHTunnelResponse = CustomOpenSSHTunnelResponseParser(CBOR,
                                                                             OpenSSHTunnelResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                OpenSSHTunnelResponse = null;
                ErrorResponse = "The given CBOR representation of an OpenSSHTunnel response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomOpenSSHTunnelResponseSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this OpenSSHTunnel response: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomOpenSSHTunnelResponseSerializer">A delegate to serialize custom OpenSSHTunnel responses.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<OpenSSHTunnelResponse>? CustomOpenSSHTunnelResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("status",                    CBORValue.FromText(Status.AsText())),
                           ("statusInfo",                StatusInfo?.ToCBOR()),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomOpenSSHTunnelResponseSerializer is not null
                       ? CustomOpenSSHTunnelResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Static methods

        /// <summary>
        /// The OpenSSHTunnel failed because of a request error.
        /// </summary>
        /// <param name="Request">The OpenSSHTunnel request leading to this response.</param>
        public static OpenSSHTunnelResponse RequestError(OpenSSHTunnelRequest     Request,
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
                   GenericStatus.Rejected,
                   null,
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
        /// The OpenSSHTunnel failed.
        /// </summary>
        /// <param name="Request">The OpenSSHTunnel request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static OpenSSHTunnelResponse FormationViolation(OpenSSHTunnelRequest    Request,
                                                               String                  ErrorDescription)

            => new (Request,
                    GenericStatus.Rejected,
                    Result:               Result.FormationViolation(
                                              $"Invalid data format: {ErrorDescription}"
                                          ),
                    SerializationFormat:  Request.SerializationFormat);


        /// <summary>
        /// The OpenSSHTunnel failed.
        /// </summary>
        /// <param name="Request">The OpenSSHTunnel request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static OpenSSHTunnelResponse SignatureError(OpenSSHTunnelRequest    Request,
                                                           String                  ErrorDescription)

            => new (Request,
                    GenericStatus.Rejected,
                    Result:               Result.SignatureError(
                                              $"Invalid signature(s): {ErrorDescription}"
                                          ),
                    SerializationFormat:  Request.SerializationFormat);


        /// <summary>
        /// The OpenSSHTunnel failed.
        /// </summary>
        /// <param name="Request">The OpenSSHTunnel request.</param>
        /// <param name="Description">An optional error description.</param>
        public static OpenSSHTunnelResponse Failed(OpenSSHTunnelRequest    Request,
                                                   String?                 Description   = null)

            => new (Request,
                    GenericStatus.Rejected,
                    Result:               Result.Server(Description),
                    SerializationFormat:  Request.SerializationFormat);


        /// <summary>
        /// The OpenSSHTunnel failed because of an exception.
        /// </summary>
        /// <param name="Request">The OpenSSHTunnel request.</param>
        /// <param name="Exception">The exception.</param>
        public static OpenSSHTunnelResponse ExceptionOccurred(OpenSSHTunnelRequest    Request,
                                                              Exception               Exception)

            => new (Request,
                    GenericStatus.Rejected,
                    Result:               Result.FromException(Exception),
                    SerializationFormat:  Request.SerializationFormat);

        #endregion


        #region Operator overloading

        #region Operator == (OpenSSHTunnelResponse1, OpenSSHTunnelResponse2)

        /// <summary>
        /// Compares two OpenSSHTunnel responses for equality.
        /// </summary>
        /// <param name="OpenSSHTunnelResponse1">An OpenSSHTunnel response.</param>
        /// <param name="OpenSSHTunnelResponse2">Another OpenSSHTunnel response.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (OpenSSHTunnelResponse? OpenSSHTunnelResponse1,
                                           OpenSSHTunnelResponse? OpenSSHTunnelResponse2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(OpenSSHTunnelResponse1, OpenSSHTunnelResponse2))
                return true;

            // If one is null, but not both, return false.
            if (OpenSSHTunnelResponse1 is null || OpenSSHTunnelResponse2 is null)
                return false;

            return OpenSSHTunnelResponse1.Equals(OpenSSHTunnelResponse2);

        }

        #endregion

        #region Operator != (OpenSSHTunnelResponse1, OpenSSHTunnelResponse2)

        /// <summary>
        /// Compares two OpenSSHTunnel responses for inequality.
        /// </summary>
        /// <param name="OpenSSHTunnelResponse1">An OpenSSHTunnel response.</param>
        /// <param name="OpenSSHTunnelResponse2">Another OpenSSHTunnel response.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (OpenSSHTunnelResponse? OpenSSHTunnelResponse1,
                                           OpenSSHTunnelResponse? OpenSSHTunnelResponse2)

            => !(OpenSSHTunnelResponse1 == OpenSSHTunnelResponse2);

        #endregion

        #endregion

        #region IEquatable<OpenSSHTunnelResponse> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two OpenSSHTunnel responses for equality.
        /// </summary>
        /// <param name="Object">An OpenSSHTunnel response to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is OpenSSHTunnelResponse openSSHTunnelResponse &&
                   Equals(openSSHTunnelResponse);

        #endregion

        #region Equals(OpenSSHTunnelResponse)

        /// <summary>
        /// Compares two OpenSSHTunnel responses for equality.
        /// </summary>
        /// <param name="OpenSSHTunnelResponse">An OpenSSHTunnel response to compare with.</param>
        public override Boolean Equals(OpenSSHTunnelResponse? OpenSSHTunnelResponse)

            => OpenSSHTunnelResponse is not null &&

               Status.     Equals(OpenSSHTunnelResponse.Status) &&

             ((StatusInfo is     null && OpenSSHTunnelResponse.StatusInfo is     null) ||
               StatusInfo is not null && OpenSSHTunnelResponse.StatusInfo is not null && StatusInfo.Equals(OpenSSHTunnelResponse.StatusInfo)) &&

               base.GenericEquals(OpenSSHTunnelResponse);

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

            => String.Concat(

                   Status,

                   StatusInfo is not null
                       ? $", statusInfo: '{StatusInfo}'"
                       : ""

               );

        #endregion

    }

}
