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
    /// The ListKeyDictionaries request: returns the SHA-256 identifiers and usage
    /// metadata of all CBOR key dictionaries cached on the receiving node.
    /// </summary>
    public class ListKeyDictionariesRequest : ARequest<ListKeyDictionariesRequest>,
                                              IRequest
    {

        #region Data

        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/listKeyDictionariesRequest");

        #endregion

        #region Properties

        public JSONLDContext Context => DefaultJSONLDContext;

        #endregion

        #region Constructor(s)

        public ListKeyDictionariesRequest(SourceRouting            Destination,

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
                   nameof(ListKeyDictionariesRequest)[..^7],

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

        { }

        #endregion


        #region (static) TryParse(JSON, ...) / ToJSON(...)

        public static Boolean TryParse(JObject                                                      JSON,
                                       Request_Id                                                   RequestId,
                                       SourceRouting                                                Destination,
                                       NetworkPath                                                  NetworkPath,
                                       [NotNullWhen(true)]  out ListKeyDictionariesRequest?         ListKeyDictionariesRequest,
                                       [NotNullWhen(false)] out String?                             ErrorResponse,
                                       DateTimeOffset?                                              RequestTimestamp                        = null,
                                       TimeSpan?                                                    RequestTimeout                          = null,
                                       EventTracking_Id?                                            EventTrackingId                         = null,
                                       CustomJObjectParserDelegate<ListKeyDictionariesRequest>?     CustomListKeyDictionariesRequestParser  = null)
        {

            try
            {

                ListKeyDictionariesRequest = null;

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

                ListKeyDictionariesRequest = new ListKeyDictionariesRequest(
                                                 Destination,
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

                if (CustomListKeyDictionariesRequestParser is not null)
                    ListKeyDictionariesRequest = CustomListKeyDictionariesRequestParser(JSON, ListKeyDictionariesRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ListKeyDictionariesRequest = null;
                ErrorResponse              = "The given JSON representation of a ListKeyDictionaries request is invalid: " + e.Message;
                return false;
            }

        }

        public JObject ToJSON(CustomJObjectSerializerDelegate<ListKeyDictionariesRequest>?  CustomListKeyDictionariesRequestSerializer  = null,
                              CustomJObjectSerializerDelegate<Signature>?                   CustomSignatureSerializer                   = null,
                              CustomJObjectSerializerDelegate<CustomData>?                  CustomCustomDataSerializer                  = null)
        {

            var json = JSONObject.Create(

                           Signatures.Any()
                               ? new JProperty("signatures",  new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer, CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",  CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomListKeyDictionariesRequestSerializer is not null
                       ? CustomListKeyDictionariesRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ...) / ToCBOR(...)

        public static Boolean TryParseCBOR(CBORValue                                                CBOR,
                                           Request_Id                                               RequestId,
                                           SourceRouting                                            Destination,
                                           NetworkPath                                              NetworkPath,
                                           [NotNullWhen(true)]  out ListKeyDictionariesRequest?     ListKeyDictionariesRequest,
                                           [NotNullWhen(false)] out String?                         ErrorResponse,
                                           DateTimeOffset?                                          RequestTimestamp                        = null,
                                           TimeSpan?                                                RequestTimeout                          = null,
                                           EventTracking_Id?                                        EventTrackingId                         = null,
                                           CustomCBORParserDelegate<ListKeyDictionariesRequest>?    CustomListKeyDictionariesRequestParser  = null)
        {

            try
            {

                ListKeyDictionariesRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a ListKeyDictionaries request is not a map!";
                    return false;
                }

                CBOR.ParseOptionalList<Signature>("signatures", "cryptographic signatures", OCPPCBORExtensions.TryParseSignature, out var signatures, out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("customData", "custom data", OCPPCBORExtensions.TryParseCustomData, out CustomData? customData, out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                ListKeyDictionariesRequest = new ListKeyDictionariesRequest(
                                                 Destination,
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

                if (CustomListKeyDictionariesRequestParser is not null)
                    ListKeyDictionariesRequest = CustomListKeyDictionariesRequestParser(CBOR, ListKeyDictionariesRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ListKeyDictionariesRequest = null;
                ErrorResponse              = "The given CBOR representation of a ListKeyDictionaries request is invalid: " + e.Message;
                return false;
            }

        }

        public CBORValue ToCBOR(CustomCBORSerializerDelegate<ListKeyDictionariesRequest>? CustomListKeyDictionariesRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("signatures",  OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",  CustomData?.ToCBOR())
                       );

            return CustomListKeyDictionariesRequestSerializer is not null
                       ? CustomListKeyDictionariesRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion

        #region Equals / GetHashCode

        public override Boolean Equals(ListKeyDictionariesRequest? Other)
            => Other is not null && base.GenericEquals(Other);

        public override Int32 GetHashCode()
            => base.GetHashCode();

        #endregion

    }

}
