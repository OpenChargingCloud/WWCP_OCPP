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
    /// The SetDefaultTariff response: whether the charge point takes the tariff as the default
    /// tariff of the connector(s) - Accepted, Rejected, TooManyElements, ConditionNotSupported
    /// or DuplicateTariffId, as with OCPP 2.1.
    /// </summary>
    public class SetDefaultTariffResponse : AResponse<SetDefaultTariffRequest,
                                                      SetDefaultTariffResponse>,
                                            IResponse<Result>
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v1.6/cp/setDefaultTariffResponse");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext           Context
            => DefaultJSONLDContext;

        /// <summary>
        /// Whether the charge point takes the tariff as the default tariff.
        /// </summary>
        [Mandatory]
        public TariffSetStatus         Status        { get; }

        /// <summary>
        /// Optional detailed status information, with a reason code.
        /// </summary>
        [Optional]
        public NetworkTimeStatusInfo?  StatusInfo    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new SetDefaultTariff response.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="Status">Whether the charge point takes the tariff as the default tariff.</param>
        /// <param name="StatusInfo">Optional detailed status information.</param>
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
        public SetDefaultTariffResponse(SetDefaultTariffRequest  Request,
                                        TariffSetStatus          Status,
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

                   SerializationFormat ?? SerializationFormats.JSON,
                   CancellationToken)

        {

            this.Status      = Status;
            this.StatusInfo  = StatusInfo;

            unchecked
            {

                hashCode =  this.Status.     GetHashCode()       * 5 ^
                           (this.StatusInfo?.GetHashCode() ?? 0) * 3 ^
                            base.            GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // No official schema of OCPP 1.6: the one of OCPP 2.1, with the statusInfo
        // a NetworkTimeStatusInfo, as in the other answers of such messages of OCPP 1.6.
        //
        // {
        //     "$schema":  "http://json-schema.org/draft-06/schema#",
        //     "$id":      "urn:OCPP:Cp:1.6:2026:12:SetDefaultTariffResponse",
        //     "type":     "object",
        //     "additionalProperties": false,
        //     "properties": {
        //         "status": {
        //             "$ref": "#/definitions/TariffSetStatusEnumType"   // Accepted, Rejected, TooManyElements,
        //         },                                                    // ConditionNotSupported, DuplicateTariffId
        //         "statusInfo": {
        //             "$ref": "#/definitions/StatusInfoType"
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "status"
        //     ]
        // }

        #endregion

        #region (static) Parse   (Request, JSON, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a SetDefaultTariff response.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomSetDefaultTariffResponseParser">A delegate to parse custom SetDefaultTariff responses.</param>
        /// <param name="CustomStatusInfoParser">A delegate to parse custom status infos.</param>
        /// <param name="CustomSignatureParser">A delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">A delegate to parse custom CustomData objects.</param>
        public static SetDefaultTariffResponse Parse(SetDefaultTariffRequest                                 Request,
                                                     JObject                                                 JSON,
                                                     SourceRouting                                           Destination,
                                                     NetworkPath                                             NetworkPath,
                                                     DateTimeOffset?                                         ResponseTimestamp                      = null,
                                                     CustomJObjectParserDelegate<SetDefaultTariffResponse>?  CustomSetDefaultTariffResponseParser   = null,
                                                     CustomJObjectParserDelegate<NetworkTimeStatusInfo>?     CustomStatusInfoParser                 = null,
                                                     CustomJObjectParserDelegate<Signature>?                 CustomSignatureParser                  = null,
                                                     CustomJObjectParserDelegate<CustomData>?                CustomCustomDataParser                 = null)
        {

            if (TryParse(Request,
                         JSON,
                         Destination,
                         NetworkPath,
                         out var response,
                         out var errorResponse,
                         ResponseTimestamp,
                         CustomSetDefaultTariffResponseParser,
                         CustomStatusInfoParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
            {
                return response;
            }

            throw new ArgumentException("The given JSON representation of a SetDefaultTariff response is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(Request, JSON, Destination, NetworkPath, out SetDefaultTariffResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a SetDefaultTariff response.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="SetDefaultTariffResponse">The parsed SetDefaultTariff response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomSetDefaultTariffResponseParser">A delegate to parse custom SetDefaultTariff responses.</param>
        /// <param name="CustomStatusInfoParser">A delegate to parse custom status infos.</param>
        /// <param name="CustomSignatureParser">A delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">A delegate to parse custom CustomData objects.</param>
        public static Boolean TryParse(SetDefaultTariffRequest                                 Request,
                                       JObject                                                 JSON,
                                       SourceRouting                                           Destination,
                                       NetworkPath                                             NetworkPath,
                                       [NotNullWhen(true)]  out SetDefaultTariffResponse?      SetDefaultTariffResponse,
                                       [NotNullWhen(false)] out String?                        ErrorResponse,
                                       DateTimeOffset?                                         ResponseTimestamp                      = null,
                                       CustomJObjectParserDelegate<SetDefaultTariffResponse>?  CustomSetDefaultTariffResponseParser   = null,
                                       CustomJObjectParserDelegate<NetworkTimeStatusInfo>?     CustomStatusInfoParser                 = null,
                                       CustomJObjectParserDelegate<Signature>?                 CustomSignatureParser                  = null,
                                       CustomJObjectParserDelegate<CustomData>?                CustomCustomDataParser                 = null)
        {

            try
            {

                SetDefaultTariffResponse = null;

                #region Status        [mandatory]

                if (!JSON.ParseMandatory("status",
                                         "tariff set status",
                                         TariffSetStatus.TryParse,
                                         out TariffSetStatus Status,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region StatusInfo    [optional]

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


                SetDefaultTariffResponse = new SetDefaultTariffResponse(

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

                if (CustomSetDefaultTariffResponseParser is not null)
                    SetDefaultTariffResponse = CustomSetDefaultTariffResponseParser(JSON,
                                                                                    SetDefaultTariffResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SetDefaultTariffResponse  = null;
                ErrorResponse             = "The given JSON representation of a SetDefaultTariff response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(IncludeJSONLDContext = false, CustomSetDefaultTariffResponseSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="IncludeJSONLDContext">Whether to include the JSON-LD context or not.</param>
        /// <param name="CustomSetDefaultTariffResponseSerializer">A delegate to serialize custom SetDefaultTariff responses.</param>
        /// <param name="CustomStatusInfoSerializer">A delegate to serialize custom status infos.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                     IncludeJSONLDContext                       = false,
                              CustomJObjectSerializerDelegate<SetDefaultTariffResponse>?  CustomSetDefaultTariffResponseSerializer   = null,
                              CustomJObjectSerializerDelegate<NetworkTimeStatusInfo>?     CustomStatusInfoSerializer                 = null,
                              CustomJObjectSerializerDelegate<Signature>?                 CustomSignatureSerializer                  = null,
                              CustomJObjectSerializerDelegate<CustomData>?                CustomCustomDataSerializer                 = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",    DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("status",      Status.ToString()),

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

            return CustomSetDefaultTariffResponseSerializer is not null
                       ? CustomSetDefaultTariffResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ..., out SetDefaultTariffResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a SetDefaultTariff response - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="SetDefaultTariffResponse">The SetDefaultTariff response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomSetDefaultTariffResponseParser">A delegate to read custom SetDefaultTariff responses.</param>
        public static Boolean TryParseCBOR(SetDefaultTariffRequest                              Request,
                                           CBORValue                                            CBOR,
                                           SourceRouting                                        Destination,
                                           NetworkPath                                          NetworkPath,
                                           [NotNullWhen(true)]  out SetDefaultTariffResponse?   SetDefaultTariffResponse,
                                           [NotNullWhen(false)] out String?                     ErrorResponse,
                                           DateTimeOffset?                                      ResponseTimestamp                      = null,
                                           CustomCBORParserDelegate<SetDefaultTariffResponse>?  CustomSetDefaultTariffResponseParser   = null)
        {

            try
            {

                SetDefaultTariffResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a SetDefaultTariff response is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("status",
                                             "tariff set status",
                                             out var StatusText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!TariffSetStatus.TryParse(StatusText, out var Status))
                {
                    ErrorResponse = $"Invalid tariff set status '{StatusText}'!";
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


                SetDefaultTariffResponse = new SetDefaultTariffResponse(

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

                if (CustomSetDefaultTariffResponseParser is not null)
                    SetDefaultTariffResponse = CustomSetDefaultTariffResponseParser(CBOR,
                                                                                    SetDefaultTariffResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SetDefaultTariffResponse  = null;
                ErrorResponse             = "The given CBOR representation of a SetDefaultTariff response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomSetDefaultTariffResponseSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this SetDefaultTariff response: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomSetDefaultTariffResponseSerializer">A delegate to serialize custom SetDefaultTariff responses.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<SetDefaultTariffResponse>? CustomSetDefaultTariffResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("status",                    CBORValue.FromText(Status.ToString())),
                           ("statusInfo",                StatusInfo?.ToCBOR()),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomSetDefaultTariffResponseSerializer is not null
                       ? CustomSetDefaultTariffResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Static methods

        /// <summary>
        /// The SetDefaultTariff failed because of a request error.
        /// </summary>
        /// <param name="Request">The SetDefaultTariff request.</param>
        public static SetDefaultTariffResponse RequestError(SetDefaultTariffRequest  Request,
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
                   TariffSetStatus.Rejected,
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
        /// The SetDefaultTariff failed: its data did not take the form it must.
        /// </summary>
        /// <param name="Request">The SetDefaultTariff request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static SetDefaultTariffResponse FormationViolation(SetDefaultTariffRequest  Request,
                                                                  String                   ErrorDescription)

            => new (Request,
                    TariffSetStatus.Rejected,
                    Result:  Result.FormationViolation(
                                 $"Invalid data format: {ErrorDescription}"
                             ));


        /// <summary>
        /// The SetDefaultTariff failed: a signature was not valid.
        /// </summary>
        /// <param name="Request">The SetDefaultTariff request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static SetDefaultTariffResponse SignatureError(SetDefaultTariffRequest  Request,
                                                              String                   ErrorDescription)

            => new (Request,
                    TariffSetStatus.Rejected,
                    Result:  Result.SignatureError(
                                 $"Invalid signature(s): {ErrorDescription}"
                             ));


        /// <summary>
        /// The SetDefaultTariff failed.
        /// </summary>
        /// <param name="Request">The SetDefaultTariff request.</param>
        /// <param name="Description">An optional error description.</param>
        public static SetDefaultTariffResponse Failed(SetDefaultTariffRequest  Request,
                                                      String?                  Description   = null)

            => new (Request,
                    TariffSetStatus.Rejected,
                    Result:  Result.Server(Description));


        /// <summary>
        /// The SetDefaultTariff failed because of an exception.
        /// </summary>
        /// <param name="Request">The SetDefaultTariff request.</param>
        /// <param name="Exception">The exception.</param>
        public static SetDefaultTariffResponse ExceptionOccurred(SetDefaultTariffRequest  Request,
                                                                 Exception                Exception)

            => new (Request,
                    TariffSetStatus.Rejected,
                    Result:  Result.FromException(Exception));

        #endregion


        #region Operator overloading

        /// <summary>
        /// Compares two SetDefaultTariff responses for equality.
        /// </summary>
        /// <param name="SetDefaultTariffResponse1">A SetDefaultTariff response.</param>
        /// <param name="SetDefaultTariffResponse2">Another SetDefaultTariff response.</param>
        public static Boolean operator == (SetDefaultTariffResponse? SetDefaultTariffResponse1,
                                           SetDefaultTariffResponse? SetDefaultTariffResponse2)

            => ReferenceEquals(SetDefaultTariffResponse1, SetDefaultTariffResponse2) ||
               (SetDefaultTariffResponse1 is not null && SetDefaultTariffResponse2 is not null && SetDefaultTariffResponse1.Equals(SetDefaultTariffResponse2));

        /// <summary>
        /// Compares two SetDefaultTariff responses for inequality.
        /// </summary>
        /// <param name="SetDefaultTariffResponse1">A SetDefaultTariff response.</param>
        /// <param name="SetDefaultTariffResponse2">Another SetDefaultTariff response.</param>
        public static Boolean operator != (SetDefaultTariffResponse? SetDefaultTariffResponse1,
                                           SetDefaultTariffResponse? SetDefaultTariffResponse2)

            => !(SetDefaultTariffResponse1 == SetDefaultTariffResponse2);

        #endregion

        #region IEquatable<SetDefaultTariffResponse> Members

        /// <summary>
        /// Compares two SetDefaultTariff responses for equality.
        /// </summary>
        /// <param name="Object">A SetDefaultTariff response to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is SetDefaultTariffResponse response &&
                   Equals(response);

        /// <summary>
        /// Compares two SetDefaultTariff responses for equality.
        /// </summary>
        /// <param name="SetDefaultTariffResponse">A SetDefaultTariff response to compare with.</param>
        public override Boolean Equals(SetDefaultTariffResponse? SetDefaultTariffResponse)

            => SetDefaultTariffResponse is not null &&

               Status.Equals(SetDefaultTariffResponse.Status) &&

             ((StatusInfo is     null && SetDefaultTariffResponse.StatusInfo is     null) ||
               StatusInfo is not null && SetDefaultTariffResponse.StatusInfo is not null && StatusInfo.Equals(SetDefaultTariffResponse.StatusInfo)) &&

               base.GenericEquals(SetDefaultTariffResponse);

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

            => Status.ToString() + (StatusInfo?.ReasonCode is String reasonCode ? $" ({reasonCode})" : "");

        #endregion

    }

}
