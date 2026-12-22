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
using cloud.charging.open.protocols.OCPPv2_1.CS;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// The NotifyDNSPushTestResult response.
    /// </summary>
    public class NotifyDNSPushTestResultResponse : AResponse<NotifyDNSPushTestResultRequest,
                                                           NotifyDNSPushTestResultResponse>,
                                                 IResponse<Result>
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/notifyDNSPushTestResultResponse");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext Context
            => DefaultJSONLDContext;


        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new NotifyDNSPushTestResult response.
        /// </summary>
        /// <param name="Request">The NotifyDNSPushTestResult request leading to this response.</param>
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
        public NotifyDNSPushTestResultResponse(NotifyDNSPushTestResultRequest Request,

                                              Result?                 Result = null,
                                              DateTimeOffset?         ResponseTimestamp = null,

                                              SourceRouting?          Destination = null,
                                              NetworkPath?            NetworkPath = null,

                                              IEnumerable<KeyPair>?   SignKeys = null,
                                              IEnumerable<SignInfo>?  SignInfos = null,
                                              IEnumerable<Signature>? Signatures = null,

                                              CustomData?             CustomData = null,

                                              SerializationFormats?   SerializationFormat = null,
                                              CancellationToken       CancellationToken = default)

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



            unchecked
            {
                hashCode = base.GetHashCode();
            }

        }

        #endregion


        #region Documentation

        // See the white paper "DNS Push in Operation", section 5.3.

        #endregion

        #region (static) Parse   (Request, JSON, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a NotifyDNSPushTestResult response.
        /// </summary>
        public static NotifyDNSPushTestResultResponse Parse(NotifyDNSPushTestResultRequest  Request,
                                 JObject  JSON,
                                 SourceRouting  Destination,
                                 NetworkPath  NetworkPath,
                                 DateTimeOffset?  ResponseTimestamp = null,
                                 CustomJObjectParserDelegate<NotifyDNSPushTestResultResponse>?  CustomNotifyDNSPushTestResultResponseParser = null,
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
                         CustomNotifyDNSPushTestResultResponseParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
            {
                return response;
            }

            throw new ArgumentException("The given JSON representation of a NotifyDNSPushTestResult response is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(Request, JSON, Destination, NetworkPath, out NotifyDNSPushTestResultResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a NotifyDNSPushTestResult response.
        /// </summary>
        /// <param name="Request">The NotifyDNSPushTestResult request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="NotifyDNSPushTestResultResponse">The parsed NotifyDNSPushTestResult response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">The timestamp of the response message creation.</param>
        /// <param name="CustomNotifyDNSPushTestResultResponseParser">An optional delegate to parse custom NotifyDNSPushTestResult responses.</param>
        /// <param name="CustomSignatureParser">A delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">A delegate to parse custom data objects.</param>
        public static Boolean TryParse(NotifyDNSPushTestResultRequest  Request,
                                       JObject  JSON,
                                       SourceRouting  Destination,
                                       NetworkPath  NetworkPath,
                                       [NotNullWhen(true)]  out NotifyDNSPushTestResultResponse?  NotifyDNSPushTestResultResponse,
                                       [NotNullWhen(false)] out String?  ErrorResponse,
                                       DateTimeOffset?  ResponseTimestamp = null,
                                       CustomJObjectParserDelegate<NotifyDNSPushTestResultResponse>?  CustomNotifyDNSPushTestResultResponseParser = null,
                                       CustomJObjectParserDelegate<Signature>?  CustomSignatureParser = null,
                                       CustomJObjectParserDelegate<CustomData>?  CustomCustomDataParser = null)
        {

            try
            {

                NotifyDNSPushTestResultResponse = null;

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


                NotifyDNSPushTestResultResponse = new NotifyDNSPushTestResultResponse(

                           Request,

                           null,
                           ResponseTimestamp,

                           Destination,
                           NetworkPath,

                           null,
                           null,
                           signatures,

                           customData

                       );

                if (CustomNotifyDNSPushTestResultResponseParser is not null)
                    NotifyDNSPushTestResultResponse = CustomNotifyDNSPushTestResultResponseParser(JSON, NotifyDNSPushTestResultResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                NotifyDNSPushTestResultResponse  = null;
                ErrorResponse = "The given JSON representation of a NotifyDNSPushTestResult response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        public JObject ToJSON(Boolean  IncludeJSONLDContext = false,
                              CustomJObjectSerializerDelegate<NotifyDNSPushTestResultResponse>?  CustomNotifyDNSPushTestResultResponseSerializer = null,
                              CustomJObjectSerializerDelegate<Signature>?  CustomSignatureSerializer = null,
                              CustomJObjectSerializerDelegate<CustomData>?  CustomCustomDataSerializer = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context", DefaultJSONLDContext.ToString())
                               : null,


                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomNotifyDNSPushTestResultResponseSerializer is not null
                       ? CustomNotifyDNSPushTestResultResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ..., out NotifyDNSPushTestResultResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a NotifyDNSPushTestResult response - the keys
        /// of its JSON object, and its values as what they are.
        /// </summary>
        public static Boolean TryParseCBOR(NotifyDNSPushTestResultRequest  Request,
                                           CBORValue  CBOR,
                                           SourceRouting  Destination,
                                           NetworkPath  NetworkPath,
                                           [NotNullWhen(true)]  out NotifyDNSPushTestResultResponse?  NotifyDNSPushTestResultResponse,
                                           [NotNullWhen(false)] out String?  ErrorResponse,
                                           DateTimeOffset?  ResponseTimestamp = null,
                                           CustomCBORParserDelegate<NotifyDNSPushTestResultResponse>?  CustomNotifyDNSPushTestResultResponseParser = null)
        {

            try
            {

                NotifyDNSPushTestResultResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a NotifyDNSPushTestResult response is not a map!";
                    return false;
                }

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


                NotifyDNSPushTestResultResponse = new NotifyDNSPushTestResultResponse(

                           Request,

                           null,
                           ResponseTimestamp,

                           Destination,
                           NetworkPath,

                           null,
                           null,
                           signatures,

                           customData

                       );

                if (CustomNotifyDNSPushTestResultResponseParser is not null)
                    NotifyDNSPushTestResultResponse = CustomNotifyDNSPushTestResultResponseParser(CBOR, NotifyDNSPushTestResultResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                NotifyDNSPushTestResultResponse  = null;
                ErrorResponse = "The given CBOR representation of a NotifyDNSPushTestResult response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomNotifyDNSPushTestResultResponseSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this NotifyDNSPushTestResult response: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<NotifyDNSPushTestResultResponse>? CustomNotifyDNSPushTestResultResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("signatures", OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData", CustomData?.ToCBOR())
                       );

            return CustomNotifyDNSPushTestResultResponseSerializer is not null
                       ? CustomNotifyDNSPushTestResultResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Static methods

        /// <summary>
        /// The NotifyDNSPushTestResult failed because of a request error.
        /// </summary>
        /// <param name="Request">The NotifyDNSPushTestResult request leading to this response.</param>
        public static NotifyDNSPushTestResultResponse RequestError(NotifyDNSPushTestResultRequest  Request,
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
        /// The NotifyDNSPushTestResult failed.
        /// </summary>
        /// <param name="Request">The NotifyDNSPushTestResult request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static NotifyDNSPushTestResultResponse FormationViolation(NotifyDNSPushTestResultRequest  Request,
                                              String  ErrorDescription)

            => new (Request,
                    Result:               Result.FormationViolation(
                                              $"Invalid data format: {ErrorDescription}"
                                          ),
                    SerializationFormat:  Request.SerializationFormat);


        /// <summary>
        /// The NotifyDNSPushTestResult failed.
        /// </summary>
        /// <param name="Request">The NotifyDNSPushTestResult request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static NotifyDNSPushTestResultResponse SignatureError(NotifyDNSPushTestResultRequest  Request,
                                          String  ErrorDescription)

            => new (Request,
                    Result:               Result.SignatureError(
                                              $"Invalid signature(s): {ErrorDescription}"
                                          ),
                    SerializationFormat:  Request.SerializationFormat);


        /// <summary>
        /// The NotifyDNSPushTestResult failed.
        /// </summary>
        /// <param name="Request">The NotifyDNSPushTestResult request.</param>
        /// <param name="Description">An optional error description.</param>
        public static NotifyDNSPushTestResultResponse Failed(NotifyDNSPushTestResultRequest  Request,
                                  String?  Description = null)

            => new (Request,
                    Result:               Result.Server(Description),
                    SerializationFormat:  Request.SerializationFormat);


        /// <summary>
        /// The NotifyDNSPushTestResult failed because of an exception.
        /// </summary>
        /// <param name="Request">The NotifyDNSPushTestResult request.</param>
        /// <param name="Exception">The exception.</param>
        public static NotifyDNSPushTestResultResponse ExceptionOccurred(NotifyDNSPushTestResultRequest  Request,
                                             Exception  Exception)

            => new (Request,
                    Result:               Result.FromException(Exception),
                    SerializationFormat:  Request.SerializationFormat);

        #endregion


        #region Operator overloading

        /// <summary>
        /// Compares two NotifyDNSPushTestResult responses for equality.
        /// </summary>
        public static Boolean operator == (NotifyDNSPushTestResultResponse? NotifyDNSPushTestResultResponse1,
                                           NotifyDNSPushTestResultResponse? NotifyDNSPushTestResultResponse2)

            => ReferenceEquals(NotifyDNSPushTestResultResponse1, NotifyDNSPushTestResultResponse2) ||
               (NotifyDNSPushTestResultResponse1 is not null && NotifyDNSPushTestResultResponse1.Equals(NotifyDNSPushTestResultResponse2));

        /// <summary>
        /// Compares two NotifyDNSPushTestResult responses for inequality.
        /// </summary>
        public static Boolean operator != (NotifyDNSPushTestResultResponse? NotifyDNSPushTestResultResponse1,
                                           NotifyDNSPushTestResultResponse? NotifyDNSPushTestResultResponse2)

            => !(NotifyDNSPushTestResultResponse1 == NotifyDNSPushTestResultResponse2);

        #endregion

        #region IEquatable<NotifyDNSPushTestResultResponse> Members

        /// <summary>
        /// Compares two NotifyDNSPushTestResult responses for equality.
        /// </summary>
        /// <param name="Object">A NotifyDNSPushTestResult response to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is NotifyDNSPushTestResultResponse other &&
                   Equals(other);

        /// <summary>
        /// Compares two NotifyDNSPushTestResult responses for equality.
        /// </summary>
        /// <param name="NotifyDNSPushTestResultResponse">A NotifyDNSPushTestResult response to compare with.</param>
        public override Boolean Equals(NotifyDNSPushTestResultResponse? NotifyDNSPushTestResultResponse)

            => NotifyDNSPushTestResultResponse is not null &&


               base.GenericEquals(NotifyDNSPushTestResultResponse);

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

            => $"NotifyDNSPushTestResult response";

        #endregion

    }

}
