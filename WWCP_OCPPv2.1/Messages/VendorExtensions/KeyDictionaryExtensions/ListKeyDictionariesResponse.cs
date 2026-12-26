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
    /// The ListKeyDictionaries response: lists the SHA-256 identifiers and live usage
    /// metadata of every CBOR key dictionary cached on the node.
    /// </summary>
    public class ListKeyDictionariesResponse : AResponse<ListKeyDictionariesRequest,
                                                         ListKeyDictionariesResponse>,
                                               IResponse<Result>
    {

        #region Data

        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/cs/listKeyDictionariesResponse");

        #endregion

        #region Properties

        public JSONLDContext                      Context             => DefaultJSONLDContext;

        /// <summary>
        /// SHA-256 id of the dictionary currently active on this connection, or null
        /// when canonical text keys are used.
        /// </summary>
        [Optional]
        public String?                            ActiveDictionaryId  { get; }

        /// <summary>
        /// Metadata and live usage statistics for every cached dictionary on this node.
        /// </summary>
        [Mandatory]
        public IEnumerable<CBORKeyDictionaryInfo> Dictionaries        { get; }

        #endregion

        #region Constructor(s)

        public ListKeyDictionariesResponse(ListKeyDictionariesRequest          Request,
                                           IEnumerable<CBORKeyDictionaryInfo>  Dictionaries,
                                           String?                             ActiveDictionaryId    = null,

                                           Result?                             Result                = null,
                                           DateTimeOffset?                     ResponseTimestamp     = null,

                                           SourceRouting?                      Destination           = null,
                                           NetworkPath?                        NetworkPath           = null,

                                           IEnumerable<KeyPair>?               SignKeys              = null,
                                           IEnumerable<SignInfo>?              SignInfos             = null,
                                           IEnumerable<Signature>?             Signatures            = null,

                                           CustomData?                         CustomData            = null,

                                           SerializationFormats?               SerializationFormat   = null,
                                           CancellationToken                   CancellationToken     = default)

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

            this.ActiveDictionaryId  = String.IsNullOrWhiteSpace(ActiveDictionaryId) ? null : ActiveDictionaryId.Trim();
            this.Dictionaries        = Dictionaries.ToArray();

            unchecked
            {
                hashCode = (this.ActiveDictionaryId?.GetHashCode() ?? 0) * 5 ^
                            this.Dictionaries.CalcHashCode() * 3 ^
                            base.GetHashCode();
            }

        }

        #endregion


        #region (static) TryParse(Request, JSON, ...) / ToJSON(...)

        public static Boolean TryParse(ListKeyDictionariesRequest                                 Request,
                                       JObject                                                    JSON,
                                       SourceRouting                                              Destination,
                                       NetworkPath                                                NetworkPath,
                                       [NotNullWhen(true)]  out ListKeyDictionariesResponse?      ListKeyDictionariesResponse,
                                       [NotNullWhen(false)] out String?                           ErrorResponse,
                                       DateTimeOffset?                                            ResponseTimestamp                        = null,
                                       CustomJObjectParserDelegate<ListKeyDictionariesResponse>?  CustomListKeyDictionariesResponseParser  = null)
        {

            try
            {

                ListKeyDictionariesResponse = null;

                if (JSON.ParseOptional("activeDictionaryId", "active dictionary id", out String? activeDictionaryId, out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                if (!JSON.ParseMandatoryJSON("dictionaries", "key dictionaries", CBORKeyDictionaryInfo.TryParse, out IEnumerable<CBORKeyDictionaryInfo> dictionaries, out ErrorResponse))
                    return false;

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

                ListKeyDictionariesResponse = new ListKeyDictionariesResponse(
                                                  Request,
                                                  dictionaries,
                                                  activeDictionaryId,
                                                  null,
                                                  ResponseTimestamp,
                                                  Destination,
                                                  NetworkPath,
                                                  null,
                                                  null,
                                                  signatures,
                                                  customData
                                              );

                if (CustomListKeyDictionariesResponseParser is not null)
                    ListKeyDictionariesResponse = CustomListKeyDictionariesResponseParser(JSON, ListKeyDictionariesResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ListKeyDictionariesResponse = null;
                ErrorResponse               = "The given JSON representation of a ListKeyDictionaries response is invalid: " + e.Message;
                return false;
            }

        }

        public JObject ToJSON(CustomJObjectSerializerDelegate<ListKeyDictionariesResponse>?  CustomListKeyDictionariesResponseSerializer  = null,
                              CustomJObjectSerializerDelegate<Signature>?                    CustomSignatureSerializer                    = null,
                              CustomJObjectSerializerDelegate<CustomData>?                   CustomCustomDataSerializer                   = null)
        {

            var json = JSONObject.Create(

                           ActiveDictionaryId is not null
                               ? new JProperty("activeDictionaryId",  ActiveDictionaryId)
                               : null,

                           new JProperty("dictionaries",  new JArray(Dictionaries.Select(d => d.ToJSON()))),

                           Signatures.Any()
                               ? new JProperty("signatures",    new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer, CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",    CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomListKeyDictionariesResponseSerializer is not null
                       ? CustomListKeyDictionariesResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ...) / ToCBOR(...)

        public static Boolean TryParseCBOR(ListKeyDictionariesRequest                             Request,
                                           CBORValue                                              CBOR,
                                           SourceRouting                                          Destination,
                                           NetworkPath                                            NetworkPath,
                                           [NotNullWhen(true)]  out ListKeyDictionariesResponse?  ListKeyDictionariesResponse,
                                           [NotNullWhen(false)] out String?                       ErrorResponse,
                                           DateTimeOffset?                                        ResponseTimestamp                        = null,
                                           CustomCBORParserDelegate<ListKeyDictionariesResponse>? CustomListKeyDictionariesResponseParser  = null)
        {

            try
            {

                ListKeyDictionariesResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a ListKeyDictionaries response is not a map!";
                    return false;
                }

                CBOR.ParseOptionalText("activeDictionaryId", "active dictionary id", out var activeDictionaryId, out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                if (!CBOR.ParseMandatoryList<CBORKeyDictionaryInfo>("dictionaries", "key dictionaries", CBORKeyDictionaryInfo.TryParseCBOR, out var dictionaries, out ErrorResponse))
                    return false;

                CBOR.ParseOptionalList<Signature>("signatures", "cryptographic signatures", OCPPCBORExtensions.TryParseSignature, out var signatures, out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("customData", "custom data", OCPPCBORExtensions.TryParseCustomData, out CustomData? customData, out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                ListKeyDictionariesResponse = new ListKeyDictionariesResponse(
                                                  Request,
                                                  dictionaries,
                                                  activeDictionaryId,
                                                  null,
                                                  ResponseTimestamp,
                                                  Destination,
                                                  NetworkPath,
                                                  null,
                                                  null,
                                                  signatures,
                                                  customData
                                              );

                if (CustomListKeyDictionariesResponseParser is not null)
                    ListKeyDictionariesResponse = CustomListKeyDictionariesResponseParser(CBOR, ListKeyDictionariesResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ListKeyDictionariesResponse = null;
                ErrorResponse               = "The given CBOR representation of a ListKeyDictionaries response is invalid: " + e.Message;
                return false;
            }

        }

        public CBORValue ToCBOR(CustomCBORSerializerDelegate<ListKeyDictionariesResponse>? CustomListKeyDictionariesResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("activeDictionaryId",  OCPPCBORExtensions.Text(ActiveDictionaryId)),
                           ("dictionaries",        CBORValue.FromArray(Dictionaries.Select(d => d.ToCBOR()))),
                           ("signatures",          OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",          CustomData?.ToCBOR())
                       );

            return CustomListKeyDictionariesResponseSerializer is not null
                       ? CustomListKeyDictionariesResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion

        #region Static factory methods

        public static ListKeyDictionariesResponse SignatureError(ListKeyDictionariesRequest Request, String ErrorDescription)
            => new (Request, [], Result: Result.SignatureError(ErrorDescription));

        public static ListKeyDictionariesResponse Failed(ListKeyDictionariesRequest Request, Result? Result = null)
            => new (Request, [], Result: Result ?? Result.Server());

        #endregion

        #region Equals / GetHashCode

        public override Boolean Equals(ListKeyDictionariesResponse? Other)

            => Other is not null &&
               String.Equals(ActiveDictionaryId, Other.ActiveDictionaryId, StringComparison.Ordinal) &&
               Dictionaries.SequenceEqual(Other.Dictionaries) &&
               base.GenericEquals(Other);

        private readonly Int32 hashCode;

        public override Int32 GetHashCode()
            => hashCode;

        #endregion

    }

}
