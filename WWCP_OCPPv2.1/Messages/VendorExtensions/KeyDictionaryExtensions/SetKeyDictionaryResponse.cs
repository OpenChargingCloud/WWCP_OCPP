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
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The SetKeyDictionary response.
    /// </summary>
    public class SetKeyDictionaryResponse : AResponse<SetKeyDictionaryRequest,
                                                      SetKeyDictionaryResponse>,
                                            IResponse<Result>
    {

        #region Data

        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/cs/setKeyDictionaryResponse");

        #endregion

        #region Properties

        public JSONLDContext   Context         => DefaultJSONLDContext;

        [Mandatory]
        public GenericStatus   Status          { get; }

        /// <summary>
        /// The SHA-256 id of the installed/activated CBOR key dictionary (null when deactivated).
        /// </summary>
        [Optional]
        public String?         DictionaryId    { get; }

        [Optional]
        public StatusInfo?     StatusInfo      { get; }

        #endregion

        #region Constructor(s)

        public SetKeyDictionaryResponse(SetKeyDictionaryRequest  Request,
                                        GenericStatus            Status,
                                        String?                  DictionaryId          = null,
                                        StatusInfo?              StatusInfo            = null,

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

            this.Status        = Status;
            this.DictionaryId  = String.IsNullOrWhiteSpace(DictionaryId) ? null : DictionaryId.Trim();
            this.StatusInfo    = StatusInfo;

            unchecked
            {
                hashCode = this.Status.GetHashCode() * 7 ^
                           (this.DictionaryId?.GetHashCode() ?? 0) * 5 ^
                           (this.StatusInfo?.  GetHashCode() ?? 0) * 3 ^
                            base.              GetHashCode();
            }

        }

        #endregion


        #region (static) TryParse(Request, JSON, ...) / ToJSON(...)

        public static Boolean TryParse(SetKeyDictionaryRequest                                 Request,
                                       JObject                                                 JSON,
                                       SourceRouting                                           Destination,
                                       NetworkPath                                             NetworkPath,
                                       [NotNullWhen(true)]  out SetKeyDictionaryResponse?      SetKeyDictionaryResponse,
                                       [NotNullWhen(false)] out String?                        ErrorResponse,
                                       DateTimeOffset?                                         ResponseTimestamp                     = null,
                                       CustomJObjectParserDelegate<SetKeyDictionaryResponse>?  CustomSetKeyDictionaryResponseParser  = null)
        {

            try
            {

                SetKeyDictionaryResponse = null;

                if (!JSON.ParseMandatory("status", "generic status", GenericStatus.TryParse, out GenericStatus status, out ErrorResponse))
                    return false;

                if (JSON.ParseOptional("dictionaryId", "dictionary id", out String? dictionaryId, out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                if (JSON.ParseOptionalJSON("statusInfo", "status info", OCPPv2_1.StatusInfo.TryParse, out StatusInfo? statusInfo, out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                if (JSON.ParseOptionalHashSet("signatures", "cryptographic signatures", Signature.TryParse, out HashSet<Signature> signatures, out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                if (JSON.ParseOptionalJSON("customData", "custom data", WWCP.CustomData.TryParse, out CustomData? customData, out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                SetKeyDictionaryResponse = new SetKeyDictionaryResponse(
                                               Request,
                                               status,
                                               dictionaryId,
                                               statusInfo,
                                               null,
                                               ResponseTimestamp,
                                               Destination,
                                               NetworkPath,
                                               null,
                                               null,
                                               signatures,
                                               customData
                                           );

                if (CustomSetKeyDictionaryResponseParser is not null)
                    SetKeyDictionaryResponse = CustomSetKeyDictionaryResponseParser(JSON, SetKeyDictionaryResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SetKeyDictionaryResponse = null;
                ErrorResponse            = "The given JSON representation of a SetKeyDictionary response is invalid: " + e.Message;
                return false;
            }

        }

        public JObject ToJSON(CustomJObjectSerializerDelegate<SetKeyDictionaryResponse>?  CustomSetKeyDictionaryResponseSerializer  = null,
                              CustomJObjectSerializerDelegate<Signature>?                 CustomSignatureSerializer                 = null,
                              CustomJObjectSerializerDelegate<CustomData>?                CustomCustomDataSerializer                = null)
        {

            var json = JSONObject.Create(

                           new JProperty("status", Status.ToString()),

                           DictionaryId is not null
                               ? new JProperty("dictionaryId",  DictionaryId)
                               : null,

                           StatusInfo is not null
                               ? new JProperty("statusInfo",    StatusInfo.ToJSON())
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",    new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer, CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",    CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomSetKeyDictionaryResponseSerializer is not null
                       ? CustomSetKeyDictionaryResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ...) / ToCBOR(...)

        public static Boolean TryParseCBOR(SetKeyDictionaryRequest                             Request,
                                           CBORValue                                           CBOR,
                                           SourceRouting                                       Destination,
                                           NetworkPath                                         NetworkPath,
                                           [NotNullWhen(true)]  out SetKeyDictionaryResponse?  SetKeyDictionaryResponse,
                                           [NotNullWhen(false)] out String?                    ErrorResponse,
                                           DateTimeOffset?                                     ResponseTimestamp                     = null,
                                           CustomCBORParserDelegate<SetKeyDictionaryResponse>? CustomSetKeyDictionaryResponseParser  = null)
        {

            try
            {

                SetKeyDictionaryResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a SetKeyDictionary response is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("status", "generic status", out var statusText, out ErrorResponse) ||
                    !GenericStatus.TryParse(statusText, out GenericStatus status))
                {
                    ErrorResponse ??= $"Invalid status '{statusText}'!";
                    return false;
                }

                CBOR.ParseOptionalText("dictionaryId", "dictionary id", out var dictionaryId, out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("statusInfo", "status info", OCPPv2_1.StatusInfo.TryParseCBOR, out StatusInfo? statusInfo, out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalList<Signature>("signatures", "cryptographic signatures", OCPPCBORExtensions.TryParseSignature, out var signatures, out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("customData", "custom data", OCPPCBORExtensions.TryParseCustomData, out CustomData? customData, out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                SetKeyDictionaryResponse = new SetKeyDictionaryResponse(
                                               Request,
                                               status,
                                               dictionaryId,
                                               statusInfo,
                                               null,
                                               ResponseTimestamp,
                                               Destination,
                                               NetworkPath,
                                               null,
                                               null,
                                               signatures,
                                               customData
                                           );

                if (CustomSetKeyDictionaryResponseParser is not null)
                    SetKeyDictionaryResponse = CustomSetKeyDictionaryResponseParser(CBOR, SetKeyDictionaryResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SetKeyDictionaryResponse = null;
                ErrorResponse            = "The given CBOR representation of a SetKeyDictionary response is invalid: " + e.Message;
                return false;
            }

        }

        public CBORValue ToCBOR(CustomCBORSerializerDelegate<SetKeyDictionaryResponse>? CustomSetKeyDictionaryResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("status",        CBORValue.FromText(Status.ToString())),
                           ("dictionaryId",  OCPPCBORExtensions.Text(DictionaryId)),
                           ("statusInfo",    StatusInfo?.ToCBOR()),
                           ("signatures",    OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",    CustomData?.ToCBOR())
                       );

            return CustomSetKeyDictionaryResponseSerializer is not null
                       ? CustomSetKeyDictionaryResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion

        #region Static factory methods

        public static SetKeyDictionaryResponse Accepted(SetKeyDictionaryRequest Request, String? DictionaryId = null)
            => new (Request, GenericStatus.Accepted, DictionaryId);

        public static SetKeyDictionaryResponse Rejected(SetKeyDictionaryRequest Request, String ReasonCode, String? AdditionalInfo = null)
            => new (Request, GenericStatus.Rejected, null, new StatusInfo(ReasonCode, AdditionalInfo));

        public static SetKeyDictionaryResponse SignatureError(SetKeyDictionaryRequest Request, String ErrorDescription)
            => new (Request, GenericStatus.Rejected, Result: Result.SignatureError(ErrorDescription));

        public static SetKeyDictionaryResponse Failed(SetKeyDictionaryRequest Request, Result? Result = null)
            => new (Request, GenericStatus.Rejected, Result: Result ?? Result.Server());

        #endregion

        #region Equals / GetHashCode

        public override Boolean Equals(SetKeyDictionaryResponse? Other)

            => Other is not null &&
               Status.Equals(Other.Status) &&
               String.Equals(DictionaryId, Other.DictionaryId, StringComparison.Ordinal) &&
               ((StatusInfo is null && Other.StatusInfo is null) || (StatusInfo is not null && Other.StatusInfo is not null && StatusInfo.Equals(Other.StatusInfo))) &&
               base.GenericEquals(Other);

        private readonly Int32 hashCode;

        public override Int32 GetHashCode()
            => hashCode;

        #endregion

    }

}
