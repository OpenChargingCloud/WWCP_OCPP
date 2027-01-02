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
using cloud.charging.open.protocols.OCPPv2_1.CS;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// The NotifyConnectionTestResult response.
    /// </summary>
    public class NotifyConnectionTestResultResponse : AResponse<NotifyConnectionTestResultRequest,
                                               NotifyConnectionTestResultResponse>,
                                     IResponse<Result>
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/notifyConnectionTestResultResponse");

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
        /// Create a new NotifyConnectionTestResult response.
        /// </summary>
        /// <param name="Request">The NotifyConnectionTestResult request leading to this response.</param>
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
        public NotifyConnectionTestResultResponse(CS.NotifyConnectionTestResultRequest    Request,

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

                   SerializationFormat ?? SerializationFormats.JSON,
                   CancellationToken)

        { }

        #endregion


        //ToDo: Update schema documentation after the official release of OCPP v2.1!

        #region Documentation


        #endregion

        #region (static) Parse   (Request, JSON, CustomNotifyConnectionTestResultResponseParser = null)

        /// <summary>
        /// Parse the given JSON representation of a NotifyConnectionTestResult response.
        /// </summary>
        /// <param name="Request">The NotifyConnectionTestResult request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="CustomNotifyConnectionTestResultResponseParser">A delegate to parse custom NotifyConnectionTestResult responses.</param>
        public static NotifyConnectionTestResultResponse Parse(CS.NotifyConnectionTestResultRequest                            Request,
                                              JObject                                          JSON,
                                              SourceRouting                                Destination,
                                              NetworkPath                                      NetworkPath,
                                              DateTimeOffset?                                  ResponseTimestamp               = null,
                                              CustomJObjectParserDelegate<NotifyConnectionTestResultResponse>?  CustomNotifyConnectionTestResultResponseParser   = null,
                                              CustomJObjectParserDelegate<Signature>?          CustomSignatureParser           = null,
                                              CustomJObjectParserDelegate<CustomData>?         CustomCustomDataParser          = null)
        {

            if (TryParse(Request,
                         JSON,
                         Destination,
                         NetworkPath,
                         out var notifyConnectionTestResultResponse,
                         out var errorResponse,
                         ResponseTimestamp,
                         CustomNotifyConnectionTestResultResponseParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
            {
                return notifyConnectionTestResultResponse;
            }

            throw new ArgumentException("The given JSON representation of a NotifyConnectionTestResult response is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(Request, JSON, out NotifyConnectionTestResultResponse, out ErrorResponse, CustomNotifyConnectionTestResultResponseParser = null)

        /// <summary>
        /// Try to parse the given JSON representation of a NotifyConnectionTestResult response.
        /// </summary>
        /// <param name="Request">The NotifyConnectionTestResult request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="NotifyConnectionTestResultResponse">The parsed NotifyConnectionTestResult response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomNotifyConnectionTestResultResponseParser">A delegate to parse custom NotifyConnectionTestResult responses.</param>
        public static Boolean TryParse(CS.NotifyConnectionTestResultRequest                            Request,
                                       JObject                                          JSON,
                                       SourceRouting                                Destination,
                                       NetworkPath                                      NetworkPath,
                                       [NotNullWhen(true)]  out NotifyConnectionTestResultResponse?      NotifyConnectionTestResultResponse,
                                       [NotNullWhen(false)] out String?                 ErrorResponse,
                                       DateTimeOffset?                                  ResponseTimestamp               = null,
                                       CustomJObjectParserDelegate<NotifyConnectionTestResultResponse>?  CustomNotifyConnectionTestResultResponseParser   = null,
                                       CustomJObjectParserDelegate<Signature>?          CustomSignatureParser           = null,
                                       CustomJObjectParserDelegate<CustomData>?         CustomCustomDataParser          = null)
        {

            try
            {

                NotifyConnectionTestResultResponse = null;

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


                NotifyConnectionTestResultResponse = new NotifyConnectionTestResultResponse(

                                        Request,

                                        null,
                                        ResponseTimestamp,

                                        Destination,
                                        NetworkPath,

                                        null,
                                        null,
                                        Signatures,

                                        CustomData

                                    );

                if (CustomNotifyConnectionTestResultResponseParser is not null)
                    NotifyConnectionTestResultResponse = CustomNotifyConnectionTestResultResponseParser(JSON,
                                                                      NotifyConnectionTestResultResponse);

                return true;

            }
            catch (Exception e)
            {
                NotifyConnectionTestResultResponse  = null;
                ErrorResponse      = "The given JSON representation of a NotifyConnectionTestResult response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomNotifyConnectionTestResultResponseSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomNotifyConnectionTestResultResponseSerializer">A delegate to serialize custom NotifyConnectionTestResult responses.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                              IncludeJSONLDContext                = false,
                              CustomJObjectSerializerDelegate<NotifyConnectionTestResultResponse>?  CustomNotifyConnectionTestResultResponseSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?          CustomSignatureSerializer           = null,
                              CustomJObjectSerializerDelegate<CustomData>?         CustomCustomDataSerializer          = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",     DefaultJSONLDContext.ToString())
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.          ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomNotifyConnectionTestResultResponseSerializer is not null
                       ? CustomNotifyConnectionTestResultResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ..., out NotifyConnectionTestResultResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a NotifyConnectionTestResult response - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="NotifyConnectionTestResultResponse">The NotifyConnectionTestResult response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomNotifyConnectionTestResultResponseParser">A delegate to read custom NotifyConnectionTestResult responses.</param>
        public static Boolean TryParseCBOR(CS.NotifyConnectionTestResultRequest                         Request,
                                           CBORValue                                     CBOR,
                                           SourceRouting                                 Destination,
                                           NetworkPath                                   NetworkPath,
                                           [NotNullWhen(true)]  out NotifyConnectionTestResultResponse?   NotifyConnectionTestResultResponse,
                                           [NotNullWhen(false)] out String?              ErrorResponse,
                                           DateTimeOffset?                               ResponseTimestamp               = null,
                                           CustomCBORParserDelegate<NotifyConnectionTestResultResponse>?  CustomNotifyConnectionTestResultResponseParser   = null)
        {

            try
            {

                NotifyConnectionTestResultResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a NotifyConnectionTestResult response is not a map!";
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


                NotifyConnectionTestResultResponse = new NotifyConnectionTestResultResponse(

                                        Request,

                                        null,
                                        ResponseTimestamp,

                                        Destination,
                                        NetworkPath,

                                        null,
                                        null,
                                        Signatures,

                                        CustomData

                                    );

                if (CustomNotifyConnectionTestResultResponseParser is not null)
                    NotifyConnectionTestResultResponse = CustomNotifyConnectionTestResultResponseParser(CBOR,
                                                                     NotifyConnectionTestResultResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                NotifyConnectionTestResultResponse = null;
                ErrorResponse = "The given CBOR representation of a NotifyConnectionTestResult response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomNotifyConnectionTestResultResponseSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this NotifyConnectionTestResult response: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomNotifyConnectionTestResultResponseSerializer">A delegate to serialize custom NotifyConnectionTestResult responses.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<NotifyConnectionTestResultResponse>? CustomNotifyConnectionTestResultResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomNotifyConnectionTestResultResponseSerializer is not null
                       ? CustomNotifyConnectionTestResultResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Static methods

        /// <summary>
        /// The NotifyConnectionTestResult failed because of a request error.
        /// </summary>
        /// <param name="Request">The NotifyConnectionTestResult request.</param>
        public static NotifyConnectionTestResultResponse RequestError(CS.NotifyConnectionTestResultRequest    Request,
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
                  OCPPv2_1.Result.FromErrorResponse(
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
        /// The NotifyConnectionTestResult failed.
        /// </summary>
        /// <param name="Request">The NotifyConnectionTestResult request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static NotifyConnectionTestResultResponse FormationViolation(CS.NotifyConnectionTestResultRequest  Request,
                                                           String                 ErrorDescription)

            => new (Request,
                   OCPPv2_1.Result.FormationViolation(
                        $"Invalid data format: {ErrorDescription}"
                    ));


        /// <summary>
        /// The NotifyConnectionTestResult failed.
        /// </summary>
        /// <param name="Request">The NotifyConnectionTestResult request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static NotifyConnectionTestResultResponse SignatureError(CS.NotifyConnectionTestResultRequest  Request,
                                                       String                 ErrorDescription)

            => new (Request,
                   OCPPv2_1.Result.SignatureError(
                        $"Invalid signature(s): {ErrorDescription}"
                    ));


        /// <summary>
        /// The NotifyConnectionTestResult failed.
        /// </summary>
        /// <param name="Request">The NotifyConnectionTestResult request.</param>
        /// <param name="Description">An optional error description.</param>
        public static NotifyConnectionTestResultResponse Failed(CS.NotifyConnectionTestResultRequest  Request,
                                               String?                Description   = null)

            => new (Request,
                    OCPPv2_1.Result.Server(Description));


        /// <summary>
        /// The NotifyConnectionTestResult failed because of an exception.
        /// </summary>
        /// <param name="Request">The NotifyConnectionTestResult request.</param>
        /// <param name="Exception">The exception.</param>
        public static NotifyConnectionTestResultResponse ExceptionOccurred(CS.NotifyConnectionTestResultRequest  Request,
                                                         Exception              Exception)

            => new (Request,
                    OCPPv2_1.Result.FromException(Exception));

        #endregion


        #region Operator overloading

        #region Operator == (NotifyConnectionTestResultResponse1, NotifyConnectionTestResultResponse2)

        /// <summary>
        /// Compares two NotifyConnectionTestResult responses for equality.
        /// </summary>
        /// <param name="NotifyConnectionTestResultResponse1">A NotifyConnectionTestResult response.</param>
        /// <param name="NotifyConnectionTestResultResponse2">Another NotifyConnectionTestResult response.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (NotifyConnectionTestResultResponse? NotifyConnectionTestResultResponse1,
                                           NotifyConnectionTestResultResponse? NotifyConnectionTestResultResponse2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(NotifyConnectionTestResultResponse1, NotifyConnectionTestResultResponse2))
                return true;

            // If one is null, but not both, return false.
            if (NotifyConnectionTestResultResponse1 is null || NotifyConnectionTestResultResponse2 is null)
                return false;

            return NotifyConnectionTestResultResponse1.Equals(NotifyConnectionTestResultResponse2);

        }

        #endregion

        #region Operator != (NotifyConnectionTestResultResponse1, NotifyConnectionTestResultResponse2)

        /// <summary>
        /// Compares two NotifyConnectionTestResult responses for inequality.
        /// </summary>
        /// <param name="NotifyConnectionTestResultResponse1">A NotifyConnectionTestResult response.</param>
        /// <param name="NotifyConnectionTestResultResponse2">Another NotifyConnectionTestResult response.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (NotifyConnectionTestResultResponse? NotifyConnectionTestResultResponse1,
                                           NotifyConnectionTestResultResponse? NotifyConnectionTestResultResponse2)

            => !(NotifyConnectionTestResultResponse1 == NotifyConnectionTestResultResponse2);

        #endregion

        #endregion

        #region IEquatable<NotifyConnectionTestResultResponse> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two NotifyConnectionTestResult responses for equality.
        /// </summary>
        /// <param name="Object">A NotifyConnectionTestResult response to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is NotifyConnectionTestResultResponse notifyConnectionTestResultResponse &&
                   Equals(notifyConnectionTestResultResponse);

        #endregion

        #region Equals(NotifyConnectionTestResultResponse)

        /// <summary>
        /// Compares two NotifyConnectionTestResult responses for equality.
        /// </summary>
        /// <param name="NotifyConnectionTestResultResponse">A NotifyConnectionTestResult response to compare with.</param>
        public override Boolean Equals(NotifyConnectionTestResultResponse? NotifyConnectionTestResultResponse)

            => NotifyConnectionTestResultResponse is not null &&

               base.GenericEquals(NotifyConnectionTestResultResponse);

        #endregion

        #endregion

        #region (override) GetHashCode()

        /// <summary>
        /// Return the HashCode of this object.
        /// </summary>
        public override Int32 GetHashCode()
        {
            unchecked
            {

                return base.GetHashCode();

            }
        }

        #endregion

        #region (override) ToString()

        /// <summary>
        /// Return a text representation of this object.
        /// </summary>
        public override String ToString()

            => CustomData?.ToString() ?? "NotifyConnectionTestResultResponse";

        #endregion


    }

}
