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

#endregion

namespace cloud.charging.open.protocols.OCPP
{

    /// <summary>
    /// Metadata and live usage statistics for one cached <see cref="CBORKeyDictionary"/>,
    /// returned by <c>ListKeyDictionaries</c>.
    /// </summary>
    /// <param name="DictionaryId">SHA-256 identifier of the deterministic CBOR key map.</param>
    /// <param name="KeyCount">Number of key mappings in this dictionary.</param>
    /// <param name="Active">Whether this dictionary is currently active on the queried connection.</param>
    /// <param name="InstalledAt">When this dictionary was installed on the node.</param>
    /// <param name="LastUsedAt">When this dictionary was last used to compact or expand a message; null if unused.</param>
    /// <param name="MessagesCompacted">Number of outgoing CBOR messages compacted using this dictionary.</param>
    /// <param name="MessagesExpanded">Number of incoming CBOR messages expanded using this dictionary.</param>
    /// <param name="BytesSaved">Cumulative wire bytes saved on outgoing frames compared to canonical text-key CBOR.</param>
    public sealed record CBORKeyDictionaryInfo(String           DictionaryId,
                                               UInt32           KeyCount,
                                               Boolean          Active,
                                               DateTimeOffset   InstalledAt,
                                               DateTimeOffset?  LastUsedAt          = null,
                                               UInt64           MessagesCompacted   = 0,
                                               UInt64           MessagesExpanded    = 0,
                                               UInt64           BytesSaved          = 0)
    {

        #region ToJSON() / TryParse(JObject)

        /// <summary>
        /// Return the JSON representation of this dictionary info record.
        /// </summary>
        public JObject ToJSON()

            => JSONObject.Create(

                   new JProperty("dictionaryId",       DictionaryId),
                   new JProperty("keyCount",           KeyCount),
                   new JProperty("active",             Active),
                   new JProperty("installedAt",        InstalledAt.ToISO8601()),

                   LastUsedAt.HasValue
                       ? new JProperty("lastUsedAt",   LastUsedAt.Value.ToISO8601())
                       : null,

                   new JProperty("messagesCompacted",  MessagesCompacted),
                   new JProperty("messagesExpanded",   MessagesExpanded),
                   new JProperty("bytesSaved",         BytesSaved)

               );

        /// <summary>
        /// Try to parse a <see cref="CBORKeyDictionaryInfo"/> from JSON.
        /// </summary>
        public static Boolean TryParse(JObject                                          JSON,
                                       [NotNullWhen(true)]  out CBORKeyDictionaryInfo?  Info,
                                       [NotNullWhen(false)] out String?                 ErrorResponse)
        {

            Info = null;

            if (!JSON.ParseMandatoryText("dictionaryId", "dictionary id", out var dictionaryId, out ErrorResponse))
                return false;

            if (!JSON.ParseMandatory("keyCount", "key count", out UInt32 keyCount, out ErrorResponse))
                return false;

            if (!JSON.ParseMandatory("active", "active flag", out Boolean active, out ErrorResponse))
                return false;

            if (!JSON.ParseMandatory("installedAt", "installed timestamp", out DateTimeOffset installedAt, out ErrorResponse))
                return false;

            if (JSON.ParseOptional("lastUsedAt", "last used timestamp", out DateTimeOffset? lastUsedAt, out ErrorResponse))
            {
                if (ErrorResponse is not null)
                    return false;
            }

            if (JSON.ParseOptional("messagesCompacted", "messages compacted", out UInt64? messagesCompacted, out ErrorResponse))
            {
                if (ErrorResponse is not null)
                    return false;
            }

            if (JSON.ParseOptional("messagesExpanded", "messages expanded", out UInt64? messagesExpanded, out ErrorResponse))
            {
                if (ErrorResponse is not null)
                    return false;
            }

            if (JSON.ParseOptional("bytesSaved", "bytes saved", out UInt64? bytesSaved, out ErrorResponse))
            {
                if (ErrorResponse is not null)
                    return false;
            }

            Info = new CBORKeyDictionaryInfo(
                       dictionaryId,
                       keyCount,
                       active,
                       installedAt,
                       lastUsedAt,
                       messagesCompacted ?? 0,
                       messagesExpanded  ?? 0,
                       bytesSaved        ?? 0
                   );

            ErrorResponse = null;
            return true;

        }

        #endregion

        #region ToCBOR() / TryParseCBOR(CBORValue)

        /// <summary>
        /// Return the deterministic CBOR representation of this dictionary info record.
        /// </summary>
        public CBORValue ToCBOR()

            => OCPPCBORExtensions.Map(
                   ("dictionaryId",       CBORValue.FromText  (DictionaryId)),
                   ("keyCount",           CBORValue.FromUInt64(KeyCount)),
                   ("active",             CBORValue.FromBoolean(Active)),
                   ("installedAt",        InstalledAt.ToCBOR()),
                   ("lastUsedAt",         LastUsedAt?.ToCBOR()),
                   ("messagesCompacted",  CBORValue.FromUInt64(MessagesCompacted)),
                   ("messagesExpanded",   CBORValue.FromUInt64(MessagesExpanded)),
                   ("bytesSaved",         CBORValue.FromUInt64(BytesSaved))
               );

        /// <summary>
        /// Try to parse a <see cref="CBORKeyDictionaryInfo"/> from CBOR.
        /// </summary>
        public static Boolean TryParseCBOR(CBORValue                                        CBOR,
                                           [NotNullWhen(true)]  out CBORKeyDictionaryInfo?  Info,
                                           [NotNullWhen(false)] out String?                 ErrorResponse)
        {

            Info = null;

            if (CBOR.Kind != CBORValueKind.Map)
            {
                ErrorResponse = "The given CBOR representation of CBORKeyDictionaryInfo is not a map!";
                return false;
            }

            if (!CBOR.ParseMandatoryText("dictionaryId", "dictionary id", out var dictionaryId, out ErrorResponse))
                return false;

            if (!CBOR.ParseMandatoryUInt64("keyCount", "key count", out var keyCount, out ErrorResponse) || keyCount > UInt32.MaxValue)
            {
                ErrorResponse ??= "Invalid 'keyCount' in CBORKeyDictionaryInfo!";
                return false;
            }

            if (!CBOR.ParseMandatoryBoolean("active", "active flag", out var active, out ErrorResponse))
                return false;

            if (!CBOR.ParseMandatoryValue<DateTimeOffset>("installedAt", "installed timestamp", OCPPCBORExtensions.TryParseTimestamp, out var installedAt, out ErrorResponse))
                return false;

            CBOR.ParseOptionalValue("lastUsedAt", "last used timestamp", OCPPCBORExtensions.TryParseTimestamp, out DateTimeOffset? lastUsedAt, out ErrorResponse);
            if (ErrorResponse is not null)
                return false;

            CBOR.ParseOptionalUInt64("messagesCompacted", "messages compacted", out var messagesCompacted, out ErrorResponse);
            if (ErrorResponse is not null)
                return false;

            CBOR.ParseOptionalUInt64("messagesExpanded", "messages expanded", out var messagesExpanded, out ErrorResponse);
            if (ErrorResponse is not null)
                return false;

            CBOR.ParseOptionalUInt64("bytesSaved", "bytes saved", out var bytesSaved, out ErrorResponse);
            if (ErrorResponse is not null)
                return false;

            Info = new CBORKeyDictionaryInfo(
                       dictionaryId,
                       (UInt32) keyCount,
                       active,
                       installedAt,
                       lastUsedAt,
                       messagesCompacted ?? 0,
                       messagesExpanded  ?? 0,
                       bytesSaved        ?? 0
                   );

            ErrorResponse = null;
            return true;

        }

        #endregion

    }

}
