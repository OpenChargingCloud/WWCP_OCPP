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
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The GetKeyDictionary response.
    /// </summary>
    public class GetKeyDictionaryResponse : AResponse<GetKeyDictionaryRequest,
                                                      GetKeyDictionaryResponse>,
                                            IResponse<Result>
    {

        #region Data

        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/cs/getKeyDictionaryResponse");

        #endregion

        #region Properties

        public JSONLDContext       Context     => DefaultJSONLDContext;

        [Mandatory]
        public GenericStatus       Status      { get; }

        /// <summary>
        /// The requested CBOR key dictionary, when found.
        /// </summary>
        [Optional]
        public CBORKeyDictionary?  Dictionary  { get; }

        [Optional]
        public StatusInfo?         StatusInfo  { get; }

        #endregion

        #region Constructor(s)

        public GetKeyDictionaryResponse(GetKeyDictionaryRequest  Request,
                                        GenericStatus            Status,
                                        CBORKeyDictionary?       Dictionary            = null,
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

            this.Status      = Status;
            this.Dictionary  = Dictionary;
            this.StatusInfo  = StatusInfo;

            unchecked
            {
                hashCode = this.Status.GetHashCode() * 7 ^
                           (this.Dictionary?.GetHashCode() ?? 0) * 5 ^
                           (this.StatusInfo?.GetHashCode() ?? 0) * 3 ^
                            base.            GetHashCode();
            }

        }

        #endregion


        #region (static) TryParse(Request, JSON, ...) / ToJSON(...)

        public static Boolean TryParse(GetKeyDictionaryRequest                                 Request,
                                       JObject                                                 JSON,
                                       SourceRouting                                           Destination,
                                       NetworkPath                                             NetworkPath,
                                       [NotNullWhen(true)]  out GetKeyDictionaryResponse?      GetKeyDictionaryResponse,
                                       [NotNullWhen(false)] out String?                        ErrorResponse,
                                       DateTimeOffset?                                         ResponseTimestamp                     = null,
                                       CustomJObjectParserDelegate<GetKeyDictionaryResponse>?  CustomGetKeyDictionaryResponseParser  = null)
        {

            try
            {

                GetKeyDictionaryResponse = null;

                if (!JSON.ParseMandatory("status", "generic status", GenericStatus.TryParse, out GenericStatus status, out ErrorResponse))
                    return false;

                CBORKeyDictionary? dictionary = null;

                if (JSON["keys"] is JToken keysToken && keysToken.Type != JTokenType.Null)
                {
                    if (!CBORKeyDictionary.TryParse(JSON, out dictionary, out ErrorResponse))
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

                GetKeyDictionaryResponse = new GetKeyDictionaryResponse(
                                               Request,
                                               status,
                                               dictionary,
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

                if (CustomGetKeyDictionaryResponseParser is not null)
                    GetKeyDictionaryResponse = CustomGetKeyDictionaryResponseParser(JSON, GetKeyDictionaryResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                GetKeyDictionaryResponse = null;
                ErrorResponse            = "The given JSON representation of a GetKeyDictionary response is invalid: " + e.Message;
                return false;
            }

        }

        public JObject ToJSON(CustomJObjectSerializerDelegate<GetKeyDictionaryResponse>?  CustomGetKeyDictionaryResponseSerializer  = null,
                              CustomJObjectSerializerDelegate<Signature>?                 CustomSignatureSerializer                 = null,
                              CustomJObjectSerializerDelegate<CustomData>?                CustomCustomDataSerializer                = null)
        {

            var json = JSONObject.Create(

                           new JProperty("status", Status.ToString()),

                           Dictionary is not null
                               ? new JProperty("dictionaryId",  Dictionary.Id)
                               : null,

                           Dictionary is not null
                               ? new JProperty("keys",          Dictionary.KeysToJSON())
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

            return CustomGetKeyDictionaryResponseSerializer is not null
                       ? CustomGetKeyDictionaryResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ...) / ToCBOR(...)

        public static Boolean TryParseCBOR(GetKeyDictionaryRequest                             Request,
                                           CBORValue                                           CBOR,
                                           SourceRouting                                       Destination,
                                           NetworkPath                                         NetworkPath,
                                           [NotNullWhen(true)]  out GetKeyDictionaryResponse?  GetKeyDictionaryResponse,
                                           [NotNullWhen(false)] out String?                    ErrorResponse,
                                           DateTimeOffset?                                     ResponseTimestamp                     = null,
                                           CustomCBORParserDelegate<GetKeyDictionaryResponse>? CustomGetKeyDictionaryResponseParser  = null)
        {

            try
            {

                GetKeyDictionaryResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a GetKeyDictionary response is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("status", "generic status", out var statusText, out ErrorResponse) ||
                    !GenericStatus.TryParse(statusText, out GenericStatus status))
                {
                    ErrorResponse ??= $"Invalid status '{statusText}'!";
                    return false;
                }

                CBORKeyDictionary? dictionary = null;

                if (CBOR.TryGetValue(CBORValue.FromText("keys"), out var keysValue) && keysValue.Kind != CBORValueKind.Null)
                {
                    if (!CBORKeyDictionary.TryParse(CBOR, out dictionary, out ErrorResponse))
                        return false;
                }

                CBOR.ParseOptional("statusInfo", "status info", OCPPv2_1.StatusInfo.TryParseCBOR, out StatusInfo? statusInfo, out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalList<Signature>("signatures", "cryptographic signatures", OCPPCBORExtensions.TryParseSignature, out var signatures, out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("customData", "custom data", OCPPCBORExtensions.TryParseCustomData, out CustomData? customData, out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                GetKeyDictionaryResponse = new GetKeyDictionaryResponse(
                                               Request,
                                               status,
                                               dictionary,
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

                if (CustomGetKeyDictionaryResponseParser is not null)
                    GetKeyDictionaryResponse = CustomGetKeyDictionaryResponseParser(CBOR, GetKeyDictionaryResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                GetKeyDictionaryResponse = null;
                ErrorResponse            = "The given CBOR representation of a GetKeyDictionary response is invalid: " + e.Message;
                return false;
            }

        }

        public CBORValue ToCBOR(CustomCBORSerializerDelegate<GetKeyDictionaryResponse>? CustomGetKeyDictionaryResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("status",        CBORValue.FromText(Status.ToString())),
                           ("dictionaryId",  Dictionary is not null ? (CBORValue?) CBORValue.FromText(Dictionary.Id) : null),
                           ("keys",          Dictionary is not null ? (CBORValue?) Dictionary.KeysToCBOR()             : null),
                           ("statusInfo",    StatusInfo?.ToCBOR()),
                           ("signatures",    OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",    CustomData?.ToCBOR())
                       );

            return CustomGetKeyDictionaryResponseSerializer is not null
                       ? CustomGetKeyDictionaryResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion

        #region Static factory methods

        public static GetKeyDictionaryResponse Accepted(GetKeyDictionaryRequest Request, CBORKeyDictionary Dictionary)
            => new (Request, GenericStatus.Accepted, Dictionary);

        public static GetKeyDictionaryResponse Rejected(GetKeyDictionaryRequest Request, String ReasonCode, String? AdditionalInfo = null)
            => new (Request, GenericStatus.Rejected, null, new StatusInfo(ReasonCode, AdditionalInfo));

        public static GetKeyDictionaryResponse SignatureError(GetKeyDictionaryRequest Request, String ErrorDescription)
            => new (Request, GenericStatus.Rejected, Result: Result.SignatureError(ErrorDescription));

        public static GetKeyDictionaryResponse Failed(GetKeyDictionaryRequest Request, Result? Result = null)
            => new (Request, GenericStatus.Rejected, Result: Result ?? Result.Server());

        #endregion

        #region Equals / GetHashCode

        public override Boolean Equals(GetKeyDictionaryResponse? Other)

            => Other is not null &&
               Status.Equals(Other.Status) &&
               ((Dictionary is null && Other.Dictionary is null) || (Dictionary is not null && Dictionary.Equals(Other.Dictionary))) &&
               ((StatusInfo is null && Other.StatusInfo is null) || (StatusInfo is not null && Other.StatusInfo is not null && StatusInfo.Equals(Other.StatusInfo))) &&
               base.GenericEquals(Other);

        private readonly Int32 hashCode;

        public override Int32 GetHashCode()
            => hashCode;

        #endregion

    }

}
