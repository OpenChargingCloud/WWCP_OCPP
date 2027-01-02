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
using System.Globalization;
using System.Security.Cryptography;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPP
{

    /// <summary>
    /// A content-addressed, hop-by-hop CBOR map-key lookup table for hybrid
    /// OCPP-over-CBOR encoding (white paper "OCPP over CBOR and Metrological CBOR
    /// (mCBOR)", Decision D2).
    /// </summary>
    /// <remarks>
    /// <para>
    /// A dictionary's identifier (<see cref="Id"/>) is always the SHA-256 hash of
    /// the deterministic CBOR encoding (RFC 8949 Section 4.2.1) of its key map
    /// <c>{ uint =&gt; tstr }</c>, formatted as <c>sha256:&lt;64 lowercase hex&gt;</c>.
    /// </para>
    /// <para>
    /// Compaction and expansion apply exclusively to <em>untagged</em> CBOR maps
    /// (and recurse through untagged arrays and map values). Tagged CBOR items —
    /// including Metrological CBOR (tag 44252), epoch timestamps (tag 1), decimal
    /// fractions (tag 4), and COSE signatures (tags 18 and 98) — are never modified.
    /// </para>
    /// <para>
    /// End-to-end COSE signatures MUST always sign and verify over the expanded
    /// canonical text-key mCBOR (RFC 8949 Section 4.2.1), never over a
    /// dictionary-compacted form.
    /// </para>
    /// </remarks>
    public sealed class CBORKeyDictionary : IEquatable<CBORKeyDictionary>
    {

        #region Data

        /// <summary>
        /// Maximum number of entries allowed in a negotiated key dictionary.
        /// </summary>
        public const Int32 MaxEntries = 4096;

        /// <summary>
        /// Maximum character length of a single text key in a dictionary.
        /// </summary>
        public const Int32 MaxKeyLength = 128;

        /// <summary>
        /// Maximum CBOR container nesting depth accepted by Compact / TryExpand.
        /// </summary>
        public const Int32 MaxDepth = 64;

        /// <summary>
        /// Native OCPP action names that manage key dictionaries and are never compacted.
        /// </summary>
        public const String SetKeyDictionaryAction     = "SetKeyDictionary";
        public const String ListKeyDictionariesAction  = "ListKeyDictionaries";
        public const String GetKeyDictionaryAction     = "GetKeyDictionary";
        public const String RemoveKeyDictionaryAction  = "RemoveKeyDictionary";

        /// <summary>
        /// The default OCPP 2.1 key dictionary: the 24 highest-frequency keys occupy
        /// 1-byte CBOR unsigned integers 0..23; further common keys occupy 2-byte
        /// unsigned integers 24..63.
        /// </summary>
        public static CBORKeyDictionary DefaultOCPP21 { get; } = CreateDefaultOCPP21();

        #endregion

        #region Properties

        /// <summary>
        /// Content-addressed identifier of this dictionary:
        /// <c>sha256:&lt;64 lowercase hex&gt;</c> computed over the deterministic
        /// CBOR encoding of <see cref="IdToKey"/>.
        /// </summary>
        public String                                Id          { get; }

        /// <summary>
        /// Mapping from compact CBOR unsigned integer id to schema text key.
        /// </summary>
        public IReadOnlyDictionary<UInt64, String>   IdToKey     { get; }

        /// <summary>
        /// Inverse mapping from schema text key to compact CBOR unsigned integer id.
        /// </summary>
        public IReadOnlyDictionary<String, UInt64>   KeyToId     { get; }

        /// <summary>
        /// Number of key mappings in this dictionary.
        /// </summary>
        public Int32                                 Count       => IdToKey.Count;

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new immutable CBOR key dictionary from the given id-to-key mappings.
        /// Its <see cref="Id"/> is computed deterministically as the SHA-256 hash of
        /// the deterministic CBOR encoding of the key map.
        /// </summary>
        /// <param name="Entries">Bijective mapping of unsigned integer ids to non-empty schema text keys.</param>
        public CBORKeyDictionary(IEnumerable<KeyValuePair<UInt64, String>> Entries)
        {

            var idToKey = new Dictionary<UInt64, String>();
            var keyToId = new Dictionary<String, UInt64>(StringComparer.Ordinal);

            foreach (var (id, key) in Entries)
            {

                if (idToKey.Count >= MaxEntries)
                    throw new ArgumentException($"A CBOR key dictionary may contain at most {MaxEntries} entries!", nameof(Entries));

                if (String.IsNullOrEmpty(key))
                    throw new ArgumentException($"Key for id {id} must not be null or empty!", nameof(Entries));

                if (key.Length > MaxKeyLength)
                    throw new ArgumentException($"Key '{key}' for id {id} exceeds the maximum length of {MaxKeyLength} characters!", nameof(Entries));

                if (!idToKey.TryAdd(id, key))
                    throw new ArgumentException($"Duplicate dictionary id {id}!", nameof(Entries));

                if (!keyToId.TryAdd(key, id))
                    throw new ArgumentException($"Duplicate dictionary key '{key}'!", nameof(Entries));

            }

            this.IdToKey  = idToKey;
            this.KeyToId  = keyToId;
            this.Id       = ComputeContentId(idToKey);

        }

        #endregion


        #region KeysToCBOR() / (static) ComputeContentId(Entries)

        /// <summary>
        /// Encode only the key map (<c>{ uint =&gt; tstr }</c>) as deterministic CBOR
        /// (RFC 8949 Section 4.2.1). The SHA-256 hash of these bytes is <see cref="Id"/>.
        /// </summary>
        public CBORValue KeysToCBOR()
            => KeysToCBOR(IdToKey);

        /// <summary>
        /// Encode the given key map (<c>{ uint =&gt; tstr }</c>) as deterministic CBOR.
        /// </summary>
        public static CBORValue KeysToCBOR(IEnumerable<KeyValuePair<UInt64, String>> Entries)

            => CBORValue.FromMap(
                   Entries.OrderBy(e => e.Key).
                           Select (e => new KeyValuePair<CBORValue, CBORValue>(
                                            CBORValue.FromUInt64(e.Key),
                                            CBORValue.FromText  (e.Value)
                                        ))
               );

        /// <summary>
        /// Compute the deterministic content identifier (<c>sha256:&lt;64 lowercase hex&gt;</c>)
        /// as the SHA-256 hash of the deterministic CBOR encoding of the key map.
        /// </summary>
        public static String ComputeContentId(IEnumerable<KeyValuePair<UInt64, String>> Entries)
        {

            var cborBytes = KeysToCBOR(Entries).ToByteArray();
            var hash      = SHA256.HashData(cborBytes);

            return "sha256:" + Convert.ToHexString(hash).ToLowerInvariant();

        }

        #endregion

        #region Compact(Value)

        /// <summary>
        /// Replace mapped text keys in untagged CBOR maps with their compact unsigned
        /// integer ids, leaving unmapped text keys and all tagged CBOR values unchanged.
        /// </summary>
        /// <param name="Value">A canonical CBOR value (typically an OCPP message payload map).</param>
        public CBORValue Compact(CBORValue Value)
            => CompactRecursive(Value, 0);

        private CBORValue CompactRecursive(CBORValue Value, Int32 Depth)
        {

            if (Depth > MaxDepth)
                throw new InvalidOperationException($"CBOR nesting depth exceeded the maximum of {MaxDepth} during dictionary compaction!");

            // Never rewrite inside tagged CBOR values (Tag 44252, Tag 1, Tag 4, Tag 18 COSE_Sign1, Tag 98 COSE_Sign, ...).
            if (Value.Kind == CBORValueKind.Tagged)
                return Value;

            if (Value.Kind == CBORValueKind.Array)
            {
                var items     = Value.AsArray();
                var compacted = new CBORValue[items.Count];

                for (var i = 0; i < items.Count; i++)
                    compacted[i] = CompactRecursive(items[i], Depth + 1);

                return CBORValue.FromArray(compacted);
            }

            if (Value.Kind == CBORValueKind.Map)
            {
                var entries   = Value.AsMap();
                var compacted = new List<KeyValuePair<CBORValue, CBORValue>>(entries.Count);

                foreach (var (k, v) in entries)
                {
                    var newKey = k.TryGetText(out var text) && KeyToId.TryGetValue(text, out var id)
                                     ? CBORValue.FromUInt64(id)
                                     : k;

                    compacted.Add(new KeyValuePair<CBORValue, CBORValue>(newKey, CompactRecursive(v, Depth + 1)));
                }

                return CBORValue.FromMap(compacted);
            }

            return Value;

        }

        #endregion

        #region TryExpand(Value, out Expanded, out ErrorResponse)

        /// <summary>
        /// Expand compact unsigned-integer keys in untagged CBOR maps back to their
        /// canonical schema text keys, leaving literal text keys and all tagged CBOR
        /// values untouched. Rejects unknown key ids and duplicate expanded keys.
        /// </summary>
        /// <param name="Value">A CBOR value received over a connection with this dictionary active.</param>
        /// <param name="Expanded">The expanded canonical text-key CBOR value.</param>
        /// <param name="ErrorResponse">Why expansion failed.</param>
        public Boolean TryExpand(CBORValue                         Value,
                                 out CBORValue                     Expanded,
                                 [NotNullWhen(false)] out String?  ErrorResponse)

            => TryExpandRecursive(Value, 0, out Expanded, out ErrorResponse);

        private Boolean TryExpandRecursive(CBORValue                         Value,
                                           Int32                             Depth,
                                           out CBORValue                     Expanded,
                                           [NotNullWhen(false)] out String?  ErrorResponse)
        {

            if (Depth > MaxDepth)
            {
                Expanded      = default;
                ErrorResponse = $"CBOR nesting depth exceeded the maximum of {MaxDepth} during dictionary expansion!";
                return false;
            }

            // Never rewrite inside tagged CBOR values (Tag 44252, Tag 1, Tag 4, Tag 18 COSE_Sign1, Tag 98 COSE_Sign, ...).
            if (Value.Kind == CBORValueKind.Tagged)
            {
                Expanded      = Value;
                ErrorResponse = null;
                return true;
            }

            if (Value.Kind == CBORValueKind.Array)
            {
                var items    = Value.AsArray();
                var expanded = new CBORValue[items.Count];

                for (var i = 0; i < items.Count; i++)
                {
                    if (!TryExpandRecursive(items[i], Depth + 1, out expanded[i], out ErrorResponse))
                    {
                        Expanded = default;
                        return false;
                    }
                }

                Expanded      = CBORValue.FromArray(expanded);
                ErrorResponse = null;
                return true;
            }

            if (Value.Kind == CBORValueKind.Map)
            {
                var entries  = Value.AsMap();
                var expanded = new List<KeyValuePair<CBORValue, CBORValue>>(entries.Count);
                var seenKeys = new HashSet<String>(StringComparer.Ordinal);

                foreach (var (k, v) in entries)
                {

                    CBORValue newKey;

                    if (k.TryGetUInt64(out var id))
                    {

                        if (!IdToKey.TryGetValue(id, out var keyText))
                        {
                            Expanded      = default;
                            ErrorResponse = $"Unknown key id {id} in CBOR key dictionary '{Id}'!";
                            return false;
                        }

                        if (!seenKeys.Add(keyText))
                        {
                            Expanded      = default;
                            ErrorResponse = $"Duplicate key '{keyText}' after expanding CBOR key dictionary '{Id}'!";
                            return false;
                        }

                        newKey = CBORValue.FromText(keyText);

                    }
                    else if (k.TryGetText(out var literalKey))
                    {

                        if (!seenKeys.Add(literalKey))
                        {
                            Expanded      = default;
                            ErrorResponse = $"Duplicate key '{literalKey}' in CBOR map!";
                            return false;
                        }

                        newKey = k;

                    }
                    else
                    {
                        newKey = k;
                    }

                    if (!TryExpandRecursive(v, Depth + 1, out var expandedValue, out ErrorResponse))
                    {
                        Expanded = default;
                        return false;
                    }

                    expanded.Add(new KeyValuePair<CBORValue, CBORValue>(newKey, expandedValue));

                }

                Expanded      = CBORValue.FromMap(expanded);
                ErrorResponse = null;
                return true;
            }

            Expanded      = Value;
            ErrorResponse = null;
            return true;

        }

        #endregion

        #region (static) ContainsCompactKeys(Value)

        /// <summary>
        /// Whether any untagged CBOR map inside <paramref name="Value"/> contains an
        /// unsigned-integer map key (ignoring tagged items such as Tag 44252 or COSE).
        /// </summary>
        public static Boolean ContainsCompactKeys(CBORValue Value)
            => ContainsCompactKeysRecursive(Value, 0);

        private static Boolean ContainsCompactKeysRecursive(CBORValue Value, Int32 Depth)
        {

            if (Depth > MaxDepth || Value.Kind == CBORValueKind.Tagged)
                return false;

            if (Value.Kind == CBORValueKind.Array)
            {
                foreach (var item in Value.AsArray())
                    if (ContainsCompactKeysRecursive(item, Depth + 1))
                        return true;

                return false;
            }

            if (Value.Kind == CBORValueKind.Map)
            {
                foreach (var (k, v) in Value.AsMap())
                {
                    if (k.Kind == CBORValueKind.UnsignedInteger)
                        return true;

                    if (ContainsCompactKeysRecursive(v, Depth + 1))
                        return true;
                }

                return false;
            }

            return false;

        }

        #endregion

        #region KeysToJSON() / TryParseKeys(JObject / CBORValue)

        /// <summary>
        /// Serialize only the key map as a JSON object (<c>{"0": "value", ...}</c>).
        /// </summary>
        public JObject KeysToJSON()
            => KeysToJSON(IdToKey);

        /// <summary>
        /// Serialize the given key map as a JSON object (<c>{"0": "value", ...}</c>).
        /// </summary>
        public static JObject KeysToJSON(IEnumerable<KeyValuePair<UInt64, String>> Entries)
        {

            var keys = new JObject();

            foreach (var (id, key) in Entries.OrderBy(e => e.Key))
                keys.Add(new JProperty(id.ToString(CultureInfo.InvariantCulture), key));

            return keys;

        }

        /// <summary>
        /// Parse a key map JSON object (<c>{"0": "value", ...}</c>) into a validated
        /// <see cref="CBORKeyDictionary"/>.
        /// </summary>
        public static Boolean TryParseKeys(JObject                                      KeysObject,
                                           [NotNullWhen(true)]  out CBORKeyDictionary?  Dictionary,
                                           [NotNullWhen(false)] out String?             ErrorResponse)
        {

            Dictionary = null;
            var entries = new List<KeyValuePair<UInt64, String>>(KeysObject.Count);

            foreach (var property in KeysObject.Properties())
            {

                if (!UInt64.TryParse(property.Name, NumberStyles.None, CultureInfo.InvariantCulture, out var id))
                {
                    ErrorResponse = $"Invalid dictionary key id '{property.Name}': expected an unsigned integer!";
                    return false;
                }

                if (property.Value.Type != JTokenType.String || (String?) property.Value is not String keyText || String.IsNullOrEmpty(keyText))
                {
                    ErrorResponse = $"Invalid dictionary key name for id {id}: expected a non-empty string!";
                    return false;
                }

                entries.Add(new KeyValuePair<UInt64, String>(id, keyText));

            }

            try
            {
                Dictionary    = new CBORKeyDictionary(entries);
                ErrorResponse = null;
                return true;
            }
            catch (ArgumentException e)
            {
                ErrorResponse = e.Message;
                return false;
            }

        }

        /// <summary>
        /// Parse a key map CBOR value (<c>{0: "value", ...}</c>) into a validated
        /// <see cref="CBORKeyDictionary"/>.
        /// </summary>
        public static Boolean TryParseKeys(CBORValue                                    KeysCBOR,
                                           [NotNullWhen(true)]  out CBORKeyDictionary?  Dictionary,
                                           [NotNullWhen(false)] out String?             ErrorResponse)
        {

            Dictionary = null;

            if (KeysCBOR.Kind != CBORValueKind.Map)
            {
                ErrorResponse = "The CBOR key dictionary 'keys' value is not a CBOR map!";
                return false;
            }

            var mapEntries = KeysCBOR.AsMap();
            var entries    = new List<KeyValuePair<UInt64, String>>(mapEntries.Count);

            foreach (var (k, v) in mapEntries)
            {

                if (!k.TryGetUInt64(out var id))
                {
                    ErrorResponse = "Every key in CBOR key dictionary 'keys' must be an unsigned integer!";
                    return false;
                }

                if (!v.TryGetText(out var keyText) || String.IsNullOrEmpty(keyText))
                {
                    ErrorResponse = $"Invalid key name for id {id} in CBOR key dictionary: expected a non-empty text string!";
                    return false;
                }

                entries.Add(new KeyValuePair<UInt64, String>(id, keyText));

            }

            try
            {
                Dictionary    = new CBORKeyDictionary(entries);
                ErrorResponse = null;
                return true;
            }
            catch (ArgumentException e)
            {
                ErrorResponse = e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON() / TryParse(JObject)

        /// <summary>
        /// Serialize this dictionary as JSON: <c>{"dictionaryId": "sha256:...", "keys": {"0": "value", ...}}</c>.
        /// </summary>
        public JObject ToJSON()

            => new (
                   new JProperty("dictionaryId", Id),
                   new JProperty("keys",         KeysToJSON())
               );

        /// <summary>
        /// Parse a CBOR key dictionary from its JSON representation. If <c>dictionaryId</c>
        /// is present, it MUST match the SHA-256 hash of the deterministic CBOR key map.
        /// </summary>
        public static Boolean TryParse(JObject                                       JSON,
                                       [NotNullWhen(true)]  out CBORKeyDictionary?   Dictionary,
                                       [NotNullWhen(false)] out String?              ErrorResponse)
        {

            Dictionary = null;

            if (JSON["keys"] is not JObject keysObject)
            {
                ErrorResponse = "Missing or invalid 'keys' object in CBOR key dictionary JSON!";
                return false;
            }

            if (!TryParseKeys(keysObject, out var parsed, out ErrorResponse))
                return false;

            var idToken = JSON["dictionaryId"];

            if (idToken is not null && idToken.Type != JTokenType.Null)
            {
                if (idToken.Type != JTokenType.String)
                {
                    ErrorResponse = "'dictionaryId' must be a string!";
                    return false;
                }

                var declaredId = (String?) idToken;

                if (!String.IsNullOrWhiteSpace(declaredId) &&
                    !String.Equals(declaredId.Trim(), parsed.Id, StringComparison.OrdinalIgnoreCase))
                {
                    ErrorResponse = $"Declared dictionaryId '{declaredId}' does not match SHA-256 of deterministic CBOR keys '{parsed.Id}'!";
                    return false;
                }
            }

            Dictionary    = parsed;
            ErrorResponse = null;
            return true;

        }

        #endregion

        #region ToCBOR() / TryParse(CBORValue)

        /// <summary>
        /// Serialize this dictionary as deterministic CBOR:
        /// <c>{"dictionaryId": "sha256:...", "keys": {0: "value", ...}}</c>.
        /// </summary>
        public CBORValue ToCBOR()

            => OCPPCBORExtensions.Map(
                   ("dictionaryId",  CBORValue.FromText(Id)),
                   ("keys",          KeysToCBOR())
               );

        /// <summary>
        /// Parse a CBOR key dictionary from its CBOR representation. If <c>dictionaryId</c>
        /// is present, it MUST match the SHA-256 hash of the deterministic CBOR key map.
        /// </summary>
        public static Boolean TryParse(CBORValue                                     CBOR,
                                       [NotNullWhen(true)]  out CBORKeyDictionary?   Dictionary,
                                       [NotNullWhen(false)] out String?              ErrorResponse)
        {

            Dictionary = null;

            if (CBOR.Kind != CBORValueKind.Map)
            {
                ErrorResponse = "The given CBOR key dictionary is not a CBOR map!";
                return false;
            }

            if (!CBOR.TryGetValue(CBORValue.FromText("keys"), out var keysValue))
            {
                ErrorResponse = "Missing 'keys' map in CBOR key dictionary!";
                return false;
            }

            if (!TryParseKeys(keysValue, out var parsed, out ErrorResponse))
                return false;

            if (CBOR.TryGetValue(CBORValue.FromText("dictionaryId"), out var idValue) && idValue.Kind != CBORValueKind.Null)
            {
                if (!idValue.TryGetText(out var declaredId))
                {
                    ErrorResponse = "'dictionaryId' must be a text string!";
                    return false;
                }

                if (!String.IsNullOrWhiteSpace(declaredId) &&
                    !String.Equals(declaredId.Trim(), parsed.Id, StringComparison.OrdinalIgnoreCase))
                {
                    ErrorResponse = $"Declared dictionaryId '{declaredId}' does not match SHA-256 of deterministic CBOR keys '{parsed.Id}'!";
                    return false;
                }
            }

            Dictionary    = parsed;
            ErrorResponse = null;
            return true;

        }

        #endregion

        #region Equality / HashCode / ToString

        public Boolean Equals(CBORKeyDictionary? Other)
            => Other is not null && String.Equals(Id, Other.Id, StringComparison.Ordinal);

        public override Boolean Equals(Object? Obj)
            => Obj is CBORKeyDictionary other && Equals(other);

        public override Int32 GetHashCode()
            => StringComparer.Ordinal.GetHashCode(Id);

        public override String ToString()
            => $"{Id} ({Count} keys)";

        #endregion

        #region (private static) CreateDefaultOCPP21()

        private static CBORKeyDictionary CreateDefaultOCPP21()

            => new ([
                // 0..23: 1-byte CBOR unsigned integers for the hottest OCPP 2.1 keys
                new ( 0, "value"),
                new ( 1, "context"),
                new ( 2, "measurand"),
                new ( 3, "phase"),
                new ( 4, "location"),
                new ( 5, "timestamp"),
                new ( 6, "sampledValue"),
                new ( 7, "meterValue"),
                new ( 8, "evseId"),
                new ( 9, "transactionId"),
                new (10, "eventType"),
                new (11, "triggerReason"),
                new (12, "seqNo"),
                new (13, "startPeriod"),
                new (14, "limit"),
                new (15, "numberPhases"),
                new (16, "status"),
                new (17, "statusInfo"),
                new (18, "reasonCode"),
                new (19, "additionalInfo"),
                new (20, "idToken"),
                new (21, "type"),
                new (22, "customData"),
                new (23, "signatures"),

                // 24..63: 2-byte CBOR unsigned integers for frequent OCPP 2.1 keys
                new (24, "chargingStation"),
                new (25, "reason"),
                new (26, "model"),
                new (27, "vendorName"),
                new (28, "serialNumber"),
                new (29, "firmwareVersion"),
                new (30, "currentTime"),
                new (31, "interval"),
                new (32, "connectorId"),
                new (33, "evse"),
                new (34, "component"),
                new (35, "variable"),
                new (36, "attributeValue"),
                new (37, "attributeStatus"),
                new (38, "attributeStatusInfo"),
                new (39, "chargingProfile"),
                new (40, "chargingSchedule"),
                new (41, "chargingSchedulePeriod"),
                new (42, "chargingRateUnit"),
                new (43, "signedMeterValue"),
                new (44, "signedMeterData"),
                new (45, "encodingMethod"),
                new (46, "signingMethod"),
                new (47, "publicKey"),
                new (48, "transactionInfo"),
                new (49, "chargingState"),
                new (50, "offline"),
                new (51, "stoppedReason"),
                new (52, "id"),
                new (53, "name"),
                new (54, "instance"),
                new (55, "vendorId"),
                new (56, "unitOfMeasure"),
                new (57, "unit"),
                new (58, "multiplier"),
                new (59, "setpoint"),
                new (60, "dischargeLimit"),
                new (61, "idTokenInfo"),
                new (62, "connectorStatus"),
                new (63, "requestId")
            ]);

        #endregion

    }

}
