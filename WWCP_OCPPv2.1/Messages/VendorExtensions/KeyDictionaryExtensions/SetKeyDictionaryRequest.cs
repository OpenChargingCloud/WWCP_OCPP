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

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// The SetKeyDictionary request: installs a hop-by-hop CBOR map-key dictionary
    /// (identified by the SHA-256 hash of its deterministic CBOR representation),
    /// activates a cached dictionary by its SHA-256 id, or deactivates key compaction
    /// on the connection when both <see cref="Keys"/> and <see cref="DictionaryId"/>
    /// are omitted (white paper "OCPP over CBOR and Metrological CBOR (mCBOR)").
    /// </summary>
    public class SetKeyDictionaryRequest : ARequest<SetKeyDictionaryRequest>,
                                           IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/setKeyDictionaryRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext                          Context         => DefaultJSONLDContext;

        /// <summary>
        /// Optional key map (<c>{ uint =&gt; tstr }</c>) to install. Its id is always
        /// the SHA-256 hash of the deterministic CBOR encoding of this map.
        /// </summary>
        [Optional]
        public IReadOnlyDictionary<UInt64, String>?   Keys            { get; }

        /// <summary>
        /// Optional SHA-256 dictionary id. When <see cref="Keys"/> is omitted,
        /// activates the already-cached dictionary with this id (or deactivates
        /// compaction when both are omitted). When <see cref="Keys"/> is present,
        /// verifies that the computed SHA-256 matches this id.
        /// </summary>
        [Optional]
        public String?                                DictionaryId    { get; }

        /// <summary>
        /// Whether to activate the installed dictionary immediately on this connection
        /// (default true). Set false to pre-stage/cache a dictionary without activating it.
        /// </summary>
        [Optional]
        public Boolean?                               Activate        { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new SetKeyDictionary request.
        /// </summary>
        public SetKeyDictionaryRequest(SourceRouting                         Destination,
                                       IReadOnlyDictionary<UInt64, String>?  Keys                  = null,
                                       String?                               DictionaryId          = null,
                                       Boolean?                              Activate              = null,

                                       IEnumerable<KeyPair>?                 SignKeys              = null,
                                       IEnumerable<SignInfo>?                SignInfos             = null,
                                       IEnumerable<Signature>?               Signatures            = null,

                                       CustomData?                           CustomData            = null,

                                       Request_Id?                           RequestId             = null,
                                       DateTimeOffset?                       RequestTimestamp      = null,
                                       TimeSpan?                             RequestTimeout        = null,
                                       EventTracking_Id?                     EventTrackingId       = null,
                                       NetworkPath?                          NetworkPath           = null,
                                       SerializationFormats?                 SerializationFormat   = null,
                                       CancellationToken                     CancellationToken     = default)

            : base(Destination,
                   nameof(SetKeyDictionaryRequest)[..^7],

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

            this.Keys          = Keys is not null ? new Dictionary<UInt64, String>(Keys) : null;
            this.DictionaryId  = String.IsNullOrWhiteSpace(DictionaryId) ? null : DictionaryId.Trim();
            this.Activate      = Activate;

            unchecked
            {
                hashCode = (this.DictionaryId?.GetHashCode() ?? 0) * 5 ^
                           (this.Activate?.    GetHashCode() ?? 0) * 3 ^
                           (this.Keys?.        Count.GetHashCode() ?? 0) ^
                            base.              GetHashCode();
            }

        }

        #endregion


        #region (static) TryParse(JSON, ...) / ToJSON(...)

        public static Boolean TryParse(JObject                                                   JSON,
                                       Request_Id                                                RequestId,
                                       SourceRouting                                             Destination,
                                       NetworkPath                                               NetworkPath,
                                       [NotNullWhen(true)]  out SetKeyDictionaryRequest?         SetKeyDictionaryRequest,
                                       [NotNullWhen(false)] out String?                          ErrorResponse,
                                       DateTimeOffset?                                           RequestTimestamp                     = null,
                                       TimeSpan?                                                 RequestTimeout                       = null,
                                       EventTracking_Id?                                         EventTrackingId                      = null,
                                       CustomJObjectParserDelegate<SetKeyDictionaryRequest>?     CustomSetKeyDictionaryRequestParser  = null)
        {

            try
            {

                SetKeyDictionaryRequest = null;

                IReadOnlyDictionary<UInt64, String>? keys = null;

                if (JSON["keys"] is JToken keysToken && keysToken.Type != JTokenType.Null)
                {
                    if (keysToken is not JObject keysObject)
                    {
                        ErrorResponse = "'keys' must be a JSON object!";
                        return false;
                    }

                    if (!CBORKeyDictionary.TryParseKeys(keysObject, out var parsedDict, out ErrorResponse))
                        return false;

                    keys = parsedDict.IdToKey;
                }

                if (JSON.ParseOptional("dictionaryId", "dictionary id", out String? dictionaryId, out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                if (JSON.ParseOptional("activate", "activate flag", out Boolean? activate, out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                if (JSON.ParseOptionalHashSet("signatures", "cryptographic signatures", Signature.TryParse, out HashSet<Signature> signatures, out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                if (JSON.ParseOptionalJSONMayBeNull("customData", "custom data", WWCP.CustomData.TryParse, out CustomData? customData, out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                SetKeyDictionaryRequest = new SetKeyDictionaryRequest(
                                              Destination,
                                              keys,
                                              dictionaryId,
                                              activate,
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

                if (CustomSetKeyDictionaryRequestParser is not null)
                    SetKeyDictionaryRequest = CustomSetKeyDictionaryRequestParser(JSON, SetKeyDictionaryRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SetKeyDictionaryRequest = null;
                ErrorResponse           = "The given JSON representation of a SetKeyDictionary request is invalid: " + e.Message;
                return false;
            }

        }

        public JObject ToJSON(CustomJObjectSerializerDelegate<SetKeyDictionaryRequest>?  CustomSetKeyDictionaryRequestSerializer  = null,
                              CustomJObjectSerializerDelegate<Signature>?                CustomSignatureSerializer                = null,
                              CustomJObjectSerializerDelegate<CustomData>?               CustomCustomDataSerializer               = null)
        {

            var json = JSONObject.Create(

                           Keys is not null
                               ? new JProperty("keys",          CBORKeyDictionary.KeysToJSON(Keys))
                               : null,

                           DictionaryId is not null
                               ? new JProperty("dictionaryId",  DictionaryId)
                               : null,

                           Activate.HasValue
                               ? new JProperty("activate",      Activate.Value)
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",    new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer, CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",    CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomSetKeyDictionaryRequestSerializer is not null
                       ? CustomSetKeyDictionaryRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ...) / ToCBOR(...)

        public static Boolean TryParseCBOR(CBORValue                                             CBOR,
                                           Request_Id                                            RequestId,
                                           SourceRouting                                         Destination,
                                           NetworkPath                                           NetworkPath,
                                           [NotNullWhen(true)]  out SetKeyDictionaryRequest?     SetKeyDictionaryRequest,
                                           [NotNullWhen(false)] out String?                      ErrorResponse,
                                           DateTimeOffset?                                       RequestTimestamp                     = null,
                                           TimeSpan?                                             RequestTimeout                       = null,
                                           EventTracking_Id?                                     EventTrackingId                      = null,
                                           CustomCBORParserDelegate<SetKeyDictionaryRequest>?    CustomSetKeyDictionaryRequestParser  = null)
        {

            try
            {

                SetKeyDictionaryRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a SetKeyDictionary request is not a map!";
                    return false;
                }

                IReadOnlyDictionary<UInt64, String>? keys = null;

                if (CBOR.TryGetValue(CBORValue.FromText("keys"), out var keysValue) && keysValue.Kind != CBORValueKind.Null)
                {
                    if (!CBORKeyDictionary.TryParseKeys(keysValue, out var parsedDict, out ErrorResponse))
                        return false;

                    keys = parsedDict.IdToKey;
                }

                CBOR.ParseOptionalText("dictionaryId", "dictionary id", out var dictionaryId, out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalBoolean("activate", "activate flag", out var activate, out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalList<Signature>("signatures", "cryptographic signatures", OCPPCBORExtensions.TryParseSignature, out var signatures, out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("customData", "custom data", OCPPCBORExtensions.TryParseCustomData, out CustomData? customData, out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                SetKeyDictionaryRequest = new SetKeyDictionaryRequest(
                                              Destination,
                                              keys,
                                              dictionaryId,
                                              activate,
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

                if (CustomSetKeyDictionaryRequestParser is not null)
                    SetKeyDictionaryRequest = CustomSetKeyDictionaryRequestParser(CBOR, SetKeyDictionaryRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SetKeyDictionaryRequest = null;
                ErrorResponse           = "The given CBOR representation of a SetKeyDictionary request is invalid: " + e.Message;
                return false;
            }

        }

        public CBORValue ToCBOR(CustomCBORSerializerDelegate<SetKeyDictionaryRequest>? CustomSetKeyDictionaryRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("keys",          Keys is not null ? (CBORValue?) CBORKeyDictionary.KeysToCBOR(Keys) : null),
                           ("dictionaryId",  OCPPCBORExtensions.Text(DictionaryId)),
                           ("activate",      OCPPCBORExtensions.Flag(Activate)),
                           ("signatures",    OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",    CustomData?.ToCBOR())
                       );

            return CustomSetKeyDictionaryRequestSerializer is not null
                       ? CustomSetKeyDictionaryRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion

        #region Equals / GetHashCode

        public override Boolean Equals(SetKeyDictionaryRequest? Other)

            => Other is not null &&
               String.Equals(DictionaryId, Other.DictionaryId, StringComparison.Ordinal) &&
               Activate == Other.Activate &&
               (Keys is null && Other.Keys is null ||
                Keys is not null && Other.Keys is not null && Keys.Count == Other.Keys.Count && Keys.All(kv => Other.Keys.TryGetValue(kv.Key, out var v) && v == kv.Value)) &&
               base.GenericEquals(Other);

        private readonly Int32 hashCode;

        public override Int32 GetHashCode()
            => hashCode;

        #endregion

    }

}
