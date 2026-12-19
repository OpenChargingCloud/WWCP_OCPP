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
    /// The SetTicketIssuers response (white paper "Charging Tickets", section 10).
    /// </summary>
    public class SetTicketIssuersResponse : AResponse<SetTicketIssuersRequest,
                                                      SetTicketIssuersResponse>,
                                            IResponse<Result>
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v1.6/cp/setTicketIssuersResponse");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext  Context
            => DefaultJSONLDContext;

        /// <summary>
        /// Whether the request was taken: Accepted or Rejected, with the reason in the status info.
        /// </summary>
        [Mandatory]
        public GenericStatus  Status        { get; }

        /// <summary>
        /// Optional detailed status information, with a reason code.
        /// </summary>
        [Optional]
        public NetworkTimeStatusInfo?    StatusInfo    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a SetTicketIssuers response.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="Status">Whether the request was taken.</param>
        /// <param name="StatusInfo">Optional detailed status information.</param>
        public SetTicketIssuersResponse(SetTicketIssuersRequest      Request,
                                        GenericStatus                Status,
                                        NetworkTimeStatusInfo?                  StatusInfo            = null,

                                        Result?                      Result                = null,
                                        DateTimeOffset?              ResponseTimestamp     = null,

                                        SourceRouting?               Destination           = null,
                                        NetworkPath?                 NetworkPath           = null,

                                        IEnumerable<KeyPair>?        SignKeys              = null,
                                        IEnumerable<SignInfo>?       SignInfos             = null,
                                        IEnumerable<Signature>?      Signatures            = null,

                                        CustomData?                  CustomData            = null,

                                        SerializationFormats?        SerializationFormat   = null,
                                        CancellationToken            CancellationToken     = default)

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

            this.Status      = Status;
            this.StatusInfo  = StatusInfo;

            unchecked
            {

                hashCode = this.Status.GetHashCode() * 23 ^
                          (this.StatusInfo?.GetHashCode() ?? 0) * 29 ^
                           base.GetHashCode();

            }

        }

        #endregion


        #region (static) Parse   (Request, JSON, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a SetTicketIssuers response.
        /// </summary>
        public static SetTicketIssuersResponse Parse(SetTicketIssuersRequest                                Request,
                                                     JObject                                                JSON,
                                                     SourceRouting                                          Destination,
                                                     NetworkPath                                            NetworkPath,
                                                     DateTimeOffset?                                        ResponseTimestamp                      = null,
                                                     CustomJObjectParserDelegate<SetTicketIssuersResponse>?  CustomSetTicketIssuersResponseParser   = null,
                                                     CustomJObjectParserDelegate<NetworkTimeStatusInfo>?               CustomStatusInfoParser                 = null,
                                                     CustomJObjectParserDelegate<Signature>?                CustomSignatureParser                  = null,
                                                     CustomJObjectParserDelegate<CustomData>?               CustomCustomDataParser                 = null)
        {

            if (TryParse(Request,
                         JSON,
                         Destination,
                         NetworkPath,
                         out var response,
                         out var errorResponse,
                         ResponseTimestamp,
                         CustomSetTicketIssuersResponseParser,
                         CustomStatusInfoParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
            {
                return response;
            }

            throw new ArgumentException("The given JSON representation of a SetTicketIssuers response is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(Request, JSON, Destination, NetworkPath, out SetTicketIssuersResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a SetTicketIssuers response.
        /// </summary>
        public static Boolean TryParse(SetTicketIssuersRequest                                Request,
                                       JObject                                                JSON,
                                       SourceRouting                                          Destination,
                                       NetworkPath                                            NetworkPath,
                                       [NotNullWhen(true)]  out SetTicketIssuersResponse?     SetTicketIssuersResponse,
                                       [NotNullWhen(false)] out String?                       ErrorResponse,
                                       DateTimeOffset?                                        ResponseTimestamp                      = null,
                                       CustomJObjectParserDelegate<SetTicketIssuersResponse>?  CustomSetTicketIssuersResponseParser   = null,
                                       CustomJObjectParserDelegate<NetworkTimeStatusInfo>?               CustomStatusInfoParser                 = null,
                                       CustomJObjectParserDelegate<Signature>?                CustomSignatureParser                  = null,
                                       CustomJObjectParserDelegate<CustomData>?               CustomCustomDataParser                 = null)
        {

            try
            {

                SetTicketIssuersResponse = null;

                #region Status               [mandatory]

                if (!JSON.ParseMandatory("status",
                                         "status",
                                         GenericStatus.TryParse,
                                         out GenericStatus Status,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region StatusInfo           [optional]

                if (JSON.ParseOptionalJSON("statusInfo",
                                           "detailed status info",
                                           NetworkTimeStatusInfo.TryParse,
                                           out NetworkTimeStatusInfo? StatusInfo,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Signatures           [optional, OCPP_CSE]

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

                #region CustomData           [optional]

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


                SetTicketIssuersResponse = new SetTicketIssuersResponse(

                                               Request,
                                               Status,
                                               StatusInfo,

                                               null,
                                               ResponseTimestamp,

                                               Destination,
                                               NetworkPath,

                                               null,
                                               null,
                                               Signatures,

                                               CustomData

                                           );

                if (CustomSetTicketIssuersResponseParser is not null)
                    SetTicketIssuersResponse = CustomSetTicketIssuersResponseParser(JSON,
                                                                                    SetTicketIssuersResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SetTicketIssuersResponse  = null;
                ErrorResponse             = "The given JSON representation of a SetTicketIssuers response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(IncludeJSONLDContext = false, CustomSetTicketIssuersResponseSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="IncludeJSONLDContext">Whether to include the JSON-LD context or not.</param>
        /// <param name="CustomSetTicketIssuersResponseSerializer">A delegate to serialize custom SetTicketIssuers responses.</param>
        /// <param name="CustomStatusInfoSerializer">A delegate to serialize custom status infos.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                    IncludeJSONLDContext                       = false,
                              CustomJObjectSerializerDelegate<SetTicketIssuersResponse>?  CustomSetTicketIssuersResponseSerializer   = null,
                              CustomJObjectSerializerDelegate<NetworkTimeStatusInfo>?               CustomStatusInfoSerializer                 = null,
                              CustomJObjectSerializerDelegate<Signature>?                CustomSignatureSerializer                  = null,
                              CustomJObjectSerializerDelegate<CustomData>?               CustomCustomDataSerializer                 = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",    DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("status",      Status.AsText()),

                           StatusInfo is not null
                               ? new JProperty("statusInfo",  StatusInfo.ToJSON(CustomStatusInfoSerializer,
                                                                                CustomCustomDataSerializer))
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",  new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                       CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",  CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomSetTicketIssuersResponseSerializer is not null
                       ? CustomSetTicketIssuersResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ..., out SetTicketIssuersResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a SetTicketIssuers response - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="SetTicketIssuersResponse">The SetTicketIssuers response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomSetTicketIssuersResponseParser">A delegate to read custom SetTicketIssuers responses.</param>
        public static Boolean TryParseCBOR(SetTicketIssuersRequest                              Request,
                                           CBORValue                                            CBOR,
                                           SourceRouting                                        Destination,
                                           NetworkPath                                          NetworkPath,
                                           [NotNullWhen(true)]  out SetTicketIssuersResponse?   SetTicketIssuersResponse,
                                           [NotNullWhen(false)] out String?                     ErrorResponse,
                                           DateTimeOffset?                                      ResponseTimestamp                      = null,
                                           CustomCBORParserDelegate<SetTicketIssuersResponse>?  CustomSetTicketIssuersResponseParser   = null)
        {

            try
            {

                SetTicketIssuersResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a SetTicketIssuers response is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("status",
                                             "status",
                                             out var StatusText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!Enum.TryParse(StatusText, out GenericStatus Status))
                {
                    ErrorResponse = $"Invalid status '{StatusText}'!";
                    return false;
                }

                CBOR.ParseOptional("statusInfo",
                                   "detailed status info",
                                   NetworkTimeStatusInfo.TryParseCBOR,
                                   out NetworkTimeStatusInfo? StatusInfo,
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


                SetTicketIssuersResponse = new SetTicketIssuersResponse(

                                               Request,
                                               Status,
                                               StatusInfo,

                                               null,
                                               ResponseTimestamp,

                                               Destination,
                                               NetworkPath,

                                               null,
                                               null,
                                               Signatures,

                                               CustomData

                                           );

                if (CustomSetTicketIssuersResponseParser is not null)
                    SetTicketIssuersResponse = CustomSetTicketIssuersResponseParser(CBOR,
                                                                                    SetTicketIssuersResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SetTicketIssuersResponse = null;
                ErrorResponse = "The given CBOR representation of a SetTicketIssuers response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomSetTicketIssuersResponseSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this SetTicketIssuers response: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomSetTicketIssuersResponseSerializer">A delegate to serialize custom SetTicketIssuers responses.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<SetTicketIssuersResponse>? CustomSetTicketIssuersResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("status",                    CBORValue.FromText(Status.AsText())),
                           ("statusInfo",                StatusInfo?.ToCBOR()),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomSetTicketIssuersResponseSerializer is not null
                       ? CustomSetTicketIssuersResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Static methods

        /// <summary>
        /// The SetTicketIssuers failed because of a request error.
        /// </summary>
        public static SetTicketIssuersResponse RequestError(SetTicketIssuersRequest  Request,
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
        /// The SetTicketIssuers failed: its data did not take the form it must.
        /// </summary>
        public static SetTicketIssuersResponse FormationViolation(SetTicketIssuersRequest  Request,
                                                                  String                   ErrorDescription)

            => new (Request,
                    GenericStatus.Rejected,
                    Result:  Result.FormationViolation(
                                 $"Invalid data format: {ErrorDescription}"
                             ));


        /// <summary>
        /// The SetTicketIssuers failed: a signature was not valid.
        /// </summary>
        public static SetTicketIssuersResponse SignatureError(SetTicketIssuersRequest  Request,
                                                              String                   ErrorDescription)

            => new (Request,
                    GenericStatus.Rejected,
                    Result:  Result.SignatureError(
                                 $"Invalid signature(s): {ErrorDescription}"
                             ));


        /// <summary>
        /// The SetTicketIssuers failed.
        /// </summary>
        public static SetTicketIssuersResponse Failed(SetTicketIssuersRequest  Request,
                                                      String?                  Description   = null)

            => new (Request,
                    GenericStatus.Rejected,
                    Result:  Result.Server(Description));


        /// <summary>
        /// The SetTicketIssuers failed because of an exception.
        /// </summary>
        public static SetTicketIssuersResponse ExceptionOccurred(SetTicketIssuersRequest  Request,
                                                                 Exception                Exception)

            => new (Request,
                    GenericStatus.Rejected,
                    Result:  Result.FromException(Exception));

        #endregion


        #region Operator overloading

        /// <summary>
        /// Compares two SetTicketIssuers responses for equality.
        /// </summary>
        public static Boolean operator == (SetTicketIssuersResponse? SetTicketIssuersResponse1,
                                           SetTicketIssuersResponse? SetTicketIssuersResponse2)

            => ReferenceEquals(SetTicketIssuersResponse1, SetTicketIssuersResponse2) ||
               (SetTicketIssuersResponse1 is not null && SetTicketIssuersResponse2 is not null && SetTicketIssuersResponse1.Equals(SetTicketIssuersResponse2));

        /// <summary>
        /// Compares two SetTicketIssuers responses for inequality.
        /// </summary>
        public static Boolean operator != (SetTicketIssuersResponse? SetTicketIssuersResponse1,
                                           SetTicketIssuersResponse? SetTicketIssuersResponse2)

            => !(SetTicketIssuersResponse1 == SetTicketIssuersResponse2);

        #endregion

        #region IEquatable<SetTicketIssuersResponse> Members

        /// <summary>
        /// Compares two SetTicketIssuers responses for equality.
        /// </summary>
        public override Boolean Equals(Object? Object)

            => Object is SetTicketIssuersResponse response &&
                   Equals(response);

        /// <summary>
        /// Compares two SetTicketIssuers responses for equality.
        /// </summary>
        public override Boolean Equals(SetTicketIssuersResponse? SetTicketIssuersResponse)

            => SetTicketIssuersResponse is not null &&

               Status.Equals(SetTicketIssuersResponse.Status) &&

             ((StatusInfo is     null && SetTicketIssuersResponse.StatusInfo is     null) ||
               StatusInfo is not null && SetTicketIssuersResponse.StatusInfo is not null && StatusInfo.Equals(SetTicketIssuersResponse.StatusInfo)) &&

               base.GenericEquals(SetTicketIssuersResponse);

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

            => Status.AsText() + (StatusInfo?.ReasonCode is String reasonCode ? $" ({reasonCode})" : "");

        #endregion

    }

}
