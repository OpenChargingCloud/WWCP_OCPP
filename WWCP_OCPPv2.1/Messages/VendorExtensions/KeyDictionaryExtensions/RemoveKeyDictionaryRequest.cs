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

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// The RemoveKeyDictionary request: removes a cached CBOR key dictionary by its
    /// SHA-256 identifier (and deactivates it on the requesting connection if active).
    /// </summary>
    public class RemoveKeyDictionaryRequest : ARequest<RemoveKeyDictionaryRequest>,
                                              IRequest
    {

        #region Data

        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/removeKeyDictionaryRequest");

        #endregion

        #region Properties

        public JSONLDContext  Context       => DefaultJSONLDContext;

        /// <summary>
        /// SHA-256 identifier of the CBOR key dictionary to remove.
        /// </summary>
        [Mandatory]
        public String         DictionaryId  { get; }

        #endregion

        #region Constructor(s)

        public RemoveKeyDictionaryRequest(SourceRouting            Destination,
                                          String                   DictionaryId,

                                          IEnumerable<KeyPair>?    SignKeys              = null,
                                          IEnumerable<SignInfo>?   SignInfos             = null,
                                          IEnumerable<Signature>?  Signatures            = null,

                                          CustomData?              CustomData            = null,

                                          Request_Id?              RequestId             = null,
                                          DateTimeOffset?          RequestTimestamp      = null,
                                          TimeSpan?                RequestTimeout        = null,
                                          EventTracking_Id?        EventTrackingId       = null,
                                          NetworkPath?             NetworkPath           = null,
                                          SerializationFormats?    SerializationFormat   = null,
                                          CancellationToken        CancellationToken     = default)

            : base(Destination,
                   nameof(RemoveKeyDictionaryRequest)[..^7],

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

            this.DictionaryId = DictionaryId?.Trim() ?? throw new ArgumentNullException(nameof(DictionaryId));

            unchecked
            {
                hashCode = this.DictionaryId.GetHashCode() * 3 ^
                           base.GetHashCode();
            }

        }

        #endregion


        #region (static) TryParse(JSON, ...) / ToJSON(...)

        public static Boolean TryParse(JObject                                                      JSON,
                                       Request_Id                                                   RequestId,
                                       SourceRouting                                                Destination,
                                       NetworkPath                                                  NetworkPath,
                                       [NotNullWhen(true)]  out RemoveKeyDictionaryRequest?         RemoveKeyDictionaryRequest,
                                       [NotNullWhen(false)] out String?                             ErrorResponse,
                                       DateTimeOffset?                                              RequestTimestamp                        = null,
                                       TimeSpan?                                                    RequestTimeout                          = null,
                                       EventTracking_Id?                                            EventTrackingId                         = null,
                                       CustomJObjectParserDelegate<RemoveKeyDictionaryRequest>?     CustomRemoveKeyDictionaryRequestParser  = null)
        {

            try
            {

                RemoveKeyDictionaryRequest = null;

                if (!JSON.ParseMandatoryText("dictionaryId", "dictionary id", out var dictionaryId, out ErrorResponse))
                    return false;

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

                RemoveKeyDictionaryRequest = new RemoveKeyDictionaryRequest(
                                                 Destination,
                                                 dictionaryId,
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

                if (CustomRemoveKeyDictionaryRequestParser is not null)
                    RemoveKeyDictionaryRequest = CustomRemoveKeyDictionaryRequestParser(JSON, RemoveKeyDictionaryRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                RemoveKeyDictionaryRequest = null;
                ErrorResponse              = "The given JSON representation of a RemoveKeyDictionary request is invalid: " + e.Message;
                return false;
            }

        }

        public JObject ToJSON(CustomJObjectSerializerDelegate<RemoveKeyDictionaryRequest>?  CustomRemoveKeyDictionaryRequestSerializer  = null,
                              CustomJObjectSerializerDelegate<Signature>?                   CustomSignatureSerializer                   = null,
                              CustomJObjectSerializerDelegate<CustomData>?                  CustomCustomDataSerializer                  = null)
        {

            var json = JSONObject.Create(

                           new JProperty("dictionaryId", DictionaryId),

                           Signatures.Any()
                               ? new JProperty("signatures",  new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer, CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",  CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomRemoveKeyDictionaryRequestSerializer is not null
                       ? CustomRemoveKeyDictionaryRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ...) / ToCBOR(...)

        public static Boolean TryParseCBOR(CBORValue                                                CBOR,
                                           Request_Id                                               RequestId,
                                           SourceRouting                                            Destination,
                                           NetworkPath                                              NetworkPath,
                                           [NotNullWhen(true)]  out RemoveKeyDictionaryRequest?     RemoveKeyDictionaryRequest,
                                           [NotNullWhen(false)] out String?                         ErrorResponse,
                                           DateTimeOffset?                                          RequestTimestamp                        = null,
                                           TimeSpan?                                                RequestTimeout                          = null,
                                           EventTracking_Id?                                        EventTrackingId                         = null,
                                           CustomCBORParserDelegate<RemoveKeyDictionaryRequest>?    CustomRemoveKeyDictionaryRequestParser  = null)
        {

            try
            {

                RemoveKeyDictionaryRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a RemoveKeyDictionary request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("dictionaryId", "dictionary id", out var dictionaryId, out ErrorResponse))
                    return false;

                CBOR.ParseOptionalList<Signature>("signatures", "cryptographic signatures", OCPPCBORExtensions.TryParseSignature, out var signatures, out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("customData", "custom data", OCPPCBORExtensions.TryParseCustomData, out CustomData? customData, out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                RemoveKeyDictionaryRequest = new RemoveKeyDictionaryRequest(
                                                 Destination,
                                                 dictionaryId,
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

                if (CustomRemoveKeyDictionaryRequestParser is not null)
                    RemoveKeyDictionaryRequest = CustomRemoveKeyDictionaryRequestParser(CBOR, RemoveKeyDictionaryRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                RemoveKeyDictionaryRequest = null;
                ErrorResponse              = "The given CBOR representation of a RemoveKeyDictionary request is invalid: " + e.Message;
                return false;
            }

        }

        public CBORValue ToCBOR(CustomCBORSerializerDelegate<RemoveKeyDictionaryRequest>? CustomRemoveKeyDictionaryRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("dictionaryId",  CBORValue.FromText(DictionaryId)),
                           ("signatures",    OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",    CustomData?.ToCBOR())
                       );

            return CustomRemoveKeyDictionaryRequestSerializer is not null
                       ? CustomRemoveKeyDictionaryRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion

        #region Equals / GetHashCode

        public override Boolean Equals(RemoveKeyDictionaryRequest? Other)

            => Other is not null &&
               String.Equals(DictionaryId, Other.DictionaryId, StringComparison.Ordinal) &&
               base.GenericEquals(Other);

        private readonly Int32 hashCode;

        public override Int32 GetHashCode()
            => hashCode;

        #endregion

    }

}
